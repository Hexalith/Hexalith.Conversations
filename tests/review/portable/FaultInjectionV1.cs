namespace Hexalith.Conversations.Conformance.Tests;

/// <summary>Captured Fault Injection V1 in the release evidence.</summary>
/// <param name="BranchFlipped">The recorded branch flipped.</param>
/// <param name="OriginalOracleResult">The recorded original oracle result.</param>
/// <param name="Result">The recorded result.</param>
internal sealed record FaultInjectionV1(
    string BranchFlipped,
    string? OriginalOracleResult,
    string Result);
