// <copyright file="Story27StructuralDisposition.cs" company="ITANEO">
// Copyright (c) ITANEO. All rights reserved.
// Licensed under the MIT License.
// </copyright>

namespace Hexalith.Conversations.Conformance.Tests;

/// <summary>Tracks the effect of Story 2.7 on shared test fixtures and assertions.</summary>
/// <param name="Subject">Test, guard or component under review.</param>
/// <param name="Change">Effect of the structural change on coverage.</param>
/// <param name="Ac">Acceptance criterion governing the change.</param>
/// <param name="Rationale">Reason for the chosen disposition.</param>
/// <param name="OwningStory">Story responsible for the change, where applicable.</param>
/// <param name="GreenAfterChange">Whether the checks passed after the change.</param>
internal sealed record Story27StructuralDisposition(
    string Subject,
    string Change,
    string Ac,
    string Rationale,
    string OwningStory,
    bool GreenAfterChange);
