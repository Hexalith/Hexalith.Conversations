---
title: "Restore focused conformance coverage"
type: chore
ticket: 7
created: '2026-12-18'
status: draft
assignee: "Conversations Engineering"
baseline_revision: 'db482f4963ad78f46aec978565fa38c7cf905548'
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

## Boundaries & Constraints

**Always:** Preserve FR-20, SM-C1, archived inputs and signed evidence. Keep historical receipt verification outside routine module CI. Require explicit Quality / CI review before credit.

**Never:** Substitute external passes, widen public APIs, reference Server from portable, seed recovery to claim freshness or change production, CI, dependencies or approvals. Leave G1–G2, joint enforcement and A-1 closure to 9.8.

## I/O & Edge-Case Matrix

| ID | Scenario | Input / State | Expected Output / Behavior | Error Handling |
|---|---|---|---|---|
| R1 | G3, 66 | Immediate coordinator dispatch through Dapr Redis | Persist exact detail and index keys and converge on duplicate | Reject mismatched keys or missing scenarios |
| R1 | G3, 68 | Append, partial retry, outage, foreign event, deletion and replay | Check bounded failures, isolation, no query backfill and restored generation | Withhold credit for unresolved differences |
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

- [ ] In `tests/Hexalith.Conversations.Conformance.Tests/ReleaseBaselineValidationTest.cs` and sibling `ReleaseConformanceArtifactGenerationTest.cs`, restore 74 and 77. Use a partial baseline class for H10. Keep v4 and in-memory checks. Reread private temporary output and validate `docs/release-evidence/release-conformance-artifact-v1-fixture.json`.
- [ ] In `tests/Hexalith.Conversations.Conformance.Portable.Tests/Hexalith.Conversations.Conformance.Portable.Tests.csproj`, add release-review sources from `tests/review/portable/` using the original namespace. Restore H01–H13 by ledger class, including independent extraction, generation, reconciliation, workload and UX verification. Replay frozen inputs in scratch. For 39 and 46 prove unique file ownership, exact consumption and three ServiceDefaults deletions.
- [ ] In `tests/review/portable/SuccessMetricReportAndAttestationValidationTest.cs`, restore E1 and G6. Check report, summary, decision, OQ-2, payload and source bindings. Retain the four-entry ceiling and signed-evidence exclusion. Present relocations individually for review.
- [ ] In `tests/Hexalith.Conversations.IntegrationTests/Projections/ConversationProjectionGatewayDispatchLiveTests.cs`, compare both persisted models across duplicate dispatch. Bind both gateway and population classes, Server.Tests' ConversationAsyncProjectionHandlerTest and internal DerivedProjectionKeyConformanceTest to 66/68 in `tests/review/portable/ProjectionReadStorePopulationProofValidationTest.cs`.
- [ ] Test matrix faults, including false replay freshness and foreign writes, in the affected classes. In `tests/review/test_conformance_coverage.py`, reconcile fresh results and produce `docs/release-evidence/conformance-case-coverage-v1.json` for Quality / CI review and 9.8.

**Acceptance Criteria:**

- R2 — When measured, each assigned ID shall have one portable PASS bound to the same candidate, assembly digest, test definition and raw receipt.
- R1 — If history or evidence is unavailable, skipped, stale or mismatched, the affected case shall receive no credit.
- R1 — Before acceptance, Quality / CI shall review each mapping and assertion change against the original obligation and FR-20, including replay and isolation differences.

## Implementation Notes

## Plan Change Log

## Review Triage Log

## Design Notes

Use additive portable compilation for release review. Run unfiltered and retain every existing routine test. Share evidence readers while preserving distinct assertions and identities for all 95 rejected retirements.

## Verification

- Use `run-with-temp` and the mapped runbook with exact gitlinks. Build portable with `-p:ConformanceEvidenceReview=true` in isolated output. Run Server.Tests, IntegrationTests, internal then portable with `dotnet <assembly> -failSkips -trx <receipt>`. Preserve separate results and test the fault cases.
- `run-with-temp uv run --frozen pytest -q tests/review` must reconcile 104 IDs and reject bad receipts. Before done require the full mapped solution build, each maintained project including integrations and live AppHost, and the tooling suite.

## Open Questions

1. Row 68 retains zero writes on cross-tenant input and Current detail and list after full replay. Should the original gate remain blocked pending matching results, or does the requirement owner have a reviewed interpretation covering the accepted-route barrier and partial replay? Record the authority and remaining full-recovery proof separately.
