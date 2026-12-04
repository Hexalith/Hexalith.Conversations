---
epic: epic-operational-projection-correctness-and-recovery
date: 2026-11-16
verdict: accepted-with-open-items
criteria: declared
headless: false
title: 'Epic 16 Retrospective: Operational Projection Correctness And Recovery'
---

# Epic 16 Retrospective: Operational Projection Correctness and Recovery

Status: **final.** Verdict `accepted-with-open-items`, confirmed by Jerome on 2026-11-16.

## Epic summary

- **Epic:** 16, Operational projection correctness and recovery
  (`_bmad-output/initiative-conversations/tickets/epic-operational-projection-correctness-and-recovery/v6-packages/epic-16-prerequisites-v1/epic.md`,
  `_bmad-output/initiative-conversations/archive-v6/epic-16-context.md`).
- **Stories:** 16.1, 16.2 and 16.3. `detect-epic --epic 16` returned `story_count: 3`, `pending_stories: []`.
- **Completeness caveat:** the `done` status of 16.3 exists only in the **uncommitted** working tree.
  `HEAD` (`ad31afd6`) still records `16-3-…: review`. The pass-2 review resolutions are also uncommitted,
  in Conversations (36 modified evidence files, 4 test sources, the spec and `sprint-status.yaml`) and in
  `references/Hexalith.EventStore` (2 modified tests and 1 untracked test file). The last write was
  2026-11-16 00:12 CET.
- **Diff range:** `12bd5c62^..ad31afd6` (first Epic-16-named commit `12bd5c62`, 2026-10-22) plus the
  uncommitted 16.3 working tree. The range holds 153 commits; only 37 name Epic 16 or a 16.x story in
  their subjects. The rest are interleaved work: Story 12.1, Story 5.4 / EXT-CONV-AI-1, CI and dependency
  maintenance, and 23 `/pushall` sync commits.
- **Per-story code ranges** (from each spec's `baseline_commit`):
  - 16.1: `0f068ad7..8a48e562`, 61 code files, +3930/−151
  - 16.2: `61711c3a..c02e6092`, 37 files, +3182/−246
  - 16.3: `ed6eedc1..HEAD` plus the working tree, 11 files, +917/−49

### Evidence inventory

| Evidence | Status |
| --- | --- |
| Epic spec / declared criteria | Present: `epic-16-prerequisites-v1/epic.md` (draft), `epic-16-context.md`, the 18 scenario IDs AC-16.x-01..06, and each story spec's ACs |
| Story specs | Present: `spec-16-1-…md` (722 lines, 11 review passes), `spec-16-2-…md` (2 passes), `spec-16-3-…md` (2 passes) |
| Commits | `git_evidence.py` over `12bd5c62^..HEAD`: 153 commits, 0 merges, 47,649 paths touched (45,681 of them under four `module/validation/epic-16-*` directories) |
| Sprint status | Present. The working tree is modified (16.3 `review → done`, `last_updated`) and uncommitted |
| Previous retro | `epic-11-retro-2026-10-21.md`; items 45–48 are `done` |
| Deferred-work ledger | `deferred-work.md:1100-1223` (Epic 16 entries) |
| CI | GitHub Actions `main`: green at `c34dc3c1` (run 43644738925); **red** at `ed6eedc1` (43739286901) and `ad31afd6` (43766448146) |
| Session logs | **Not available** to this run. Process lessons come only from the spec decision logs, review triage and commit history |

Diff-scope review: `bmad-review` with the adversarial, edge-case and verification-gap lenses, run in parallel
over the 5,442-line Conversations code diff (`git diff 0f068ad7 --` TenantAccess, Projections, Queries,
`Program.cs`, AppHost, `IntegrationTests/Epic16`, `AppHost.Tests`, `platform-handoff.md`, including the
working tree). The review weighted the story boundaries. Known deferrals (`deferred-work.md:1100-1223`) were
supplied as known so they were not re-reported. The orchestrator re-checked every lens finding used below
against the source. Findings that earlier review passes had already triaged, or that turned out false, were
dropped; they are listed at the end of the Findings section.

**Narrowed scope:** EventStore and Tenants submodule diffs (`Checkpointed/`, the durable Tenants store,
`Testing.Integration`) were read only where the Conversations diff calls them. No lens reviewed them as
primary content. Their owner review passes are recorded in the 16.1 and 16.3 specs.

## Findings

Each finding has two dispositions: what to do about this instance, and what would prevent the next one.

### A. Completion, integration and CI

#### F-1: Story 16.3's completion exists only in the uncommitted working tree, again across repositories

**Sources:** `git status` (36 `module/validation/story-16-3-current-20261115/*` files, four test sources, the
spec and `sprint-status.yaml` modified; six untracked `attempts/` folders and `audit-final.py`);
`references/Hexalith.EventStore` dirt (` M …/DaprTestPrerequisiteDiagnosticsTests.cs`,
` M …/GeneratedApiSmokePreflightDiagnosticsTests.cs`, `?? …/DaprReadModelStoreDecoratorTests.cs`) against
gitlink `d24bd5166`; `git show HEAD:…/sprint-status.yaml` (`16-3-…: review`);
`spec-16-3-…md:279-281` ("nothing from this pass is committed or pushed").

The same class of defect happened twice before in this epic:

- 16.1 was reopened after `done` because root `main` pointed at unpushed EventStore and Tenants commits
  (`spec-16-1-…md:308`, commit `5f48f3f3`).
- 16.3 review pass 2 found the committed root depending on uncommitted EventStore APIs
  (`spec-16-3-…md:146`).

`check-root-submodules.py` passed in each case, because it checks gitlinks and not submodule content dirt.

**Instance: fix now (A-49).** **Prevention:** the done transition must fail while any submodule the story
changed has content dirt against its staged gitlink.

#### F-2: Package-mode CI cannot build the final state, and Story 16.3 has never run in CI

**Sources:**

- Run 43766448146 job 132972518035: `prepare-module-build` exit 2 with HXW011 (Platform `ddb1c0b1` has no
  release tag), HXW009/HXW007 (Builds `39973bfc` vs Platform-pinned `e2bbbd08`) and HXW010. Run 43739286901
  at `ed6eedc1` fails identically.
- `ed6eedc1` (`build: sync local changes via /pushall`) moved ten gitlinks, including Platform to an
  untagged head.
- The 16.3 tests use APIs that only EventStore `d24bd5166` contains (`git tag --contains d24bd5166` → none).
  The Builds package pin is `HexalithEventStoreVersion` 5.1.1 (`references/Hexalith.Builds/Props/Directory.Packages.props:150`).
- Consumers: `Story16_3FailureStore.cs:13`, `Story16_3EvidenceTests.cs:51-69`,
  `ConversationsAppHostRuntimeBoundaryTest.cs:147,290`.
- The last green CI, `c34dc3c1`, predates `bd91c2c6`.
- `deferred-work.md` has no 16.3 entry for the release dependency.
- The handoff release-train item still cites the 4.0.x cohort.

So even after the tuple is repaired, the slnx (`-warnaserror`) cannot compile `IntegrationTests` or
`AppHost.Tests` until EventStore publishes these APIs and the tuple bumps its pin. 16.3's evidence calls
HXW011/HXW009/HXW010 "advisories" (`spec-16-3-…md:218-219`), while CI treats the same diagnostics as fatal.
Lenses: verification-gap, adversarial.

**Instance: fix now (A-50).** **Prevention:** `/pushall` should refuse a root gitlink tuple that fails
`prepare-build --mode package`. A story whose consumer code needs unreleased platform APIs is not done until
a ledger entry names the release dependency.

#### F-3: The default Keycloak-enabled local topology cannot start

**Sources:** `src/Hexalith.Conversations.AppHost/KeycloakRealms/hexalith-realm.json:377`. The
`conversations-tenant-access` client description is 300 characters, against Keycloak's 255-character column.
The length history is 233 at `bd948eca`, 237 at `c9e6fdeb`, then **300 at `3ce45bfb`** (16.1 review pass 9,
2026-11-02). 16.3 observed the failure: the realm import was rejected and the baseline was `BLOCKED`
(`spec-16-3-…md:211-219`). That spec recorded it only as "needs separately scoped realm correction", with no
ledger entry or action item. No topology test pins description length.

This is a cross-story defect: 16.1 introduced it and only 16.3's baseline could see it.

**Instance: fix now (A-51).** **Prevention:** a topology test that bounds every realm client description at
255 characters.

### B. Code at the story boundaries (verified lens findings)

#### F-4: Duplicate-event semantics diverge between domain replay and 16.2 projection replay

**Sources:**

- The domain side accepts a duplicate. `src/Hexalith.Conversations/Replay/ConversationReplayVerifier.cs:89-97`
  and its test `ConversationReplayVerifierTest.cs:64-76` accept the same `EventId` at a later stream position
  for `ParticipantAdded` and `ConversationProjectChanged`, as a no-op duplicate delivery.
- The 16.2 projection side rejects it. The binding includes the stream `Position`
  (`ConversationProjectionEventRecord.cs:47-54`). `Admit` marks any differing binding `MetadataContradictory`
  (`ConversationProjectionMaterializer.cs:928-942`), and `AllowsPersistence` then refuses the generation.
- Position-only `MessageId` values and caller-supplied contract `EventId` values share one `_bindings` map
  (`:693`, `:860`, `:900`).

Lenses: edge-case and adversarial, independently.

A history the domain accepts as valid therefore never projects again, and no repair path exists. Before 16.2
the materializer deduplicated on `EventId` only. Whether EventStore can persist such a history in production
is **unproven** (verdict PLAUSIBLE). The AD-8 frozen row ("same identity, different binding → contradictory")
and the domain verifier cannot both be right for these two event types.

A related unproven case is the adversarial lens's observation that contradictory input for an existing
conversation is rejected before any pending marker is written (`ConversationAsyncProjectionHandler.cs:180-189`
vs `:244`). The previous generation stays readable, and terminal reconcile re-dispatches into the same
rejection.

**Instance: decision and spec reconciliation (A-52).** **Prevention:** when a story redefines identity or
duplicate semantics, check the domain replay verifier as well as the projection.

#### F-5: Public behavior changed without disclosure

**Sources:**

- `ConversationCommandAvailabilityV1.LastEvaluatedAt` used to carry `freshness.ProjectionGeneratedAt`
  (`git show 0f068ad7:…/ConversationProjectionMaterializer.cs`, the `DefaultCommandEligibility` call). It now
  carries `ReplayAnchorAt ?? NoReplayAnchor`, the 1970 sentinel (`ConversationProjectionMaterializer.cs:398`).
  The handoff never mentions `LastEvaluatedAt`.
- The legacy `/project` response serializes `ConversationProjectedReadModels` with the internal
  `[JsonInclude]` `ReplayAnchorAt` and `ReplayStateHash` (`ConversationProjectedReadModels.cs:58-66`,
  `ConversationProjectionHandler.cs:119`).
- The 16.1 public-denial release note is still deferred (`deferred-work.md`, 2026-11-02 section).
- The REST list returns 503 for a missing or contradictory index (16.2 pass-1 V6).

The shape stays unchanged and the snapshot tests stay green, but these semantics changed. Lens: adversarial.

**Instance: fix now, as documentation (A-53).** **Prevention:** "public shape unchanged" is not "public
behavior unchanged". Record semantic changes for every public field the story touches.

#### F-6: The platform handoff makes safety claims the code does not support

**Sources:**

- `module/platform-handoff.md:473` says "a stuck tenant denies silently". When the stuck delivery is a
  revocation retried without limit, the `Healthy` record at the earlier checkpoint keeps authorizing, because
  16.1 decision (3) has no time-based staleness (`ConversationTenantSnapshotHealth.cs:56`).
- `:597-602` covers a full rollback only. With multiple replicas now supported, a rolling 16.2 rollout lets
  pre-16.2 replicas rewrite v2 indexes as v1. After the rollout those indexes read `Rebuilding`, and only
  `TenantCreated` or the deferred shared rebuild can restore them.
- `:30` claims `DAPR_EXECUTABLE_NOT_FOUND` for the AppHost lane. Only `ConversationGatewayLiveFixture.cs:526`
  calls `RequireDaprExecutable`.
- The release-train item is stale (see F-2).

Lens: adversarial. The orchestrator verified each line.

**Instance: fix now (A-54).** **Prevention:** safety statements in the handoff should cite the test that
proves them.

#### F-7: Live-lane boundary gaps between 16.2 and 16.3

**Sources:** after terminal reconcile, `Story16_3EvidenceTests.cs:234-241` asserts only that the dispatch
reference is no longer pending. The 16.2 v2 `Ready` lifecycle and watermarks are checked only indirectly, at
the start of whichever scenario runs next (`:198-205`). Lens: adversarial.

All three lenses agree on a second gap. The AppHost injects the gateway origin from EventStore's `http`
endpoint in every execution mode (`ConversationsAppHostTopology.cs:116`). The server accepts plain HTTP only
for loopback (`ConversationEventStoreGatewayRegistration.cs:34-36`), and no test covers publish mode
(`ConversationsAppHostTopologyTest.cs:331-342`, `:442`). The AppHost is `IsPublishable=false` test
infrastructure and Platform owns hosting, so the impact is limited.

**Instance: defer (folded into A-55; the publish-mode note goes into A-54).**

### C. Aggregate views

#### F-8: Architecture delta

The ownership split landed as designed:

- the checkpointed writer, recovery worker and history range reads in EventStore `Projections/Checkpointed/`;
- the pure transition and durable store in Tenants;
- preflight diagnostics and the store decorator in EventStore `Testing.Integration`;
- adapters only in Conversations;
- no second reconciler, and no direct-handler live proof.

One new coupling runs the wrong way. `ConversationReplayStateCanonicalizer.cs:50` calls the EventStore
**internal** `ReadModelBatchCanonicalJson.Serialize` through
`<InternalsVisibleTo Include="Hexalith.Conversations.Server" />`
(`references/Hexalith.EventStore/src/Hexalith.EventStore.Client/Hexalith.EventStore.Client.csproj:13`). That
attribute was added in EventStore `4307efc67` (2026-10-09), and 16.2 is its first Conversations consumer.

The persisted `ReplayStateHash` therefore depends on an unversioned internal API, and neither repository pins
it with a golden vector. `epic-16-context.md:48` requires "a versioned EventStore API and golden vectors first".

**Instance: defer to the EventStore owner (A-56).**

#### F-9: Duplication map

- `Story16_2TenantIndexLiveTests.cs:150-180` (a private `LiveReplica`) rebuilds the composition already in
  `Story16_1Replica.cs:28-60`.
- `Story16_1LiveSidecar.cs:155-215` repeats the daprd resolution, launch and health loop of
  `ConversationGatewayLiveFixture.cs:342-345,529-625`. It was never moved onto 16.3's shared
  `RequireDaprExecutable`.
- The 16.1 and 16.2 lanes write to the shared `dapr init` Redis at `localhost:6379`
  (`Story16_1LiveFixture.cs:21,96`), while 16.3 owns a private Redis.
- Two more local `TimeProvider` fakes were added (`ConversationReplayDeterminismTest.cs:538`,
  `ConversationTenantIndexLifecycleTest.cs:467`), joining about ten existing ones.

**Instance: defer (A-55).** **Prevention:** before writing a new live helper, extend the previous story's
helper or the EventStore `Testing.Integration` one (the boundary rule for test harness helpers).

#### F-10: God-class and size growth

`ConversationProjectionMaterializer.cs` is now 1,300 lines (+244/−40 in 16.2). It now carries identity
binding, anchor derivation, eligibility timing and materialization, with a nested `ProjectionBuilder` at
`:685`. Other large files the epic touched:

- `ConversationAsyncProjectionHandler.cs`: 1,038 lines
- `ConversationsAppHostRuntimeBoundaryTest.cs`: 722 lines (+118/−48)
- `ConversationProjectionReadModelWriter.cs`: 550 lines (+124)

These files were already large; the epic grew them incrementally.

**Instance: accept.** Prefer extracting replay binding and anchor derivation when F-4 is resolved.

#### F-11: Pattern divergence

16.1 split each live helper into its own one-type file (`Story16_1*.cs`). 16.2 and 16.3 nest private helper
types inside test classes instead (`Story16_2TenantIndexLiveTests.cs:143,150`,
`ConversationReplayDeterminismTest.cs:534-538`), which is borderline under the one-type-per-file rule.

**Instance: accept (low).**

#### F-12: Spec-to-implementation reconciliation

| Divergence | Source | Disposition |
| --- | --- | --- |
| Entry ceremony: the AD-5 envelope, owner qualifications, ACTIVE hold and source-binding repair were waived for all three stories | `spec-16-1-…md:31`, `spec-16-2-…md:22`, `spec-16-3-…md:25` | Accepted deviation (human decisions) |
| No `docs/release-evidence/story-16.N-final-record-v2.*` pair exists (`6/6/0/0/0/0` required by `epic-16-context.md:73`); all three were waived for native xUnit proof | `ls docs/release-evidence` | Accepted deviation (human decisions) |
| AD-7 erase lifecycle and tenant shared rebuild were deferred | 16.2 decisions 2–3; `deferred-work.md` | Accepted deviation; deferrals tracked |
| `epic-16-context.md:7` says "Stories 16.2 and 16.3 remain"; `:24` says "16.2 needs its own entry decision"; Transitions/Erase/Rebuild still read as delivered scope | file | Reconcile (A-57) |
| `epics.md:271` (AR-2) and `epic.md` still say no Epic 16 work may start while the hold is ACTIVE | files | Reconcile (A-57) |
| `sprint-status.yaml` still holds the 2026-10-22 question at 12.1 ("Story 16.3 is still backlog and gates 12.1. Should I retain the gate…") | `fd4035f2` | Reconcile (A-57) |
| The ledger entry "Run the Story 16.1 release train" has no resolution note, yet `a421f5ce` consumed EventStore 4.0.4 / Tenants 7.0.0 and CI compiled 16.1/16.2 green at `c34dc3c1` | `deferred-work.md:1158` | Reconcile (A-57) |

### D. Process lessons

#### F-13: The prerequisite phase produced tooling that all three stories then waived

**Sources:**

- 84 commits from 2026-10-22 to 2026-11-01 (`12bd5c62^..0f068ad7`) came before the first runtime commit,
  `1a4d5db8`.
- Eight prerequisite specs (`spec-epic-16-*.md`).
- The decision log shows a new preparation plan chosen on 10-23, 10-25 (twice), 10-27 (twice), 10-28 and
  10-30 (`spec-16-1-…md:21-29`).
- That phase left 24 Epic-16-specific scripts in `_bmad/scripts` (about 6,050 lines), 7,186 lines of tests,
  three tooling schemas of about 1.4 MB each, and planning packages prerequisites-v1, adoption v1/v2 and
  tooling v1/v2/v3.

All three stories then waived the gates those artifacts serve. The tooling-v3 binding is stale:

- `test_held_selected_v3_emits_no_runtime_outputs` fails (`deferred-work.md`, "Re-bind or retire").
- `verify_story_16_3.py` returns `FAIL`/1 `SOURCE_DRIFT` (`spec-16-3-…md:190-192`).

Epic 7 retro item 35 ("so Epic 8+ specs stop re-importing waived ceremony") has not landed, and this epic
repeated the pattern.

**Instance: fix now (A-58, retire).** **Prevention:** when entry ceremony blocks, offer the native-proof
waiver first, before another preparation plan.

#### F-14: Qualification evidence committed tool caches and binaries into the repository

**Sources:**

- `module/validation/epic-16-published-artifact-qualification`: 17,256 tracked files, 1,894 MiB of logical
  blob size.
- `module/validation/epic-16-prerequisite-implementation`: 26,215 files, 310 MiB.
- Across them: 1,712 `.dll`, 37 `.exe`, 30 `.pdb`, 27 `.nupkg` (about 37 MB each), 18 `.so`, and 14,112 `.txt`.
- They entered through `/pushall` sweep `46ca7bf3` and `acd8b0b5`.
- Their NuGet `isolated/http-cache` paths cannot be materialized on Windows. That forced
  `tools/checkout-windows.py` (211 lines, with hard-coded attempt prefixes at `:16-27`), the CI changes
  `f98b6026`, `fe530bf4` and `12ef673b`, and `spec-protect-windows-source-checkout.md`, which is still
  `in-progress`.

**Instance: owner decision on retention (A-59).** Accepted evidence stays immutable unless the owner decides
otherwise. **Prevention:** evidence capture should retain digests and manifests rather than tool caches, and
an ignore guard should keep `module/validation/**/isolated/` out of the tree.

#### F-15: Review-loop cost was concentrated in 16.1 and driven by re-reported deferrals

**Sources:**

- 16.1 went through 11 review passes with 172 triage rows: 75 reject, 45 defer, 38 patch, 7 intent gap,
  7 bad spec.
- The spec contains 90 "carried row" re-reports of items that were already deferred.
- 16.1 was reopened after `done` (`5f48f3f3`).
- 16.2 and 16.3 each finished in two passes.

When this retrospective gave its lenses the open ledger entries as known items, the lenses produced no
re-reports and found new boundary defects (F-4 to F-7).

**Instance: process change (A-60).** Epic 7 item 36 already owns protocol cost.

#### Positive findings

- Every story's declared ACs have native proof. The runtime behavior re-ran clean in this retrospective
  (see below).
- 16.2 scoped hard. It deferred two items with no producer (rebuild and erase) before implementation, and
  closed in two review passes.
- Mutation-style probes appear in the record: 16.1 pass 10 removed `scope.Count == 1`; 16.1 pass 3 showed all
  12 new cases fail against the previous source (`spec-16-1-…md:162`).
- The epic's real outcome is in place: tenant access survives restart and multiple replicas without
  redelivery, replay identity no longer reads the clock, and live terminal reconcile goes through the
  production route.

#### Lens findings dropped after checking

- The ungated AppHost fact `GatewayProvenanceShouldUseTheOwningProjectFrameworkAndSdk`: false. CI passed
  `AppHost.Tests` +14 at `c34dc3c1` with it present; it came from `e06ce67d`, not an Epic 16 story commit.
- The `AppHost.Tests.csproj:18` reference condition: rejected as false in 16.3 pass 2.
- The parameterless `AddConversationTenantAccess` with no store, and the null `Domain` path: rejected in
  16.2 pass 2.
- The writer's watermark repair, reconcile over an erased index, and missing `metadata`: rejected in 16.2
  passes 1–2.
- Fixture disposal masking and malformed observer JSON: rejected low in 16.3 pass 2.
- An `InvalidOperationException` surfacing as an untyped 500: rejected low in 16.2 pass 1 (B12/E2).
- The shared `tenants:read` worker identity: already deferred to the EventStore owner (dedicated
  permission entry).
- Bypassing a host-supplied tenant signal: low; no adopter registers one.

## Behavior verification

The epic changed runtime behavior, so its live flows were exercised end to end here. This run used a
source-mapped Debug build into a disposable output under the ignored `artifacts/` directory, and the native
xUnit runner.

- **Inputs:** root `ad31afd6` plus the uncommitted working tree; EventStore `d24bd5166` plus its uncommitted
  tests; Tenants `d73267fd`; Platform `ddb1c0b1`; Builds `39973bfc`.
- **Build:** `hexalith-module prepare-build --mode source` exited 0; the `IntegrationTests` Debug build
  finished with 0 warnings and 0 errors.
- **Run:**
  `dotnet <IntegrationTests.dll> -class *Story16_1EvidenceTests -class *Story16_2TenantIndexLiveTests -class *Story16_3EvidenceTests -automated sync -failSkips -parallel none`
- **Result: 15/15 passed** (16.1: 7, 16.2: 3, 16.3: 5), with 0 failed, skipped or not-run, in 16.0 s.
- **What that covers:** live Dapr and Redis persisted tenant-access end state, restart without redelivery,
  two-replica convergence and first-write races, the v2 tenant-index lifecycle reads, and authenticated
  production `project/v2/reconcile` terminal recovery with duplicate and newer-progress safety.
- **Retained output:** XML, logs and the prepare result are in this session's scratchpad (`behavior/`). The
  tracked `module/validation/story-16-3-current-20261115/` evidence was not touched.
- **Not exercised:** the Keycloak-enabled default topology (known broken, F-3), package-mode compilation (F-2),
  and publish-mode hosting (F-7).

## Previous-retro follow-through

The previous retrospective, Epic 11, has items 45–48, all `done` in `sprint-status.yaml`. Every earlier item
that is not `done` is listed below. "No evidence" is limited to the Epic 16 range and the cited artifacts.

| Exact selector | Observed follow-through | Proposed status |
| --- | --- | --- |
| Epic `4` + action `Add a mechanical final-record check for Epic 5 story completion that verifies test counts, file lists, changed docs/evidence, and public-contract-shape diff state from the final working tree.` | No Epic 16 evidence | Retain `in-progress` |
| Epic `5` + action `Keep release-facing documentation aligned with Epic 5 attestation state without claiming approval.` | Standing obligation; no closure evidence | Retain `open` |
| `epic-6-retro-item-27-create-approved-successor-work-for-a-dur` | Delivered by 16.1: durable checkpointed tenant-access snapshot, gap detection, restart and two-replica proof (`Story16_1EvidenceTests` 7/7, re-run here), `SINGLE-REPLICA-ONLY` removed. "Freshness" means missing or unproven, not time-based (16.1 decision 3; F-6) | **`done`** (confirmed) |
| `epic-6-retro-item-28-create-approved-successor-work-for-deter` | Delivered by 16.2: event-derived anchor and hash, a two-clock determinism test, a zero-write ledger, and truthful missing or erased index reads (`Story16_2TenantIndexLiveTests` 3/3, re-run here). The erase lifecycle is deferred | **`done`** (confirmed) |
| `epic-6-retro-item-29-add-explicit-preflight-diagnostics-for-a` | Delivered by 16.3: `APPHOST_ENDPOINT_NOT_READY` and `DAPR_CONTROL_PLANE_PORT_COLLISION` in EventStore, and live terminal reconcile (`Story16_3EvidenceTests` 5/5, re-run here). The completion is still uncommitted (F-1) | **`in-progress`** (confirmed; `done` once A-49 lands) |
| `epic-7-retro-item-33-make-historical-mode-flag-post-candidate` | No Epic 16 evidence | Retain `open` |
| `epic-7-retro-item-34-reconcile-gate-documentation-and-routes` | The stale V14 header comment remains (`sprint-status.yaml:41-43`) | Retain `open` |
| `epic-7-retro-item-35-reconcile-epic-7-planning-authority-and` | Not landed; Epic 16 repeated the pattern (F-13) | Retain `open` |
| `epic-7-retro-item-36-reduce-the-completion-protocol-s-commit` | Not landed; F-15 measures the continuing cost | Retain `open` |
| `epic-7-retro-item-37-keep-an-independent-mutation-style-revie` | Positive follow-through in the 16.1 and 16.3 review logs; it is a standing obligation | Retain `open` |
| `epic-8-retro-item-39-successor-gate-compatibility` | No Epic 16 evidence; all generated-pair gates were waived | Retain `open` |
| `epic-9-retro-item-40-add-a-routine-current-tree-conformance-c` | No Epic 16 evidence | Retain `open` |

## Action items

All items are **proposed**. This retrospective applies no code fix, spec reconciliation, commit or push.
Owners name accountable roles, not accepted assignments.

| ID | Action / completion evidence | Proposed owner | Sources |
| --- | --- | --- | --- |
| `epic-16-retro-item-49-commit-story-16-3-completion-across-repositories` | Commit and push the three EventStore test files first (EventStore commitlint), then a root `build(deps)` gitlink bump, then the 16.3 resolution commit (spec, sprint row, tests, evidence), each validated with the pinned commitlint. Add a done-transition check that fails on content dirt in any changed submodule. | Story 16.3 owner / Dev workflow | F-1 |
| `epic-16-retro-item-50-restore-package-mode-ci` | Repair the root tuple (Platform at a tagged release, Builds at the Platform-pinned commit, tool in range) so `prepare-module-build` passes. Publish an EventStore release containing `d24bd5166` and bump the Builds `HexalithEventStoreVersion`. Done when `ci / build-and-test` and `aspire-tests` are green with nonzero `Story16_3EvidenceTests`. Record the release dependency in `deferred-work.md` until it lands. Add a `/pushall` package-mode preflight. | Release / CI owner, EventStore owner | F-2 |
| `epic-16-retro-item-51-fix-keycloak-realm-client-description` | Shorten the `conversations-tenant-access` description to 255 characters or fewer, add a topology test bounding every client description, and re-run the default-Keycloak baseline. | Conversations AppHost owner | F-3 |
| `epic-16-retro-item-52-reconcile-duplicate-event-identity-semantics` | Decide whether a same-`EventId` later-position `ParticipantAdded`/`ProjectChanged` is valid history (domain verifier) or contradictory (AD-8 binding). Align both, separate the `MessageId` and `EventId` identity namespaces, and add a projection test over a domain-accepted duplicate history. Decide how contradictory input for an existing generation becomes visible on reads. | Projection owner / Domain owner (decision) | F-4 |
| `epic-16-retro-item-53-disclose-epic-16-public-behavior-changes` | Release notes and handoff text for the 16.1 unsafe-tenant denial change (the existing deferral), the `LastEvaluatedAt` anchor/sentinel semantics, the list 200→503 change, and the internal replay fields on the legacy `/project` response (or exclude them). | Release owner / Tech writer | F-5 |
| `epic-16-retro-item-54-correct-platform-handoff-safety-claims` | Correct the fail-open stuck-revocation statement and add a lag alert owner action. Add rolling-update guidance for the 16.2 index (recreate cutover or a disclosed demotion). Narrow the `DAPR_EXECUTABLE_NOT_FOUND` claim. Rewrite the release-train item against current pins, and note the publish-mode gateway origin. | Conversations / Platform handoff owner | F-6, F-7 |
| `epic-16-retro-item-55-harden-epic-16-live-lane-boundaries` | Assert the v2 `Ready` lifecycle and watermarks after each 16.3 recovery. Move `Story16_1LiveSidecar` onto `RequireDaprExecutable`. Give the 16.1/16.2 lanes a private or port-resolved Redis. Reuse `Story16_1Replica` in 16.2. | Test owner | F-7, F-9 |
| `epic-16-retro-item-56-publish-versioned-replay-canonicalizer` | Expose a public, versioned EventStore canonicalizer with golden vectors, and retire the `InternalsVisibleTo` entry for `Hexalith.Conversations.Server`. | EventStore owner | F-8 |
| `epic-16-retro-item-57-reconcile-epic-16-planning-authority` | Update `epic-16-context.md`, `epic.md`, AR-2, the stale 12.1 question comment and the 16.1 release-train ledger entry to the as-built and waived state, so the Epic 12–15 specs stop re-importing the hold. | Product / Release owner | F-12, F-13 |
| `epic-16-retro-item-58-retire-epic-16-successor-tooling` | Retire the Epic 16 tooling and prerequisite pytest suites through `conftest.py`, as was done for adoption v1/v2. Mark the tooling v1–v3 and adoption packages historical, and close the re-bind deferral as retired. | Dev workflow / Evidence tooling owner | F-13 |
| `epic-16-retro-item-59-decide-qualification-evidence-retention` | Owner decision on the roughly 2.2 GB of tracked qualification binaries and caches: keep them, or replace them in a separately approved history-preserving step with digest manifests. Add an ignore guard for `module/validation/**/isolated/`, and keep tool caches out of future evidence capture and `/pushall`. | Release / Repository owner | F-14 |
| `epic-16-retro-item-60-pass-known-deferrals-to-code-review` | Feed the story spec's open `deferred-work.md` entries to `bmad-code-review` lenses as known items, so passes stop re-reporting them. | Dev workflow | F-15 |

## Acceptance verdict

**Verdict: `accepted-with-open-items`. Criteria: declared, as amended by the owner decisions recorded in each
story spec. Jerome confirmed this machine verdict on 2026-11-16, choosing it over rejection until A-49/A-50
land.**

| Declared criterion | Evidence |
| --- | --- |
| 16.1: restart without redelivery and a second replica observe the same persisted state, health and checkpoint; one coherent snapshot decides; only `Healthy` allows; owner tests pass in mapped Debug with zero skips | Completion runs in `spec-16-1-…md` (Tenants 98/98, Server 1586/1586, Contracts 648/648, live 7/7, EventStore checkpointed 103/103). Re-run here: `Story16_1EvidenceTests` **7/7** |
| 16.2: byte-identical canonical replay state, anchor and hash across two clocks; zero query writes in every matrix state; lanes pass with baselines unchanged | `spec-16-2-…md:252-279` (Server 1675, Integration 39, Contracts 648, snapshots 6 and 1, conformance 296 and 90). Re-run here: `Story16_2TenantIndexLiveTests` **3/3** |
| 16.3: every matrix row executes with zero failures, skips or not-run; authenticated wire recovery is durable and query-visible; retries preserve newer progress; fixtures restore. Waived checks stay explicit | `spec-16-3-…md:262-281` (186 native tests, 19/19 runner controls). Re-run here: `Story16_3EvidenceTests` **5/5**. Waivers recorded as waived, never PASS |
| Epic final-record pairs (`6/6/0/0/0/0`) and the AD-5 entry gates | **Waived** by the owner for all three stories (F-12); no pair claimed |
| Completeness | `story_count: 3`, `pending_stories: []`. This rests on the **uncommitted** working-tree `sprint-status.yaml` for 16.3 (F-1) |

Open items that carry the acceptance: A-49 (commit the 16.3 completion) and A-50 (package-mode CI cannot
build the final state) are the first two actions. The defects in F-3 to F-6 are named, owned and open. This
verdict covers Epic 16's scoped deliverables. It does not establish provider parity, Platform deployment
qualification, Keycloak-enabled operation or release approval.

## Open questions

- Is a same-`EventId` later-position `ParticipantAdded`/`ProjectChanged` reachable in persisted production
  history (F-4)? The answer decides whether A-52 is a defect fix or a verifier tightening.
- Jerome chose to write the tracker now, before A-49. The retrospective's sprint-status changes therefore sit
  in the same uncommitted file as the 16.3 `review → done` edit, and both land with A-49.
- No story-session transcript was available, so the reasons behind the 10-22 to 11-01 preparation loop are
  known only from the spec decision log.
