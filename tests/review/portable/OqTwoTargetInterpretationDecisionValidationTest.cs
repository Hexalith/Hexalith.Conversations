// <copyright file="OqTwoTargetInterpretationDecisionValidationTest.cs" company="ITANEO">
// Copyright (c) ITANEO. All rights reserved.
// Licensed under the MIT License.
// </copyright>

using System.Text.Json;

using Hexalith.Conversations.TestSupport;

namespace Hexalith.Conversations.Conformance.Tests;

/// <summary>
/// Validates the approved OQ-2 target interpretation and its immutable historical evidence boundary.
/// </summary>
public sealed class OqTwoTargetInterpretationDecisionValidationTest
{
    private const string DecisionJsonFileName = "oq-2-target-interpretation-decision-v1.json";
    private const string DecisionMarkdownFileName = "oq-2-target-interpretation-decision-v1.md";
    private const string MinimalModuleFileName = "minimal-module-authoring-cost-sm2-baseline-v1.json";
    private const string SuccessMetricReportFileName = "success-metric-report-and-attestation-v1.json";
    private const string ReleaseOwnerDecisionFileName = "success-metric-report-and-attestation-v1-release-owner-decision.json";

    /// <summary>OQ-2 JSON and Markdown recorded the approved resolution, approver, reference and JSON authority.</summary>
    [Fact]
    public void DecisionArtifactsShouldExistAndRecordApprovedResolution()
    {
        string jsonPath = Path.Combine(ReleaseEvidenceDirectory(), DecisionJsonFileName);
        string markdownPath = Path.Combine(ReleaseEvidenceDirectory(), DecisionMarkdownFileName);

        File.Exists(jsonPath).ShouldBeTrue("The machine-readable OQ-2 decision must be committed.");
        File.Exists(markdownPath).ShouldBeTrue("The human-readable OQ-2 decision must be committed.");

        using JsonDocument doc = LoadDecision();
        JsonElement root = doc.RootElement;
        string markdown = RepositoryLocator.ReadAllText(markdownPath);

        root.GetProperty("artifact").GetString().ShouldBe("oq-2-target-interpretation-decision");
        root.GetProperty("version").GetInt32().ShouldBe(1);
        root.GetProperty("status").GetString().ShouldBe("approved");
        root.GetProperty("oq2Status").GetString().ShouldBe("resolved-confirmed");
        root.GetProperty("approvedBy").GetString().ShouldBe("Jerome");
        root.GetProperty("approvalReference").GetString().ShouldBe(
            "_bmad-output/planning-artifacts/sprint-change-proposal-2026-07-14-oq-2-target-interpretation.md");

        markdown.ShouldContain("**Status:** approved", Case.Sensitive);
        markdown.ShouldContain("**OQ-2 status:** resolved-confirmed", Case.Sensitive);
        markdown.ShouldContain("**Approved by:** Jerome", Case.Sensitive);
        markdown.ShouldContain("The JSON artifact is authoritative", Case.Sensitive);
    }

    /// <summary>SM-1 reduction recomputed from the report and met the inclusive 40% target.</summary>
    [Fact]
    public void SmOneTargetShouldRecomputeAndBeMetInclusively()
    {
        using JsonDocument decisionDoc = LoadDecision();
        using JsonDocument reportDoc = LoadEvidenceArtifact(SuccessMetricReportFileName);

        JsonElement sm1 = decisionDoc.RootElement.GetProperty("sm1");
        JsonElement reportSm1 = reportDoc.RootElement.GetProperty("successMetrics").GetProperty("sm1");

        int baseline = reportSm1.GetProperty("baselinePlumbingLoc").GetInt32();
        int removed = reportSm1.GetProperty("removedOrExternalizedPlumbingLoc").GetInt32();
        decimal expectedReduction = CalculateReductionPercentage(baseline, removed);

        sm1.GetProperty("baselinePlumbingLoc").GetInt32().ShouldBe(baseline);
        sm1.GetProperty("removedOrExternalizedPlumbingLoc").GetInt32().ShouldBe(removed);
        sm1.GetProperty("reductionPercentage").GetDecimal().ShouldBe(expectedReduction);
        sm1.GetProperty("thresholdPercentage").GetDecimal().ShouldBe(40.0m);
        sm1.GetProperty("comparisonOperator").GetString().ShouldBe(">=");
        sm1.GetProperty("comparisonRule").GetString().ShouldBe("inclusive");
        (expectedReduction >= sm1.GetProperty("thresholdPercentage").GetDecimal()).ShouldBeTrue();
        sm1.GetProperty("result").GetString().ShouldBe("met");
    }

    /// <summary>SM-2 recomputed both reductions, with file count decisive at 50% and explicitly low confidence.</summary>
    [Fact]
    public void SmTwoTargetShouldRecomputeAndRemainEstimateQualified()
    {
        using JsonDocument decisionDoc = LoadDecision();
        using JsonDocument baselineDoc = LoadEvidenceArtifact(MinimalModuleFileName);

        JsonElement sm2 = decisionDoc.RootElement.GetProperty("sm2");
        JsonElement source = baselineDoc.RootElement;
        int templateFiles = source.GetProperty("templateMinimal").GetProperty("fileCount").GetInt32();
        int preInitiativeFiles = source.GetProperty("preInitiativeEquivalent").GetProperty("fileCount").GetInt32();
        int templateLoc = source.GetProperty("templateMinimal").GetProperty("loc").GetInt32();
        int preInitiativeLoc = source.GetProperty("preInitiativeEquivalent").GetProperty("loc").GetInt32();
        decimal expectedFileReduction = CalculateReductionPercentage(preInitiativeFiles, preInitiativeFiles - templateFiles);
        decimal expectedLocReduction = CalculateReductionPercentage(preInitiativeLoc, preInitiativeLoc - templateLoc);

        sm2.GetProperty("templateMinimalFileCount").GetInt32().ShouldBe(templateFiles);
        sm2.GetProperty("preInitiativeFileCount").GetInt32().ShouldBe(preInitiativeFiles);
        sm2.GetProperty("templateMinimalLoc").GetInt32().ShouldBe(templateLoc);
        sm2.GetProperty("preInitiativeLoc").GetInt32().ShouldBe(preInitiativeLoc);
        sm2.GetProperty("fileReductionPercentage").GetDecimal().ShouldBe(expectedFileReduction);
        sm2.GetProperty("locReductionPercentage").GetDecimal().ShouldBe(expectedLocReduction);
        sm2.GetProperty("thresholdPercentage").GetDecimal().ShouldBe(50.0m);
        sm2.GetProperty("comparisonOperator").GetString().ShouldBe(">=");
        sm2.GetProperty("comparisonRule").GetString().ShouldBe("inclusive");
        sm2.GetProperty("decisiveDimension").GetString().ShouldBe("file-count-reduction");
        sm2.GetProperty("supportingDimension").GetString().ShouldBe("loc-reduction");
        sm2.GetProperty("measurementType").GetString().ShouldBe("estimated");
        sm2.GetProperty("confidence").GetString().ShouldBe("low");
        expectedFileReduction.ShouldBe(50.0m);
        (expectedFileReduction >= sm2.GetProperty("thresholdPercentage").GetDecimal()).ShouldBeTrue();
        sm2.GetProperty("result").GetString().ShouldBe("met-on-accepted-estimate");

        string limitations = string.Join(
            ' ',
            sm2.GetProperty("limitations").EnumerateArray().Select(item => item.GetString()));
        limitations.ShouldContain("manifest baseline", Case.Insensitive);
        limitations.ShouldContain("low-confidence estimate", Case.Insensitive);
        limitations.ShouldContain("must not be presented as unconditional or high-confidence proof", Case.Insensitive);
    }

    /// <summary>Six historical hashes and prior metric/decision states survived the later OQ-2 resolution.</summary>
    [Fact]
    public void HistoricalEvidenceBindingsShouldMatchAndRemainPointInTimeEvidence()
    {
        using JsonDocument decisionDoc = LoadDecision();
        JsonElement root = decisionDoc.RootElement;
        JsonElement bindings = root.GetProperty("historicalEvidenceBindings");
        string repositoryRoot = FindRepositoryRoot();

        HashSet<string> expected = new(StringComparer.Ordinal);
        foreach (string file in new[] { MinimalModuleFileName, SuccessMetricReportFileName, ReleaseOwnerDecisionFileName })
        {
            expected.Add($"docs/release-evidence/{file}");
            expected.Add($"docs/release-evidence/{Path.ChangeExtension(file, ".md")}");
        }

        bindings.GetArrayLength().ShouldBe(6);

        foreach (JsonElement binding in bindings.EnumerateArray())
        {
            string relativePath = binding.GetProperty("path").GetString() ?? string.Empty;
            string expectedHash = binding.GetProperty("sha256").GetString() ?? string.Empty;
            expected.Remove(relativePath).ShouldBeTrue($"Duplicate or unexpected historical path '{relativePath}'.");
            var contained = RepositoryLocator.ResolveContainedPath(repositoryRoot, relativePath);
            contained.IsSuccess.ShouldBeTrue(contained.Message);
            File.Exists(contained.Value!).ShouldBeTrue($"Historical evidence file '{relativePath}' must exist.");
            ComputeFileSha256(contained.Value!).ShouldBe(expectedHash, $"Historical evidence file '{relativePath}' must remain byte-identical.");
            binding.GetProperty("role").GetString().ShouldNotBeNullOrWhiteSpace();
        }

        expected.ShouldBeEmpty();
        using JsonDocument historicalReport = LoadEvidenceArtifact(SuccessMetricReportFileName);
        historicalReport.RootElement.GetProperty("successMetrics").GetProperty("sm1").GetProperty("targetStatus").GetString()
            .ShouldBe("unknown-accepted");
        historicalReport.RootElement.GetProperty("successMetrics").GetProperty("sm2").GetProperty("targetStatus").GetString()
            .ShouldBe("unconfirmed-estimate-only");

        using JsonDocument historicalReleaseDecision = LoadEvidenceArtifact(ReleaseOwnerDecisionFileName);
        historicalReleaseDecision.RootElement.GetProperty("status").GetString().ShouldBe("signed");
        historicalReleaseDecision.RootElement.GetProperty("decision").GetProperty("acceptedRiskIds")
            .EnumerateArray()
            .Select(item => item.GetString() ?? string.Empty)
            .ShouldContain("oq-2-target-confirmation");

        string preservationRules = string.Join(
            ' ',
            root.GetProperty("preservationRules").EnumerateArray().Select(item => item.GetString()));
        preservationRules.ShouldContain("point-in-time statement", Case.Insensitive);
        preservationRules.ShouldContain("prospectively supersedes", Case.Insensitive);

        string nonClaims = string.Join(
            ' ',
            root.GetProperty("nonClaims").EnumerateArray().Select(item => item.GetString()));
        nonClaims.ShouldContain("does not re-sign", Case.Insensitive);
        nonClaims.ShouldContain("does not claim high-confidence", Case.Insensitive);
        nonClaims.ShouldContain("does not approve inherited platform controls", Case.Insensitive);
    }

    private static decimal CalculateReductionPercentage(int baseline, int removed)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(baseline);
        ArgumentOutOfRangeException.ThrowIfNegative(removed);
        return Math.Round((decimal)removed / baseline * 100m, 2, MidpointRounding.AwayFromZero);
    }

    private static string ComputeFileSha256(string path)
        => EvidenceManifest.HashFile(path);

    private static JsonDocument LoadDecision()
        => LoadEvidenceArtifact(DecisionJsonFileName);

    private static JsonDocument LoadEvidenceArtifact(string fileName)
        => JsonDocument.Parse(RepositoryLocator.ReadAllText(Path.Combine(ReleaseEvidenceDirectory(), fileName)));

    private static string ReleaseEvidenceDirectory()
        => Path.Combine(FindRepositoryRoot(), "docs", "release-evidence");

    private static string FindRepositoryRoot()
        => RepositoryLocator.FindRepositoryRoot();
}
