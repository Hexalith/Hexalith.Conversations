// <copyright file="OracleStatusV1.cs" company="ITANEO">
// Copyright (c) ITANEO. All rights reserved.
// Licensed under the MIT License.
// </copyright>

namespace Hexalith.Conversations.Conformance.Tests;

/// <summary>Reconciles the suite size before and after the coverage changes.</summary>
/// <param name="BaselineBeforeBackfill">Number of tests in the original suite.</param>
/// <param name="BackfillTestCount">Number of new characterization tests.</param>
/// <param name="TotalAfterBackfill">Resulting number of tests in the suite.</param>
/// <param name="Result">Outcome of the suite after adding coverage.</param>
/// <param name="Note">Context needed to interpret the counts.</param>
internal sealed record OracleStatusV1(
    int BaselineBeforeBackfill,
    int BackfillTestCount,
    int TotalAfterBackfill,
    string Result,
    string Note);
