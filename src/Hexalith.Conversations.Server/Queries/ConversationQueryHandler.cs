// <copyright file="ConversationQueryHandler.cs" company="ITANEO">
// Copyright (c) ITANEO. All rights reserved.
// Licensed under the MIT License.
// </copyright>

using Hexalith.Conversations.Contracts.Identifiers;
using Hexalith.Conversations.Contracts.Projections;
using Hexalith.Conversations.Contracts.Queries;
using Hexalith.Conversations.Contracts.TrustStates;
using Hexalith.Conversations.Contracts.Versioning;
using Hexalith.Conversations.Server.Hydration;
using Hexalith.Conversations.Server.Projections;
using Hexalith.Conversations.Server.TenantAccess;
using Hexalith.EventStore.Client.Queries;

using Microsoft.Extensions.Options;

namespace Hexalith.Conversations.Server.Queries;

/// <summary>
/// Handles tenant-safe conversation retrieve and list queries.
/// </summary>
public sealed class ConversationQueryHandler
{
    private readonly GetConversationAdvisoryMetadataDomainQueryHandler? _advisoryMetadata;
    private readonly IConversationTenantAccessService _tenantAccessService;
    private readonly IConversationProjectionReadStore _projectionReadStore;
    private readonly ConversationProjectionReadService _projectionReadService;
    private readonly IQueryCursorCodec _cursorCodec;
    private readonly ConversationQueryCursorOptions _cursorOptions;
    private readonly TimeProvider _timeProvider;
    private readonly ConversationReadHydrationService _hydrationService;
    private readonly ConversationCitationAccessService _citationAccessService;
    private readonly ConversationTemporalReconstructionService _temporalReconstructionService;
    private readonly ConversationAuditRecordAccessService _auditRecordAccessService;
    private readonly ConversationPrivilegedJustificationReviewService? _privilegedJustificationReviewService;

    public ConversationQueryHandler(
        IConversationTenantAccessService tenantAccessService,
        IConversationProjectionReadStore projectionReadStore,
        ConversationProjectionReadService projectionReadService,
        IQueryCursorCodec cursorCodec,
        IOptions<ConversationQueryCursorOptions>? cursorOptions = null,
        TimeProvider? timeProvider = null,
        ConversationReadHydrationService? hydrationService = null,
        ConversationCitationAccessService? citationAccessService = null,
        ConversationTemporalReconstructionService? temporalReconstructionService = null,
        ConversationAuditRecordAccessService? auditRecordAccessService = null,
        ConversationPrivilegedJustificationReviewService? privilegedJustificationReviewService = null)
    {
        _tenantAccessService = tenantAccessService ?? throw new ArgumentNullException(nameof(tenantAccessService));
        _projectionReadStore = projectionReadStore ?? throw new ArgumentNullException(nameof(projectionReadStore));
        _projectionReadService = projectionReadService ?? throw new ArgumentNullException(nameof(projectionReadService));
        _cursorCodec = cursorCodec ?? throw new ArgumentNullException(nameof(cursorCodec));
        _cursorOptions = cursorOptions?.Value ?? new ConversationQueryCursorOptions();
        _timeProvider = timeProvider ?? TimeProvider.System;
        _hydrationService = hydrationService ?? new ConversationReadHydrationService();
        _citationAccessService = citationAccessService ?? new ConversationCitationAccessService(_projectionReadService);
        _temporalReconstructionService = temporalReconstructionService
            ?? new ConversationTemporalReconstructionService(
                _tenantAccessService,
                _projectionReadService,
                new UnavailableConversationTemporalEventSource());
        _auditRecordAccessService = auditRecordAccessService
            ?? new ConversationAuditRecordAccessService(_tenantAccessService, _projectionReadStore);
        _privilegedJustificationReviewService = privilegedJustificationReviewService;
    }

    /// <summary>Composes the existing detail reader with its isolated advisory source.</summary>
    public ConversationQueryHandler(IConversationTenantAccessService tenantAccessService,
        IConversationProjectionReadStore projectionReadStore, ConversationProjectionReadService projectionReadService,
        IQueryCursorCodec cursorCodec, IOptions<ConversationQueryCursorOptions>? cursorOptions, TimeProvider? timeProvider,
        ConversationReadHydrationService? hydrationService, ConversationCitationAccessService? citationAccessService,
        ConversationTemporalReconstructionService? temporalReconstructionService, ConversationAuditRecordAccessService? auditRecordAccessService,
        ConversationPrivilegedJustificationReviewService? privilegedJustificationReviewService,
        GetConversationAdvisoryMetadataDomainQueryHandler advisoryMetadata)
        : this(tenantAccessService, projectionReadStore, projectionReadService, cursorCodec, cursorOptions, timeProvider,
            hydrationService, citationAccessService, temporalReconstructionService, auditRecordAccessService, privilegedJustificationReviewService)
        => _advisoryMetadata = advisoryMetadata;

    /// <summary>
    /// Retrieves one authorized conversation detail.
    /// </summary>
    /// <param name="query">The retrieve query.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A content-safe detail result.</returns>
    public async ValueTask<ConversationDetailResult> GetAsync(
        GetConversationQuery query,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        if (query.AdvisoryMetadataOnly)
        {
            if (query.NativeMembershipOnly || _advisoryMetadata is null)
            {
                return ConversationDetailResult.Unavailable(query.SchemaVersion);
            }

            (ConversationDetailResult advisory, bool authorizationConfirmed) = await _advisoryMetadata
                .ReadDetailAsync(query, cancellationToken)
                .ConfigureAwait(false);
            if (authorizationConfirmed)
            {
                _projectionReadService.RecordObservedFreshness(advisory.FreshnessState, advisory.ReasonCode);
            }

            return advisory;
        }

        ConversationProjectionReadResult result = await _projectionReadService
            .ReadDetailWithoutTelemetryAsync(
                query.TenantId,
                query.CallerPrincipalId,
                query.TenantId,
                query.ConversationId,
                cancellationToken)
            .ConfigureAwait(false);

        if (result.Projection is null)
        {
            _projectionReadService.RecordObservedFreshness(result.FreshnessState, result.ReasonCode);
            if (result.FreshnessState == ProjectionTrustState.Unavailable)
            {
                return ConversationDetailResult.Unavailable(query.SchemaVersion);
            }

            if (result.FreshnessState != ProjectionTrustState.Rebuilding)
            {
                return ConversationDetailResult.Hidden(query.SchemaVersion);
            }

            return new ConversationDetailResult(
                query.SchemaVersion,
                result.FreshnessState,
                result.ReasonCode,
                null,
                "Retry after the read model finishes rebuilding.");
        }

        ConversationDetailResult detail = await ReadRequestedDetailAsync(query, result.Projection, cancellationToken)
            .ConfigureAwait(false);

        ConversationTenantAccessDecision decision = await _tenantAccessService.CheckAccessAsync(
            ConversationTenantAccessRequirement.Read,
            query.TenantId,
            query.CallerPrincipalId,
            routeTenantId: query.TenantId,
            aggregateTenantId: query.TenantId,
            projectionTenantId: result.Projection.TenantId,
            cancellationToken: cancellationToken).ConfigureAwait(false);

        cancellationToken.ThrowIfCancellationRequested();
        ConversationDetailResult finalResult = decision.IsAllowed && decision.Requirement == ConversationTenantAccessRequirement.Read
            && decision.TenantId == query.TenantId && decision.CallerPrincipalId == query.CallerPrincipalId
            ? detail
            : ConversationDetailResult.Hidden(query.SchemaVersion);
        _projectionReadService.RecordObservedFreshness(finalResult.FreshnessState, finalResult.ReasonCode);
        return finalResult;
    }

    private async ValueTask<ConversationDetailResult> ReadRequestedDetailAsync(
        GetConversationQuery query,
        ConversationDetailProjectionV1 projection,
        CancellationToken cancellationToken)
    {
        if (query.NativeMembershipOnly)
        {
            if (projection.ProjectId is null || projection.LifecycleState != nameof(ConversationProjectionLifecycleState.Open))
            {
                return ConversationDetailResult.Hidden(query.SchemaVersion);
            }

            // Native source fields only. No hydration, labels, timeline, participants, references
            // or evidence records are read into this snapshot. It is not Project commit authority.
            return ConversationDetailResult.Visible(query.SchemaVersion,
                new ConversationDetailsV1(projection.SchemaVersion, projection.TenantId, projection.ConversationId,
                    projection.Freshness, projection.LifecycleState, ProjectId: projection.ProjectId),
                "Native membership evidence is available.") with { ReadPurpose = GetConversationQuery.NativeMembershipPurpose };
        }

        ConversationDetailsV1 details = await _hydrationService
            .HydrateDetailAsync(
                ConversationDetailsV1.FromProjection(projection),
                new ConversationHydrationContext(query.TenantId, query.CallerPrincipalId, query.CorrelationId),
                cancellationToken)
            .ConfigureAwait(false);

        return ConversationDetailResult.Visible(
            query.SchemaVersion,
            details,
            "Current projection is available.");
    }

    /// <summary>
    /// Retrieves one authorized conversation detail reconstructed at a prior temporal anchor.
    /// </summary>
    /// <param name="query">The temporal retrieve query.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A content-safe temporal detail result.</returns>
    public ValueTask<ConversationTemporalDetailResult> GetAtPointInTimeAsync(
        GetConversationAtPointInTimeQuery query,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);
        return _temporalReconstructionService.ReconstructAsync(query, cancellationToken);
    }

    /// <summary>
    /// Retrieves one authorized permission-safe citation for a governed evidence entry.
    /// </summary>
    /// <param name="query">The citation query.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A content-safe citation result.</returns>
    public ValueTask<ConversationCitationResult> GetCitationAsync(
        GetConversationCitationQuery query,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);
        return _citationAccessService.GetAsync(query, cancellationToken);
    }

    /// <summary>
    /// Retrieves one authorized audit-record view for review or in-memory export.
    /// </summary>
    /// <param name="query">The audit-record query.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A content-safe audit-record result.</returns>
    public ValueTask<ConversationAuditRecordResult> GetAuditRecordAsync(
        GetConversationAuditRecordQuery query,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);
        return _auditRecordAccessService.GetAsync(query, cancellationToken);
    }

    /// <summary>
    /// Retrieves one authorized privileged operational justification record for compliance review.
    /// </summary>
    /// <param name="query">The privileged-action review query.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A content-safe privileged-action review result.</returns>
    public ValueTask<PrivilegedOperationalJustificationResult> GetPrivilegedOperationalJustificationAsync(
        GetPrivilegedOperationalJustificationQuery query,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);
        if (_privilegedJustificationReviewService is null)
        {
            return ValueTask.FromResult(PrivilegedOperationalJustificationResult.Unavailable(
                query.SchemaVersion,
                ProjectionFreshnessReasonCode.Unavailable,
                "Retry after privileged-action evidence is available."));
        }

        return _privilegedJustificationReviewService.GetAsync(query, cancellationToken);
    }

    /// <summary>
    /// Lists authorized tenant-scoped conversation summaries.
    /// </summary>
    /// <param name="query">The list query.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A content-safe list result.</returns>
    public async ValueTask<ConversationListResult> ListAsync(
        ListConversationsQuery query,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        ConversationListCursorPosition? cursor = null;
        string? cursorScope = null;
        if (query.Page.ContinuationCursor is not null)
        {
            // Rebuild the pre-read scope identically to encode. A tamper/key-rotation integrity failure or a
            // tenant/caller/filter/sort mismatch makes TryDecode fail closed here, before any projection read.
            cursorScope = ConversationListCursor.BuildScope(query.TenantId, query.CallerPrincipalId, query.Filter);
            if (!_cursorCodec.TryDecode(
                    query.Page.ContinuationCursor,
                    ConversationListCursor.QueryType,
                    cursorScope,
                    out string? position,
                    out _)
                || !ConversationListCursor.TryParsePosition(position, out ConversationListCursorPosition decoded))
            {
                return ConversationListResult.Hidden(query.SchemaVersion);
            }

            // Re-apply the domain bounds the codec does not own: it has no wall-clock lifetime and no offset
            // ceiling. An oversized offset, an expired cursor, or a future-dated cursor (clock skew or forged)
            // fails closed exactly as the hand-rolled codec did.
            DateTimeOffset now = _timeProvider.GetUtcNow();
            TimeSpan age = now - decoded.IssuedAt;
            if (decoded.Offset > _cursorOptions.MaxOffset
                || age < TimeSpan.Zero
                || age > _cursorOptions.MaxAge)
            {
                return ConversationListResult.Hidden(query.SchemaVersion);
            }

            cursor = decoded;
        }

        ConversationTenantAccessDecision decision = await _tenantAccessService
            .CheckAccessAsync(
                ConversationTenantAccessRequirement.Read,
                query.TenantId,
                query.CallerPrincipalId,
                routeTenantId: query.TenantId,
                projectionTenantId: query.TenantId,
                cancellationToken: cancellationToken)
            .ConfigureAwait(false);

        if (!decision.IsAllowed)
        {
            return ConversationListResult.Hidden(query.SchemaVersion);
        }

        ConversationProjectionIndexSnapshot snapshot;
        try
        {
            snapshot = await _projectionReadStore.ListAsync(query.TenantId, cancellationToken).ConfigureAwait(false);
        }
        catch (ConversationProjectionConsistencyException)
        {
            // A duplicated entry or a contradictory lifecycle record: nothing taken from it can be trusted.
            return RecordAndReturnList(ContradictoryList(query.SchemaVersion));
        }
        catch (Exception) when (!cancellationToken.IsCancellationRequested)
        {
            return RecordAndReturnList(ConversationListResult.Unavailable(query.SchemaVersion));
        }

        // AD-7: an authorized tenant without its lifecycle record is unavailable, never an empty current page.
        if (snapshot.ReadState == ConversationProjectionIndexReadState.Missing)
        {
            return RecordAndReturnList(ConversationListResult.Unavailable(query.SchemaVersion));
        }

        // Tenant-scoped poison guard: reject any row whose stored TenantId disagrees with the request scope
        // before any filter, count, ordering, or freshness evaluation runs. Avoid copying when poison-free.
        IReadOnlyList<ConversationSummaryProjectionV1> tenantScoped = FilterTenantScope(snapshot.Summaries, query.TenantId);

        string? projectionGenerationToken = null;
        if (cursor.HasValue)
        {
            projectionGenerationToken = ResolveGenerationToken(tenantScoped);

            // Projection-generation binding is re-checked here rather than in the codec scope: the token is only
            // knowable after the projection read. A cursor issued against a superseded generation fails closed,
            // exactly as the prior DecodedCursor.Matches generation comparison did.
            if (!string.Equals(cursor.Value.ProjectionGenerationToken, projectionGenerationToken, StringComparison.Ordinal))
            {
                return ConversationListResult.Hidden(query.SchemaVersion);
            }
        }

        int offset = cursor?.Offset ?? 0;
        List<ConversationSummaryProjectionV1> accessibleMatches = new(Math.Min(tenantScoped.Count, query.Page.PageSize));
        for (int index = 0; index < tenantScoped.Count; index++)
        {
            ConversationSummaryProjectionV1 summary = tenantScoped[index];
            if (MatchesFilter(summary, query.Filter))
            {
                accessibleMatches.Add(summary);
            }
        }

        accessibleMatches.Sort(CompareSummaries);

        int remaining = Math.Max(0, accessibleMatches.Count - offset);
        bool issueContinuation = remaining > query.Page.PageSize;
        int takeCount = Math.Min(query.Page.PageSize, remaining);
        ConversationSummaryProjectionV1[] selected = takeCount == 0
            ? []
            : new ConversationSummaryProjectionV1[takeCount];
        for (int index = 0; index < takeCount; index++)
        {
            selected[index] = accessibleMatches[offset + index];
        }

        // Cross-key verification is scoped to the rows actually being returned, so the cost is proportional to
        // the page (NFR2, no per-conversation fan-out over the tenant) and a conversation mid-dispatch cannot
        // make an unrelated conversation unreadable.
        // Page verification withholds rows instead of rejecting the page. A consistency exception from it is a
        // bulk provider that answered a different key set from the one requested: a provider failure (AD-7 matrix).
        IReadOnlySet<string> inconsistent;
        try
        {
            inconsistent = await _projectionReadStore
                .ValidatePageAsync(query.TenantId, snapshot, selected, cancellationToken)
                .ConfigureAwait(false);
        }
        catch (Exception) when (!cancellationToken.IsCancellationRequested)
        {
            return RecordAndReturnList(ConversationListResult.Unavailable(query.SchemaVersion));
        }

        // A row that cannot prove one completed generation is withheld rather than shown; an in-flight dispatch
        // elsewhere in the tenant means an accepted conversation may be missing from every page. Either way the
        // page must not claim to be current, but the rows that are proven are still returned.
        bool partialGeneration = inconsistent.Count > 0 || snapshot.HasIncompleteDispatch;
        (ConversationSearchMatchSource matchSource, string whyVisible) = DetermineMatchSource(query.Filter);
        IReadOnlyList<ConversationSummaryV1> pageBuffer;
        if (inconsistent.Count == 0)
        {
            ConversationSummaryV1[] verified = selected.Length == 0 ? [] : new ConversationSummaryV1[selected.Length];
            for (int index = 0; index < selected.Length; index++)
            {
                ConversationSummaryProjectionV1 summary = selected[index];
                verified[index] = ConversationSummaryV1
                    .FromProjection(summary)
                    .WithSearchTrustPreview(summary.SearchTrustPreview.WithMatchSource(matchSource, whyVisible));
            }

            pageBuffer = verified;
        }
        else
        {
            List<ConversationSummaryV1> filtered = new(selected.Length);
            for (int index = 0; index < selected.Length; index++)
            {
                ConversationSummaryProjectionV1 summary = selected[index];
                if (!inconsistent.Contains(summary.ConversationId.Value))
                {
                    filtered.Add(ConversationSummaryV1
                        .FromProjection(summary)
                        .WithSearchTrustPreview(summary.SearchTrustPreview.WithMatchSource(matchSource, whyVisible)));
                }
            }

            pageBuffer = filtered;
        }

        IReadOnlyList<ConversationSummaryV1> page = await _hydrationService
            .HydrateSummariesAsync(
                pageBuffer,
                new ConversationHydrationContext(query.TenantId, query.CallerPrincipalId, query.CorrelationId),
                cancellationToken)
            .ConfigureAwait(false);

        // Only rows withheld from THIS page can strand a row behind a continuation, because the cursor would
        // resume past a row that was never shown. A dispatch in flight elsewhere in the tenant cannot strand
        // this page's continuation: the cursor carries the projection generation token, and a converging
        // dispatch changes that token, so a stale cursor fails closed above rather than skipping the row.
        // Suppressing on the tenant-wide HasIncompleteDispatch flag instead made every page after the first
        // unreachable for as long as any write was in flight anywhere in the tenant, and permanently
        // unreachable behind a pending marker that outlived its ledger (pass-10 review).
        bool withheldFromThisPage = inconsistent.Count > 0;

        string? nextCursor = null;
        if (issueContinuation && !withheldFromThisPage)
        {
            projectionGenerationToken ??= ResolveGenerationToken(tenantScoped);
            cursorScope ??= ConversationListCursor.BuildScope(query.TenantId, query.CallerPrincipalId, query.Filter);
            nextCursor = _cursorCodec.Encode(
                ConversationListCursor.QueryType,
                cursorScope,
                ConversationListCursor.EncodePosition(offset + selected.Length, _timeProvider.GetUtcNow(), projectionGenerationToken));
        }

        // The lifecycle record decides whether this page may be current at all: only a Ready index covers the
        // whole tenant. Proven rows are still returned while it is rebuilding or gapped.
        (ProjectionTrustState state, ProjectionFreshnessReasonCode reason) = snapshot.ReadState switch
        {
            ConversationProjectionIndexReadState.Rebuilding
                => (ProjectionTrustState.Rebuilding, ProjectionFreshnessReasonCode.Rebuilding),
            ConversationProjectionIndexReadState.GapDetected
                => (ProjectionTrustState.Rebuilding, ProjectionFreshnessReasonCode.GapDetected),
            _ when partialGeneration
                => (ProjectionTrustState.Rebuilding, ProjectionFreshnessReasonCode.MixedGeneration),
            _ => AggregateFreshness(accessibleMatches),
        };
        bool retryAfterRebuild = partialGeneration || snapshot.ReadState != ConversationProjectionIndexReadState.Ready;

        return RecordAndReturnList(new ConversationListResult(
            query.SchemaVersion,
            state,
            reason,
            page,
            new ConversationPageMetadata(page.Count, nextCursor),
            retryAfterRebuild
                ? "Retry after the read model finishes rebuilding."
                : page.Count == 0
                ? "No accessible matches."
                : nextCursor is null
                ? "Accessible results are complete for the supplied filters."
                : "Use the cursor only with the same tenant, caller, filters, and ordering."));
    }

    private ConversationListResult RecordAndReturnList(ConversationListResult result)
    {
        _projectionReadService.RecordObservedFreshness(result.FreshnessState, result.ReasonCode);
        return result;
    }

    private static ConversationListResult ContradictoryList(SchemaVersion schemaVersion)
        => new(
            schemaVersion,
            ProjectionTrustState.Unavailable,
            ProjectionFreshnessReasonCode.MetadataContradictory,
            [],
            new ConversationPageMetadata(0),
            "Retry after the read model is available.");

    private static bool MatchesFilter(ConversationSummaryProjectionV1 summary, ConversationListFilterV1 filter)
        => MatchesBusinessReference(summary.BusinessReference, filter.BusinessReference)
            && Matches(summary.ProjectId, filter.ProjectId)
            && Matches(summary.FolderId, filter.FolderId)
            && MatchesLifecycle(summary.LifecycleState, filter.LifecycleState)
            && MatchesProjectedAt(summary.Freshness.LastAppliedEventTimestamp, filter)
            && MatchesParticipant(summary.ParticipantPartyIds, filter.ParticipantPartyId)
            && Matches(summary.SearchTrustPreview.RedactionState, filter.RedactionState)
            && Matches(summary.Freshness.FreshnessState, filter.FreshnessState)
            && Matches(summary.SearchTrustPreview.AuditReadiness, filter.AuditReadiness)
            && Matches(summary.SearchTrustPreview.VerificationState, filter.VerificationState);

    private static bool MatchesBusinessReference(BusinessReference? actual, BusinessReference? expected)
        => expected is null
            || (actual is not null
                && string.Equals(actual.System, expected.System, StringComparison.Ordinal)
                && string.Equals(actual.Value, expected.Value, StringComparison.Ordinal));

    private static bool Matches<T>(T? actual, T? expected)
        where T : class
        => expected is null || EqualityComparer<T>.Default.Equals(actual, expected);

    private static bool MatchesLifecycle(string actual, string? expected)
        => expected is null || string.Equals(actual, expected, StringComparison.Ordinal);

    private static bool MatchesProjectedAt(DateTimeOffset projectedAt, ConversationListFilterV1 filter)
    {
        if (filter.ProjectedAtFrom.HasValue && projectedAt < filter.ProjectedAtFrom.Value)
        {
            return false;
        }

        if (filter.ProjectedAtTo.HasValue && projectedAt > filter.ProjectedAtTo.Value)
        {
            return false;
        }

        return !filter.RecentActivityAfter.HasValue || projectedAt > filter.RecentActivityAfter.Value;
    }

    private static bool MatchesParticipant(IReadOnlyList<PartyId> actual, PartyId? expected)
        => expected is null || actual.Contains(expected);

    private static (ConversationSearchMatchSource MatchSource, string WhyVisible) DetermineMatchSource(ConversationListFilterV1 filter)
    {
        if (filter.BusinessReference is not null)
        {
            return (ConversationSearchMatchSource.BusinessReference, "Visible through authorized tenant scope and matched business reference.");
        }

        if (filter.ProjectId is not null)
        {
            return (ConversationSearchMatchSource.ProjectReference, "Visible through authorized tenant scope and matched project reference.");
        }

        if (filter.FolderId is not null)
        {
            return (ConversationSearchMatchSource.FolderReference, "Visible through authorized tenant scope and matched folder reference.");
        }

        if (filter.ParticipantPartyId is not null)
        {
            return (ConversationSearchMatchSource.ParticipantReference, "Visible through authorized tenant scope and matched participant reference.");
        }

        if (filter.LifecycleState is not null)
        {
            return (ConversationSearchMatchSource.LifecycleState, "Visible through authorized tenant scope and matched lifecycle state.");
        }

        if (filter.ProjectedAtFrom.HasValue || filter.ProjectedAtTo.HasValue || filter.RecentActivityAfter.HasValue)
        {
            return (ConversationSearchMatchSource.DateRange, "Visible through authorized tenant scope and matched date range.");
        }

        if (filter.RedactionState is not null)
        {
            return (ConversationSearchMatchSource.RedactionState, "Visible through authorized tenant scope and matched redaction state.");
        }

        if (filter.FreshnessState is not null)
        {
            return (ConversationSearchMatchSource.FreshnessState, "Visible through authorized tenant scope and matched freshness state.");
        }

        if (filter.AuditReadiness is not null)
        {
            return (ConversationSearchMatchSource.AuditReadiness, "Visible through authorized tenant scope and matched audit readiness.");
        }

        if (filter.VerificationState is not null)
        {
            return (ConversationSearchMatchSource.VerificationState, "Visible through authorized tenant scope and matched verification state.");
        }

        return (ConversationSearchMatchSource.TenantScope, "Visible through authorized tenant scope.");
    }

    private static IReadOnlyList<ConversationSummaryProjectionV1> FilterTenantScope(
        IReadOnlyList<ConversationSummaryProjectionV1> summaries,
        TenantId tenantId)
    {
        for (int index = 0; index < summaries.Count; index++)
        {
            if (summaries[index].TenantId != tenantId)
            {
                List<ConversationSummaryProjectionV1> filtered = new(summaries.Count - 1);
                for (int copyIndex = 0; copyIndex < index; copyIndex++)
                {
                    filtered.Add(summaries[copyIndex]);
                }

                for (int remainingIndex = index + 1; remainingIndex < summaries.Count; remainingIndex++)
                {
                    if (summaries[remainingIndex].TenantId == tenantId)
                    {
                        filtered.Add(summaries[remainingIndex]);
                    }
                }

                return filtered;
            }
        }

        return summaries;
    }

    private static int CompareSummaries(
        ConversationSummaryProjectionV1 left,
        ConversationSummaryProjectionV1 right)
    {
        int timestampComparison = right.Freshness.LastAppliedEventTimestamp
            .CompareTo(left.Freshness.LastAppliedEventTimestamp);
        return timestampComparison != 0
            ? timestampComparison
            : StringComparer.Ordinal.Compare(left.ConversationId.Value, right.ConversationId.Value);
    }

    private static string ResolveGenerationToken(IReadOnlyList<ConversationSummaryProjectionV1> tenantScoped)
    {
        if (tenantScoped.Count == 0)
        {
            return ConversationIndexGenerationToken.EmptyToken;
        }

        // Always bind continuation directly to the digest of the current tenant-scoped summaries rather than
        // trusting an unverified stored token. A stale, valid-shaped persisted token after summaries change or
        // reorder must never allow a continuation cursor to reuse its old offset.
        return ConversationIndexGenerationToken.Compute(tenantScoped);
    }

    private static (ProjectionTrustState State, ProjectionFreshnessReasonCode Reason) AggregateFreshness(
        IReadOnlyList<ConversationSummaryProjectionV1> summaries)
    {
        if (summaries.Count == 0)
        {
            return (ProjectionTrustState.Current, ProjectionFreshnessReasonCode.Current);
        }

        // Worst-case aggregation: priority is Forbidden > Unavailable > Rebuilding > Stale > Redacted > Current.
        // Forbidden normally cannot reach here because tenant-scoped poison guard already filtered cross-tenant
        // rows, but keep the ordering fail-closed if a future caller supplies one.
        ProjectionTrustState worst = ProjectionTrustState.Current;
        ProjectionFreshnessReasonCode worstReason = ProjectionFreshnessReasonCode.Current;
        foreach (ConversationSummaryProjectionV1 summary in summaries)
        {
            ProjectionTrustState candidate = summary.Freshness.FreshnessState;
            if (Priority(candidate) > Priority(worst))
            {
                worst = candidate;
                worstReason = summary.Freshness.ReasonCode;
            }
        }

        return (worst, worstReason);

        static int Priority(ProjectionTrustState state)
        {
            if (state == ProjectionTrustState.Forbidden) { return 6; }
            if (state == ProjectionTrustState.Unavailable) { return 5; }
            if (state == ProjectionTrustState.Rebuilding) { return 4; }
            if (state == ProjectionTrustState.Stale) { return 3; }
            if (state == ProjectionTrustState.Redacted) { return 2; }
            return 0;
        }
    }
}
