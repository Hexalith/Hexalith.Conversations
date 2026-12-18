namespace Hexalith.Conversations.Conformance.Tests;

/// <summary>Captured Commands V1 in the release evidence.</summary>
/// <param name="ConformanceOracle">The recorded conformance oracle.</param>
/// <param name="Coverage">The recorded coverage.</param>
/// <param name="FaultInjection">The recorded fault injection.</param>
internal sealed record CommandsV1(string ConformanceOracle, string Coverage, string FaultInjection);
