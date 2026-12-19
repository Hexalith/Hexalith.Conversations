// <copyright file="BlindSpotAnalysisV1.cs" company="ITANEO">
// Copyright (c) ITANEO. All rights reserved.
// Licensed under the MIT License.
// </copyright>

namespace Hexalith.Conversations.Conformance.Tests;

/// <summary>Collects the Story 1.2 experiments and the coverage added in response.</summary>
/// <param name="ArtifactKind">Identifier for the analysis format.</param>
/// <param name="Version">Version of the evidence format.</param>
/// <param name="Purpose">Scope of the analysis.</param>
/// <param name="BaselineCommit">Source revision used for the initial measurement.</param>
/// <param name="Branch">Branch measured at capture.</param>
/// <param name="WorkingTreeState">Local changes present during measurement.</param>
/// <param name="StoryReference">Story that requested the analysis.</param>
/// <param name="RunDate">Date of the experiments.</param>
/// <param name="Toolchain">Versions and tools used during measurement.</param>
/// <param name="Commands">Reproduction steps for the measurements.</param>
/// <param name="OracleStatus">Suite counts and outcome after adding coverage.</param>
/// <param name="Behaviors">Findings for each release behavior.</param>
/// <param name="AcceptedGaps">Known gaps assigned to later stories.</param>
/// <param name="DetectedVariances">Unexpected results handed off for investigation.</param>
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
