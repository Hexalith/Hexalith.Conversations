// <copyright file="ConversationAsyncProjectionHandler.cs" company="ITANEO">
// Copyright (c) ITANEO. All rights reserved.
// Licensed under the MIT License.
// </copyright>

using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

using Hexalith.Conversations.Contracts.Identifiers;
using Hexalith.Conversations.Contracts.Projections;
using Hexalith.Conversations.Contracts.TrustStates;
using Hexalith.Conversations.Server.Diagnostics;
using Hexalith.EventStore.Client.Projections;
using Hexalith.EventStore.Contracts.Projections;
using Hexalith.EventStore.DomainService;

using Microsoft.Extensions.Options;

namespace Hexalith.Conversations.Server.Projections;

/// <summary>
/// Owns the production named Conversations read-model projection and its full-replay rebuild plan.
/// </summary>
/// <remarks>
/// Immediate dispatch marks the content-free read proof pending before legacy monotonic CAS component writes.
/// Only bounded metadata and a private content-free fence use retained SDK batches, so even SDK marker reads
/// cannot retrieve transcript data through this query. Completion requires
/// durable legacy components, isolated metadata, both proofs and the bounded dispatch ledger. Rebuild promotes
/// the same generation atomically through the existing default SDK protocol.
/// </remarks>
public sealed class ConversationAsyncProjectionHandler :
    IAsyncDomainProjectionRebuildHandler,
    IAsyncDomainProjectionReconciliationHandler
{
    /// <summary>The named production projection route.</summary>
    public const string ConversationReadModelProjectionType = "conversation-read-model";

    private static readonly TimeSpan DefaultStaleAfter = TimeSpan.FromMinutes(5);
    private static readonly byte[] FingerprintSeparator = [0x1F];
    private const int BulkReadChunkSize = 100;
    private const int BulkReadParallelism = 8;
    private const int DispatchLedgerRetryCount = 5;
    private const int DispatchLedgerBackoffMilliseconds = 5;

    private readonly ConversationProjectionMaterializer _materializer;
    private readonly TimeSpan _completionTimeout;
    private readonly IReadModelExpiringStore? _expiringStore;
    private readonly TimeSpan _ledgerTimeToLive;
    private readonly IReadModelStore _store;
    private readonly ConversationProjectionStoreOptions _storeOptions;
    private readonly ConversationResolutionMetadataPersistence _resolution;
    private readonly IConversationProjectionTelemetry? _telemetry;
    private readonly TimeProvider _timeProvider;
    private readonly ConversationProjectionReadModelWriter _writer;

    /// <summary>Initializes the named projection handler.</summary>
    public ConversationAsyncProjectionHandler(
        ConversationProjectionMaterializer materializer,
        ConversationProjectionReadModelWriter writer,
        IReadModelStore store,
        TimeProvider? timeProvider = null,
        IReadModelExpiringStore? expiringStore = null,
        IOptions<ProjectionDispatchOptions>? dispatchOptions = null,
        IConversationProjectionTelemetry? telemetry = null)
    {
        _materializer = materializer ?? throw new ArgumentNullException(nameof(materializer));
        _writer = writer ?? throw new ArgumentNullException(nameof(writer));
        _store = store ?? throw new ArgumentNullException(nameof(store));
        _storeOptions = writer.StoreOptions;
        _resolution = new(_store, _storeOptions);
        _telemetry = telemetry;
        _timeProvider = timeProvider ?? TimeProvider.System;
        _expiringStore = expiringStore ?? store as IReadModelExpiringStore;
        ProjectionDispatchOptions options = dispatchOptions?.Value ?? new ProjectionDispatchOptions();
        options.Validate();
        _completionTimeout = options.RetryLeaseDuration;
        _ledgerTimeToLive = options.RedeliveryWindow;
    }

    /// <inheritdoc/>
    public string Domain => ConversationProjectionHandler.ConversationDomain;

    /// <inheritdoc/>
    public string ProjectionType => ConversationReadModelProjectionType;

    /// <inheritdoc/>
    public DomainProjectionRebuildSemantics RebuildSemantics => DomainProjectionRebuildSemantics.FullReplay;

    /// <inheritdoc/>
    public async Task<DomainProjectionHandlerResult> ReconcileAsync(
        ProjectionRequest request,
        string dispatchId,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentException.ThrowIfNullOrWhiteSpace(dispatchId);
        cancellationToken.ThrowIfCancellationRequested();

        DomainProjectionHandlerResult result;
        try
        {
            result = await ReconcileCoreAsync(request, dispatchId, cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception)
        {
            RecordPublicationFailureReason(ProjectionDispatchReasonCodes.HandlerFailure);
            throw;
        }

        RecordPublicationOutcome(result);
        return result;
    }

    private async Task<DomainProjectionHandlerResult> ReconcileCoreAsync(
        ProjectionRequest request,
        string dispatchId,
        CancellationToken cancellationToken)
    {
        DomainProjectionHandlerResult retried = await ProjectCoreAsync(request, dispatchId, cancellationToken)
            .ConfigureAwait(false);
        if (retried.Status is ProjectionDispatchStatus.Completed or ProjectionDispatchStatus.AlreadyCompleted)
        {
            return retried;
        }
        if (retried.Status == ProjectionDispatchStatus.Failed)
        {
            if (request.NativeSourceProof is not null) return retried;
            var ledger = await _store.GetAsync<ConversationProjectionDispatchLedger>(_storeOptions.StateStoreName,
                ConversationProjectionReadModelKeys.DispatchLedgerKey(dispatchId), cancellationToken).ConfigureAwait(false);
            var proof = await _store.GetAsync<ConversationResolutionMetadataProof>(_storeOptions.StateStoreName,
                ConversationProjectionReadModelKeys.ResolutionProofKey(new TenantId(request.TenantId), new ConversationId(request.AggregateId)),
                cancellationToken).ConfigureAwait(false);
            var fence = await _store.GetAsync<ConversationResolutionMetadataProof>(_storeOptions.StateStoreName,
                ConversationProjectionReadModelKeys.ResolutionFenceKey(new TenantId(request.TenantId), new ConversationId(request.AggregateId)),
                cancellationToken).ConfigureAwait(false);
            bool IsNative(ConversationResolutionGeneration? generation) => generation?.DispatchId == dispatchId
                && (generation.NativeAdmission is not null || generation.NativeSourceProof is not null);
            if (ledger.Value?.NativeAdmission is not null
                || IsNative(proof.Value?.Current) || IsNative(proof.Value?.PreviousCompleted)
                || IsNative(fence.Value?.Current) || IsNative(fence.Value?.PreviousCompleted))
                return retried;
        }

        bool reconciled = await _writer.TryReconcileTerminalDispatchAsync(
                new TenantId(request.TenantId),
                new ConversationId(request.AggregateId),
                dispatchId,
                cancellationToken)
            .ConfigureAwait(false);
        reconciled = reconciled && await _resolution.TryRestoreTerminalAsync(
            new TenantId(request.TenantId), new ConversationId(request.AggregateId), dispatchId, cancellationToken)
            .ConfigureAwait(false);
        return reconciled
            ? DomainProjectionHandlerResult.Completed()
            : DomainProjectionHandlerResult.Retryable(ProjectionDispatchReasonCodes.PartialRetry);
    }

    /// <inheritdoc/>
    public async Task<DomainProjectionHandlerResult> ProjectAsync(
        ProjectionRequest request,
        string dispatchId,
        CancellationToken cancellationToken)
    {
        DomainProjectionHandlerResult result = await ProjectCoreAsync(request, dispatchId, cancellationToken)
            .ConfigureAwait(false);
        RecordPublicationOutcome(result);
        return result;
    }

    private async Task<DomainProjectionHandlerResult> ProjectCoreAsync(
        ProjectionRequest request,
        string dispatchId,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentException.ThrowIfNullOrWhiteSpace(dispatchId);
        cancellationToken.ThrowIfCancellationRequested();

        if (!string.Equals(request.Domain, Domain, StringComparison.Ordinal))
        {
            return DomainProjectionHandlerResult.Failed(ProjectionDispatchReasonCodes.UnsupportedRoute);
        }

        // Both entry points reject an empty slice the same way: PrepareRebuildAsync throws a typed rejection,
        // so immediate dispatch must not quietly rely on the freshness gate to notice.
        if (request.Events is not { Length: > 0 })
        {
            return await RejectObservedInputAsync(request, dispatchId, cancellationToken).ConfigureAwait(false);
        }

        IReadOnlyList<ConversationProjectionEventRecord> events;
        try
        {
            events = ConversationProjectionEventDecoder.Decode(request.Events);
        }
        catch (Exception exception) when (exception is ArgumentException or JsonException)
        {
            return await RejectObservedInputAsync(request, dispatchId, cancellationToken).ConfigureAwait(false);
        }

        if (events.All(static record => record.Event is ConversationProjectionPositionOnlyEvent))
        {
            // Nothing to publish, but a missing identity or invalid time is still rejected before deduplication.
            return ConversationProjectionMaterializer.HasContradictoryReplayInput(
                    new TenantId(request.TenantId), new ConversationId(request.AggregateId), events)
                ? await RejectObservedInputAsync(request, dispatchId, cancellationToken).ConfigureAwait(false)
                : DomainProjectionHandlerResult.Completed();
        }

        string requestFingerprint = ComputeRequestFingerprint(request);

        // The clock is read only for the generation instant (ProjectionGeneratedAt); replay identity, the replay
        // anchor and the replay-state hash come from the validated events alone.
        DateTimeOffset candidateGeneratedAt = _timeProvider.GetUtcNow();
        try
        {
            ConversationProjectedReadModels candidate = Materialize(request, events, candidateGeneratedAt);
            if (!AllowsPersistence(candidate.Detail.Freshness)
                || !AllowsPersistence(candidate.Summary.Freshness))
            {
                return await RejectObservedInputAsync(request, dispatchId, cancellationToken).ConfigureAwait(false);
            }
        }
        catch (Exception exception) when (exception is ArgumentException or JsonException)
        {
            return await RejectObservedInputAsync(request, dispatchId, cancellationToken).ConfigureAwait(false);
        }

        try
        {
            // An old implicit classification has a different stable subset. Never reopen its proof,
            // recreate an expired ledger or recover writes as an implicit format migration.
            if (await HasImplicitScoringGenerationAsync(request, dispatchId, cancellationToken).ConfigureAwait(false))
            {
                return DomainProjectionHandlerResult.Failed(ProjectionDispatchReasonCodes.UnsupportedCapability);
            }
            await _resolution.RecoverWritesAsync(new TenantId(request.TenantId),
                new ConversationId(request.AggregateId), cancellationToken).ConfigureAwait(false);
            ConversationResolutionGeneration? originalGeneration = await _resolution.RecoverGenerationAsync(
                new TenantId(request.TenantId), new ConversationId(request.AggregateId), dispatchId,
                requestFingerprint, cancellationToken).ConfigureAwait(false);
            candidateGeneratedAt = originalGeneration?.Freshness.ProjectionGeneratedAt ?? candidateGeneratedAt;
            ConversationProjectionDispatchLedger ledger = await AcquireDispatchAsync(
                request,
                dispatchId,
                requestFingerprint,
                candidateGeneratedAt,
                originalGeneration,
                cancellationToken).ConfigureAwait(false);
            if (originalGeneration is not null && ledger.NativeAdmission != originalGeneration.NativeAdmission)
                throw new ArgumentException("The original generation admission decision changed.");
            ConversationProjectedReadModels models = Materialize(
                request,
                events,
                ledger.ProjectionGeneratedAt) with
            {
                DispatchId = dispatchId,
                NativeAdmission = ledger.NativeAdmission,
                NativeSourceProof = ledger.NativeAdmission is { } admission ? admission.AdmittedProof : originalGeneration?.NativeSourceProof,
                SourceHeadSequence = originalGeneration is null ? request.Events.LastOrDefault()?.SequenceNumber : originalGeneration.SourceHeadSequence,
                SourceHeadMessageId = originalGeneration is null ? request.Events.LastOrDefault()?.MessageId : originalGeneration.SourceHeadMessageId,
            };
            // A completed ledger is only a completion if the generation it describes is still readable. The
            // ledger lives under a third key family, so derived-state deletion or a store rollback can leave it
            // behind after both read-model keys are gone. Reporting Completed from the ledger alone would then
            // claim a durable generation no reader can observe; re-persisting instead converges idempotently.
            if (ledger.Status == ConversationProjectionDispatchStatus.Completed
                && await GenerationIsDurableAsync(models, ledger, cancellationToken, requireCompletedProof: true).ConfigureAwait(false))
            {
                return DomainProjectionHandlerResult.Completed();
            }

            if (!AllowsPersistence(models.Detail.Freshness)
                || !AllowsPersistence(models.Summary.Freshness))
            {
                return DomainProjectionHandlerResult.Failed(ProjectionDispatchReasonCodes.HandlerFailure);
            }

            ConversationResolutionMetadataReadModel metadata = ConversationResolutionMetadataReadModel.From(models, requestFingerprint);
            await _resolution.MarkPendingAsync(metadata, cancellationToken).ConfigureAwait(false);
            await _writer.MarkGenerationPendingAsync(models, cancellationToken).ConfigureAwait(false);
            await _writer.PersistGenerationAsync(models, cancellationToken).ConfigureAwait(false);

            // Both keys are durable at this point. Completion is independent of caller cancellation so a late
            // disconnect cannot strand a correct generation, but it is still bounded by the delivery lease.
            using CancellationTokenSource completionTimeout =
                new(_completionTimeout, _timeProvider);
            await _resolution.WriteMetadataAsync(metadata, completionTimeout.Token).ConfigureAwait(false);
            if (!await CompleteResolutionGenerationAsync(models, ledger, completionTimeout.Token).ConfigureAwait(false))
            {
                return DomainProjectionHandlerResult.Retryable(ProjectionDispatchReasonCodes.PartialRetry);
            }

            await CompleteDispatchAsync(ledger, completionTimeout.Token).ConfigureAwait(false);
            return DomainProjectionHandlerResult.Completed();
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (OperationCanceledException)
        {
            return DomainProjectionHandlerResult.Retryable(ProjectionDispatchReasonCodes.PartialRetry);
        }
        catch (ArgumentException)
        {
            return DomainProjectionHandlerResult.Failed(ProjectionDispatchReasonCodes.HandlerFailure);
        }
        catch (InvalidOperationException)
        {
            return DomainProjectionHandlerResult.Retryable(ProjectionDispatchReasonCodes.PartialRetry);
        }
        catch (Exception)
        {
            return DomainProjectionHandlerResult.Indeterminate(ProjectionDispatchReasonCodes.HandlerFailure);
        }
    }

    private void RecordPublicationOutcome(DomainProjectionHandlerResult result)
    {
        if (result.Status is ProjectionDispatchStatus.Completed or ProjectionDispatchStatus.AlreadyCompleted)
        {
            return;
        }

        RecordPublicationFailureReason(result.ReasonCode);
    }

    private void RecordPublicationFailureReason(string? reasonCode)
    {
        if (_telemetry is null)
        {
            return;
        }

        ConversationPublicationFailureClass failureClass = reasonCode switch
        {
            ProjectionDispatchReasonCodes.UnsupportedRoute or ProjectionDispatchReasonCodes.UnsupportedCapability
                => ConversationPublicationFailureClass.UnsupportedSchema,
            ProjectionDispatchReasonCodes.DeliveryIdentityConflict
                => ConversationPublicationFailureClass.ReplayRequired,
            _ => ConversationPublicationFailureClass.TransientFailure,
        };

        try
        {
            _telemetry.RecordPublicationFailure(failureClass, Guid.NewGuid().ToString("N")[..8]);
        }
        catch (Exception)
        {
            // A telemetry provider may throw after recording the counter. Never retry or mask the projection outcome.
        }
    }

    private async Task<DomainProjectionHandlerResult> RejectObservedInputAsync(
        ProjectionRequest request, string dispatchId, CancellationToken cancellationToken)
    {
        long observed = request.Events?.Where(static item => item is not null).Select(static item => item.SequenceNumber)
            .DefaultIfEmpty(0).Max() ?? 0;
        try
        {
            await _resolution.InvalidateAsync(new TenantId(request.TenantId), new ConversationId(request.AggregateId),
                observed, dispatchId, cancellationToken).ConfigureAwait(false);
            return DomainProjectionHandlerResult.Failed(ProjectionDispatchReasonCodes.HandlerFailure);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { throw; }
        catch (Exception) { return DomainProjectionHandlerResult.Retryable(ProjectionDispatchReasonCodes.PartialRetry); }
    }

    /// <inheritdoc/>
    public async Task<DomainProjectionRebuildPlan> PrepareRebuildAsync(
        ProjectionRequest request,
        string operationId,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentException.ThrowIfNullOrWhiteSpace(operationId);
        cancellationToken.ThrowIfCancellationRequested();
        if (!string.Equals(request.Domain, Domain, StringComparison.Ordinal))
        {
            RecordPublicationFailureReason(ProjectionDispatchReasonCodes.UnsupportedRoute);
            throw new ArgumentException("The projection route is not supported.", nameof(request));
        }

        try
        {
            return await PrepareRebuildCoreAsync(request, operationId, cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (DomainProjectionRebuildRejectedException rejected)
        {
            RecordPublicationFailureReason(rejected.ReasonCode);
            throw;
        }
        catch (Exception)
        {
            RecordPublicationFailureReason(ProjectionDispatchReasonCodes.HandlerFailure);
            throw;
        }
    }

    private async Task<DomainProjectionRebuildPlan> PrepareRebuildCoreAsync(
        ProjectionRequest request,
        string operationId,
        CancellationToken cancellationToken)
    {
        if (request.Events is not { Length: > 0 })
        {
            throw new DomainProjectionRebuildRejectedException(ProjectionDispatchReasonCodes.HandlerFailure);
        }

        IReadOnlyList<ConversationProjectionEventRecord> events;
        try
        {
            events = ConversationProjectionEventDecoder.Decode(request.Events);
        }
        catch (Exception exception) when (exception is ArgumentException or JsonException)
        {
            throw new DomainProjectionRebuildRejectedException(ProjectionDispatchReasonCodes.HandlerFailure);
        }

        string requestFingerprint = ComputeRequestFingerprint(request);
        if (await HasImplicitScoringGenerationAsync(request, operationId, cancellationToken).ConfigureAwait(false))
        {
            throw new DomainProjectionRebuildRejectedException(ProjectionDispatchReasonCodes.UnsupportedCapability);
        }
        ReadModelEntry<ConversationProjectionDispatchLedger> persistedLedger = await _store
            .GetAsync<ConversationProjectionDispatchLedger>(
                _storeOptions.StateStoreName,
                ConversationProjectionReadModelKeys.DispatchLedgerKey(operationId),
                cancellationToken)
            .ConfigureAwait(false);
        ConversationProjectionDispatchLedger? existingLedger = persistedLedger.Value;
        if (existingLedger is not null)
        {
            try
            {
                _ = ValidateDispatchIdentity(existingLedger, request, operationId, requestFingerprint);
            }
            catch (ArgumentException)
            {
                throw new DomainProjectionRebuildRejectedException(ProjectionDispatchReasonCodes.DeliveryIdentityConflict);
            }
        }

        ConversationResolutionGeneration? originalGeneration = await _resolution.RecoverGenerationAsync(new TenantId(request.TenantId),
            new ConversationId(request.AggregateId), operationId, requestFingerprint, cancellationToken).ConfigureAwait(false);
        // The clock only supplies a first generation instant (ProjectionGeneratedAt); the rebuilt replay state,
        // anchor and hash do not depend on it.
        ConversationProjectedReadModels models = Materialize(
            request, events, existingLedger?.ProjectionGeneratedAt ?? originalGeneration?.Freshness.ProjectionGeneratedAt
                ?? _timeProvider.GetUtcNow()) with
        {
            DispatchId = operationId,
            NativeAdmission = existingLedger is not null ? existingLedger.NativeAdmission
                : originalGeneration is not null ? originalGeneration.NativeAdmission : request.NativeSourceProof is null ? null : new(request.NativeSourceProof, request.VerifiedNativeSourceProof),
            NativeSourceProof = existingLedger is not null ? existingLedger.NativeAdmission?.AdmittedProof ?? (existingLedger.NativeAdmission is null ? originalGeneration?.NativeSourceProof : null)
                : originalGeneration is not null ? originalGeneration.NativeSourceProof : request.VerifiedNativeSourceProof,
            SourceHeadSequence = originalGeneration is null ? request.Events.LastOrDefault()?.SequenceNumber : originalGeneration.SourceHeadSequence,
            SourceHeadMessageId = originalGeneration is null ? request.Events.LastOrDefault()?.MessageId : originalGeneration.SourceHeadMessageId,
        };

        if (!AllowsPersistence(models.Detail.Freshness)
            || !AllowsPersistence(models.Summary.Freshness))
        {
            throw new DomainProjectionRebuildRejectedException(ProjectionDispatchReasonCodes.HandlerFailure);
        }

        ReadModelEntry<ConversationProjectedReadModels> persistedDetail = await _store
            .GetAsync<ConversationProjectedReadModels>(
                _storeOptions.StateStoreName,
                ConversationProjectionReadModelKeys.ConversationKey(models.Summary.TenantId, models.Summary.ConversationId),
                cancellationToken)
            .ConfigureAwait(false);
        ReadModelEntry<ConversationProjectionIndexReadModel> persistedIndex = await _store
            .GetAsync<ConversationProjectionIndexReadModel>(
                _storeOptions.StateStoreName,
                ConversationProjectionReadModelKeys.TenantIndexKey(models.Summary.TenantId),
                cancellationToken)
            .ConfigureAwait(false);
        // Current SDK rebuild coexistence with the legacy IDomainProjectionHandler uses a default marker:
        // no retained rich manifest or owner-selection manifest is attached. Keep that enrollment unchanged;
        // the read proof may participate in this content-free atomic visibility protocol only.
        ConversationResolutionMetadataReadModel metadata = ConversationResolutionMetadataReadModel.From(models, requestFingerprint);
        ReadModelEntry<ConversationResolutionMetadataReadModel> persistedMetadata = await _store
            .GetAsync<ConversationResolutionMetadataReadModel>(_storeOptions.StateStoreName,
                ConversationProjectionReadModelKeys.ResolutionMetadataKey(metadata.TenantId, metadata.ConversationId), cancellationToken)
            .ConfigureAwait(false);
        ReadModelEntry<ConversationResolutionMetadataProof> persistedProof = await _store
            .GetAsync<ConversationResolutionMetadataProof>(_storeOptions.StateStoreName,
                ConversationProjectionReadModelKeys.ResolutionProofKey(metadata.TenantId, metadata.ConversationId), cancellationToken)
            .ConfigureAwait(false);
        var persistedFence = await _store.GetAsync<ConversationResolutionMetadataProof>(
            _storeOptions.StateStoreName,
            ConversationProjectionReadModelKeys.ResolutionFenceKey(metadata.TenantId, metadata.ConversationId), cancellationToken).ConfigureAwait(false);
        ConversationResolutionGeneration generation = ConversationResolutionGeneration.From(metadata, false);
        if ((persistedProof.Value?.Barrier is { } barrier && ConversationProjectionReadModelWriter.CompareGeneration(
                generation.Freshness.LastAppliedEventPosition, generation.DispatchId, barrier.Position, barrier.DispatchId)
                    < (barrier.RequiresNewerGeneration ? 1 : 0))
            || (persistedProof.Value?.Current is { } currentProof && currentProof.CompareTo(generation) > 0)
            || (persistedFence.Value?.Current is { } currentFence && currentFence.CompareTo(generation) > 0)
            || (persistedMetadata.Value is not null && ConversationResolutionGeneration.From(persistedMetadata.Value, false).CompareTo(generation) > 0)
            || (persistedDetail.Value is not null
                && ConversationProjectionReadModelWriter.CompareGeneration(
                    persistedDetail.Value.Summary.Freshness.LastAppliedEventPosition, persistedDetail.Value.DispatchId,
                    models.Summary.Freshness.LastAppliedEventPosition, models.DispatchId) > 0))
        {
            throw new DomainProjectionRebuildRejectedException(ProjectionDispatchReasonCodes.PartialRetry);
        }

        ConversationResolutionMetadataProof rebuiltProof = ConversationResolutionMetadataPersistence
            .MergePending(persistedProof.Value, generation) with { Current = generation };
        // Rebuilding one conversation replaces the whole index value, so every sibling must survive it intact.
        // Foreign-tenant rows and duplicate entries are sanitized because they are corruption; a sibling whose
        // dispatch reference does not currently match its summary is mid-flight, not corrupt, and dropping it
        // would delete a live conversation from every page. Per-row verification withholds such a row at read
        // time without this plan having to destroy it.
        Dictionary<string, ConversationSummaryProjectionV1> retained = (persistedIndex.Value?.Summaries ?? [])
            .Where(summary => summary.TenantId == models.Summary.TenantId)
            .Where(summary => summary.ConversationId != models.Summary.ConversationId)
            .GroupBy(summary => summary.ConversationId.Value, StringComparer.Ordinal)
            .Select(static group => group.Skip(1).Any()
                // Duplicate rows are corruption; the survivor is chosen from replay facts only (position, then a
                // clock-free canonical identity), never from the generation clock.
                ? group
                    .OrderByDescending(summary => summary.Freshness.LastAppliedEventPosition)
                    .ThenBy(summary => ConversationReplayState.SummaryIdentity(summary), StringComparer.Ordinal)
                    .First()
                : group.First())
            .ToDictionary(summary => summary.ConversationId.Value, StringComparer.Ordinal);
        Dictionary<string, ConversationProjectionDispatchReference> dispatches = new(StringComparer.Ordinal);
        Dictionary<string, ConversationProjectionDispatchReference> unverifiedDispatches = new(StringComparer.Ordinal);
        foreach ((string conversationId, ConversationProjectionDispatchReference reference)
            in persistedIndex.Value?.Dispatches ?? new Dictionary<string, ConversationProjectionDispatchReference>(StringComparer.Ordinal))
        {
            if (string.Equals(conversationId, models.Summary.ConversationId.Value, StringComparison.Ordinal)
                || string.IsNullOrWhiteSpace(conversationId)
                || string.IsNullOrWhiteSpace(reference.DispatchId))
            {
                continue;
            }

            if (retained.ContainsKey(conversationId))
            {
                dispatches[conversationId] = reference;
                continue;
            }

            unverifiedDispatches[conversationId] = reference;
        }

        IReadOnlyDictionary<string, ConversationProjectionDispatchLedger?> siblingLedgers =
            await BulkReadSiblingLedgersAsync(unverifiedDispatches.Values, cancellationToken).ConfigureAwait(false);
        foreach ((string conversationId, ConversationProjectionDispatchReference reference) in unverifiedDispatches)
        {
            // A reference without a summary is either an accepted sibling mid-dispatch or corrupt debris.
            // Prove its tenant/conversation binding from its ledger before retaining it in the replacement
            // index; dropping a valid pending reference makes that accepted conversation invisible forever.
            ConversationProjectionDispatchLedger? siblingLedger = siblingLedgers[
                ConversationProjectionReadModelKeys.DispatchLedgerKey(reference.DispatchId)];
            if (siblingLedger is not null
                && string.Equals(siblingLedger.DispatchId, reference.DispatchId, StringComparison.Ordinal)
                && siblingLedger.TenantId == models.Summary.TenantId
                && string.Equals(siblingLedger.ConversationId.Value, conversationId, StringComparison.Ordinal))
            {
                dispatches[conversationId] = reference;
            }
        }

        retained[models.Summary.ConversationId.Value] = models.Summary;
        dispatches[models.Summary.ConversationId.Value] = new(
            operationId,
            models.Summary.Freshness.LastAppliedEventPosition);

        // The writer authors the replacement index: it keeps the lifecycle header (an absent or version 1 index
        // becomes Rebuilding, never Ready) and never lowers a watermark, inside this plan's one index write.
        ConversationProjectionIndexReadModel index = ConversationProjectionReadModelWriter.PlanRebuildIndex(
            persistedIndex.Value,
            retained.Values,
            dispatches);
        ConversationProjectionDispatchLedger completedLedger = existingLedger is null
            ? new(
                operationId,
                requestFingerprint,
                models.Summary.TenantId,
                models.Summary.ConversationId,
                models.Summary.Freshness.ProjectionGeneratedAt,
                ConversationProjectionDispatchStatus.Completed) { NativeAdmission = models.NativeAdmission }
            : existingLedger with { Status = ConversationProjectionDispatchStatus.Completed };

        ConversationResolutionNativeSelection? nativeSelection = ConversationResolutionNativeSelection.From(metadata, operationId, rebuild: true);
        var priorSelection = await _store.GetAsync<ConversationResolutionNativeSelection>(
            _storeOptions.StateStoreName,
            ConversationProjectionReadModelKeys.ResolutionSelectionKey(metadata.TenantId, metadata.ConversationId), cancellationToken).ConfigureAwait(false);
        List<ReadModelBatchOperation> nativeOperations = nativeSelection is null ? [] :
            [ReadModelBatchOperation.Write(ConversationProjectionReadModelKeys.ResolutionSelectionKey(metadata.TenantId, metadata.ConversationId),
                nativeSelection, WriteConcurrency(priorSelection))];
        return new DomainProjectionRebuildPlan(
            _storeOptions.StateStoreName,
            [
                // Install the outer gate first. The native SDK exposes no ETag for an envelope, so the
                // narrow reader withholds from the first install until this generation is compacted.
                ReadModelBatchOperation.Write(
                    ConversationProjectionReadModelKeys.ResolutionProofKey(metadata.TenantId, metadata.ConversationId),
                    rebuiltProof, WriteConcurrency(persistedProof)),
                ReadModelBatchOperation.Write(
                    ConversationProjectionReadModelKeys.ResolutionMetadataKey(metadata.TenantId, metadata.ConversationId),
                    metadata, WriteConcurrency(persistedMetadata)),
                ReadModelBatchOperation.Write(
                    ConversationProjectionReadModelKeys.ConversationKey(models.Summary.TenantId, models.Summary.ConversationId),
                    models, WriteConcurrency(persistedDetail)),
                ReadModelBatchOperation.Write(
                    ConversationProjectionReadModelKeys.TenantIndexKey(models.Summary.TenantId),
                    index, WriteConcurrency(persistedIndex)),
                ReadModelBatchOperation.Write(
                    ConversationProjectionReadModelKeys.DispatchLedgerKey(operationId),
                    completedLedger, WriteConcurrency(persistedLedger), _ledgerTimeToLive),
                ReadModelBatchOperation.Write(
                    ConversationProjectionReadModelKeys.ResolutionFenceKey(metadata.TenantId, metadata.ConversationId),
                    rebuiltProof, WriteConcurrency(persistedFence)),
                .. nativeOperations,
            ]);
    }

    private ConversationProjectedReadModels Materialize(
        ProjectionRequest request,
        IReadOnlyList<ConversationProjectionEventRecord> events,
        DateTimeOffset projectionGeneratedAt)
        => _materializer.Project(
            new TenantId(request.TenantId),
            new ConversationId(request.AggregateId),
            events,
            projectionGeneratedAt,
            DefaultStaleAfter,
            isRebuilding: false,
            metadataWriteFailed: false) with
        {
            NativeSourceProof = request.VerifiedNativeSourceProof,
            SourceHeadSequence = request.Events.LastOrDefault()?.SequenceNumber,
            SourceHeadMessageId = request.Events.LastOrDefault()?.MessageId,
        };

    private async Task<ConversationProjectionDispatchLedger> AcquireDispatchAsync(
        ProjectionRequest request,
        string dispatchId,
        string requestFingerprint,
        DateTimeOffset projectionGeneratedAt,
        ConversationResolutionGeneration? originalGeneration,
        CancellationToken cancellationToken)
    {
        string ledgerKey = ConversationProjectionReadModelKeys.DispatchLedgerKey(dispatchId);
        for (int attempt = 0; attempt < DispatchLedgerRetryCount; attempt++)
        {
            ReadModelEntry<ConversationProjectionDispatchLedger> entry = await _store
                .GetAsync<ConversationProjectionDispatchLedger>(
                    _storeOptions.StateStoreName,
                    ledgerKey,
                    cancellationToken)
                .ConfigureAwait(false);
            if (entry.Value is not null)
            {
                return ValidateDispatchIdentity(entry.Value, request, dispatchId, requestFingerprint);
            }

            ConversationProjectionDispatchLedger pending = new(
                dispatchId,
                requestFingerprint,
                new TenantId(request.TenantId),
                new ConversationId(request.AggregateId),
                projectionGeneratedAt,
                ConversationProjectionDispatchStatus.Pending)
            { NativeAdmission = originalGeneration is not null ? originalGeneration.NativeAdmission
                : request.NativeSourceProof is null ? null : new(request.NativeSourceProof, request.VerifiedNativeSourceProof) };
            IReadModelExpiringStore expiringStore = _expiringStore
                ?? throw new InvalidOperationException("The read-model store does not support expiring dispatch ledgers.");
            if (await expiringStore.TrySaveWithTimeToLiveAsync(
                    _storeOptions.StateStoreName,
                    ledgerKey,
                    pending,
                    string.Empty,
                    _ledgerTimeToLive,
                    cancellationToken)
                .ConfigureAwait(false))
            {
                return pending;
            }

            // Yield between attempts. A tight read/compare-and-set loop burns the whole budget in microseconds
            // under contention, turning a condition that would resolve on its own into a retry storm.
            await BackoffAsync(attempt, cancellationToken).ConfigureAwait(false);
        }

        throw new InvalidOperationException("The projection dispatch ledger concurrency budget was exhausted.");
    }

    private async Task CompleteDispatchAsync(
        ConversationProjectionDispatchLedger ledger,
        CancellationToken cancellationToken)
    {
        string ledgerKey = ConversationProjectionReadModelKeys.DispatchLedgerKey(ledger.DispatchId);
        for (int attempt = 0; attempt < DispatchLedgerRetryCount; attempt++)
        {
            ReadModelEntry<ConversationProjectionDispatchLedger> entry = await _store
                .GetAsync<ConversationProjectionDispatchLedger>(
                    _storeOptions.StateStoreName,
                    ledgerKey,
                    cancellationToken)
                .ConfigureAwait(false);
            ConversationProjectionDispatchLedger current = entry.Value
                ?? throw new InvalidOperationException("The projection dispatch ledger disappeared before completion.");
            ValidateCompletionIdentity(ledger, current);
            if (current.Status == ConversationProjectionDispatchStatus.Completed)
            {
                return;
            }

            ConversationProjectionDispatchLedger completed = current with
            {
                Status = ConversationProjectionDispatchStatus.Completed,
            };
            IReadModelExpiringStore expiringStore = _expiringStore
                ?? throw new InvalidOperationException("The read-model store does not support expiring dispatch ledgers.");
            if (await expiringStore.TrySaveWithTimeToLiveAsync(
                    _storeOptions.StateStoreName,
                    ledgerKey,
                    completed,
                    entry.ETag ?? string.Empty,
                    _ledgerTimeToLive,
                    cancellationToken)
                .ConfigureAwait(false))
            {
                return;
            }

            await BackoffAsync(attempt, cancellationToken).ConfigureAwait(false);
        }

        throw new InvalidOperationException("The projection dispatch completion concurrency budget was exhausted.");
    }

    private async Task<IReadOnlyDictionary<string, ConversationProjectionDispatchLedger?>> BulkReadSiblingLedgersAsync(
        IEnumerable<ConversationProjectionDispatchReference> references,
        CancellationToken cancellationToken)
    {
        string[] keys = [.. references
            .Select(static reference => ConversationProjectionReadModelKeys.DispatchLedgerKey(reference.DispatchId))
            .Distinct(StringComparer.Ordinal)];
        if (keys.Length == 0)
        {
            return new Dictionary<string, ConversationProjectionDispatchLedger?>(StringComparer.Ordinal);
        }

        if (_store is not IReadModelBulkStore bulkStore)
        {
            throw new InvalidOperationException("The configured read-model store does not support bounded bulk reads.");
        }

        var values = new Dictionary<string, ConversationProjectionDispatchLedger?>(keys.Length, StringComparer.Ordinal);
        foreach (string[] chunk in keys.Chunk(BulkReadChunkSize))
        {
            HashSet<string> requested = new(chunk, StringComparer.Ordinal);
            IReadOnlyList<ReadModelBulkEntry<ConversationProjectionDispatchLedger>> entries = await bulkStore
                .GetManyAsync<ConversationProjectionDispatchLedger>(
                    _storeOptions.StateStoreName,
                    chunk,
                    BulkReadParallelism,
                    cancellationToken)
                .ConfigureAwait(false);
            if (entries.Count != chunk.Length
                || entries.Select(static item => item.Key).Distinct(StringComparer.Ordinal).Count() != entries.Count)
            {
                throw new InvalidOperationException("The sibling dispatch-ledger bulk read returned an invalid result set.");
            }

            foreach (ReadModelBulkEntry<ConversationProjectionDispatchLedger> entry in entries)
            {
                if (!requested.Contains(entry.Key))
                {
                    throw new InvalidOperationException("The sibling dispatch-ledger bulk read returned an unrequested key.");
                }

                values[entry.Key] = entry.Value;
            }
        }

        if (values.Count != keys.Length)
        {
            throw new InvalidOperationException("The sibling dispatch-ledger bulk read omitted a requested key.");
        }

        return values;
    }

    private static void ValidateCompletionIdentity(
        ConversationProjectionDispatchLedger expected,
        ConversationProjectionDispatchLedger current)
    {
        if (!Enum.IsDefined(current.Status)
            || current.Status is not (ConversationProjectionDispatchStatus.Pending
                or ConversationProjectionDispatchStatus.Completed)
            || !string.Equals(current.DispatchId, expected.DispatchId, StringComparison.Ordinal)
            || !string.Equals(current.RequestFingerprint, expected.RequestFingerprint, StringComparison.Ordinal)
            || current.TenantId != expected.TenantId
            || current.ConversationId != expected.ConversationId
            || current.ProjectionGeneratedAt.UtcTicks != expected.ProjectionGeneratedAt.UtcTicks)
        {
            throw new ArgumentException("The projection dispatch ledger changed identity before completion.", nameof(current));
        }
        if (current.NativeAdmission != expected.NativeAdmission)
            throw new ArgumentException("The original native admission decision changed before completion.", nameof(current));
    }

    private static Task BackoffAsync(int attempt, CancellationToken cancellationToken)
        => Task.Delay(
            TimeSpan.FromMilliseconds(DispatchLedgerBackoffMilliseconds * (attempt + 1)),
            cancellationToken);

    /// <summary>
    /// Binds a stable dispatch identity to <b>what</b> is being projected, not to how one delivery happened to
    /// be shaped.
    /// </summary>
    /// <remarks>
    /// For legacy unhinted input, correlation identifiers, message identifiers, user identifiers and backfilled global positions
    /// legitimately differ between two deliveries of the same dispatch. Hashing the whole serialized request
    /// would treat those differences as identity reuse and fail the dispatch terminally. The fingerprint
    /// therefore covers the route, tenant, aggregate, and each event's sequence, type and payload, plus the
    /// event timestamp only for a position-only event whose timestamp changes materialized freshness.
    /// <para>
    /// That extra segment is safe under at-least-once delivery because the hashed value is the event's
    /// persisted stream timestamp, not a per-delivery stamp: it is carried from the stored envelope
    /// (<c>ProjectionEventWireBuilder</c> populates <c>ProjectionEventDto.Timestamp</c> from
    /// <c>envelope.Timestamp</c>), so a redelivery of the same event reproduces the same value and converges.
    /// A per-delivery timestamp must never enter this fingerprint.
    /// </para>
    /// Hinted native input instead binds every exact event field with length-prefixed segments, including
    /// timestamp offset. Its first durable admission decision remains separate from this input identity.
    /// </remarks>
    private static string ComputeRequestFingerprint(ProjectionRequest request)
    {
        using IncrementalHash hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        AppendFingerprintSegment(hash, request.Domain);
        AppendFingerprintSegment(hash, request.TenantId);
        AppendFingerprintSegment(hash, request.AggregateId);
        foreach (ProjectionEventDto evt in request.Events ?? [])
        {
            if (request.NativeSourceProof is not null)
            {
                AppendNativeFingerprintSegment(hash, "native-input-v1");
                AppendNativeFingerprintSegment(hash, evt.SequenceNumber.ToString(CultureInfo.InvariantCulture));
                AppendNativeFingerprintSegment(hash, evt.EventTypeName);
                AppendNativeFingerprintSegment(hash, evt.SerializationFormat);
                AppendNativeFingerprintSegment(hash, evt.Payload?.Length.ToString(CultureInfo.InvariantCulture));
            }
            else
            {
                AppendFingerprintSegment(hash, evt.SequenceNumber.ToString(CultureInfo.InvariantCulture));
                AppendFingerprintSegment(hash, evt.EventTypeName);
                AppendFingerprintSegment(hash, evt.SerializationFormat);
            }
            if (ConversationProjectionEventDecoder.IsPositionOnlyEventType(evt.EventTypeName))
            {
                AppendFingerprintSegment(hash, evt.Timestamp.UtcTicks.ToString(CultureInfo.InvariantCulture));
            }

            hash.AppendData(evt.Payload ?? []);
            hash.AppendData(FingerprintSeparator);
            if (request.NativeSourceProof is not null)
            {
                AppendNativeFingerprintSegment(hash, evt.Timestamp.ToString("O", CultureInfo.InvariantCulture));
                AppendNativeFingerprintSegment(hash, evt.MessageId);
                AppendNativeFingerprintSegment(hash, evt.CorrelationId);
                AppendNativeFingerprintSegment(hash, evt.UserId);
                AppendNativeFingerprintSegment(hash, evt.GlobalPosition.ToString(CultureInfo.InvariantCulture));
                AppendNativeFingerprintSegment(hash, evt.MetadataVersion?.ToString(CultureInfo.InvariantCulture));
                AppendNativeFingerprintSegment(hash, evt.StoredPayloadVersion?.ToString(CultureInfo.InvariantCulture));
                AppendNativeFingerprintSegment(hash, evt.EffectivePayload?.Length.ToString(CultureInfo.InvariantCulture));
                hash.AppendData(evt.EffectivePayload ?? []);
                AppendNativeFingerprintSegment(hash, evt.StoredDigest?.Length.ToString(CultureInfo.InvariantCulture));
                hash.AppendData(evt.StoredDigest ?? []);
            }
        }

        if (request.NativeSourceProof is { } nativeProof)
        {
            AppendFingerprintSegment(hash, "sdk-native-source-v1");
            hash.AppendData(JsonSerializer.SerializeToUtf8Bytes(nativeProof, JsonSerializerOptions.Web));
        }
        return Convert.ToHexStringLower(hash.GetHashAndReset());
    }

    private static void AppendFingerprintSegment(IncrementalHash hash, string? value)
    {
        hash.AppendData(Encoding.UTF8.GetBytes(value ?? string.Empty));
        hash.AppendData(FingerprintSeparator);
    }

    private static void AppendNativeFingerprintSegment(IncrementalHash hash, string? value)
    {
        Span<byte> length = stackalloc byte[4];
        System.Buffers.Binary.BinaryPrimitives.WriteInt32LittleEndian(length, value is null ? -1 : Encoding.UTF8.GetByteCount(value));
        hash.AppendData(length);
        if (value is not null) hash.AppendData(Encoding.UTF8.GetBytes(value));
    }

    /// <summary>
    /// Gets a value indicating whether a materialization may be persisted under this freshness.
    /// </summary>
    /// <remarks>
    /// Staleness is a read-time trust signal describing how far behind a projection is; it is not a reason to
    /// refuse to write. Gating persistence on <c>!IsStale</c> would make replay or rebuild of any conversation
    /// whose newest event is older than <see cref="DefaultStaleAfter"/> permanently impossible — which is
    /// exactly what full replay exists to do — and would make any projection outage longer than that threshold
    /// unrecoverable. Gaps, out-of-order delivery, unsupported versions, contradictory metadata and
    /// never-created aggregates still block, because those describe a materialization that is wrong rather
    /// than merely late.
    /// </remarks>
    private static bool AllowsPersistence(ProjectionFreshnessV1 freshness)
        => (freshness.FreshnessState == ProjectionTrustState.Current
                || freshness.FreshnessState == ProjectionTrustState.Stale)
            && (freshness.ReasonCode == ProjectionFreshnessReasonCode.Current
                || freshness.ReasonCode == ProjectionFreshnessReasonCode.StaleThresholdExceeded);

    /// <summary>Refuses old implicitly classified output before any producer mutation of the stable dispatch.</summary>
    private async Task<bool> HasImplicitScoringGenerationAsync(
        ProjectionRequest request, string dispatchId, CancellationToken cancellationToken)
    {
        var existing = await _store.GetAsync<ConversationResolutionMetadataReadModel>(
            _storeOptions.StateStoreName,
            ConversationProjectionReadModelKeys.ResolutionMetadataKey(new TenantId(request.TenantId),
                new ConversationId(request.AggregateId)), cancellationToken).ConfigureAwait(false);
        return existing.Value is { IsLabelComplete: true, LabelPurpose: null } generation
            && generation.DispatchId == dispatchId;
    }

    private async Task<bool> GenerationIsDurableAsync(
        ConversationProjectedReadModels expected,
        ConversationProjectionDispatchLedger ledger,
        CancellationToken cancellationToken,
        bool requireCompletedProof = false)
    {
        TenantId tenantId = expected.Summary.TenantId;
        ConversationId conversationId = expected.Summary.ConversationId;
        ConversationResolutionMetadataReadModel metadata = ConversationResolutionMetadataReadModel.From(expected, ledger.RequestFingerprint);
        var proof = await _store.GetAsync<ConversationResolutionMetadataProof>(
            _storeOptions.StateStoreName,
            ConversationProjectionReadModelKeys.ResolutionProofKey(tenantId, conversationId), cancellationToken).ConfigureAwait(false);
        var fence = await _store.GetAsync<ConversationResolutionMetadataProof>(
            _storeOptions.StateStoreName,
            ConversationProjectionReadModelKeys.ResolutionFenceKey(tenantId, conversationId), cancellationToken).ConfigureAwait(false);
        var storedMetadata = await _store.GetAsync<ConversationResolutionMetadataReadModel>(
            _storeOptions.StateStoreName,
            ConversationProjectionReadModelKeys.ResolutionMetadataKey(tenantId, conversationId), cancellationToken).ConfigureAwait(false);
        if (string.IsNullOrEmpty(proof.ETag) || string.IsNullOrEmpty(fence.ETag) || string.IsNullOrEmpty(storedMetadata.ETag)
            || proof.Value?.Barrier is not null || fence.Value?.Barrier is not null
            || proof.Value?.Current is not { } generation || storedMetadata.Value is null
            || fence.Value?.Current is not { } fencedGeneration
            || !fencedGeneration.Matches(metadata)
            || (requireCompletedProof && (generation.IsPending || fencedGeneration.IsPending))
            || !generation.Matches(metadata) || !generation.Matches(storedMetadata.Value))
        {
            return false;
        }

        ReadModelEntry<ConversationResolutionNativeSelection>? selected = null;
        ConversationResolutionNativeSelection? expectedSelection = ConversationResolutionNativeSelection.From(metadata, ledger.DispatchId);
        if (expectedSelection is not null)
        {
            selected = await _store.GetAsync<ConversationResolutionNativeSelection>(
                _storeOptions.StateStoreName,
                ConversationProjectionReadModelKeys.ResolutionSelectionKey(tenantId, conversationId), cancellationToken).ConfigureAwait(false);
            if (string.IsNullOrEmpty(selected.ETag) || selected.Value?.ProjectionOwner is not { } owner
                || string.IsNullOrWhiteSpace(owner.BatchId)
                || owner.ReceiptProjectionName is not null && owner.ReceiptProjectionName != ReadModelRebuildCompletion.ReceiptProjectionName)
            {
                return false;
            }

            expectedSelection = expectedSelection with
            {
                ProjectionOwner = expectedSelection.ProjectionOwner with
                {
                    BatchId = owner.BatchId,
                    ReceiptProjectionName = owner.ReceiptProjectionName,
                },
            };
            if (selected.Value != expectedSelection)
            {
                return false;
            }

            if (_store is IReadModelOwnerProofStore ownerProofStore)
            {
                // Local receipt verification uses the registered binding; catalog negotiation belongs
                // to the dispatcher. The SDK checks the original batch identity and completed receipt.
                ProjectionOwnerProofResult ownerProof = await ownerProofStore.ReadOwnerProofAsync(
                    new(tenantId.Value, Domain, conversationId.Value, ProjectionType, string.Empty),
                    ConversationResolutionNativeProofRegistration.CreateBinding(_storeOptions), cancellationToken).ConfigureAwait(false);
                if (ownerProof.Proof?.Selection != owner)
                {
                    return false;
                }
            }
        }

        ReadModelEntry<ConversationProjectedReadModels> detail = await _store
            .GetAsync<ConversationProjectedReadModels>(
                _storeOptions.StateStoreName,
                ConversationProjectionReadModelKeys.ConversationKey(tenantId, conversationId),
                cancellationToken)
            .ConfigureAwait(false);
        if (detail.Value is null || string.IsNullOrEmpty(detail.ETag)
            || !string.Equals(detail.Value.DispatchId, ledger.DispatchId, StringComparison.Ordinal)
            || detail.Value.Summary.TenantId != tenantId
            || detail.Value.Detail.TenantId != tenantId
            || detail.Value.Summary.ConversationId != conversationId
            || detail.Value.Detail.ConversationId != conversationId
            || detail.Value.Summary.Freshness != detail.Value.Detail.Freshness
            || detail.Value.NativeSourceProof != expected.NativeSourceProof
            || detail.Value.NativeAdmission != expected.NativeAdmission
            || detail.Value.ResolutionScoringLabel != expected.ResolutionScoringLabel
            || !string.Equals(detail.Value.ReplayStateHash, expected.ReplayStateHash, StringComparison.Ordinal)
            || detail.Value.ReplayAnchorAt?.UtcTicks != expected.ReplayAnchorAt?.UtcTicks
            || detail.Value.Summary.Freshness.ProjectionGeneratedAt.UtcTicks != ledger.ProjectionGeneratedAt.UtcTicks
            || !JsonElement.DeepEquals(
                JsonSerializer.SerializeToElement(detail.Value.Summary),
                JsonSerializer.SerializeToElement(expected.Summary))
            || !JsonElement.DeepEquals(
                JsonSerializer.SerializeToElement(detail.Value.Detail),
                JsonSerializer.SerializeToElement(expected.Detail)))
        {
            return false;
        }

        ReadModelEntry<ConversationProjectionIndexReadModel> index = await _store
            .GetAsync<ConversationProjectionIndexReadModel>(
                _storeOptions.StateStoreName,
                ConversationProjectionReadModelKeys.TenantIndexKey(tenantId),
                cancellationToken)
            .ConfigureAwait(false);
        if (requireCompletedProof)
        {
            var actualLedger = await _store.GetAsync<ConversationProjectionDispatchLedger>(
                _storeOptions.StateStoreName,
                ConversationProjectionReadModelKeys.DispatchLedgerKey(ledger.DispatchId), cancellationToken).ConfigureAwait(false);
            if (actualLedger.Value is not null && (string.IsNullOrEmpty(actualLedger.ETag)
                || actualLedger.Value.Status != ConversationProjectionDispatchStatus.Completed
                || actualLedger.Value.DispatchId != ledger.DispatchId || actualLedger.Value.RequestFingerprint != ledger.RequestFingerprint
                || actualLedger.Value.TenantId != tenantId || actualLedger.Value.ConversationId != conversationId
                || actualLedger.Value.NativeAdmission != ledger.NativeAdmission
                || actualLedger.Value.ProjectionGeneratedAt != generation.Freshness.ProjectionGeneratedAt))
            {
                return false;
            }
        }

        var confirmedProof = await _store.GetAsync<ConversationResolutionMetadataProof>(
            _storeOptions.StateStoreName,
            ConversationProjectionReadModelKeys.ResolutionProofKey(tenantId, conversationId), cancellationToken).ConfigureAwait(false);
        ReadModelEntry<ConversationResolutionNativeSelection>? confirmedSelection = selected is null ? null
            : await _store.GetAsync<ConversationResolutionNativeSelection>(_storeOptions.StateStoreName,
                ConversationProjectionReadModelKeys.ResolutionSelectionKey(tenantId, conversationId), cancellationToken).ConfigureAwait(false);
        return confirmedProof.Value == proof.Value && confirmedProof.ETag == proof.ETag
            && (selected is null || confirmedSelection == selected)
            && !string.IsNullOrEmpty(index.ETag) && index.Value is not null
            && index.Value.Dispatches.TryGetValue(conversationId.Value, out ConversationProjectionDispatchReference? reference)
            && !reference.IsPending
            && string.Equals(reference.DispatchId, ledger.DispatchId, StringComparison.Ordinal)
            && reference.LastAppliedEventPosition == detail.Value.Summary.Freshness.LastAppliedEventPosition
            && index.Value.Summaries.Any(summary =>
                summary.ConversationId == conversationId
                && JsonElement.DeepEquals(
                    JsonSerializer.SerializeToElement(summary),
                    JsonSerializer.SerializeToElement(detail.Value.Summary)));
    }

    private async Task<bool> CompleteResolutionGenerationAsync(
        ConversationProjectedReadModels expected, ConversationProjectionDispatchLedger ledger, CancellationToken cancellationToken)
    {
        ConversationResolutionMetadataReadModel metadata = ConversationResolutionMetadataReadModel.From(expected, ledger.RequestFingerprint);
        if (await GenerationIsDurableAsync(expected, ledger, cancellationToken).ConfigureAwait(false))
        {
            await _resolution.CompleteAsync(metadata, cancellationToken).ConfigureAwait(false);
            return true;
        }

        // An old delivery may finish behind a newer completed winner, but cannot complete a partial winner.
        var proof = await _store.GetAsync<ConversationResolutionMetadataProof>(
            _storeOptions.StateStoreName,
            ConversationProjectionReadModelKeys.ResolutionProofKey(metadata.TenantId, metadata.ConversationId), cancellationToken).ConfigureAwait(false);
        if (string.IsNullOrEmpty(proof.ETag) || proof.Value?.Barrier is not null || proof.Value?.Current is not { IsPending: false } winner
            || winner.CompareTo(ConversationResolutionGeneration.From(metadata, false)) <= 0)
        {
            return false;
        }

        var detail = await _store.GetAsync<ConversationProjectedReadModels>(
            _storeOptions.StateStoreName,
            ConversationProjectionReadModelKeys.ConversationKey(metadata.TenantId, metadata.ConversationId), cancellationToken).ConfigureAwait(false);
        if (detail.Value is null)
        {
            return false;
        }

        return await GenerationIsDurableAsync(detail.Value,
            new(winner.DispatchId, winner.RequestFingerprint, winner.TenantId, winner.ConversationId,
                winner.Freshness.ProjectionGeneratedAt, ConversationProjectionDispatchStatus.Completed) { NativeAdmission = winner.NativeAdmission },
            cancellationToken, requireCompletedProof: true).ConfigureAwait(false);
    }

    private static ConversationProjectionDispatchLedger ValidateDispatchIdentity(
        ConversationProjectionDispatchLedger ledger,
        ProjectionRequest request,
        string dispatchId,
        string requestFingerprint)
    {
        if (!string.Equals(ledger.DispatchId, dispatchId, StringComparison.Ordinal)
            || !string.Equals(ledger.RequestFingerprint, requestFingerprint, StringComparison.Ordinal)
            || ledger.NativeAdmission is { } admission && (admission.ProducerHint != request.NativeSourceProof
                || admission.AdmittedProof is not null && admission.AdmittedProof != admission.ProducerHint)
            || ledger.TenantId.Value != request.TenantId
            || ledger.ConversationId.Value != request.AggregateId)
        {
            throw new ArgumentException("The stable projection dispatch identity was reused for different input.", nameof(dispatchId));
        }

        return ledger;
    }

    private static ReadModelBatchConcurrency WriteConcurrency<TValue>(ReadModelEntry<TValue> entry)
        where TValue : class
        => string.IsNullOrEmpty(entry.ETag)
            ? ReadModelBatchConcurrency.CreateOnly
            : ReadModelBatchConcurrency.Match(entry.ETag);
}
