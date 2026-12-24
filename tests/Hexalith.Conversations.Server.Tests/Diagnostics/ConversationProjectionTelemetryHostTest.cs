// <copyright file="ConversationProjectionTelemetryHostTest.cs" company="ITANEO">
// Copyright (c) ITANEO. All rights reserved.
// Licensed under the MIT License.
// </copyright>

using System.Text;
using System.Text.Json;

using Hexalith.Conversations.Contracts.Events;
using Hexalith.Conversations.Contracts.Identifiers;
using Hexalith.Conversations.Contracts.Projections;
using Hexalith.Conversations.Contracts.Queries;
using Hexalith.Conversations.Contracts.TrustStates;
using Hexalith.Conversations.Contracts.Versioning;
using Hexalith.Conversations.Server.Diagnostics;
using Hexalith.Conversations.Server.Projections;
using Hexalith.Conversations.Server.Publication;
using Hexalith.Conversations.Server.Queries;
using Hexalith.Conversations.Server.TenantAccess;
using Hexalith.EventStore.Client.Queries;
using Hexalith.EventStore.Contracts.Projections;
using Hexalith.EventStore.DomainService;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

using NSubstitute;

using Shouldly;

using Xunit;

namespace Hexalith.Conversations.Server.Tests.Diagnostics;

/// <summary>
/// Verifies end-to-end projection freshness, rebuild, and publication-failure telemetry export and non-disclosure
/// through the production <see cref="Program"/> host composition and OpenTelemetry pipeline.
/// </summary>
[Collection<ConversationTelemetryHostCollection>]
public sealed class ConversationProjectionTelemetryHostTest
{
    private const string SentinelTenant = "tenant-sentinel-9f4a";
    private const string SentinelConversation = "conv-sentinel-7c2e";
    private const string SentinelActor = "actor-sentinel-5b1d";
    private const string SentinelCorrelation = "corr-sentinel-8e3a";
    private const string SentinelMessageContent = "SECRET-TRANSCRIPT-CONTENT-XYZ-991";

    private static readonly TenantId Tenant = new(SentinelTenant);
    private static readonly ConversationId Conversation = new(SentinelConversation);
    private static readonly DateTimeOffset BaselineUtc = new(2026, 12, 7, 12, 0, 0, TimeSpan.Zero);

    private static readonly HashSet<string> AllowedMetricKeys = new(StringComparer.Ordinal)
    {
        "freshness_class",
        "lag_class",
        "rebuild_class",
        "failure_class",
    };

    private static readonly HashSet<string> AllowedFreshnessValues = new(StringComparer.Ordinal)
    {
        "current",
        "stale",
        "rebuilding",
        "unavailable",
        "partiallyrebuilt",
    };

    private static readonly HashSet<string> AllowedLagValues = new(StringComparer.Ordinal)
    {
        "withinthreshold",
        "thresholdbreached",
        "criticallag",
        "unavailable",
    };

    private static readonly HashSet<string> AllowedFailureValues = new(StringComparer.Ordinal)
    {
        "transientfailure",
        "unsupportedschema",
        "deadlettered",
        "replayrequired",
        "tenantviolation",
    };

    /// <summary>
    /// Production host composition resolves projection telemetry and publication services and exports meter
    /// <c>Hexalith.Conversations</c> through the host <c>MeterProvider</c>.
    /// </summary>
    [Fact]
    public void ProductionHostShouldResolveTelemetryAndSubscribeConversationsMeter()
    {
        using ConversationTelemetryHostHarness harness = new(SentinelTenant);

        IConversationProjectionTelemetry telemetry = harness.Factory.Services.GetRequiredService<IConversationProjectionTelemetry>();
        telemetry.ShouldBeOfType<ConversationProjectionTelemetry>();

        ConversationPublicationService publicationService = harness.Factory.Services.GetRequiredService<ConversationPublicationService>();
        publicationService.ShouldNotBeNull();

        telemetry.RecordProjectionFreshnessState(
            ConversationProjectionFreshnessClass.Current,
            ConversationProjectionLagClass.WithinThreshold,
            "abcd1234");
        harness.FlushTelemetry();

        harness.MetricExporter.Points.ShouldContain(point =>
            point.MeterName == ConversationTelemetryDefinitions.MeterName
            && point.InstrumentName == ConversationTelemetryDefinitions.ProjectionFreshness.Name
            && point.Value == 1L
            && point.Tags.GetValueOrDefault("freshness_class") == "current"
            && point.Tags.GetValueOrDefault("lag_class") == "withinthreshold");
    }

    /// <summary>
    /// Authorized current detail and list reads export bounded current/withinthreshold freshness metrics.
    /// </summary>
    [Fact]
    public async Task CurrentDetailAndListReadsShouldExportCurrentFreshnessMetrics()
    {
        CancellationToken ct = TestContext.Current.CancellationToken;
        using ConversationTelemetryHostHarness harness = new(SentinelTenant);
        ProjectionFreshnessV1 current = CreateFreshness(ProjectionTrustState.Current, ProjectionFreshnessReasonCode.Current);
        ConversationProjectedReadModels models = CreateModels(Tenant, Conversation, current);
        harness.ProjectionStore.DetailModels = models;
        harness.ProjectionStore.ListSnapshot = new ConversationProjectionIndexSnapshot { Summaries = [models.Summary] };

        ConversationDetailResult detail = await harness.PostDetailQueryAsync(Tenant, Conversation, SentinelActor, SentinelCorrelation, ct);
        ConversationListResult list = await harness.PostListQueryAsync(Tenant, SentinelActor, SentinelCorrelation, ct);
        harness.FlushTelemetry();

        detail.Details.ShouldNotBeNull();
        list.FreshnessState.ShouldBe(ProjectionTrustState.Current);

        ConversationTelemetryMetricPoint freshnessPoint = harness.MetricExporter.Points.Single(point =>
            point.InstrumentName == ConversationTelemetryDefinitions.ProjectionFreshness.Name);
        freshnessPoint.Value.ShouldBe(2L);
        freshnessPoint.Tags.GetValueOrDefault("freshness_class").ShouldBe("current");
        freshnessPoint.Tags.GetValueOrDefault("lag_class").ShouldBe("withinthreshold");
        harness.MetricExporter.Points.ShouldNotContain(point =>
            point.InstrumentName == ConversationTelemetryDefinitions.ProjectionRebuild.Name);
    }

    /// <summary>
    /// Authorized stale detail and list reads withhold non-current detail payload and export stale/thresholdbreached metrics.
    /// </summary>
    [Fact]
    public async Task StaleDetailAndListReadsShouldExportStaleFreshnessMetrics()
    {
        CancellationToken ct = TestContext.Current.CancellationToken;
        using ConversationTelemetryHostHarness harness = new(SentinelTenant);
        ProjectionFreshnessV1 stale = CreateFreshness(
            ProjectionTrustState.Stale,
            ProjectionFreshnessReasonCode.StaleThresholdExceeded,
            isStale: true);
        ConversationProjectedReadModels models = CreateModels(Tenant, Conversation, stale);
        harness.ProjectionStore.DetailModels = models;
        harness.ProjectionStore.ListSnapshot = new ConversationProjectionIndexSnapshot { Summaries = [models.Summary] };

        ConversationDetailResult detail = await harness.PostDetailQueryAsync(Tenant, Conversation, SentinelActor, SentinelCorrelation, ct);
        ConversationListResult list = await harness.PostListQueryAsync(Tenant, SentinelActor, SentinelCorrelation, ct);
        harness.FlushTelemetry();

        detail.Details.ShouldBeNull();
        list.FreshnessState.ShouldBe(ProjectionTrustState.Stale);

        ConversationTelemetryMetricPoint freshnessPoint = harness.MetricExporter.Points.Single(point =>
            point.InstrumentName == ConversationTelemetryDefinitions.ProjectionFreshness.Name);
        freshnessPoint.Value.ShouldBe(2L);
        freshnessPoint.Tags.GetValueOrDefault("freshness_class").ShouldBe("stale");
        freshnessPoint.Tags.GetValueOrDefault("lag_class").ShouldBe("thresholdbreached");
    }

    /// <summary>
    /// Authorized rebuilding reads (Rebuilding, MixedGeneration, and GapDetected) export both freshness and rebuild metrics.
    /// </summary>
    [Fact]
    public async Task RebuildingReadsShouldExportFreshnessAndRebuildMetrics()
    {
        CancellationToken ct = TestContext.Current.CancellationToken;
        using ConversationTelemetryHostHarness harness = new(SentinelTenant);

        // 1. Detail with Rebuilding / Rebuilding -> freshness(rebuilding, withinthreshold) + rebuild(rebuilding)
        ProjectionFreshnessV1 rebuilding = CreateFreshness(ProjectionTrustState.Rebuilding, ProjectionFreshnessReasonCode.Rebuilding);
        harness.ProjectionStore.DetailModels = CreateModels(Tenant, Conversation, rebuilding);
        ConversationDetailResult rebuildingDetail = await harness.PostDetailQueryAsync(Tenant, Conversation, SentinelActor, SentinelCorrelation, ct);
        rebuildingDetail.FreshnessState.ShouldBe(ProjectionTrustState.Rebuilding);
        rebuildingDetail.SafeNextAction.ShouldContain("Retry");

        // 2. Detail with MixedGeneration -> freshness(rebuilding, criticallag) + rebuild(rebuilding)
        harness.ProjectionStore.DetailException = new ConversationProjectionConsistencyException();
        ConversationDetailResult mixedDetail = await harness.PostDetailQueryAsync(Tenant, Conversation, SentinelActor, SentinelCorrelation, ct);
        mixedDetail.FreshnessState.ShouldBe(ProjectionTrustState.Rebuilding);
        harness.ProjectionStore.DetailException = null;

        // 3. List with GapDetected -> freshness(rebuilding, criticallag) + rebuild(rebuilding)
        harness.ProjectionStore.ListSnapshot = new ConversationProjectionIndexSnapshot
        {
            ReadState = ConversationProjectionIndexReadState.GapDetected,
        };
        ConversationListResult gapList = await harness.PostListQueryAsync(Tenant, SentinelActor, SentinelCorrelation, ct);
        gapList.FreshnessState.ShouldBe(ProjectionTrustState.Rebuilding);
        gapList.ReasonCode.ShouldBe(ProjectionFreshnessReasonCode.GapDetected);
        gapList.SafeNextAction.ShouldContain("Retry");

        harness.FlushTelemetry();

        harness.MetricExporter.Points.ShouldContain(point =>
            point.InstrumentName == ConversationTelemetryDefinitions.ProjectionFreshness.Name
            && point.Value == 1L
            && point.Tags.GetValueOrDefault("freshness_class") == "rebuilding"
            && point.Tags.GetValueOrDefault("lag_class") == "withinthreshold");
        harness.MetricExporter.Points.ShouldContain(point =>
            point.InstrumentName == ConversationTelemetryDefinitions.ProjectionFreshness.Name
            && point.Value == 2L
            && point.Tags.GetValueOrDefault("freshness_class") == "rebuilding"
            && point.Tags.GetValueOrDefault("lag_class") == "criticallag");
        harness.MetricExporter.Points.ShouldContain(point =>
            point.InstrumentName == ConversationTelemetryDefinitions.ProjectionRebuild.Name
            && point.Value == 3L
            && point.Tags.GetValueOrDefault("rebuild_class") == "rebuilding");
    }

    /// <summary>
    /// Unavailable reads (store exception, missing tenant index, and MetadataContradictory) preserve fail-closed Unavailable
    /// responses and export bounded unavailable freshness metrics.
    /// </summary>
    [Fact]
    public async Task UnavailableReadsShouldExportUnavailableFreshnessMetrics()
    {
        CancellationToken ct = TestContext.Current.CancellationToken;
        using ConversationTelemetryHostHarness harness = new(SentinelTenant);

        // 1. Detail store exception -> unavailable / unavailable
        harness.ProjectionStore.DetailException = new InvalidOperationException("state store timeout");
        ConversationDetailResult detailResult = await harness.PostDetailQueryAsync(Tenant, Conversation, SentinelActor, SentinelCorrelation, ct);
        detailResult.FreshnessState.ShouldBe(ProjectionTrustState.Unavailable);
        harness.ProjectionStore.DetailException = null;

        // 2. List missing tenant index -> unavailable / unavailable
        harness.ProjectionStore.ListSnapshot = ConversationProjectionIndexSnapshot.Missing;
        ConversationListResult missingList = await harness.PostListQueryAsync(Tenant, SentinelActor, SentinelCorrelation, ct);
        missingList.FreshnessState.ShouldBe(ProjectionTrustState.Unavailable);

        // 3. List MetadataContradictory -> unavailable / criticallag
        harness.ProjectionStore.ListException = new ConversationProjectionConsistencyException();
        ConversationListResult contradictoryList = await harness.PostListQueryAsync(Tenant, SentinelActor, SentinelCorrelation, ct);
        contradictoryList.FreshnessState.ShouldBe(ProjectionTrustState.Unavailable);
        contradictoryList.ReasonCode.ShouldBe(ProjectionFreshnessReasonCode.MetadataContradictory);

        harness.FlushTelemetry();

        harness.MetricExporter.Points.ShouldContain(point =>
            point.InstrumentName == ConversationTelemetryDefinitions.ProjectionFreshness.Name
            && point.Value == 2L
            && point.Tags.GetValueOrDefault("freshness_class") == "unavailable"
            && point.Tags.GetValueOrDefault("lag_class") == "unavailable");
        harness.MetricExporter.Points.ShouldContain(point =>
            point.InstrumentName == ConversationTelemetryDefinitions.ProjectionFreshness.Name
            && point.Value == 1L
            && point.Tags.GetValueOrDefault("freshness_class") == "unavailable"
            && point.Tags.GetValueOrDefault("lag_class") == "criticallag");
    }

    /// <summary>
    /// Forbidden reads (denied tenant access, missing detail, and cross-tenant poison) emit zero freshness or rebuild metrics.
    /// </summary>
    [Fact]
    public async Task ForbiddenReadsShouldEmitZeroFreshnessOrRebuildMetrics()
    {
        CancellationToken ct = TestContext.Current.CancellationToken;
        using ConversationTelemetryHostHarness harness = new(SentinelTenant);

        // 1. Denied tenant access on detail and list
        harness.TenantAccess.AllowReads = false;
        ConversationDetailResult deniedDetail = await harness.PostDetailQueryAsync(Tenant, Conversation, SentinelActor, SentinelCorrelation, ct);
        ConversationListResult deniedList = await harness.PostListQueryAsync(Tenant, SentinelActor, SentinelCorrelation, ct);
        deniedDetail.FreshnessState.ShouldBe(ProjectionTrustState.Forbidden);
        deniedList.FreshnessState.ShouldBe(ProjectionTrustState.Forbidden);

        // 2. Authorized tenant, missing detail
        harness.TenantAccess.AllowReads = true;
        harness.ProjectionStore.DetailModels = null;
        ConversationDetailResult missingDetail = await harness.PostDetailQueryAsync(Tenant, Conversation, SentinelActor, SentinelCorrelation, ct);
        missingDetail.FreshnessState.ShouldBe(ProjectionTrustState.Forbidden);

        // 3. Authorized tenant, cross-tenant poison detail
        ProjectionFreshnessV1 current = CreateFreshness(ProjectionTrustState.Current, ProjectionFreshnessReasonCode.Current);
        harness.ProjectionStore.DetailModels = CreateModels(new TenantId("other-tenant"), Conversation, current);
        ConversationDetailResult poisonDetail = await harness.PostDetailQueryAsync(Tenant, Conversation, SentinelActor, SentinelCorrelation, ct);
        poisonDetail.FreshnessState.ShouldBe(ProjectionTrustState.Forbidden);

        // 4. Authorized tenant, NativeMembershipOnly hidden detail (ProjectId is null -> Forbidden)
        harness.ProjectionStore.DetailModels = CreateModels(Tenant, Conversation, current);
        ConversationDetailResult nativeHiddenDetail = await harness.PostDetailQueryAsync(
            Tenant,
            Conversation,
            SentinelActor,
            SentinelCorrelation,
            ct,
            """{"nativeMembershipOnly":true}"""u8.ToArray());
        nativeHiddenDetail.FreshnessState.ShouldBe(ProjectionTrustState.Forbidden);

        // 5. Post-read tenant-access denial (pre-read allowed, post-read check denied -> Forbidden)
        harness.TenantAccess.RemainingAllowedReads = 1;
        ConversationDetailResult postReadDeniedDetail = await harness.PostDetailQueryAsync(Tenant, Conversation, SentinelActor, SentinelCorrelation, ct);
        postReadDeniedDetail.FreshnessState.ShouldBe(ProjectionTrustState.Forbidden);

        harness.FlushTelemetry();

        harness.MetricExporter.Points.ShouldNotContain(point =>
            point.InstrumentName == ConversationTelemetryDefinitions.ProjectionFreshness.Name
            || point.InstrumentName == ConversationTelemetryDefinitions.ProjectionRebuild.Name);
    }

    /// <summary>
    /// Terminal reconciliation that completes via <c>POST /project/v2/reconcile</c> emits zero publication failures.
    /// </summary>
    [Fact]
    public async Task ReconcileAsyncTerminalSuccessShouldEmitZeroPublicationFailures()
    {
        CancellationToken ct = TestContext.Current.CancellationToken;
        using ConversationTelemetryHostHarness harness = new(SentinelTenant);

        string fingerprint = await harness.GetProjectionCatalogFingerprintAsync(ct);
        ProjectionRequest emptyEventsRequest = new(
            SentinelTenant,
            ConversationProjectionHandler.ConversationDomain,
            SentinelConversation,
            []);
        ProjectionDispatchRequest dispatchRequest = new(
            emptyEventsRequest,
            [ConversationAsyncProjectionHandler.ConversationReadModelProjectionType],
            "dispatch-reconcile-terminal-1",
            fingerprint);

        ProjectionDispatchResponse response = await harness.PostAsyncProjectionReconcileAsync(dispatchRequest, ct);
        response.Outcomes.Single().Status.ShouldBe(ProjectionDispatchStatus.Completed);

        harness.FlushTelemetry();

        harness.MetricExporter.Points.ShouldNotContain(point =>
            point.InstrumentName == ConversationTelemetryDefinitions.PublicationFailures.Name);
    }

    /// <summary>
    /// Conflicting flags and denied or missing advisory reads emit no freshness or rebuild metrics.
    /// </summary>
    [Fact]
    public async Task ConflictingDeniedAndMissingAdvisoryReadsShouldEmitNoMetrics()
    {
        CancellationToken ct = TestContext.Current.CancellationToken;
        using ConversationTelemetryHostHarness harness = new(SentinelTenant);

        // 1. Denied tenant with conflicting flags -> Unavailable without emitting telemetry
        harness.TenantAccess.AllowReads = false;
        ConversationDetailResult deniedConflict = await harness.PostDetailQueryAsync(
            Tenant,
            Conversation,
            SentinelActor,
            SentinelCorrelation,
            ct,
            """{"advisoryMetadataOnly":true,"nativeMembershipOnly":true}"""u8.ToArray());
        deniedConflict.FreshnessState.ShouldBe(ProjectionTrustState.Unavailable);

        // 2. Authorized tenant with conflicting flags -> Unavailable without emitting telemetry
        harness.TenantAccess.AllowReads = true;
        ConversationDetailResult authorizedConflict = await harness.PostDetailQueryAsync(
            Tenant,
            Conversation,
            SentinelActor,
            SentinelCorrelation,
            ct,
            """{"advisoryMetadataOnly":true,"nativeMembershipOnly":true}"""u8.ToArray());
        authorizedConflict.FreshnessState.ShouldBe(ProjectionTrustState.Unavailable);

        // 3. Denied tenant on advisory-only read -> Forbidden without emitting telemetry
        harness.TenantAccess.AllowReads = false;
        ConversationDetailResult deniedAdvisory = await harness.PostDetailQueryAsync(
            Tenant,
            Conversation,
            SentinelActor,
            SentinelCorrelation,
            ct,
            """{"advisoryMetadataOnly":true}"""u8.ToArray());
        deniedAdvisory.FreshnessState.ShouldBe(ProjectionTrustState.Forbidden);

        // 4. Authorized tenant on advisory-only read with missing metadata -> Forbidden without emitting telemetry
        harness.TenantAccess.AllowReads = true;
        ConversationDetailResult missingAdvisory = await harness.PostDetailQueryAsync(
            Tenant,
            Conversation,
            SentinelActor,
            SentinelCorrelation,
            ct,
            """{"advisoryMetadataOnly":true}"""u8.ToArray());
        missingAdvisory.FreshnessState.ShouldBe(ProjectionTrustState.Forbidden);

        AssertNoReadMetrics(harness);
    }

    [Fact]
    public async Task AuthorizedAdvisoryStoreFailureShouldEmitOneUnavailableMeasurement()
    {
        CancellationToken ct = TestContext.Current.CancellationToken;
        using ConversationTelemetryHostHarness harness = new(SentinelTenant, enableReadFaults: true);
        harness.ReadModelStoreWrapper.ReadFailure = _ => new IOException("simulated advisory store outage");
        ConversationDetailResult failedAdvisory = await harness.PostDetailQueryAsync(
            Tenant,
            Conversation,
            SentinelActor,
            SentinelCorrelation,
            ct,
            """{"advisoryMetadataOnly":true}"""u8.ToArray());
        failedAdvisory.FreshnessState.ShouldBe(ProjectionTrustState.Unavailable);

        harness.FlushTelemetry();
        harness.MetricExporter.Points
            .Where(point => point.InstrumentName == ConversationTelemetryDefinitions.ProjectionFreshness.Name
                && point.Tags.GetValueOrDefault("freshness_class") == "unavailable"
                && point.Tags.GetValueOrDefault("lag_class") == "unavailable")
            .Select(point => point.Value).ShouldBe([1L]);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public async Task AdvisoryReadsShouldNotRecordFreshnessWhenEitherAccessCheckThrows(int successfulChecks)
    {
        CancellationToken ct = TestContext.Current.CancellationToken;
        using ConversationTelemetryHostHarness harness = new(SentinelTenant);
        harness.TenantAccess.ReadFailure = () => successfulChecks-- == 0
            ? new IOException("simulated tenant access outage")
            : null;

        ConversationDetailResult result = await harness.PostDetailQueryAsync(
            Tenant, Conversation, SentinelActor, SentinelCorrelation, ct,
            """{"advisoryMetadataOnly":true}"""u8.ToArray());

        result.FreshnessState.ShouldBe(ProjectionTrustState.Unavailable);
        successfulChecks.ShouldBe(-1);
        AssertNoReadMetrics(harness);
    }

    [Fact]
    public async Task UnconfiguredAdvisoryReaderShouldNotRecordFreshness()
    {
        CancellationToken ct = TestContext.Current.CancellationToken;
        using ConversationTelemetryHostHarness harness = new(SentinelTenant, configureServices: services =>
        {
            services.RemoveAll<ConversationQueryHandler>();
            services.AddScoped(provider => new ConversationQueryHandler(
                provider.GetRequiredService<IConversationTenantAccessService>(),
                provider.GetRequiredService<IConversationProjectionReadStore>(),
                provider.GetRequiredService<ConversationProjectionReadService>(),
                provider.GetRequiredService<IQueryCursorCodec>()));
        });

        ConversationDetailResult result = await harness.PostDetailQueryAsync(
            Tenant, Conversation, SentinelActor, SentinelCorrelation, ct,
            """{"advisoryMetadataOnly":true}"""u8.ToArray());

        result.FreshnessState.ShouldBe(ProjectionTrustState.Unavailable);
        AssertNoReadMetrics(harness);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task AsyncProjectionReadExceptionShouldExportOneBoundedFailureWithoutContent(bool rebuild)
    {
        CancellationToken ct = TestContext.Current.CancellationToken;
        using ConversationTelemetryHostHarness harness = new(SentinelTenant, enableReadFaults: true);

        string fingerprint = await harness.GetProjectionCatalogFingerprintAsync(ct);
        harness.ReadModelStoreWrapper.ReadFailure = _ => new IOException(SentinelMessageContent);

        ProjectionDispatchRequest request = new(
            rebuild ? CreateRebuildRequest() : EmptyProjectionRequest(),
            [ConversationAsyncProjectionHandler.ConversationReadModelProjectionType],
            "projection-store-exception", fingerprint);
        ProjectionDispatchResponse response = rebuild
            ? await harness.PostAsyncProjectionRebuildAsync(request, ct)
            : await harness.PostAsyncProjectionReconcileAsync(request, ct);
        AssertHandlerFailure(response);
        AssertFailureCount(harness, "transientfailure", 1);

        harness.LogExporter.Entries.Where(entry => entry.CategoryName ==
            typeof(ConversationProjectionTelemetry).FullName).Count(entry =>
            entry.FormattedMessage.Contains("ConversationPublicationFailure", StringComparison.Ordinal))
            .ShouldBe(1);
        foreach (ConversationTelemetryLogEntry entry in harness.LogExporter.Entries)
        {
            AssertLogOmitsSentinels(entry, [SentinelMessageContent]);
        }
    }

    [Fact]
    public async Task UnsupportedDomainRebuildShouldEmitOneUnsupportedSchemaFailure()
    {
        CancellationToken ct = TestContext.Current.CancellationToken;
        using ConversationTelemetryHostHarness harness = new(SentinelTenant);
        using IServiceScope scope = harness.Factory.Services.CreateScope();
        ConversationAsyncProjectionHandler handler = GetProjectionHandler(scope.ServiceProvider);

        _ = await Should.ThrowAsync<ArgumentException>(() => handler.PrepareRebuildAsync(
            CreateRebuildRequest() with { Domain = "unsupported-domain" }, "rebuild-unsupported-domain-1", ct));

        AssertFailureCount(harness, "unsupportedschema", 1);
    }

    [Theory]
    [InlineData(false, true)]
    [InlineData(true, true)]
    [InlineData(false, false)]
    [InlineData(true, false)]
    public async Task ProjectionFailureMetricsShouldDistinguishCallerCancellation(
        bool rebuild, bool callerCancellation)
    {
        using ConversationTelemetryHostHarness harness = new(SentinelTenant, enableReadFaults: true);
        using IServiceScope scope = harness.Factory.Services.CreateScope();
        using CancellationTokenSource caller = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        bool readStarted = false;
        harness.ReadModelStoreWrapper.ReadFailure = token =>
        {
            readStarted = true;
            if (callerCancellation)
            {
                caller.Cancel();
            }

            return new OperationCanceledException(token);
        };

        ConversationAsyncProjectionHandler handler = GetProjectionHandler(scope.ServiceProvider);
        _ = await Should.ThrowAsync<OperationCanceledException>(() => rebuild
            ? handler.PrepareRebuildAsync(CreateRebuildRequest(), "rebuild-cancellation", caller.Token)
            : handler.ReconcileAsync(EmptyProjectionRequest(), "reconcile-cancellation", caller.Token));

        readStarted.ShouldBeTrue();
        caller.IsCancellationRequested.ShouldBe(callerCancellation);
        if (callerCancellation)
        {
            harness.FlushTelemetry();
            harness.MetricExporter.Points.ShouldNotContain(point =>
                point.InstrumentName == ConversationTelemetryDefinitions.PublicationFailures.Name);
        }
        else
        {
            AssertFailureCount(harness, "transientfailure", 1);
        }
    }

    [Fact]
    public async Task ThrowingTelemetryShouldNotRetryRecordingOrReplaceProjectionFailure()
    {
        CancellationToken ct = TestContext.Current.CancellationToken;
        IConversationProjectionTelemetry telemetry = Substitute.For<IConversationProjectionTelemetry>();
        telemetry.When(candidate => candidate.RecordPublicationFailure(
                Arg.Any<ConversationPublicationFailureClass>(), Arg.Any<string>()))
            .Do(_ => throw new InvalidOperationException("simulated telemetry provider failure"));
        using ConversationTelemetryHostHarness harness = new(SentinelTenant, enableReadFaults: true, configureServices: services =>
        {
            services.RemoveAll<IConversationProjectionTelemetry>();
            services.AddSingleton(telemetry);
        });

        const string dispatchId = "reconcile-telemetry-failure";
        ConversationProjectionStoreOptions storeOptions = harness.Factory.Services.GetRequiredService<ConversationProjectionStoreOptions>();
        harness.ReadModelStore.SeedRaw(storeOptions.StateStoreName,
            ConversationProjectionReadModelKeys.ResolutionProofKey(Tenant, Conversation),
            new ConversationResolutionMetadataProof(null, Barrier: new(1, dispatchId)));
        string fingerprint = await harness.GetProjectionCatalogFingerprintAsync(ct);
        ProjectionDispatchResponse reconcileResponse = await harness.PostAsyncProjectionReconcileAsync(
            new(EmptyProjectionRequest(), [ConversationAsyncProjectionHandler.ConversationReadModelProjectionType],
                dispatchId, fingerprint), ct);
        reconcileResponse.Outcomes.ShouldHaveSingleItem().Status.ShouldBe(ProjectionDispatchStatus.Retryable);
        telemetry.Received(1).RecordPublicationFailure(ConversationPublicationFailureClass.TransientFailure, Arg.Any<string>());
        telemetry.ClearReceivedCalls();

        IOException storeError = new("simulated rebuild store failure");
        harness.ReadModelStoreWrapper.ReadFailure = _ => storeError;
        using IServiceScope scope = harness.Factory.Services.CreateScope();
        ConversationAsyncProjectionHandler handler = GetProjectionHandler(scope.ServiceProvider);
        IOException actual = await Should.ThrowAsync<IOException>(() =>
            handler.PrepareRebuildAsync(CreateRebuildRequest(), "rebuild-telemetry-failure", ct));
        actual.ShouldBeSameAs(storeError);
        telemetry.Received(1).RecordPublicationFailure(ConversationPublicationFailureClass.TransientFailure, Arg.Any<string>());
    }

    /// <summary>
    /// Rebuild preparation rejecting a reused operation identity with <c>DeliveryIdentityConflict</c>
    /// exports <c>conversations.publication.failures</c> with <c>failure_class=replayrequired</c>.
    /// </summary>
    [Fact]
    public async Task PrepareRebuildAsyncDeliveryIdentityConflictShouldEmitReplayRequiredFailure()
    {
        CancellationToken ct = TestContext.Current.CancellationToken;
        using ConversationTelemetryHostHarness harness = new(SentinelTenant);

        const string operationId = "rebuild-identity-conflict-1";
        ConversationProjectionStoreOptions storeOptions = harness.Factory.Services.GetRequiredService<ConversationProjectionStoreOptions>();
        ConversationProjectionDispatchLedger existingLedger = new(
            operationId,
            "different-request-fingerprint",
            Tenant,
            Conversation,
            BaselineUtc,
            ConversationProjectionDispatchStatus.Completed);
        harness.ReadModelStore.SeedRaw(
            storeOptions.StateStoreName,
            ConversationProjectionReadModelKeys.DispatchLedgerKey(operationId),
            existingLedger);

        ConversationEventMetadata createdMeta = new(
            SchemaVersion.Current,
            "event-rebuild-conflict-1",
            ConversationEventType.ConversationCreated,
            Tenant,
            Conversation,
            SentinelCorrelation,
            BaselineUtc,
            new PartyId(SentinelActor),
            "cause-rebuild");
        ConversationCreated created = new(createdMeta, Label: SentinelMessageContent);
        ProjectionEventDto createdDto = new(
            nameof(ConversationCreated),
            JsonSerializer.SerializeToUtf8Bytes(created, JsonSerializerOptions.Web),
            "json",
            1,
            BaselineUtc,
            SentinelCorrelation,
            "msg-rebuild-1",
            SentinelActor);
        ProjectionRequest rebuildRequest = new(
            SentinelTenant,
            ConversationProjectionHandler.ConversationDomain,
            SentinelConversation,
            [createdDto]);

        using (IServiceScope scope = harness.Factory.Services.CreateScope())
        {
            ConversationAsyncProjectionHandler asyncHandler = scope.ServiceProvider
                .GetServices<Hexalith.EventStore.DomainService.IAsyncDomainProjectionHandler>()
                .OfType<ConversationAsyncProjectionHandler>()
                .Single();
            Hexalith.EventStore.DomainService.DomainProjectionRebuildRejectedException rejected =
                await Should.ThrowAsync<Hexalith.EventStore.DomainService.DomainProjectionRebuildRejectedException>(() =>
                    asyncHandler.PrepareRebuildAsync(rebuildRequest, operationId, ct));
            rejected.ReasonCode.ShouldBe(ProjectionDispatchReasonCodes.DeliveryIdentityConflict);
        }

        harness.FlushTelemetry();

        harness.MetricExporter.Points.ShouldContain(point =>
            point.InstrumentName == ConversationTelemetryDefinitions.PublicationFailures.Name
            && point.Value == 1L
            && point.Tags.GetValueOrDefault("failure_class") == "replayrequired");
    }

    /// <summary>
    /// Publication failures via both <see cref="ConversationPublicationService.TryMap"/> and live
    /// <c>POST /project/v2</c> (<c>conversation-read-model</c>) export bounded <c>conversations.publication.failures</c>
    /// metrics without altering existing failure responses.
    /// </summary>
    [Fact]
    public async Task PublicationFailuresViaHostAndMapperShouldExportBoundedFailureMetrics()
    {
        CancellationToken ct = TestContext.Current.CancellationToken;
        using ConversationTelemetryHostHarness harness = new(SentinelTenant);

        // 1. Live POST /project/v2 targeting conversation-read-model with empty event batch -> Failed(HandlerFailure) -> transientfailure
        string fingerprint = await harness.GetProjectionCatalogFingerprintAsync(ct);
        ProjectionRequest failingRequest = new(
            SentinelTenant,
            ConversationProjectionHandler.ConversationDomain,
            SentinelConversation,
            []);
        ProjectionDispatchRequest dispatchRequest = new(
            failingRequest,
            [ConversationAsyncProjectionHandler.ConversationReadModelProjectionType],
            "dispatch-telemetry-failure-1",
            fingerprint);

        ProjectionDispatchResponse dispatchResponse = await harness.PostAsyncProjectionAsync(dispatchRequest, ct);
        ProjectionDispatchOutcome outcome = dispatchResponse.Outcomes.Single();
        outcome.Status.ShouldBe(ProjectionDispatchStatus.Failed);
        outcome.ReasonCode.ShouldBe(ProjectionDispatchReasonCodes.HandlerFailure);

        // 1b. Host-resolved ConversationAsyncProjectionHandler with unsupported route -> Failed(UnsupportedRoute) -> unsupportedschema
        using (IServiceScope scope = harness.Factory.Services.CreateScope())
        {
            ConversationAsyncProjectionHandler asyncHandler = scope.ServiceProvider
                .GetServices<Hexalith.EventStore.DomainService.IAsyncDomainProjectionHandler>()
                .OfType<ConversationAsyncProjectionHandler>()
                .Single();
            ProjectionRequest unsupportedRouteRequest = new(SentinelTenant, "unsupported-domain", SentinelConversation, []);
            Hexalith.EventStore.DomainService.DomainProjectionHandlerResult routeFailure =
                await asyncHandler.ProjectAsync(unsupportedRouteRequest, "dispatch-unsupported-route-1", ct);
            routeFailure.Status.ShouldBe(ProjectionDispatchStatus.Failed);
            routeFailure.ReasonCode.ShouldBe(ProjectionDispatchReasonCodes.UnsupportedRoute);
        }

        // 2. Host-resolved ConversationPublicationService.TryMap covering all four bounded failure classes
        ConversationPublicationService publicationService = harness.Factory.Services.GetRequiredService<ConversationPublicationService>();

        ConversationEventMetadata unsupportedSchemaMeta = new(
            new SchemaVersion(99),
            "event-unsupported-schema",
            ConversationEventType.MessageAppended,
            Tenant,
            Conversation,
            SentinelCorrelation,
            BaselineUtc,
            new PartyId(SentinelActor),
            "cause-1");
        MessageAppended unsupportedPayload = new(
            unsupportedSchemaMeta,
            new MessageId("msg-1"),
            new PartyId(SentinelActor),
            SentinelMessageContent);
        publicationService.TryMap(PersistedConversationEvent.Success(Tenant, unsupportedPayload)).IsPublished.ShouldBeFalse();

        ConversationEventMetadata validMeta = unsupportedSchemaMeta with
        {
            SchemaVersion = SchemaVersion.Current,
            EventId = "event-valid",
        };
        MessageAppended validPayload = unsupportedPayload with { Metadata = validMeta };
        publicationService.TryMap(new PersistedConversationEvent(ConversationPersistenceOutcome.FailedTenantCheck, Tenant, validPayload))
            .IsPublished.ShouldBeFalse();
        publicationService.TryMap(new PersistedConversationEvent(ConversationPersistenceOutcome.IdempotencyConflict, Tenant, validPayload))
            .IsPublished.ShouldBeFalse();
        publicationService.TryMap(new PersistedConversationEvent(ConversationPersistenceOutcome.FailedPersistence, Tenant, validPayload))
            .IsPublished.ShouldBeFalse();

        harness.FlushTelemetry();

        harness.MetricExporter.Points.ShouldContain(point =>
            point.InstrumentName == ConversationTelemetryDefinitions.PublicationFailures.Name
            && point.Value == 2L
            && point.Tags.GetValueOrDefault("failure_class") == "unsupportedschema");
        harness.MetricExporter.Points.ShouldContain(point =>
            point.InstrumentName == ConversationTelemetryDefinitions.PublicationFailures.Name
            && point.Value == 1L
            && point.Tags.GetValueOrDefault("failure_class") == "tenantviolation");
        harness.MetricExporter.Points.ShouldContain(point =>
            point.InstrumentName == ConversationTelemetryDefinitions.PublicationFailures.Name
            && point.Value == 1L
            && point.Tags.GetValueOrDefault("failure_class") == "replayrequired");
        harness.MetricExporter.Points.ShouldContain(point =>
            point.InstrumentName == ConversationTelemetryDefinitions.PublicationFailures.Name
            && point.Value == 2L
            && point.Tags.GetValueOrDefault("failure_class") == "transientfailure");
    }

    /// <summary>
    /// End-to-end non-disclosure check: sentinel tenant, conversation, actor, correlation IDs, and message content
    /// are omitted from all exported metric attributes and emitted telemetry logs.
    /// </summary>
    [Fact]
    public async Task ExportedMetricsAndTelemetryLogsShouldOmitIdentifiersAndMessageContent()
    {
        CancellationToken ct = TestContext.Current.CancellationToken;
        using ConversationTelemetryHostHarness harness = new(SentinelTenant);

        ProjectionFreshnessV1 current = CreateFreshness(ProjectionTrustState.Current, ProjectionFreshnessReasonCode.Current);
        ProjectionFreshnessV1 rebuilding = CreateFreshness(ProjectionTrustState.Rebuilding, ProjectionFreshnessReasonCode.Rebuilding);
        ConversationProjectedReadModels currentModels = CreateModels(Tenant, Conversation, current);
        ConversationProjectedReadModels rebuildingModels = CreateModels(Tenant, Conversation, rebuilding);

        // Execute current detail, rebuilding detail, and current list reads carrying all five sentinels
        harness.ProjectionStore.DetailModels = currentModels;
        harness.ProjectionStore.ListSnapshot = new ConversationProjectionIndexSnapshot { Summaries = [currentModels.Summary] };
        _ = await harness.PostDetailQueryAsync(Tenant, Conversation, SentinelActor, SentinelCorrelation, ct);
        _ = await harness.PostListQueryAsync(Tenant, SentinelActor, SentinelCorrelation, ct);

        harness.ProjectionStore.DetailModels = rebuildingModels;
        _ = await harness.PostDetailQueryAsync(Tenant, Conversation, SentinelActor, SentinelCorrelation, ct);

        // Execute live POST /project/v2 failure carrying sentinel identifiers and message content in the event payload
        string fingerprint = await harness.GetProjectionCatalogFingerprintAsync(ct);
        byte[] secretBytes = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(new
        {
            text = SentinelMessageContent,
            tenantId = SentinelTenant,
            conversationId = SentinelConversation,
            actor = SentinelActor,
            correlationId = SentinelCorrelation,
        }));
        ProjectionEventDto malformedEvent = new(
            "InvalidEventType",
            secretBytes,
            "json",
            1,
            BaselineUtc,
            SentinelCorrelation,
            "msg-sentinel-1",
            SentinelActor);
        ProjectionDispatchRequest failingDispatch = new(
            new ProjectionRequest(SentinelTenant, ConversationProjectionHandler.ConversationDomain, SentinelConversation, [malformedEvent]),
            [ConversationAsyncProjectionHandler.ConversationReadModelProjectionType],
            "dispatch-sentinel-privacy-1",
            fingerprint);
        ProjectionDispatchResponse dispatchResponse = await harness.PostAsyncProjectionAsync(failingDispatch, ct);
        dispatchResponse.Outcomes.Single().Status.ShouldBe(ProjectionDispatchStatus.Failed);

        // Execute rejected ConversationPublicationService.TryMap carrying all five sentinels
        ConversationPublicationService publicationService = harness.Factory.Services.GetRequiredService<ConversationPublicationService>();
        ConversationEventMetadata metadata = new(
            new SchemaVersion(99),
            "event-sentinel-1",
            ConversationEventType.MessageAppended,
            Tenant,
            Conversation,
            SentinelCorrelation,
            BaselineUtc,
            new PartyId(SentinelActor),
            "cause-sentinel");
        MessageAppended secretMessageEvent = new(
            metadata,
            new MessageId("msg-sentinel-2"),
            new PartyId(SentinelActor),
            SentinelMessageContent);
        publicationService.TryMap(PersistedConversationEvent.Success(Tenant, secretMessageEvent)).IsPublished.ShouldBeFalse();

        harness.FlushTelemetry();

        string[] allMetricSentinels = [SentinelTenant, SentinelConversation, SentinelActor, SentinelCorrelation, SentinelMessageContent];
        string[] allLogSentinels = [SentinelTenant, SentinelConversation, SentinelActor, SentinelMessageContent];

        List<ConversationTelemetryMetricPoint> points = [.. harness.MetricExporter.Points];
        points.ShouldNotBeEmpty();
        points.ShouldContain(point => point.InstrumentName == ConversationTelemetryDefinitions.ProjectionFreshness.Name);
        points.ShouldContain(point => point.InstrumentName == ConversationTelemetryDefinitions.ProjectionRebuild.Name);
        points.ShouldContain(point => point.InstrumentName == ConversationTelemetryDefinitions.PublicationFailures.Name);

        foreach (ConversationTelemetryMetricPoint point in points)
        {
            point.MeterName.ShouldBe(ConversationTelemetryDefinitions.MeterName);
            foreach ((string key, string value) in point.Tags)
            {
                AllowedMetricKeys.ShouldContain(key);
                ValidateApprovedTagValue(key, value);
                foreach (string sentinel in allMetricSentinels)
                {
                    key.ShouldNotContain(sentinel, Case.Insensitive);
                    value.ShouldNotContain(sentinel, Case.Insensitive);
                }
            }
        }

        List<ConversationTelemetryLogEntry> allLogs = [.. harness.LogExporter.Entries];
        List<ConversationTelemetryLogEntry> projectionLogs =
        [
            .. allLogs.Where(entry => string.Equals(
                entry.CategoryName,
                typeof(ConversationProjectionTelemetry).FullName,
                StringComparison.Ordinal)),
        ];
        projectionLogs.ShouldNotBeEmpty();

        foreach (ConversationTelemetryLogEntry entry in allLogs)
        {
            AssertLogOmitsSentinels(entry, allLogSentinels);
        }

        foreach (ConversationTelemetryLogEntry entry in projectionLogs)
        {
            AssertLogOmitsSentinels(entry, [SentinelCorrelation]);
        }
    }

    private static ProjectionFreshnessV1 CreateFreshness(
        ProjectionTrustState state,
        ProjectionFreshnessReasonCode reasonCode,
        bool isStale = false)
        => new(
            SchemaVersion.Current,
            "pos:0000000001",
            1,
            BaselineUtc,
            BaselineUtc,
            isStale ? TimeSpan.FromMinutes(10) : TimeSpan.Zero,
            isStale,
            state,
            reasonCode);

    private static ConversationProjectedReadModels CreateModels(
        TenantId tenant,
        ConversationId conversation,
        ProjectionFreshnessV1 freshness)
    {
        PartyId author = new(SentinelActor);
        ConversationSummaryProjectionV1 summary = new(
            SchemaVersion.Current,
            tenant,
            conversation,
            freshness,
            nameof(ConversationProjectionLifecycleState.Open),
            Label: SentinelMessageContent,
            ParticipantPartyIds: [author]);
        ConversationDetailProjectionV1 detail = new(
            SchemaVersion.Current,
            tenant,
            conversation,
            freshness,
            nameof(ConversationProjectionLifecycleState.Open),
            Label: SentinelMessageContent,
            Messages:
            [
                new ConversationTimelineMessageProjectionV1(
                    new MessageId("msg-timeline-1"),
                    author,
                    SentinelMessageContent,
                    BaselineUtc),
            ]);
        return new ConversationProjectedReadModels(summary, detail);
    }

    private static ProjectionRequest EmptyProjectionRequest()
        => new(SentinelTenant, ConversationProjectionHandler.ConversationDomain, SentinelConversation, []);

    private static ProjectionRequest CreateRebuildRequest()
    {
        ConversationEventMetadata metadata = new(
            SchemaVersion.Current, "event-telemetry-rebuild", ConversationEventType.ConversationCreated,
            Tenant, Conversation, SentinelCorrelation, BaselineUtc, new PartyId(SentinelActor), "cause-telemetry-rebuild");
        ConversationCreated created = new(metadata, Label: SentinelMessageContent);
        ProjectionEventDto dto = new(
            nameof(ConversationCreated), JsonSerializer.SerializeToUtf8Bytes(created, JsonSerializerOptions.Web),
            "json", 1, BaselineUtc, SentinelCorrelation, "msg-telemetry-rebuild", SentinelActor);
        return new(SentinelTenant, ConversationProjectionHandler.ConversationDomain, SentinelConversation, [dto])
        {
            RebuildSourceHeadSequence = 1,
        };
    }

    private static ConversationAsyncProjectionHandler GetProjectionHandler(IServiceProvider services)
        => services.GetServices<IAsyncDomainProjectionHandler>().OfType<ConversationAsyncProjectionHandler>().Single();

    private static void AssertNoReadMetrics(ConversationTelemetryHostHarness harness)
    {
        harness.FlushTelemetry();
        harness.MetricExporter.Points.ShouldNotContain(point =>
            point.InstrumentName == ConversationTelemetryDefinitions.ProjectionFreshness.Name
            || point.InstrumentName == ConversationTelemetryDefinitions.ProjectionRebuild.Name);
    }

    private static void AssertHandlerFailure(ProjectionDispatchResponse response)
    {
        ProjectionDispatchOutcome outcome = response.Outcomes.ShouldHaveSingleItem();
        outcome.Status.ShouldBe(ProjectionDispatchStatus.Indeterminate);
        outcome.ReasonCode.ShouldBe(ProjectionDispatchReasonCodes.HandlerFailure);
    }

    private static void AssertFailureCount(ConversationTelemetryHostHarness harness, string failureClass, long count)
    {
        harness.FlushTelemetry();
        harness.MetricExporter.Points
            .Where(point => point.InstrumentName == ConversationTelemetryDefinitions.PublicationFailures.Name
                && point.Tags.GetValueOrDefault("failure_class") == failureClass)
            .Select(point => point.Value).ShouldBe([count]);
    }

    private static void ValidateApprovedTagValue(string key, string value)
    {
        switch (key)
        {
            case "freshness_class":
            case "rebuild_class":
                AllowedFreshnessValues.ShouldContain(value);
                break;
            case "lag_class":
                AllowedLagValues.ShouldContain(value);
                break;
            case "failure_class":
                AllowedFailureValues.ShouldContain(value);
                break;
            default:
                throw new InvalidOperationException($"Unexpected metric attribute key '{key}'.");
        }
    }

    private static void AssertLogOmitsSentinels(ConversationTelemetryLogEntry entry, string[] sentinels)
    {
        foreach (string sentinel in sentinels)
        {
            entry.FormattedMessage.ShouldNotContain(sentinel, Case.Insensitive);
            if (entry.Body is not null)
            {
                entry.Body.ShouldNotContain(sentinel, Case.Insensitive);
            }

            entry.ExceptionText?.ShouldNotContain(sentinel, Case.Insensitive);

            foreach ((string key, string value) in entry.Attributes)
            {
                key.ShouldNotContain(sentinel, Case.Insensitive);
                value.ShouldNotContain(sentinel, Case.Insensitive);
            }

            foreach (KeyValuePair<string, string> scope in entry.ScopeAttributes)
            {
                scope.Key.ShouldNotContain(sentinel, Case.Insensitive);
                scope.Value.ShouldNotContain(sentinel, Case.Insensitive);
            }
        }
    }
}
