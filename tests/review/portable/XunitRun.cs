namespace Hexalith.Conversations.Conformance.Tests;

/// <summary>Captured Xunit Run in the release evidence.</summary>
/// <param name="Passed">The recorded passed.</param>
/// <param name="Failed">The recorded failed.</param>
/// <param name="Skipped">The recorded skipped.</param>
/// <param name="PassedTests">The recorded passed tests.</param>
internal sealed record XunitRun(int Passed, int Failed, int Skipped, IReadOnlyCollection<string> PassedTests);
