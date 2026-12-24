---
title: '13.1 Validate historical projection proof and approve the predecessor chain'
type: feature
ticket: 1
created: '2026-12-24'
status: built
baseline_revision: 'aa7c33f433d776c3c856e2b8e1b4474f59ddd55b'
route: full
route_source: auto
risk: high
review: quick
review_source: pinned
lenses_ran: [quick]
review_loop_iteration: 0
context:
  - docs/adrs/0003-projection-read-store-population-proof.md
  - docs/adrs/index.md
  - docs/release-evidence/projection-read-store-population-proof-v2.json
  - docs/release-evidence/projection-read-store-population-proof-v2.md
  - docs/release-evidence/projection-read-store-population-proof-v2-binding-resolution.json
  - docs/release-evidence/story-7.4-final-record-v2.json
  - docs/release-evidence/story-9.2-final-record-v2.json
  - docs/runbooks/current-change-validation.md
  - _bmad-output/initiative-conversations/architecture-conversations/architecture-conversations.md
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Traces:** R1, FR-20 / SM-C1

Story 6.2 recorded evidence across several revisions. Later work moved dependencies. Checkpoint A verifies the original evidence at its recorded revisions and requires release-owner approval of the lifecycle decision and closed schema.

## Boundaries & Constraints

**Always:** Preserve behavior, signed v1, the six frozen v2 files and both predecessor records through execution and rollback. Use Python 3.12+ standard library tools outside routine CI.

**Never:** Alter CI/CD or submodules, restore retired v6 tooling, infer approval, create a v3 head (13.2), perform closure (13.3) or claim readiness or release authority.

## I/O & Edge-Case Matrix

| ID | Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----|----------|--------------|---------------------------|----------------|
| R1 | History | Frozen v2 | WHEN verified, every recorded blob, hash, mode, gitlink, gate and run shall match its recorded revision. | Exit 0 PASS |
| R1 | Independence | Later source or gitlink changes | WHEN unrelated work advances, historical PASS shall survive. | No current source comparison |
| R1 | Disclosure | Candidate to closure and later commits | WHEN pointers move, the report shall identify each changed path and old/new identities. | Seven closure gitlinks |
| R1 | Missing | Unavailable object | IF history cannot resolve, verification shall block. | Exit 2 HISTORICAL_OBJECT_UNRESOLVABLE |
| R1 | Mutation | Altered bytes or hashes | IF evidence changes, verification shall fail. | Nonzero HISTORICAL_PROOF_MUTATED |
| R1 | Identity | Wrong mode, revision, gitlink or run | IF identity differs, verification shall fail. | Nonzero HISTORICAL_IDENTITY_MISMATCH |
| R1 | Chain | ADR 0004 and closed schema | WHEN checked at A, the chain shall require full predecessor hashes and zero current heads. | Exit 0 |
| R1 | Invalid | Open fields, missing hashes or active head | IF allowed, the checker shall reject the schema. | Nonzero PROOF_CHAIN_SCHEMA_INVALID |
| R1 | Approval | Named owner decision | WHEN approved, the record shall bind exact ADR and schema digests. | Deterministic JSON and Markdown |
| R1 | Refusal | Missing or stale approval | IF either digest lacks approval, generation shall stop before publication. | Nonzero PROOF_LIFECYCLE_APPROVAL_MISSING |

</frozen-after-approval>

## Code Map

- Story 7.4 historicalVerification.records contains the 6.2 closure Markdown locator, 114 bound blobs and 67 evidence identities. No standalone 6.2 JSON exists.
- tests/review/portable/ProjectionReadStorePopulationProofValidationTest.cs provides ValidateBindingResolutionSidecar and ValidateRunArtifacts. Use its historical checks only.
- docs/adrs/0005-conversation-derived-key-lifecycle.md models conditional acceptance without editing signed text.

## Tasks & Acceptance

- [x] `scripts/verify_projection_proof_history.py` — Pin predecessor and sidecar hashes. Check exact inventories against raw Git trees, removed paths, signed bindings, promotion gate and three xUnit runs (27/2/2 passes). Report post-candidate path and gitlink movement separately.
- [x] `docs/adrs/0004-projection-proof-supersession-lifecycle.md`, `docs/adrs/index.md`, `docs/release-evidence/projection-proof-chain-v1.schema.json` and `scripts/verify_projection_proof_chain.py` — Define and enforce the closed contract, changed dependencies, owner and rationale.
- [x] `scripts/generate_projection_proof_history_validation.py` and `docs/release-evidence/projection-proof-history-validation-v1.schema.json` — Recompute checks, committed HEAD inventory and canonical approval payload. Reject unsafe paths and stale inputs.
- [x] `tests/review/test_projection_proof_history.py` — Exercise all matrix cases, including byte and fake-head mutations in a disposable clone and PASS after restoration.
- [x] `docs/release-evidence/projection-proof-history-validation-v1.json` and sibling `.md` — Obtain explicit release-owner approval before embedding the dated decision and generating the pair.

**Acceptance Criteria**

- FR-20 / SM-C1 — WHEN executed or rolled back, frozen evidence shall retain every original digest and an empty Git diff.
- R1 — WHEN rerun on identical approved inputs, both outputs shall match byte for byte.

## Implementation Notes

2026-12-24 — History and chain passed against the baseline. The six v2 artifacts, signed evidence and predecessor records passed 16 byte checks with an empty tracked diff. The 37 review tests passed, including clone restoration and deterministic publication with a synthetic decision. The ADR has an LF rule in `.gitattributes` to preserve its digest. Story 13.2 received the handoff note.

The review payload from `python3 scripts/generate_projection_proof_history_validation.py --repository . --print-payload` has SHA-256 `51656f05f29485657da1f8bb15001a703a6cc64fe487baf87c821a7b8e6995ef` over its canonical signable portion. Pending a named release-owner decision, publication returns `PROOF_LIFECYCLE_APPROVAL_MISSING`. No current head or release authority exists.

The runbook CLI 6.17.6 returned HXW009. The installed 6.23.0 producer matched the committed Builds pin in a disposable checkout. Ten native projects passed 3,703 tests with no skips including all 60 integration tests. Mapped restore/build and AppHost.Tests were blocked by NU1903 on YamlDotNet 18.1.1. Mapped tooling had 51 passes and five MinimalModule failures from EventStore 7.4.0 versus catalog 7.5.0. Commands and results are in `TestResults/story-13-1/validation.log` and `TestResults/story-13-1/review-tests.log`. Full validation and publication remain open.

2026-12-24 — Jérôme Piquot explicitly approved the reviewed Checkpoint A payload as release owner. Recomputing it matched the requested digest. Repeated generation produced identical JSON and Markdown. The ADR index links the acceptance without editing the approved text. The JSON embeds the decision. For repeat checks on this candidate, extract its `approval` object to a regular temporary file for `--approval`.

Final verification on 2026-12-24 supersedes the earlier blocked Release results. All four review patches passed 46 focused tests. Both schemas validated and the approved pair regenerated identically. The mapped Release build with the installed Builds 6.23.0 producer had zero warnings or errors. All 11 native projects passed 3,729 tests including the separately enabled live AppHost check. The tooling suite passed 56 tests and 66 subtests. The two clean restores preserved all four external lock hashes. Seven compatibility assertions and nine overlay and frozen-fixture checks passed. Both AppHosts resolved YamlDotNet 18.1.2 with full NuGet auditing.

The separate Debug source restore still reports NU1903 for the EventStore Aspire project on Builds 6.23.0. The identical restore passed with the CI-owned Builds 6.23.2 pin from origin/main in a disposable checkout. No Git history or submodule changes were made. See `TestResults/story-13-1/patched/` for the local results.

## Plan Change Log

2026-12-24 — The owner additionally requested the YamlDotNet audit fix. Require at least 18.1.2 in both AppHost graphs. Regenerate only the external compatibility locks after aligning the overlay to the pinned Builds catalog's EventStore 7.5.0. Preserve the historical fixture, signed inputs and dependency audits.

## Review Triage Log

Quick review — 1 high, 3 medium, 0 low, 1 false, 0 uncertain.

- False, rejected. The Builds checkout differed from the index at entry and stays untouched. The approved record uses the committed pointer.
- High, patch. The stored chain comparison allowed a removed decision, changed ADR or mismatched Markdown. Recheck the published bindings when present.
- Medium, patch. Comparing only HEAD and working files misses staged mutations. Match the protected stage-zero entries too.
- Medium, patch. The EventStore worktree check missed retained submodule objects. Resolve them offline if the checkout is absent.
- Medium, patch. Git accepts names the validation schema excludes. Check all disclosed paths before producing the payload.

## Design Notes

Share checks across the three commands. Resolve 24 production and 16 test paths at production, one test at finalization and eight paths inside EventStore. Separate frozen artifact integrity from source lookup. Distinguish promotion changes from closure changes.

## Verification

- `python3 scripts/check-root-submodules.py --repository .` and `python3 scripts/verify_projection_proof_history.py --repository .` must pass.
- `python3 scripts/verify_projection_proof_chain.py --repository . --no-current-head` must pass.
- `run-with-temp uv run --frozen pytest -q tests/review/test_projection_proof_history.py` must pass.
- `python3 scripts/generate_projection_proof_history_validation.py --repository . --approval "$approval"` requires the reviewed decision. Compare repeated outputs and before/after SHA-256 and Git diffs.
- Before done, record the mapped solution build and all individual test projects per the current-change runbook.
