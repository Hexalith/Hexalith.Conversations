namespace Hexalith.Conversations.Conformance.Tests;

/// <summary>Captured Carry Forward Entry in the release evidence.</summary>
/// <param name="Id">The recorded id.</param>
/// <param name="Description">The recorded description.</param>
/// <param name="Disposition">The recorded disposition.</param>
/// <param name="OwningStory">The recorded owning story.</param>
internal sealed record CarryForwardEntry(
    string Id,
    string Description,
    string Disposition,
    string? OwningStory);
