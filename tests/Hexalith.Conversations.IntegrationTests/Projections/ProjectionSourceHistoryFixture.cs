// <copyright file="ProjectionSourceHistoryFixture.cs" company="ITANEO">
// Copyright (c) ITANEO. All rights reserved.
// Licensed under the MIT License.
// </copyright>

using Hexalith.Commons.UniqueIds;
using Hexalith.EventStore.Contracts.Commands;
using Hexalith.EventStore.Contracts.Events;
using Hexalith.EventStore.Contracts.Identity;
using Hexalith.EventStore.Contracts.Projections;
using Hexalith.EventStore.Contracts.Results;
using Hexalith.EventStore.Server.Events;
using Hexalith.EventStore.Testing.Fakes;

using Microsoft.Extensions.Logging.Abstractions;

namespace Hexalith.Conversations.IntegrationTests.Projections;

/// <summary>Commits and rereads test streams using EventStore persistence with fake actor state, not a deployed gateway.</summary>
internal static class ProjectionSourceHistoryFixture
{
    /// <summary>Persists the first event and commits the actor state before clearing its cache.</summary>
    internal static async Task PersistFirstAsync(
        InMemoryStateManager state,
        AggregateIdentity identity,
        IEventPayload payload,
        string caller,
        string serviceVersion,
        CancellationToken cancellationToken)
    {
        EventPersister persister = new(state, NullLogger<EventPersister>.Instance, new NoOpEventPayloadProtectionService());
        CommandEnvelope command = new(
            UniqueIdHelper.GenerateSortableUniqueStringId(), identity.TenantId, identity.Domain, identity.AggregateId,
            "Create", [], $"corr-{identity.AggregateId}", null, caller, null);
        EventPersistResult result = await persister.PersistEventsAsync(
            identity, identity.Domain, command, DomainResult.Success([payload]), serviceVersion, cancellationToken);
        result.NewSequenceNumber.ShouldBe(1);
        await state.SaveStateAsync(cancellationToken);
        await state.ClearCacheAsync(cancellationToken);
    }

    /// <summary>Builds a projection request from the stored stream, retaining its exact event identity and payload.</summary>
    internal static async Task<ProjectionRequest> ReadProjectionRequestAsync(
        EventStreamReader reader,
        AggregateIdentity identity,
        CancellationToken cancellationToken)
    {
        RehydrationResult history = (await reader.RehydrateAsync(identity, null, cancellationToken)).ShouldNotBeNull();
        history.UsedSnapshot.ShouldBeFalse();
        ((long)history.Events.Count).ShouldBe(history.CurrentSequence);
        ProjectionEventDto[] events =
        [
            .. history.Events.Select(persisted => new ProjectionEventDto(
                persisted.EventTypeName, persisted.Payload, persisted.SerializationFormat, persisted.SequenceNumber,
                persisted.Timestamp, persisted.CorrelationId, persisted.MessageId, persisted.UserId)),
        ];
        return new ProjectionRequest(identity.TenantId, identity.Domain, identity.AggregateId, events);
    }
}
