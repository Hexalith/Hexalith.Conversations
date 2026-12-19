// <copyright file="SuccessMetricReportAndAttestationValidationTest.cs" company="ITANEO">
// Copyright (c) ITANEO. All rights reserved.
// Licensed under the MIT License.
// </copyright>

using System.Linq;
using System.Text.Json;

using Hexalith.Conversations.TestSupport;

namespace Hexalith.Conversations.Conformance.Tests;

/// <summary>
/// Story 5.3 (AC6) — validates the final success-metric report and signable attestation consumed by release review.
/// </summary>
[Collection(ReleaseEvidenceArtifactCollection.Name)]
public sealed class SuccessMetricReportAndAttestationValidationTest
{
    private const string JsonArtifactFileName = "success-metric-report-and-attestation-v1.json";
    private const string MarkdownArtifactFileName = "success-metric-report-and-attestation-v1.md";
    private const string InventoryFileName = "consume-promote-keep-inventory-v1.json";
    private const string MinimalModuleFileName = "minimal-module-authoring-cost-sm2-baseline-v1.json";
    private const string FinalConformanceFileName = "final-conformance-contract-diff-v1.json";
    private const string RemovedTestLedgerFileName = "removed-test-justification-ledger-reconciliation-v1.json";
    private const string ReleaseOwnerDecisionFileName = "success-metric-report-and-attestation-v1-release-owner-decision.json";
    private const string OqTwoDecisionFileName = "oq-2-target-interpretation-decision-v1.json";
    private const string SignedEvidenceDirectory = "docs/release-evidence/";

    /// <summary>
    /// The signed source identity is pinned here rather than read from evidence alone. A commit read
    /// out of the manifest can be replaced with an unresolvable value, which would silently route every
    /// superseded-artifact check into the unavailable-history path and disable the binding entirely.
    /// </summary>
    private const string SignedV1SourceCommit = "c6670fac7347ecd7240f7bab7e5e23147c8dfc65";

    /// <summary>
    /// Root of trust for the compensating manifest guard. Without pinning these in source, a coordinated
    /// edit of the report plus the decision that declares its hash would satisfy every assertion.
    /// </summary>
    private const string ReleaseOwnerDecisionSha256 = "8091f6c26251420242a491cad100472dc1604a7163cc9d8df51bb1c742844856";

    private const string OqTwoDecisionSha256 = "06281924d9760f05f638c4a74661de9cd973f88c773d7ad3263ee25a830a3e06";

    /// <summary>
    /// The signed v1 manifest is immutable and therefore retains the source path that existed when it was
    /// signed. The superseded May 2026 product PRD was later relocated, byte-for-byte, to the archive after
    /// its requirements were namespaced and preserved in the current initiative PRD. Keep this relocation
    /// explicit and one-to-one so an arbitrary missing source artifact cannot be redirected silently.
    /// </summary>
    private const string ArchivedLegacyPrdSourcePath = "_bmad-output/planning-artifacts/prd.md";

    private const string ArchivedLegacyPrdPath = "_bmad-output/archive/conversations-product-contract-2026-05-31.md";

    /// <summary>
    /// Signed v1 source artifacts that later corrective authority lawfully supersedes. Every other declared
    /// artifact must still equal its manifest hash in the working tree: the historical fallback compares two
    /// values that were both derived from the signed commit, so it can never fail for a drifted file and is
    /// not a substitute for current-content equality. Keep this list exact and reviewed.
    /// </summary>
    private static readonly string[] SupersededByCorrectiveAuthority =
    [
        "_bmad-output/planning-artifacts/architecture.md",
        // Story 11.1 corrected the platform-hosted authoring recipe. The signed v1 bytes remain at c6670fac.
        "docs/domain-module-authoring-template.md",
    ];

    // Removed during the v6 archive migration. Each exact input must still exist at the
    // approved review revision AND at the signed commit with the same digest.
    private static readonly HashSet<string> ArchivedAtStory92 = new(StringComparer.Ordinal)
    {
        "_bmad-output/implementation-artifacts/5-1-final-full-module-conformance-run-consolidated-public-contract-shape-diff.md",
        "_bmad-output/implementation-artifacts/5-2-reconcile-the-removed-test-justification-ledger.md",
        "_bmad-output/implementation-artifacts/epic-3-retro-2026-06-24.md",
        "_bmad-output/implementation-artifacts/epic-4-retro-2026-06-26.md",
        "_bmad-output/implementation-artifacts/2-1-wire-conversations-onto-the-shared-two-line-domain-service-host.md",
        "_bmad-output/implementation-artifacts/2-2-adopt-eventstoreaggregate-tstate-base-class-conventions.md",
        "_bmad-output/implementation-artifacts/2-3-adopt-the-sdk-query-handler-cursor-codec-remove-hand-rolled-hmac-cursor.md",
        "_bmad-output/implementation-artifacts/2-5-implement-projections-against-the-sdk-projection-seam.md",
        "_bmad-output/implementation-artifacts/2-6-adopt-shared-serialization-helpers-for-generic-converters.md",
        "_bmad-output/implementation-artifacts/2-7-consume-shared-eventstore-testing-assertions-and-fakes.md",
        "_bmad-output/implementation-artifacts/3-1-promote-adopt-the-generic-typed-httpclient-registration.md",
        "_bmad-output/implementation-artifacts/3-2-promote-adopt-the-generic-tenant-access-projection-handler-registration.md",
        "_bmad-output/implementation-artifacts/3-3-promote-adopt-the-diagnostics-telemetry-scaffolding-helper.md",
        "_bmad-output/implementation-artifacts/3-4-promote-adopt-the-shared-servicedefaults-base.md",
        "_bmad-output/implementation-artifacts/3-5-promote-adopt-the-shared-aspire-dapr-domain-module-hosting-base.md",
        "_bmad-output/implementation-artifacts/3-6-promote-adopt-the-shared-json-context-base-polymorphic-registration.md",
    };

    private static readonly string[] RequiredRootProperties =
    [
        "artifact",
        "version",
        "status",
        "story",
        "generatedAtUtc",
        "baselineCommit",
        "sourceArtifacts",
        "successMetrics",
        "behaviorPreservation",
        "removedTestLedger",
        "residualRisks",
        "attestation",
        "validation",
        "environmentLimitations",
        "story5Reference",
    ];

    private static readonly string[] RequiredResidualRiskIds =
    [
        "oq-2-target-confirmation",
        "projection-read-store-population",
        "conformance-tests-server-coupling",
        "inherited-platform-controls",
        "environment-limitations",
    ];

    private static readonly string[] AllowedSmOneDispositions =
    [
        "consumed",
        "promoted-adopted",
        "reduced-to-thin-facade",
        "retained",
        "deferred",
        "residual",
    ];

    /// <summary>JSON and Markdown exposed the required v1 report fields and matching status.</summary>
    [Fact]
    public void JsonAndMarkdownArtifactsShouldExistAndExposeRequiredFields()
    {
        using JsonDocument doc = LoadStoryArtifact();
        JsonElement root = doc.RootElement;
        string markdown = LoadMarkdownArtifact();

        foreach (string propertyName in RequiredRootProperties)
        {
            root.TryGetProperty(propertyName, out _).ShouldBeTrue($"Story 5.3 artifact must expose '{propertyName}'.");
        }

        root.GetProperty("artifact").GetString().ShouldBe("success-metric-report-and-attestation");
        root.GetProperty("version").GetString().ShouldBe("1");
        root.GetProperty("status").GetString().ShouldBe("ready-for-signature");
        root.GetProperty("story").GetString().ShouldBe("5.3");
        root.GetProperty("story5Reference").GetString().ShouldBe("Epic 5 final release-evidence attestation");

        markdown.ShouldContain($"**Status:** {root.GetProperty("status").GetString()}");
        markdown.ShouldContain($"**Generated:** {root.GetProperty("generatedAtUtc").GetString()}");
        markdown.ShouldContain(JsonArtifactFileName);
        markdown.ShouldContain("JSON artifact is authoritative");
    }

    /// <summary>
    /// Preserves the exact approved Story 5.3 denominator test identity at the signed source commit.
    /// </summary>
    [Fact]
    public void SourceArtifactsShouldBeRepositoryRelativeExistingFilesWithHashes()
    {
        using JsonDocument doc = LoadStoryArtifact();
        string root = FindRepositoryRoot();
        JsonElement sourceArtifacts = doc.RootElement.GetProperty("sourceArtifacts");

        sourceArtifacts.GetArrayLength().ShouldBe(32);
        sourceArtifacts.EnumerateArray()
            .Select(e => NormalizeRepositoryRelativePath(e.GetProperty("path").GetString() ?? string.Empty))
            .Distinct(StringComparer.Ordinal)
            .Count()
            .ShouldBe(32);

        foreach (JsonElement entry in sourceArtifacts.EnumerateArray())
        {
            string path = entry.GetProperty("path").GetString() ?? string.Empty;
            string sha256 = entry.GetProperty("sha256").GetString() ?? string.Empty;

            path.ShouldNotBeNullOrWhiteSpace();
            Path.IsPathRooted(path).ShouldBeFalse($"Source artifact path '{path}' must be repository-relative.");
            GitFact<string> contained = RepositoryLocator.ResolveContainedPath(root, path);
            contained.IsSuccess.ShouldBeTrue($"Source artifact path '{path}' must stay inside the repository root: {contained.Code}: {contained.Message}");
            ReviewEvidence.IsLowercaseSha256(sha256).ShouldBeTrue($"Source artifact '{path}' must declare a 64-character lowercase SHA-256 hex digest.");
            ValidateSignedSource(path, sha256);

            path.ShouldNotContain("bin/", Case.Insensitive);
            path.ShouldNotContain("obj/", Case.Insensitive);
            path.ShouldNotContain("/generated/", Case.Insensitive);
        }

        ReviewEvidence.ValidateModes();
        ValidateLocalModeWrappers(root);
    }

    /// <summary>Pinned decision and OQ-2 bytes, signed status, report/summary hashes, payload and source identity agreed.</summary>
    [Fact]
    public void SignedReleaseOwnerDecisionShouldStillBindTheImmutableV1ReportAndSourceIdentity()
    {
        // Terminate the trust chain in source. Without this, editing the report and the decision that
        // declares its hash together satisfies every assertion in the suite.
        string evidenceDirectory = ReleaseEvidenceDirectory();
        ValidatePinnedDecisionDigests(
            Path.Combine(evidenceDirectory, ReleaseOwnerDecisionFileName),
            Path.Combine(evidenceDirectory, OqTwoDecisionFileName));

        using JsonDocument decisionDoc = LoadEvidenceArtifact(ReleaseOwnerDecisionFileName);
        JsonElement signedSource = decisionDoc.RootElement.GetProperty("sourceAttestation");

        decisionDoc.RootElement.GetProperty("status").GetString().ShouldBe("signed");
        signedSource.GetProperty("artifact").GetString().ShouldBe(SignedEvidenceDirectory + JsonArtifactFileName);
        signedSource.GetProperty("summary").GetString().ShouldBe(SignedEvidenceDirectory + MarkdownArtifactFileName);

        ComputeFileSha256(Path.Combine(evidenceDirectory, JsonArtifactFileName))
            .ShouldBe(
                signedSource.GetProperty("artifactSha256").GetString(),
                "The signed v1 report must remain byte-identical to the record the release owner signed.");
        ComputeFileSha256(Path.Combine(evidenceDirectory, MarkdownArtifactFileName))
            .ShouldBe(
                signedSource.GetProperty("summarySha256").GetString(),
                "The signed v1 summary must remain byte-identical to the record the release owner signed.");

        using JsonDocument reportDoc = LoadStoryArtifact();
        reportDoc.RootElement.GetProperty("attestation").GetProperty("signablePayloadHash").GetString()
            .ShouldBe(
                signedSource.GetProperty("signablePayloadHash").GetString(),
                "The signed decision and the v1 report must agree on the signable payload hash.");

        DeclaredV1SourceCommit().ShouldBe(SignedV1SourceCommit);
    }

    /// <summary>Signed v1 source identity was pinned and changed superseded inputs had to match their historical Git blobs.</summary>
    [Fact]
    public void SourceArtifactsShouldBindToSignedV1ContentAtItsDeclaredSourceIdentity()
    {
        using JsonDocument doc = LoadStoryArtifact();
        string root = FindRepositoryRoot();

        // Provenance for superseded inputs comes from the immutable signed decision, never from the
        // baseline revision of whatever workflow happens to be running this suite.
        string declaredSourceCommit = DeclaredV1SourceCommit();
        declaredSourceCommit.ShouldBe(
            SignedV1SourceCommit,
            "The signed decision must declare the pinned v1 source identity; a substituted commit would disable the historical binding.");

        JsonElement sourceArtifacts = doc.RootElement.GetProperty("sourceArtifacts");
        sourceArtifacts.GetArrayLength().ShouldBe(32);
        sourceArtifacts.EnumerateArray()
            .Select(e => NormalizeRepositoryRelativePath(e.GetProperty("path").GetString() ?? string.Empty))
            .Distinct(StringComparer.Ordinal)
            .Count()
            .ShouldBe(32);

        HashSet<string> observedArchivedAtStory92 = new(StringComparer.Ordinal);
        HashSet<string> verifiedSupersessions = new(StringComparer.Ordinal);

        foreach (JsonElement entry in sourceArtifacts.EnumerateArray())
        {
            string path = entry.GetProperty("path").GetString() ?? string.Empty;
            string sha256 = entry.GetProperty("sha256").GetString() ?? string.Empty;

            path.ShouldNotBeNullOrWhiteSpace();
            Path.IsPathRooted(path).ShouldBeFalse($"Source artifact path '{path}' must be repository-relative.");
            ReviewEvidence.IsLowercaseSha256(sha256).ShouldBeTrue($"Source artifact '{path}' must declare a 64-character lowercase SHA-256 hex digest.");

            path.ShouldNotContain("bin/", Case.Insensitive);
            path.ShouldNotContain("obj/", Case.Insensitive);
            path.ShouldNotContain("/generated/", Case.Insensitive);

            string normalizedPath = NormalizeRepositoryRelativePath(path);
            string resolvedPath = ResolveArchivedSourceArtifactPath(path);
            Path.IsPathRooted(resolvedPath).ShouldBeFalse($"Resolved source artifact path '{resolvedPath}' must be repository-relative.");
            if (!string.Equals(resolvedPath, path, StringComparison.Ordinal))
            {
                ReviewEvidence.AssertPathAbsent(root, path);
            }

            GitFact<string> containedResolved = RepositoryLocator.ResolveContainedPath(root, resolvedPath);
            containedResolved.IsSuccess.ShouldBeTrue(
                $"Resolved source artifact path '{resolvedPath}' must stay inside the repository root: {containedResolved.Code}: {containedResolved.Message}");
            string fullPath = containedResolved.Value!;

            if (ArchivedAtStory92.Contains(normalizedPath))
            {
                ReviewEvidence.AssertPathAbsent(root, path);
                EvidenceManifest.HashBytes(ReviewEvidence.Blob(path)).ShouldBe(sha256, path);
                EvidenceManifest.HashBytes(ReviewEvidence.Blob(path, SignedV1SourceCommit)).ShouldBe(sha256, path);
                observedArchivedAtStory92.Add(normalizedPath).ShouldBeTrue(path);
                continue;
            }

            File.Exists(fullPath).ShouldBeTrue($"Source artifact '{path}' must exist at its current location '{resolvedPath}'.");

            string currentSha256 = ComputeFileSha256(fullPath);
            if (string.Equals(currentSha256, sha256, StringComparison.Ordinal))
            {
                continue;
            }

            ValidateDriftedSourceArtifact(
                root,
                path,
                resolvedPath,
                currentSha256,
                sha256,
                SupersededByCorrectiveAuthority,
                verifiedSupersessions);
        }

        observedArchivedAtStory92.SetEquals(ArchivedAtStory92).ShouldBeTrue(
            "All 16 ArchivedAtStory92 source artifacts must be observed and verified at both the accepted review commit and the signed v1 source commit.");
        ValidateSupersessionVerificationCompleteness(verifiedSupersessions, SupersededByCorrectiveAuthority);
    }

    /// <summary>At most four normalized, existing supersessions were allowed and none could target signed evidence.</summary>
    [Fact]
    public void SupersessionAllowlistShouldStayNarrowAndExcludeSignedEvidence()
    {
        SupersededByCorrectiveAuthority.ShouldBe(["_bmad-output/planning-artifacts/architecture.md", "docs/domain-module-authoring-template.md"]);
        ValidateSupersessionAllowlist(FindRepositoryRoot(), SupersededByCorrectiveAuthority);
    }

    /// <summary>Only the approved archive held the unchanged legacy PRD.</summary>
    [Fact]
    public void ArchivedLegacyPrdRelocationShouldStayNarrowAndContentIdentical()
    {
        string root = FindRepositoryRoot();
        ReviewEvidence.AssertPathAbsent(
            root,
            ArchivedLegacyPrdSourcePath,
            "The superseded root PRD must not reappear as a competing planning artifact.");

        string archivedPath = RepositoryLocator.ContainedFile(Path.Combine(root, ArchivedLegacyPrdPath), root);
        File.Exists(archivedPath).ShouldBeTrue("The relocated legacy PRD must remain available for signed-v1 provenance.");
        ComputeFileSha256(archivedPath).ShouldBe(
            "a5d0ebef4f6565a87ae29cf378a811ff0d1b30423dcb71ecde180775bb373abb",
            "Archiving must not alter the legacy PRD content signed into the v1 evidence manifest.");
    }

    /// <summary>SM-1 totals, row dispositions and reduction arithmetic reconciled to the inventory.</summary>
    [Fact]
    public void SmOneFactsShouldMatchAcceptedInventoryAndRowDispositionMath()
    {
        using JsonDocument reportDoc = LoadStoryArtifact();
        using JsonDocument inventoryDoc = LoadEvidenceArtifact(InventoryFileName);

        JsonElement sm1 = reportDoc.RootElement.GetProperty("successMetrics").GetProperty("sm1");
        JsonElement inventory = inventoryDoc.RootElement;

        sm1.GetProperty("sourceTotalLoc").GetInt32().ShouldBe(inventory.GetProperty("sourceTotalLoc").GetInt32());
        sm1.GetProperty("baselinePlumbingLoc").GetInt32().ShouldBe(inventory.GetProperty("plumbingBaselineLoc").GetInt32());
        sm1.GetProperty("consumeLoc").GetInt32().ShouldBe(inventory.GetProperty("plumbingDerivation").GetProperty("consumeSubtotal").GetInt32());
        sm1.GetProperty("promoteLoc").GetInt32().ShouldBe(inventory.GetProperty("plumbingDerivation").GetProperty("promoteSubtotal").GetInt32());
        sm1.GetProperty("keepLoc").GetInt32().ShouldBe(22480);
        sm1.GetProperty("changeLogEntryIds").GetArrayLength().ShouldBe(inventory.GetProperty("changeLog").GetArrayLength());
        sm1.GetProperty("targetStatus").GetString().ShouldBe("unknown-accepted");

        JsonElement rowDispositions = sm1.GetProperty("rowDispositions");
        rowDispositions.GetArrayLength().ShouldBe(13);

        string[] expectedAreaIds = inventory.GetProperty("areas")
            .EnumerateArray()
            .Where(area =>
            {
                string classification = area.GetProperty("classification").GetString() ?? string.Empty;
                return string.Equals(classification, "Consume", StringComparison.Ordinal)
                    || string.Equals(classification, "Promote", StringComparison.Ordinal);
            })
            .Select(area => area.GetProperty("areaId").GetString() ?? string.Empty)
            .OrderBy(static areaId => areaId, StringComparer.Ordinal)
            .ToArray();

        string[] actualAreaIds = rowDispositions
            .EnumerateArray()
            .Select(row => row.GetProperty("areaId").GetString() ?? string.Empty)
            .OrderBy(static areaId => areaId, StringComparer.Ordinal)
            .ToArray();

        actualAreaIds.ShouldBe(expectedAreaIds);

        int rowBaseline = 0;
        int rowCurrent = 0;
        int rowReduced = 0;
        foreach (JsonElement row in rowDispositions.EnumerateArray())
        {
            row.GetProperty("areaId").GetString().ShouldNotBeNullOrWhiteSpace();
            AllowedSmOneDispositions.ShouldContain(row.GetProperty("disposition").GetString() ?? string.Empty);
            row.GetProperty("evidence").GetArrayLength().ShouldBeGreaterThan(0);

            int baseline = row.GetProperty("baselineLoc").GetInt32();
            int current = row.GetProperty("currentModuleOwnedPlumbingLoc").GetInt32();
            int reduced = row.GetProperty("removedOrExternalizedPlumbingLoc").GetInt32();

            (current + reduced).ShouldBe(baseline, $"SM-1 row '{row.GetProperty("areaId").GetString()}' must reconcile to its frozen baseline LOC.");
            rowBaseline += baseline;
            rowCurrent += current;
            rowReduced += reduced;
        }

        rowBaseline.ShouldBe(sm1.GetProperty("baselinePlumbingLoc").GetInt32());
        rowCurrent.ShouldBe(sm1.GetProperty("currentModuleOwnedPlumbingLoc").GetInt32());
        rowReduced.ShouldBe(sm1.GetProperty("removedOrExternalizedPlumbingLoc").GetInt32());
        Math.Round(rowReduced * 100.0 / rowBaseline, 2).ShouldBe(sm1.GetProperty("reductionPercentage").GetDouble());
    }

    /// <summary>All SM-1 row evidence was in the signed source manifest and the bundle matched it.</summary>
    [Fact]
    public void SmOneRowEvidenceShouldBePartOfSignedSourceManifest()
    {
        using JsonDocument doc = LoadStoryArtifact();
        JsonElement root = doc.RootElement;
        string[] sourcePaths = root.GetProperty("sourceArtifacts")
            .EnumerateArray()
            .Select(artifact => artifact.GetProperty("path").GetString() ?? string.Empty)
            .ToArray();
        string[] evidenceBundle = root.GetProperty("attestation")
            .GetProperty("evidenceBundle")
            .EnumerateArray()
            .Select(path => path.GetString() ?? string.Empty)
            .ToArray();

        evidenceBundle.ShouldBe(sourcePaths);

        JsonElement rows = root.GetProperty("successMetrics").GetProperty("sm1").GetProperty("rowDispositions");
        foreach (JsonElement row in rows.EnumerateArray())
        {
            foreach (JsonElement evidence in row.GetProperty("evidence").EnumerateArray())
            {
                string evidencePath = (evidence.GetString() ?? string.Empty).Split('#')[0];
                sourcePaths.ShouldContain(evidencePath, $"SM-1 row evidence '{evidencePath}' must be included in the signed source manifest.");
            }
        }
    }

    /// <summary>SHA-256 of declared-order path, digest and role rows separated by tabs and LF equaled the attestation payload hash.</summary>
    [Fact]
    public void SignablePayloadHashShouldMatchSourceArtifactManifest()
    {
        using JsonDocument doc = LoadStoryArtifact();
        JsonElement root = doc.RootElement;
        var manifest = new EvidenceManifest();

        foreach (JsonElement artifact in root.GetProperty("sourceArtifacts").EnumerateArray())
        {
            manifest.Add(
                artifact.GetProperty("path").GetString()!,
                artifact.GetProperty("sha256").GetString()!,
                artifact.GetProperty("role").GetString()!);
        }

        manifest.Rows.Count.ShouldBe(32);
        string actualHash = manifest.ComputeSignablePayloadHash(SignablePayloadOrder.Declared);
        root.GetProperty("attestation").GetProperty("signablePayloadHash").GetString().ShouldBe(actualHash);
    }

    /// <summary>SM-2 facts agreed with Story 4.2 and preserved the original unresolved estimate.</summary>
    [Fact]
    public void SmTwoFactsShouldMatchStoryFourTwoEvidenceWithoutClosingOqTwo()
    {
        using JsonDocument reportDoc = LoadStoryArtifact();
        using JsonDocument sm2Doc = LoadEvidenceArtifact(MinimalModuleFileName);

        JsonElement sm2 = reportDoc.RootElement.GetProperty("successMetrics").GetProperty("sm2");
        JsonElement source = sm2Doc.RootElement;

        sm2.GetProperty("templateMinimalFileCount").GetInt32().ShouldBe(source.GetProperty("templateMinimal").GetProperty("fileCount").GetInt32());
        sm2.GetProperty("templateMinimalLoc").GetInt32().ShouldBe(source.GetProperty("templateMinimal").GetProperty("loc").GetInt32());
        sm2.GetProperty("preInitiativeFileCount").GetInt32().ShouldBe(source.GetProperty("preInitiativeEquivalent").GetProperty("fileCount").GetInt32());
        sm2.GetProperty("preInitiativeLoc").GetInt32().ShouldBe(source.GetProperty("preInitiativeEquivalent").GetProperty("loc").GetInt32());
        sm2.GetProperty("fileReductionPercentage").GetDouble().ShouldBe(source.GetProperty("comparison").GetProperty("fileReductionPercentage").GetDouble());
        sm2.GetProperty("locReductionPercentage").GetDouble().ShouldBe(source.GetProperty("comparison").GetProperty("locReductionPercentage").GetDouble());
        sm2.GetProperty("oq2Status").GetString().ShouldBe(source.GetProperty("oq2Status").GetString());
        sm2.GetProperty("targetStatus").GetString().ShouldBe("unconfirmed-estimate-only");
    }

    /// <summary>The report reconciled final behavior, shape, removal, suite continuity and coupling facts to Stories 5.1 and 5.2.</summary>
    [Fact]
    public void BehaviorPreservationAndRemovedTestFactsShouldMatchSourceArtifacts()
    {
        using JsonDocument reportDoc = LoadStoryArtifact();
        using JsonDocument finalDoc = LoadEvidenceArtifact(FinalConformanceFileName);
        using JsonDocument ledgerDoc = LoadEvidenceArtifact(RemovedTestLedgerFileName);

        JsonElement behavior = reportDoc.RootElement.GetProperty("behaviorPreservation");
        JsonElement finalConformance = finalDoc.RootElement.GetProperty("conformanceRun");
        JsonElement finalContractDiff = finalDoc.RootElement.GetProperty("contractShapeDiff");

        behavior.GetProperty("story51").GetProperty("status").GetString().ShouldBe(finalDoc.RootElement.GetProperty("status").GetString());
        behavior.GetProperty("story51").GetProperty("conformance").GetProperty("total").GetInt32().ShouldBe(finalConformance.GetProperty("total").GetInt32());
        behavior.GetProperty("story51").GetProperty("conformance").GetProperty("passed").GetInt32().ShouldBe(finalConformance.GetProperty("passed").GetInt32());
        behavior.GetProperty("story51").GetProperty("releaseGateSuiteClassCount").GetInt32().ShouldBe(finalConformance.GetProperty("suiteClassCount").GetInt32());
        behavior.GetProperty("story51").GetProperty("contractShape").GetProperty("baselineTypeCount").GetInt32().ShouldBe(finalContractDiff.GetProperty("baselineTypeCount").GetInt32());
        behavior.GetProperty("story51").GetProperty("contractShape").GetProperty("finalTypeCount").GetInt32().ShouldBe(finalContractDiff.GetProperty("finalTypeCount").GetInt32());
        behavior.GetProperty("story51").GetProperty("contractShape").GetProperty("diffStatus").GetString().ShouldBe("empty");
        behavior.GetProperty("story51").GetProperty("contractShape").GetProperty("baselineGitDiff").GetString().ShouldBe("empty");

        JsonElement ledger = reportDoc.RootElement.GetProperty("removedTestLedger");
        JsonElement sourceValidation = ledgerDoc.RootElement.GetProperty("validation");
        JsonElement sourceContinuity = ledgerDoc.RootElement.GetProperty("conformanceSuiteContinuity");

        ledger.GetProperty("status").GetString().ShouldBe(ledgerDoc.RootElement.GetProperty("status").GetString());
        ledger.GetProperty("actualDeadPlumbingRemovalCount").GetInt32().ShouldBe(sourceValidation.GetProperty("actualRemovalCount").GetInt32());
        ledger.GetProperty("currentConformance").GetProperty("total").GetInt32().ShouldBe(sourceValidation.GetProperty("fullConformance").GetProperty("total").GetInt32());
        ledger.GetProperty("currentConformance").GetProperty("passed").GetInt32().ShouldBe(sourceValidation.GetProperty("fullConformance").GetProperty("passed").GetInt32());
        ledger.GetProperty("releaseGateSuiteClassCount").GetInt32().ShouldBe(sourceContinuity.GetProperty("currentVerification").GetProperty("suiteClassCount").GetInt32());
        ledger.GetProperty("releaseGateSuiteMissing").GetArrayLength().ShouldBe(0);
        ledger.GetProperty("residualCoupling").GetProperty("decision").GetString().ShouldBe("retain-residual-coupling");
    }

    /// <summary>Required risks and signable fields remained pending and unsigned without unsupported assurance claims.</summary>
    [Fact]
    public void ResidualRisksAndAttestationShouldBeSignableButUnsigned()
    {
        using JsonDocument doc = LoadStoryArtifact();
        JsonElement root = doc.RootElement;
        JsonElement risks = root.GetProperty("residualRisks");

        string[] riskIds = risks
            .EnumerateArray()
            .Select(risk => risk.GetProperty("id").GetString() ?? string.Empty)
            .ToArray();

        foreach (string requiredRiskId in RequiredResidualRiskIds)
        {
            riskIds.ShouldContain(requiredRiskId);
        }

        foreach (JsonElement risk in risks.EnumerateArray())
        {
            risk.GetProperty("status").GetString().ShouldNotBeNullOrWhiteSpace();
            risk.GetProperty("owner").GetString().ShouldNotBeNullOrWhiteSpace();
            risk.GetProperty("decision").GetString().ShouldNotBeNullOrWhiteSpace();
            risk.GetProperty("evidence").GetArrayLength().ShouldBeGreaterThan(0);
            (risk.TryGetProperty("requiredBefore", out _) || risk.TryGetProperty("acceptedBy", out _)).ShouldBeTrue();
        }

        JsonElement attestation = root.GetProperty("attestation");
        attestation.GetProperty("signatureStatus").GetString().ShouldBe("ready-for-signature");
        attestation.GetProperty("decision").GetString().ShouldBe("pending");
        attestation.GetProperty("signablePayloadHash").GetString().ShouldNotBeNullOrWhiteSpace();
        attestation.GetProperty("evidenceBundle").GetArrayLength().ShouldBeGreaterThan(0);
        attestation.GetProperty("signer").ValueKind.ShouldBe(JsonValueKind.Null);
        attestation.GetProperty("signedAtUtc").ValueKind.ShouldBe(JsonValueKind.Null);
        attestation.GetProperty("approvalReference").ValueKind.ShouldBe(JsonValueKind.Null);

        attestation.GetProperty("signatureStatus").GetString().ShouldNotBe("signed");
        JsonElement decisionFields = attestation.GetProperty("decisionFields");
        decisionFields.GetProperty("releaseOwnerDecision").GetString().ShouldBe("pending");
        decisionFields.GetProperty("residualRiskAcceptance").GetString().ShouldBe("pending");
        decisionFields.GetProperty("platformControlDependencyAcknowledgement").GetString().ShouldBe("pending");
        decisionFields.GetProperty("notes").ValueKind.ShouldBe(JsonValueKind.Null);

        string statement = attestation.GetProperty("statement").GetString() ?? string.Empty;
        statement.ShouldNotContain("CISO sign-off", Case.Insensitive);
        statement.ShouldNotContain("SOC2", Case.Insensitive);
        statement.ShouldNotContain("ISO 27001 attestation", Case.Insensitive);
        statement.ShouldNotContain("pen-test approval", Case.Insensitive);
    }

    /// <summary>The recorded Git diff matched the exact intended evidence files and excluded gitlinks.</summary>
    [Fact]
    public void FinalDiffShouldMatchIntendedEvidenceBoundaryAndExcludeSubmoduleGitlinks()
    {
        using JsonDocument doc = LoadStoryArtifact();
        JsonElement root = doc.RootElement;
        JsonElement finalDiffBoundary = root.GetProperty("validation").GetProperty("finalDiffBoundary");
        string baselineCommit = finalDiffBoundary.GetProperty("baselineCommit").GetString() ?? string.Empty;
        string storyDoneCommit = finalDiffBoundary.GetProperty("storyDoneCommit").GetString() ?? string.Empty;
        string[] expectedChangedFiles = finalDiffBoundary
            .GetProperty("expectedChangedFiles")
            .EnumerateArray()
            .Select(path => path.GetString() ?? string.Empty)
            .OrderBy(static path => path, StringComparer.Ordinal)
            .ToArray();

        AssertCommitIdentity(baselineCommit, nameof(baselineCommit));
        AssertCommitIdentity(storyDoneCommit, nameof(storyDoneCommit));

        // The recorded boundary is historical. A shallow or partial clone cannot resolve it, and missing
        // history must not be reported as a boundary violation — but it must also not be reported as a
        // pass. Skipping keeps an unverified run visibly distinct from a verified one.
        if (!GitRevisionIsAvailable(baselineCommit) || !GitRevisionIsAvailable(storyDoneCommit))
        {
            Assert.Skip(
                $"Cannot verify the recorded evidence boundary: history for {baselineCommit}..{storyDoneCommit} is unavailable in this clone (shallow, partial, or non-repository checkout).");
        }

        var ledger = new AssertionLedger();
        GitFact<IReadOnlyList<GitDiffEntry>> diff = ReadGitDiff(baselineCommit, storyDoneCommit);
        BoundaryAssertions.HistoryAvailable(ledger, "final-diff:history", diff).ShouldBeTrue(diff.Message);
        BoundaryAssertions.ChangedPaths(ledger, "final-diff:changed-paths", expectedChangedFiles, diff).ShouldBeTrue();
        BoundaryAssertions.NoGitlinks(ledger, "final-diff:no-gitlinks", diff).ShouldBeTrue();
        ledger.Evaluate().Passed.ShouldBeTrue();
    }

    /// <summary>Report strings excluded forbidden generated, build and machine-local evidence references.</summary>
    [Fact]
    public void EvidenceShouldNotUseBuildArtifactsGeneratedOutputOrLocalPathsAsSourceOfTruth()
    {
        using JsonDocument doc = LoadStoryArtifact();
        List<(string Path, string Value)> strings = [];
        CollectStringValues(doc.RootElement, "$", strings);

        foreach ((string path, string value) in strings)
        {
            value.ShouldNotContain("/home/", Case.Insensitive, $"Evidence value at {path} must not cite a local absolute path.");
            value.ShouldNotContain("/tmp/", Case.Insensitive, $"Evidence value at {path} must not cite a local temporary path.");
            value.ShouldNotContain("C:\\", Case.Insensitive, $"Evidence value at {path} must not cite a local drive path.");
            value.ShouldNotContain("D:\\", Case.Insensitive, $"Evidence value at {path} must not cite a local drive path.");
            value.ShouldNotContain("obj/", Case.Insensitive, $"Evidence value at {path} must not cite build output as source-of-truth evidence.");
            value.ShouldNotContain("/generated/", Case.Insensitive, $"Evidence value at {path} must not cite generated output as source-of-truth evidence.");
            value.ShouldNotContain("mutable working", Case.Insensitive, $"Evidence value at {path} must not cite mutable working directories as source-of-truth evidence.");

            if (!path.EndsWith(".command", StringComparison.Ordinal)
                && !path.EndsWith(".fallbackCommand", StringComparison.Ordinal))
            {
                value.ShouldNotContain("bin/", Case.Insensitive, $"Only validation command strings may cite a bin/ executable fallback.");
            }
        }

        string markdown = LoadMarkdownArtifact();
        markdown.ShouldNotContain("/home/", Case.Insensitive);
        markdown.ShouldNotContain("/tmp/", Case.Insensitive);
        markdown.ShouldNotContain("obj/", Case.Insensitive);
        markdown.ShouldNotContain("/generated/", Case.Insensitive);
    }

    private static JsonDocument LoadStoryArtifact()
    {
        string path = Path.Combine(ReleaseEvidenceDirectory(), JsonArtifactFileName);
        File.Exists(path).ShouldBeTrue($"Expected Story 5.3 JSON artifact at '{path}'.");
        return JsonDocument.Parse(RepositoryLocator.ReadAllText(path));
    }

    private static JsonDocument LoadEvidenceArtifact(string fileName)
        => JsonDocument.Parse(RepositoryLocator.ReadAllText(Path.Combine(ReleaseEvidenceDirectory(), fileName)));

    private static string LoadMarkdownArtifact()
    {
        string path = Path.Combine(ReleaseEvidenceDirectory(), MarkdownArtifactFileName);
        File.Exists(path).ShouldBeTrue($"Expected Story 5.3 Markdown artifact at '{path}'.");
        return RepositoryLocator.ReadAllText(path);
    }

    private static string ReleaseEvidenceDirectory()
        => Path.Combine(FindRepositoryRoot(), "docs", "release-evidence");

    private static string FindRepositoryRoot()
        => RepositoryLocator.FindRepositoryRoot();

    /// <summary>
    /// Normalizes a declared repository-relative path, collapsing interior '.', '..', and '//' segments so a
    /// spelling difference cannot move an artifact out of the signed-evidence strictness branch.
    /// </summary>
    private static string NormalizeRepositoryRelativePath(string path)
    {
        string replaced = path.Replace('\\', '/').Trim().TrimStart('/');
        List<string> segments = [];
        foreach (string segment in replaced.Split('/', StringSplitOptions.RemoveEmptyEntries))
        {
            if (segment == ".")
            {
                continue;
            }

            if (segment == "..")
            {
                if (segments.Count > 0 && segments[^1] != "..")
                {
                    segments.RemoveAt(segments.Count - 1);
                }
                else
                {
                    segments.Add("..");
                }

                continue;
            }

            segments.Add(segment);
        }

        return string.Join('/', segments);
    }

    private static string ResolveArchivedSourceArtifactPath(string path)
    {
        string normalized = NormalizeRepositoryRelativePath(path);
        return string.Equals(normalized, ArchivedLegacyPrdSourcePath, StringComparison.Ordinal)
            ? ArchivedLegacyPrdPath
            : string.Equals(normalized, "_bmad-output/planning-artifacts/architecture.md", StringComparison.Ordinal)
                ? "_bmad-output/initiative-conversations/architecture-conversations/architecture-conversations.md"
                : path;
    }

    private static string ComputeFileSha256(string path)
        => EvidenceManifest.HashFile(path);

    private static string ComputeFileSha256(string path, string root)
        => EvidenceManifest.HashFile(path, root);

    private static void AssertCommitIdentity(string commit, string name)
    {
        commit.ShouldNotBeNullOrWhiteSpace($"{name} must be recorded.");
        commit.Length.ShouldBe(40, $"{name} must be a full 40-character commit id so it cannot resolve ambiguously.");
        commit.ShouldAllBe(character => Uri.IsHexDigit(character));
    }

    private static string DeclaredV1SourceCommit()
    {
        using JsonDocument decisionDoc = LoadEvidenceArtifact(ReleaseOwnerDecisionFileName);
        string commit = decisionDoc.RootElement
            .GetProperty("sourceAttestation")
            .GetProperty("sourceCommit")
            .GetString() ?? string.Empty;

        AssertCommitIdentity(commit, "The signed release-owner decision source commit");
        return commit;
    }

    private static GitFact<IReadOnlyList<GitDiffEntry>> ReadGitDiff(string baselineCommit, string storyDoneCommit)
        => new GitFacts().ReadDiffAsync(FindRepositoryRoot(), baselineCommit, storyDoneCommit).GetAwaiter().GetResult();

    private static bool GitRevisionIsAvailable(string revision)
    {
        GitFact<string> fact = new GitFacts().ResolveRevisionAsync(FindRepositoryRoot(), revision).GetAwaiter().GetResult();
        if (fact.IsSuccess)
        {
            return true;
        }

        if (string.Equals(fact.Code, "HISTORY_UNAVAILABLE", StringComparison.Ordinal))
        {
            return false;
        }

        fact.IsSuccess.ShouldBeTrue($"Unexpected Git revision failure for '{revision}': {fact.Code}: {fact.Message}");
        return false;
    }

    private static void ValidatePinnedDecisionDigests(
        string releaseOwnerDecisionPath,
        string oqTwoDecisionPath,
        string? owningRoot = null)
    {
        string root = owningRoot ?? FindRepositoryRoot();
        ComputeFileSha256(releaseOwnerDecisionPath, root)
            .ShouldBe(ReleaseOwnerDecisionSha256, "The signed release-owner decision must remain byte-identical to the pinned record.");
        ComputeFileSha256(oqTwoDecisionPath, root)
            .ShouldBe(OqTwoDecisionSha256, "The OQ-2 target-interpretation decision must remain byte-identical to the pinned record.");
    }

    private static void ValidateDriftedSourceArtifact(
        string root,
        string path,
        string resolvedPath,
        string currentSha256,
        string expectedSha256,
        IReadOnlyList<string> allowlist,
        HashSet<string> verifiedSupersessions)
    {
        // Current-content equality is the default for every declared artifact. Only an explicitly
        // reviewed supersession may drift, and only to its content at the signed source identity.
        // Signed release evidence can never appear in that list.
        var ledger = new AssertionLedger();
        BoundaryAssertions.SignedEvidenceIsNotAllowlisted(ledger, "drifted", root, [path, resolvedPath])
            .ShouldBeTrue($"Signed release evidence '{path}' must remain byte-identical to the signed v1 manifest.");
        ledger.Evaluate().Passed.ShouldBeTrue();

        string normalizedPath = NormalizeRepositoryRelativePath(path);
        allowlist.ShouldContain(
            normalizedPath,
            $"Source artifact '{path}' drifted from the signed v1 manifest but is not a reviewed supersession. Add it to SupersededByCorrectiveAuthority only with recorded corrective authority.");

        // Name-based exceptions do not authorize a new replacement at the same path.
        ValidateReplacement(resolvedPath, currentSha256);
        TryReadGitBlobSha256(SignedV1SourceCommit, path, out string historicalSha256).ShouldBeTrue(
            $"Superseded source artifact '{path}' must exist at signed source commit {SignedV1SourceCommit}.");
        historicalSha256.ShouldBe(
            expectedSha256,
            $"Superseded source artifact '{path}' must match the signed v1 manifest hash at commit {SignedV1SourceCommit}.");
        verifiedSupersessions.Add(normalizedPath).ShouldBeTrue($"Duplicate supersession entry '{normalizedPath}'.");
    }

    private static void ValidateSupersessionVerificationCompleteness(
        IReadOnlySet<string> verifiedSupersessions,
        IReadOnlyList<string> allowlist)
    {
        // A run that verified nothing against history must not look like a run that verified everything.
        HashSet<string> expected = allowlist.Select(NormalizeRepositoryRelativePath).ToHashSet(StringComparer.Ordinal);
        verifiedSupersessions.SetEquals(expected).ShouldBeTrue(
            "Every reviewed supersession must actually be verified against the signed source commit.");
    }

    private static void ValidateSupersessionAllowlist(string root, IReadOnlyList<string> allowlist)
    {
        allowlist.Count.ShouldBeLessThanOrEqualTo(
            4,
            "The supersession allowlist is a reviewed exception list, not a general escape hatch.");

        string[] resolvedEntries = allowlist.Select(ResolveArchivedSourceArtifactPath).ToArray();
        var ledger = new AssertionLedger();
        BoundaryAssertions.SignedEvidenceIsNotAllowlisted(ledger, "signed-raw", root, allowlist).ShouldBeTrue();
        BoundaryAssertions.SignedEvidenceIsNotAllowlisted(ledger, "signed-resolved", root, resolvedEntries).ShouldBeTrue();
        ledger.Evaluate().Passed.ShouldBeTrue();

        foreach (string path in allowlist)
        {
            path.ShouldBe(NormalizeRepositoryRelativePath(path), "Allowlist entries must already be normalized.");
            string resolved = ResolveArchivedSourceArtifactPath(path);
            GitFact<string> contained = RepositoryLocator.ResolveContainedPath(root, resolved);
            contained.IsSuccess.ShouldBeTrue($"Allowlisted supersession '{path}' must stay contained: {contained.Code}: {contained.Message}");
            File.Exists(contained.Value!).ShouldBeTrue($"Allowlisted supersession '{path}' must exist at '{resolved}'.");
        }
    }

    private static void ValidateLocalModeWrappers(string root)
    {
        TryReadGitBlobSha256In(root, ReviewEvidence.ModeProbeRevision, ReviewEvidence.ModeProbeSymlinkPath, out _).ShouldBeFalse();
        TryReadGitBlobSha256In(root, ReviewEvidence.ModeProbeRevision, ReviewEvidence.ModeProbeGitlinkPath, out _).ShouldBeFalse();
        TryReadGitBlobSha256In(root, ReviewEvidence.ModeProbeRevision, ReviewEvidence.ModeProbeRegularPath, out string regularSha).ShouldBeTrue();
        ReviewEvidence.IsLowercaseSha256(regularSha).ShouldBeTrue();

        Should.Throw<ShouldAssertException>(() => ValidateSignedSource(ReviewEvidence.ModeProbeSymlinkPath, regularSha, ReviewEvidence.ModeProbeRevision));
        Should.Throw<ShouldAssertException>(() => ValidateSignedSource(ReviewEvidence.ModeProbeGitlinkPath, regularSha, ReviewEvidence.ModeProbeRevision));
        ValidateSignedSource(ReviewEvidence.ModeProbeRegularPath, regularSha, ReviewEvidence.ModeProbeRevision);

        Should.Throw<ShouldAssertException>(() => ValidateReplacement(ReviewEvidence.ModeProbeSymlinkPath, regularSha));
        Should.Throw<ShouldAssertException>(() => ValidateReplacement(ReviewEvidence.ModeProbeGitlinkPath, regularSha));
        ValidateReplacement(ReviewEvidence.ModeProbeRegularPath, regularSha);
    }

    private static void ValidateReplacement(string resolvedPath, string digest)
    {
        EvidenceManifest.HashBytes(ReviewEvidence.Blob(resolvedPath, ReviewEvidence.ModeProbeRevision)).ShouldBe(digest, resolvedPath);
    }

    private static void ValidateSignedSource(string path, string digest, string revision = SignedV1SourceCommit)
    {
        path.ShouldNotContain("\\");
        path.IndexOfAny(['*', '?', '[']).ShouldBe(-1, $"Glob characters are forbidden in signed source path '{path}'.");
        RepositoryLocator.ResolveContainedPath(FindRepositoryRoot(), path).IsSuccess.ShouldBeTrue(path);
        EvidenceManifest.HashBytes(ReviewEvidence.Blob(path, revision)).ShouldBe(digest, path);
    }

    /// <summary>Checks path escapes, digest substitution, nonregular blobs, decision pins, absence guards and supersession gates.</summary>
    [Fact]
    public void SignedManifestShouldRejectTampering()
    {
        string root = FindRepositoryRoot();
        using JsonDocument report = LoadStoryArtifact();
        JsonElement row = report.RootElement.GetProperty("sourceArtifacts")[0];
        string validPath = row.GetProperty("path").GetString()!;
        string validSha = row.GetProperty("sha256").GetString()!;

        // Signed source hash and path-escape guards (traversal, backslash, absolute, glob).
        Should.Throw<ShouldAssertException>(() => ValidateSignedSource(validPath, new string('0', 64)));
        Should.Throw<ShouldAssertException>(() => ValidateSignedSource("../escape", validSha));
        Should.Throw<ShouldAssertException>(() => ValidateSignedSource(@"docs\release-evidence\file.json", validSha));
        Should.Throw<ShouldAssertException>(() => ValidateSignedSource("/etc/passwd", validSha));
        Should.Throw<ShouldAssertException>(() => ValidateSignedSource("docs/release-evidence/*.json", validSha));
        Should.Throw<ShouldAssertException>(() => ValidateReplacement("docs/domain-module-authoring-template.md", new string('0', 64)));

        // Nonregular blob wrappers (F5).
        ValidateLocalModeWrappers(root);

        // Row 102 drifted-artifact gate: unauthorized non-signed drift, signed-evidence drift, and incomplete verification.
        Should.Throw<ShouldAssertException>(() => ValidateDriftedSourceArtifact(
            root,
            "docs/runbooks/current-change-validation.md",
            "docs/runbooks/current-change-validation.md",
            new string('0', 64),
            new string('1', 64),
            SupersededByCorrectiveAuthority,
            new HashSet<string>(StringComparer.Ordinal)));
        Should.Throw<ShouldAssertException>(() => ValidateDriftedSourceArtifact(
            root,
            "docs/./release-evidence/" + JsonArtifactFileName,
            SignedEvidenceDirectory + JsonArtifactFileName,
            new string('0', 64),
            new string('1', 64),
            [SignedEvidenceDirectory + JsonArtifactFileName],
            new HashSet<string>(StringComparer.Ordinal)));
        Should.Throw<ShouldAssertException>(() => ValidateSupersessionVerificationCompleteness(
            new HashSet<string>(StringComparer.Ordinal) { SupersededByCorrectiveAuthority[0] },
            SupersededByCorrectiveAuthority));

        // Row 103 allowlist gate: >4 entries, signed evidence, glob, unnormalized, missing file.
        Should.Throw<ShouldAssertException>(() => ValidateSupersessionAllowlist(
            root,
            ["a", "b", "c", "d", "e"]));
        Should.Throw<ShouldAssertException>(() => ValidateSupersessionAllowlist(
            root,
            [SignedEvidenceDirectory + JsonArtifactFileName]));
        Should.Throw<ShouldAssertException>(() => ValidateSupersessionAllowlist(
            root,
            ["docs/release-evidence"]));
        Should.Throw<ShouldAssertException>(() => ValidateSupersessionAllowlist(
            root,
            ["docs/./release-evidence/" + JsonArtifactFileName]));
        Should.Throw<ShouldAssertException>(() => ValidateSupersessionAllowlist(
            root,
            ["docs/*.md"]));
        Should.Throw<ShouldAssertException>(() => ValidateSupersessionAllowlist(
            root,
            ["./docs/domain-module-authoring-template.md"]));
        Should.Throw<ShouldAssertException>(() => ValidateSupersessionAllowlist(
            root,
            ["docs/does-not-exist-for-supersession-test.md"]));

        // Scratch-directory faults for row 97 decision digest tampering and F8/F10 vacated-path & symlink checks.
        DirectoryInfo scratch = ReleaseEvidenceArtifactCollection.CreateScratchDirectory();
        try
        {
            string scratchRoot = scratch.FullName;
            string evidenceDir = ReleaseEvidenceDirectory();
            string goodOwner = Path.Combine(scratchRoot, ReleaseOwnerDecisionFileName);
            string goodOq2 = Path.Combine(scratchRoot, OqTwoDecisionFileName);
            File.Copy(Path.Combine(evidenceDir, ReleaseOwnerDecisionFileName), goodOwner);
            File.Copy(Path.Combine(evidenceDir, OqTwoDecisionFileName), goodOq2);
            ValidatePinnedDecisionDigests(goodOwner, goodOq2, scratchRoot);

            string badOwner = Path.Combine(scratchRoot, "bad-owner.json");
            File.WriteAllText(badOwner, "{}");
            Should.Throw<ShouldAssertException>(() => ValidatePinnedDecisionDigests(badOwner, goodOq2, scratchRoot));

            string badOq2 = Path.Combine(scratchRoot, "bad-oq2.json");
            File.WriteAllText(badOq2, "{}");
            Should.Throw<ShouldAssertException>(() => ValidatePinnedDecisionDigests(goodOwner, badOq2, scratchRoot));

            // F8: AssertPathAbsent must pass when absent and fail for regular file, directory, dangling symlink, and directory symlink.
            ReviewEvidence.AssertPathAbsent(scratchRoot, "vacated/absent.md");

            Directory.CreateDirectory(Path.Combine(scratchRoot, "vacated"));
            File.WriteAllText(Path.Combine(scratchRoot, "vacated", "file.md"), "reappeared");
            Should.Throw<ShouldAssertException>(() => ReviewEvidence.AssertPathAbsent(scratchRoot, "vacated/file.md"));

            Directory.CreateDirectory(Path.Combine(scratchRoot, "vacated", "dir"));
            Should.Throw<ShouldAssertException>(() => ReviewEvidence.AssertPathAbsent(scratchRoot, "vacated/dir"));

            File.CreateSymbolicLink(Path.Combine(scratchRoot, "vacated", "dangling.md"), Path.Combine(scratchRoot, "does-not-exist"));
            Should.Throw<ShouldAssertException>(() => ReviewEvidence.AssertPathAbsent(scratchRoot, "vacated/dangling.md"));

            string targetDir = Path.Combine(scratchRoot, "real-dir");
            Directory.CreateDirectory(targetDir);
            Directory.CreateSymbolicLink(Path.Combine(scratchRoot, "vacated", "dir-link"), targetDir);
            Should.Throw<ShouldAssertException>(() => ReviewEvidence.AssertPathAbsent(scratchRoot, "vacated/dir-link"));

            // F10: Allowlist replacement symlink must be rejected.
            string targetFile = Path.Combine(scratchRoot, "real.md");
            File.WriteAllText(targetFile, "target");
            File.CreateSymbolicLink(Path.Combine(scratchRoot, "linked-replacement.md"), targetFile);
            Should.Throw<ShouldAssertException>(() => ValidateSupersessionAllowlist(scratchRoot, ["linked-replacement.md"]));
        }
        finally
        {
            scratch.Delete(recursive: true);
        }
    }

    private static bool TryReadGitBlobSha256(string revision, string repositoryRelativePath, out string sha256)
        => TryReadGitBlobSha256In(FindRepositoryRoot(), revision, repositoryRelativePath, out sha256);

    private static bool TryReadGitBlobSha256In(
        string repositoryRoot,
        string revision,
        string repositoryRelativePath,
        out string sha256)
    {
        GitFact<GitBlob> blob = new GitFacts().ReadRegularBlobAsync(repositoryRoot, revision, repositoryRelativePath).GetAwaiter().GetResult();
        sha256 = blob.Value?.Sha256 ?? string.Empty;
        return blob.IsSuccess;
    }

    private static void CollectStringValues(JsonElement element, string path, List<(string Path, string Value)> values)
    {
        switch (element.ValueKind)
        {
            case JsonValueKind.Object:
                foreach (JsonProperty property in element.EnumerateObject())
                {
                    CollectStringValues(property.Value, $"{path}.{property.Name}", values);
                }

                break;
            case JsonValueKind.Array:
                int index = 0;
                foreach (JsonElement item in element.EnumerateArray())
                {
                    CollectStringValues(item, $"{path}[{index}]", values);
                    index++;
                }

                break;
            case JsonValueKind.String:
                values.Add((path, element.GetString() ?? string.Empty));
                break;
        }
    }
}
