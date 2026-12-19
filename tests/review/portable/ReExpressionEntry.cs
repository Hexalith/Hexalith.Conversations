// <copyright file="ReExpressionEntry.cs" company="ITANEO">
// Copyright (c) ITANEO. All rights reserved.
// Licensed under the MIT License.
// </copyright>

namespace Hexalith.Conversations.Conformance.Tests;

/// <summary>Maps a replacement test to the public behavior it preserves.</summary>
/// <param name="File">Source file containing the assertions.</param>
/// <param name="PublicSurface">Public API exercised by the replacement test.</param>
/// <param name="Classification">Disposition assigned under the register legend.</param>
/// <param name="OwningStory">Story responsible for the change, where applicable.</param>
/// <param name="CoversCasesNotIn">Existing suite whose coverage this test extends.</param>
/// <param name="BaselineGreen">Whether the test passed at the baseline.</param>
internal sealed record ReExpressionEntry(
    string File,
    string PublicSurface,
    string Classification,
    string? OwningStory,
    string CoversCasesNotIn,
    bool BaselineGreen);
