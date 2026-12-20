// <copyright file="PreservationTraceabilityManifestValidationTest.cs" company="ITANEO">
// Copyright (c) ITANEO. All rights reserved.
// Licensed under the MIT License.
// </copyright>

using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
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
    private const string Rc2PublicationCommit = "5ad5d3c0fb57c6ce5f5bbd4567ae9b5a5397e60d";
    private const string Rc2LogProvenanceCommit = "df482b4e652907e100f763615a8a8c4370565066";
    private const string SourceInputMode = "100644";
    private const string XmlResultsPath = "_bmad-output/implementation-artifacts/preservation-traceability-v3-rc2/conformance-remediated.xml";
    private const string RunReceiptPath = "_bmad-output/implementation-artifacts/preservation-traceability-v3-rc2/conformance-run-receipt.json";
    private const string SemanticResultsPath = "_bmad-output/implementation-artifacts/preservation-traceability-v3-rc2/conformance-semantic-results.json";
    private const string BuildLogPath = "_bmad-output/implementation-artifacts/preservation-traceability-v3-rc2/conformance-build-remediated.log";
    private const string BuildReceiptPath = "_bmad-output/implementation-artifacts/preservation-traceability-v3-rc2/candidate-build-receipt.json";
    private const string ToolchainPath = "_bmad-output/implementation-artifacts/preservation-traceability-v3-rc2/candidate-dotnet-info.txt";
    private const string RestoreReceiptPath = "_bmad-output/implementation-artifacts/preservation-traceability-v3-rc2/candidate-restore-receipt.json";
    private const string DependencyInventoryPath = "_bmad-output/implementation-artifacts/preservation-traceability-v3-rc2/candidate-restore-dependency-inventory.json";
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

    /// <summary>Mutating identities, hashes, dispositions, build/run receipts or candidate bindings produced specific rejection codes.</summary>
    [Fact]
    public void FaultInjectedCandidatesShouldFailWithStableDiagnostics()
    {
        JsonObject canonical = JsonNode.Parse(RepositoryLocator.ReadAllText(FullPath(ManifestPath)))!.AsObject();
        Dictionary<string, (bool IsRegular, string Sha256)> rc2BlobCache = new(StringComparer.Ordinal);
        ValidateCandidate(canonical, rc2BlobCache).ShouldBeEmpty("Canonical rc.2 manifest must pass validation before fault injection.");
        AssertMutation(canonical, rc2BlobCache, candidate => candidate["obligations"]!.AsArray().RemoveAt(0), "MISSING_IDENTITY");
        AssertMutation(canonical, rc2BlobCache, candidate => candidate["obligations"]!.AsArray().Add(candidate["obligations"]![0]!.DeepClone()), "DUPLICATE_IDENTITY");
        AssertMutation(canonical, rc2BlobCache, candidate => candidate["sourceBinding"]!["ownerReviewOverlay"]!["bindings"]![0]!["sha256"] = new string('0', 64), "SOURCE_HASH_MISMATCH");
        AssertMutation(canonical, rc2BlobCache, candidate => candidate["sourceBinding"]!["ownerReviewOverlay"]!["bindings"]![0]!["mode"] = "100755", "SOURCE_MODE_MISMATCH");
        AssertMutation(canonical, rc2BlobCache, candidate => candidate["sourceBinding"]!["ownerReviewOverlay"]!["bindings"]![0]!["path"] = "../outside-repository", "UNSAFE_REPOSITORY_PATH");
        AssertMutation(canonical, rc2BlobCache, candidate => candidate["lineage"]!["predecessor"]!["sha256"] = new string('0', 64), "RC1_LINEAGE_MISMATCH");
        AssertMutation(canonical, rc2BlobCache, candidate => candidate["obligations"]!.AsArray().First(row => row!["kind"]!.GetValue<string>() == "feature-fr")!["releaseActivationState"] = "active-initiative-scope", "LEGACY_ACTIVATION");
        AssertMutation(canonical, rc2BlobCache, candidate => candidate["gateStates"]!["SM-C2"]!["state"] = "PASSED", "GATE_STATE_RELAXED");
        AssertMutation(canonical, rc2BlobCache, candidate => candidate["testDenominator"]!["currentCandidate"]!["testIds"]!.AsArray().RemoveAt(0), "TEST_IDENTITY_DRIFT");
        AssertMutation(canonical, rc2BlobCache, candidate => candidate["obligations"]!.AsArray().First(row => row!["controlOwner"] is not null)!["controlOwner"] = "mutated-owner", "OBLIGATION_OWNER_DRIFT");
        AssertMutation(canonical, rc2BlobCache, candidate => candidate["obligations"]!.AsArray().First(row => row!["tier"] is not null)!["tier"] = "mutated-tier", "OBLIGATION_TIER_DRIFT");
        AssertMutation(canonical, rc2BlobCache, candidate => candidate["obligations"]!.AsArray().First(row => row!["closure"]!["dispositionId"] is not null)!["closure"]!["dispositionId"] = "DISP-MUTATED", "CLOSURE_TARGET_DRIFT");
        AssertMutation(canonical, rc2BlobCache, candidate => candidate["governedDispositions"]![0]!["obligationId"] = "FR-MUTATED", "DISPOSITION_LINKAGE_DRIFT");
        AssertMutation(canonical, rc2BlobCache, candidate => candidate["categoryMappings"]![0]!["requirementIds"]![0] = "FR-MUTATED", "CATEGORY_REMAP");
        AssertMutation(
            canonical,
            rc2BlobCache,
            candidate =>
            {
                JsonObject command = candidate["commandBindings"]![5]!.AsObject();
                command["result"] = "pass";
                command["summary"]!["passed"] = 0;
                command["summary"]!["failed"] = 0;
                command["summary"]!["skipped"] = 0;
                command["summary"]!["notRun"] = 473;
                command["summary"]!["invented"] = true;
            },
            "COMMAND_SUMMARY_INVALID");

        JsonObject receipt = JsonNode.Parse(ReviewEvidence.Blob(RunReceiptPath, Rc2PublicationCommit))!.AsObject();
        using JsonDocument manifestDoc = LoadJson(ManifestPath);
        using JsonDocument semanticDoc = JsonDocument.Parse(ReviewEvidence.Blob(SemanticResultsPath, Rc2PublicationCommit));
        using JsonDocument restoreDoc = JsonDocument.Parse(ReviewEvidence.Blob(RestoreReceiptPath, Rc2PublicationCommit));
        string candidateDigest = manifestDoc.RootElement.GetProperty("sourceBinding").GetProperty("ownerReviewOverlay").GetProperty("candidateDigest").GetString()!;
        using (JsonDocument cleanReceipt = JsonDocument.Parse(receipt.ToJsonString()))
        {
            ValidateRunReceipt(cleanReceipt.RootElement, candidateDigest, semanticDoc.RootElement, historical: true)
                .ShouldBeEmpty("Canonical rc.2 run receipt must pass validation before fault injection.");
        }

        AssertReceiptMutation(receipt, candidateDigest, semanticDoc.RootElement, candidate => candidate["candidateDigest"] = new string('0', 64), "RUN_RECEIPT_CANDIDATE_MISMATCH");
        AssertReceiptMutation(receipt, candidateDigest, semanticDoc.RootElement, candidate => candidate["preRunManifest"]!["sha256"] = "invalid", "RUN_RECEIPT_MANIFEST_MISMATCH");
        AssertReceiptMutation(receipt, candidateDigest, semanticDoc.RootElement, candidate => candidate["assembly"]!["sourceRevisionId"] = new string('0', 64), "RUN_RECEIPT_ASSEMBLY_MISMATCH");
        AssertReceiptMutation(receipt, candidateDigest, semanticDoc.RootElement, candidate => candidate["runner"]!["command"]![0] = "mutated-dotnet", "RUN_RECEIPT_RUNNER_MISMATCH");
        AssertReceiptMutation(
            receipt,
            candidateDigest,
            semanticDoc.RootElement,
            candidate => candidate["runner"]!["exitCode"] = candidate["runner"]!["exitCode"]!.GetValue<int>() == 0 ? 1 : 0,
            "RUN_RECEIPT_RUNNER_MISMATCH");
        AssertReceiptMutation(
            receipt,
            candidateDigest,
            semanticDoc.RootElement,
            candidate => candidate["runner"]!["result"] = candidate["runner"]!["result"]!.GetValue<string>() == "pass" ? "fail" : "pass",
            "RUN_RECEIPT_RUNNER_MISMATCH");
        AssertReceiptMutation(
            receipt,
            candidateDigest,
            semanticDoc.RootElement,
            candidate => candidate["testResults"]![0]!["result"] = candidate["testResults"]![0]!["result"]!.GetValue<string>() == "Pass" ? "Fail" : "Pass",
            "RUN_RECEIPT_COUNTER_MISMATCH");
        AssertReceiptMutation(
            receipt,
            candidateDigest,
            semanticDoc.RootElement,
            candidate => candidate["summary"]!["passed"] = candidate["summary"]!["passed"]!.GetValue<int>() + 1,
            "RUN_RECEIPT_COUNTER_MISMATCH");
        AssertReceiptMutation(receipt, candidateDigest, semanticDoc.RootElement, candidate => candidate["xml"]!["sha256"] = new string('0', 64), "RUN_RECEIPT_XML_MISMATCH");
        AssertReceiptMutation(receipt, candidateDigest, semanticDoc.RootElement, candidate => candidate["assembly"]!["sha256"] = new string('0', 64), "RUN_RECEIPT_ASSEMBLY_MISMATCH");

        JsonObject buildReceipt = JsonNode.Parse(ReviewEvidence.Blob(BuildReceiptPath, Rc2PublicationCommit))!.AsObject();
        using (JsonDocument cleanBuild = JsonDocument.Parse(buildReceipt.ToJsonString()))
        {
            ValidateBuildReceipt(cleanBuild.RootElement, candidateDigest, restoreDoc.RootElement, semanticDoc.RootElement.GetProperty("assembly"), historical: true)
                .ShouldBeEmpty("Canonical rc.2 build receipt must pass validation before fault injection.");
        }

        AssertBuildReceiptMutation(buildReceipt, candidateDigest, restoreDoc.RootElement, semanticDoc.RootElement.GetProperty("assembly"), candidate => candidate["candidateDigest"] = new string('0', 64), "BUILD_RECEIPT_CANDIDATE_MISMATCH");
        AssertBuildReceiptMutation(buildReceipt, candidateDigest, restoreDoc.RootElement, semanticDoc.RootElement.GetProperty("assembly"), candidate => candidate["sequence"]![0] = "executed-exact-build-command", "BUILD_RECEIPT_ORDER_MISMATCH");
        AssertBuildReceiptMutation(buildReceipt, candidateDigest, restoreDoc.RootElement, semanticDoc.RootElement.GetProperty("assembly"), candidate => candidate["preBuild"]!["restoreReceipt"]!["sha256"] = new string('0', 64), "BUILD_RECEIPT_PREBUILD_MISMATCH");
        AssertBuildReceiptMutation(buildReceipt, candidateDigest, restoreDoc.RootElement, semanticDoc.RootElement.GetProperty("assembly"), candidate => candidate["preBuild"]!["toolchainCapture"]!["sha256"] = new string('0', 64), "BUILD_RECEIPT_PREBUILD_MISMATCH");
        AssertBuildReceiptMutation(buildReceipt, candidateDigest, restoreDoc.RootElement, semanticDoc.RootElement.GetProperty("assembly"), candidate => candidate["build"]!["command"]![0] = "mutated-dotnet", "BUILD_RECEIPT_COMMAND_MISMATCH");
        AssertBuildReceiptMutation(buildReceipt, candidateDigest, restoreDoc.RootElement, semanticDoc.RootElement.GetProperty("assembly"), candidate => candidate["build"]!["exitCode"] = 1, "BUILD_RECEIPT_RESULT_MISMATCH");
        AssertBuildReceiptMutation(buildReceipt, candidateDigest, restoreDoc.RootElement, semanticDoc.RootElement.GetProperty("assembly"), candidate => candidate["build"]!["log"]!["sha256"] = new string('0', 64), "BUILD_RECEIPT_LOG_MISMATCH");
        AssertBuildReceiptMutation(buildReceipt, candidateDigest, restoreDoc.RootElement, semanticDoc.RootElement.GetProperty("assembly"), candidate => candidate["assembly"]!["sha256"] = new string('0', 64), "BUILD_RECEIPT_ASSEMBLY_MISMATCH");

        string currentCandidate = GitText("rev-parse", "--verify", "HEAD^{commit}");
        ValidateCurrentCandidateIdentity($"1.0.0+{currentCandidate}", currentCandidate, v24IsAncestor: true).ShouldBeEmpty();
        ValidateCurrentCandidateIdentity("1.0.0", currentCandidate, v24IsAncestor: true)
            .ShouldContain("CURRENT_CANDIDATE_REVISION_COUNT_MISMATCH");
        ValidateCurrentCandidateIdentity($"1.0.0+{new string('0', 40)}", currentCandidate, v24IsAncestor: true)
            .ShouldContain("CURRENT_CANDIDATE_IDENTITY_MISMATCH");
        ValidateCurrentCandidateIdentity($"1.0.0+{currentCandidate}", currentCandidate, v24IsAncestor: false)
            .ShouldContain("CURRENT_CANDIDATE_V24_ANCESTRY_MISSING");
        ValidateRealFilesystemFaults();
    }

    private static void AssertMutation(
        JsonObject canonical,
        Dictionary<string, (bool IsRegular, string Sha256)> rc2BlobCache,
        Action<JsonObject> mutate,
        string diagnostic)
    {
        JsonObject candidate = canonical.DeepClone().AsObject();
        mutate(candidate);
        ValidateCandidate(candidate, rc2BlobCache).ShouldContain(diagnostic);
    }

    private static void AssertReceiptMutation(
        JsonObject canonical,
        string candidateDigest,
        JsonElement semantic,
        Action<JsonObject> mutate,
        string diagnostic)
    {
        JsonObject candidate = canonical.DeepClone().AsObject();
        mutate(candidate);
        using JsonDocument candidateDocument = JsonDocument.Parse(candidate.ToJsonString());
        ValidateRunReceipt(candidateDocument.RootElement, candidateDigest, semantic, historical: true).ShouldContain(diagnostic);
    }

    private static void AssertBuildReceiptMutation(
        JsonObject canonical,
        string candidateDigest,
        JsonElement restore,
        JsonElement semanticAssembly,
        Action<JsonObject> mutate,
        string diagnostic)
    {
        JsonObject candidate = canonical.DeepClone().AsObject();
        mutate(candidate);
        using JsonDocument candidateDocument = JsonDocument.Parse(candidate.ToJsonString());
        ValidateBuildReceipt(candidateDocument.RootElement, candidateDigest, restore, semanticAssembly, historical: true)
            .ShouldContain(diagnostic);
    }

    private static HashSet<string> ValidateCandidate(
        JsonObject candidate,
        Dictionary<string, (bool IsRegular, string Sha256)> rc2BlobCache)
    {
        var diagnostics = new HashSet<string>(StringComparer.Ordinal);
        using JsonDocument canonicalDocument = LoadJson(ManifestPath);
        JsonElement canonical = canonicalDocument.RootElement;
        using JsonDocument rc1Document = LoadJson(Rc1Path);
        JsonElement rc1 = rc1Document.RootElement;
        JsonArray obligations = candidate["obligations"]!.AsArray();
        string[] ids = obligations.Select(row => row!["id"]!.GetValue<string>()).ToArray();
        if (ids.Length != 969)
        {
            diagnostics.Add("MISSING_IDENTITY");
        }

        if (ids.Distinct(StringComparer.Ordinal).Count() != ids.Length)
        {
            diagnostics.Add("DUPLICATE_IDENTITY");
        }

        foreach (JsonNode? binding in candidate["sourceBinding"]!["ownerReviewOverlay"]!["bindings"]!.AsArray())
        {
            string path = binding!["path"]!.GetValue<string>();
            if (!IsSafeRelativeRepositoryPath(path))
            {
                diagnostics.Add("UNSAFE_REPOSITORY_PATH");
                continue;
            }

            if (!rc2BlobCache.TryGetValue(path, out (bool IsRegular, string Sha256) blobInfo))
            {
                bool isRegular = IsRegularBlobAtRevision(path, Rc2PublicationCommit);
                blobInfo = isRegular
                    ? (true, EvidenceManifest.HashBytes(ReviewEvidence.Blob(path, Rc2PublicationCommit)))
                    : (false, string.Empty);
                rc2BlobCache[path] = blobInfo;
            }

            if (!blobInfo.IsRegular)
            {
                diagnostics.Add("UNSAFE_REPOSITORY_PATH");
                continue;
            }

            if (blobInfo.Sha256 != binding["sha256"]!.GetValue<string>())
            {
                diagnostics.Add("SOURCE_HASH_MISMATCH");
            }

            string declaredMode = binding["mode"]?.GetValue<string>() ?? "<absent>";
            if (declaredMode != SourceInputMode)
            {
                diagnostics.Add("SOURCE_MODE_MISMATCH");
            }
        }

        if (candidate["lineage"]!["predecessor"]!["sha256"]!.GetValue<string>() != Rc1Sha256)
        {
            diagnostics.Add("RC1_LINEAGE_MISMATCH");
        }

        if (obligations.Any(row => row!["kind"]!.GetValue<string>() is "feature-fr" or "feature-nfr" or "ux-decision" or "ux-acceptance"
            && row["releaseActivationState"]!.GetValue<string>() != "pending-not-inferred"))
        {
            diagnostics.Add("LEGACY_ACTIVATION");
        }

        foreach ((string gate, string state) in new[] { ("FR-20", "PENDING"), ("SM-C1", "PENDING"), ("SM-C2", "FAILED"), ("OQ-1", "BLOCKED"), ("implementationHold", "ACTIVE") })
        {
            if (candidate["gateStates"]![gate]!["state"]!.GetValue<string>() != state)
            {
                diagnostics.Add("GATE_STATE_RELAXED");
            }
        }

        if (candidate["testDenominator"]!["currentCandidate"]!["testIds"]!.AsArray().ToJsonString()
            != JsonNode.Parse(canonical.GetProperty("testDenominator").GetProperty("currentCandidate").GetProperty("testIds").GetRawText())!.ToJsonString())
        {
            diagnostics.Add("TEST_IDENTITY_DRIFT");
        }

        Dictionary<string, JsonNode> rc1Obligations = rc1.GetProperty("obligations").EnumerateArray()
            .ToDictionary(row => row.GetProperty("id").GetString()!, row => JsonNode.Parse(row.GetRawText())!, StringComparer.Ordinal);
        foreach (JsonNode? obligation in obligations)
        {
            if (obligation is null || !rc1Obligations.TryGetValue(obligation["id"]!.GetValue<string>(), out JsonNode? expected))
            {
                continue;
            }

            if (NodeText(obligation["controlOwner"]) != NodeText(expected["controlOwner"]))
            {
                diagnostics.Add("OBLIGATION_OWNER_DRIFT");
            }

            if (NodeText(obligation["tier"]) != NodeText(expected["tier"]))
            {
                diagnostics.Add("OBLIGATION_TIER_DRIFT");
            }

            if (CanonicalClosureProjection(obligation["closure"]) != CanonicalClosureProjection(expected["closure"]))
            {
                diagnostics.Add("CLOSURE_TARGET_DRIFT");
            }
        }

        Dictionary<string, string> rc1DispositionLinks = rc1.GetProperty("governedDispositions").EnumerateArray()
            .ToDictionary(row => row.GetProperty("dispositionId").GetString()!, row => row.GetProperty("obligationId").GetString()!, StringComparer.Ordinal);
        if (candidate["governedDispositions"]!.AsArray().Any(row => row is null
            || !rc1DispositionLinks.TryGetValue(row["dispositionId"]!.GetValue<string>(), out string? obligationId)
            || obligationId != row["obligationId"]!.GetValue<string>()))
        {
            diagnostics.Add("DISPOSITION_LINKAGE_DRIFT");
        }

        Dictionary<string, string> rc1Mappings = rc1.GetProperty("categoryMappings").EnumerateArray()
            .ToDictionary(row => row.GetProperty("category").GetString()!, row => JsonNode.Parse(row.GetRawText())!.ToJsonString(), StringComparer.Ordinal);
        if (candidate["categoryMappings"]!.AsArray().Any(row => row is null
            || !rc1Mappings.TryGetValue(row["category"]!.GetValue<string>(), out string? expected)
            || expected != row.ToJsonString()))
        {
            diagnostics.Add("CATEGORY_REMAP");
        }

        HashSet<string> allowedSummaryProperties =
        [
            "total", "passed", "failed", "skipped", "notRun", "testFramework", "runtime", "targetFramework", "startedAtUtc", "finishedAtUtc",
        ];
        foreach (JsonNode? commandNode in candidate["commandBindings"]!.AsArray())
        {
            JsonObject command = commandNode!.AsObject();
            if (command["summary"] is not JsonObject summary)
            {
                continue;
            }

            bool exactProperties = summary.Select(pair => pair.Key).ToHashSet(StringComparer.Ordinal).IsSubsetOf(allowedSummaryProperties)
                && new[] { "total", "passed", "failed", "skipped", "notRun", "testFramework", "runtime", "targetFramework" }
                    .All(summary.ContainsKey);
            int total = summary["total"]?.GetValue<int>() ?? -1;
            int passed = summary["passed"]?.GetValue<int>() ?? -1;
            int failed = summary["failed"]?.GetValue<int>() ?? -1;
            int skipped = summary["skipped"]?.GetValue<int>() ?? -1;
            int notRun = summary["notRun"]?.GetValue<int>() ?? -1;
            bool green = passed == total && failed == 0 && skipped == 0 && notRun == 0;
            if (!exactProperties || total != passed + failed + skipped + notRun || (command["result"]!.GetValue<string>() == "pass") != green)
            {
                diagnostics.Add("COMMAND_SUMMARY_INVALID");
            }
        }

        return diagnostics;
    }

    private static HashSet<string> ValidateRunReceipt(JsonElement receipt, string candidateDigest, JsonElement semantic, bool historical)
    {
        var diagnostics = new HashSet<string>(StringComparer.Ordinal);
        if (receipt.GetProperty("schemaVersion").GetString() != "1.0.0"
            || receipt.GetProperty("candidateDigestAlgorithm").GetString() != CandidateDigestAlgorithm
            || receipt.GetProperty("candidateDigest").GetString() != candidateDigest)
        {
            diagnostics.Add("RUN_RECEIPT_CANDIDATE_MISMATCH");
        }

        JsonElement preRunManifest = receipt.GetProperty("preRunManifest");
        if (preRunManifest.GetProperty("path").GetString() != ManifestPath
            || preRunManifest.GetProperty("role").GetString() != "pre-run-final-manifest"
            || !Regex.IsMatch(preRunManifest.GetProperty("sha256").GetString() ?? string.Empty, "^[0-9a-f]{64}$", RegexOptions.CultureInvariant)
            || preRunManifest.GetProperty("bytes").GetInt64() <= 0)
        {
            diagnostics.Add("RUN_RECEIPT_MANIFEST_MISMATCH");
        }

        JsonElement receiptAssembly = receipt.GetProperty("assembly");
        string assemblyPath = receiptAssembly.GetProperty("path").GetString()!;
        bool receiptAssemblyMatches = assemblyPath == semantic.GetProperty("assembly").GetProperty("path").GetString()
            && Regex.IsMatch(receiptAssembly.GetProperty("sha256").GetString() ?? string.Empty, "^[0-9a-f]{64}$", RegexOptions.CultureInvariant)
            && receiptAssembly.GetProperty("bytes").GetInt64() > 0
            && receiptAssembly.GetProperty("sourceRevisionId").GetString() == candidateDigest
            && JsonNode.Parse(receiptAssembly.GetRawText())!.ToJsonString()
                == JsonNode.Parse(semantic.GetProperty("assembly").GetRawText())!.ToJsonString();
        if (!historical)
        {
            receiptAssemblyMatches = receiptAssemblyMatches
                && TryValidateRepositoryRegularFile(assemblyPath, out _)
                && ComputeFileSha256(FullPath(assemblyPath)) == receiptAssembly.GetProperty("sha256").GetString()
                && new FileInfo(FullPath(assemblyPath)).Length == receiptAssembly.GetProperty("bytes").GetInt64();
        }

        if (!receiptAssemblyMatches)
        {
            diagnostics.Add("RUN_RECEIPT_ASSEMBLY_MISMATCH");
        }

        JsonElement xml = receipt.GetProperty("xml");
        string xmlPath = xml.GetProperty("path").GetString()!;
        byte[] historicalXml = historical ? ReviewEvidence.Blob(XmlResultsPath, Rc2PublicationCommit) : [];
        bool xmlMatches = historical
            ? IsRegularBlobAtRevision(XmlResultsPath, Rc2PublicationCommit)
                && EvidenceManifest.HashBytes(historicalXml) == xml.GetProperty("sha256").GetString()
                && historicalXml.LongLength == xml.GetProperty("bytes").GetInt64()
            : xmlPath == XmlResultsPath
                && TryValidateRepositoryRegularFile(xmlPath, out _)
                && ComputeFileSha256(FullPath(xmlPath)) == xml.GetProperty("sha256").GetString()
                && new FileInfo(FullPath(xmlPath)).Length == xml.GetProperty("bytes").GetInt64();
        if (xmlPath != XmlResultsPath || !xmlMatches)
        {
            diagnostics.Add("RUN_RECEIPT_XML_MISMATCH");
        }

        JsonElement[] rows = receipt.GetProperty("testResults").EnumerateArray().ToArray();
        var counts = new Dictionary<string, int>(StringComparer.Ordinal)
        {
            ["Pass"] = 0,
            ["Fail"] = 0,
            ["Skip"] = 0,
            ["Not Run"] = 0,
            ["NotRun"] = 0,
        };
        foreach (JsonElement row in rows)
        {
            string result = row.GetProperty("result").GetString()!;
            if (!counts.TryGetValue(result, out int count))
            {
                diagnostics.Add("RUN_RECEIPT_COUNTER_MISMATCH");
                continue;
            }

            counts[result] = count + 1;
        }

        JsonElement summary = receipt.GetProperty("summary");
        if (summary.GetProperty("total").GetInt32() != rows.Length
            || summary.GetProperty("passed").GetInt32() != counts["Pass"]
            || summary.GetProperty("failed").GetInt32() != counts["Fail"]
            || summary.GetProperty("skipped").GetInt32() != counts["Skip"]
            || summary.GetProperty("notRun").GetInt32() != counts["Not Run"] + counts["NotRun"]
            || JsonNode.Parse(summary.GetRawText())!.ToJsonString() != JsonNode.Parse(semantic.GetProperty("summary").GetRawText())!.ToJsonString()
            || JsonNode.Parse(receipt.GetProperty("testResults").GetRawText())!.ToJsonString()
                != JsonNode.Parse(semantic.GetProperty("testResults").GetRawText())!.ToJsonString())
        {
            diagnostics.Add("RUN_RECEIPT_COUNTER_MISMATCH");
        }

        JsonElement runner = receipt.GetProperty("runner");
        string expectedXmlArg = historical
            ? $"/tmp/hexalith-conversations-rc2-{candidateDigest}.xml"
            : Path.Combine(Path.GetTempPath(), $"hexalith-conversations-rc2-{candidateDigest}.xml");
        string[] expectedCommand =
        [
            "dotnet",
            "exec",
            "tests/Hexalith.Conversations.Conformance.Tests/bin/Release/net10.0/Hexalith.Conversations.Conformance.Tests.dll",
            "-result-xml",
            expectedXmlArg,
        ];
        bool green = runner.GetProperty("exitCode").GetInt32() == 0
            && summary.GetProperty("failed").GetInt32() == 0
            && summary.GetProperty("skipped").GetInt32() == 0
            && summary.GetProperty("notRun").GetInt32() == 0;
        if (!runner.GetProperty("command").EnumerateArray().Select(row => row.GetString()!).SequenceEqual(expectedCommand)
            || runner.GetProperty("result").GetString() != (green ? "pass" : "fail")
            || ((runner.GetProperty("exitCode").GetInt32() == 0) == (summary.GetProperty("failed").GetInt32() > 0)))
        {
            diagnostics.Add("RUN_RECEIPT_RUNNER_MISMATCH");
        }

        return diagnostics;
    }

    private static HashSet<string> ValidateBuildReceipt(
        JsonElement receipt,
        string candidateDigest,
        JsonElement restoreReceipt,
        JsonElement semanticAssembly,
        bool historical)
    {
        var diagnostics = new HashSet<string>(StringComparer.Ordinal);
        if (receipt.GetProperty("schemaVersion").GetString() != "1.0.0"
            || receipt.GetProperty("candidateDigestAlgorithm").GetString() != CandidateDigestAlgorithm
            || receipt.GetProperty("candidateDigest").GetString() != candidateDigest)
        {
            diagnostics.Add("BUILD_RECEIPT_CANDIDATE_MISMATCH");
        }

        string[] expectedSequence =
        [
            "validated-restore-evidence",
            "executed-exact-build-command",
            "validated-post-build-assembly",
        ];
        if (!receipt.GetProperty("sequence").EnumerateArray().Select(row => row.GetString()!).SequenceEqual(expectedSequence))
        {
            diagnostics.Add("BUILD_RECEIPT_ORDER_MISMATCH");
        }

        JsonElement preBuild = receipt.GetProperty("preBuild");
        JsonElement restore = restoreReceipt.GetProperty("restore");
        bool preBuildMatches = BindingMatchesAtRevision(preBuild.GetProperty("restoreReceipt"), RestoreReceiptPath, "pre-build-candidate-restore-receipt", Rc2PublicationCommit)
            && BindingMatchesAtRevision(preBuild.GetProperty("toolchainCapture"), ToolchainPath, "pre-build-candidate-toolchain-capture", Rc2PublicationCommit)
            && BindingMatchesAtRevision(preBuild.GetProperty("dependencyInventory"), DependencyInventoryPath, "pre-build-candidate-restore-dependency-inventory", Rc2PublicationCommit)
            && JsonNode.Parse(preBuild.GetProperty("restoreCommand").GetRawText())!.ToJsonString()
                == JsonNode.Parse(restore.GetProperty("command").GetRawText())!.ToJsonString()
            && preBuild.GetProperty("restoreExitCode").GetInt32() == 0
            && preBuild.GetProperty("restoreResult").GetString() == "pass";
        if (!preBuildMatches)
        {
            diagnostics.Add("BUILD_RECEIPT_PREBUILD_MISMATCH");
        }

        string[] expectedCommand =
        [
            "dotnet",
            "build",
            "tests/Hexalith.Conversations.Conformance.Tests/Hexalith.Conversations.Conformance.Tests.csproj",
            "-c",
            "Release",
            "-t:Rebuild",
            "--no-restore",
            "-m:1",
            "-p:NuGetAudit=false",
            "-p:MinVerVersionOverride=1.0.0",
            $"-p:SourceRevisionId={candidateDigest}",
        ];
        JsonElement build = receipt.GetProperty("build");
        if (!build.GetProperty("command").EnumerateArray().Select(row => row.GetString()!).SequenceEqual(expectedCommand))
        {
            diagnostics.Add("BUILD_RECEIPT_COMMAND_MISMATCH");
        }

        (string Result, int Warnings, int Errors) parsed = ParseBuildLogText(
            Encoding.UTF8.GetString(ReviewEvidence.Blob(BuildLogPath, Rc2LogProvenanceCommit)));
        if (build.GetProperty("exitCode").GetInt32() != 0
            || build.GetProperty("result").GetString() != "pass"
            || parsed.Result != "pass"
            || build.GetProperty("warnings").GetInt32() != parsed.Warnings
            || build.GetProperty("errors").GetInt32() != parsed.Errors)
        {
            diagnostics.Add("BUILD_RECEIPT_RESULT_MISMATCH");
        }

        if (!BindingMatchesAtRevision(build.GetProperty("log"), BuildLogPath, "candidate-build-log", Rc2LogProvenanceCommit))
        {
            diagnostics.Add("BUILD_RECEIPT_LOG_MISMATCH");
        }

        JsonElement assembly = receipt.GetProperty("assembly");
        string assemblyPath = assembly.GetProperty("path").GetString()!;
        bool assemblyIdentityMatches = Regex.IsMatch(assembly.GetProperty("sha256").GetString() ?? string.Empty, "^[0-9a-f]{64}$", RegexOptions.CultureInvariant)
            && assembly.GetProperty("bytes").GetInt64() > 0
            && assembly.GetProperty("sourceRevisionId").GetString() == candidateDigest
            && JsonNode.Parse(assembly.GetRawText())!.ToJsonString() == JsonNode.Parse(semanticAssembly.GetRawText())!.ToJsonString();
        if (!historical)
        {
            assemblyIdentityMatches = assemblyIdentityMatches
                && TryValidateRepositoryRegularFile(assemblyPath, out _)
                && ComputeFileSha256(FullPath(assemblyPath)) == assembly.GetProperty("sha256").GetString()
                && new FileInfo(FullPath(assemblyPath)).Length == assembly.GetProperty("bytes").GetInt64();
        }

        if (!assemblyIdentityMatches)
        {
            diagnostics.Add("BUILD_RECEIPT_ASSEMBLY_MISMATCH");
        }

        return diagnostics;
    }

    private static HashSet<string> ValidateCurrentCandidateIdentity(
        string informationalVersion,
        string candidateCommit,
        bool v24IsAncestor)
    {
        var diagnostics = new HashSet<string>(StringComparer.Ordinal);
        MatchCollection revisions = Regex.Matches(
            informationalVersion,
            "(?<![0-9a-f])[0-9a-f]{40}(?![0-9a-f])",
            RegexOptions.CultureInvariant);
        if (revisions.Count != 1)
        {
            diagnostics.Add("CURRENT_CANDIDATE_REVISION_COUNT_MISMATCH");
        }
        else if (revisions[0].Value != candidateCommit)
        {
            diagnostics.Add("CURRENT_CANDIDATE_IDENTITY_MISMATCH");
        }

        if (!v24IsAncestor)
        {
            diagnostics.Add("CURRENT_CANDIDATE_V24_ANCESTRY_MISSING");
        }

        return diagnostics;
    }

    private static void ValidateRealFilesystemFaults()
    {
        DirectoryInfo fixtureDirectory = ReleaseEvidenceArtifactCollection.CreateScratchDirectory();
        string fixtureRoot = fixtureDirectory.FullName;
        try
        {
            RunProcessInDirectory(fixtureRoot, "git", ["init", "--quiet"]).ExitCode.ShouldBe(0);
            RunProcessInDirectory(fixtureRoot, "git", ["config", "user.name", "Fixture"]).ExitCode.ShouldBe(0);
            RunProcessInDirectory(fixtureRoot, "git", ["config", "user.email", "fixture@example.invalid"]).ExitCode.ShouldBe(0);
            string regular = Path.Combine(fixtureRoot, "regular.txt");
            File.WriteAllText(regular, "unchanged", Encoding.UTF8);
            RunProcessInDirectory(fixtureRoot, "git", ["add", "regular.txt"]).ExitCode.ShouldBe(0);
            RunProcessInDirectory(fixtureRoot, "git", ["commit", "--quiet", "-m", "fixture: regular"]).ExitCode.ShouldBe(0);
            string commit = RunProcessInDirectory(fixtureRoot, "git", ["rev-parse", "HEAD"]).Output.Trim();
            TryValidateRepositoryRegularFile("regular.txt", out string regularDiagnostic, fixtureRoot).ShouldBeTrue(regularDiagnostic);

            string symlink = Path.Combine(fixtureRoot, "symlink.txt");
            File.CreateSymbolicLink(symlink, regular);
            TryValidateRepositoryRegularFile("symlink.txt", out string symlinkDiagnostic, fixtureRoot).ShouldBeFalse();
            symlinkDiagnostic.ShouldContain("symlink");

            string directory = Path.Combine(fixtureRoot, "directory");
            Directory.CreateDirectory(directory);
            TryValidateRepositoryRegularFile("directory", out string directoryDiagnostic, fixtureRoot).ShouldBeFalse();
            directoryDiagnostic.ShouldContain("regular file");

            if (OperatingSystem.IsLinux())
            {
                string fifo = Path.Combine(fixtureRoot, "fifo");
                (int exitCode, _, string error) = RunProcessInDirectory(fixtureRoot, "mkfifo", [fifo]);
                exitCode.ShouldBe(0, error);
                TryValidateRepositoryRegularFile("fifo", out string fifoDiagnostic, fixtureRoot).ShouldBeFalse();
                fifoDiagnostic.ShouldContain("regular file");
            }

            File.ReadAllText(regular, Encoding.UTF8).ShouldBe("unchanged");
            if (!OperatingSystem.IsWindows())
            {
                string regularPath = regular;
                byte[] regularBytes = File.ReadAllBytes(regularPath);
                UnixFileMode executable = UnixFileMode.UserExecute | UnixFileMode.GroupExecute | UnixFileMode.OtherExecute;
                UnixFileMode regularMode = File.GetUnixFileMode(regularPath) & ~executable;
                File.SetUnixFileMode(regularPath, regularMode);
                string regularStage = RunProcessInDirectory(fixtureRoot, "git", ["ls-files", "--stage", "--", "regular.txt"]).Output;
                TryValidateCandidateSourceMode("regular.txt", SourceInputMode, commit, out string initialModeDiagnostic, fixtureRoot)
                    .ShouldBeTrue(initialModeDiagnostic);
                try
                {
                    RunProcessInDirectory(fixtureRoot, "git", ["update-index", "--chmod=+x", "--", "regular.txt"]).ExitCode.ShouldBe(0);
                    GetWorktreeGitMode("regular.txt", fixtureRoot).ShouldBe(SourceInputMode);
                    TryValidateCandidateSourceMode("regular.txt", SourceInputMode, commit, out string indexOnlyModeDiagnostic, fixtureRoot)
                        .ShouldBeFalse();
                    indexOnlyModeDiagnostic.ShouldContain("stage/declared/worktree mode mismatch");
                    indexOnlyModeDiagnostic.ShouldContain("stage=100755");
                }
                finally
                {
                    RunProcessInDirectory(fixtureRoot, "git", ["update-index", "--chmod=-x", "--", "regular.txt"]).ExitCode.ShouldBe(0);
                    File.WriteAllBytes(regularPath, regularBytes);
                    File.SetUnixFileMode(regularPath, regularMode);
                }

                RunProcessInDirectory(fixtureRoot, "git", ["ls-files", "--stage", "--", "regular.txt"]).Output.ShouldBe(regularStage);
                File.ReadAllBytes(regularPath).ShouldBe(regularBytes);
                GetWorktreeGitMode("regular.txt", fixtureRoot).ShouldBe(SourceInputMode);

                try
                {
                    RunProcessInDirectory(fixtureRoot, "git", ["rm", "--cached", "--", "regular.txt"]).ExitCode.ShouldBe(0);
                    File.WriteAllBytes(regularPath, regularBytes);
                    File.SetUnixFileMode(regularPath, regularMode);
                    TryValidateCandidateSourceMode("regular.txt", SourceInputMode, commit, out string removedStageDiagnostic, fixtureRoot)
                        .ShouldBeFalse();
                    removedStageDiagnostic.ShouldContain("index entry missing for baseline-present path");
                }
                finally
                {
                    File.WriteAllBytes(regularPath, regularBytes);
                    File.SetUnixFileMode(regularPath, regularMode);
                    RunProcessInDirectory(fixtureRoot, "git", ["add", "--", "regular.txt"]).ExitCode.ShouldBe(0);
                }

                RunProcessInDirectory(fixtureRoot, "git", ["ls-files", "--stage", "--", "regular.txt"]).Output.ShouldBe(regularStage);
                File.ReadAllBytes(regularPath).ShouldBe(regularBytes);
                GetWorktreeGitMode("regular.txt", fixtureRoot).ShouldBe(SourceInputMode);

                string stagedLink = Path.Combine(fixtureRoot, "staged-link");
                File.CreateSymbolicLink(stagedLink, Path.Combine(fixtureRoot, "regular.txt"));
                RunProcessInDirectory(fixtureRoot, "git", ["add", "staged-link"]).ExitCode.ShouldBe(0);
                File.Delete(stagedLink);
                File.WriteAllText(stagedLink, "regular worktree bytes", Encoding.UTF8);
                TryValidateRepositoryRegularFile("staged-link", out string symlinkModeDiagnostic, fixtureRoot).ShouldBeFalse();
                symlinkModeDiagnostic.ShouldContain("Git mode");
                symlinkModeDiagnostic.ShouldContain("120000");

                RunProcessInDirectory(fixtureRoot, "git", ["update-index", "--add", "--cacheinfo", $"160000,{commit},staged-gitlink"]).ExitCode.ShouldBe(0);
                File.WriteAllText(Path.Combine(fixtureRoot, "staged-gitlink"), "regular worktree bytes", Encoding.UTF8);
                TryValidateRepositoryRegularFile("staged-gitlink", out string gitlinkModeDiagnostic, fixtureRoot).ShouldBeFalse();
                gitlinkModeDiagnostic.ShouldContain("Git mode");
                gitlinkModeDiagnostic.ShouldContain("160000");
            }
        }
        finally
        {
            Directory.Delete(fixtureRoot, recursive: true);
        }

        Directory.Exists(fixtureRoot).ShouldBeFalse("fault fixtures must be isolated and cleaned up");
    }

    private static bool IsSafeRelativeRepositoryPath(string repositoryPath)
    {
        if (string.IsNullOrWhiteSpace(repositoryPath) || Path.IsPathRooted(repositoryPath))
        {
            return false;
        }

        string[] segments = repositoryPath.Replace('\\', '/').Split('/', StringSplitOptions.RemoveEmptyEntries);
        return segments.Length > 0 && !segments.Any(static segment => segment is "." or "..");
    }

    private static bool BindingMatchesAtRevision(JsonElement binding, string path, string role, string revision)
    {
        if (binding.GetProperty("path").GetString() != path
            || binding.GetProperty("role").GetString() != role
            || !IsRegularBlobAtRevision(path, revision))
        {
            return false;
        }

        byte[] content = ReviewEvidence.Blob(path, revision);
        return binding.GetProperty("sha256").GetString() == EvidenceManifest.HashBytes(content)
            && binding.GetProperty("bytes").GetInt64() == content.LongLength;
    }

    private static bool IsRegularBlobAtRevision(string repositoryPath, string revision)
    {
        (int exitCode, string output, _) = RunProcessInDirectory(
            RepositoryRoot(),
            "git",
            ["ls-tree", "--full-tree", revision, "--", repositoryPath.Replace('\\', '/')]);
        if (exitCode != 0)
        {
            return false;
        }

        string[] rows = output.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        return rows.Length == 1 && rows[0].StartsWith("100644 blob ", StringComparison.Ordinal);
    }

    private static (string Result, int Warnings, int Errors) ParseBuildLogText(string text)
    {
        MatchCollection warnings = Regex.Matches(text, "(?m)^\\s*([0-9]+) Warning\\(s\\)\\s*$");
        MatchCollection errors = Regex.Matches(text, "(?m)^\\s*([0-9]+) Error\\(s\\)\\s*$");
        warnings.Count.ShouldBeGreaterThan(0);
        errors.Count.ShouldBeGreaterThan(0);
        int warningCount = int.Parse(warnings[warnings.Count - 1].Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture);
        int errorCount = int.Parse(errors[errors.Count - 1].Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture);
        string result = text.Contains("Build succeeded.", StringComparison.Ordinal) && errorCount == 0 ? "pass" : "fail";
        return (result, warningCount, errorCount);
    }

    private static string CanonicalClosureProjection(JsonNode? node)
        => node is null ? "<absent>" : StripClosureBindingHashes(node.DeepClone()).ToJsonString();

    private static JsonNode StripClosureBindingHashes(JsonNode node)
    {
        if (node is JsonObject jsonObject)
        {
            foreach (string property in jsonObject.Select(pair => pair.Key).ToArray())
            {
                if (property.EndsWith("sha256", StringComparison.OrdinalIgnoreCase))
                {
                    jsonObject.Remove(property);
                }
                else if (jsonObject[property] is JsonNode child)
                {
                    StripClosureBindingHashes(child);
                }
            }
        }
        else if (node is JsonArray jsonArray)
        {
            foreach (JsonNode? child in jsonArray)
            {
                if (child is not null)
                {
                    StripClosureBindingHashes(child);
                }
            }
        }

        return node;
    }

    private static string NodeText(JsonNode? node)
        => node?.ToJsonString() ?? "<absent>";

    private static string GitText(params string[] arguments)
    {
        (int exitCode, string output, string error) = RunProcessInDirectory(RepositoryRoot(), "git", arguments);
        exitCode.ShouldBe(0, error);
        return output.Trim();
    }

    private static (int ExitCode, string Output, string Error) RunProcessInDirectory(
        string workingDirectory,
        string fileName,
        IEnumerable<string> arguments)
        => GitFacts.CaptureText(workingDirectory, arguments, fileName);

    private static string GetWorktreeGitMode(string repositoryPath, string? repositoryRoot = null)
    {
        if (OperatingSystem.IsWindows())
        {
            return SourceInputMode;
        }

        string root = Path.GetFullPath(repositoryRoot ?? RepositoryRoot());
        UnixFileMode mode = File.GetUnixFileMode(Path.GetFullPath(Path.Combine(root, repositoryPath)));
        UnixFileMode executable = UnixFileMode.UserExecute | UnixFileMode.GroupExecute | UnixFileMode.OtherExecute;
        return (mode & executable) == 0 ? "100644" : "100755";
    }

    private static bool TryValidateCandidateSourceMode(
        string repositoryPath,
        string declaredMode,
        string baseCommit,
        out string diagnostic,
        string? repositoryRoot = null)
    {
        string root = Path.GetFullPath(repositoryRoot ?? RepositoryRoot());
        string worktreeMode = GetWorktreeGitMode(repositoryPath, root);
        if (declaredMode != SourceInputMode || worktreeMode != SourceInputMode)
        {
            diagnostic = $"candidate source declared/worktree mode mismatch for {repositoryPath}: "
                + $"expected {SourceInputMode}, declared={declaredMode}, worktree={worktreeMode}";
            return false;
        }

        if (!TryGetBaselineSourcePresence(repositoryPath, baseCommit, root, out bool baselinePresent, out diagnostic))
        {
            return false;
        }

        (int exitCode, string output, string error) = RunProcessInDirectory(
            root,
            "git",
            ["ls-files", "--stage", "-z", "--", repositoryPath.Replace('\\', '/')]);
        if (exitCode != 0)
        {
            diagnostic = $"unable to inspect candidate source index mode for {repositoryPath}: {error.Trim()}";
            return false;
        }

        string[] stages = output.Split('\0', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (stages.Length == 0)
        {
            if (baselinePresent)
            {
                diagnostic = $"candidate source index entry missing for baseline-present path {repositoryPath} at {baseCommit}";
                return false;
            }

            diagnostic = string.Empty;
            return true;
        }

        string[] modes = stages.Select(line => line.Split(' ', 2, StringSplitOptions.None)[0]).ToArray();
        string normalizedPath = repositoryPath.Replace('\\', '/');
        string[] entryParts = stages[0].Split('\t', 2, StringSplitOptions.None);
        string[] metadata = entryParts[0].Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (stages.Length != 1
            || entryParts.Length != 2
            || metadata.Length != 3
            || metadata[2] != "0"
            || entryParts[1] != normalizedPath
            || modes[0] != SourceInputMode
            || modes[0] != declaredMode
            || modes[0] != worktreeMode)
        {
            diagnostic = $"candidate source stage/declared/worktree mode mismatch for {repositoryPath}: "
                + $"expected one stage-0 {SourceInputMode} row, stages={stages.Length}, stage={string.Join(',', modes)}, "
                + $"declared={declaredMode}, worktree={worktreeMode}";
            return false;
        }

        diagnostic = string.Empty;
        return true;
    }

    private static bool TryGetBaselineSourcePresence(
        string repositoryPath,
        string baseCommit,
        string repositoryRoot,
        out bool present,
        out string diagnostic)
    {
        string normalizedPath = repositoryPath.Replace('\\', '/');
        (int treeExit, string treeOutput, string treeError) = RunProcessInDirectory(
            repositoryRoot,
            "git",
            ["ls-tree", "--full-tree", "-z", baseCommit, "--", normalizedPath]);
        if (treeExit != 0)
        {
            present = false;
            diagnostic = $"unable to inspect candidate source baseline tree for {repositoryPath}: {treeError.Trim()}";
            return false;
        }

        (int objectExit, _, _) = RunProcessInDirectory(
            repositoryRoot,
            "git",
            ["cat-file", "-e", $"{baseCommit}:{normalizedPath}"]);
        string[] treeRows = treeOutput.Split('\0', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        bool objectExists = objectExit == 0;
        if (objectExists)
        {
            string[] entryParts = treeRows.Length == 1
                ? treeRows[0].Split('\t', 2, StringSplitOptions.None)
                : [];
            if (treeRows.Length != 1 || entryParts.Length != 2 || entryParts[1] != normalizedPath)
            {
                present = false;
                diagnostic = $"candidate source baseline presence mismatch for {repositoryPath}: "
                    + $"cat-file exists but ls-tree rows={treeRows.Length}";
                return false;
            }

            present = true;
            diagnostic = string.Empty;
            return true;
        }

        if (treeRows.Length != 0)
        {
            present = false;
            diagnostic = $"candidate source baseline presence mismatch for {repositoryPath}: "
                + $"cat-file missing but ls-tree rows={treeRows.Length}";
            return false;
        }

        present = false;
        diagnostic = string.Empty;
        return true;
    }

    private static bool TryValidateRepositoryRegularFile(string repositoryPath, out string diagnostic, string? repositoryRoot = null)
    {
        diagnostic = string.Empty;
        if (Path.IsPathRooted(repositoryPath))
        {
            diagnostic = $"absolute repository path is forbidden: {repositoryPath}";
            return false;
        }

        string[] segments = repositoryPath.Replace('\\', '/').Split('/', StringSplitOptions.RemoveEmptyEntries);
        if (segments.Length == 0 || segments.Any(static segment => segment is "." or ".."))
        {
            diagnostic = $"repository path traversal is forbidden: {repositoryPath}";
            return false;
        }

        string root = Path.GetFullPath(repositoryRoot ?? RepositoryRoot());
        string fullPath = Path.GetFullPath(Path.Combine(root, Path.Combine(segments)));
        string relative = Path.GetRelativePath(root, fullPath);
        if (Path.IsPathRooted(relative)
            || relative.Equals("..", StringComparison.Ordinal)
            || relative.StartsWith($"..{Path.DirectorySeparatorChar}", StringComparison.Ordinal))
        {
            diagnostic = $"resolved repository path escapes the root: {repositoryPath}";
            return false;
        }

        string current = root;
        for (int index = 0; index < segments.Length; index++)
        {
            current = Path.Combine(current, segments[index]);
            if (index == segments.Length - 1 && Directory.Exists(current))
            {
                diagnostic = $"repository evidence path is not a regular file: {repositoryPath}";
                return false;
            }

            FileSystemInfo info = index == segments.Length - 1 ? new FileInfo(current) : new DirectoryInfo(current);
            info.Refresh();
            if (info.LinkTarget is not null || (info.Exists && info.Attributes.HasFlag(FileAttributes.ReparsePoint)))
            {
                diagnostic = $"symlink/reparse-point repository path is forbidden: {repositoryPath}";
                return false;
            }

            if (!info.Exists)
            {
                diagnostic = $"repository path does not exist: {repositoryPath}";
                return false;
            }

            if (index < segments.Length - 1 && info is not DirectoryInfo)
            {
                diagnostic = $"non-directory repository path component: {repositoryPath}";
                return false;
            }
        }

        FileInfo file = new(fullPath);
        if (!file.Exists || file.Attributes.HasFlag(FileAttributes.Directory) || file.Attributes.HasFlag(FileAttributes.Device))
        {
            diagnostic = $"repository evidence path is not a regular file: {repositoryPath}";
            return false;
        }

        if (!OperatingSystem.IsWindows())
        {
            (int exitCode, string output, string error) = RunProcessInDirectory(root, "stat", ["--format=%F", "--", fullPath]);
            if (exitCode != 0 || output.Trim() != "regular file")
            {
                diagnostic = $"repository evidence path has non-regular file type: {repositoryPath}; {error.Trim()}";
                return false;
            }
        }

        (int gitExitCode, string gitOutput, string gitError) = RunProcessInDirectory(
            root,
            "git",
            ["ls-files", "--stage", "--", repositoryPath.Replace('\\', '/')]);
        if (gitExitCode != 0)
        {
            diagnostic = $"unable to inspect Git mode for {repositoryPath}: {gitError.Trim()}";
            return false;
        }

        string[] stages = gitOutput.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (stages.Length > 0)
        {
            string[] modes = stages.Select(line => line.Split(' ', 2, StringSplitOptions.None)[0]).Distinct(StringComparer.Ordinal).ToArray();
            if (stages.Length != 1 || modes.Length != 1 || modes[0] is not ("100644" or "100755"))
            {
                diagnostic = $"unexpected Git mode for repository evidence {repositoryPath}: {string.Join(',', modes)}";
                return false;
            }
        }

        return true;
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
