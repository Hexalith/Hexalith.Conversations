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

## Code Review

### 2026-12-24

**Code review complete.** 2 decision-needed, 16 patch, 0 defer, 8 rejected. The thorough review found 4 high, 12 medium and 2 low issues.

Reviewed the 22 story files and 16 supporting paths from `aa7c33f4`, including dependency corrections through `a0c58b6b`. The two schemas validated. Both approved outputs reproduced byte for byte twice at the reviewed revision. Reusing the decision on a later revision failed as expected. All 16 protected files matched before and after the probes with an empty diff. History verified 114 blobs, 67 identities and the 27/2/2 runs. Seven gitlinks moved at closure and twelve between closure and `a0c58b6b`. The chain has 17 predecessors and zero current heads. This review grants no release authority.

With the dependency files from `a0c58b6b`, the root submodule check, 46 proof tests and seven overlay tests passed. Builds 6.23.2 prepared both mappings. Source AppHost restore passed. Package restore and `dotnet build Hexalith.Conversations.slnx --no-restore -m:1` passed with zero warnings or errors in an isolated copy of `6181ddf5` with the ten updated files verified against `a0c58b6b`. Both AppHost graphs resolved YamlDotNet 18.1.2 with auditing enabled for all dependencies. The locked MinimalModule restore preserved four external hashes, its Release build and seven assertions passed, and the mapped fixture and overlay checks passed nine tests and two subtests. The 11-project native run remains unverified for the new pins.

#### Decisions

- [ ] [Review][Decision] **Medium** — Preserve access to the approved revision [docs/release-evidence/projection-proof-history-validation-v1.json:1044]. A branch-only clone returned `HISTORICAL_OBJECT_UNRESOLVABLE` (exit 2). Fetching the local evidence tag restored PASS. At review time `git ls-remote --exit-code origin 'refs/tags/evidence/projection-proof-checkpoint-a*'` returned 2.
  - Option 1 is to retain and distribute the original evidence tag through the authorized publication process.
  - Option 2 is to request a new owner decision on an available candidate and retain the original as history.
  - Prefer option 1 because it preserves the approved bytes and their exact Git objects.
- [ ] [Review][Decision] **Medium** — Decide how to enforce run identities [docs/release-evidence/projection-proof-history-validation-v1.schema.json:271-310]. Draft 2020-12 validation accepted two deterministic runs with different counts. Full replay enforces the correct IDs and totals.
  - Option 1 is to keep the approved schema and require verifier checks with regression tests.
  - Option 2 is to tighten the schema and obtain a fresh decision for the changed payload.
  - Prefer option 1 to preserve existing approval and keep the verifier authoritative.

#### Patches

- [ ] [Review][Patch] **High** — Reject removal of both tracked publication files while allowing genuine pre-publication checks [scripts/verify_projection_proof_chain.py:146-159]
- [ ] [Review][Patch] **High** — Include staged successors in the zero-head scan. An index-only v3 proof currently passes [scripts/verify_projection_proof_chain.py:140-145]
- [ ] [Review][Patch] **High** — Check published ADR, schemas and pair against Git and the index. Staged substitutions currently pass with restored working files [scripts/verify_projection_proof_chain.py:104-159]
- [ ] [Review][Patch] **High** — Recheck reviewed inputs before reporting successful publication and roll back newly written files on drift. An ADR edit during the first write went undetected [scripts/generate_projection_proof_history_validation.py:51-64]
- [ ] [Review][Patch] **Medium** — Record mapped solution and individual project results for the updated pins. The 3,729-test result used Builds 6.23.0 [_bmad-output/initiative-conversations/tickets/epic-current-projection-proof-lifecycle/tickets/story-validate-historical-proof-and-approve-predecessor-chain-adr-plan.md:87-93]
- [ ] [Review][Patch] **Medium** — Classify an unsupported xUnit encoding as `HISTORICAL_PROOF_MUTATED` instead of leaking a `LookupError` traceback [scripts/verify_projection_proof_history.py:292-301]
- [ ] [Review][Patch] **Medium** — Keep an unrelated non-UTF-8 Git filename outside the disclosure scope from breaking historical verification [scripts/verify_projection_proof_history.py:77-84]
- [ ] [Review][Patch] **Medium** — Distinguish a negative ancestry test for existing commits from missing Git objects [scripts/verify_projection_proof_history.py:59-69]
- [ ] [Review][Patch] **Medium** — Escape table delimiters in dependency paths so both object identities remain visible in Markdown [scripts/verify_projection_proof_chain.py:99-100]
- [ ] [Review][Patch] **Medium** — Exercise the checked-in pair after HEAD advances. The synthetic fixture removes the published decision before testing [tests/review/test_projection_proof_history.py:55-73]
- [ ] [Review][Patch] **Medium** — Assert candidate, closure and HEAD endpoints independently of the reported movement ranges [tests/review/test_projection_proof_history.py:89-105]
- [ ] [Review][Patch] **Medium** — Assert the actual modes on both sides when a gitlink becomes a file or symlink [tests/review/test_projection_proof_history.py:101-105]
- [ ] [Review][Patch] **Medium** — Exercise historical mode, substituted blob and individual missing blob failures beyond the working-file checks [tests/review/test_projection_proof_history.py:114-159]
- [ ] [Review][Patch] **Medium** — Validate good and bad chain instances against the admitted schema independently of the byte pin [tests/review/test_projection_proof_history.py:172-193]
- [ ] [Review][Patch] **Low** — Explain in additive guidance why the recorded EventStore gitlink `e6459019` governs despite the frozen narrative naming `defb426f` [scripts/verify_projection_proof_history.py:214-221]
- [ ] [Review][Patch] **Low** — Document Git and offline object prerequisites outside the approved ADR (D-PREREQUISITES) [docs/adrs/0004-projection-proof-supersession-lifecycle.md:62-74]

#### Rejected

- False at the updated revision — The CLI mismatch was corrected in `a0c58b6b`. Both mappings prepared with 6.23.2.
- False at the updated revision — The compatibility overlay now selects the Builds catalog's EventStore 7.5.1.
- False — Requiring the reviewed commit to be a main ancestor would exclude the deliberately tagged approved revision.
- False at the updated revision — The independent producer mismatch report was superseded by the matching 6.23.2 CLI and Builds commit.
- False at the updated revision — The independent stale-lock report was superseded by a locked restore preserving all four hashes.
- False — ADR 0004 assigns human authentication to the trusted channel. The embedded decision matches the local receipt.
- False — The lifecycle calls for endpoint comparisons, so intervening changes that cancel out are outside the report.
- False — The CI-owned edits came from upstream commits before the story implementation.

### 2026-12-25

**Code review complete.** 3 `decision-needed`, 21 `patch`, 0 `defer`, 0 rejected.

Medium-depth sharded review of the 13 Story 13.1 files (`427bc1fc` → `f266fb4b` `HEAD`, `cleanroom: false`) across four parallel lenses (`two-pass-scripts`, `two-pass-evidence-docs`, `two-pass-tests`, `two-pass-seam`). Live checks at `HEAD` passed: `scripts/check-root-submodules.py` (`PASS`), `scripts/verify_projection_proof_history.py` (`PASS`), `scripts/verify_projection_proof_chain.py --no-current-head` (`PASS`), and `pytest -q tests/review/test_projection_proof_history.py` (`46 passed`). All 16 open patches and 2 open decisions from `2026-12-24` remain open (`0` resolved because no Story 13.1 code, schema, or test file changed after `87e79abf`), plus 1 new `decision-needed` and 5 new `patch` findings.

#### Decisions

- [ ] [Review][Decision] Preserve remote access to approved revision `aa7c33f4` — `signablePayload.history.head` (`docs/release-evidence/projection-proof-history-validation-v1.json:1039,1044`) binds `aa7c33f433d776c3c856e2b8e1b4474f59ddd55b`, which is not an ancestor of `main`; `git ls-remote --tags origin 'refs/tags/evidence/*'` lacks `evidence/projection-proof-checkpoint-a`, so a fresh branch-only clone fails `verify_projection_proof_chain.py --no-current-head` with exit 2 (`HISTORICAL_OBJECT_UNRESOLVABLE`). Options: (1) Publish and retain `refs/tags/evidence/projection-proof-checkpoint-a` on `origin` through the authorized publication process and document the fetch prerequisite; (2) Request a fresh release-owner approval on a `main`-reachable commit and archive the original pair as history. Recommended: Option 1 — preserves the existing release-owner approval and exact approved bytes without re-approval.
- [ ] [Review][Decision] Decide how to enforce run identities and pass counts in the validation schema — `$defs.history.properties.runs` (`docs/release-evidence/projection-proof-history-validation-v1.schema.json:271-310`) allows duplicate run IDs with distinct `passed` counts under Draft 2020-12 validation while verifier replay enforces exact IDs and totals. Options: (1) Keep the approved schema unchanged, treat the verifier as authoritative, and add regression tests; (2) Tighten `$defs.history.properties.runs` in the schema and obtain a fresh release-owner approval for the changed digest. Recommended: Option 1 — preserves the existing release-owner approval while keeping runtime verification authoritative.
- [ ] [Review][Decision] Decide whether to tighten Checkpoint A schema path, nullability, and `$id` drift now or in Checkpoint B — Both approval-bound schemas (`docs/release-evidence/projection-proof-chain-v1.schema.json:3,152-176`, `docs/release-evidence/projection-proof-history-validation-v1.schema.json:3,122-175,333-336`) permit empty path segments (`a//b`, `a/`), allow `old: null` with `new: null`, omit `uniqueItems: true` on `movement` arrays, and use bare relative `$id` values while the Python verifier enforces stricter path and `old != new` rules. Options: (1) Keep the approved Checkpoint A schemas unchanged and tighten these constraints in Story 13.2's Checkpoint B schema; (2) Edit Checkpoint A schemas now and obtain a fresh release-owner approval. Recommended: Option 1 — preserves the existing release-owner approval while preventing drift at runtime via the verifier.

#### Patches

- [ ] [Review][Patch] Reject deletion of both tracked publication files while allowing pre-publication checks [scripts/verify_projection_proof_chain.py:146-159]
- [ ] [Review][Patch] Scan Git index and use `ls-tree -z` in zero-head guard [scripts/verify_projection_proof_chain.py:140-145]
- [ ] [Review][Patch] Verify published ADR, schemas, and validation pair against Git `HEAD` and stage-0 index [scripts/verify_projection_proof_chain.py:104-159]
- [ ] [Review][Patch] Recheck reviewed inputs after writes and roll back safely (`missing_ok=True`) on drift [scripts/generate_projection_proof_history_validation.py:51-64]
- [ ] [Review][Patch] Accept valid relative `--approval` paths such as `../approval.json` without weakening symlink rejection [scripts/generate_projection_proof_history_validation.py:32-35]
- [ ] [Review][Patch] Record mapped solution build and 11-project native test results for current `HEAD` pins (`6a661e25`/`a9bbaccc`) and replace dangling commit references (`a0c58b6b`, `6181ddf5`) [_bmad-output/initiative-conversations/tickets/epic-current-projection-proof-lifecycle/tickets/story-validate-historical-proof-and-approve-predecessor-chain-adr-plan.md:87-93]
- [ ] [Review][Patch] Classify unsupported xUnit XML encodings as `HISTORICAL_PROOF_MUTATED` instead of leaking `LookupError` [scripts/verify_projection_proof_history.py:292-301]
- [ ] [Review][Patch] Keep unrelated non-UTF-8 paths in `HEAD` from breaking historical verification [scripts/verify_projection_proof_history.py:77-84]
- [ ] [Review][Patch] Distinguish negative `git merge-base --is-ancestor` (exit 1) from missing Git objects (exit 128) [scripts/verify_projection_proof_history.py:59-69]
- [ ] [Review][Patch] Escape Markdown table delimiters (`|`) in disclosed dependency paths [scripts/verify_projection_proof_chain.py:99-100]
- [ ] [Review][Patch] Exercise the checked-in Checkpoint A pair and cross-commit replay after `HEAD` advances [tests/review/test_projection_proof_history.py:55-73]
- [ ] [Review][Patch] Assert historical movement endpoints independently of verifier output [tests/review/test_projection_proof_history.py:89-105]
- [ ] [Review][Patch] Assert actual Git modes on both sides of gitlink-to-file/symlink transitions [tests/review/test_projection_proof_history.py:101-105]
- [ ] [Review][Patch] Exercise historical mode, substituted blob, and single missing blob failures beyond working-tree checks [tests/review/test_projection_proof_history.py:114-169]
- [ ] [Review][Patch] Validate good and bad chain and validation instances against the JSON Schemas independently of the SHA-256 byte pin [tests/review/test_projection_proof_history.py:172-193]
- [ ] [Review][Patch] Exercise generator partial-write rollback and idempotent re-run instead of failing only at pre-flight [tests/review/test_projection_proof_history.py:250-278]
- [ ] [Review][Patch] Add negative tests for `validate_decision()`, `strict_json()` duplicate keys, orphan Markdown, and the 17th predecessor [tests/review/test_projection_proof_history.py:196-206]
- [ ] [Review][Patch] Explain in additive guidance why recorded EventStore gitlink `e6459019` governs over frozen narrative `defb426f` [scripts/verify_projection_proof_history.py:214-221]
- [ ] [Review][Patch] Document Git and offline object/tag prerequisites outside approved ADR 0004 [docs/adrs/0004-projection-proof-supersession-lifecycle.md:62-74]
- [ ] [Review][Patch] Pass `code=INVALID` for `ADR`/`SCHEMA` reads in `payload()` and avoid mislabeling chain/generator runtime errors as `HISTORICAL_IDENTITY_MISMATCH` [scripts/generate_projection_proof_history_validation.py:24-25]
- [ ] [Review][Patch] Harden module-scoped `clone` fixture against stray globs, leaked source writes, and `git config --unset` teardown aborts [tests/review/test_projection_proof_history.py:24-30]

#### Rejected

- None (all 8 prior-rejected items from `2026-12-24` remained respected and were not re-raised).
