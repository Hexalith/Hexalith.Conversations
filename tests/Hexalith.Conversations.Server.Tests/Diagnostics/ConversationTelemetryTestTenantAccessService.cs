// <copyright file="ConversationTelemetryTestTenantAccessService.cs" company="ITANEO">
// Copyright (c) ITANEO. All rights reserved.
// Licensed under the MIT License.
// </copyright>

using Hexalith.Conversations.Contracts.Identifiers;
using Hexalith.Conversations.Server.TenantAccess;

namespace Hexalith.Conversations.Server.Tests.Diagnostics;

/// <summary>
/// Configurable tenant-access service double for host-level telemetry export tests.
/// </summary>
internal sealed class ConversationTelemetryTestTenantAccessService : IConversationTenantAccessService
{
    /// <summary>
    /// Gets or sets a value indicating whether read requests are authorized.
    /// </summary>
    public bool AllowReads { get; set; } = true;

    /// <summary>
    /// Gets or sets an optional remaining count of allowed read checks before subsequent checks deny.
    /// </summary>
    public int? RemainingAllowedReads { get; set; }

    /// <summary>Gets or sets the failure thrown by a read check instead of granting or denying access.</summary>
    public Func<Exception?>? ReadFailure { get; set; }

    /// <inheritdoc />
    public ValueTask<ConversationTenantAccessDecision> CheckAccessAsync(
        ConversationTenantAccessRequirement requirement,
        TenantId? trustedTenantId,
        string? callerPrincipalId,
        TenantId? routeTenantId = null,
        TenantId? commandTenantId = null,
        TenantId? aggregateTenantId = null,
        TenantId? projectionTenantId = null,
        TenantId? idempotencyTenantId = null,
        CancellationToken cancellationToken = default)
    {
        if (ReadFailure?.Invoke() is { } failure)
        {
            return ValueTask.FromException<ConversationTenantAccessDecision>(failure);
        }

        bool allowed = AllowReads;
        if (allowed && RemainingAllowedReads.HasValue)
        {
            allowed = RemainingAllowedReads.Value > 0;
            RemainingAllowedReads = Math.Max(0, RemainingAllowedReads.Value - 1);
        }

        if (allowed && trustedTenantId is not null && !string.IsNullOrWhiteSpace(callerPrincipalId))
        {
            return ValueTask.FromResult(ConversationTenantAccessDecision.Allowed(requirement, trustedTenantId, callerPrincipalId));
        }

        return ValueTask.FromResult(ConversationTenantAccessDecision.Denied(
            requirement,
            trustedTenantId,
            callerPrincipalId,
            ConversationTenantAccessDenialReason.InsufficientRole));
    }
}
