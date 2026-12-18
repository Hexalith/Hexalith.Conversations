namespace Hexalith.Conversations.Conformance.Tests;

/// <summary>Captured Blind Spot Analysis V1 in the release evidence.</summary>
/// <param name="ArtifactKind">The recorded artifact kind.</param>
/// <param name="Version">The recorded version.</param>
/// <param name="Purpose">The recorded purpose.</param>
/// <param name="BaselineCommit">The recorded baseline commit.</param>
/// <param name="Branch">The recorded branch.</param>
/// <param name="WorkingTreeState">The recorded working tree state.</param>
/// <param name="StoryReference">The recorded story reference.</param>
/// <param name="RunDate">The recorded run date.</param>
/// <param name="Toolchain">The recorded toolchain.</param>
/// <param name="Commands">The recorded commands.</param>
/// <param name="OracleStatus">The recorded oracle status.</param>
/// <param name="Behaviors">The recorded behaviors.</param>
/// <param name="AcceptedGaps">The recorded accepted gaps.</param>
/// <param name="DetectedVariances">The recorded detected variances.</param>
internal sealed record BlindSpotAnalysisV1(
    string ArtifactKind,
    string Version,
    string Purpose,
    string BaselineCommit,
    string Branch,
    string WorkingTreeState,
    string StoryReference,
    string RunDate,
    ToolchainV1 Toolchain,
    CommandsV1 Commands,
    OracleStatusV1 OracleStatus,
    IReadOnlyList<BehaviorFindingV1> Behaviors,
    IReadOnlyList<AcceptedGapV1> AcceptedGaps,
    IReadOnlyList<DetectedVarianceV1> DetectedVariances);
