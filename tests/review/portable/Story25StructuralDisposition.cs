namespace Hexalith.Conversations.Conformance.Tests;

/// <summary>
/// Append-only record of a Story 2.5 (FR-6) structural disposition: the "Promote" -> "Consume" correction (the
/// full-replay projection seam pre-exists in the platform, so the local orchestration is consumed-and-deleted,
/// not promoted), the conversation-specific materialization logic confirmed Keep and delegated to behind the
/// platform seam, and the projection materializer / live-freshness tests retained (the AC-4 retire/retarget
/// precondition did not occur because the in-module materialization entry point is preserved) — recorded so no
/// later test-count change is unaccounted for (agreements A2/A3; Story 5.2 reconciliation).
/// </summary>
/// <param name="Subject">The recorded subject.</param>
/// <param name="Change">The recorded change.</param>
/// <param name="Ac">The recorded ac.</param>
/// <param name="Rationale">The recorded rationale.</param>
/// <param name="OwningStory">The recorded owning story.</param>
/// <param name="GreenAfterChange">The recorded green after change.</param>
internal sealed record Story25StructuralDisposition(
    string Subject,
    string Change,
    string Ac,
    string Rationale,
    string OwningStory,
    bool GreenAfterChange);
