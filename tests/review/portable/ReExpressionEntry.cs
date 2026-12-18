namespace Hexalith.Conversations.Conformance.Tests;

/// <summary>Captured Re Expression Entry in the release evidence.</summary>
/// <param name="File">The recorded file.</param>
/// <param name="PublicSurface">The recorded public surface.</param>
/// <param name="Classification">The recorded classification.</param>
/// <param name="OwningStory">The recorded owning story.</param>
/// <param name="CoversCasesNotIn">The recorded covers cases not in.</param>
/// <param name="BaselineGreen">The recorded baseline green.</param>
internal sealed record ReExpressionEntry(
    string File,
    string PublicSurface,
    string Classification,
    string? OwningStory,
    string CoversCasesNotIn,
    bool BaselineGreen);
