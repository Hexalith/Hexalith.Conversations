// <copyright file="AtRiskTestEntry.cs" company="ITANEO">
// Copyright (c) ITANEO. All rights reserved.
// Licensed under the MIT License.
// </copyright>

namespace Hexalith.Conversations.Conformance.Tests;

/// <summary>Identifies a test or assertion group coupled to an implementation detail.</summary>
/// <param name="File">Source file containing the assertions.</param>
/// <param name="Coupling">Implementation detail the test depends on.</param>
/// <param name="Classification">Disposition assigned under the register legend.</param>
/// <param name="Rationale">Reason for the chosen disposition.</param>
/// <param name="OwningStory">Story responsible for the change, where applicable.</param>
/// <param name="ReExpressedAs">Replacement coverage, if required.</param>
/// <param name="BaselineGreen">Whether the test passed at the baseline.</param>
internal sealed record AtRiskTestEntry(
    string File,
    string Coupling,
    string Classification,
    string Rationale,
    string? OwningStory,
    string? ReExpressedAs,
    bool BaselineGreen);
