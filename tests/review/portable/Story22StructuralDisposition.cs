namespace Hexalith.Conversations.Conformance.Tests;

/// <summary>
/// Append-only record of a Story 2.2 (FR-7) structural disposition: a shim removed as redundant, or a
/// genuine domain subsystem confirmed Keep, recorded so no later test-count reduction is unaccounted for
/// (agreements A2/A3; Story 5.2 reconciliation).
/// </summary>
/// <param name="Subject">The recorded subject.</param>
/// <param name="Change">The recorded change.</param>
/// <param name="Ac">The recorded ac.</param>
/// <param name="Rationale">The recorded rationale.</param>
/// <param name="OwningStory">The recorded owning story.</param>
/// <param name="GreenAfterChange">The recorded green after change.</param>
internal sealed record Story22StructuralDisposition(
    string Subject,
    string Change,
    string Ac,
    string Rationale,
    string OwningStory,
    bool GreenAfterChange);
