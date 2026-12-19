// <copyright file="ToolchainV1.cs" company="ITANEO">
// Copyright (c) ITANEO. All rights reserved.
// Licensed under the MIT License.
// </copyright>

namespace Hexalith.Conversations.Conformance.Tests;

/// <summary>Identifies the tools used to measure coverage and inject faults.</summary>
/// <param name="DotnetSdk">Version of the .NET SDK used for the run.</param>
/// <param name="TargetFramework">Framework targeted by the tests.</param>
/// <param name="TestStack">Test runner and assertion libraries.</param>
/// <param name="CoverageCollector">Collector used for the coverage report.</param>
/// <param name="MutationApproach">Method used to introduce and remove test faults.</param>
internal sealed record ToolchainV1(
    string DotnetSdk,
    string TargetFramework,
    string TestStack,
    string CoverageCollector,
    string MutationApproach);
