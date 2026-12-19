// <copyright file="ProjectionReadStorePopulationProofValidationTest.cs" company="ITANEO">
// Copyright (c) ITANEO. All rights reserved.
// Licensed under the MIT License.
// </copyright>

using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;

using Hexalith.Conversations.TestSupport;

namespace Hexalith.Conversations.Conformance.Tests;

/// <summary>
/// Mechanically validates the Story 6.2 production-boundary projection proof and its bound evidence.
/// </summary>
[Collection(ReleaseEvidenceArtifactCollection.Name)]
public sealed class ProjectionReadStorePopulationProofValidationTest
{
    private const string ProofJsonFileName = "projection-read-store-population-proof-v2.json";
    private const string ProofMarkdownFileName = "projection-read-store-population-proof-v2.md";
    private const string CurrentCrossTenantSuccessorFileName = "projection-read-store-population-story-6.4-v4.json";
    private const string CurrentCrossTenantSuccessorSha256 = "07adc5a15a7d4e0a1108a007d5ca65bfd4e17c0272c1f23a8fc83b0405245319";
    private const string HistoricalCrossTenantTest = "Hexalith.Conversations.Server.Tests.Projections.ConversationAsyncProjectionHandlerTest.CrossTenantEventShouldFailWithoutWritingEitherTenantScope";
    private const string CurrentCrossTenantTest = "Hexalith.Conversations.Server.Tests.Projections.ConversationAsyncProjectionHandlerTest.CrossTenantEventShouldFailWithOnlyAnAcceptedRoutePositionBarrier";
    private const string BaselineFileName = "sm-c2-hot-path-baseline-v1.json";
    private const string PostFileName = "sm-c2-hot-path-post-v1.json";
    // 856ee99 is the proof's last production/gitlink candidate. 850228f is a later evidence-only
    // finalization commit whose tree supplies the one test binding amended after that candidate.
    // They are separate roots of trust and must never be silently substituted for each other.
    private const string ProductionCandidateRevision = "856ee997cd35eb1d432fcb288a75a7b5bf3c5b58";
    private const string EvidenceFinalizationRevision = "850228fcbd99ea35005fb329100e930d83b222c1";
    private const string ProofRepositoryPath = "docs/release-evidence/projection-read-store-population-proof-v2.json";
    private const string BindingResolutionRepositoryPath = "docs/release-evidence/projection-read-store-population-proof-v2-binding-resolution.json";
    private const string BindingResolutionSha256 = "dec9b003f0ffb6550a15494c388548cb34adc3c25e4635e21651f50997638a0a";
    private const string TrxNamespaceUri = "http://microsoft.com/schemas/VisualStudio/TeamTest/2010";
    private const string BenchmarkTestName = "Hexalith.Conversations.IntegrationTests.Performance.SmC2HotPathBenchmark.FrozenWarmPathInventoryEmitsComparableRawSamples";

    private static readonly string[] ExpectedHotPaths = ["HP-APPEND", "HP-CREATE", "HP-LIST", "HP-OPEN"];

    // epic-6-authority-2026-07-31-v6 assigns each frozen row to exactly one gate and fixes the approved
    // cost ceilings for the ceiling-gated rows. Pinning both here keeps postP95 <= ceiling non-tautological.
    private static readonly string[] CeilingGatedHotPaths = ["HP-LIST", "HP-OPEN"];

    private static readonly Dictionary<string, double> ApprovedCostCeilingsMicroseconds = new(StringComparer.Ordinal)
    {
        ["HP-LIST"] = 3531.71181,
        ["HP-OPEN"] = 451.685905,
    };

    private static readonly string[] RecordedOnlyHotPaths = ["HP-APPEND", "HP-CREATE"];

    private static readonly string[] ExpectedTestBindingPaths =
    [
        "tests/Hexalith.Conversations.AppHost.Tests/ConversationsAppHostRuntimeBoundaryTest.cs",
        "tests/Hexalith.Conversations.AppHost.Tests/ConversationsAppHostTopologyTest.cs",
        "tests/Hexalith.Conversations.AppHost.Tests/Hexalith.Conversations.AppHost.Tests.csproj",
        "tests/Hexalith.Conversations.Conformance.Tests/ConsumePromoteKeepInventoryValidationTest.cs",
        "tests/Hexalith.Conversations.Conformance.Tests/ProjectionReadStorePopulationProofValidationTest.cs",
        "tests/Hexalith.Conversations.Conformance.Tests/SmC2BaselineReconstructionValidationTest.cs",
        "tests/Hexalith.Conversations.IntegrationTests/Performance/SmC2HotPathBenchmark.cs",
        "tests/Hexalith.Conversations.IntegrationTests/Projections/ConversationGatewayLiveFixture.cs",
        "tests/Hexalith.Conversations.IntegrationTests/Projections/ConversationProjectionGatewayDispatchLiveTests.cs",
        "tests/Hexalith.Conversations.IntegrationTests/Projections/ConversationProjectionReadStorePopulationLiveTests.cs",
        "tests/Hexalith.Conversations.Server.Tests/Projections/ConversationAsyncProjectionHandlerTest.cs",
        "tests/Hexalith.Conversations.Server.Tests/Projections/ConversationProjectionDurableEventCoverageTest.cs",
        "tests/Hexalith.Conversations.Server.Tests/Projections/ConversationProjectionHandlerTest.cs",
        "tests/Hexalith.Conversations.Server.Tests/Projections/ConversationProjectionReadModelPersistenceTest.cs",
        "tests/Hexalith.Conversations.Server.Tests/Projections/ConversationProjectionReadServiceTest.cs",
        "tests/Hexalith.Conversations.Server.Tests/Projections/ConversationProjectionReadStoreFailClosedTest.cs",
        "tests/Hexalith.Conversations.Server.Tests/Projections/ProjectionIndexSnapshotTestExtensions.cs",
    ];

    /// <summary>The proof bound route and key templates, append, duplicate, partial retry, outage, cross-tenant isolation, deletion, replay and candidate boundaries.</summary>
    [Fact]
    public void ProofShouldBindExactProductionRouteKeysAndBoundedOutcomes()
    {
        using JsonDocument proofDocument = LoadEvidence(ProofJsonFileName);
        JsonElement proof = proofDocument.RootElement;
        RequireProjectionRuns(includeRecovery: true);
        JsonElement boundary = ValidateRouteAndKeys(proof);
        Dictionary<string, JsonElement> scenarios = proof.GetProperty("dispatchEvidence")
            .EnumerateArray()
            .ToDictionary(element => element.GetProperty("scenario").GetString()!, StringComparer.Ordinal);
        scenarios.Keys.Order(StringComparer.Ordinal).ShouldBe(
        [
            "accepted-append",
            "cross-tenant-input",
            "derived-state-deletion",
            "full-replay",
            "second-write-failure",
            "second-write-retry",
            "stable-duplicate",
            "unavailable-store",
        ]);
        scenarios["accepted-append"].GetProperty("handlerStatus").GetString().ShouldBe("Completed");
        scenarios["accepted-append"].GetProperty("reasonCode").GetString().ShouldBe("None");
        scenarios["accepted-append"].GetProperty("detailWrites").GetInt32().ShouldBe(1);
        scenarios["accepted-append"].GetProperty("tenantIndexRows").GetInt32().ShouldBe(1);
        scenarios["accepted-append"].GetProperty("detailQueryState").GetString().ShouldBe("Current");
        scenarios["accepted-append"].GetProperty("listQueryState").GetString().ShouldBe("Current");
        scenarios["accepted-append"].GetProperty("detailLastAppliedEventPosition").GetInt64().ShouldBe(1);
        scenarios["accepted-append"].GetProperty("listLastAppliedEventPosition").GetInt64().ShouldBe(1);
        scenarios["stable-duplicate"].GetProperty("tenantIndexRows").GetInt32().ShouldBe(1);
        scenarios["stable-duplicate"].GetProperty("handlerStatus").GetString().ShouldBe("Completed");
        scenarios["stable-duplicate"].GetProperty("reasonCode").GetString().ShouldBe("None");
        scenarios["stable-duplicate"].GetProperty("detailWrites").GetInt32().ShouldBe(1);
        scenarios["stable-duplicate"].GetProperty("detailQueryState").GetString().ShouldBe("Current");
        scenarios["stable-duplicate"].GetProperty("listQueryState").GetString().ShouldBe("Current");
        scenarios["second-write-failure"].GetProperty("handlerStatus").GetString().ShouldBe("Retryable");
        scenarios["second-write-failure"].GetProperty("reasonCode").GetString().ShouldBe("PartialRetry");
        scenarios["second-write-failure"].GetProperty("falseCurrentObserved").GetBoolean().ShouldBeFalse();
        scenarios["second-write-failure"].GetProperty("detailQueryState").GetString().ShouldBe("Rebuilding");
        scenarios["second-write-failure"].GetProperty("listQueryState").GetString().ShouldBe("Rebuilding");
        scenarios["second-write-retry"].GetProperty("handlerStatus").GetString().ShouldBe("Completed");
        scenarios["second-write-retry"].GetProperty("reasonCode").GetString().ShouldBe("None");
        scenarios["second-write-retry"].GetProperty("tenantIndexRows").GetInt32().ShouldBe(1);
        scenarios["second-write-retry"].GetProperty("detailQueryState").GetString().ShouldBe("Current");
        scenarios["second-write-retry"].GetProperty("listQueryState").GetString().ShouldBe("Current");
        scenarios["unavailable-store"].GetProperty("handlerStatus").GetString().ShouldBe("Indeterminate");
        scenarios["unavailable-store"].GetProperty("rawStorageDetailExposed").GetBoolean().ShouldBeFalse();
        scenarios["unavailable-store"].GetProperty("reasonCode").GetString().ShouldBe("HandlerFailure");
        scenarios["cross-tenant-input"].GetProperty("writes").GetInt32().ShouldBe(0);
        scenarios["cross-tenant-input"].GetProperty("handlerStatus").GetString().ShouldBe("Failed");
        scenarios["cross-tenant-input"].GetProperty("reasonCode").GetString().ShouldBe("HandlerFailure");
        scenarios["cross-tenant-input"].GetProperty("leakageObserved").GetBoolean().ShouldBeFalse();
        // These are the historical v2 claims. The current runs above require Unavailable after index loss,
        // then Rebuilding for the list and Current for the detail after single-stream replay (AD-7).
        scenarios["derived-state-deletion"].GetProperty("detailQueryState").GetString().ShouldBe("non-current");
        scenarios["derived-state-deletion"].GetProperty("listQueryState").GetString().ShouldBe("Current");
        scenarios["derived-state-deletion"].GetProperty("queryTimeBackfillObserved").GetBoolean().ShouldBeFalse();
        scenarios["full-replay"].GetProperty("handlerStatus").GetString().ShouldBe("Completed");
        scenarios["full-replay"].GetProperty("reasonCode").GetString().ShouldBe("None");
        scenarios["full-replay"].GetProperty("batchOperationCount").GetInt32().ShouldBe(3);
        scenarios["full-replay"].GetProperty("restoredDispatchLedgerKey").GetString()
            .ShouldBe(boundary.GetProperty("dispatchLedgerKey").GetString());
        scenarios["full-replay"].GetProperty("detailQueryState").GetString().ShouldBe("Current");
        scenarios["full-replay"].GetProperty("listQueryState").GetString().ShouldBe("Current");
        scenarios["full-replay"].GetProperty("queryResultsEquivalentToPreDeletion").GetBoolean().ShouldBeTrue();

        JsonElement hosting = proof.GetProperty("hostingEvidence");
        hosting.GetProperty("isPackable").GetBoolean().ShouldBeFalse();
        hosting.GetProperty("isPublishable").GetBoolean().ShouldBeFalse();
        hosting.GetProperty("projectResources").EnumerateArray().Select(value => value.GetString()).ShouldBe(
            ["conversations", "conversations-admin-web", "eventstore"]);
        hosting.GetProperty("conversationsServiceDefaultsRemoved").GetBoolean().ShouldBeTrue();

        JsonElement promotion = proof.GetProperty("eventStorePromotion");
        // Derived from the repository, not pinned to a literal. A hardcoded commit here had to be
        // hand-edited on every legitimate re-anchor, which makes it a change detector rather than a guard
        // and puts the artifact and the guard out of step by default (pass-10 review).
        promotion.GetProperty("commit").GetString()
            .ShouldBe(
                Git("rev-parse", $"{proof.GetProperty("sourceBoundary").GetProperty("candidate").GetString()}:references/Hexalith.EventStore"),
                "the recorded EventStore promotion commit must be the gitlink committed at the evidence candidate");
        promotion.GetProperty("remoteContainsCommit").GetBoolean().ShouldBeTrue();
        GitIn("references/Hexalith.EventStore", "for-each-ref", "--contains", promotion.GetProperty("commit").GetString()!, "--format=%(refname)", "refs/remotes/")
            .ShouldNotBeNullOrWhiteSpace("the recorded EventStore commit must remain on a locally known remote-tracking ref");
        promotion.GetProperty("submoduleWorktreeClean").GetBoolean().ShouldBeTrue();
        promotion.GetProperty("requiredGitlinkMode").GetString().ShouldBe("160000");
        promotion.GetProperty("requiredUmbrellaGitlinkCommit").GetString().ShouldBe(
            promotion.GetProperty("commit").GetString());

        // The rebinding delta is explicit so the platform additions used by the final implementation
        // remain distinguishable from later unrelated submodule commits.
        JsonElement delta = promotion.GetProperty("promotedCapabilityDelta");
        delta.GetProperty("previouslyRecordedCommit").GetString().ShouldBe("4c63f5d3e8089a85891cdbf8d87ce82ee445354a");
        delta.GetProperty("currentCommit").GetString().ShouldBe(promotion.GetProperty("commit").GetString());
        delta.GetProperty("storyCapabilityCommit").GetString().ShouldBe("bb4c81d4eaf33521afc00bdfa634e1c2e790f796");
        delta.GetProperty("promotedCapabilityFilesChanged")
            .EnumerateArray()
            .Select(value => value.GetString())
            .Order(StringComparer.Ordinal)
            .ShouldBe(
            [
                "src/Hexalith.EventStore.DomainService/DomainProjectionDispatcher.cs",
                "src/Hexalith.EventStore.DomainService/EventStoreDomainServiceExtensions.cs",
                "src/Hexalith.EventStore.DomainService/IAsyncDomainProjectionReconciliationHandler.cs",
                "src/Hexalith.EventStore.Server/Projections/NamedProjectionDispatchCoordinator.cs",
            ]);

        JsonElement promotionGate = promotion.GetProperty("umbrellaMechanicalGate");
        promotionGate.GetProperty("schema").GetString().ShouldBe("submodule-promotion-gate/v1");
        promotionGate.GetProperty("result").GetString().ShouldBe("pass");
        promotionGate.GetProperty("baseline").GetString().ShouldBe("29def441408becfbbbdc5c59b9af14a7717cb21f");
        // Internal consistency rather than a pinned literal: the gate candidate and the source-boundary
        // candidate must describe the same revision, and RecordedPromotionCandidateShouldStillDescribeTheCurrentGitlinks
        // separately proves that historical candidate stays in HEAD ancestry with its recorded gitlinks intact.
        promotionGate.GetProperty("candidate").GetString()
            .ShouldBe(
                proof.GetProperty("sourceBoundary").GetProperty("candidate").GetString(),
                "the promotion gate and the source boundary must bind the same candidate revision");
        promotionGate.GetProperty("recordedGitlink").GetString().ShouldBe(promotion.GetProperty("commit").GetString());
        promotionGate.GetProperty("recordedMode").GetString().ShouldBe("160000");
        promotionGate.GetProperty("blockers").GetArrayLength().ShouldBe(0);
        promotionGate.GetProperty("warnings").GetArrayLength().ShouldBe(4);

        string[] declaredScope =
        [
            .. promotionGate.GetProperty("declaredScope")
                .EnumerateArray()
                .Select(entry => entry.GetProperty("path").GetString()!)
                .Order(StringComparer.Ordinal),
        ];
        declaredScope.ShouldBe(
            ["references/Hexalith.Builds", "references/Hexalith.EventStore", "references/Hexalith.Tenants"],
            "the approved scope expansion declares exactly three root gitlinks");
        promotionGate.GetProperty("declaredScope")
            .EnumerateArray()
            .ShouldAllBe(entry => entry.GetProperty("requireRemote").GetBoolean());

        string[] changedGitlinks =
        [
            .. promotionGate.GetProperty("changedGitlinks")
                .EnumerateArray()
                .Select(value => value.GetString()!)
                .Order(StringComparer.Ordinal),
        ];
        changedGitlinks.ShouldBe(
        [
            "references/Hexalith.AI.Tools",
            "references/Hexalith.Builds",
            "references/Hexalith.Commons",
            "references/Hexalith.EventStore",
            "references/Hexalith.FrontComposer",
            "references/Hexalith.Memories",
            "references/Hexalith.Tenants",
        ]);

        Dictionary<string, string> warnings = promotionGate.GetProperty("warnings")
            .EnumerateArray()
            .ToDictionary(
                warning => warning.GetProperty("path").GetString()!,
                warning => warning.GetProperty("code").GetString()!,
                StringComparer.Ordinal);
        warnings.ShouldBe(new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["references/Hexalith.AI.Tools"] = "UNDECLARED_GITLINK_CHANGE",
            ["references/Hexalith.Commons"] = "UNDECLARED_GITLINK_CHANGE",
            ["references/Hexalith.FrontComposer"] = "UNDECLARED_GITLINK_CHANGE",
            ["references/Hexalith.Memories"] = "UNDECLARED_GITLINK_CHANGE",
        });

        Dictionary<string, JsonElement> evaluatedByPath = promotionGate.GetProperty("evaluated")
            .EnumerateArray()
            .ToDictionary(entry => entry.GetProperty("path").GetString()!, StringComparer.Ordinal);
        evaluatedByPath.Keys.Order(StringComparer.Ordinal).ShouldBe(changedGitlinks);

        foreach ((string path, JsonElement evaluated) in evaluatedByPath)
        {
            evaluated.GetProperty("initialized").GetBoolean().ShouldBeTrue(path);
            evaluated.GetProperty("clean").GetBoolean().ShouldBeTrue(path);
            JsonElement remoteAvailable = evaluated.GetProperty("remoteAvailable");
            if (declaredScope.Contains(path, StringComparer.Ordinal))
            {
                remoteAvailable.GetBoolean().ShouldBeTrue(path);
                GitIn(path, "for-each-ref", "--contains", evaluated.GetProperty("recordedGitlink").GetString()!, "--format=%(refname)", "refs/remotes/")
                    .ShouldNotBeNullOrWhiteSpace($"{path} must contain the recorded commit on a locally known remote-tracking ref");
            }
            else
            {
                remoteAvailable.ValueKind.ShouldBe(JsonValueKind.Null, path);
            }

            evaluated.GetProperty("recordedMode").GetString().ShouldBe("160000", path);
            evaluated.GetProperty("recordedGitlink").GetString().ShouldBe(evaluated.GetProperty("head").GetString(), path);
        }
    }

    /// <summary>
    /// Re-derives the recorded promotion from its historical candidate Git object so successor work cannot rewrite history.
    /// </summary>
    /// <remarks>
    /// Verifies that the recorded historical candidate remains an ancestor of HEAD and that its committed tree
    /// still carries the recorded root gitlinks and EventStore commit pin.
    /// </remarks>
    [Fact]
    public void RecordedPromotionCandidateShouldStillDescribeTheCurrentGitlinks()
    {
        using JsonDocument proofDocument = LoadEvidence(ProofJsonFileName);
        JsonElement promotion = proofDocument.RootElement.GetProperty("eventStorePromotion");
        JsonElement promotionGate = promotion.GetProperty("umbrellaMechanicalGate");
        string candidate = promotionGate.GetProperty("candidate").GetString()!;

        GitExitCode("merge-base", "--is-ancestor", candidate, "HEAD")
            .ShouldBe(0, $"recorded candidate {candidate} must be an ancestor of HEAD");

        foreach (JsonElement evaluated in promotionGate.GetProperty("evaluated").EnumerateArray())
        {
            string path = evaluated.GetProperty("path").GetString()!;
            string recordedGitlink = evaluated.GetProperty("recordedGitlink").GetString()!;
            string treeEntry = Git("ls-tree", candidate, "--", path);
            Match match = Regex.Match(treeEntry, @"^160000 commit ([0-9a-f]{40})\t");
            match.Success.ShouldBeTrue($"{path} must resolve as a gitlink in recorded candidate {candidate}");
            match.Groups[1].Value.ShouldBe(recordedGitlink, path);
        }

        Git("rev-parse", $"{candidate}:references/Hexalith.EventStore")
            .ShouldBe(promotion.GetProperty("requiredUmbrellaGitlinkCommit").GetString());
    }

    /// <summary>
    /// Mechanically links the SM-C2 proof result to the frozen Story 6.2 completion record: because the
    /// archived Story 6.2 record at the accepted review commit carries <c>status: 'done'</c>, the bound
    /// proof must record <c>pass</c> and the legacy working-tree path must remain absent.
    /// </summary>
    [Fact]
    public void AFailingProofResultMustBlockStoryCompletion()
    {
        const string storyPath = "_bmad-output/implementation-artifacts/6-2-migrate-conversations-to-platform-owned-hosting.md";
        ReviewEvidence.AssertPathAbsent(FindRepositoryRoot(), storyPath);
        string story = Encoding.UTF8.GetString(ReviewEvidence.Blob(storyPath)).ReplaceLineEndings("\n");
        Match status = Regex.Match(story, "^status: '([a-z-]+)'$", RegexOptions.Multiline);
        status.Success.ShouldBeTrue("the Story 6.2 record must declare a frontmatter status");
        status.Groups[1].Value.ShouldBe("done", "the frozen Story 6.2 completion record must remain marked done");

        using JsonDocument proofDocument = LoadEvidence(ProofJsonFileName);
        proofDocument.RootElement.GetProperty("result").GetString().ShouldBe(
            "pass",
            "a completed Story 6.2 record may not carry a failing SM-C2 proof; regenerate the evidence with every hot path within the frozen threshold");
    }

    /// <summary>
    /// Asserts the ADR 0003 Verification 1-2 gateway lane is recorded as crossed, not narrowed.
    /// </summary>
    [Fact]
    public void GatewayBoundaryEvidenceShouldCrossTheCoordinatorAndTheDaprStateStore()
    {
        RequireProjectionRuns(includeRecovery: false);
        using JsonDocument proofDocument = LoadEvidence(ProofJsonFileName);
        JsonElement gateway = proofDocument.RootElement.GetProperty("gatewayBoundaryEvidence");

        // Task T2 allowed a named-owner justification that would have narrowed ADR 0003's own verification
        // wording. It was not taken, so the evidence must not read as though it were.
        gateway.GetProperty("resolution").GetString().ShouldBe("strengthened-fixture");
        gateway.GetProperty("residualGap").GetString().ShouldBe("none");
        gateway.GetProperty("satisfies").EnumerateArray().Select(value => value.GetString()).ShouldContain("ADR 0003 Verification 1");
        gateway.GetProperty("satisfies").EnumerateArray().Select(value => value.GetString()).ShouldContain("ADR 0003 Verification 2");

        gateway.GetProperty("deliveryDriver").GetString()
            .ShouldBe("Hexalith.EventStore.Server.Projections.IProjectionUpdateOrchestrator.UpdateProjectionAsync");
        string[] crossed = [.. gateway.GetProperty("componentsCrossed").EnumerateArray().Select(value => value.GetString()!)];
        crossed.ShouldContain("Hexalith.EventStore.Server.Projections.ProjectionUpdateOrchestrator");
        crossed.ShouldContain("Hexalith.EventStore.Server.Projections.NamedProjectionDispatchCoordinator");
        crossed.ShouldContain("Hexalith.Conversations.Server.Projections.ConversationAsyncProjectionHandler");

        JsonElement store = gateway.GetProperty("integrationStateStore");
        store.GetProperty("configuredReadModelStoreType").GetString()
            .ShouldBe("Hexalith.EventStore.Client.Projections.DaprReadModelStore");
        store.GetProperty("inMemoryFakeUsed").GetBoolean().ShouldBeFalse();
        store.GetProperty("componentName").GetString().ShouldBe("statestore");
        store.GetProperty("componentType").GetString().ShouldBe("state.redis");

        // A non-zero refresh interval would let UpdateProjectionAsync return without dispatching, so the
        // persistence assertions could pass against an empty store.
        gateway.GetProperty("immediateDelivery").GetProperty("projectionRefreshIntervalMs").GetInt32().ShouldBe(0);
        gateway.GetProperty("routeDiscovery").GetProperty("discoveredNamedProjectionType").GetString()
            .ShouldBe("conversation-read-model");

        ValidateGatewayScenarios(gateway);

        // AC5 is not satisfied by a skipped test.
        JsonElement run = gateway.GetProperty("run");
        run.GetProperty("passed").GetInt32().ShouldBe(2);
        run.GetProperty("failed").GetInt32().ShouldBe(0);
        run.GetProperty("skipped").GetInt32().ShouldBe(0);
    }

    /// <summary>AC5/6 dispatch and gateway claims resolved to actual passing machine-readable runs.</summary>
    [Fact]
    public void Ac5AndAc6ClaimsShouldBeBoundToPassingMachineReadableRuns()
    {
        using JsonDocument proofDocument = LoadEvidence(ProofJsonFileName);
        JsonElement proof = proofDocument.RootElement;
        Dictionary<string, XunitRun> runs = ValidateRunArtifacts(proof.GetProperty("runArtifacts"));

        foreach (JsonElement scenario in proof.GetProperty("dispatchEvidence").EnumerateArray())
        {
            AssertScenarioRunPassed(scenario, runs);
        }

        JsonElement gateway = proof.GetProperty("gatewayBoundaryEvidence");
        foreach (JsonElement scenario in gateway.GetProperty("scenarios").EnumerateArray())
        {
            AssertScenarioRunPassed(scenario, runs);
        }

        XunitRun gatewayRun = runs["gateway-boundary"];
        gateway.GetProperty("run").GetProperty("passed").GetInt32().ShouldBe(gatewayRun.Passed);
        gateway.GetProperty("run").GetProperty("failed").GetInt32().ShouldBe(gatewayRun.Failed);
        gateway.GetProperty("run").GetProperty("skipped").GetInt32().ShouldBe(gatewayRun.Skipped);
    }

    // Current executions supplement the frozen v2 and v4 runs. They cannot certify the
    // tenant-wide recovery reserved for Story 16.4.
    private static void RequireProjectionRuns(bool includeRecovery)
        => RequireProjectionRuns(
            Environment.GetEnvironmentVariable("CONFORMANCE_REVIEW_DIRECTORY"),
            Environment.GetEnvironmentVariable("CONFORMANCE_CANDIDATE_SHA256"),
            includeRecovery);

    private static void RequireProjectionRuns(string? review, string? candidate, bool includeRecovery)
    {
        const string gateway = "Hexalith.Conversations.IntegrationTests.Projections.ConversationProjectionGatewayDispatchLiveTests.";
        const string population = "Hexalith.Conversations.IntegrationTests.Projections.ConversationProjectionReadStorePopulationLiveTests.";
        const string handler = "Hexalith.Conversations.Server.Tests.Projections.ConversationAsyncProjectionHandlerTest.";
        review.ShouldNotBeNullOrWhiteSpace(
            "CONFORMANCE_REVIEW_DIRECTORY must be set to the absolute captured review directory produced by test_conformance_coverage.py --collect.");
        Path.IsPathRooted(review).ShouldBeTrue(
            "CONFORMANCE_REVIEW_DIRECTORY must be an absolute path to the captured review directory.");
        ReviewEvidence.IsLowercaseSha256(candidate).ShouldBeTrue(
            "CONFORMANCE_CANDIDATE_SHA256 must be a 64-character lowercase hexadecimal SHA-256 digest.");
        using JsonDocument bindings = JsonDocument.Parse(RepositoryLocator.ReadAllBytes(Path.Combine(review, "support.json"), review));
        JsonElement captures = bindings.RootElement;
        var integrations = new List<string>
        {
            gateway + "GatewayDeliveryShouldPopulateConfiguredStateStoreAndProductionQueries",
            gateway + "DuplicateGatewayDeliveryShouldConvergeWithoutChangingPersistedState",
            population + "ProductionDispatchShouldPopulateExactKeysAndCurrentDetailListQueries",
        };
        var server = new List<string>
        {
            handler + "AcceptedAppendShouldCompleteOnlyAfterBothExactKeysAreDurable",
            handler + "StableDuplicateShouldConvergeWithoutDuplicatingTheTenantIndex",
        };
        if (includeRecovery)
        {
            integrations.Add(population + "DerivedStateDeletionAndFullReplayShouldRestoreEquivalentKeysAndQueries");
            integrations.Add("Hexalith.Conversations.IntegrationTests.Epic16.Story16_2TenantIndexLiveTests.IndexLossAndTenantCreationRedeliveryShouldNotReportCurrentEmpty");
            server.AddRange([
                CurrentCrossTenantTest,
                handler + "SecondWriteFailureShouldBeRetryableAndRetryShouldConverge",
                handler + "UnavailableStoreShouldReturnIndeterminateWithoutRawStorageDetail",
                handler + "RejectionProofShouldRejectForeignWritesOrContents",
            ]);
        }

        HashSet<string> seenRunIds = new(StringComparer.Ordinal);
        string? observedConfiguration = null;
        RequirePasses("IntegrationTests", integrations);
        RequirePasses("Server.Tests", server);
        RequirePasses("Conformance.Tests", ["Hexalith.Conversations.Conformance.Tests.DerivedProjectionKeyConformanceTest.RuntimeProjectionKeysPreserveTheirContract"]);

        void RequirePasses(string suffix, IEnumerable<string> names)
        {
            JsonElement run = captures.GetProperty(suffix);
            run.GetProperty("candidateSha256").GetString().ShouldBe(candidate);
            run.GetProperty("exitCode").GetInt32().ShouldBe(0);
            DateTimeOffset started = ParseIsoTimestampWithOffset(run.GetProperty("started").GetString(), $"{suffix}.started");
            DateTimeOffset finished = ParseIsoTimestampWithOffset(run.GetProperty("finished").GetString(), $"{suffix}.finished");
            string assembly = $"Hexalith.Conversations.{suffix}.dll";
            string live = run.GetProperty("codeBase").GetString() ?? string.Empty;
            string configuration = ValidateCodeBasePath(live, suffix, assembly);
            observedConfiguration ??= configuration;
            configuration.ShouldBe(observedConfiguration, $"{suffix}.codeBase configuration must match the other lanes");
            EvidenceManifest.HashFile(Path.Combine(review, assembly), review)
                .ShouldBe(run.GetProperty("assemblySha256").GetString(), $"{suffix} archived assembly hash mismatch");
            byte[] receipt = RepositoryLocator.ReadAllBytes(Path.Combine(review, suffix + ".trx"), review);
            EvidenceManifest.HashBytes(receipt).ShouldBe(run.GetProperty("receiptSha256").GetString(), $"{suffix} receipt hash mismatch");

            XElement trx = ParseXmlBytes(receipt).Root.ShouldNotBeNull($"{suffix}.trx must have a root element");
            XNamespace ns = TrxNamespaceUri;
            trx.Name.ShouldBe(ns + "TestRun", $"{suffix}.trx root element must be TestRun in the TeamTest/2010 namespace");
            trx.DescendantsAndSelf().ShouldAllBe(element => element.Name.Namespace == ns, $"{suffix}.trx contains foreign XML namespace elements");
            trx.Elements().Select(element => element.Name.LocalName).Order(StringComparer.Ordinal).ShouldBe(
                ["ResultSummary", "Results", "TestDefinitions", "TestEntries", "TestLists", "TestSettings", "Times"]);
            trx.Descendants(ns + "RunInfos").ShouldBeEmpty($"{suffix}.trx must not contain RunInfos");

            string runId = run.GetProperty("runId").GetString() ?? string.Empty;
            IsCanonicalUuid(runId).ShouldBeTrue($"{suffix}.runId must be a canonical lowercase UUID");
            seenRunIds.Add(runId).ShouldBeTrue($"Duplicate runId '{runId}' across supporting lanes");
            RequiredAttribute(trx, "id").ShouldBe(runId);

            XElement times = trx.Elements(ns + "Times").Single();
            DateTimeOffset begin = ParseIsoTimestampWithOffset(RequiredAttribute(times, "start"), $"{suffix}.Times.start");
            DateTimeOffset end = ParseIsoTimestampWithOffset(RequiredAttribute(times, "finish"), $"{suffix}.Times.finish");
            begin.ShouldBeGreaterThanOrEqualTo(started);
            end.ShouldBeGreaterThanOrEqualTo(begin);
            end.ShouldBeLessThanOrEqualTo(finished);

            XElement summary = trx.Elements(ns + "ResultSummary").Single();
            RequiredAttribute(summary, "outcome").ShouldBe("Completed");
            XElement counters = summary.Elements(ns + "Counters").Single();

            XElement resultsGroup = trx.Elements(ns + "Results").Single();
            XElement[] results = resultsGroup.Elements().ToArray();
            results.Length.ShouldBeGreaterThan(0, $"{suffix}.trx must contain at least one test result");
            results.ShouldAllBe(element => element.Name == ns + "UnitTestResult");
            int total = results.Length;

            string[] nonzeroCounters = ["total", "executed", "passed"];
            string[] zeroCounters =
            [
                "failed", "error", "timeout", "aborted", "inconclusive", "passedButRunAborted",
                "notRunnable", "notExecuted", "disconnected", "warning", "completed", "inProgress", "pending",
            ];
            counters.Attributes().Select(attribute => attribute.Name.LocalName).Order(StringComparer.Ordinal)
                .ShouldBe(nonzeroCounters.Concat(zeroCounters).Order(StringComparer.Ordinal));
            foreach (string counter in nonzeroCounters)
            {
                int.Parse(RequiredAttribute(counters, counter), CultureInfo.InvariantCulture).ShouldBe(total, counter);
            }

            foreach (string counter in zeroCounters)
            {
                int.Parse(RequiredAttribute(counters, counter), CultureInfo.InvariantCulture).ShouldBe(0, counter);
            }

            XElement definitionsGroup = trx.Elements(ns + "TestDefinitions").Single();
            XElement[] definitions = definitionsGroup.Elements().ToArray();
            definitions.Length.ShouldBe(total, $"{suffix}.trx TestDefinitions count must equal Results count");
            definitions.ShouldAllBe(element => element.Name == ns + "UnitTest");
            var definitionsById = new Dictionary<string, XElement>(StringComparer.Ordinal);
            foreach (XElement definition in definitions)
            {
                definition.Elements().Count().ShouldBe(2, "Each UnitTest definition must contain only Execution and TestMethod");
                string id = RequiredAttribute(definition, "id");
                IsCanonicalUuid(id).ShouldBeTrue($"UnitTest id '{id}' must be a canonical lowercase UUID");
                definitionsById.TryAdd(id, definition).ShouldBeTrue($"Duplicate UnitTest id '{id}'");
            }

            XElement entriesGroup = trx.Elements(ns + "TestEntries").Single();
            XElement[] entries = entriesGroup.Elements().ToArray();
            entries.Length.ShouldBe(total, $"{suffix}.trx TestEntries count must equal Results count");
            entries.ShouldAllBe(element => element.Name == ns + "TestEntry");
            HashSet<(string TestId, string ExecutionId, string TestListId)> entryKeys = new();
            foreach (XElement entry in entries)
            {
                entryKeys.Add((
                    RequiredAttribute(entry, "testId"),
                    RequiredAttribute(entry, "executionId"),
                    RequiredAttribute(entry, "testListId"))).ShouldBeTrue("Duplicate TestEntry tuple");
            }

            HashSet<string> seenTestIds = new(StringComparer.Ordinal);
            HashSet<string> seenExecutionIds = new(StringComparer.Ordinal);
            HashSet<(string TestId, string ExecutionId, string TestListId)> resultKeys = new();
            string adapterPrefix = $"executor://{runId}/xunit.v3/";

            foreach (XElement result in results)
            {
                result.Descendants(ns + "InnerResults").ShouldBeEmpty("UnitTestResult must not contain InnerResults");
                string testName = RequiredAttribute(result, "testName");
                RequiredAttribute(result, "outcome").ShouldBe("Passed", testName);
                string testId = RequiredAttribute(result, "testId");
                string executionId = RequiredAttribute(result, "executionId");
                string testListId = RequiredAttribute(result, "testListId");
                IsCanonicalUuid(testId).ShouldBeTrue($"testId '{testId}' must be a canonical lowercase UUID");
                IsCanonicalUuid(executionId).ShouldBeTrue($"executionId '{executionId}' must be a canonical lowercase UUID");
                IsCanonicalUuid(testListId).ShouldBeTrue($"testListId '{testListId}' must be a canonical lowercase UUID");
                seenTestIds.Add(testId).ShouldBeTrue($"Duplicate testId '{testId}'");
                seenExecutionIds.Add(executionId).ShouldBeTrue($"Duplicate executionId '{executionId}'");
                resultKeys.Add((testId, executionId, testListId)).ShouldBeTrue("Duplicate UnitTestResult key tuple");

                DateTimeOffset start = ParseIsoTimestampWithOffset(RequiredAttribute(result, "startTime"), $"{testName}.startTime");
                DateTimeOffset finish = ParseIsoTimestampWithOffset(RequiredAttribute(result, "endTime"), $"{testName}.endTime");
                start.ShouldBeInRange(begin, end);
                finish.ShouldBeInRange(start, end);

                definitionsById.TryGetValue(testId, out XElement? definition).ShouldBeTrue($"Missing UnitTest definition for {testId}");
                RequiredAttribute(definition!, "name").ShouldBe(testName);
                RequiredAttribute(definition!, "storage").ShouldBe(live);
                RequiredAttribute(definition!.Elements(ns + "Execution").Single(), "id").ShouldBe(executionId);
                XElement method = definition.Elements(ns + "TestMethod").Single();
                string adapter = RequiredAttribute(method, "adapterTypeName");
                adapter.ShouldStartWith(adapterPrefix, Case.Sensitive);
                adapter[adapterPrefix.Length..].ShouldNotBeNullOrWhiteSpace("adapterTypeName must include a non-empty xUnit adapter version");
                RequiredAttribute(method, "codeBase").ShouldBe(live);
            }

            seenTestIds.SetEquals(definitionsById.Keys).ShouldBeTrue("Results testIds must match TestDefinitions ids");
            resultKeys.SetEquals(entryKeys).ShouldBeTrue("Results tuples must match TestEntries tuples");

            foreach (string name in names)
            {
                XElement result = results.Single(r => RequiredAttribute(r, "testName") == name);
                XElement definition = ExactDefinition(definitionsGroup, name);
                RequiredAttribute(definition, "id").ShouldBe(RequiredAttribute(result, "testId"));
                RequiredAttribute(definition, "name").ShouldBe(name);
            }
        }
    }

    private static string ValidateCodeBasePath(string codeBase, string suffix, string assembly)
    {
        codeBase.ShouldNotBeNullOrWhiteSpace($"{suffix}.codeBase must be non-empty");
        bool isWindowsAbsolute = codeBase.Length >= 3
            && char.IsAsciiLetter(codeBase[0])
            && codeBase[1] == ':'
            && (codeBase[2] == '\\' || codeBase[2] == '/');
        bool isPosixAbsolute = codeBase.StartsWith('/');
        (isWindowsAbsolute || isPosixAbsolute).ShouldBeTrue($"{suffix}.codeBase must be an absolute path: '{codeBase}'");
        string[] segments = codeBase.Replace('\\', '/').Split('/', StringSplitOptions.RemoveEmptyEntries);
        segments.ShouldNotContain("..", $"{suffix}.codeBase must not contain parent-directory traversal");
        segments.ShouldNotContain(".", $"{suffix}.codeBase must not contain dot segments");
        segments.Length.ShouldBeGreaterThanOrEqualTo(7, $"{suffix}.codeBase must resolve beneath tests/Hexalith.Conversations.{suffix}/bin/<cfg>/net11.0/{assembly}");
        segments[^6].ShouldBe("tests");
        segments[^5].ShouldBe($"Hexalith.Conversations.{suffix}");
        segments[^4].ShouldBe("bin");
        string configuration = segments[^3];
        configuration.ShouldBeOneOf("Debug", "Release");
        segments[^2].ShouldBe("net11.0");
        segments[^1].ShouldBe(assembly);
        return configuration;
    }

    private static DateTimeOffset ParseIsoTimestampWithOffset(string? raw, string label)
    {
        raw.ShouldNotBeNullOrWhiteSpace($"{label} timestamp must be non-empty");
        Regex.IsMatch(raw, @"(Z|[+-]\d{2}:\d{2})$", RegexOptions.CultureInvariant)
            .ShouldBeTrue($"{label} timestamp '{raw}' must include an explicit UTC or numeric timezone offset");
        DateTimeOffset.TryParse(raw, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out DateTimeOffset value)
            .ShouldBeTrue($"{label} timestamp '{raw}' must be a valid ISO-8601 instant");
        return value;
    }

    private static string RequiredAttribute(XElement element, string attributeName)
    {
        XAttribute? attribute = element.Attribute(attributeName);
        attribute.ShouldNotBeNull($"Missing required XML attribute '{attributeName}' on <{element.Name.LocalName}>");
        return attribute!.Value;
    }

    private static bool IsCanonicalUuid(string? value)
        => value is { Length: 36 }
            && Guid.TryParseExact(value, "D", out _)
            && string.Equals(value, value.ToLowerInvariant(), StringComparison.Ordinal);

    private static XDocument ParseXmlBytes(byte[] bytes, LoadOptions options = LoadOptions.None)
    {
        using var stream = new MemoryStream(bytes, writable: false);
        using XmlReader reader = XmlReader.Create(stream, new XmlReaderSettings
        {
            DtdProcessing = DtdProcessing.Prohibit,
            XmlResolver = null,
        });
        return XDocument.Load(reader, options);
    }

    private static XDocument ReadBoundXml(JsonElement binding, LoadOptions options = LoadOptions.None)
    {
        string repositoryRoot = FindRepositoryRoot();
        string relativePath = binding.GetProperty("path").GetString() ?? string.Empty;
        GitFact<string> resolved = RepositoryLocator.ResolveContainedPath(repositoryRoot, relativePath);
        resolved.IsSuccess.ShouldBeTrue($"{relativePath}: {resolved.Code}: {resolved.Message}");
        byte[] bytes = RepositoryLocator.ReadAllBytes(resolved.Value!, repositoryRoot);
        EvidenceManifest.HashBytes(bytes).ShouldBe(binding.GetProperty("sha256").GetString(), relativePath);
        return ParseXmlBytes(bytes, options);
    }

    private static XElement ExactDefinition(XElement definitions, string name)
    {
        int split = name.LastIndexOf('.');
        XNamespace ns = definitions.Name.Namespace;
        return definitions.Elements(ns + "UnitTest").Single(definition =>
        {
            XElement method = definition.Elements(ns + "TestMethod").Single();
            return (string?)method.Attribute("className") == name[..split]
                && (string?)method.Attribute("name") == name[(split + 1)..];
        });
    }

    /// <summary>Proves both exact key families, gateway scenarios, receipt bounds and source-declaration guards fail closed.</summary>
    [Fact]
    public void ProofShouldRejectKeyAndScenarioDrift()
    {
        using JsonDocument document = LoadEvidence(ProofJsonFileName);
        var changed = JsonNode.Parse(document.RootElement.GetRawText())!;
        foreach (string key in new[] { "detailKey", "tenantIndexKey", "dispatchLedgerKey" })
        {
            var boundary = changed["productionBoundary"]!;
            var original = boundary[key]!.DeepClone();
            boundary[key] = "mismatched";
            Should.Throw<ShouldAssertException>(() => ValidateRouteAndKeys(JsonSerializer.SerializeToElement(changed)));
            boundary[key] = original;
        }

        var gateway = changed["gatewayBoundaryEvidence"]!;
        gateway["scenarios"]!.AsArray().RemoveAt(0);
        Should.Throw<ShouldAssertException>(() => ValidateGatewayScenarios(JsonSerializer.SerializeToElement(gateway)));

        const string name = "Projections.Gateway.Dispatch";
        var definitions = XElement.Parse("""<TestDefinitions><UnitTest><TestMethod className="Projections.Gateway" name="Dispatch"/></UnitTest></TestDefinitions>""");
        XElement method = ExactDefinition(definitions, name).Element("TestMethod")!;
        method.SetAttributeValue("className", "Projections");
        method.SetAttributeValue("name", "Gateway.Dispatch");
        Should.Throw<InvalidOperationException>(() => ExactDefinition(definitions, name));

        // F12 negative tests for token-based class-scoped declaration verification.
        const string nsName = "Hexalith.Conversations.Server.Tests.Projections";
        const string clsName = "ConversationAsyncProjectionHandlerTest";
        const string methName = "CrossTenantEventShouldFailWithOnlyAnAcceptedRoutePositionBarrier";
        HasActiveFactDeclaration(
            $"namespace {nsName};\npublic sealed class {clsName}\n{{\n    [Fact]\n    public async Task {methName}() {{ }}\n}}",
            nsName, clsName, methName).ShouldBeTrue();
        HasActiveFactDeclaration(
            $"namespace {nsName};\npublic sealed class {clsName}\n{{\n    [Fact(Skip = \"disabled\")]\n    public async Task {methName}() {{ }}\n}}",
            nsName, clsName, methName).ShouldBeFalse();
        HasActiveFactDeclaration(
            $"namespace {nsName};\npublic sealed class {clsName}\n{{\n    // [Fact]\n    // public async Task {methName}() {{ }}\n}}",
            nsName, clsName, methName).ShouldBeFalse();
        HasActiveFactDeclaration(
            $"namespace {nsName};\npublic sealed class {clsName}\n{{\n    /* [Fact]\n    public async Task {methName}() {{ }} */\n}}",
            nsName, clsName, methName).ShouldBeFalse();
        HasActiveFactDeclaration(
            $"namespace {nsName};\npublic sealed class {clsName}\n{{\n#if false\n    [Fact]\n    public async Task {methName}() {{ }}\n#endif\n}}",
            nsName, clsName, methName).ShouldBeFalse();
        HasActiveFactDeclaration(
            $"namespace {nsName};\npublic sealed class {clsName}\n{{\n    private const string Fake = \"[Fact] public async Task {methName}() {{ }}\";\n}}",
            nsName, clsName, methName).ShouldBeFalse();
        HasActiveFactDeclaration(
            $"namespace {nsName};\npublic sealed class OtherTestClass\n{{\n    [Fact]\n    public async Task {methName}() {{ }}\n}}\npublic sealed class {clsName} {{ }}",
            nsName, clsName, methName).ShouldBeFalse();
        HasActiveFactDeclaration(
            $"namespace {nsName.ToLowerInvariant()};\npublic sealed class {clsName}\n{{\n    [Fact]\n    public async Task {methName}() {{ }}\n}}",
            nsName, clsName, methName).ShouldBeFalse();

        // F1/F2/F3/F26 negative tests for RequireProjectionRuns.
        ExerciseRequireProjectionRunsFaults();
    }

    private static void ExerciseRequireProjectionRunsFaults()
    {
        string candidate = new('a', 64);
        Should.Throw<ShouldAssertException>(() => RequireProjectionRuns(null, candidate, includeRecovery: true));
        Should.Throw<ShouldAssertException>(() => RequireProjectionRuns("   ", candidate, includeRecovery: true));
        Should.Throw<ShouldAssertException>(() => RequireProjectionRuns("relative/path", candidate, includeRecovery: true));

        DirectoryInfo scratch = ReleaseEvidenceArtifactCollection.CreateScratchDirectory();
        try
        {
            string review = scratch.FullName;
            Should.Throw<ShouldAssertException>(() => RequireProjectionRuns(review, new string('g', 64), includeRecovery: true));
            Should.Throw<ShouldAssertException>(() => RequireProjectionRuns(review, new string('A', 64), includeRecovery: true));

            WriteSyntheticSupportCapture(review, candidate);
            RequireProjectionRuns(review, candidate, includeRecovery: true);

            // Wrong candidate SHA in support.json
            MutateSupportCapture(review, candidate, (support, _) => support["Server.Tests"]!["candidateSha256"] = new string('b', 64));
            // Nonzero exitCode
            MutateSupportCapture(review, candidate, (support, _) => support["Server.Tests"]!["exitCode"] = 1);
            // Tampered archived DLL hash
            MutateSupportCapture(review, candidate, (_, dir) => File.WriteAllBytes(Path.Combine(dir, "Hexalith.Conversations.Server.Tests.dll"), "tampered"u8.ToArray()));
            // Invalid codeBase path tail (wrong configuration / traversal / relative)
            MutateSupportCapture(review, candidate, (support, _) => support["Server.Tests"]!["codeBase"] = "/tmp/other/Hexalith.Conversations.Server.Tests.dll");
            MutateSupportCapture(review, candidate, (support, _) => support["Server.Tests"]!["codeBase"] = "/tmp/x/../tests/Hexalith.Conversations.Server.Tests/bin/Debug/net11.0/Hexalith.Conversations.Server.Tests.dll");
            // Duplicate runId across lanes
            MutateSupportCapture(review, candidate, (support, _) => support["Server.Tests"]!["runId"] = support["IntegrationTests"]!["runId"]!.GetValue<string>());
            // Wrong TRX root namespace
            MutateTrx(review, candidate, "Server.Tests", root =>
            {
                root.Attributes().Where(attribute => attribute.IsNamespaceDeclaration).Remove();
                foreach (XElement element in root.DescendantsAndSelf())
                {
                    element.Name = XName.Get(element.Name.LocalName, "urn:wrong");
                }
            });
            // Duplicate <Results> container
            MutateTrx(review, candidate, "Server.Tests", root => root.Add(new XElement(root.Name.Namespace + "Results")));
            // <RunInfos> present
            MutateTrx(review, candidate, "Server.Tests", root => root.Element(root.Name.Namespace + "ResultSummary")!.Add(new XElement(root.Name.Namespace + "RunInfos")));
            // Missing timezone offset on timestamp
            MutateTrx(review, candidate, "Server.Tests", root => root.Element(root.Name.Namespace + "Times")!.SetAttributeValue("start", "2026-12-19T10:00:00"));
            // Out-of-window startTime
            MutateTrx(review, candidate, "Server.Tests", root => root.Element(root.Name.Namespace + "Results")!.Elements().First().SetAttributeValue("startTime", "2026-12-19T09:59:59+00:00"));
            // Unrequested UnitTestResult failed
            MutateTrx(review, candidate, "Server.Tests", root => root.Element(root.Name.Namespace + "Results")!.Elements().Last().SetAttributeValue("outcome", "Failed"));
            // Uppercase runId inside adapterTypeName (Case.Sensitive check)
            MutateTrx(review, candidate, "Server.Tests", root =>
            {
                XNamespace ns = root.Name.Namespace;
                XElement method = root.Element(ns + "TestDefinitions")!.Elements().First().Element(ns + "TestMethod")!;
                method.SetAttributeValue("adapterTypeName", method.Attribute("adapterTypeName")!.Value.ToUpperInvariant());
            });
            // Empty adapter version suffix
            MutateTrx(review, candidate, "Server.Tests", root =>
            {
                XNamespace ns = root.Name.Namespace;
                string runId = root.Attribute("id")!.Value;
                root.Element(ns + "TestDefinitions")!.Elements().First().Element(ns + "TestMethod")!
                    .SetAttributeValue("adapterTypeName", $"executor://{runId}/xunit.v3/");
            });
            // Mismatched TestEntries
            MutateTrx(review, candidate, "Server.Tests", root =>
            {
                XNamespace ns = root.Name.Namespace;
                root.Element(ns + "TestEntries")!.Elements().First().SetAttributeValue("executionId", Guid.NewGuid().ToString("D"));
            });
            // Missing attribute
            MutateTrx(review, candidate, "Server.Tests", root => root.Element(root.Name.Namespace + "Results")!.Elements().First().Attribute("outcome")!.Remove());
        }
        finally
        {
            scratch.Delete(recursive: true);
        }
    }

    private static void MutateSupportCapture(string review, string candidate, Action<JsonObject, string> mutate)
    {
        WriteSyntheticSupportCapture(review, candidate);
        JsonObject support = JsonNode.Parse(File.ReadAllText(Path.Combine(review, "support.json")))!.AsObject();
        mutate(support, review);
        File.WriteAllText(Path.Combine(review, "support.json"), support.ToJsonString());
        Should.Throw<ShouldAssertException>(() => RequireProjectionRuns(review, candidate, includeRecovery: true));
    }

    private static void MutateTrx(string review, string candidate, string suffix, Action<XElement> mutate)
    {
        WriteSyntheticSupportCapture(review, candidate);
        string trxPath = Path.Combine(review, suffix + ".trx");
        XDocument doc = XDocument.Load(trxPath);
        mutate(doc.Root!);
        byte[] mutated = Encoding.UTF8.GetBytes(doc.ToString(SaveOptions.DisableFormatting));
        File.WriteAllBytes(trxPath, mutated);
        JsonObject support = JsonNode.Parse(File.ReadAllText(Path.Combine(review, "support.json")))!.AsObject();
        support[suffix]!["receiptSha256"] = EvidenceManifest.HashBytes(mutated);
        File.WriteAllText(Path.Combine(review, "support.json"), support.ToJsonString());
        Should.Throw<ShouldAssertException>(() => RequireProjectionRuns(review, candidate, includeRecovery: true));
    }

    private static void WriteSyntheticSupportCapture(string review, string candidate)
    {
        const string gateway = "Hexalith.Conversations.IntegrationTests.Projections.ConversationProjectionGatewayDispatchLiveTests.";
        const string population = "Hexalith.Conversations.IntegrationTests.Projections.ConversationProjectionReadStorePopulationLiveTests.";
        const string handler = "Hexalith.Conversations.Server.Tests.Projections.ConversationAsyncProjectionHandlerTest.";
        var laneTests = new Dictionary<string, string[]>(StringComparer.Ordinal)
        {
            ["IntegrationTests"] =
            [
                gateway + "GatewayDeliveryShouldPopulateConfiguredStateStoreAndProductionQueries",
                gateway + "DuplicateGatewayDeliveryShouldConvergeWithoutChangingPersistedState",
                population + "ProductionDispatchShouldPopulateExactKeysAndCurrentDetailListQueries",
                population + "DerivedStateDeletionAndFullReplayShouldRestoreEquivalentKeysAndQueries",
                "Hexalith.Conversations.IntegrationTests.Epic16.Story16_2TenantIndexLiveTests.IndexLossAndTenantCreationRedeliveryShouldNotReportCurrentEmpty",
            ],
            ["Server.Tests"] =
            [
                handler + "AcceptedAppendShouldCompleteOnlyAfterBothExactKeysAreDurable",
                handler + "StableDuplicateShouldConvergeWithoutDuplicatingTheTenantIndex",
                CurrentCrossTenantTest,
                handler + "SecondWriteFailureShouldBeRetryableAndRetryShouldConverge",
                handler + "UnavailableStoreShouldReturnIndeterminateWithoutRawStorageDetail",
                handler + "RejectionProofShouldRejectForeignWritesOrContents",
                handler + "UnrequestedSiblingTest",
            ],
            ["Conformance.Tests"] =
            [
                "Hexalith.Conversations.Conformance.Tests.DerivedProjectionKeyConformanceTest.RuntimeProjectionKeysPreserveTheirContract",
            ],
        };

        var support = new JsonObject();
        XNamespace ns = TrxNamespaceUri;
        string listId = "8c84fa94-04c1-424b-9868-57a2d4851a1d";
        foreach ((string suffix, string[] tests) in laneTests)
        {
            string assembly = $"Hexalith.Conversations.{suffix}.dll";
            byte[] dllBytes = Encoding.UTF8.GetBytes($"synthetic-{suffix}");
            File.WriteAllBytes(Path.Combine(review, assembly), dllBytes);
            string codeBase = $"/tmp/isolated-checkout/tests/Hexalith.Conversations.{suffix}/bin/Debug/net11.0/{assembly}";
            string runId = Guid.NewGuid().ToString("D");

            var resultsElement = new XElement(ns + "Results");
            var definitionsElement = new XElement(ns + "TestDefinitions");
            var entriesElement = new XElement(ns + "TestEntries");
            foreach (string fullName in tests)
            {
                int split = fullName.LastIndexOf('.');
                string testId = Guid.NewGuid().ToString("D");
                string executionId = Guid.NewGuid().ToString("D");
                resultsElement.Add(new XElement(
                    ns + "UnitTestResult",
                    new XAttribute("testName", fullName),
                    new XAttribute("outcome", "Passed"),
                    new XAttribute("testListId", listId),
                    new XAttribute("testId", testId),
                    new XAttribute("executionId", executionId),
                    new XAttribute("startTime", "2026-12-19T10:00:01+00:00"),
                    new XAttribute("endTime", "2026-12-19T10:00:02+00:00")));
                definitionsElement.Add(new XElement(
                    ns + "UnitTest",
                    new XAttribute("name", fullName),
                    new XAttribute("id", testId),
                    new XAttribute("storage", codeBase),
                    new XElement(ns + "Execution", new XAttribute("id", executionId)),
                    new XElement(
                        ns + "TestMethod",
                        new XAttribute("codeBase", codeBase),
                        new XAttribute("className", fullName[..split]),
                        new XAttribute("name", fullName[(split + 1)..]),
                        new XAttribute("adapterTypeName", $"executor://{runId}/xunit.v3/4.0.3"))));
                entriesElement.Add(new XElement(
                    ns + "TestEntry",
                    new XAttribute("testId", testId),
                    new XAttribute("executionId", executionId),
                    new XAttribute("testListId", listId)));
            }

            var counters = new XElement(
                ns + "Counters",
                new XAttribute("total", tests.Length),
                new XAttribute("executed", tests.Length),
                new XAttribute("passed", tests.Length),
                new XAttribute("failed", 0),
                new XAttribute("error", 0),
                new XAttribute("timeout", 0),
                new XAttribute("aborted", 0),
                new XAttribute("inconclusive", 0),
                new XAttribute("passedButRunAborted", 0),
                new XAttribute("notRunnable", 0),
                new XAttribute("notExecuted", 0),
                new XAttribute("disconnected", 0),
                new XAttribute("warning", 0),
                new XAttribute("completed", 0),
                new XAttribute("inProgress", 0),
                new XAttribute("pending", 0));

            var trxDoc = new XDocument(new XElement(
                ns + "TestRun",
                new XAttribute("id", runId),
                new XElement(ns + "Times", new XAttribute("start", "2026-12-19T10:00:00+00:00"), new XAttribute("finish", "2026-12-19T10:00:05+00:00")),
                new XElement(ns + "TestSettings"),
                resultsElement,
                definitionsElement,
                entriesElement,
                new XElement(ns + "TestLists"),
                new XElement(ns + "ResultSummary", new XAttribute("outcome", "Completed"), counters)));

            byte[] trxBytes = Encoding.UTF8.GetBytes(trxDoc.ToString(SaveOptions.DisableFormatting));
            File.WriteAllBytes(Path.Combine(review, suffix + ".trx"), trxBytes);

            support[suffix] = new JsonObject
            {
                ["candidateSha256"] = candidate,
                ["assemblySha256"] = EvidenceManifest.HashBytes(dllBytes),
                ["codeBase"] = codeBase,
                ["receiptSha256"] = EvidenceManifest.HashBytes(trxBytes),
                ["runId"] = runId,
                ["started"] = "2026-12-19T09:59:59+00:00",
                ["finished"] = "2026-12-19T10:00:06+00:00",
                ["exitCode"] = 0,
            };
        }

        File.WriteAllText(Path.Combine(review, "support.json"), support.ToJsonString());
    }

    private static JsonElement ValidateRouteAndKeys(JsonElement proof)
    {
        JsonElement boundary = proof.GetProperty("productionBoundary");

        proof.GetProperty("artifactVersion").GetString().ShouldBe("projection-read-store-population-proof-v2");
        proof.GetProperty("baselineRevision").GetString().ShouldBe("29def441408becfbbbdc5c59b9af14a7717cb21f");

        // The aggregate result is deliberately NOT pinned here. This test binds route keys and bounded
        // outcomes; pinning "fail" made the suite require that AC1 stay unmet, so repairing HP-LIST/HP-OPEN
        // and regenerating the evidence would have turned this red (pass-10 review). The result is derived
        // from the measured rows in SmC2PostShouldUseIdenticalEnvelopeAndRecordEveryMechanicalP95Result, and story
        // completion is gated by AFailingProofResultMustBlockStoryCompletion.
        proof.GetProperty("result").GetString().ShouldBeOneOf("pass", "fail");
        boundary.GetProperty("route").GetString().ShouldBe("conversation/conversation-read-model");
        boundary.GetProperty("rebuildSemantics").GetString().ShouldBe("FullReplay");
        boundary.GetProperty("configuredStateStore").GetString().ShouldBe("statestore");
        boundary.GetProperty("detailKeyTemplate").GetString()
            .ShouldBe("projection:conversations:{base64url(tenantId)}:{base64url(conversationId)}");
        boundary.GetProperty("tenantIndexKeyTemplate").GetString()
            .ShouldBe("projection:conversations-index:{base64url(tenantId)}");
        boundary.GetProperty("dispatchLedgerKeyTemplate").GetString()
            .ShouldBe("projection:conversations-dispatch:{sha256(dispatchId)}");
        boundary.GetProperty("detailKey").GetString()
            .ShouldBe("projection:conversations:dGVuYW50LWxpdmUtMDAx:Y29udmVyc2F0aW9uLWxpdmUtMDAx");
        boundary.GetProperty("tenantIndexKey").GetString()
            .ShouldBe("projection:conversations-index:dGVuYW50LWxpdmUtMDAx");
        boundary.GetProperty("dispatchLedgerKey").GetString()
            .ShouldBe("projection:conversations-dispatch:592809543882c311d1172f79e6f9e9887f8f0f0433c2b3505f996200e3116bb1");
        boundary.GetProperty("queryBackfill").GetBoolean().ShouldBeFalse();

        return boundary;
    }

    private static void ValidateGatewayScenarios(JsonElement gateway)
    {
        Dictionary<string, JsonElement> scenarios = gateway.GetProperty("scenarios")
            .EnumerateArray()
            .ToDictionary(element => element.GetProperty("scenario").GetString()!, StringComparer.Ordinal);
        scenarios.Keys.Order(StringComparer.Ordinal).ShouldBe(["gateway-accepted-append", "gateway-duplicate-delivery"]);
        scenarios["gateway-accepted-append"].GetProperty("detailPersisted").GetBoolean().ShouldBeTrue();
        scenarios["gateway-accepted-append"].GetProperty("tenantIndexPersisted").GetBoolean().ShouldBeTrue();
        scenarios["gateway-accepted-append"].GetProperty("crossKeyGenerationAgreement").GetBoolean().ShouldBeTrue();
        scenarios["gateway-accepted-append"].GetProperty("productionQueryAsserted").GetBoolean().ShouldBeTrue();
        scenarios["gateway-duplicate-delivery"].GetProperty("secondDeliveryChangedPersistedState").GetBoolean().ShouldBeFalse();
        scenarios["gateway-duplicate-delivery"].GetProperty("tenantIndexRows").GetInt32().ShouldBe(1);
    }

    private static string Git(params string[] arguments)
        => RunGit(FindRepositoryRoot(), arguments);

    private static string GitIn(string relativePath, params string[] arguments)
        => RunGit(ReviewEvidence.ResolveModule(FindRepositoryRoot(), relativePath), arguments);

    private static string RunGit(string workingDirectory, params string[] arguments)
    {
        (int exitCode, string standardOutput, string standardError) = RunGitRaw(workingDirectory, arguments);
        return exitCode == 0
            ? standardOutput.Trim()
            : throw new InvalidOperationException(
                $"git {string.Join(' ', arguments)} failed in {workingDirectory} with exit code {exitCode}.{Environment.NewLine}{standardError}");
    }

    /// <summary>
    /// Runs git and returns its exit code instead of throwing on a non-zero one.
    /// </summary>
    /// <remarks>
    /// Predicate commands such as <c>merge-base --is-ancestor</c> report their answer through the exit code
    /// and write nothing. Running them through <see cref="RunGit"/> makes a negative answer arrive as an
    /// <see cref="InvalidOperationException"/> about git failing, so the assertion message explaining what the
    /// answer means is unreachable — the case the assertion exists for is the one it cannot describe.
    /// </remarks>
    private static int GitExitCode(params string[] arguments)
        => RunGitRaw(FindRepositoryRoot(), arguments).ExitCode;

    private static (int ExitCode, string StandardOutput, string StandardError) RunGitRaw(
        string workingDirectory,
        params string[] arguments)
        => GitFacts.CaptureText(workingDirectory, arguments);

    /// <summary>Proof/source identity, binding resolution and signed v1 hashes agreed and altered bindings were rejected.</summary>
    [Fact]
    public void ProofSourceAndSignedV1BindingsShouldRemainByteIdentical()
    {
        using JsonDocument proofDocument = LoadEvidence(ProofJsonFileName);
        JsonElement proof = proofDocument.RootElement;
        using JsonDocument resolutionDocument = JsonDocument.Parse(
            RepositoryLocator.ReadAllText(Path.Combine(FindRepositoryRoot(), BindingResolutionRepositoryPath)));
        JsonElement resolution = resolutionDocument.RootElement;

        JsonElement sourceBoundary = proof.GetProperty("sourceBoundary");
        sourceBoundary.GetProperty("candidate").GetString().ShouldBe(
            ProductionCandidateRevision,
            "the production boundary is rooted at the explicit last production/gitlink candidate");
        proof.GetProperty("eventStorePromotion").GetProperty("umbrellaMechanicalGate").GetProperty("candidate").GetString()
            .ShouldBe(ProductionCandidateRevision);
        Git("rev-parse", $"{ProductionCandidateRevision}^{{commit}}").ShouldBe(ProductionCandidateRevision);
        Git("rev-parse", $"{EvidenceFinalizationRevision}^{{commit}}").ShouldBe(EvidenceFinalizationRevision);
        GitExitCode("merge-base", "--is-ancestor", ProductionCandidateRevision, EvidenceFinalizationRevision)
            .ShouldBe(0, "evidence finalization must descend from the production candidate it describes");
        Git("log", "-1", "--format=%H", "HEAD", "--", ProofRepositoryPath)
            .ShouldBe(EvidenceFinalizationRevision, "the immutable proof bytes must still be rooted at their source-pinned finalization commit");
        ReadGitBlobBytes(FindRepositoryRoot(), EvidenceFinalizationRevision, ProofRepositoryPath, out byte[] finalizedProofBytes)
            .ShouldBeTrue($"{ProofRepositoryPath} must exist at the evidence-finalization root of trust");
        EvidenceManifest.HashBytes(finalizedProofBytes)
            .ShouldBe(ComputeSha256(Path.Combine(FindRepositoryRoot(), ProofRepositoryPath)));
        ValidateBindingResolutionSidecar(proof, resolution);
        JsonObject resolutionObject = JsonNode.Parse(resolution.GetRawText())!.AsObject();
        AssertBindingResolutionMutation(proof, resolutionObject, candidate => candidate["proof"]!["sha256"] = new string('0', 64), "BINDING_RESOLUTION_PROOF_HASH_MISMATCH");
        AssertBindingResolutionMutation(
            proof,
            resolutionObject,
            candidate => candidate["bindingRevisionSets"]![0]!["paths"]!.AsArray().Add(candidate["bindingRevisionSets"]![0]!["paths"]![0]!.DeepClone()),
            "BINDING_RESOLUTION_DUPLICATE_PATH");
        AssertBindingResolutionMutation(
            proof,
            resolutionObject,
            candidate => candidate["bindingRevisionSets"]![0]!["paths"]!.AsArray().RemoveAt(0),
            "BINDING_RESOLUTION_MISSING_PATH");
        AssertBindingResolutionMutation(
            proof,
            resolutionObject,
            candidate => candidate["bindingRevisionSets"]![0]!["paths"]![0] = "src/incorrect-binding-path.cs",
            "BINDING_RESOLUTION_UNEXPECTED_PATH");
        AssertBindingResolutionMutation(
            proof,
            resolutionObject,
            candidate => candidate["bindingRevisionSets"]![0]!["revision"] = EvidenceFinalizationRevision,
            "BINDING_RESOLUTION_REVISION_MISMATCH");
        AssertBindingResolutionMutation(
            proof,
            resolutionObject,
            candidate => candidate["bindingRevisionSets"]![0]!["mode"] = "120000",
            "BINDING_RESOLUTION_MODE_MISMATCH");
        ReviewEvidence.ValidateModes();
        string repoRoot = FindRepositoryRoot();
        ReadGitTreeMode(repoRoot, ReviewEvidence.ModeProbeRevision, ReviewEvidence.ModeProbeSymlinkPath, out _).ShouldBeFalse();
        ReadGitTreeMode(repoRoot, ReviewEvidence.ModeProbeRevision, ReviewEvidence.ModeProbeGitlinkPath, out _).ShouldBeFalse();
        ReadGitTreeMode(repoRoot, ReviewEvidence.ModeProbeRevision, ReviewEvidence.ModeProbeRegularPath, out string regularMode).ShouldBeTrue();
        regularMode.ShouldBe("100644");
        ReadGitBlobBytes(repoRoot, ReviewEvidence.ModeProbeRevision, ReviewEvidence.ModeProbeSymlinkPath, out _).ShouldBeFalse();
        ReadGitBlobBytes(repoRoot, ReviewEvidence.ModeProbeRevision, ReviewEvidence.ModeProbeGitlinkPath, out _).ShouldBeFalse();
        ReadGitBlobBytes(repoRoot, ReviewEvidence.ModeProbeRevision, ReviewEvidence.ModeProbeRegularPath, out byte[] regularProbeBytes).ShouldBeTrue();
        regularProbeBytes.ShouldNotBeEmpty();
        ValidateSourceBoundary(proof, sourceBoundary);
        ValidateBindings(proof.GetProperty("immutableSignedV1Bindings"));

        using JsonDocument decisionDocument = LoadEvidence("success-metric-report-and-attestation-v1-release-owner-decision.json");
        JsonElement attestation = decisionDocument.RootElement.GetProperty("sourceAttestation");
        attestation.GetProperty("artifactSha256").GetString().ShouldBe(
            "062ca0c7bc94279007077bda59eae867d21c12da2ffc0b59a0f389b99067e0fe");
        attestation.GetProperty("summarySha256").GetString().ShouldBe(
            "aa7e52c11ce36fc2c9ea953e275c654e7f312016c990cb20be16666d87f9a2cd");
    }

    /// <summary>SM-C2 baseline/post workload envelopes agreed and mechanical p95 decisions, gated rows and caveats reconciled.</summary>
    [Fact]
    public void SmC2PostShouldUseIdenticalEnvelopeAndRecordEveryMechanicalP95Result()
    {
        using JsonDocument proofDocument = LoadEvidence(ProofJsonFileName);
        using JsonDocument baselineDocument = LoadEvidence(BaselineFileName);
        using JsonDocument postDocument = LoadEvidence(PostFileName);
        JsonElement proofPerformance = proofDocument.RootElement.GetProperty("performanceEvidence");
        JsonElement promotionGate = proofDocument.RootElement
            .GetProperty("eventStorePromotion")
            .GetProperty("umbrellaMechanicalGate");
        JsonElement baseline = baselineDocument.RootElement;
        JsonElement post = postDocument.RootElement;

        string postSourceCommit = post.GetProperty("sourceCommit").GetString()!;
        Git("rev-parse", $"{postSourceCommit}^{{commit}}").ShouldBe(postSourceCommit);
        GitExitCode("merge-base", "--is-ancestor", postSourceCommit, "HEAD")
            .ShouldBe(0, $"SM-C2 post sourceCommit {postSourceCommit} must be an ancestor of HEAD");
        postSourceCommit.ShouldBe(promotionGate.GetProperty("candidate").GetString());
        DateTimeOffset.Parse(post.GetProperty("capturedAtUtc").GetString()!, System.Globalization.CultureInfo.InvariantCulture)
            .ShouldBeGreaterThanOrEqualTo(DateTimeOffset.Parse(
                Git("show", "-s", "--format=%cI", postSourceCommit),
                System.Globalization.CultureInfo.InvariantCulture));
        Git("rev-parse", $"{postSourceCommit}:references/Hexalith.EventStore")
            .ShouldBe(post.GetProperty("eventStoreWorktreeBaseCommit").GetString());

        ValidateBinding(proofPerformance.GetProperty("baseline"));
        ValidateBinding(proofPerformance.GetProperty("post"));
        proofPerformance.GetProperty("rowsTotal").GetInt32().ShouldBe(4);

        post.GetProperty("fixture").GetRawText().ShouldBe(baseline.GetProperty("fixture").GetRawText());
        post.GetProperty("environment").GetRawText().ShouldBe(baseline.GetProperty("environment").GetRawText());
        post.GetProperty("command").GetString().ShouldBe(baseline.GetProperty("command").GetString());
        post.GetProperty("workloadManifest").GetRawText().ShouldBe(baseline.GetProperty("workloadManifest").GetRawText());

        Dictionary<string, double[]> baselineRunnerSamples = ReadBenchmarkRunnerSamples(baseline.GetProperty("runArtifact"));
        Dictionary<string, double[]> postRunnerSamples = ReadBenchmarkRunnerSamples(post.GetProperty("runArtifact"));

        Dictionary<string, JsonElement> baselineRows = RowsByHotPath(baseline);
        Dictionary<string, JsonElement> postRows = RowsByHotPath(post);
        baselineRows.Keys.Order(StringComparer.Ordinal).ShouldBe(ExpectedHotPaths);
        postRows.Keys.Order(StringComparer.Ordinal).ShouldBe(ExpectedHotPaths);

        int rowsPassing = 0;
        int rowsRecorded = 0;
        foreach (string hotPath in ExpectedHotPaths)
        {
            JsonElement baselineRow = baselineRows[hotPath];
            JsonElement postRow = postRows[hotPath];
            double[] baselineRaw = ReadRawSamples(baselineRow);
            double[] postRaw = ReadRawSamples(postRow);

            baselineRaw.Length.ShouldBe(30);
            postRaw.Length.ShouldBe(30);
            double baselineP95 = P95(baselineRaw);
            double postP95 = P95(postRaw);
            baselineRaw.ShouldBe(baselineRunnerSamples[hotPath]);
            postRaw.ShouldBe(postRunnerSamples[hotPath]);
            baselineRaw.ShouldAllBe(value => value > 0);
            postRaw.ShouldAllBe(value => value > 0);
            baselineRow.GetProperty("p95Microseconds").GetDouble().ShouldBe(baselineP95, tolerance: 0.0000005);
            postRow.GetProperty("p95Microseconds").GetDouble().ShouldBe(postP95, tolerance: 0.0000005);
            postRow.GetProperty("baselineP95Microseconds").GetDouble().ShouldBe(baselineP95, tolerance: 0.0000005);
            postRow.GetProperty("maximumAllowedP95Microseconds").GetDouble()
                .ShouldBe(baselineP95 * 1.05, tolerance: 0.0000005);

            // The published +-5% verdict is recorded for every row regardless of which gate applies, so the
            // amendment cannot hide what the original rule said.
            bool passedPublishedRule = postP95 <= baselineP95 * 1.05;
            postRow.GetProperty("publishedRuleResult").GetString()
                .ShouldBe(passedPublishedRule ? "pass" : "fail", hotPath);

            // epic-6-authority-2026-07-31-v6: which gate applies is declared per row, and the row's verdict is
            // derived from that gate rather than pinned. A row may not silently change gate.
            string gate = postRow.GetProperty("gate").GetString()!;
            postRow.GetProperty("gateRationale").GetString().ShouldNotBeNullOrWhiteSpace(hotPath);
            switch (gate)
            {
                case "approved-cost-ceiling":
                    CeilingGatedHotPaths.ShouldContain(hotPath);
                    double ceiling = postRow.GetProperty("approvedCostCeilingMicroseconds").GetDouble();

                    // Pin the approved SM-C2 ceiling from epic-6-authority-2026-07-31-v6 rather than deriving
                    // 1.10 * postP95 so postP95 <= ceiling remains a non-tautological regression gate.
                    ceiling.ShouldBe(ApprovedCostCeilingsMicroseconds[hotPath], tolerance: 0.0000005, hotPath);
                    bool withinCeiling = postP95 <= ceiling;
                    postRow.GetProperty("result").GetString().ShouldBe(withinCeiling ? "pass" : "fail", hotPath);
                    if (withinCeiling)
                    {
                        rowsPassing++;
                    }

                    break;

                case "recorded-not-gated":
                    RecordedOnlyHotPaths.ShouldContain(hotPath);
                    postRow.GetProperty("result").GetString().ShouldBe("recorded", hotPath);
                    rowsRecorded++;
                    break;

                default:
                    throw new InvalidOperationException(
                        $"{hotPath} declares an unknown SM-C2 gate '{gate}'. The amended rule defines exactly "
                        + "'approved-cost-ceiling' and 'recorded-not-gated'.");
            }
        }

        // Derived, never pinned: the verdict follows the measured rows and their declared gates. Pinning
        // rowsPassing == 2 and result == "fail" made the conformance suite mechanically require that the
        // SM-C2 regression stay unrepaired — fixing HP-LIST/HP-OPEN would have turned five assertions red
        // (pass-10 review). Only a gated row that exceeds its gate fails; a recorded row cannot.
        int rowsFailing = ExpectedHotPaths.Length - rowsPassing - rowsRecorded;
        string expectedResult = rowsFailing == 0 ? "pass" : "fail";

        post.GetProperty("rowsPassing").GetInt32().ShouldBe(rowsPassing);
        post.GetProperty("rowsRecordedNotGated").GetInt32().ShouldBe(rowsRecorded);
        post.GetProperty("rowsFailing").GetInt32().ShouldBe(rowsFailing);
        post.GetProperty("rowsTotal").GetInt32().ShouldBe(ExpectedHotPaths.Length);
        post.GetProperty("result").GetString().ShouldBe(expectedResult);
        proofPerformance.GetProperty("rowsPassing").GetInt32().ShouldBe(rowsPassing);
        proofPerformance.GetProperty("rowsRecordedNotGated").GetInt32().ShouldBe(rowsRecorded);
        proofPerformance.GetProperty("rowsFailing").GetInt32().ShouldBe(rowsFailing);
        proofPerformance.GetProperty("result").GetString().ShouldBe(expectedResult);
        proofDocument.RootElement.GetProperty("result").GetString().ShouldBe(expectedResult);

        // The amendment is only honest if the artifact carries the disclosure it is conditioned on.
        JsonElement amendment = post.GetProperty("authorityAmendment");
        amendment.GetProperty("overlayVersion").GetString().ShouldBe("epic-6-authority-2026-07-31-v6");
        amendment.GetProperty("followUpStory").GetString().ShouldNotBeNullOrWhiteSpace();
        JsonElement disclosure = post.GetProperty("disclosure");
        disclosure.GetProperty("ungatedRowsMayNotBeCitedAsEvidenceOfNoRegression").GetBoolean().ShouldBeTrue();
        disclosure.GetProperty("measuredInstability").GetString().ShouldNotBeNullOrWhiteSpace();
        disclosure.GetProperty("approvedCostCause").GetString().ShouldNotBeNullOrWhiteSpace();
        string postMarkdown = RepositoryLocator.ReadAllText(
            Path.Combine(ReleaseEvidenceDirectory(), "sm-c2-hot-path-post-v1.md"));
        postMarkdown.ShouldContain(
            "may not be cited as evidence of no regression",
            Case.Sensitive,
            "the amended rule requires the disclosure in the artifact a reader relies on, not only in JSON");
    }

    /// <summary>The Markdown proof reflected the authoritative result, scope and limitations.</summary>
    [Fact]
    public void MarkdownShouldPresentTheAuthoritativeJsonBoundary()
    {
        string markdown = RepositoryLocator.ReadAllText(Path.Combine(ReleaseEvidenceDirectory(), ProofMarkdownFileName));

        // Derived from the authoritative JSON rather than pinned, so repairing SM-C2 does not turn this red.
        using JsonDocument proofDocument = LoadEvidence(ProofJsonFileName);
        string proofResult = proofDocument.RootElement.GetProperty("result").GetString()!;

        markdown.ShouldContain($"**Result:** {proofResult}", Case.Sensitive);
        markdown.ShouldContain("`conversation/conversation-read-model`", Case.Sensitive);
        markdown.ShouldContain(
            "`projection:conversations:{base64url(tenantId)}:{base64url(conversationId)}`",
            Case.Sensitive);
        markdown.ShouldContain("`projection:conversations-index:{base64url(tenantId)}`", Case.Sensitive);
        // Derived from the JSON the markdown is supposed to present, not pinned: the point of this assertion
        // is that the two artifacts agree on the promoted commit and the candidate, which a literal cannot
        // express once either legitimately moves (pass-10 review).
        markdown.ShouldContain(
            proofDocument.RootElement.GetProperty("eventStorePromotion").GetProperty("commit").GetString()!,
            Case.Sensitive);
        markdown.ShouldContain(
            proofDocument.RootElement.GetProperty("sourceBoundary").GetProperty("candidate").GetString()!,
            Case.Sensitive);
        markdown.ShouldContain("zero blockers and four undeclared-gitlink warnings", Case.Sensitive);
        markdown.ShouldContain("Gateway production boundary (ADR 0003 Verification 1-2)", Case.Sensitive);
        if (proofResult == "fail")
        {
            markdown.ShouldContain("SM-C2 remains an open release blocker", Case.Sensitive);
        }
        else
        {
            proofResult.ShouldBe("pass");
            markdown.ShouldNotContain("SM-C2 remains an open release blocker", Case.Sensitive);
        }

        markdown.ShouldContain("The companion JSON is authoritative", Case.Sensitive);
    }

    private static Dictionary<string, JsonElement> RowsByHotPath(JsonElement document)
        => document.GetProperty("rows")
            .EnumerateArray()
            .ToDictionary(row => row.GetProperty("hotPathId").GetString()!, StringComparer.Ordinal);

    private static double[] ReadRawSamples(JsonElement row)
        => [.. row.GetProperty("rawMicrosecondsPerOperation").EnumerateArray().Select(value => value.GetDouble())];

    private static double P95(IEnumerable<double> values)
    {
        double[] ordered = [.. values.Order()];
        int index = (int)Math.Ceiling(0.95 * ordered.Length) - 1;
        return ordered[Math.Max(0, index)];
    }

    private static Dictionary<string, double[]> ReadBenchmarkRunnerSamples(JsonElement binding)
    {
        XDocument report = ReadBoundXml(binding);
        XElement assembly = report.Descendants("assembly").Single();
        RequiredAttribute(assembly, "total").ShouldBe("1");
        RequiredAttribute(assembly, "passed").ShouldBe("1");
        RequiredAttribute(assembly, "failed").ShouldBe("0");
        RequiredAttribute(assembly, "skipped").ShouldBe("0");
        RequiredAttribute(assembly, "errors").ShouldBe("0");
        RequiredAttribute(assembly, "not-run").ShouldBe("0");
        XElement test = assembly.Descendants("test").Single();
        RequiredAttribute(test, "name").ShouldBe(BenchmarkTestName);
        RequiredAttribute(test, "result").ShouldBe("Pass");
        string output = report.Descendants("output").Single().Value;
        var rows = new Dictionary<string, double[]>(StringComparer.Ordinal);
        foreach (string line in output.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            if (!line.StartsWith("SM-C2|", StringComparison.Ordinal))
            {
                continue;
            }

            string[] parts = line.Split('|');
            parts.Length.ShouldBe(4, line);
            string hotPath = parts[1];
            const string RawPrefix = "raw-microseconds=";
            parts[2].ShouldStartWith(RawPrefix);
            double[] samples =
            [
                .. parts[2][RawPrefix.Length..]
                    .Split(',', StringSplitOptions.RemoveEmptyEntries)
                    .Select(value => double.Parse(value, System.Globalization.CultureInfo.InvariantCulture)),
            ];
            samples.Length.ShouldBe(30, hotPath);
            const string P95Prefix = "p95-microseconds=";
            parts[3].ShouldStartWith(P95Prefix);
            double.Parse(parts[3][P95Prefix.Length..], System.Globalization.CultureInfo.InvariantCulture)
                .ShouldBe(P95(samples), tolerance: 0.0000005);
            rows.Add(hotPath, samples);
        }

        rows.Keys.Order(StringComparer.Ordinal).ShouldBe(ExpectedHotPaths);
        return rows;
    }

    private static void ValidateBindings(JsonElement bindings)
    {
        foreach (JsonElement binding in bindings.EnumerateArray())
        {
            ValidateBinding(binding);
        }
    }

    private static void AssertBindingResolutionMutation(
        JsonElement proof,
        JsonObject canonical,
        Action<JsonObject> mutate,
        string diagnostic)
    {
        JsonObject candidate = canonical.DeepClone().AsObject();
        mutate(candidate);
        BindingResolutionDiagnostics(proof, candidate).ShouldContain(diagnostic);
    }

    private static HashSet<string> BindingResolutionDiagnostics(JsonElement proof, JsonObject resolution)
    {
        var diagnostics = new HashSet<string>(StringComparer.Ordinal);
        JsonObject? proofBinding = resolution["proof"] as JsonObject;
        if (proofBinding?["path"]?.GetValue<string>() != ProofRepositoryPath
            || proofBinding?["sha256"]?.GetValue<string>() != ComputeSha256(Path.Combine(FindRepositoryRoot(), ProofRepositoryPath)))
        {
            diagnostics.Add("BINDING_RESOLUTION_PROOF_HASH_MISMATCH");
        }

        JsonElement sourceBoundary = proof.GetProperty("sourceBoundary");
        var expectedBySection = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal)
        {
            ["sourceBoundary.productionBindings"] = sourceBoundary.GetProperty("productionBindings").EnumerateArray()
                .Select(row => row.GetProperty("path").GetString()!).ToHashSet(StringComparer.Ordinal),
            ["sourceBoundary.testBindings"] = sourceBoundary.GetProperty("testBindings").EnumerateArray()
                .Select(row => row.GetProperty("path").GetString()!).ToHashSet(StringComparer.Ordinal),
            ["sourceBoundary.platformBindings"] = sourceBoundary.GetProperty("platformBindings").EnumerateArray()
                .Select(row => row.GetProperty("path").GetString()!).ToHashSet(StringComparer.Ordinal),
        };
        var assignedBySection = expectedBySection.Keys.ToDictionary(
            section => section,
            _ => new HashSet<string>(StringComparer.Ordinal),
            StringComparer.Ordinal);
        string eventStoreRevision = proof.GetProperty("eventStorePromotion").GetProperty("commit").GetString()!;
        foreach (JsonNode? revisionNode in resolution["bindingRevisionSets"]?.AsArray() ?? [])
        {
            if (revisionNode is not JsonObject revisionSet)
            {
                diagnostics.Add("BINDING_RESOLUTION_UNEXPECTED_PATH");
                continue;
            }

            string section = revisionSet["bindingSection"]?.GetValue<string>() ?? string.Empty;
            string repository = revisionSet["repository"]?.GetValue<string>() ?? string.Empty;
            string revision = revisionSet["revision"]?.GetValue<string>() ?? string.Empty;
            string mode = revisionSet["mode"]?.GetValue<string>() ?? string.Empty;
            if (!expectedBySection.TryGetValue(section, out HashSet<string>? expectedPaths))
            {
                diagnostics.Add("BINDING_RESOLUTION_UNEXPECTED_PATH");
                continue;
            }

            foreach (JsonNode? pathNode in revisionSet["paths"]?.AsArray() ?? [])
            {
                string path = pathNode?.GetValue<string>() ?? string.Empty;
                if (!assignedBySection[section].Add(path))
                {
                    diagnostics.Add("BINDING_RESOLUTION_DUPLICATE_PATH");
                }

                if (!expectedPaths.Contains(path))
                {
                    diagnostics.Add("BINDING_RESOLUTION_UNEXPECTED_PATH");
                    continue;
                }

                string expectedRepository = section == "sourceBoundary.platformBindings" ? "references/Hexalith.EventStore" : ".";
                string expectedRevision = section switch
                {
                    "sourceBoundary.productionBindings" => ProductionCandidateRevision,
                    "sourceBoundary.testBindings" when path == ExpectedTestBindingPaths[0] => EvidenceFinalizationRevision,
                    "sourceBoundary.testBindings" => ProductionCandidateRevision,
                    "sourceBoundary.platformBindings" => eventStoreRevision,
                    _ => string.Empty,
                };
                if (repository != expectedRepository || revision != expectedRevision)
                {
                    diagnostics.Add("BINDING_RESOLUTION_REVISION_MISMATCH");
                }

                if (mode != "100644")
                {
                    diagnostics.Add("BINDING_RESOLUTION_MODE_MISMATCH");
                }
            }
        }

        foreach ((string section, HashSet<string> expectedPaths) in expectedBySection)
        {
            if (!expectedPaths.IsSubsetOf(assignedBySection[section]))
            {
                diagnostics.Add("BINDING_RESOLUTION_MISSING_PATH");
            }
        }

        return diagnostics;
    }

    private static void ValidateBindingResolutionSidecar(JsonElement proof, JsonElement resolution)
    {
        BindingResolutionDiagnostics(proof, JsonNode.Parse(resolution.GetRawText())!.AsObject()).ShouldBeEmpty();
        ComputeSha256(Path.Combine(FindRepositoryRoot(), BindingResolutionRepositoryPath)).ShouldBe(BindingResolutionSha256);
        resolution.EnumerateObject().Select(property => property.Name).Order(StringComparer.Ordinal).ShouldBe(
            new[] { "approvalState", "authorityEffect", "bindingRevisionSets", "currentReadiness", "evidenceFinalizationRevision", "productionCandidate", "proof", "rationale", "schemaVersion" });
        resolution.GetProperty("schemaVersion").GetString().ShouldBe("1.0.0");
        resolution.GetProperty("authorityEffect").GetString().ShouldBe("none");
        resolution.GetProperty("approvalState").GetString().ShouldBe("not-approved");
        resolution.GetProperty("productionCandidate").GetString().ShouldBe(ProductionCandidateRevision);
        resolution.GetProperty("evidenceFinalizationRevision").GetString().ShouldBe(EvidenceFinalizationRevision);
        resolution.GetProperty("rationale").GetString().ShouldNotBeNullOrWhiteSpace();
        JsonElement proofBinding = resolution.GetProperty("proof");
        proofBinding.GetProperty("path").GetString().ShouldBe(ProofRepositoryPath);
        proofBinding.GetProperty("sha256").GetString().ShouldBe(ComputeSha256(Path.Combine(FindRepositoryRoot(), ProofRepositoryPath)));

        JsonElement sourceBoundary = proof.GetProperty("sourceBoundary");
        sourceBoundary.GetProperty("candidate").GetString().ShouldBe(ProductionCandidateRevision);
        string eventStoreRevision = proof.GetProperty("eventStorePromotion").GetProperty("commit").GetString()!;
        var bindingsBySection = new Dictionary<string, Dictionary<string, JsonElement>>(StringComparer.Ordinal)
        {
            ["sourceBoundary.productionBindings"] = sourceBoundary.GetProperty("productionBindings").EnumerateArray()
                .ToDictionary(row => row.GetProperty("path").GetString()!, row => row, StringComparer.Ordinal),
            ["sourceBoundary.testBindings"] = sourceBoundary.GetProperty("testBindings").EnumerateArray()
                .ToDictionary(row => row.GetProperty("path").GetString()!, row => row, StringComparer.Ordinal),
            ["sourceBoundary.platformBindings"] = sourceBoundary.GetProperty("platformBindings").EnumerateArray()
                .ToDictionary(row => row.GetProperty("path").GetString()!, row => row, StringComparer.Ordinal),
        };
        var resolvedBySection = bindingsBySection.Keys.ToDictionary(key => key, _ => new HashSet<string>(StringComparer.Ordinal), StringComparer.Ordinal);
        int setCount = 0;
        foreach (JsonElement revisionSet in resolution.GetProperty("bindingRevisionSets").EnumerateArray())
        {
            setCount++;
            revisionSet.EnumerateObject().Select(property => property.Name).Order(StringComparer.Ordinal)
                .ShouldBe(new[] { "bindingSection", "mode", "paths", "repository", "revision" });
            string section = revisionSet.GetProperty("bindingSection").GetString()!;
            bindingsBySection.ContainsKey(section).ShouldBeTrue($"unknown binding section {section}");
            string repositoryPath = revisionSet.GetProperty("repository").GetString()!;
            string revision = revisionSet.GetProperty("revision").GetString()!;
            string expectedMode = revisionSet.GetProperty("mode").GetString()!;
            expectedMode.ShouldBe("100644");
            foreach (string boundPath in revisionSet.GetProperty("paths").EnumerateArray().Select(path => path.GetString()!))
            {
                resolvedBySection[section].Add(boundPath).ShouldBeTrue($"duplicate revision assignment for {boundPath}");
                bindingsBySection[section].TryGetValue(boundPath, out JsonElement binding).ShouldBeTrue($"unbound sidecar path {boundPath}");
                string expectedRepository = section == "sourceBoundary.platformBindings" ? "references/Hexalith.EventStore" : ".";
                string expectedRevision = section switch
                {
                    "sourceBoundary.productionBindings" => ProductionCandidateRevision,
                    "sourceBoundary.testBindings" when boundPath == ExpectedTestBindingPaths[0] => EvidenceFinalizationRevision,
                    "sourceBoundary.testBindings" => ProductionCandidateRevision,
                    "sourceBoundary.platformBindings" => eventStoreRevision,
                    _ => throw new InvalidOperationException(section),
                };
                repositoryPath.ShouldBe(expectedRepository, boundPath);
                revision.ShouldBe(expectedRevision, boundPath);
                string pathPrefix = section == "sourceBoundary.platformBindings" ? "references/Hexalith.EventStore/" : string.Empty;
                boundPath.ShouldStartWith(pathPrefix);
                string gitPath = boundPath[pathPrefix.Length..];
                string repository = repositoryPath == "."
                    ? FindRepositoryRoot()
                    : ReviewEvidence.ResolveModule(FindRepositoryRoot(), repositoryPath);
                ReadGitTreeMode(repository, revision, gitPath, out string actualMode).ShouldBeTrue(
                    $"{boundPath} must have exactly one Git tree entry at explicit revision {revision}");
                actualMode.ShouldBe(expectedMode, boundPath);
                ReadGitBlobBytes(repository, revision, gitPath, out byte[] bytes)
                    .ShouldBeTrue($"{boundPath} must remain available at explicit revision {revision}");
                EvidenceManifest.HashBytes(bytes)
                    .ShouldBe(binding.GetProperty("sha256").GetString(), boundPath);
            }
        }

        setCount.ShouldBe(4);
        foreach ((string section, Dictionary<string, JsonElement> bindings) in bindingsBySection)
        {
            resolvedBySection[section].ShouldBe(bindings.Keys, ignoreOrder: true, customMessage: section);
        }

        JsonElement readiness = resolution.GetProperty("currentReadiness");
        readiness.EnumerateObject().Select(property => property.Name).Order(StringComparer.Ordinal).ShouldBe(new[] { "reason", "state" });
        readiness.GetProperty("state").GetString().ShouldBe("blocked");
        string readinessReason = readiness.GetProperty("reason").GetString()!;
        readinessReason.ShouldContain("does not establish current projection readiness");
        readinessReason.ShouldContain("release authority");
    }

    private static bool ReadGitBlobBytes(string repository, string revision, string relativePath, out byte[] bytes)
    {
        GitFact<GitBlob> fact = new GitFacts().ReadRegularBlobAsync(repository, revision, relativePath.Replace('\\', '/')).GetAwaiter().GetResult();
        bytes = fact.Value?.Content ?? [];
        return fact.IsSuccess;
    }

    private static bool ReadGitTreeMode(
        string repository,
        string revision,
        string relativePath,
        out string mode)
    {
        mode = string.Empty;
        if (string.IsNullOrWhiteSpace(relativePath) || relativePath.Contains('\0'))
        {
            return false;
        }

        string normalized = relativePath.Replace('\\', '/');
        (int exitCode, string output, string error) = RunGitRaw(
            repository,
            "ls-tree",
            "-z",
            "--full-tree",
            revision,
            "--",
            ":(literal)" + normalized);
        if (exitCode != 0 || !string.IsNullOrEmpty(error) || string.IsNullOrEmpty(output) || !output.EndsWith('\0'))
        {
            return false;
        }

        string[] rows = output[..^1].Split('\0');
        if (rows.Length != 1)
        {
            return false;
        }

        int tab = rows[0].IndexOf('\t');
        if (tab < 0)
        {
            return false;
        }

        string[] fields = rows[0][..tab].Split(' ', StringSplitOptions.None);
        string returnedPath = rows[0][(tab + 1)..];
        if (fields.Length != 3 || fields[1] != "blob" || !string.Equals(returnedPath, normalized, StringComparison.Ordinal))
        {
            return false;
        }

        mode = fields[0];
        return mode is "100644" or "100755";
    }

    private static void ValidateSourceBoundary(JsonElement proof, JsonElement sourceBoundary)
    {
        string baseline = proof.GetProperty("baselineRevision").GetString()!;
        string candidate = proof.GetProperty("eventStorePromotion")
            .GetProperty("umbrellaMechanicalGate")
            .GetProperty("candidate")
            .GetString()!;

        var changedProduction = new HashSet<string>(StringComparer.Ordinal);
        var removedProduction = new HashSet<string>(StringComparer.Ordinal);
        // --no-renames keeps every rename as an explicit A+D pair so a vacated production path can never
        // silently drop out of both the changed and removed sets.
        foreach (string line in Git("diff", "--no-renames", "--name-status", $"{baseline}..{candidate}", "--", "src/")
                     .Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            string[] fields = line.Split('\t');
            fields.Length.ShouldBeGreaterThanOrEqualTo(2, line);
            string path = fields[^1];
            if (fields[0].StartsWith('D'))
            {
                removedProduction.Add(path);
            }
            else
            {
                changedProduction.Add(path);
            }
        }

        string[] recordedProduction =
        [
            .. sourceBoundary.GetProperty("productionBindings")
                .EnumerateArray()
                .Select(binding => binding.GetProperty("path").GetString()!)
                .Order(StringComparer.Ordinal),
        ];
        recordedProduction.ShouldBe(changedProduction.Order(StringComparer.Ordinal));

        string[] recordedRemoved =
        [
            .. sourceBoundary.GetProperty("removedProductionPaths")
                .EnumerateArray()
                .Select(path => path.GetString()!)
                .Order(StringComparer.Ordinal),
        ];
        recordedRemoved.ShouldBe(removedProduction.Order(StringComparer.Ordinal));

        string[] recordedTests =
        [
            .. sourceBoundary.GetProperty("testBindings")
                .EnumerateArray()
                .Select(binding => binding.GetProperty("path").GetString()!)
                .Order(StringComparer.Ordinal),
        ];
        recordedTests.ShouldBe(ExpectedTestBindingPaths.Order(StringComparer.Ordinal));
    }

    private static Dictionary<string, XunitRun> ValidateRunArtifacts(JsonElement artifacts)
    {
        var result = new Dictionary<string, XunitRun>(StringComparer.Ordinal);
        foreach (JsonElement artifact in artifacts.EnumerateArray())
        {
            string id = artifact.GetProperty("id").GetString()!;
            XDocument document = ReadBoundXml(artifact, LoadOptions.PreserveWhitespace);
            XElement assembly = document.Descendants("assembly").Single();
            string[] passedTests =
            [
                .. assembly.Descendants("test")
                    .Where(test => string.Equals((string?)test.Attribute("result"), "Pass", StringComparison.Ordinal))
                    .Select(test => (string?)test.Attribute("name"))
                    .Where(name => !string.IsNullOrWhiteSpace(name))
                    .Select(name => name!)
                    .Order(StringComparer.Ordinal),
            ];
            var run = new XunitRun(
                int.Parse(RequiredAttribute(assembly, "passed"), CultureInfo.InvariantCulture),
                int.Parse(RequiredAttribute(assembly, "failed"), CultureInfo.InvariantCulture),
                int.Parse(RequiredAttribute(assembly, "skipped"), CultureInfo.InvariantCulture),
                passedTests);
            RequiredAttribute(assembly, "errors").ShouldBe("0", $"{id} must contain no assembly errors");
            RequiredAttribute(assembly, "not-run").ShouldBe("0", $"{id} must contain no not-run tests");
            int.Parse(RequiredAttribute(assembly, "total"), CultureInfo.InvariantCulture)
                .ShouldBe(run.Passed + run.Failed + run.Skipped, id);
            passedTests.Length.ShouldBe(run.Passed, id);
            artifact.GetProperty("passed").GetInt32().ShouldBe(run.Passed, id);
            artifact.GetProperty("failed").GetInt32().ShouldBe(run.Failed, id);
            artifact.GetProperty("skipped").GetInt32().ShouldBe(run.Skipped, id);

            // Count consistency is not enough: every bound artifact must itself be failure-free, or a
            // honestly-transcribed red run could still anchor the proof.
            run.Failed.ShouldBe(0, $"{id} must contain no failing test");
            run.Skipped.ShouldBe(0, $"{id} must contain no skipped test");
            result.Add(id, run);
        }

        result.Keys.Order(StringComparer.Ordinal).ShouldBe(
            ["deterministic-dispatch", "gateway-boundary", "population-boundary"]);
        return result;
    }

    private static void AssertScenarioRunPassed(JsonElement scenario, IReadOnlyDictionary<string, XunitRun> runs)
    {
        string artifactId = scenario.GetProperty("runArtifactId").GetString()!;
        string testCase = scenario.GetProperty("testCase").GetString()!;
        runs.ContainsKey(artifactId).ShouldBeTrue(artifactId);
        runs[artifactId].PassedTests.ShouldContain(testCase, $"{testCase} must be a passing test in {artifactId}");
        AssertBoundTestStillExists(testCase);
    }

    /// <summary>
    /// The bound run artifacts are committed snapshots, so deleting, renaming, or skipping the test a
    /// scenario claims to rest on changed no assertion in this class (pass-10 review). The method the
    /// artifact names must still be declared in the test sources for the binding to mean anything.
    /// </summary>
    /// <param name="testCase">The fully qualified test name recorded by the scenario.</param>
    private static void AssertBoundTestStillExists(string testCase)
    {
        if (testCase == HistoricalCrossTenantTest)
        {
            ValidateCurrentCrossTenantSuccessor();
            return;
        }

        string[] parts = testCase.Split('.');
        parts.Length.ShouldBeGreaterThanOrEqualTo(4, testCase);
        string project = string.Join(".", parts[..^3]);
        string expectedNamespace = $"{project}.{parts[^3]}";
        string className = parts[^2];
        string methodName = parts[^1];
        string file = Path.Combine(FindRepositoryRoot(), "tests", project, parts[^3], className + ".cs");
        string source = RepositoryLocator.ReadAllText(file);
        HasActiveFactDeclaration(source, expectedNamespace, className, methodName)
            .ShouldBeTrue($"Missing active fact {testCase} in {file}");
    }

    private static bool HasActiveFactDeclaration(string source, string expectedNamespace, string className, string methodName)
    {
        IReadOnlyList<string> tokens = CSharpSourceDeclarations.UnconditionalTokens(source);
        List<string> namespaceSequence = ["namespace"];
        string[] nsParts = expectedNamespace.Split('.');
        for (int i = 0; i < nsParts.Length; i++)
        {
            if (i > 0)
            {
                namespaceSequence.Add(".");
            }

            namespaceSequence.Add(nsParts[i]);
        }

        namespaceSequence.Add(";");
        if (!CSharpSourceDeclarations.ContainsSequence(tokens, namespaceSequence))
        {
            return false;
        }

        int depth = 0;
        for (int i = 0; i < tokens.Count; i++)
        {
            if (tokens[i] == "{")
            {
                depth++;
                continue;
            }

            if (tokens[i] == "}")
            {
                if (depth > 0)
                {
                    depth--;
                }

                continue;
            }

            if (depth != 0
                || i + 3 >= tokens.Count
                || tokens[i] != "public"
                || tokens[i + 1] != "sealed"
                || tokens[i + 2] != "class"
                || tokens[i + 3] != className)
            {
                continue;
            }

            int bodyOpen = i + 4;
            while (bodyOpen < tokens.Count && tokens[bodyOpen] != "{" && tokens[bodyOpen] != ";")
            {
                bodyOpen++;
            }

            if (bodyOpen >= tokens.Count || tokens[bodyOpen] != "{")
            {
                continue;
            }

            int classDepth = 1;
            for (int cursor = bodyOpen + 1; cursor < tokens.Count && classDepth > 0; cursor++)
            {
                if (tokens[cursor] == "{")
                {
                    classDepth++;
                    continue;
                }

                if (tokens[cursor] == "}")
                {
                    classDepth--;
                    continue;
                }

                if (classDepth != 1
                    || cursor + 2 >= tokens.Count
                    || tokens[cursor] != "["
                    || tokens[cursor + 1] != "Fact"
                    || tokens[cursor + 2] != "]")
                {
                    continue;
                }

                int next = cursor + 3;
                while (next < tokens.Count && tokens[next] == "[")
                {
                    int bracketDepth = 1;
                    next++;
                    while (next < tokens.Count && bracketDepth > 0)
                    {
                        if (tokens[next] == "[")
                        {
                            bracketDepth++;
                        }
                        else if (tokens[next] == "]")
                        {
                            bracketDepth--;
                        }

                        next++;
                    }
                }

                if (next + 6 < tokens.Count
                    && tokens[next] == "public"
                    && tokens[next + 1] == "async"
                    && tokens[next + 2] == "Task"
                    && tokens[next + 3] == methodName
                    && tokens[next + 4] == "("
                    && tokens[next + 5] == ")"
                    && tokens[next + 6] == "{")
                {
                    return true;
                }
            }

            depth = 0;
            i = bodyOpen;
        }

        return false;
    }

    private static void ValidateCurrentCrossTenantSuccessor()
    {
        string path = Path.Combine(ReleaseEvidenceDirectory(), CurrentCrossTenantSuccessorFileName);
        ComputeSha256(path).ShouldBe(CurrentCrossTenantSuccessorSha256);
        using JsonDocument document = LoadEvidence(CurrentCrossTenantSuccessorFileName);
        JsonElement successor = document.RootElement;
        successor.GetProperty("artifactVersion").GetString().ShouldBe("projection-read-store-population-story-6.4-v4");
        successor.GetProperty("authorityEffect").GetString().ShouldBe("none");
        successor.GetProperty("currentReadiness").GetString().ShouldBe("not-established");
        successor.GetProperty("sourceRevision").GetString().ShouldBe("0471c46e296658f2308175eac9e7c7a76596da9c");
        JsonElement predecessor = successor.GetProperty("predecessor");
        predecessor.GetProperty("path").GetString().ShouldBe("docs/release-evidence/projection-read-store-population-story-6.4-v3.json");
        predecessor.GetProperty("sha256").GetString().ShouldBe("1fb37a601b8b682420a6e1a2039126cb8fb92f1e6f5ff83b1b34b4afa7a6f31a");
        successor.GetProperty("execution").GetProperty("configuration").GetString().ShouldBe("Debug");
        successor.GetProperty("execution").GetProperty("dependencyMode").GetString().ShouldBe("source");
        successor.GetProperty("historicalTestCase").GetString().ShouldBe(HistoricalCrossTenantTest);
        successor.GetProperty("currentTestCase").GetString().ShouldBe(CurrentCrossTenantTest);
        successor.GetProperty("historicalProof").GetProperty("path").GetString().ShouldBe(ProofRepositoryPath);
        successor.GetProperty("historicalRun").GetProperty("path").GetString()
            .ShouldBe("docs/release-evidence/projection-read-store-population-proof-v2-deterministic.xunit.xml");
        foreach (string field in new[] { "predecessor", "historicalProof", "historicalRun" })
        {
            ValidateBinding(successor.GetProperty(field));
        }

        successor.GetProperty("historicalClaim").GetProperty("writes").GetInt32().ShouldBe(0);
        JsonElement claim = successor.GetProperty("currentClaim");
        claim.GetProperty("persistedKeyCount").GetInt32().ShouldBe(1);
        claim.GetProperty("conversationViewWrites").GetInt32().ShouldBe(0);
        claim.GetProperty("tenantIndexWrites").GetInt32().ShouldBe(0);
        claim.GetProperty("onlyAcceptedRoutePositionBarrier").GetBoolean().ShouldBeTrue();
        claim.GetProperty("status").GetString().ShouldBe("Failed");
        claim.GetProperty("reason").GetString().ShouldBe("HandlerFailure");
        successor.GetProperty("currentSource").GetProperty("path").GetString()
            .ShouldBe("tests/Hexalith.Conversations.Server.Tests/Projections/ConversationAsyncProjectionHandlerTest.cs");
        EvidenceManifest.HashBytes(ReviewEvidence.Blob(successor.GetProperty("currentSource").GetProperty("path").GetString()!,
            successor.GetProperty("sourceRevision").GetString()!)).ShouldBe(successor.GetProperty("currentSource").GetProperty("sha256").GetString());
        AssertBoundTestStillExists(CurrentCrossTenantTest);
        XDocument execution = ReadBoundXml(successor.GetProperty("currentRun"));
        XElement assembly = execution.Descendants("assembly").Single();
        RequiredAttribute(assembly, "passed").ShouldBe("1");
        RequiredAttribute(assembly, "failed").ShouldBe("0");
        RequiredAttribute(assembly, "skipped").ShouldBe("0");
        RequiredAttribute(assembly, "errors").ShouldBe("0");
        RequiredAttribute(assembly, "not-run").ShouldBe("0");
        RequiredAttribute(assembly, "total").ShouldBe("1");
        XElement test = assembly.Descendants("test").Single();
        RequiredAttribute(test, "name").ShouldBe(CurrentCrossTenantTest);
        RequiredAttribute(test, "result").ShouldBe("Pass");
    }

    private static void ValidateBinding(JsonElement binding)
    {
        string repositoryRoot = FindRepositoryRoot();
        string relativePath = binding.GetProperty("path").GetString() ?? string.Empty;
        GitFact<string> resolved = RepositoryLocator.ResolveContainedPath(repositoryRoot, relativePath);
        resolved.IsSuccess.ShouldBeTrue($"{relativePath}: {resolved.Code}: {resolved.Message}");
        File.Exists(resolved.Value!).ShouldBeTrue(relativePath);
        ComputeSha256(resolved.Value!).ShouldBe(binding.GetProperty("sha256").GetString(), relativePath);
    }

    private static string ComputeSha256(string path)
        => EvidenceManifest.HashFile(path);

    private static JsonDocument LoadEvidence(string fileName)
        => JsonDocument.Parse(RepositoryLocator.ReadAllText(Path.Combine(ReleaseEvidenceDirectory(), fileName)));

    private static string ReleaseEvidenceDirectory()
        => Path.Combine(FindRepositoryRoot(), "docs", "release-evidence");

    private static string FindRepositoryRoot()
        => RepositoryLocator.FindRepositoryRoot();
}
