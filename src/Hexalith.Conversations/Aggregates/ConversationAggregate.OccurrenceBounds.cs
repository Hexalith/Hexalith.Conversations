// <copyright file="ConversationAggregate.OccurrenceBounds.cs" company="ITANEO">
// Copyright (c) ITANEO. All rights reserved.
// Licensed under the MIT License.
// </copyright>

using Hexalith.Conversations.Commands;
using Hexalith.Conversations.Contracts.Agents;
using Hexalith.Conversations.Contracts.Errors;
using Hexalith.Conversations.Events;
using Hexalith.Conversations.State;
using Hexalith.EventStore.Contracts.Commands;
using Hexalith.EventStore.Contracts.Results;

namespace Hexalith.Conversations.Aggregates;

public sealed partial class ConversationAggregate
{
    /// <summary>Executes an Agent membership command against the domain clock.</summary>
    /// <param name="command">The admitted membership command.</param>
    /// <param name="state">The conversation state.</param>
    /// <param name="envelope">The command envelope supplied by EventStore.</param>
    /// <param name="cancellationToken">The command execution cancellation token.</param>
    /// <returns>The membership outcome.</returns>
    public DomainResult Handle(AddAgentParticipant command, ConversationState? state, CommandEnvelope envelope, CancellationToken cancellationToken)
        => HandleWithOccurrenceBound(command, state, cancellationToken, Handle, static value => value.AddedAt);

    /// <summary>Executes an Agent removal command against the domain clock.</summary>
    /// <param name="command">The admitted removal command.</param>
    /// <param name="state">The conversation state.</param>
    /// <param name="envelope">The command envelope supplied by EventStore.</param>
    /// <param name="cancellationToken">The command execution cancellation token.</param>
    /// <returns>The removal outcome.</returns>
    public DomainResult Handle(RemoveAgentParticipant command, ConversationState? state, CommandEnvelope envelope, CancellationToken cancellationToken)
        => HandleWithOccurrenceBound(command, state, cancellationToken, Handle, static value => value.PublicCommand.OperationTimestamp);

    /// <summary>Executes an Agent message command against the domain clock.</summary>
    /// <param name="command">The admitted message command.</param>
    /// <param name="state">The conversation state.</param>
    /// <param name="envelope">The command envelope supplied by EventStore.</param>
    /// <param name="cancellationToken">The command execution cancellation token.</param>
    /// <returns>The message outcome.</returns>
    public DomainResult Handle(AppendAgentMessage command, ConversationState? state, CommandEnvelope envelope, CancellationToken cancellationToken)
        => HandleWithOccurrenceBound(command, state, cancellationToken, Handle, static value => value.PostedAt);

    /// <summary>Executes a message edit command against the domain clock.</summary>
    /// <param name="command">The admitted edit command.</param>
    /// <param name="state">The conversation state.</param>
    /// <param name="envelope">The command envelope supplied by EventStore.</param>
    /// <param name="cancellationToken">The command execution cancellation token.</param>
    /// <returns>The edit outcome.</returns>
    public DomainResult Handle(EditConversationMessageCommand command, ConversationState? state, CommandEnvelope envelope, CancellationToken cancellationToken)
        => HandleWithOccurrenceBound(command, state, cancellationToken, Handle, static value => value.OperationTimestamp);

    /// <summary>Executes a message deletion command against the domain clock.</summary>
    /// <param name="command">The admitted message deletion command.</param>
    /// <param name="state">The conversation state.</param>
    /// <param name="envelope">The command envelope supplied by EventStore.</param>
    /// <param name="cancellationToken">The command execution cancellation token.</param>
    /// <returns>The message deletion outcome.</returns>
    public DomainResult Handle(DeleteConversationMessageCommand command, ConversationState? state, CommandEnvelope envelope, CancellationToken cancellationToken)
        => HandleWithOccurrenceBound(command, state, cancellationToken, Handle, static value => value.OperationTimestamp);

    /// <summary>Executes a conversation deletion approval against the domain clock.</summary>
    /// <param name="command">The admitted approval command.</param>
    /// <param name="state">The conversation state.</param>
    /// <param name="envelope">The command envelope supplied by EventStore.</param>
    /// <param name="cancellationToken">The command execution cancellation token.</param>
    /// <returns>The approval outcome.</returns>
    public DomainResult Handle(ApproveConversationDeletion command, ConversationState? state, CommandEnvelope envelope, CancellationToken cancellationToken)
        => HandleWithOccurrenceBound(command, state, cancellationToken, Handle, static value => value.PublicCommand.OperationTimestamp);

    /// <summary>Executes a retention policy command against the domain clock.</summary>
    /// <param name="command">The admitted retention policy command.</param>
    /// <param name="state">The conversation state.</param>
    /// <param name="envelope">The command envelope supplied by EventStore.</param>
    /// <param name="cancellationToken">The command execution cancellation token.</param>
    /// <returns>The retention policy outcome.</returns>
    public DomainResult Handle(SetConversationRetentionPolicy command, ConversationState? state, CommandEnvelope envelope, CancellationToken cancellationToken)
        => HandleWithOccurrenceBound(command, state, cancellationToken, Handle, static value => value.PublicCommand.OperationTimestamp);

    /// <summary>Executes a sensitivity mark command against the domain clock.</summary>
    /// <param name="command">The admitted sensitivity command.</param>
    /// <param name="state">The conversation state.</param>
    /// <param name="envelope">The command envelope supplied by EventStore.</param>
    /// <param name="cancellationToken">The command execution cancellation token.</param>
    /// <returns>The sensitivity outcome.</returns>
    public DomainResult Handle(MarkConversationContentSensitive command, ConversationState? state, CommandEnvelope envelope, CancellationToken cancellationToken)
        => HandleWithOccurrenceBound(command, state, cancellationToken, Handle, static value => value.PublicCommand.OperationTimestamp);

    /// <summary>Executes a redaction command against the domain clock.</summary>
    /// <param name="command">The admitted redaction command.</param>
    /// <param name="state">The conversation state.</param>
    /// <param name="envelope">The command envelope supplied by EventStore.</param>
    /// <param name="cancellationToken">The command execution cancellation token.</param>
    /// <returns>The redaction outcome.</returns>
    public DomainResult Handle(RedactMessageContent command, ConversationState? state, CommandEnvelope envelope, CancellationToken cancellationToken)
        => HandleWithOccurrenceBound(command, state, cancellationToken, Handle, static value => value.PublicCommand.OperationTimestamp);

    private DomainResult HandleWithOccurrenceBound<TCommand>(
        TCommand command,
        ConversationState? state,
        CancellationToken cancellationToken,
        Func<TCommand, ConversationState?, DomainResult> handle,
        Func<TCommand, DateTimeOffset> getOccurrence)
    {
        cancellationToken.ThrowIfCancellationRequested();
        DomainResult result = handle(command, state);

        // Apply the clock bound only to new events. Exact retries can remain no-ops after the clock moves back.
        if (result.IsSuccess && getOccurrence(command) > _clock.GetUtcNow())
        {
            return DomainResult.Rejection([new ConversationRejectedDomainEvent(
                ConversationErrorCode.CommandValidationFailed, "future_operation_timestamp")]);
        }

        return result;
    }
}
