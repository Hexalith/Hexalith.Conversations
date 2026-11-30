// <copyright file="ConversationOccurrenceBoundsTests.cs" company="ITANEO">
// Copyright (c) ITANEO. All rights reserved.
// Licensed under the MIT License.
// </copyright>

using Hexalith.Conversations.Aggregates;
using Hexalith.Conversations.Commands;
using Hexalith.Conversations.Contracts.Agents;
using Hexalith.Conversations.Contracts.Commands;
using Hexalith.Conversations.Contracts.Errors;
using Hexalith.Conversations.Contracts.Governance;
using Hexalith.Conversations.Contracts.Identifiers;
using Hexalith.Conversations.Events;
using Hexalith.Conversations.State;
using Hexalith.EventStore.Contracts.Commands;
using Hexalith.EventStore.Contracts.Results;

using F = Hexalith.Conversations.Server.Tests.Agents.ConversationAgentLocalFixture;

namespace Hexalith.Conversations.Server.Tests.Agents;

/// <summary>Verifies the domain clock bound through EventStore command dispatch.</summary>
public sealed class ConversationOccurrenceBoundsTests
{
    /// <summary>Refuses a new future occurrence and retains the exact timestamp when the clock reaches it.</summary>
    /// <param name="operation">The caller-stamped mutation.</param>
    [Theory]
    [InlineData(nameof(AddAgentParticipant))]
    [InlineData(nameof(RemoveAgentParticipant))]
    [InlineData(nameof(AppendAgentMessage))]
    [InlineData(nameof(EditConversationMessageCommand))]
    [InlineData(nameof(DeleteConversationMessageCommand))]
    [InlineData(nameof(ApproveConversationDeletion))]
    [InlineData(nameof(SetConversationRetentionPolicy))]
    [InlineData(nameof(MarkConversationContentSensitive))]
    [InlineData(nameof(RedactMessageContent))]
    public async Task NewOccurrenceMustNotExceedDomainClock(string operation)
    {
        var fixture = new F();
        if (operation != nameof(AddAgentParticipant))
        {
            fixture.Persist(ConversationAggregate.Handle(fixture.Membership, await fixture.ReplayAsync()));
        }

        if (operation is nameof(EditConversationMessageCommand) or nameof(DeleteConversationMessageCommand)
            or nameof(MarkConversationContentSensitive) or nameof(RedactMessageContent))
        {
            fixture.Persist(ConversationAggregate.Handle(fixture.Posting, await fixture.ReplayAsync()));
        }

        ConversationState state = await fixture.ReplayAsync();
        long previousRevision = state.SourceRevision;
        DateTimeOffset? previousOccurrence = state.LastEventAt;
        DateTimeOffset occurrence = F.At.AddMinutes(3);
        CommandEnvelope envelope = BuildEnvelope(fixture, operation, previousRevision, occurrence);
        var clock = new PumpClock();
        clock.Advance(occurrence.AddTicks(-1) - F.At);
        var aggregate = new ConversationAggregate(clock);
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;

        DomainResult rejected = await aggregate.ProcessAsync(envelope, state, cancellationToken);

        rejected.IsRejection.ShouldBeTrue();
        ConversationRejectedDomainEvent reason = rejected.Events.Single().ShouldBeOfType<ConversationRejectedDomainEvent>();
        reason.Code.ShouldBe(ConversationErrorCode.CommandValidationFailed);
        reason.ReasonCode.ShouldBe("future_operation_timestamp");
        state.LastEventAt.ShouldBe(previousOccurrence);
        state.SourceRevision.ShouldBe(previousRevision);

        clock.Advance(TimeSpan.FromTicks(1));
        DomainResult accepted = await aggregate.ProcessAsync(envelope, state, cancellationToken);
        accepted.IsSuccess.ShouldBeTrue();
        fixture.Persist(accepted);

        ConversationState replayed = await fixture.ReplayAsync();
        replayed.LastEventAt.ShouldBe(occurrence);
        replayed.SourceRevision.ShouldBe(previousRevision + 1);
    }

    /// <summary>Preserves exact no-op retries when a previously committed occurrence is ahead of the current clock.</summary>
    [Fact]
    public async Task AlreadyCommittedAgentPostRemainsNoOpAfterClockMovesBack()
    {
        var fixture = new F();
        fixture.Persist(ConversationAggregate.Handle(fixture.Membership, await fixture.ReplayAsync()));
        fixture.Persist(ConversationAggregate.Handle(fixture.Posting, await fixture.ReplayAsync()));
        ConversationState state = await fixture.ReplayAsync();
        var clock = new PumpClock();
        state.LastEventAt.ShouldBe(fixture.Posting.PostedAt);
        state.LastEventAt!.Value.ShouldBeGreaterThan(clock.GetUtcNow());

        DomainResult result = await new ConversationAggregate(clock).ProcessAsync(
            fixture.Envelope(fixture.Posting), state, TestContext.Current.CancellationToken);

        result.IsNoOp.ShouldBeTrue();
        result.Events.ShouldBeEmpty();
    }

    private static CommandEnvelope BuildEnvelope(F fixture, string operation, long sourceRevision, DateTimeOffset occurrence)
    {
        ConversationCommandMetadata human = fixture.CommandMetadata(F.Human, "occurrence-test");
        GovernanceAuditEvidenceReference audit = new(new AuditEvidenceHandle("local-audit"), "local-policy", occurrence);
        MessageId messageId = fixture.Posting.PublicCommand.MessageId!;
        var target = new GovernanceTarget(GovernedTargetKind.Message, MessageId: messageId);

        return operation switch
        {
            nameof(AddAgentParticipant) => fixture.Envelope(fixture.Membership with
            {
                AddedAt = occurrence,
                PublicCommand = fixture.Membership.PublicCommand with { OperationTimestamp = occurrence },
            }),
            nameof(RemoveAgentParticipant) => fixture.Envelope(new RemoveAgentParticipant(
                new(fixture.CommandMetadata(), F.Conversation, F.Agent, occurrence), "removal-event")),
            nameof(AppendAgentMessage) => fixture.Envelope(fixture.Posting with
            {
                PostedAt = occurrence,
                PublicCommand = fixture.Posting.PublicCommand with { OperationTimestamp = occurrence },
            }),
            nameof(EditConversationMessageCommand) => fixture.Envelope(
                new EditConversationMessageCommand(human, F.Conversation, messageId, "Edited text", occurrence), "human"),
            nameof(DeleteConversationMessageCommand) => fixture.Envelope(
                new DeleteConversationMessageCommand(human, F.Conversation, messageId, occurrence), "human"),
            nameof(ApproveConversationDeletion) => fixture.Envelope(new ApproveConversationDeletion(
                new(human, F.Conversation, "independent-approval", sourceRevision, occurrence, F.DeletionAudit(sourceRevision, occurrence)),
                "approval-event"), "human"),
            nameof(SetConversationRetentionPolicy) => fixture.Envelope(new SetConversationRetentionPolicy(
                new(human, F.Conversation, "local-policy", "local-rationale", occurrence), audit, "retention-event"), "human"),
            nameof(MarkConversationContentSensitive) => fixture.Envelope(new MarkConversationContentSensitive(
                new(human, F.Conversation, target, SensitivityCategory.Restricted, "local-policy", "local-rationale", occurrence),
                audit, "sensitivity-event"), "human"),
            nameof(RedactMessageContent) => fixture.Envelope(new RedactMessageContent(
                new(human, F.Conversation, target, RedactionCategory.ContentSuppression, "local-policy", "local-rationale", occurrence),
                audit, "redaction-event"), "human"),
            _ => throw new ArgumentOutOfRangeException(nameof(operation), operation, "Unsupported timestamped mutation."),
        };
    }
}
