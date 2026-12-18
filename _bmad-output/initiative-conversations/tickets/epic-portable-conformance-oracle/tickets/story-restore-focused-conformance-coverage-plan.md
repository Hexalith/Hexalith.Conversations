---
title: "Restore focused conformance coverage"
type: chore
ticket: 7
created: '2026-12-18'
status: in-progress
assignee: "Conversations Engineering"
baseline_revision: '47607579840c580ee8bd5b09b1b5370748a45af7'
route: full
route_source: auto
risk: high
review: ''
review_source: ''
lenses_ran: []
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

The [case report](../../../../../docs/release-evidence/conformance-case-coverage-v1.json) maps all 104 assigned identities to individual portable passes. Each mapping includes the accepted and current method spans. The local capture lives under `.artifacts/conformance-review/338badc6-81e1-481b-abbc-6ee915353ca2/`. Preserve it with the report to verify the original TRX files and assemblies. The report binds the tested working files by digest and records the committed baseline separately.

Quality / CI review is pending for all mappings, the 17 archived inputs and two supersessions. Row 68 covers the accepted-route barrier and partial replay. Story 16.4 still owes independent tenant-wide recovery proof. No credit, A-1 closure or release authority is claimed.

For Story 9.8, collect fresh package-mapped Release results using `mapped "$package_result" uv run --frozen python tests/review/test_conformance_coverage.py --collect` in an isolated checkout after restore. The collector enables the review sources and runs the supporting projects first. The ticket tool declined `note epic-portable-conformance-oracle 8` because that ticket already has a plan or status.

## Plan Change Log

## Review Triage Log

## Design Notes

Use additive portable compilation for release review. Run unfiltered and retain every existing routine test. Share evidence readers while preserving distinct assertions and identities for all 95 rejected retirements.

## Verification

- Use `run-with-temp` and the mapped runbook with exact gitlinks. Build portable with `-p:ConformanceEvidenceReview=true` in isolated output. Run Server.Tests, IntegrationTests, internal then portable with `dotnet <assembly> -failSkips -trx <receipt>`. Preserve separate results and test the fault cases.
- `run-with-temp uv run --frozen pytest -q tests/review` must reconcile 104 IDs and reject bad receipts. Before done require the full mapped solution build, each maintained project including integrations and live AppHost, and the tooling suite.

### Current results

- The mapped Debug run passed Server 2,048, integration 60, internal 91 and portable review 416, with zero skips. Review retained all 312 ordinary portable tests. The 104 assigned cases include two ordinary checks and 102 review-only checks. Two additional review tests exercise faults. `run-with-temp uv run --frozen pytest -q tests/review` passed 117 tests in both the isolated checkout and the shared workspace. Reconciliation of the retained capture reproduced the report byte for byte.
- The other Debug projects passed domain 189, Client 213, Contracts 705, TestSupport 44, Admin Web 14 and AppHost 26 with the live boundary enabled. DeletionConformance could not build. The story stays in progress.
- `dotnet tool run hexalith-module -- prepare-build --manifest module/hexalith.module-manifest.v2.json --mode source --workspace "$TMPDIR/source-mapping" --output json` failed with HXW009 using 6.17.6. Running the cached CLI matching the owned Builds pin (6.21.0) prepared source mode. Its package mode returned HXW011 because the pinned Platform commit has no local release tag.
- `mapped "$source_result" dotnet restore Hexalith.Conversations.slnx -m:1` and `mapped "$source_result" dotnet build Hexalith.Conversations.slnx --no-restore -m:1` exited 1 with NU1903 on Microsoft.Bcl.Cryptography 10.0.2 in the deletion tool. The focused command `mapped "$source_result" dotnet build tests/Hexalith.Conversations.DeletionConformance.Tests -m:1` confirmed the same failure. Its `dotnet test --project tests/Hexalith.Conversations.DeletionConformance.Tests/Hexalith.Conversations.DeletionConformance.Tests.csproj --no-build --no-restore` exited 1 with no executable. Dependency changes are outside this plan.
- `mapped "$source_result" uv run --frozen pytest -q` had 34 passes, one failure and two setup errors. The Release graph and portable surface checks reject the Debug mapping with HXW006. Repeat under the required package mapping before completion.
