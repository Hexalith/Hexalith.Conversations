// <copyright file="ConversationTenantIndexReadMatrixTest.cs" company="ITANEO">
// Copyright (c) ITANEO. All rights reserved.
// Licensed under the MIT License.
// </copyright>

using System.Security.Claims;

using Hexalith.Conversations.Contracts.Events;
using Hexalith.Conversations.Contracts.Identifiers;
using Hexalith.Conversations.Contracts.Projections;
using Hexalith.Conversations.Contracts.Queries;
using Hexalith.Conversations.Contracts.TrustStates;
using Hexalith.Conversations.Contracts.Versioning;
using Hexalith.Conversations.Server.Projections;
using Hexalith.Conversations.Server.Queries;
using Hexalith.Conversations.Server.TenantAccess;
using Hexalith.Conversations.Server.Tests.ResolutionMetadata;
using Hexalith.EventStore.Client.Projections;
using Hexalith.EventStore.Client.Queries;
using Hexalith.EventStore.Contracts.Queries;
using Hexalith.EventStore.DomainService;
using Hexalith.EventStore.ServiceDefaults.Authentication;
using Hexalith.EventStore.Testing.Fakes;

using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Hexalith.Conversations.Server.Tests.Queries;

/// <summary>
/// AD-7 list, detail and advisory probes cover authorization and read-only behavior,
/// including the unsafe Ready shape that requires an external list fence.
/// </summary>
public sealed class ConversationTenantIndexReadMatrixTest
{
    private static readonly TenantId Tenant = ResolutionMetadataFixture.Tenant;
    private static readonly ConversationId Conversation = ResolutionMetadataFixture.Conversation;
    private static readonly PartyId Actor = new("party-matrix");
    private static readonly DateTimeOffset Started = new(2026, 10, 7, 9, 0, 0, TimeSpan.Zero);
    private static readonly string StoreName = ConversationProjectionReadModelKeys.StateStoreName;
    private static readonly string IndexKey = ConversationProjectionReadModelKeys.TenantIndexKey(Tenant);
    private static readonly IDataProtectionProvider DataProtection = new EphemeralDataProtectionProvider();

    /// <summary>The states every query path is exercised in.</summary>
    public static TheoryData<string> States => new()
    {
        "ready-empty",
        "suspect-ready-empty",
        "ready-one",
        "v1",
        "rebuilding",
        "gap",
        "missing",
        "duplicate",
        "contradictory",
        "provider-failure",
    };

    /// <summary>Each matrix row maps to its public list state, reason and safe next action.</summary>
    /// <param name="state">The persisted index state.</param>
    /// <param name="freshness">The expected public freshness state.</param>
    /// <param name="reason">The expected public reason code.</param>
    /// <param name="rows">The expected page size.</param>
    /// <param name="nextAction">The exact safe next action; a non-ready page never claims to be complete.</param>
    /// <returns>A task.</returns>
    [Theory]
    [InlineData("ready-empty", "Current", "current", 0, "No accessible matches.")]
    // Private hazard control. The reader cannot distinguish an old writer's empty index from a legitimate one.
    [InlineData("suspect-ready-empty", "Current", "current", 0, "No accessible matches.")]
    [InlineData("ready-one", "Current", "current", 1, "Accessible results are complete for the supplied filters.")]
    [InlineData("v1", "Rebuilding", "rebuilding", 1, "Retry after the read model finishes rebuilding.")]
    [InlineData("rebuilding", "Rebuilding", "rebuilding", 1, "Retry after the read model finishes rebuilding.")]
    [InlineData("gap", "Rebuilding", "gap_detected", 1, "Retry after the read model finishes rebuilding.")]
    [InlineData("missing", "Unavailable", "unavailable", 0, "Retry after the read model is available.")]
    [InlineData("provider-failure", "Unavailable", "unavailable", 0, "Retry after the read model is available.")]
    [InlineData("duplicate", "Unavailable", "metadata_contradictory", 0, "Retry after the read model is available.")]
    [InlineData("contradictory", "Unavailable", "metadata_contradictory", 0, "Retry after the read model is available.")]
    public async Task ListShouldMapEveryLifecycleState(string state, string freshness, string reason, int rows, string nextAction)
    {
        WriteLedgerStore store = await SeedAsync(state);

        ConversationListResult result = await Handler(store, new ResolutionMetadataAccess()).ListAsync(
            new ListConversationsQuery(SchemaVersion.Current, Tenant, "actor", "correlation-matrix"),
            TestContext.Current.CancellationToken);

        result.FreshnessState.ShouldBe(ProjectionTrustState.Parse(freshness));
        result.ReasonCode.ShouldBe(ProjectionFreshnessReasonCode.Parse(reason));
        result.Conversations.Count.ShouldBe(rows);
        result.SafeNextAction.ShouldBe(nextAction);
        result.Page.ContinuationCursor.ShouldBeNull();
        store.Writes.ShouldBeEmpty();
    }

    /// <summary>A withheld row must not be skipped by a cursor, even when a later row exists.</summary>
    /// <param name="legacy">Whether to use a v1 index or a partially rebuilt v2 index.</param>
    /// <returns>A task.</returns>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task PartialPageShouldReturnOnlyVerifiedRowsWithoutUnsafeContinuation(bool legacy)
    {
        InMemoryReadModelStore inner = new();
        ConversationProjectedReadModels[] rows =
        [
            Models("dispatch-a", new ConversationId("row-a")),
            Models("dispatch-b", new ConversationId("row-b")),
            Models("dispatch-c", new ConversationId("row-c")),
        ];
        // All timestamps tie. The first page in ordinal order contains a valid row and one missing its detail.
        foreach (ConversationProjectedReadModels row in new[] { rows[0], rows[2] })
        {
            inner.SeedRaw(StoreName, ConversationProjectionReadModelKeys.ConversationKey(Tenant, row.Summary.ConversationId), row);
        }

        inner.SeedRaw(StoreName, IndexKey, new ConversationProjectionIndexReadModel
        {
            SchemaVersion = legacy ? 1 : ConversationProjectionIndexReadModel.LifecycleSchemaVersion,
            Lifecycle = legacy ? null : ConversationProjectionIndexLifecycle.Rebuilding,
            Summaries = rows.Select(row => row.Summary).ToArray(),
            Dispatches = rows.ToDictionary(row => row.Summary.ConversationId.Value,
                row => new ConversationProjectionDispatchReference(row.DispatchId, 1), StringComparer.Ordinal),
            Watermarks = legacy ? null : rows.ToDictionary(row => row.Summary.ConversationId.Value, _ => 1L, StringComparer.Ordinal),
        });
        WriteLedgerStore store = new(inner);
        ConversationListResult page = await Handler(store, new ResolutionMetadataAccess()).ListAsync(
            new ListConversationsQuery(SchemaVersion.Current, Tenant, "actor", "partial-page", Page: new ConversationPageRequest(2)),
            TestContext.Current.CancellationToken);

        page.FreshnessState.ShouldBe(ProjectionTrustState.Rebuilding);
        page.ReasonCode.ShouldBe(ProjectionFreshnessReasonCode.Rebuilding);
        page.Conversations.ShouldHaveSingleItem().ConversationId.ShouldBe(rows[0].Summary.ConversationId);
        page.Page.ContinuationCursor.ShouldBeNull();
        store.Writes.ShouldBeEmpty();
    }

    /// <summary>An unauthorized or nonexistent tenant is forbidden before any index read (unchanged).</summary>
    /// <returns>A task.</returns>
    [Fact]
    public async Task UnauthorizedTenantShouldBeForbiddenWithoutReadingTheIndex()
    {
        WriteLedgerStore store = await SeedAsync("ready-one");

        ConversationListResult result = await Handler(store, new ResolutionMetadataAccess { Denied = true }).ListAsync(
            new ListConversationsQuery(SchemaVersion.Current, Tenant, "actor", "correlation-matrix"),
            TestContext.Current.CancellationToken);

        result.FreshnessState.ShouldBe(ProjectionTrustState.Forbidden);
        result.ReasonCode.ShouldBe(ProjectionFreshnessReasonCode.Forbidden);
        store.ReadKeys.ShouldNotContain(IndexKey);
        store.Writes.ShouldBeEmpty();
    }

    /// <summary>AC 2: a write ledger around the list, detail and advisory queries records zero writes in every state.</summary>
    /// <param name="state">The persisted index state.</param>
    /// <returns>A task.</returns>
    [Theory]
    [MemberData(nameof(States))]
    public async Task QueryPathsShouldNeverWriteInAnyState(string state)
    {
        WriteLedgerStore store = await SeedAsync(state);
        ResolutionMetadataAccess access = new();
        ConversationQueryHandler handler = Handler(store, access);

        _ = await handler.ListAsync(
            new ListConversationsQuery(SchemaVersion.Current, Tenant, "actor", "correlation-matrix"),
            TestContext.Current.CancellationToken);
        ConversationDetailResult detail = await handler.GetAsync(
            new GetConversationQuery(SchemaVersion.Current, Tenant, "actor", "correlation-matrix", Conversation),
            TestContext.Current.CancellationToken);
        _ = await DispatchAdvisoryAsync(store, access);

        if (state is "missing" or "suspect-ready-empty")
        {
            detail.FreshnessState.ShouldBe(ProjectionTrustState.Rebuilding);
            detail.ReasonCode.ShouldBe(ProjectionFreshnessReasonCode.MixedGeneration);
            detail.Details.ShouldBeNull();
        }

        store.Reads.ShouldBeGreaterThan(0);
        store.Writes.ShouldBeEmpty();
    }

    /// <summary>A caller from another tenant cannot inspect or repair any projection state.</summary>
    /// <param name="state">The persisted index state.</param>
    /// <returns>A task.</returns>
    [Theory]
    [MemberData(nameof(States))]
    public async Task ForbiddenQueryPathsShouldNeverReadTheIndexOrWrite(string state)
    {
        WriteLedgerStore store = await SeedAsync(state);
        ResolutionMetadataAccess access = new() { AllowedTenant = "peer-tenant" };
        ConversationQueryHandler handler = Handler(store, access);

        ConversationListResult list = await handler.ListAsync(
            new ListConversationsQuery(SchemaVersion.Current, Tenant, "actor", "correlation-matrix"),
            TestContext.Current.CancellationToken);
        ConversationDetailResult detail = await handler.GetAsync(
            new GetConversationQuery(SchemaVersion.Current, Tenant, "actor", "correlation-matrix", Conversation),
            TestContext.Current.CancellationToken);
        QueryResult advisory = await DispatchAdvisoryAsync(store, access);

        list.FreshnessState.ShouldBe(ProjectionTrustState.Forbidden);
        list.Conversations.ShouldBeEmpty();
        list.Page.ContinuationCursor.ShouldBeNull();
        detail.FreshnessState.ShouldBe(ProjectionTrustState.Forbidden);
        detail.Details.ShouldBeNull();
        advisory.Success.ShouldBeFalse();
        advisory.ErrorMessage.ShouldBe("safe-denial");
        advisory.PayloadBytes.ShouldBeNull();
        access.Checks.ShouldBe(3);
        store.ReadKeys.ShouldBeEmpty();
        store.Writes.ShouldBeEmpty();
    }

    private static void SeedReadyEmpty(InMemoryReadModelStore store)
        => store.SeedRaw(StoreName, IndexKey, new ConversationProjectionIndexReadModel
        {
            SchemaVersion = ConversationProjectionIndexReadModel.LifecycleSchemaVersion,
            Lifecycle = ConversationProjectionIndexLifecycle.Ready,
            Watermarks = new Dictionary<string, long>(StringComparer.Ordinal),
        });

    private static async Task<WriteLedgerStore> SeedAsync(string state)
    {
        InMemoryReadModelStore inner = new();
        ConversationProjectionReadModelWriter writer = new(inner);
        ConversationProjectedReadModels models = Models("dispatch-matrix");
        Dictionary<string, ConversationProjectionDispatchReference> dispatch = new(StringComparer.Ordinal)
        {
            [Conversation.Value] = new(models.DispatchId, 1),
        };
        switch (state)
        {
            case "ready-empty":
                SeedReadyEmpty(inner);
                break;
            case "ready-one":
            case "provider-failure":
                SeedReadyEmpty(inner);
                await writer.PersistAsync(models, TestContext.Current.CancellationToken);
                break;
            case "v1":
                inner.SeedRaw(StoreName, ConversationProjectionReadModelKeys.ConversationKey(Tenant, Conversation), models);
                inner.SeedRaw(StoreName, IndexKey, new ConversationProjectionIndexReadModel { Summaries = [models.Summary], Dispatches = dispatch });
                break;
            case "rebuilding":
                await writer.PersistAsync(models, TestContext.Current.CancellationToken);
                break;
            case "gap":
                inner.SeedRaw(StoreName, ConversationProjectionReadModelKeys.ConversationKey(Tenant, Conversation), models);
                inner.SeedRaw(StoreName, IndexKey, V2(ConversationProjectionIndexLifecycle.Ready, [models.Summary], dispatch, watermark: 3));
                break;
            case "missing":
            case "suspect-ready-empty":
                inner.SeedRaw(StoreName, ConversationProjectionReadModelKeys.ConversationKey(Tenant, Conversation), models);
                if (state == "suspect-ready-empty")
                {
                    SeedReadyEmpty(inner);
                }

                break;
            case "duplicate":
                inner.SeedRaw(StoreName, IndexKey, V2(ConversationProjectionIndexLifecycle.Ready, [models.Summary, models.Summary], dispatch, watermark: 1));
                break;
            case "contradictory":
                inner.SeedRaw(StoreName, IndexKey, V2((ConversationProjectionIndexLifecycle)9, [models.Summary], dispatch, watermark: 1));
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(state));
        }

        return new WriteLedgerStore(inner) { FailReads = state == "provider-failure" };
    }

    private static ConversationProjectionIndexReadModel V2(
        ConversationProjectionIndexLifecycle lifecycle,
        IReadOnlyList<ConversationSummaryProjectionV1> summaries,
        IReadOnlyDictionary<string, ConversationProjectionDispatchReference> dispatches,
        long watermark)
        => new()
        {
            SchemaVersion = 2,
            Lifecycle = lifecycle,
            Watermarks = new Dictionary<string, long>(StringComparer.Ordinal) { [Conversation.Value] = watermark },
            Summaries = summaries,
            Dispatches = dispatches,
        };

    private static ConversationProjectedReadModels Models(string dispatchId, ConversationId? conversation = null)
        => new ConversationProjectionMaterializer().Project(
            Tenant,
            conversation ?? Conversation,
            [new ConversationProjectionEventRecord(1, new ConversationCreated(
                new ConversationEventMetadata(
                    SchemaVersion.Current,
                    "event-created-matrix",
                    ConversationEventType.ConversationCreated,
                    Tenant,
                    conversation ?? Conversation,
                    "correlation-matrix",
                    Started,
                    Actor),
                Label: "Matrix conversation"))],
            Started.AddSeconds(5),
            TimeSpan.FromDays(3650)) with
        {
            DispatchId = dispatchId,
        };

    private static ConversationQueryHandler Handler(WriteLedgerStore store, IConversationTenantAccessService access)
    {
        ConversationProjectionReadStore readStore = new(store);
        return new ConversationQueryHandler(
            access,
            readStore,
            new ConversationProjectionReadService(access, readStore),
            new QueryCursorCodec(DataProtection, ConversationQueryServiceCollectionExtensions.CursorCodecPurpose),
            Options.Create(new ConversationQueryCursorOptions()));
    }

    private static async Task<QueryResult> DispatchAdvisoryAsync(WriteLedgerStore store, IConversationTenantAccessService access)
    {
        QueryEnvelope query = ResolutionMetadataFixture.Query() with { QueryType = GetConversationAdvisoryMetadataQuery.QueryType };
        IHttpContextAccessor accessor = new HttpContextAccessor { HttpContext = new DefaultHttpContext() };
        List<Claim> claims =
        [
            new(EventStoreWorkloadAuthenticationDefaults.WorkloadClaimType, "eventstore"),
            new(EventStoreWorkloadAuthenticationDefaults.OperationClaimType, EventStoreWorkloadOperations.DomainServiceQuery),
            .. QueryCallerAuthorityBinding.Bind(query).Select(pair => new Claim(pair.Key, pair.Value)),
        ];
        accessor.HttpContext!.User = new(new ClaimsIdentity(claims, "Workload"));
        await using ServiceProvider provider = new ServiceCollection()
            .AddSingleton(accessor)
            .AddSingleton<IDomainQueryHandler>(new GetConversationAdvisoryMetadataDomainQueryHandler(access, accessor, store))
            .BuildServiceProvider();
        try
        {
            return await DomainQueryDispatcher.ExecuteAsync(provider, query, TestContext.Current.CancellationToken);
        }
        catch (InvalidOperationException) when (store.FailReads)
        {
            // A provider outage may surface from the advisory path; it still must not write.
            return QueryResult.Failure("provider-failure");
        }
    }

    /// <summary>Records every read and every write attempted through any SDK store seam.</summary>
    private sealed class WriteLedgerStore(InMemoryReadModelStore inner)
        : IReadModelStore, IReadModelBulkStore, IReadModelExpiringStore, IReadModelBatchStore, IReadModelConditionalEraser
    {
        public bool FailReads { get; init; }

        public int Reads { get; private set; }

        public List<string> ReadKeys { get; } = [];

        public List<string> Writes { get; } = [];

        public Task<ReadModelEntry<TValue>> GetAsync<TValue>(string storeName, string key, CancellationToken cancellationToken = default)
            where TValue : class
        {
            Read(key);
            return inner.GetAsync<TValue>(storeName, key, cancellationToken);
        }

        public Task<ReadModelEntry<TValue>> GetCompactedAsync<TValue>(string storeName, string key, CancellationToken cancellationToken = default)
            where TValue : class
        {
            Read(key);
            return inner.GetCompactedAsync<TValue>(storeName, key, cancellationToken);
        }

        public Task<IReadOnlyList<ReadModelBulkEntry<TValue>>> GetManyAsync<TValue>(
            string storeName, IReadOnlyList<string> keys, int parallelism, CancellationToken cancellationToken = default)
            where TValue : class
        {
            foreach (string key in keys)
            {
                Read(key);
            }

            return inner.GetManyAsync<TValue>(storeName, keys, parallelism, cancellationToken);
        }

        public Task<(bool Present, string Etag)> TryReadEtagAsync(string storeName, string key, CancellationToken cancellationToken = default)
        {
            Read(key);
            return inner.TryReadEtagAsync(storeName, key, cancellationToken);
        }

        public Task SaveAsync<TValue>(string storeName, string key, TValue value, CancellationToken cancellationToken = default)
            where TValue : class
        {
            Writes.Add($"save:{key}");
            return inner.SaveAsync(storeName, key, value, cancellationToken);
        }

        public Task<bool> TrySaveAsync<TValue>(string storeName, string key, TValue value, string etag, CancellationToken cancellationToken = default)
            where TValue : class
        {
            Writes.Add($"try-save:{key}");
            return inner.TrySaveAsync(storeName, key, value, etag, cancellationToken);
        }

        public Task<bool> TrySaveWithTimeToLiveAsync<TValue>(
            string storeName, string key, TValue value, string etag, TimeSpan timeToLive, CancellationToken cancellationToken = default)
            where TValue : class
        {
            Writes.Add($"try-save-ttl:{key}");
            return inner.TrySaveWithTimeToLiveAsync(storeName, key, value, etag, timeToLive, cancellationToken);
        }

        public Task<ReadModelBatchResult> ExecuteAsync(ReadModelBatch batch, CancellationToken cancellationToken = default)
        {
            Writes.Add("batch");
            return inner.ExecuteAsync(batch, cancellationToken);
        }

        public Task<bool> TryEraseAsync(string storeName, string key, string etag, CancellationToken cancellationToken = default)
        {
            Writes.Add($"erase:{key}");
            return inner.TryEraseAsync(storeName, key, etag, cancellationToken);
        }

        private void Read(string key)
        {
            Reads++;
            ReadKeys.Add(key);
            if (FailReads)
            {
                throw new InvalidOperationException("Synthetic read-model provider outage.");
            }
        }
    }
}
