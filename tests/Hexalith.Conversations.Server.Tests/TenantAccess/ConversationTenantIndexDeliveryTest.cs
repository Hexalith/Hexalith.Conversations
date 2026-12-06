// <copyright file="ConversationTenantIndexDeliveryTest.cs" company="ITANEO">
// Copyright (c) ITANEO. All rights reserved.
// Licensed under the MIT License.
// </copyright>

using Hexalith.Conversations.Contracts.Identifiers;
using Hexalith.Conversations.Server.Projections;
using Hexalith.Conversations.Server.TenantAccess;
using Hexalith.EventStore.Client.Projections;
using Hexalith.EventStore.Client.Subscriptions;
using Hexalith.EventStore.Testing.Fakes;
using Hexalith.Tenants.Client.Handlers;
using Hexalith.Tenants.Contracts.Enums;
using Hexalith.Tenants.Contracts.Events;

using Microsoft.Extensions.DependencyInjection;

namespace Hexalith.Conversations.Server.Tests.TenantAccess;

/// <summary>Tenants delivery establishes authorization independently of Conversations index coverage.</summary>
public sealed class ConversationTenantIndexDeliveryTest
{
    private const string Caller = "user-index-delivery";
    private static readonly DateTimeOffset At = new(2026, 11, 3, 9, 0, 0, TimeSpan.Zero);

    /// <summary>Both registration paths route tenant creation only to the Tenants SDK.</summary>
    /// <param name="enrolled">Whether the enrolled registration is used.</param>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void TenantCreatedShouldBeHandledOnlyByTenants(bool enrolled)
    {
        ServiceCollection services = new();
        services.AddLogging();
        services.AddSingleton<IReadModelStore>(new InMemoryReadModelStore());
        if (enrolled)
        {
            services.AddConversationTenantAccess(DurableTenantAccessHarness.Configuration);
        }
        else
        {
            services.AddConversationTenantAccess();
        }

        using ServiceProvider provider = services.BuildServiceProvider();
        using IServiceScope scope = provider.CreateScope();
        IEventStoreDomainEventHandler<TenantCreated>[] handlers =
            [.. scope.ServiceProvider.GetServices<IEventStoreDomainEventHandler<TenantCreated>>()];

        handlers.ShouldContain(handler => handler is TenantProjectionEventHandler);
        handlers.ShouldAllBe(handler => handler.GetType().Assembly == typeof(TenantProjectionEventHandler).Assembly);
    }

    /// <summary>First delivery and exact redelivery may authorize the tenant but never publish or replace its index.</summary>
    /// <param name="schemaVersion">Null for an absent index, or the pre-existing schema version.</param>
    /// <returns>A task.</returns>
    [Theory]
    [InlineData(null)]
    [InlineData(1)]
    [InlineData(2)]
    public async Task TenantCreatedShouldLeaveTheConversationIndexUnchanged(int? schemaVersion)
    {
        DurableTenantAccessHarness harness = new();
        TenantId tenant = new("tenant-index-delivery");
        string indexKey = ConversationProjectionReadModelKeys.TenantIndexKey(tenant);
        if (schemaVersion is int version)
        {
            harness.Store.SeedRaw(DurableTenantAccessHarness.StateStoreName, indexKey, new ConversationProjectionIndexReadModel
            {
                SchemaVersion = version,
                Lifecycle = version == 2 ? ConversationProjectionIndexLifecycle.Rebuilding : null,
                Watermarks = version == 2 ? new Dictionary<string, long>(StringComparer.Ordinal) : null,
            });
        }

        var created = harness.Persist(new TenantCreated(tenant.Value, "Index delivery", null, At), tenant.Value, 1);
        var member = harness.Persist(new UserAddedToTenant(tenant.Value, Caller, TenantRole.TenantReader), tenant.Value, 2);
        CancellationToken token = TestContext.Current.CancellationToken;
        ReadModelEntry<ConversationProjectionIndexReadModel> before = await harness.Store.GetAsync<ConversationProjectionIndexReadModel>(
            DurableTenantAccessHarness.StateStoreName, indexKey, token);

        using (ServiceProvider host = harness.CreateHost())
        {
            (await DurableTenantAccessHarness.DeliverAsync(host, created)).ShouldBe(EventStoreDomainEventProcessingResult.Processed);
            (await DurableTenantAccessHarness.DeliverAsync(host, member)).ShouldBe(EventStoreDomainEventProcessingResult.Processed);
            (await DurableTenantAccessHarness.DeliverAsync(host, created)).ShouldBe(EventStoreDomainEventProcessingResult.Duplicate);
        }

        harness.ConfigureHistory(tenant.Value, fromSequence: 0, toSequence: 1);
        using ServiceProvider restarted = harness.CreateHost();
        (await DurableTenantAccessHarness.DeliverAsync(restarted, created)).ShouldBe(EventStoreDomainEventProcessingResult.Processed);
        (await DurableTenantAccessHarness.Access(restarted).CheckAccessAsync(
            ConversationTenantAccessRequirement.Read, tenant, Caller, commandTenantId: tenant, cancellationToken: token))
            .IsAllowed.ShouldBeTrue();

        ReadModelEntry<ConversationProjectionIndexReadModel> after = await harness.Store.GetAsync<ConversationProjectionIndexReadModel>(
            DurableTenantAccessHarness.StateStoreName, indexKey, token);
        (after.Value?.SchemaVersion).ShouldBe(schemaVersion);
        after.ETag.ShouldBe(before.ETag);
    }
}
