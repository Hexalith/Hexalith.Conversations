namespace Hexalith.Conversations.Conformance.Tests;

/// <summary>
/// Append-only record of a Story 2.4 (FR-5) structural disposition: the "remove-and-replace" -> "greenfield-adopt"
/// correction (no bespoke state-store/merge code existed; the work adds the shared persisted read-model store +
/// write policy and closes the deferred-from-2.3 read-store binding), the re-expressed Server-boundary
/// Dapr.Client clause, and the projection Contracts DTOs confirmed Keep — recorded so no later test-count
/// change is unaccounted for (agreements A2/A3; Story 5.2 reconciliation).
/// </summary>
/// <param name="Subject">The recorded subject.</param>
/// <param name="Change">The recorded change.</param>
/// <param name="Ac">The recorded ac.</param>
/// <param name="Rationale">The recorded rationale.</param>
/// <param name="OwningStory">The recorded owning story.</param>
/// <param name="GreenAfterChange">The recorded green after change.</param>
internal sealed record Story24StructuralDisposition(
    string Subject,
    string Change,
    string Ac,
    string Rationale,
    string OwningStory,
    bool GreenAfterChange);
