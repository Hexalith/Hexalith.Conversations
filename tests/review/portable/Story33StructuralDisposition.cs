namespace Hexalith.Conversations.Conformance.Tests;

/// <summary>
/// Append-only record of a Story 3.3 (FR-15) structural disposition: the diagnostics/telemetry scaffolding helper
/// promoted into Commons and adopted by Conversations thin wrappers; the Story 1.3 telemetry/status suites
/// retargeted without weakening; and the conformance project-reference disposition retained honestly because live
/// Server-owned conformance behavior still remains.
/// </summary>
/// <param name="Subject">The recorded subject.</param>
/// <param name="Change">The recorded change.</param>
/// <param name="Ac">The recorded ac.</param>
/// <param name="Rationale">The recorded rationale.</param>
/// <param name="OwningStory">The recorded owning story.</param>
/// <param name="GreenAfterChange">The recorded green after change.</param>
internal sealed record Story33StructuralDisposition(
    string Subject,
    string Change,
    string Ac,
    string Rationale,
    string OwningStory,
    bool GreenAfterChange);
