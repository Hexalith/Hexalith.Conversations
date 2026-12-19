// <copyright file="FaultInjectionV1.cs" company="ITANEO">
// Copyright (c) ITANEO. All rights reserved.
// Licensed under the MIT License.
// </copyright>

namespace Hexalith.Conversations.Conformance.Tests;

/// <summary>Shows whether the suite detects a deliberate change to a production branch.</summary>
/// <param name="BranchFlipped">Condition deliberately reversed for this experiment.</param>
/// <param name="OriginalOracleResult">Outcome before adding coverage, if observed.</param>
/// <param name="Result">Outcome of the suite after adding coverage.</param>
internal sealed record FaultInjectionV1(
    string BranchFlipped,
    string? OriginalOracleResult,
    string Result);
