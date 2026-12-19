// <copyright file="CarryForwardEntry.cs" company="ITANEO">
// Copyright (c) ITANEO. All rights reserved.
// Licensed under the MIT License.
// </copyright>

namespace Hexalith.Conversations.Conformance.Tests;

/// <summary>Tracks a coverage gap carried forward from Story 1.2.</summary>
/// <param name="Id">Stable identifier for the finding.</param>
/// <param name="Description">Behavior still lacking coverage.</param>
/// <param name="Disposition">Action taken or assigned for follow-up.</param>
/// <param name="OwningStory">Story responsible for the change, where applicable.</param>
internal sealed record CarryForwardEntry(
    string Id,
    string Description,
    string Disposition,
    string? OwningStory);
