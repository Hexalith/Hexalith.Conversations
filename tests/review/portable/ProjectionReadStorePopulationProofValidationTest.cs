// <copyright file="ProjectionReadStorePopulationProofValidationTest.cs" company="ITANEO">
// Copyright (c) ITANEO. All rights reserved.
// Licensed under the MIT License.
// </copyright>

using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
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

    private static readonly string[] ExpectedHotPaths = ["HP-APPEND", "HP-CREATE", "HP-LIST", "HP-OPEN"];

    // epic-6-authority-2026-07-31-v6 assigns each frozen row to exactly one gate. Pinning the membership here
    // is deliberate: it is the amendment's scope, so moving a row between gates has to be an authority change
    // and a test change together, never an evidence edit alone.
    private static readonly string[] CeilingGatedHotPaths = ["HP-LIST", "HP-OPEN"];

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
        // separately proves that revision is still current against the tree (pass-10 review).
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
    /// Re-derives the recorded promotion from its candidate Git object so successor work cannot rewrite history.
    /// </summary>
    /// <remarks>
    /// A gate result cannot name the commit that contains it, so the evidence pins the last revision that moved
    /// a gitlink or production source. That pin is only worth something if a later revision moving a root
    /// gitlink turns it red, which is what this test enforces.
    /// </remarks>
    /// <summary>The promotion candidate was an ancestor with the recorded gitlinks and required EventStore pin.</summary>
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
    /// Mechanically links the SM-C2 proof result to story completion: a 430-green conformance run must never
    /// be readable as "AC1 met" while the bound proof records <c>fail</c>. While the story record is still
    /// being worked the failing proof is the disclosed open blocker; the moment the record leaves
    /// <c>in-progress</c> this guard demands a passing proof (pass-7 review decision, 2026-07-30).
    /// </summary>
    [Fact]
    public void AFailingProofResultMustBlockStoryCompletion()
    {
        const string storyPath = "_bmad-output/implementation-artifacts/6-2-migrate-conversations-to-platform-owned-hosting.md";
        string story = System.Text.Encoding.UTF8.GetString(ReviewEvidence.Blob(storyPath)).ReplaceLineEndings("\n");
        Match status = Regex.Match(story, "^status: '([a-z-]+)'$", RegexOptions.Multiline);
        status.Success.ShouldBeTrue("the Story 6.2 record must declare a frontmatter status");
        // `review` is allowed: the documented process is "Dev moves story to 'review', then runs
        // code-review", so excluding it made this completion guard block the story from entering the very
        // status its own workflow requires (pass-10 review). The guard is completion-scoped by design.
        if (status.Groups[1].Value is "backlog" or "ready-for-dev" or "in-progress" or "review")
        {
            return;
        }

        using JsonDocument proofDocument = LoadEvidence(ProofJsonFileName);
        proofDocument.RootElement.GetProperty("result").GetString().ShouldBe(
            "pass",
            "a story past in-progress may not carry a failing SM-C2 proof; regenerate the evidence with every hot path within the frozen threshold");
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
    {
        const string gateway = "Hexalith.Conversations.IntegrationTests.Projections.ConversationProjectionGatewayDispatchLiveTests.";
        const string population = "Hexalith.Conversations.IntegrationTests.Projections.ConversationProjectionReadStorePopulationLiveTests.";
        const string handler = "Hexalith.Conversations.Server.Tests.Projections.ConversationAsyncProjectionHandlerTest.";
        string review = Environment.GetEnvironmentVariable("CONFORMANCE_REVIEW_DIRECTORY").ShouldNotBeNull();
        using JsonDocument bindings = JsonDocument.Parse(RepositoryLocator.ReadAllBytes(Path.Combine(review, "support.json"), review));
        JsonElement captures = bindings.RootElement;
        string candidate = Environment.GetEnvironmentVariable("CONFORMANCE_CANDIDATE_SHA256").ShouldNotBeNull();
        candidate.Length.ShouldBe(64);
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

        RequirePasses("IntegrationTests", integrations);
        RequirePasses("Server.Tests", server);
        RequirePasses("Conformance.Tests", ["Hexalith.Conversations.Conformance.Tests.DerivedProjectionKeyConformanceTest.RuntimeProjectionKeysPreserveTheirContract"]);

        void RequirePasses(string suffix, IEnumerable<string> names)
        {
            JsonElement run = captures.GetProperty(suffix);
            run.GetProperty("candidateSha256").GetString().ShouldBe(candidate);
            run.GetProperty("exitCode").GetInt32().ShouldBe(0);
            DateTimeOffset started = run.GetProperty("started").GetDateTimeOffset();
            DateTimeOffset finished = run.GetProperty("finished").GetDateTimeOffset();
            string assembly = $"Hexalith.Conversations.{suffix}.dll";
            string live = run.GetProperty("codeBase").GetString()!;
            Path.GetFileName(live).ShouldBe(assembly);
            EvidenceManifest.HashFile(live).ShouldBe(run.GetProperty("assemblySha256").GetString());
            byte[] receipt = RepositoryLocator.ReadAllBytes(Path.Combine(review, suffix + ".trx"), review);
            EvidenceManifest.HashBytes(receipt).ShouldBe(run.GetProperty("receiptSha256").GetString());
            using var input = new MemoryStream(receipt);
            XElement trx = XDocument.Load(input).Root!;
            XNamespace ns = trx.Name.Namespace;
            string runId = run.GetProperty("runId").GetString()!;
            trx.Attribute("id")!.Value.ShouldBe(runId);
            XElement times = trx.Elements(ns + "Times").Single();
            var begin = (DateTimeOffset)times.Attribute("start")!;
            var end = (DateTimeOffset)times.Attribute("finish")!;
            begin.ShouldBeGreaterThanOrEqualTo(started);
            end.ShouldBeLessThanOrEqualTo(finished);
            XElement summary = trx.Elements(ns + "ResultSummary").Single();
            summary.Attribute("outcome")!.Value.ShouldBe("Completed");
            XElement counters = summary.Elements(ns + "Counters").Single();
            int total = trx.Element(ns + "Results")!.Elements(ns + "UnitTestResult").Count();
            foreach (string counter in new[] { "total", "executed", "passed" })
            {
                ((int)counters.Attribute(counter)!).ShouldBe(total);
            }

            foreach (string counter in new[] { "failed", "error", "timeout", "aborted", "inconclusive", "passedButRunAborted",
                "notRunnable", "notExecuted", "disconnected", "warning", "completed", "inProgress", "pending" })
            {
                ((int)counters.Attribute(counter)!).ShouldBe(0);
            }

            foreach (string name in names)
            {
                XElement result = trx.Element(ns + "Results")!.Elements(ns + "UnitTestResult").Single(r => (string?)r.Attribute("testName") == name);
                result.Attribute("outcome")!.Value.ShouldBe("Passed", name);
                var start = (DateTimeOffset)result.Attribute("startTime")!;
                start.ShouldBeInRange(begin, end);
                ((DateTimeOffset)result.Attribute("endTime")!).ShouldBeInRange(start, end);
                XElement definition = ExactDefinition(trx.Element(ns + "TestDefinitions")!, name);
                definition.Attribute("id")!.Value.ShouldBe(result.Attribute("testId")!.Value);
                definition.Attribute("name")!.Value.ShouldBe(name);
                definition.Attribute("storage")!.Value.ShouldBe(live);
                definition.Elements(ns + "Execution").Single().Attribute("id")!.Value.ShouldBe(result.Attribute("executionId")!.Value);
                XElement method = definition.Elements(ns + "TestMethod").Single();
                method.Attribute("adapterTypeName")!.Value.ShouldStartWith($"executor://{runId}/xunit.v3/");
                method.Attribute("codeBase")!.Value.ShouldBe(live);
            }
        }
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

    /// <summary>Proves both exact key families and both gateway scenarios are mandatory.</summary>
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
    }

    private static JsonElement ValidateRouteAndKeys(JsonElement proof)
    {
        JsonElement boundary = proof.GetProperty("productionBoundary");

        proof.GetProperty("artifactVersion").GetString().ShouldBe("projection-read-store-population-proof-v2");
        proof.GetProperty("baselineRevision").GetString().ShouldBe("29def441408becfbbbdc5c59b9af14a7717cb21f");

        // The aggregate result is deliberately NOT pinned here. This test binds route keys and bounded
        // outcomes; pinning "fail" made the suite require that AC1 stay unmet, so repairing HP-LIST/HP-OPEN
        // and regenerating the evidence would have turned this red (pass-10 review). The result is derived
        // from the measured rows in PostEvidenceShouldDeriveItsVerdictFromTheRawSamples, and story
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
        Git("merge-base", "--is-ancestor", postSourceCommit, "HEAD").ShouldBeEmpty();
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
            double baselineP95 = P95(baselineRaw);
            double postP95 = P95(postRaw);

            baselineRaw.Length.ShouldBe(30);
            postRaw.Length.ShouldBe(30);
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

                    // The ceiling is measured post p95 + 10% headroom. Deriving it here is what stops the
                    // ceiling from being widened by hand to absorb a future regression.
                    ceiling.ShouldBe(Math.Round(postP95 * 1.10, 6), tolerance: 0.0000005, hotPath);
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
        proofPerformance.GetProperty("result").GetString().ShouldBe(expectedResult);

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
        ValidateBinding(binding);
        string path = Path.Combine(FindRepositoryRoot(), binding.GetProperty("path").GetString()!);
        XDocument report = XDocument.Load(path);
        XElement assembly = report.Descendants("assembly").Single();
        assembly.Attribute("passed")!.Value.ShouldBe("1");
        assembly.Attribute("failed")!.Value.ShouldBe("0");
        assembly.Attribute("skipped")!.Value.ShouldBe("0");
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
                    "sourceBoundary.testBindings" when path.EndsWith("ConversationsAppHostRuntimeBoundaryTest.cs", StringComparison.Ordinal) => EvidenceFinalizationRevision,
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
            if (!expectedPaths.SetEquals(assignedBySection[section]))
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
                    "sourceBoundary.testBindings" when boundPath.EndsWith("ConversationsAppHostRuntimeBoundaryTest.cs", StringComparison.Ordinal) => EvidenceFinalizationRevision,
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

    private static void ValidateBindingsAtRevision(
        JsonElement bindings,
        string repository,
        string revision,
        string pathPrefix = "")
    {
        foreach (JsonElement binding in bindings.EnumerateArray())
        {
            string boundPath = binding.GetProperty("path").GetString() ?? string.Empty;
            Path.IsPathRooted(boundPath).ShouldBeFalse();
            boundPath.ShouldStartWith(pathPrefix);
            string gitPath = boundPath[pathPrefix.Length..];
            ReadGitBlobBytes(repository, revision, gitPath, out byte[] bytes)
                .ShouldBeTrue($"{boundPath} must remain available at {revision}");
            EvidenceManifest.HashBytes(bytes)
                .ShouldBe(binding.GetProperty("sha256").GetString(), boundPath);
        }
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
        (int exitCode, string output, string error) = RunGitRaw(
            repository,
            "ls-tree",
            "--full-tree",
            revision,
            "--",
            relativePath.Replace('\\', '/'));
        string[] rows = output.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        mode = rows.Length == 1 ? rows[0].Split(' ', 2, StringSplitOptions.None)[0] : string.Empty;
        return exitCode == 0 && string.IsNullOrEmpty(error) && rows.Length == 1 && mode is "100644" or "100755";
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
            ValidateBinding(artifact);
            string id = artifact.GetProperty("id").GetString()!;
            string path = Path.Combine(FindRepositoryRoot(), artifact.GetProperty("path").GetString()!);
            XDocument document = XDocument.Load(path, LoadOptions.PreserveWhitespace);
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
                int.Parse(assembly.Attribute("passed")!.Value, System.Globalization.CultureInfo.InvariantCulture),
                int.Parse(assembly.Attribute("failed")!.Value, System.Globalization.CultureInfo.InvariantCulture),
                int.Parse(assembly.Attribute("skipped")!.Value, System.Globalization.CultureInfo.InvariantCulture),
                passedTests);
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
        string methodName = testCase[(testCase.LastIndexOf('.') + 1)..];
        methodName.ShouldNotBeNullOrWhiteSpace(testCase);

        string testsRoot = Path.Combine(FindRepositoryRoot(), "tests");
        bool declared = Directory
            .EnumerateFiles(testsRoot, "*.cs", SearchOption.AllDirectories)
            .Where(file => !file.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.Ordinal)
                && !file.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal))
            .Any(file => RepositoryLocator.ReadAllText(file).Contains(methodName, StringComparison.Ordinal));

        declared.ShouldBeTrue(
            $"the bound run artifact names {testCase}, but no test source declares {methodName}; a renamed or "
            + "deleted bound test must not leave the committed artifact silently authoritative");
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
        foreach (string field in new[] { "predecessor", "historicalProof", "historicalRun", "currentRun" })
            ValidateBinding(successor.GetProperty(field));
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
        string source = RepositoryLocator.ReadAllText(Path.Combine(FindRepositoryRoot(), successor.GetProperty("currentSource").GetProperty("path").GetString()!));
        Regex.IsMatch(source, @"\[Fact\]\s+public async Task CrossTenantEventShouldFailWithOnlyAnAcceptedRoutePositionBarrier\(\)")
            .ShouldBeTrue("the actual current successor test must remain declared and enabled");
        XDocument execution = XDocument.Load(Path.Combine(FindRepositoryRoot(), successor.GetProperty("currentRun").GetProperty("path").GetString()!));
        XElement assembly = execution.Descendants("assembly").Single();
        assembly.Attribute("passed")!.Value.ShouldBe("1");
        assembly.Attribute("failed")!.Value.ShouldBe("0");
        assembly.Attribute("skipped")!.Value.ShouldBe("0");
        assembly.Attribute("errors")!.Value.ShouldBe("0");
        assembly.Attribute("not-run")!.Value.ShouldBe("0");
        assembly.Attribute("total")!.Value.ShouldBe("1");
        XElement test = assembly.Descendants("test").Single();
        test.Attribute("name")!.Value.ShouldBe(CurrentCrossTenantTest);
        test.Attribute("result")!.Value.ShouldBe("Pass");
    }

    private static void ValidateBinding(JsonElement binding)
    {
        string repositoryRoot = FindRepositoryRoot();
        string relativePath = binding.GetProperty("path").GetString() ?? string.Empty;
        string fullPath = Path.GetFullPath(Path.Combine(repositoryRoot, relativePath));

        Path.IsPathRooted(relativePath).ShouldBeFalse();
        fullPath.StartsWith(repositoryRoot + Path.DirectorySeparatorChar, StringComparison.Ordinal).ShouldBeTrue();
        File.Exists(fullPath).ShouldBeTrue(relativePath);
        ComputeSha256(fullPath).ShouldBe(binding.GetProperty("sha256").GetString(), relativePath);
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
