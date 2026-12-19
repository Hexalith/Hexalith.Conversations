// <copyright file="AtRiskTestRegisterV1.cs" company="ITANEO">
// Copyright (c) ITANEO. All rights reserved.
// Licensed under the MIT License.
// </copyright>

namespace Hexalith.Conversations.Conformance.Tests;

/// <summary>Root of the at-risk test register artifact.</summary>
internal sealed record AtRiskTestRegisterV1
{
    /// <summary>Gets the artifact type used by register readers.</summary>
    public required string ArtifactKind { get; init; }

    /// <summary>Gets the register format version.</summary>
    public required string Version { get; init; }

    /// <summary>Gets the revision used to classify test coupling.</summary>
    public required string BaselineCommit { get; init; }

    /// <summary>Gets the identity of the register generator.</summary>
    public required string GeneratedBy { get; init; }

    /// <summary>Gets the scope of the register.</summary>
    public required string Description { get; init; }

    /// <summary>Gets the rules for interpreting test dispositions.</summary>
    public required ClassificationLegend ClassificationLegend { get; init; }

    /// <summary>Gets the tests and assertion groups at risk.</summary>
    public required IReadOnlyList<AtRiskTestEntry> Tests { get; init; }

    /// <summary>Gets the public behavior checks added in Story 1.3.</summary>
    public required IReadOnlyList<ReExpressionEntry> ReExpressionsAddedByThisStory { get; init; }

    /// <summary>Gets the coverage gaps inherited from Story 1.2.</summary>
    public required IReadOnlyList<CarryForwardEntry> CarryForwardsFromStory12 { get; init; }

    /// <summary>Gets the plan for the remaining project dependency.</summary>
    public required ProjectReferenceDisposition ProjectReferenceDisposition { get; init; }

    /// <summary>Gets the structural changes reviewed in Story 2.1.</summary>
    public required IReadOnlyList<Story21StructuralDisposition> Story21StructuralDispositions { get; init; }

    /// <summary>Gets the structural changes reviewed in Story 2.2.</summary>
    public required IReadOnlyList<Story22StructuralDisposition> Story22StructuralDispositions { get; init; }

    /// <summary>Gets the structural changes reviewed in Story 2.3.</summary>
    public required IReadOnlyList<Story23StructuralDisposition> Story23StructuralDispositions { get; init; }

    /// <summary>Gets the structural changes reviewed in Story 2.4.</summary>
    public required IReadOnlyList<Story24StructuralDisposition> Story24StructuralDispositions { get; init; }

    /// <summary>Gets the structural changes reviewed in Story 2.5.</summary>
    public required IReadOnlyList<Story25StructuralDisposition> Story25StructuralDispositions { get; init; }

    /// <summary>Gets the structural changes reviewed in Story 2.6.</summary>
    public required IReadOnlyList<Story26StructuralDisposition> Story26StructuralDispositions { get; init; }

    /// <summary>Gets the structural changes reviewed in Story 2.7.</summary>
    public required IReadOnlyList<Story27StructuralDisposition> Story27StructuralDispositions { get; init; }

    /// <summary>Gets the structural changes reviewed in Story 3.3.</summary>
    public required IReadOnlyList<Story33StructuralDisposition> Story33StructuralDispositions { get; init; }
}
