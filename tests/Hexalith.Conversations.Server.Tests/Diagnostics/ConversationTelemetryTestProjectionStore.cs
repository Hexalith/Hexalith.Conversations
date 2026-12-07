// <copyright file="ConversationTelemetryTestProjectionStore.cs" company="ITANEO">
// Copyright (c) ITANEO. All rights reserved.
// Licensed under the MIT License.
// </copyright>

using Hexalith.Conversations.Contracts.Identifiers;
using Hexalith.Conversations.Contracts.Projections;
using Hexalith.Conversations.Server.Projections;

namespace Hexalith.Conversations.Server.Tests.Diagnostics;

/// <summary>
/// Configurable projection read-store double for host-level telemetry export tests.
/// </summary>
internal sealed class ConversationTelemetryTestProjectionStore : IConversationProjectionReadStore
{
    /// <summary>
    /// Gets or sets the detail read model returned by <see cref="ReadAsync"/>.
    /// </summary>
    public ConversationProjectedReadModels? DetailModels { get; set; }

    /// <summary>
    /// Gets or sets an optional exception thrown by <see cref="ReadAsync"/>.
    /// </summary>
    public Exception? DetailException { get; set; }

    /// <summary>
    /// Gets or sets the index snapshot returned by <see cref="ListAsync"/>.
    /// </summary>
    public ConversationProjectionIndexSnapshot ListSnapshot { get; set; } = ConversationProjectionIndexSnapshot.Empty;

    /// <summary>
    /// Gets or sets an optional exception thrown by <see cref="ListAsync"/>.
    /// </summary>
    public Exception? ListException { get; set; }

    /// <summary>
    /// Gets or sets the inconsistent conversation IDs returned by <see cref="ValidatePageAsync"/>.
    /// </summary>
    public IReadOnlySet<string> InconsistentConversationIds { get; set; } = new HashSet<string>(StringComparer.Ordinal);

    /// <inheritdoc />
    public ValueTask<ConversationProjectedReadModels?> ReadAsync(
        TenantId tenantId,
        ConversationId conversationId,
        CancellationToken cancellationToken = default)
    {
        if (DetailException is not null)
        {
            throw DetailException;
        }

        return ValueTask.FromResult(DetailModels);
    }

    /// <inheritdoc />
    public ValueTask<ConversationProjectionIndexSnapshot> ListAsync(
        TenantId tenantId,
        CancellationToken cancellationToken = default)
    {
        if (ListException is not null)
        {
            throw ListException;
        }

        return ValueTask.FromResult(ListSnapshot);
    }

    /// <inheritdoc />
    public ValueTask<IReadOnlySet<string>> ValidatePageAsync(
        TenantId tenantId,
        ConversationProjectionIndexSnapshot snapshot,
        IReadOnlyList<ConversationSummaryProjectionV1> page,
        CancellationToken cancellationToken = default)
        => ValueTask.FromResult(InconsistentConversationIds);
}
