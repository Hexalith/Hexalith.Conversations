namespace Hexalith.Conversations.Conformance.Tests;

/// <summary>Captured At Risk Test Entry in the release evidence.</summary>
/// <param name="File">The recorded file.</param>
/// <param name="Coupling">The recorded coupling.</param>
/// <param name="Classification">The recorded classification.</param>
/// <param name="Rationale">The recorded rationale.</param>
/// <param name="OwningStory">The recorded owning story.</param>
/// <param name="ReExpressedAs">The recorded re expressed as.</param>
/// <param name="BaselineGreen">The recorded baseline green.</param>
internal sealed record AtRiskTestEntry(
    string File,
    string Coupling,
    string Classification,
    string Rationale,
    string? OwningStory,
    string? ReExpressedAs,
    bool BaselineGreen);
