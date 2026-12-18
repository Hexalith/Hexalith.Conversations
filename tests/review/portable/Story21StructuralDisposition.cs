namespace Hexalith.Conversations.Conformance.Tests;

/// <summary>
/// Append-only record of a test/guard whose premise an owning story deliberately changed (per team
/// agreement A2: no test is silently weakened — every modification is recorded and traceable).
/// </summary>
/// <param name="Subject">The recorded subject.</param>
/// <param name="Change">The recorded change.</param>
/// <param name="Ac">The recorded ac.</param>
/// <param name="Rationale">The recorded rationale.</param>
/// <param name="OwningStory">The recorded owning story.</param>
/// <param name="GreenAfterChange">The recorded green after change.</param>
internal sealed record Story21StructuralDisposition(
    string Subject,
    string Change,
    string Ac,
    string Rationale,
    string OwningStory,
    bool GreenAfterChange);
