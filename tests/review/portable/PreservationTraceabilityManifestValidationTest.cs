// <copyright file="PreservationTraceabilityManifestValidationTest.cs" company="ITANEO">
// Copyright (c) ITANEO. All rights reserved.
// Licensed under the MIT License.
// </copyright>

using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Hexalith.Conversations.TestSupport;

namespace Hexalith.Conversations.Conformance.Tests;

/// <summary>
/// Independently validates the unapproved rc.2 preservation successor without rewriting approved rc.1.
/// </summary>
[Collection(ReleaseEvidenceArtifactCollection.Name)]
public sealed class PreservationTraceabilityManifestValidationTest
{
    private const string ManifestPath = "docs/release-evidence/preservation-traceability-manifest-v3-rc2.json";
    private const string MarkdownPath = "docs/release-evidence/preservation-traceability-manifest-v3-rc2.md";
    private const string SchemaPath = "docs/release-evidence/preservation-traceability-manifest-v3-rc2.schema.json";
    private const string GeneratorPath = "_bmad/scripts/generate_preservation_traceability_manifest_v3_rc2.py";
    private const string Rc1Path = "docs/release-evidence/preservation-traceability-manifest-v3.json";
    private const string Rc1ApprovalPath = "docs/release-evidence/preservation-traceability-manifest-v3-owner-approval.json";
    private const string PrdPath = "_bmad-output/planning-artifacts/prds/prd-Conversations-2026-06-02/prd.md";
    private const string UxMapPath = "_bmad-output/planning-artifacts/ux-requirement-map.md";
    private const string UxSpecificationPath = "_bmad-output/planning-artifacts/ux-design-specification.md";
    private const string ManifestSha256 = "d033756c84680dc6e671368966c60a1e2ee120965ea04dd0edf4e760cb702864";
    private const string SchemaSha256 = "2ae52028517ca00f9c0a6e8c736b77a664f7092bbbc45b89d52b522dd4c95bf8";
    private const string Rc1Sha256 = "a85f6b6c544790a21523f9f37c3b5f1cbb0586ba3f79fb58b80516207d57f3fc";
    private const string Rc1ApprovalSha256 = "23e07e8339d8822c35ef665d44a60238e237c4c29e37560d6f475585dd27df5a";
    private const string CandidateDigestAlgorithm = "sha256-path-mode-hash-size-overlay-v2";
    private const string CandidateKind = "base-plus-content-addressed-overlay";
    private static readonly string[] UxAcceptanceSections =
    [
        "Design System Acceptance Criteria",
        "2.3 Success Criteria",
        "Safety Acceptance Criteria",
        "Responsive Acceptance Criteria",
    ];

    /// <summary>The separate closed rc.2 schema, overlay, command summary and generator required governed execution receipts.</summary>
    [Fact]
    public void V2SchemaShouldBeSeparateClosedAndGoverned()
    {
        ComputeFileSha256(FullPath(SchemaPath)).ShouldBe(SchemaSha256);
        ComputeFileSha256(FullPath(ManifestPath)).ShouldBe(ManifestSha256);
        using JsonDocument schema = LoadJson(SchemaPath);
        JsonElement root = schema.RootElement;
        root.GetProperty("$schema").GetString().ShouldBe("https://json-schema.org/draft/2020-12/schema");
        root.GetProperty("$id").GetString().ShouldBe(Path.GetFileName(SchemaPath));
        root.GetProperty("additionalProperties").GetBoolean().ShouldBeFalse();
        root.GetProperty("properties").GetProperty("manifestVersion").GetProperty("const").GetString().ShouldBe("3.0.0-rc.2");
        root.GetProperty("properties").GetProperty("approval").GetProperty("additionalProperties").GetBoolean().ShouldBeFalse();
        root.GetProperty("properties").GetProperty("lineage").GetProperty("additionalProperties").GetBoolean().ShouldBeFalse();
        ComputeFileSha256(FullPath(Rc1Path)).ShouldBe(Rc1Sha256);
        ComputeFileSha256(FullPath(Rc1ApprovalPath)).ShouldBe(Rc1ApprovalSha256);
        ReviewEvidence.AssertPathAbsent(RepositoryRoot(), GeneratorPath);
        string generator = Encoding.UTF8.GetString(ReviewEvidence.Blob(GeneratorPath));
        generator.ShouldNotContain("--bootstrap");
        generator.ShouldContain("--require-green");
        generator.ShouldContain("--run-conformance");
        generator.ShouldContain("--run-build");
        generator.ShouldContain("validated_receipt");
        generator.ShouldContain("conformance-semantic-results.json");
        JsonElement overlaySchema = root.GetProperty("properties").GetProperty("sourceBinding").GetProperty("properties").GetProperty("ownerReviewOverlay");
        overlaySchema.GetProperty("additionalProperties").GetBoolean().ShouldBeFalse();
        overlaySchema.GetProperty("properties").TryGetProperty("committed", out _).ShouldBeFalse();
        overlaySchema.GetProperty("properties").GetProperty("candidateKind").GetProperty("const").GetString().ShouldBe(CandidateKind);
        JsonElement commandSummarySchema = root.GetProperty("$defs").GetProperty("commandBinding").GetProperty("properties").GetProperty("summary");
        commandSummarySchema.GetProperty("additionalProperties").GetBoolean().ShouldBeFalse();
        commandSummarySchema.GetProperty("required").EnumerateArray().Select(row => row.GetString()).ShouldBe(
            ["total", "passed", "failed", "skipped", "notRun", "testFramework", "runtime", "targetFramework"]);
    }

    /// <summary>Independent IDs and source text hashes matched 20 initiative FRs, 104 feature FRs, 77 NFRs, 52 UX decisions and 52 UX acceptance rows.</summary>
    [Fact]
    public void RequirementAndUxDenominatorsShouldMatchIndependentExtraction()
    {
        using JsonDocument manifest = LoadJson(ManifestPath);
        IReadOnlyDictionary<string, string> expected = ExtractRequirementAndUxSourceHashes();
        JsonElement[] actualRows = manifest.RootElement.GetProperty("obligations").EnumerateArray()
            .Where(row => IsRequirementOrUx(row.GetProperty("kind").GetString()))
            .ToArray();
        actualRows.Length.ShouldBe(expected.Count);
        actualRows.Select(row => row.GetProperty("id").GetString()!).ShouldBe(expected.Keys, ignoreOrder: true);
        foreach (JsonElement row in actualRows)
        {
            string id = row.GetProperty("id").GetString()!;
            row.GetProperty("source").GetProperty("textSha256").GetString().ShouldBe(expected[id], id);
        }

        actualRows.Count(row => row.GetProperty("kind").GetString() == "initiative-fr").ShouldBe(20);
        actualRows.Count(row => row.GetProperty("kind").GetString() == "feature-fr").ShouldBe(104);
        actualRows.Count(row => row.GetProperty("kind").GetString() == "feature-nfr").ShouldBe(77);
        actualRows.Count(row => row.GetProperty("kind").GetString() == "ux-decision").ShouldBe(52);
        actualRows.Count(row => row.GetProperty("kind").GetString() == "ux-acceptance").ShouldBe(52);
    }

    /// <summary>Rendered Markdown matched the JSON-derived projection and digest after newline normalization.</summary>
    [Fact]
    public void MarkdownProjectionShouldBeByteExact()
    {
        byte[] manifestBytes = RepositoryLocator.ReadAllBytes(FullPath(ManifestPath));
        string manifestSha256 = EvidenceManifest.HashBytes(manifestBytes);
        manifestSha256.ShouldBe(ManifestSha256);
        using JsonDocument manifest = JsonDocument.Parse(manifestBytes);
        string expected = RenderMarkdown(manifest.RootElement, manifestSha256);
        string markdown = new UTF8Encoding(false, true).GetString(RepositoryLocator.ReadAllBytes(FullPath(MarkdownPath)));
        markdown.ReplaceLineEndings("\n").ShouldBe(expected);
    }

    private static IReadOnlyDictionary<string, string> ExtractRequirementAndUxSourceHashes()
    {
        Dictionary<string, string> result = new(StringComparer.Ordinal);
        string[] prdLines = FrozenLines(PrdPath);
        Regex initiativePattern = new("^#### (FR-(?<ordinal>[0-9]+)):", RegexOptions.CultureInvariant);
        Regex featurePattern = new("^- \\*\\*(Feature-(?:FR|NFR)[0-9]+):\\*\\*\\s*(?<text>.+)$", RegexOptions.CultureInvariant);
        for (int index = 0; index < prdLines.Length; index++)
        {
            Match initiative = initiativePattern.Match(prdLines[index]);
            if (initiative.Success)
            {
                int end = index + 1;
                while (end < prdLines.Length && !prdLines[end].StartsWith("#### FR-", StringComparison.Ordinal) && !prdLines[end].StartsWith("## 7.", StringComparison.Ordinal))
                {
                    end++;
                }

                result[initiative.Groups[1].Value] = ComputeTextSha256(Normalize(string.Join('\n', prdLines[index..end]).Trim()));
            }

            Match feature = featurePattern.Match(prdLines[index]);
            if (feature.Success)
            {
                result[feature.Groups[1].Value] = ComputeTextSha256(Normalize(feature.Groups["text"].Value));
            }
        }

        Regex uxDecisionPattern = new("^\\| (UX-DR[0-9]+) \\| (?<section>[^|]+) \\| (?<summary>[^|]+) \\|", RegexOptions.CultureInvariant);
        foreach (string line in FrozenLines(UxMapPath))
        {
            Match match = uxDecisionPattern.Match(line);
            if (match.Success)
            {
                result[match.Groups[1].Value] = ComputeTextSha256(Normalize($"{match.Groups["section"].Value.Trim()}: {match.Groups["summary"].Value.Trim()}"));
            }
        }

        string[] uxLines = FrozenLines(UxSpecificationPath);
        foreach (string section in UxAcceptanceSections)
        {
            int heading = Array.FindIndex(uxLines, line => line == $"### {section}");
            heading.ShouldBeGreaterThanOrEqualTo(0);
            int ordinal = 0;
            for (int index = heading + 1; index < uxLines.Length && !uxLines[index].StartsWith("### ", StringComparison.Ordinal); index++)
            {
                if (!uxLines[index].StartsWith("- ", StringComparison.Ordinal))
                {
                    continue;
                }

                ordinal++;
                string hash = ComputeTextSha256(Normalize(uxLines[index][2..].Trim()));
                result[$"UX-AC-{Slug(section)}-{ordinal:00}-{hash[..12]}"] = hash;
            }
        }

        return result;
    }

    private static string RenderMarkdown(JsonElement manifest, string jsonSha256)
    {
        string manifestVersion = manifest.GetProperty("manifestVersion").GetString()!;
        manifestVersion.ShouldBe("3.0.0-rc.2");
        string status = manifest.GetProperty("status").GetString()!;
        status.ShouldNotBeNullOrWhiteSpace();
        string approvalState = manifest.GetProperty("approval").GetProperty("state").GetString()!;
        approvalState.ShouldNotBeNullOrWhiteSpace();
        string predecessorVersion = manifest.GetProperty("lineage").GetProperty("predecessorVersion").GetString()!;
        predecessorVersion.ShouldNotBeNullOrWhiteSpace();
        string candidateDigest = manifest.GetProperty("sourceBinding").GetProperty("ownerReviewOverlay").GetProperty("candidateDigest").GetString()!;
        ReviewEvidence.IsLowercaseSha256(candidateDigest).ShouldBeTrue("candidateDigest must be a 64-character lowercase SHA-256 hex digest.");

        JsonElement denominator = manifest.GetProperty("testDenominator");
        JsonElement current = denominator.GetProperty("currentCandidate");
        int testCount = current.GetProperty("testCount").GetInt32();
        int passed = current.GetProperty("passed").GetInt32();
        int failed = current.GetProperty("failed").GetInt32();
        int skipped = current.GetProperty("skipped").GetInt32();
        int notRun = current.GetProperty("notRun").GetInt32();
        (passed + failed + skipped + notRun).ShouldBe(testCount);
        current.GetProperty("testIds").GetArrayLength().ShouldBe(testCount);

        int v1FloorCount = denominator.GetProperty("originalV1Floor").GetProperty("testCount").GetInt32();
        int approvedCumulativeCount = denominator.GetProperty("laterApprovedAdditions").GetProperty("approvedCumulativeCount").GetInt32();
        int pendingAdditionCount = current.GetProperty("pendingAdditionCount").GetInt32();
        current.GetProperty("pendingAdditionIds").GetArrayLength().ShouldBe(pendingAdditionCount);
        int categoryMappingCount = manifest.GetProperty("categoryMappings").GetArrayLength();
        string categoryMappingText = categoryMappingCount == 7 ? "seven" : categoryMappingCount.ToString(System.Globalization.CultureInfo.InvariantCulture);
        int obligationCount = manifest.GetProperty("obligations").GetArrayLength();
        int governedDispositionCount = manifest.GetProperty("governedDispositions").GetArrayLength();

        JsonElement gates = manifest.GetProperty("gateStates");
        string fr20 = gates.GetProperty("FR-20").GetProperty("state").GetString()!;
        string smC1 = gates.GetProperty("SM-C1").GetProperty("state").GetString()!;
        string smC2 = gates.GetProperty("SM-C2").GetProperty("state").GetString()!;
        string oq1 = gates.GetProperty("OQ-1").GetProperty("state").GetString()!;
        string hold = gates.GetProperty("implementationHold").GetProperty("state").GetString()!;

        return "# Preservation Traceability Manifest v3 — Remediated Successor\n\n"
            + $"- Version: `{manifestVersion}`\n"
            + $"- Status: `{status}`\n"
            + $"- Source candidate: `{CandidateDigestAlgorithm}:{candidateDigest}`\n"
            + $"- Canonical JSON SHA-256: `{jsonSha256}`\n"
            + $"- Predecessor: approved immutable `{predecessorVersion}`\n"
            + $"- Successor approval: `{approvalState}`\n\n"
            + $"The successor retains exactly {testCount} fully qualified test IDs, the {v1FloorCount}-test v1 floor, the {approvedCumulativeCount}-test approved cumulative floor, "
            + $"{pendingAdditionCount} pending additions, {categoryMappingText} category mappings, {obligationCount} obligation identities, and {governedDispositionCount} governed dispositions. The bound Conformance run is {passed}/{testCount} with {failed} failed, {skipped} skipped, and {notRun} not-run tests.\n\n"
            + $"Gate state remains fail-closed: FR-20 `{fr20}`, SM-C1 `{smC1}`, SM-C2 `{smC2}`, OQ-1 `{oq1}`, implementation hold `{hold}`. Green validation is not approval and does not activate legacy requirements, grants, release authority, waiver, signature, or ownership.\n";
    }

    private static bool IsRequirementOrUx(string? kind)
        => kind is "initiative-fr" or "feature-fr" or "feature-nfr" or "ux-decision" or "ux-acceptance";

    private static string[] FrozenLines(string path)
    {
        ReviewEvidence.AssertPathAbsent(RepositoryRoot(), path);
        return new UTF8Encoding(false, true).GetString(ReviewEvidence.Blob(path)).ReplaceLineEndings("\n").Split('\n');
    }

    private static string Normalize(string value)
        => Regex.Replace(value.ReplaceLineEndings("\n").Trim(), "\\s+", " ");

    private static string Slug(string value)
        => Regex.Replace(value.ToLowerInvariant(), "[^a-z0-9]+", "-").Trim('-');

    private static JsonDocument LoadJson(string repositoryPath)
    {
        return JsonDocument.Parse(RepositoryLocator.ReadAllBytes(FullPath(repositoryPath)));
    }
    private static string FullPath(string repositoryPath)
        => Path.GetFullPath(Path.Combine(RepositoryRoot(), repositoryPath));

    private static string RepositoryRoot()
        => RepositoryLocator.FindRepositoryRoot();

    private static string ComputeFileSha256(string path)
        => EvidenceManifest.HashFile(path);
    private static string ComputeTextSha256(string value)
        => EvidenceManifest.HashText(value);
}
