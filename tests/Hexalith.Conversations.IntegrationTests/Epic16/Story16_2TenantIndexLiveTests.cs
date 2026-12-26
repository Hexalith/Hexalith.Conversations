// <copyright file="Story16_2TenantIndexLiveTests.cs" company="ITANEO">
// Copyright (c) ITANEO. All rights reserved.
// Licensed under the MIT License.
// </copyright>

using System.Reflection;
using System.Text.Json;
using System.Text.Json.Nodes;

using Dapr.Client;

using Hexalith.Commons.UniqueIds;
using Hexalith.Conversations.Contracts.Events;
using Hexalith.Conversations.Contracts.Identifiers;
using Hexalith.Conversations.Contracts.Projections;
using Hexalith.Conversations.Contracts.Queries;
using Hexalith.Conversations.Contracts.TrustStates;
using Hexalith.Conversations.Contracts.Versioning;
using Hexalith.Conversations.Events;
using Hexalith.Conversations.IntegrationTests.Projections;
using Hexalith.Conversations.Server.Projections;
using Hexalith.Conversations.Server.Queries;
using Hexalith.Conversations.Server.TenantAccess;
using Hexalith.EventStore.Client.Gateway;
using Hexalith.EventStore.Client.Projections;
using Hexalith.EventStore.Client.Subscriptions;
using Hexalith.EventStore.Contracts.Events;
using Hexalith.EventStore.Contracts.Identity;
using Hexalith.EventStore.Contracts.Projections;
using Hexalith.EventStore.DomainService;
using Hexalith.EventStore.Server.Events;
using Hexalith.EventStore.Testing.Fakes;
using Hexalith.Tenants.Client.Projections;
using Hexalith.Tenants.Contracts.Enums;
using Hexalith.Tenants.Contracts.Events;

using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace Hexalith.Conversations.IntegrationTests.Epic16;

/// <summary>
/// Exercises tenant index containment and rollback hazards (AD-7) over the production Dapr read-model store and Redis.
/// </summary>
/// <remarks>
/// Tenant events enter through the production consumer processor, the conversation through the production named
/// projection handler, and reads through the production query handler, all over the Dapr-backed SDK store.
/// </remarks>
[Collection(Story16_1LiveCollection.Name)]
public sealed class Story16_2TenantIndexLiveTests(Story16_1LiveFixture fixture)
{
    private const string Caller = "user-index-live";
    private static readonly Type Keys = typeof(ConversationProjectionReadModelWriter).Assembly
        .GetType("Hexalith.Conversations.Server.Projections.ConversationProjectionReadModelKeys", throwOnError: true)!;

    /// <summary>Tenant creation leaves the index absent. A separate Ready fixture tests the reader only.</summary>
    /// <returns>A task.</returns>
    [Fact]
    public async Task UnprovedTenantShouldStayUnavailableAndEstablishedReadyEmptyShouldBeCurrent()
    {
        string tenant = NewTenant();
        string complete = NewTenant();
        using LiveReplica replica = new(fixture);
        _ = await replica.AdmitMemberTenantAsync(tenant);
        _ = await replica.AdmitMemberTenantAsync(complete);
        await replica.SeedReadyAsync(complete);

        AssertUnavailable(await replica.ListAsync(tenant));
        (await replica.ReadIndexAsync(tenant)).Value.ShouldBeNull();

        ConversationListResult list = await replica.ListAsync(complete);
        list.FreshnessState.ShouldBe(ProjectionTrustState.Current);
        list.ReasonCode.ShouldBe(ProjectionFreshnessReasonCode.Current);
        list.Conversations.ShouldBeEmpty();
        list.Page.ContinuationCursor.ShouldBeNull();
        (await replica.ReadIndexAsync(complete)).Value.ShouldNotBeNull()["lifecycle"]!.GetValue<int>()
            .ShouldBe((int)ConversationIndexLifecycleWire.Ready);
    }

    /// <summary>Delayed first tenant delivery does not certify absence when a committed conversation already exists.</summary>
    /// <remarks>EventStore persists and reads the fixture stream over fake actor state, not a deployed gateway.
    /// The production projection, tenant consumer and query use the live Dapr/Redis read-model store.</remarks>
    /// <returns>A task.</returns>
    [Fact]
    public async Task DelayedTenantCreationShouldNotCertifyAlreadyProjectedHistory()
    {
        string tenant = NewTenant();
        ConversationId conversation = new("conversation-before-tenant-delivery");
        string dispatchId = $"dispatch-delayed-{Guid.NewGuid():N}";
        Track(tenant, conversation, dispatchId);
        ProjectionRequest request = await CommitConversationAsync(tenant, conversation);

        using LiveReplica replica = new(fixture);
        (await replica.ProjectAsync(request, dispatchId)).Status.ShouldBe(ProjectionDispatchStatus.Completed);
        AssertStoredRebuilding(await replica.ReadIndexAsync(tenant), conversation);
        await replica.DeleteAsync(TenantIndexKey(tenant));
        (await replica.ListAsync(tenant)).FreshnessState.ShouldBe(ProjectionTrustState.Forbidden);

        _ = await replica.AdmitMemberTenantAsync(tenant);

        AssertUnavailable(await replica.ListAsync(tenant));
        (await replica.ReadIndexAsync(tenant)).Value.ShouldBeNull();
        (await replica.ProjectAsync(request, dispatchId)).Status.ShouldBe(ProjectionDispatchStatus.Completed);
        AssertRebuilding(await replica.ListAsync(tenant), tenant, conversation);
        AssertStoredRebuilding(await replica.ReadIndexAsync(tenant), conversation);
    }

    /// <summary>After losing only its list index, a populated tenant cannot become Current-empty on exact redelivery.</summary>
    /// <returns>A task.</returns>
    [Fact]
    public async Task IndexLossAndTenantCreationRedeliveryShouldNotReportCurrentEmpty()
    {
        string tenant = NewTenant();
        string peer = NewTenant();
        ConversationId conversation = new("conversation-index-loss");
        ConversationId later = new("conversation-after-index-loss");
        string dispatchId = $"dispatch-index-loss-{Guid.NewGuid():N}";
        string laterDispatchId = $"dispatch-later-{Guid.NewGuid():N}";
        Track(tenant, conversation, dispatchId);
        Track(tenant, later, laterDispatchId);
        fixture.Track(Key("ConversationKey", new TenantId(peer), conversation));
        fixture.Track(Key("ConversationKey", new TenantId(peer), later));
        EventStoreDomainEventEnvelope created;
        ProjectionRequest originalRequest;
        ProjectionRequest laterRequest;
        ReadModelEntry<JsonObject> originalDetail;
        ReadModelEntry<JsonObject> untouchedPeer;
        using (LiveReplica original = new(fixture))
        {
            created = await original.AdmitMemberTenantAsync(tenant);
            await original.CreateTenantAsync(peer);
            await original.SeedReadyAsync(peer);
            untouchedPeer = await original.ReadIndexAsync(peer);

            await original.SeedReadyAsync(tenant);
            originalRequest = original.CreateRequest(tenant, conversation);
            (await original.ProjectAsync(originalRequest, dispatchId)).Status.ShouldBe(ProjectionDispatchStatus.Completed);
            var (populated, detail) = await QueryWithoutWritesAsync(original);
            populated.FreshnessState.ShouldBe(ProjectionTrustState.Current);
            populated.Conversations.ShouldHaveSingleItem().ConversationId.ShouldBe(conversation);
            detail.FreshnessState.ShouldBe(ProjectionTrustState.Current);
            originalDetail = await original.ReadDetailStateAsync(tenant, conversation);
            originalDetail.Value.ShouldNotBeNull();
            await original.DeleteAsync(TenantIndexKey(tenant));
            laterRequest = original.CreateRequest(tenant, later);
        }

        await fixture.ReplicaA.StartAsync();
        using (LiveReplica restarted = new(fixture))
        {
            var (lost, unverifiedBeforeRedelivery) = await QueryWithoutWritesAsync(restarted);
            AssertUnavailable(lost);
            AssertUnverifiedDetail(unverifiedBeforeRedelivery);
            await restarted.ProcessAsync(created);
            var (missing, unverified) = await QueryWithoutWritesAsync(restarted);
            AssertUnavailable(missing);
            (await restarted.ReadIndexAsync(tenant)).Value.ShouldBeNull();
            AssertSame(originalDetail, await restarted.ReadDetailStateAsync(tenant, conversation));
            AssertUnverifiedDetail(unverified);

            (await restarted.ProjectAsync(laterRequest, laterDispatchId)).Status.ShouldBe(ProjectionDispatchStatus.Completed);
            var (rebuilding, pending) = await QueryWithoutWritesAsync(restarted);
            AssertRebuilding(rebuilding, tenant, later);
            AssertStoredRebuilding(await restarted.ReadIndexAsync(tenant), later);
            AssertUnverifiedDetail(pending);
        }

        using LiveReplica retried = new(fixture);
        await retried.ProcessAsync(created);
        (await retried.ProjectAsync(laterRequest, laterDispatchId)).Status.ShouldBe(ProjectionDispatchStatus.Completed);
        AssertStoredRebuilding(await retried.ReadIndexAsync(tenant), later);

        // Only reprojecting the original stream makes its row verifiable again. Replaying a known stream
        // does not prove that these are all of the tenant's streams.
        (await retried.ProjectAsync(originalRequest, dispatchId)).Status.ShouldBe(ProjectionDispatchStatus.Completed);
        var (partial, restored) = await QueryWithoutWritesAsync(retried);
        AssertRebuilding(partial, tenant, conversation, later);
        var falseCurrent = new ConversationListResult(partial.SchemaVersion, ProjectionTrustState.Current,
            ProjectionFreshnessReasonCode.Current, partial.Conversations, partial.Page, partial.SafeNextAction);
        Should.Throw<ShouldAssertException>(() => AssertRebuilding(falseCurrent, tenant, conversation, later));
        AssertStoredRebuilding(await retried.ReadIndexAsync(tenant), conversation, later);
        restored.FreshnessState.ShouldBe(ProjectionTrustState.Current);
        restored.Details.ShouldNotBeNull().ConversationId.ShouldBe(conversation);
        async Task<(ConversationListResult List, ConversationDetailResult Detail)> QueryWithoutWritesAsync(LiveReplica replica)
        {
            var index = await replica.ReadIndexAsync(tenant);
            var detail = await replica.ReadDetailStateAsync(tenant, conversation);
            var laterDetail = await replica.ReadDetailStateAsync(tenant, later);
            await AssertUnchangedAsync();
            var list = await replica.ListAsync(tenant);
            await AssertUnchangedAsync();
            var result = await replica.DetailAsync(tenant, conversation);
            await AssertUnchangedAsync();
            (await replica.ListAsync(peer)).FreshnessState.ShouldBe(ProjectionTrustState.Forbidden);
            await AssertUnchangedAsync();
            (await replica.DetailAsync(peer, conversation)).Details.ShouldBeNull();
            await AssertUnchangedAsync();
            return (list, result);

            async Task AssertUnchangedAsync()
            {
                AssertSame(index, await replica.ReadIndexAsync(tenant));
                AssertSame(detail, await replica.ReadDetailStateAsync(tenant, conversation));
                AssertSame(laterDetail, await replica.ReadDetailStateAsync(tenant, later));
                AssertSame(untouchedPeer, await replica.ReadIndexAsync(peer));
                (await replica.ReadDetailStateAsync(peer, conversation)).Value.ShouldBeNull();
                (await replica.ReadDetailStateAsync(peer, later)).Value.ShouldBeNull();
            }
        }
    }

    /// <summary>The parent initializer can hide retained history behind a v2 Ready index even after roll-forward.</summary>
    /// <remarks>Private negative control in the fixture's isolated Redis namespace. Source actor state is in memory.
    /// No Platform traffic, subscription hold or deployed writer fence is exercised here.</remarks>
    /// <param name="delayedFirstDelivery">Deliver TenantCreated for the first time on rollback, or redeliver the exact envelope.</param>
    /// <returns>A task.</returns>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ImmediateParentShouldExposeFalseCurrentAfterRollForward(bool delayedFirstDelivery)
    {
        const string ParentOfContainment = "a84aa527367058d23d962061913a357bdf79d9ae";
        string tenant = NewTenant();
        string peer = NewTenant();
        ConversationId conversation = new("conversation-hidden-by-rollback");
        string dispatchId = $"dispatch-rollback-v2-{Guid.NewGuid():N}";
        Track(tenant, conversation, dispatchId);
        CancellationToken token = TestContext.Current.CancellationToken;
        EventStoreDomainEventEnvelope? created = null;
        ReadModelEntry<JsonObject> detail;
        ReadModelEntry<JsonObject> peerIndex;
        string peerPage;
        using (LiveReplica current = new(fixture))
        {
            _ = await current.AdmitMemberTenantAsync(peer);
            await current.SeedReadyAsync(peer);
            ConversationId peerConversation = new("conversation-unaffected-by-rollback");
            string peerDispatch = $"dispatch-peer-{Guid.NewGuid():N}";
            Track(peer, peerConversation, peerDispatch);
            (await current.ProjectAsync(current.CreateRequest(peer, peerConversation), peerDispatch))
                .Status.ShouldBe(ProjectionDispatchStatus.Completed);
            peerIndex = await current.ReadIndexAsync(peer);
            ConversationListResult peerList = await current.ListAsync(peer);
            peerList.FreshnessState.ShouldBe(ProjectionTrustState.Current);
            peerList.Conversations.ShouldHaveSingleItem().ConversationId.ShouldBe(peerConversation);
            peerPage = JsonSerializer.Serialize(peerList);

            if (!delayedFirstDelivery)
            {
                created = await current.AdmitMemberTenantAsync(tenant);
            }

            ProjectionRequest request = await CommitConversationAsync(tenant, conversation);
            (await current.ProjectAsync(request, dispatchId)).Status.ShouldBe(ProjectionDispatchStatus.Completed);
            AssertStoredRebuilding(await current.ReadIndexAsync(tenant), conversation);
            detail = await current.ReadDetailStateAsync(tenant, conversation);
            detail.Value.ShouldNotBeNull();
            await current.DeleteAsync(TenantIndexKey(tenant));
            (await current.ReadIndexAsync(tenant)).Value.ShouldBeNull();
            if (delayedFirstDelivery)
            {
                (await current.ListAsync(tenant)).FreshnessState.ShouldBe(ProjectionTrustState.Forbidden);
            }
            else
            {
                AssertUnavailable(await current.ListAsync(tenant));
            }
        }

        ReadModelEntry<JsonObject> suspect;
        using (DerivedKeyPriorBinaryRollbackHarness prior = DerivedKeyPriorBinaryRollbackHarness.LoadPriorBinary(ParentOfContainment))
        using (DaprClient client = fixture.ReplicaA.CreateClient())
        using (LiveReplica probe = new(fixture))
        {
            await using WebApplication parent = prior.ComposePriorHost(
                new DaprReadModelStore(client), fixture.Configuration, fixture.StateStoreName, TimeProvider.System,
                dataProtectionProvider: null, tenantHistory: fixture.History.Client);
            using IServiceScope scope = parent.Services.CreateScope();
            IServiceProvider services = scope.ServiceProvider;
            services.GetServices<IEventStoreDomainEventHandler<TenantCreated>>().ShouldContain(
                handler => handler.GetType().Assembly == prior.ServerAssembly && handler.GetType().Name == "ConversationTenantIndexInitializer");
            EventStoreDomainEventProcessor processor = services.GetRequiredService<EventStoreDomainEventProcessor>();
            if (created is null)
            {
                created = await probe.AdmitMemberTenantAsync(tenant, processor);
            }
            else
            {
                await probe.ProcessAsync(created, processor);
            }

            suspect = await probe.ReadIndexAsync(tenant);
            JsonObject index = suspect.Value.ShouldNotBeNull();
            index["schemaVersion"]!.GetValue<int>().ShouldBe(2);
            index["lifecycle"]!.GetValue<int>().ShouldBe((int)ConversationIndexLifecycleWire.Ready);
            index["watermarks"]!.AsObject().Count.ShouldBe(0);
            index["summaries"]!.AsArray().Count.ShouldBe(0);
            index["dispatches"]!.AsObject().Count.ShouldBe(0);
            AssertFalseCurrent(await prior.ListAsync(services,
                new ListConversationsQuery(SchemaVersion.Current, new TenantId(tenant), Caller, "rollback-v2-list"), token));
            (await processor.ProcessAsync(created, token)).ShouldBe(EventStoreDomainEventProcessingResult.Duplicate);
            AssertSame(suspect, await probe.ReadIndexAsync(tenant));
            AssertSame(detail, await probe.ReadDetailStateAsync(tenant, conversation));
        }

        await fixture.ReplicaA.StartAsync();
        using LiveReplica rolledForward = new(fixture);
        AssertFalseCurrent(await rolledForward.ListAsync(tenant));
        await rolledForward.ProcessAsync(created);
        AssertFalseCurrent(await rolledForward.ListAsync(tenant));
        AssertUnverifiedDetail(await rolledForward.DetailAsync(tenant, conversation));
        AssertSame(suspect, await rolledForward.ReadIndexAsync(tenant));
        AssertSame(detail, await rolledForward.ReadDetailStateAsync(tenant, conversation));
        JsonSerializer.Serialize(await rolledForward.ListAsync(peer)).ShouldBe(peerPage);
        AssertSame(peerIndex, await rolledForward.ReadIndexAsync(peer));

        static void AssertFalseCurrent(ConversationListResult list)
        {
            list.FreshnessState.ShouldBe(ProjectionTrustState.Current);
            list.ReasonCode.ShouldBe(ProjectionFreshnessReasonCode.Current);
            list.Conversations.ShouldBeEmpty();
            list.Page.ContinuationCursor.ShouldBeNull();
        }
    }

    /// <summary>The pre-v2 writer can rewrite Ready as v1, and roll-forward cannot certify v1 or absent indexes.</summary>
    /// <returns>A task.</returns>
    [Fact]
    public async Task RollbackWriterAndReaderShouldExposeWhyMixedVersionsNeedFencing()
    {
        string tenant = NewTenant();
        string peer = NewTenant();
        string createdDuringRollback = NewTenant();
        TenantId id = new(tenant);
        ConversationId conversation = new("conversation-rollback-v1");
        string dispatchId = $"dispatch-rollback-v1-{Guid.NewGuid():N}";
        Track(tenant, conversation, dispatchId);
        EventStoreDomainEventEnvelope created;
        ProjectionRequest request;
        string? peerETag;
        CancellationToken token = TestContext.Current.CancellationToken;
        using (LiveReplica current = new(fixture))
        {
            created = await current.AdmitMemberTenantAsync(tenant);
            _ = await current.AdmitMemberTenantAsync(peer);
            await current.SeedReadyAsync(tenant);
            await current.SeedReadyAsync(peer);
            peerETag = (await current.ReadIndexAsync(peer)).ETag;
            request = current.CreateRequest(tenant, conversation);
        }

        string detailETag;
        using (DaprClient oldClient = fixture.ReplicaA.CreateClient())
        using (DerivedKeyPriorBinaryRollbackHarness prior = DerivedKeyPriorBinaryRollbackHarness.LoadPriorBinary(
            DerivedKeyPriorBinaryRollbackHarness.PreLifecycleCommit))
        {
            DaprReadModelStore oldStore = new(oldClient);
            await using WebApplication oldApp = prior.ComposePriorHost(
                oldStore, fixture.Configuration, fixture.StateStoreName, TimeProvider.System,
                dataProtectionProvider: null, tenantHistory: fixture.History.Client);
            using IServiceScope oldScope = oldApp.Services.CreateScope();
            IServiceProvider oldServices = oldScope.ServiceProvider;
            IAsyncDomainProjectionHandler oldWriter = oldServices.GetServices<IAsyncDomainProjectionHandler>()
                .Single(handler => handler.GetType().Assembly == prior.ServerAssembly);
            (await oldWriter.ProjectAsync(request, dispatchId, token)).Status.ShouldBe(ProjectionDispatchStatus.Completed);

            ReadModelEntry<JsonObject> rewritten = await oldStore.GetAsync<JsonObject>(fixture.StateStoreName, TenantIndexKey(tenant), token);
            JsonObject v1 = rewritten.Value.ShouldNotBeNull();
            (v1["schemaVersion"]?.GetValue<int>() ?? 1).ShouldBe(1);
            v1.ContainsKey("lifecycle").ShouldBeFalse();

            using LiveReplica restarted = new(fixture);
            EventStoreDomainEventProcessor oldProcessor = oldServices.GetRequiredService<EventStoreDomainEventProcessor>();
            _ = await restarted.AdmitMemberTenantAsync(createdDuringRollback, oldProcessor);
            (await restarted.ReadIndexAsync(createdDuringRollback)).Value.ShouldBeNull();

            AssertRebuilding(await restarted.ListAsync(tenant), tenant, conversation);
            await restarted.ProcessAsync(created);
            AssertRebuilding(await restarted.ListAsync(tenant), tenant, conversation);
            ReadModelEntry<JsonObject> afterRedelivery = await restarted.ReadIndexAsync(tenant);
            afterRedelivery.ETag.ShouldBe(rewritten.ETag);
            afterRedelivery.Value.ShouldNotBeNull().ContainsKey("lifecycle").ShouldBeFalse();

            ReadModelEntry<JsonObject> detail = await restarted.ReadDetailStateAsync(tenant, conversation);
            detail.Value.ShouldNotBeNull();
            detailETag = detail.ETag.ShouldNotBeNull();

            await restarted.DeleteAsync(TenantIndexKey(tenant));
            ConversationListResult priorRead = await prior.ListAsync(oldServices,
                new ListConversationsQuery(SchemaVersion.Current, id, Caller, "rollback-v1-list"), token);
            priorRead.FreshnessState.ShouldBe(ProjectionTrustState.Current);
            priorRead.Conversations.ShouldBeEmpty();
        }

        using LiveReplica rolledForward = new(fixture);
        await rolledForward.ProcessAsync(created);
        AssertUnavailable(await rolledForward.ListAsync(tenant));
        (await rolledForward.ReadIndexAsync(tenant)).Value.ShouldBeNull();
        (await rolledForward.ReadDetailStateAsync(tenant, conversation)).ETag.ShouldBe(detailETag);
        AssertUnverifiedDetail(await rolledForward.DetailAsync(tenant, conversation));

        AssertUnavailable(await rolledForward.ListAsync(createdDuringRollback));
        (await rolledForward.ReadIndexAsync(createdDuringRollback)).Value.ShouldBeNull();

        ConversationListResult peerList = await rolledForward.ListAsync(peer);
        peerList.FreshnessState.ShouldBe(ProjectionTrustState.Current);
        peerList.Conversations.ShouldBeEmpty();
        (await rolledForward.ReadIndexAsync(peer)).ETag.ShouldBe(peerETag);
    }

    private static async Task<ProjectionRequest> CommitConversationAsync(string tenant, ConversationId conversation)
    {
        CancellationToken token = TestContext.Current.CancellationToken;
        AggregateIdentity stream = new(tenant, ConversationProjectionHandler.ConversationDomain, conversation.Value);
        InMemoryStateManager actorState = new();
        EventStreamReader reader = new(actorState, NullLogger<EventStreamReader>.Instance);
        ConversationCreatedDomainEvent created = new(
            new ConversationEventMetadata(SchemaVersion.Current, "event-delayed", ConversationEventType.ConversationCreated,
                new TenantId(tenant), conversation, "correlation-index-live", DateTimeOffset.UtcNow, new PartyId("party-index-live")),
            Label: "Already committed conversation");
        await ProjectionSourceHistoryFixture.PersistFirstAsync(actorState, stream, created, Caller, "v1", token);
        ProjectionRequest request = await ProjectionSourceHistoryFixture.ReadProjectionRequestAsync(reader, stream, token);
        request.Events.ShouldHaveSingleItem().SequenceNumber.ShouldBe(1);
        return request;
    }

    private static void AssertSame(ReadModelEntry<JsonObject> before, ReadModelEntry<JsonObject> after)
    {
        if (before.Value is not null)
        {
            before.ETag.ShouldNotBeNullOrWhiteSpace();
        }

        after.ETag.ShouldBe(before.ETag);
        JsonNode.DeepEquals(after.Value, before.Value).ShouldBeTrue();
    }

    private static void AssertUnavailable(ConversationListResult list)
    {
        list.FreshnessState.ShouldBe(ProjectionTrustState.Unavailable);
        list.ReasonCode.ShouldBe(ProjectionFreshnessReasonCode.Unavailable);
        list.Conversations.ShouldBeEmpty();
        list.Page.ContinuationCursor.ShouldBeNull();
    }

    private static void AssertRebuilding(ConversationListResult list, string tenant, params ConversationId[] conversations)
    {
        list.FreshnessState.ShouldBe(ProjectionTrustState.Rebuilding);
        list.ReasonCode.ShouldBe(ProjectionFreshnessReasonCode.Rebuilding);
        list.Conversations.ShouldAllBe(row => row.TenantId == new TenantId(tenant));
        list.Conversations.Select(row => row.ConversationId.Value).Order(StringComparer.Ordinal)
            .ShouldBe(conversations.Select(id => id.Value).Order(StringComparer.Ordinal));
        list.Page.ContinuationCursor.ShouldBeNull();
    }

    private static void AssertStoredRebuilding(ReadModelEntry<JsonObject> entry, params ConversationId[] conversations)
    {
        JsonObject index = entry.Value.ShouldNotBeNull();
        index["schemaVersion"]!.GetValue<int>().ShouldBe(2);
        index["lifecycle"]!.GetValue<int>().ShouldBe((int)ConversationIndexLifecycleWire.Rebuilding);
        JsonObject watermarks = index["watermarks"]!.AsObject();
        watermarks.Count.ShouldBe(conversations.Length);
        foreach (ConversationId conversation in conversations)
        {
            watermarks[conversation.Value]!.GetValue<long>().ShouldBe(1);
        }
    }

    private static void AssertUnverifiedDetail(ConversationDetailResult detail)
    {
        detail.FreshnessState.ShouldBe(ProjectionTrustState.Rebuilding);
        detail.ReasonCode.ShouldBe(ProjectionFreshnessReasonCode.MixedGeneration);
        detail.Details.ShouldBeNull();
    }

    private static string Key(string method, params object[] arguments)
        => (string)Keys.GetMethod(method, BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public)!
            .Invoke(null, arguments)!;

    /// <summary>Derives a tenant's index key through the production key builder.</summary>
    /// <param name="tenant">The tenant identifier.</param>
    /// <returns>The tenant index state key.</returns>
    internal static string TenantIndexKey(string tenant) => Key("TenantIndexKey", new TenantId(tenant));

    private string NewTenant()
    {
        string tenant = $"tenant-index-live-{Guid.NewGuid():N}";
        fixture.Track(DurableTenantProjectionStore.KeyFor(tenant));
        fixture.Track(TenantIndexKey(tenant));
        return tenant;
    }

    private void Track(string tenant, ConversationId conversation, string dispatchId)
    {
        TenantId tenantId = new(tenant);
        fixture.Track(Key("ConversationKey", tenantId, conversation));
        fixture.Track(Key("DispatchLedgerKey", dispatchId));
        fixture.Track(Key("ResolutionMetadataKey", tenantId, conversation));
        fixture.Track(Key("ResolutionProofKey", tenantId, conversation));
        fixture.Track(Key("ResolutionFenceKey", tenantId, conversation));
        fixture.Track(Key("ResolutionSelectionKey", tenantId, conversation));
    }

    /// <summary>The persisted numeric lifecycle values of the version 2 index.</summary>
    private enum ConversationIndexLifecycleWire
    {
        Rebuilding = 1,
        Ready = 2,
    }

    /// <summary>One Conversations replica composed like the enrolled host over its own live sidecar.</summary>
    private sealed class LiveReplica : IDisposable
    {
        private readonly DaprClient _client;
        private readonly ServiceProvider _services;
        private readonly string _stateStoreName;

        // Captured per replica, not per type: a type-level clock read when another lane first touched this class
        // could be older than the stale threshold by the time the conversation is projected.
        private readonly DateTimeOffset _at = DateTimeOffset.UtcNow;

        public LiveReplica(Story16_1LiveFixture fixture)
        {
            _client = fixture.ReplicaA.CreateClient();
            _stateStoreName = fixture.StateStoreName;
            IConfiguration configuration = new ConfigurationBuilder()
                .AddConfiguration(fixture.Configuration)
                .AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["EventStore:DataProtection:StateStoreName"] = fixture.StateStoreName,
                    ["EventStore:DataProtection:PersistToStateStore"] = "false",
                })
                .Build();
            ServiceCollection services = new();
            services.AddLogging();
            services.AddSingleton(_client);
            services.AddSingleton<IEventStoreGatewayClient>(fixture.History.Client);
            services.AddConversationTenantAccess(configuration);
            services.AddConversationQueries(configuration);
            _services = services.BuildServiceProvider();
            History = fixture.History;
        }

        private Story16_1TenantHistory History { get; }

        public IReadModelStore Store => _services.GetRequiredService<IReadModelStore>();

        public async Task<EventStoreDomainEventEnvelope> AdmitMemberTenantAsync(
            string tenant, EventStoreDomainEventProcessor? processor = null)
        {
            EventStoreDomainEventEnvelope created = await CreateTenantAsync(tenant, processor);
            _ = await DeliverAsync(new UserAddedToTenant(tenant, Caller, TenantRole.TenantContributor), tenant, 2, processor);
            return created;
        }

        public Task<EventStoreDomainEventEnvelope> CreateTenantAsync(string tenant, EventStoreDomainEventProcessor? processor = null)
            => DeliverAsync(new TenantCreated(tenant, "Index live", null, _at), tenant, 1, processor);

        public Task SeedReadyAsync(string tenant)
            => ConversationTenantIndexFixture.SeedReadyAsync(Store, _stateStoreName, TenantIndexKey(tenant), TestContext.Current.CancellationToken);

        public Task<ReadModelEntry<JsonObject>> ReadIndexAsync(string tenant)
            => Store.GetAsync<JsonObject>(_stateStoreName, TenantIndexKey(tenant), TestContext.Current.CancellationToken);

        public Task<ReadModelEntry<JsonObject>> ReadDetailStateAsync(string tenant, ConversationId conversation)
            => Store.GetAsync<JsonObject>(_stateStoreName, Key("ConversationKey", new TenantId(tenant), conversation),
                TestContext.Current.CancellationToken);

        public async Task<ConversationListResult> ListAsync(string tenant)
        {
            using IServiceScope scope = _services.CreateScope();
            return await scope.ServiceProvider.GetRequiredService<ConversationQueryHandler>().ListAsync(
                new ListConversationsQuery(SchemaVersion.Current, new TenantId(tenant), Caller, "correlation-index-live"),
                TestContext.Current.CancellationToken);
        }

        public async Task<ConversationDetailResult> DetailAsync(string tenant, ConversationId conversation)
        {
            using IServiceScope scope = _services.CreateScope();
            return await scope.ServiceProvider.GetRequiredService<ConversationQueryHandler>().GetAsync(
                new GetConversationQuery(SchemaVersion.Current, new TenantId(tenant), Caller, "correlation-index-live", conversation),
                TestContext.Current.CancellationToken);
        }

        public Task<DomainProjectionHandlerResult> ProjectAsync(ProjectionRequest request, string dispatchId)
            => new ConversationAsyncProjectionHandler(
                _services.GetRequiredService<ConversationProjectionMaterializer>(),
                _services.GetRequiredService<ConversationProjectionReadModelWriter>(),
                Store).ProjectAsync(request, dispatchId, TestContext.Current.CancellationToken);

        public ProjectionRequest CreateRequest(string tenant, ConversationId conversation)
        {
            ConversationCreated created = new(
                new ConversationEventMetadata(
                    SchemaVersion.Current,
                    $"event-created-{conversation.Value}",
                    ConversationEventType.ConversationCreated,
                    new TenantId(tenant),
                    conversation,
                    "correlation-index-live",
                    _at,
                    new PartyId("party-index-live")),
                Label: "Index live conversation");
            return new ProjectionRequest(
                tenant,
                ConversationProjectionHandler.ConversationDomain,
                conversation.Value,
                [new ProjectionEventDto(
                    nameof(ConversationCreated),
                    JsonSerializer.SerializeToUtf8Bytes(created, new JsonSerializerOptions(JsonSerializerDefaults.Web)),
                    "json",
                    1,
                    _at,
                    "correlation-index-live",
                    MessageId: $"message-{conversation.Value}")]);
        }

        public Task DeleteAsync(string key)
            => _client.DeleteStateAsync(_stateStoreName, key, cancellationToken: TestContext.Current.CancellationToken);

        public void Dispose()
        {
            _services.Dispose();
            _client.Dispose();
        }

        private async Task<EventStoreDomainEventEnvelope> DeliverAsync<TEvent>(
            TEvent @event, string tenant, long sequence, EventStoreDomainEventProcessor? processor)
            where TEvent : IEventPayload
        {
            EventStoreDomainEventEnvelope envelope = new(
                UniqueIdHelper.GenerateSortableUniqueStringId(),
                tenant,
                "system",
                @event.GetType().FullName!,
                sequence,
                _at.AddSeconds(sequence),
                UniqueIdHelper.GenerateSortableUniqueStringId(),
                "json",
                JsonSerializer.SerializeToUtf8Bytes(@event, @event.GetType()))
            {
                Domain = "tenants",
                UserId = "tenants-producer",
            };
            History.Append(envelope);
            await ProcessAsync(envelope, processor);
            return envelope;
        }

        public async Task ProcessAsync(EventStoreDomainEventEnvelope envelope, EventStoreDomainEventProcessor? processor = null)
            => (await (processor ?? _services.GetRequiredService<EventStoreDomainEventProcessor>())
                    .ProcessAsync(envelope, TestContext.Current.CancellationToken))
                .ShouldBe(EventStoreDomainEventProcessingResult.Processed);
    }
}
