namespace Hexalith.Conversations.Conformance.Tests;

/// <summary>Captured Project Reference Disposition in the release evidence.</summary>
/// <param name="Reference">The recorded reference.</param>
/// <param name="Classification">The recorded classification.</param>
/// <param name="Rationale">The recorded rationale.</param>
/// <param name="TargetEndState">The recorded target end state.</param>
/// <param name="PathToGetThere">The recorded path to get there.</param>
/// <param name="RemovedInThisStory">The recorded removed in this story.</param>
/// <param name="OwningStory">The recorded owning story.</param>
internal sealed record ProjectReferenceDisposition(
    string Reference,
    string Classification,
    string Rationale,
    string TargetEndState,
    string PathToGetThere,
    bool RemovedInThisStory,
    string OwningStory);
