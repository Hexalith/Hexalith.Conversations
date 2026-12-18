---
title: "Restore focused conformance coverage"
type: chore
ticket: 7
created: '2026-12-18'
status: in-review
assignee: "Conversations Engineering"
baseline_revision: '47607579840c580ee8bd5b09b1b5370748a45af7'
route: full
route_source: auto
risk: high
review: thorough
review_source: pinned
lenses_ran: [blind-hunter, edge-case-hunter, verification-gap, intent-alignment]
review_loop_iteration: 0
context:
  - _bmad-output/test-artifacts/trace/traceability-matrix-epic-conversations--e9.md
  - _bmad-output/test-artifacts/trace/missing-cases-epic-conversations--e9.csv
  - docs/runbooks/current-change-validation.md
  - _bmad-output/initiative-conversations/architecture-conversations/architecture-conversations.md
  - docs/release-evidence/conformance-case-dispositions-v1.json
  - docs/release-evidence/conformance-case-dispositions-v1-quality-approval.json
  - module/platform-handoff.md
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Traces:** R1, R2

**Problem:** Quality / CI retained 104 missing portable cases for this story. A successful suite can currently conceal lost assertions.

**Approach:** Restore the exact facts at Story 9.2 strength. Bind fresh portable executions and supporting projection results to the tested source for independent review.

**Row 68 decision** — The requirement owner approved this interpretation on 2026-12-18.

> I approve the revised interpretation of row 68 as requirement owner. Cross-tenant rejection may persist exactly one content-free accepted-route position barrier, with zero foreign data, conversation or index writes. Partial replay must report truthful freshness. Full tenant-wide recovery must still restore Current detail and list results. Preserve the original test identity, historical evidence and FR-20 obligations.

## Boundaries & Constraints

**Always:** Preserve FR-20, SM-C1, archived inputs and signed evidence. Keep historical receipt verification outside routine module CI. Require explicit Quality / CI review before credit.

**Never:** Substitute external passes, widen public APIs, reference Server from portable, seed recovery to claim freshness or change production, CI, dependencies or approvals. Leave G1–G2, joint enforcement and A-1 closure to 9.8.

## I/O & Edge-Case Matrix

| ID | Scenario | Input / State | Expected Output / Behavior | Error Handling |
|---|---|---|---|---|
| R1 | G3, 66 | Immediate coordinator dispatch through Dapr Redis | Persist exact detail and index keys and converge on duplicate | Reject mismatched keys or missing scenarios |
| R1 | G3, 68 | Append, partial retry, outage and foreign input | Verify bounded failures and the approved barrier | Reject data leakage or any other write on rejection |
| R1 | G3, 68 | Index loss then single-stream replay | List goes from Unavailable to Rebuilding without query backfill. Restored detail is Current | Reject false list freshness |
| R1 | G3, 68 | Verified tenant-wide recovery | Both detail and list are Current | Keep full recovery open until independently proven under 16.4 |
| R1 | G4, 74 | v1 pointer | Resolve exact Contracts snapshot, assembly and 196 types | Fail on wrong name, missing file, assembly or count drift |
| R1 | G5, 77 | Generated fixture | Validate disk readback and original committed delivery read-only | Reject corrupt bytes or absent delivery |
| R1 | G6, 97 and 101–103 | Signed report and decision | Verify all 32 regular blobs at the signed commit | Reject altered hashes, escapes, nonregular modes and unauthorized supersession |
| R2 | E1, 96 | Declared-order UTF-8 tab/LF payload | Match digest in the original portable fact | TestSupport alone earns no credit |

</frozen-after-approval>

## Code Map

- Use the approved ledger's `coverageStory`, appended decisions and `acceptedSource` spans at `inventory.acceptedRevision` across 14 classes. Pre-removal tree `c658641f3e82e28ee9fed9bccac2596d8be72327` supplies TestSupport adaptations. Compare all assertions with the accepted version.
- Under `tests/Hexalith.Conversations.TestSupport/`, reuse RepositoryLocator, GitFacts.ReadRegularBlobAsync, EvidenceManifest, BoundaryAssertions and AssertionLedger. Pin source `c6670fac7347ecd7240f7bab7e5e23147c8dfc65` and decision digests independently.
- Read `docs/release-evidence/projection-read-store-population-story-6.4-v4.md` and the AD-7 recovery handoff. A single stream cannot certify tenant coverage.

## Tasks & Acceptance

**Execution:**

- [x] In `tests/Hexalith.Conversations.Conformance.Tests/ReleaseBaselineValidationTest.cs` and sibling `ReleaseConformanceArtifactGenerationTest.cs`, restore 74 and 77. Use a partial baseline class for H10. Keep v4 and in-memory checks. Reread private temporary output and validate `docs/release-evidence/release-conformance-artifact-v1-fixture.json`.
- [x] In `tests/Hexalith.Conversations.Conformance.Portable.Tests/Hexalith.Conversations.Conformance.Portable.Tests.csproj`, add release-review sources from `tests/review/portable/` using the original namespace. Restore H01–H13 by ledger class, including independent extraction, generation, reconciliation, workload and UX verification. Replay frozen inputs in scratch. For 39 and 46 prove unique file ownership, exact consumption and three ServiceDefaults deletions.
- [x] In `tests/review/portable/SuccessMetricReportAndAttestationValidationTest.cs`, restore E1 and G6. Check report, summary, decision, OQ-2, payload and source bindings. Retain the four-entry ceiling and signed-evidence exclusion. Present relocations individually for review.
- [x] In `tests/Hexalith.Conversations.IntegrationTests/Projections/ConversationProjectionGatewayDispatchLiveTests.cs`, compare both persisted models across duplicate dispatch. Bind both gateway and population classes, Server.Tests' ConversationAsyncProjectionHandlerTest and internal DerivedProjectionKeyConformanceTest to 66/68 in `tests/review/portable/ProjectionReadStorePopulationProofValidationTest.cs`.
- [x] In `tests/Hexalith.Conversations.Server.Tests/Projections/ConversationAsyncProjectionHandlerTest.cs`, verify the exact barrier key, position and dispatch ID. Use `tests/Hexalith.Conversations.IntegrationTests/Epic16/Story16_2TenantIndexLiveTests.cs` to demonstrate partial replay with an untouched peer tenant.
- [x] Test matrix faults, including false replay freshness and foreign writes, in the affected classes. In `tests/review/test_conformance_coverage.py`, reconcile fresh results and produce `docs/release-evidence/conformance-case-coverage-v1.json` for Quality / CI review and 9.8.

**Acceptance Criteria:**

- R2 — When measured, each assigned ID shall have one portable PASS bound to the same candidate, assembly digest, test definition and raw receipt.
- R1 — If history or evidence is unavailable, skipped, stale or mismatched, the affected case shall receive no credit.
- R1 — Before acceptance, Quality / CI shall review each mapping and assertion change against the original obligation and FR-20, including replay and isolation differences.

## Implementation Notes

The [renewed inventory](../../../../../docs/release-evidence/conformance-case-dispositions-v2.json) updates the row 96 corroboration and handoff pointer. Its [separate decision](../../../../../docs/release-evidence/conformance-case-dispositions-v2-quality-approval.json) retains the v1 assignments. The reconciler checks both decisions against their respective inventory digests and rejects substitution. Row 96 still requires its original portable fact.

Of the 104 accepted method bodies, 74 match after ignoring comments, indentation and blank lines. The other 30 adapt evidence access, add checks or extract helpers. Review the referenced helpers alongside each changed span. Rows 66 and 68 retain the historical claims and additionally require passing current projection scenarios with matching test definitions, run IDs, execution times and assembly digests.

The [case report](../../../../../docs/release-evidence/conformance-case-coverage-v1.json) maps 104 exact portable passes to the approved v2 inventory, including 98 FR-20 closure IDs and six Story 9.2 UX cases. Each mapping includes the accepted and current method spans. Preserve `.artifacts/conformance-review/05ba110f-5d0d-4bf7-91ab-38a1a602a5a9/` with the report to verify the mapping, four original TRX files and assemblies. Earlier captures remain intact.

### Quality / CI acceptance of focused evidence

On 2026-12-18 the conversation user replied “accept” to the Story 9.7 results presented for Quality / CI acceptance. This decision covers the 104 portable mappings, 17 byte-identical archived inputs and two supersessions in the submitted Debug evidence. It applies only to [the measured report](../../../../../docs/release-evidence/conformance-case-coverage-v1.json) with SHA-256 `3ae293af4cbf892f00be9f7045a34fb436dbbd33444254eb65295f23035e17ec` and capture `05ba110f-5d0d-4bf7-91ab-38a1a602a5a9` against the approved Story 9.6 v2 inventory. The report retains its pre-decision review and credit fields so the submitted bytes remain verifiable.

Row 68 covers the single content-free accepted-route barrier and partial replay with Current detail and a Rebuilding list. Story 16.4 still owes independent proof of Current detail and list after tenant-wide recovery. FR-20 and all existing approvals remain unchanged. The decision grants no waiver, joint execution credit, A-1 closure or release authority. Story 9.7 remains in review pending full validation.

For Story 9.8, collect fresh package-mapped Release results using `mapped "$package_result" uv run --frozen python tests/review/test_conformance_coverage.py --collect` in an isolated checkout after restore. The collector enables the review sources and runs the supporting projects first. The ticket tool declined `note epic-portable-conformance-oracle 8` because that ticket already has a plan or status.

## Plan Change Log

- 2026-12-18 — Measured the six reviewed test files over `caa78dd40d270012d5fee0873977a2af6e255fbb` with all 12 recorded gitlinks in an isolated checkout. Candidate SHA-256 is `c9f7a69067f0ecc1dfb9abd8d31354a4d2c2dac320369f852335325cae3753cc`. The approved scope, plan baseline, v1 and v2 decisions and row 68 interpretation remain unchanged.

## Review Triage Log

The four reviewers examined the change from the original plan baseline. Findings refer to the first capture at the current revision, retained for comparison. All patch items below were applied and remeasured. Full validation remains blocked as recorded below.

| Finding | Verdict | Evidence and action |
|---|---|---|
| Blind 1 | high · patch | Both fresh readers joined class and method with a dot. Compare the fields individually. |
| Blind 2 | medium · patch | The zero check visited only present counters. Require the complete xUnit counter set. |
| Blind 3 | false | The collector passes no filters. Comparing the ordinary and review TRX multisets independently found all 312 ordinary results. Joint enforcement belongs to 9.8. |
| Blind 4 | high · patch | Reconciliation wrote a new report before comparing the submitted hashes. Make verification read-only. |
| Blind 5 | high · patch | The candidate path list missed originals whose absence is asserted. Check those exact locations during reconciliation. |
| Blind 6 | medium · patch | Mapping hash syntax alone cannot identify the producer. Retain the producer mapping and verify its hash and mode. |
| Blind 7 | medium · patch | Ancestry alone admits other gitlinks. Compare the recorded baseline links with the captured links. |
| Blind 8 | high · patch | The final count misses overwritten or erased writes. Check the store-wide write sequence and final bytes. |
| Blind 9 | medium · patch | The original detail ETag was checked only before the detail query. Check both models across the recovery queries. |
| Blind 10 | false | The duplicate obligation requires convergence of persisted model values and row count. The gateway compares both serialized models and the single row. Storage ETag stability on duplicate dispatch is not required. |
| Blind 11 | medium · patch | Renaming the result alone triggered metadata validation before lookup. Supply an internally consistent replacement. |
| Blind 12 | medium · patch | The report omitted four extra requirements and a direct reference to the row 68 interpretation. Include both in the review material. |
| Blind 13 | medium · patch | The original ignored receipts cannot be retrieved from the tracked report alone. Supply the verified local archive with the review. |
| Edge 1 | high · patch | Python accepted a shifted class boundary. Check the exact tuple. |
| Edge 2 | high · patch | The portable projection reader had the same ambiguity. Compare class and method separately. |
| Edge 3 | high · patch | A second display name can hide the same fact definition. Count exact class and method pairs. |
| Edge 4 | medium · patch | Only the first renewed approval checked its exact request reference. Apply that comparison to each append. |
| Edge 5 | medium · patch | The missing-scenario fixture left the old definition in place. Validate the coherent index first. |
| Edge 6 | high · patch | Restoring an original signed input could reuse a stale pass. Reject reappearance. |
| Edge 7 | high · patch | Replacing an assembly and capture hash could overwrite the comparison target. Require equality with the existing report. |
| Gap 1 | high · patch | Add original PRD and implementation-file reappearance faults for rows 90 and 102. |
| Gap 2 | high · patch | Exercise shifted class and method boundaries on assigned and supporting receipts. |
| Gap 3 | medium · patch | Prove scenario rejection after successful receipt indexing. |
| Gap 4 | high · patch | Prove a forbidden write followed by the allowed barrier still fails. |
| Intent 1 | high · patch | Final bytes alone cannot prove the one-write limit. Preserve the final-state assertion alongside the write check. |
| Intent 2 | false | Capture verified all 12 checkouts against their recorded pins. Reopening those isolated results does not claim the shared Builds checkout was measured. |
| Intent 3 | false | The user supplied the v2 approval in the current revision. Its bytes remain unchanged and no coverage credit is inferred. The archive accompanies the report. |

## Design Notes

Use additive portable compilation for release review. Run unfiltered and retain every existing routine test. Share evidence readers while preserving distinct assertions and identities for all 95 rejected retirements.

## Verification

- Use `run-with-temp` and the mapped runbook with exact gitlinks. Build portable with `-p:ConformanceEvidenceReview=true` in isolated output. Run Server.Tests, IntegrationTests, internal then portable with `dotnet <assembly> -failSkips -trx <receipt>`. Preserve separate results and test the fault cases.
- `run-with-temp uv run --frozen pytest -q tests/review` must reconcile 104 IDs and reject bad receipts. Before done require the full mapped solution build, each maintained project including integrations and live AppHost, and the tooling suite.

### Current results

- `mapped "$source_result" uv run --frozen python tests/review/test_conformance_coverage.py --collect` produced report SHA-256 `3ae293af4cbf892f00be9f7045a34fb436dbbd33444254eb65295f23035e17ec`. Full logs are in `.artifacts/9.7-reviewed-ei52cLSf/`.
- The mapped Debug run passed Server 2,048, integration 60, internal 91 and portable review 416, with zero skips. The ordinary portable TRX contained 312 passes, all retained. The 104 assigned cases include two ordinary checks and 102 review-only checks. Two additional review tests exercise faults. Row 66 has six supporting passes and row 68 has twelve. The negative checks caught an overwritten foreign write and false Current list freshness. Detail and index bytes and ETags stayed unchanged across queries.
- The [local review archive](../../../../../.artifacts/story-9.7-05ba110f-5d0d-4bf7-91ab-38a1a602a5a9/story-9.7-review.zip) has SHA-256 `537337e56d31f67da62d9b2233936dfde9b90b498a795b64096d5e586a6b272a`. It includes the [case comparison](../../../../../.artifacts/story-9.7-05ba110f-5d0d-4bf7-91ab-38a1a602a5a9/quality-review.html), source patch, raw evidence and import instructions. Keep it with the report because Git ignores local receipts. After importing into a separate checkout, `run-with-temp uv run --frozen python tests/review/test_conformance_coverage.py --reconcile 05ba110f-5d0d-4bf7-91ab-38a1a602a5a9` confirmed byte equality without writing and `run-with-temp uv run --frozen pytest -q tests/review` passed 129 tests. The same checks passed in the measurement and shared workspaces.
- The other Debug projects passed domain 189, Client 213, Contracts 705, TestSupport 44, Admin Web 14 and AppHost 26 with the live boundary enabled. DeletionConformance could not build. The story remains open.
- `dotnet tool run hexalith-module -- prepare-build --manifest module/hexalith.module-manifest.v2.json --mode source --workspace "$TMPDIR/source-mapping" --output json` failed with HXW009 using 6.17.6. The cached CLI matching the owned Builds pin (6.21.0) prepared source mode. `dotnet "$HOME/.nuget/packages/hexalith.builds.module.cli/6.21.0/tools/net11.0/any/Hexalith.Builds.Module.Cli.dll" prepare-build --manifest module/hexalith.module-manifest.v2.json --mode package --workspace "$TMPDIR/owned-package-mapping" --output json` returned HXW011. Platform and Release must resolve the missing release tag for `30c21c8211580bb3ee81666b1e04e90a6364203c` before package qualification.
- `mapped "$source_result" dotnet restore Hexalith.Conversations.slnx -m:1` and `mapped "$source_result" dotnet build Hexalith.Conversations.slnx --no-restore -m:1` exited 1 with NU1903 on Microsoft.Bcl.Cryptography 10.0.2 in the deletion tool. The focused command `mapped "$source_result" dotnet build tests/Hexalith.Conversations.DeletionConformance.Tests -m:1` confirmed the same failure. Its `dotnet test --project tests/Hexalith.Conversations.DeletionConformance.Tests/Hexalith.Conversations.DeletionConformance.Tests.csproj --no-build --no-restore` exited 1 with no executable. Dependency changes are outside this plan.
- `mapped "$source_result" dotnet nuget why tools/Hexalith.Conversations.DeletionConformance/Hexalith.Conversations.DeletionConformance.csproj Microsoft.Bcl.Cryptography` traced 10.0.2 to Microsoft.IdentityModel.Tokens 8.23.0. The deletion tool falls outside the direct reference in `Directory.Build.props` that selects the centrally declared 11.0.1. Extending it requires separate dependency authorization.
- `mapped "$source_result" uv run --frozen pytest -q` had 34 passes, one failure and two setup errors. The Release graph and portable surface checks reject the Debug mapping with HXW006. Repeat under the required package mapping before completion.

## Code Review

### 2026-12-18

> **Code review complete.** 8 `decision-needed` resolved (0 remaining), 57 `patch`, 5 `defer`, 13 rejected.

Scope: Group A chunk (13 of 56 files, +1,510 / -129 lines, 1,956 diff lines, plan baseline `47607579`; `HEAD` rebased onto `a1994d0e` as `c9c1799c` during lens execution with Group A's diff unchanged). Groups B, C, D, E1, and E2 remain for follow-up runs.

- [ ] [Review][Patch] F5 (high, intent-alignment+verification-gap): Coverage report and local capture 05ba110f are stale relative to rebased HEAD c9c1799c (outside Group A) [docs/release-evidence/conformance-case-coverage-v1.json:17] — Outside the 13-file Group A diff: `docs/release-evidence/conformance-case-coverage-v1.json` (Group E2) and `.artifacts/conformance-review/05ba110f-5d0d-4bf7-91ab-38a1a602a5a9/capture.json` record `baselineRevision` `caa78dd4` (not an ancestor of rebased `HEAD` `c9c1799c`) and `references/Hexalith.Builds` `3dd0b297` (whereas `c9c1799c` pins `b3f1e2a9` v6.22.0 and `.github/hexalith-ci.json` updated `buildsTag` to `v6.22.0`; the working-tree Builds submodule is also rewound to `bfa77871`). `reconcile()` fails on lines 194, 197, and 199 until a fresh capture is collected on the rebased revision with aligned submodules.
  - Resolved (Option A → `patch`): Align `references/Hexalith.Builds` to `b3f1e2a9` (v6.22.0) and re-run `--collect` once after applying chosen Group A patches.
- [ ] [Review][Patch] F9 (medium, blind-hunter): ReviewEvidence.ResolveModule falls back silently to sibling '..' directory and swallows failure codes [tests/review/portable/ReviewEvidence.cs:14-23] — When `references/<module>` fails `ResolveRepositoryAsync` for any reason (including `REPOSITORY_PATH_ESCAPE`, `GIT_TIMEOUT`, or `GIT_UNAVAILABLE`), `ResolveModule` discards `result.Code`/`result.Message` and silently falls back to `../<name>` without checking the active source mapping or pinned gitlink revision, allowing `for-each-ref --contains` callers to query an unrelated sibling repo.
  - Resolved (Option A → `patch`): Remove the sibling `../<name>` fallback (or restrict to an authorized source-mapping path) and surface non-`REPOSITORY_UNAVAILABLE` error codes directly.
- [ ] [Review][Patch] F11 (medium, blind-hunter+edge-case-hunter+intent-alignment+verification-gap): DuplicateGatewayDeliveryShouldConvergeWithoutChangingPersistedState omits ETag, raw JSON, and companion-key checks [tests/Hexalith.Conversations.IntegrationTests/Projections/ConversationProjectionGatewayDispatchLiveTests.cs:168-193] — Compares only re-serialized typed DTO bytes without asserting non-null unchanged `ETag`s (`first.ETag == second.ETag`, `firstIndex.ETag == index.ETag`), raw `JsonObject` bytes, dispatch-ledger key, or `listResult.FreshnessState`. A redundant Redis write or unmodeled-field mutation passes undetected. (Note: `ReadModelEntry.ExpiresAtUtc` is `internal` so not accessible here; also verify live coordinator behavior because prior triage Blind 10 said ETag stability was not required.)
  - Resolved (Option A → `patch`): Check live `NamedProjectionDispatchCoordinator` duplicate behavior; assert non-null unchanged `ETag`s if preserved, plus raw `JsonObject` comparison and dispatch-ledger key / `listResult.FreshnessState`.
- [ ] [Review][Patch] F16 (medium, blind-hunter+edge-case-hunter): capture() builds in-place with --no-incremental and hashes/copies only <project>.dll [tests/review/capture_conformance.py:114-122] — `dotnet build --no-incremental` leaves stale files in `bin/<configuration>/net11.0/`, and `capture()` hashes and copies only `<project>.dll`, omitting referenced product/test-support/platform DLLs, `.deps.json`, and `.runtimeconfig.json` (and reads DLL/TRX twice without checking DLL symlink).
  - Resolved (Option A → `patch`): Clean `bin/<config>/net11.0` before build, single-read copy/hash `<project>.dll` (checking non-symlink), and single-read parse `<lane>.trx` without changing `capture.json`'s schema.
- [ ] [Review][Patch] F28 (medium, intent-alignment): source_binding hashes raw CRLF vs LF bytes, reporting 0/104 exact matches despite 74/104 identical bodies [tests/review/test_conformance_coverage.py:87-107] — Because restored files use CRLF while `af51d8f` uses LF, 0 of 104 cases have `acceptedSpanSha256 == currentSpanSha256` even though 74 of 104 match after CRLF->LF normalization. Reviewers inspecting `conformance-case-coverage-v1.json` alone cannot distinguish the 74 CRLF-only cases from the 30 body-changed cases without re-reading and normalizing both files.
  - Resolved (Option A → `patch`): Keep raw `acceptedSpanSha256`/`currentSpanSha256` and add normalized span-equality metadata (`normalizedSpanEqual`) to the report.
- [x] [Review][Defer] F60 (low, intent-alignment): RequireProjectionRuns hashes live codeBase path instead of archived DLL copy (outside Group A) [tests/review/portable/ProjectionReadStorePopulationProofValidationTest.cs:443-445] — deferred (Option A): Outside Group A; held for the Group B follow-up review run.
- [x] [Review][Defer] F61 (low, intent-alignment): SuccessMetricReportAndAttestationValidationTest misses some tampering tests (outside Group A) [tests/review/portable/SuccessMetricReportAndAttestationValidationTest.cs:61-743] — deferred (Option A): Outside Group A; held for the Group B follow-up review run.
- [x] [Review][Defer] F62 (low, intent-alignment): Story 9.6 verifier changes (851 lines) bundled into Story 9.7 patch [tests/review/test_conformance_dispositions.py:1] — deferred (Option A): Keep bundled since `c9c1799c` is already pushed to `origin/main` with linear history and force-push banned; cross-reference `c9c1799c` in both story plans.
- [ ] [Review][Patch] F1 (high, blind-hunter+edge-case-hunter+intent-alignment+verification-gap): GenerateAndSaveFixtureArtifactFile does not compare generated bytes to committed fixture [tests/Hexalith.Conversations.Conformance.Tests/ReleaseConformanceArtifactGenerationTest.cs:188-221]
- [ ] [Review][Patch] F2 (high, blind-hunter+edge-case-hunter+intent-alignment): candidate() omits .gitignore/.gitattributes/.gitmodules while .csproj wildcards ../review/portable/*.cs [tests/review/capture_conformance.py:63-81]
- [ ] [Review][Patch] F3 (high, blind-hunter): verify_mapping ignores Entries.Path so external Debug source checkouts go unverified [tests/review/capture_conformance.py:46-60]
- [ ] [Review][Patch] F4 (high, blind-hunter+edge-case-hunter): Python git() helpers are duplicated without --no-replace-objects, timeout, -z, and GIT_* isolation [tests/review/capture_conformance.py:22-23]
- [ ] [Review][Patch] F6 (medium, verification-gap): Portable compile-surface verification never evaluates ConformanceEvidenceReview=true [tests/Hexalith.Conversations.Conformance.Portable.Tests/Hexalith.Conversations.Conformance.Portable.Tests.csproj:58-60]
- [ ] [Review][Patch] F7 (medium, blind-hunter+edge-case-hunter): WriteIndented JSON serializers omit NewLine='\n', failing on Windows against LF evidence [tests/Hexalith.Conversations.Conformance.Tests/ReleaseConformanceArtifactGenerationTest.cs:195]
- [ ] [Review][Patch] F8 (medium, blind-hunter+edge-case-hunter): Raw temp-directory paths fail RepositoryLocator.HasLinkedAncestor when TMPDIR traverses a symlink [tests/Hexalith.Conversations.Conformance.Tests/ReleaseBaselineValidationTest.cs:97-136]
- [ ] [Review][Patch] F10 (medium, blind-hunter+intent-alignment+verification-gap): BaselinePointerShouldRejectDrift omits snapshot-side and missing-baseline negative mutations [tests/Hexalith.Conversations.Conformance.Tests/ReleaseBaselineValidationTest.cs:95-122]
- [ ] [Review][Patch] F12 (medium, blind-hunter+edge-case-hunter+intent-alignment): Story16_2TenantIndexLiveTests.QueryWithoutWritesAsync leaves keys/peer queries unchecked, discards Detail, and allows null==null ETags [tests/Hexalith.Conversations.IntegrationTests/Epic16/Story16_2TenantIndexLiveTests.cs:144-218]
- [ ] [Review][Patch] F13 (medium, blind-hunter+edge-case-hunter): check_archived_paths omits relocated _bmad-output/planning-artifacts/architecture.md [tests/review/capture_conformance.py:36-43]
- [ ] [Review][Patch] F14 (medium, blind-hunter+edge-case-hunter): capture() leaves sibling MSBuild hook env vars unchecked and verify_mapping skips symlinked ancestor check [tests/review/capture_conformance.py:46-47]
- [ ] [Review][Patch] F15 (medium, blind-hunter+edge-case-hunter+verification-gap): verify_mapping rejects valid ManagedAuthority SourceMapping payloads and cites outdated Builds 6.21 [tests/review/capture_conformance.py:49-60]
- [ ] [Review][Patch] F17 (medium, blind-hunter+edge-case-hunter): capture() sets no timeout on dotnet build or dotnet <dll> [tests/review/capture_conformance.py:120-130]
- [ ] [Review][Patch] F18 (medium, blind-hunter): capture() crashes before writing capture.json when dotnet exits without writing a TRX [tests/review/capture_conformance.py:137-142]
- [ ] [Review][Patch] F19 (medium, blind-hunter+edge-case-hunter): git show sites omit regular-blob ls-tree mode guards and '--' / pin-field checks [tests/review/test_conformance_dispositions.py:481-518]
- [ ] [Review][Patch] F20 (medium, blind-hunter+edge-case-hunter): check_dependencies misses symlinked/uninitialized submodules and status.showUntrackedFiles=no [tests/review/capture_conformance.py:88-91]
- [ ] [Review][Patch] F21 (medium, blind-hunter+edge-case-hunter): reconcile() does not validate exact key set of runs[lane] before spreading **record [tests/review/test_conformance_coverage.py:194-261]
- [ ] [Review][Patch] F22 (medium, blind-hunter): verify_lane() uses host-OS Path(codeBase).is_absolute(), breaking cross-platform reconciliation [tests/review/test_conformance_coverage.py:176-178]
- [ ] [Review][Patch] F23 (medium, blind-hunter+edge-case-hunter): index_receipt() ignores RunInfos, extra UnitTest children, empty testListId, and empty adapter version [tests/review/test_conformance_coverage.py:122-154]
- [ ] [Review][Patch] F24 (medium, blind-hunter+edge-case-hunter): sys.flags.optimize is not checked in reconcile() or at import of review Python modules [tests/review/test_conformance_coverage.py:187]
- [ ] [Review][Patch] F25 (medium, blind-hunter+intent-alignment+verification-gap): reconcile() capture-level guards, G6 checks, and verify_lane() path/symlink checks lack fault tests [tests/review/test_conformance_coverage.py:172-271]
- [ ] [Review][Patch] F26 (medium, blind-hunter+verification-gap): Synthetic TRX fault tests in test_conformance_coverage.py depend on gitignored .artifacts/ capture [tests/review/test_conformance_coverage.py:274-382]
- [ ] [Review][Patch] F27 (medium, verification-gap): test_mapping_binds_configuration_and_producer_payload skips escaped JSON, root/module mismatches, and symlinks [tests/review/test_conformance_coverage.py:398-413]
- [ ] [Review][Patch] F29 (medium, blind-hunter+edge-case-hunter): check_result() in test_conformance_dispositions.py allows extra TRX containers/siblings, RunInfos, and None==None startTime [tests/review/test_conformance_dispositions.py:508-547]
- [ ] [Review][Patch] F30 (medium, blind-hunter+edge-case-hunter): check_decisions() does not enforce approvedOn >= requestedOn or strict YYYY-MM-DD [tests/review/test_conformance_dispositions.py:372-388]
- [ ] [Review][Patch] F31 (medium, blind-hunter+edge-case-hunter): check_payload() omits exact row keys, path uniqueness, and 64-hex sha256 validation [tests/review/test_conformance_dispositions.py:393-401]
- [ ] [Review][Patch] F32 (medium, blind-hunter+edge-case-hunter): .gitattributes omits EOL-preservation for hashed review files (other portable .cs, tests/review/*.py, template.md) [.gitattributes:202-203]
- [ ] [Review][Patch] F33 (low, blind-hunter): source_binding docstring promises helper-file digests it does not return [tests/review/test_conformance_coverage.py:87-106]
- [ ] [Review][Patch] F34 (low, blind-hunter): GenerateAndSaveFixtureArtifactFile negative '{}' probe exits on hash before ValidateArtifact [tests/Hexalith.Conversations.Conformance.Tests/ReleaseConformanceArtifactGenerationTest.cs:199-200]
- [ ] [Review][Patch] F35 (low, blind-hunter): GenerateAndSaveFixtureArtifactFile XML summary says it writes to evidence path [tests/Hexalith.Conversations.Conformance.Tests/ReleaseConformanceArtifactGenerationTest.cs:186]
- [ ] [Review][Patch] F36 (low, blind-hunter): ReviewEvidence.RoundTrip writes temp file before checking containment [tests/review/portable/ReviewEvidence.cs:56-72]
- [ ] [Review][Patch] F39 (low, blind-hunter): SerializeToUtf8Bytes(index.Value) runs before index.Value.ShouldNotBeNull() [tests/Hexalith.Conversations.IntegrationTests/Projections/ConversationProjectionGatewayDispatchLiveTests.cs:189-192]
- [ ] [Review][Patch] F40 (low, blind-hunter+edge-case-hunter): AssertOnlyAcceptedBarrierAsync leaves sentinel key 'after-rejection' in store [tests/Hexalith.Conversations.Server.Tests/Projections/ConversationAsyncProjectionHandlerTest.cs:296-316]
- [ ] [Review][Patch] F41 (low, blind-hunter): RejectionProofShouldRejectForeignWritesOrContents couples first two cases on one store and misses edge cases [tests/Hexalith.Conversations.Server.Tests/Projections/ConversationAsyncProjectionHandlerTest.cs:280-294]
- [ ] [Review][Patch] F42 (low, edge-case-hunter): verify_mapping double-reads mapping.json instead of parsing from one read_bytes() [tests/review/capture_conformance.py:47-58]
- [ ] [Review][Patch] F43 (low, blind-hunter): capture() calls write_text without explicit encoding='utf-8' [tests/review/capture_conformance.py:117]
- [ ] [Review][Patch] F44 (low, blind-hunter+edge-case-hunter): source_binding has fragile signature/brace parsing, missing bounds/short/symlink/mode guards, and no unit tests [tests/review/test_conformance_coverage.py:86-106]
- [ ] [Review][Patch] F45 (low, blind-hunter): reconcile() indexes parents[5] before verify_lane checks codeBase depth [tests/review/test_conformance_coverage.py:204-216]
- [ ] [Review][Patch] F46 (low, blind-hunter): main() checks REPORT symlink only after capture/reconcile and writes non-atomically [tests/review/test_conformance_coverage.py:442-446]
- [ ] [Review][Patch] F47 (low, edge-case-hunter): test_reconcile_all_assigned_passes compares parsed dicts instead of exact canonical bytes [tests/review/test_conformance_coverage.py:283-287]
- [ ] [Review][Patch] F48 (low, blind-hunter+edge-case-hunter): outside-run fault sets startTime to run['started'] instead of begin - 1us [tests/review/test_conformance_coverage.py:333-334]
- [ ] [Review][Patch] F49 (low, blind-hunter): substitution fault changes only codeBase without testing storage-only or paired substitution [tests/review/test_conformance_coverage.py:355-356]
- [ ] [Review][Patch] F50 (low, blind-hunter+edge-case-hunter): audited_cases() splits only on '##' headings and does not skip fenced code blocks [tests/review/test_conformance_dispositions.py:98-103]
- [ ] [Review][Patch] F51 (low, blind-hunter): bound_file() omits NUL check before is_symlink() [tests/review/test_conformance_dispositions.py:81-96]
- [ ] [Review][Patch] F52 (low, blind-hunter): read_json() does not reject symlinks on LEDGER/SUCCESSOR/REQUEST [tests/review/test_conformance_dispositions.py:65-66]
- [ ] [Review][Patch] F53 (low, blind-hunter): preservation() hardcodes ownerApproval path instead of SOURCE_FILES['ownerApproval'] [tests/review/test_conformance_dispositions.py:185-186]
- [ ] [Review][Patch] F54 (low, blind-hunter+edge-case-hunter): accepted_cases()/check_cases() lack str/list/non-bool guards and check keys before fields() [tests/review/test_conformance_dispositions.py:125-150]
- [ ] [Review][Patch] F55 (low, blind-hunter): check_corroboration() does not validate acceptedSourceSha256 format/value standalone [tests/review/test_conformance_dispositions.py:492-520]
- [ ] [Review][Patch] F56 (low, blind-hunter): test_review_faults tests null migrationRowSha256 only on non-migrated cases[0] [tests/review/test_conformance_dispositions.py:714-715]
- [ ] [Review][Patch] F57 (low, edge-case-hunter): check_decisions() ignores custom request.inventorySha256 and hardcodes AUTHORITY_REFERENCE [tests/review/test_conformance_dispositions.py:379-382]
- [ ] [Review][Patch] F58 (low, blind-hunter): ReviewEvidence.cs uses LF line endings instead of repository CRLF C# convention [tests/review/portable/ReviewEvidence.cs:1]
- [ ] [Review][Patch] F59 (low, blind-hunter): .gitattributes EvidenceManifest entries omit whitespace=cr-at-eol [.gitattributes:199-200]
- [x] [Review][Defer] F37 (low, blind-hunter+edge-case-hunter): BaselineSurvivabilityClassification deduplicates overlapping or duplicate suite entries [tests/review/portable/ReleaseBaselineValidationTest.cs:72-78] — deferred: Pre-existing in accepted Story 9.2 method (`af51d8f`) against immutable, SHA-256-pinned `release-baseline-v1.json` (11+3 distinct). Changing it would break exact accepted-body parity without protecting against an active bug.
- [x] [Review][Defer] F38 (low, blind-hunter): CommittedBaselineRecordShouldExist omits positive totals and suiteClasses array length assertions [tests/review/portable/ReleaseBaselineValidationTest.cs:31-48] — deferred: Pre-existing in accepted Story 9.2 method (`af51d8f`) against immutable, SHA-256-pinned `release-baseline-v1.json` (248/248/214/14). Changing it would break exact accepted-body parity without protecting against an active bug.

#### Rejected

- R7 (`blind-hunter`, `false`): [B3b] ReviewEvidence.ResolveModule does not validate path against trailing separator, empty, rooted, or '..' [tests/review/portable/ReviewEvidence.cs:14-23] — False positive: unreachable input from all callers in the repository.
- R23 (`blind-hunter`, `medium`): [B11b] Gating ../review/portable/*.cs behind ConformanceEvidenceReview leaves 37 files uncompiled in default CI [tests/Hexalith.Conversations.Conformance.Portable.Tests/Hexalith.Conversations.Conformance.Portable.Tests.csproj:58-60] — Rejected per step 3d: enabling these files in routine CI contradicts the frozen plan's Boundaries & Constraints (keep historical receipt verification outside routine module CI; never change CI; defer joint enforcement to Story 9.8).
- R37 (`blind-hunter`, `false`): [B15e] reconcile() skips remaining 13 docs/release-evidence sourceArtifacts via else: continue [tests/review/test_conformance_coverage.py:238-252] — False positive: intentional filtering for `relocationsAndSupersessions`; all 13 files are already verified at `SIGNED_SOURCE` and on disk by the bound portable lane.
- R64 (`edge-case-hunter`, `false`): [E8] ResolveModule probes root or parent when path is empty, rooted, or ends with separator [tests/review/portable/ReviewEvidence.cs:14-20] — False positive: unreachable input from all callers in the repository.
- R65 (`edge-case-hunter`, `false`): [E9] ReviewEvidence.Blob collides in AssertionLedger when path == 'revision' [tests/review/portable/ReviewEvidence.cs:30-31] — False positive: unreachable hypothetical input; no caller or repository file named `revision` exists.
- R75 (`edge-case-hunter`, `false`): [E19] capture() write_text without encoding='utf-8' fails UTF-8 decoding on non-ASCII paths [tests/review/capture_conformance.py:117-142] — False positive: `json.dumps` defaults to `ensure_ascii=True`, so non-ASCII paths cannot produce invalid UTF-8.
- R79 (`edge-case-hunter`, `low`): [E23] when() truncates 7-digit TRX ticks to 6 microseconds [tests/review/test_conformance_coverage.py:109-112] — Rejected per step 3d: rarely visible (sub-microsecond inversion only, while C# checks full `DateTimeOffset` and Python captures `started`/`finished` at microsecond precision) and fixing adds custom timestamp-parsing complexity.
- R97 (`edge-case-hunter`, `false`): [E41] Removed working-tree bound_file checks on row 96 source/helper in check_corroboration [tests/review/test_conformance_dispositions.py:506-512] — False positive: intentional improvement binding historical corroboration to its executed revision rather than mutable working-tree bytes.
- R98 (`edge-case-hunter`, `medium`): [E42] Commit message claims 104 portable cases restored while 102 require ConformanceEvidenceReview=true [tests/Hexalith.Conversations.Conformance.Portable.Tests/Hexalith.Conversations.Conformance.Portable.Tests.csproj:58-60] — Rejected per step 3d: compiling/enabling all 102 cases in routine CI contradicts the frozen plan's Boundaries & Constraints (keep historical receipt verification outside routine module CI; never change CI; defer joint enforcement to Story 9.8).
- R108 (`intent-alignment`, `medium`): [IA1] Routine CI excludes all 102 restored portable cases, not only G6 (and failSkips is false) [tests/Hexalith.Conversations.Conformance.Portable.Tests/Hexalith.Conversations.Conformance.Portable.Tests.csproj:58-60] — Rejected per step 3d: contradicts frozen plan Boundaries & Constraints (keep historical receipt verification outside routine module CI; never change CI; defer joint enforcement to Story 9.8).
- R109 (`intent-alignment`, `false`): [IA2] G3 supporting tests mostly run against fakes or direct handler calls rather than coordinator + Dapr Redis [tests/review/test_conformance_coverage.py:33-58] — False positive against plan / rejected per step 3d: the frozen plan explicitly specifies these exact supporting test classes for Story 9.7.
- R113 (`intent-alignment`, `medium`): [IA4] G3 row 68 semantic difference (1 barrier write, Rebuilding list vs 0 writes, Current list) [tests/Hexalith.Conversations.Server.Tests/Projections/ConversationAsyncProjectionHandlerTest.cs:298-306] — Rejected per step 3d: explicitly approved in the frozen plan's Row 68 decision (changing it would edit human-owned frozen intent).
- R119 (`intent-alignment`, `false`): [IA8b] All 104 rows remain pending Quality / CI (credit: 0) with no separate Story 9.7 approval artifact [docs/release-evidence/conformance-case-coverage-v1.json:1] — False positive: intentional design per frozen plan ('Require explicit Quality / CI review before credit').
