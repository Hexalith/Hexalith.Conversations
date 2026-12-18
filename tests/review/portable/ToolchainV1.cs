namespace Hexalith.Conversations.Conformance.Tests;

/// <summary>Captured Toolchain V1 in the release evidence.</summary>
/// <param name="DotnetSdk">The recorded dotnet sdk.</param>
/// <param name="TargetFramework">The recorded target framework.</param>
/// <param name="TestStack">The recorded test stack.</param>
/// <param name="CoverageCollector">The recorded coverage collector.</param>
/// <param name="MutationApproach">The recorded mutation approach.</param>
internal sealed record ToolchainV1(
    string DotnetSdk,
    string TargetFramework,
    string TestStack,
    string CoverageCollector,
    string MutationApproach);
