// <copyright file="AcceptedGapV1.cs" company="ITANEO">
// Copyright (c) ITANEO. All rights reserved.
// Licensed under the MIT License.
// </copyright>

namespace Hexalith.Conversations.Conformance.Tests;

/// <summary>Assigns responsibility for a known gap in the release checks.</summary>
/// <param name="Area">Release behavior affected by the gap.</param>
/// <param name="Description">Behavior still lacking coverage.</param>
/// <param name="Rationale">Reason for the chosen disposition.</param>
/// <param name="ClosingStory">Story assigned to close the gap.</param>
internal sealed record AcceptedGapV1(string Area, string Description, string Rationale, string ClosingStory);
