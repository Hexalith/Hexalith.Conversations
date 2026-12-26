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
interactive: true
review: medium
review_source: auto
lenses_ran: [quick, two-pass-scripts-tests, two-pass-evidence-docs]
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

2026-12-25 — Replayed the decision from `aa7c33f433d776c3c856e2b8e1b4474f59ddd55b` in a separate pre-publication checkout. The published fixture retains both original files. The successor note records the four schema constraints for Checkpoint B. The scoped historical checks for this story are the two proof verifiers. The retired V9 evidence-boundary route is not applicable.

The 80 focused tests passed. The two proof commands verified 114 blobs and 67 identities, seven gitlink changes at closure and twelve through committed HEAD, 17 predecessors and zero current heads. The real decision regenerated both files byte for byte twice. All 16 protected files matched their hashes before and after the tests with an empty diff.

The release owner authorized the evidence tag alone. The shared pre-push check passed in a clean standalone copy of the committed module. A branch-only clone returned `HISTORICAL_OBJECT_UNRESOLVABLE` with exit 2. Fetching `refs/tags/evidence/projection-proof-checkpoint-a` from origin restored the exact passing chain output. Remote main did not move. See the [replay prerequisites](../../../../../docs/runbooks/current-change-validation.md#replay-the-approved-projection-proof).

At committed HEAD `8f027a94ac34416a101fa7f47c2769f22021fd37`, Builds 6.23.2 prepared the Release package mapping. The restored assets used EventStore 7.5.1, Tenants 8.2.4 and AppHost YamlDotNet 18.1.2. The solution built with zero warnings and errors. The 56 tooling tests passed. Each of the 11 native projects ran individually with the live AppHost check enabled. All 3,729 tests passed with no skips, including 60 integration, 26 AppHost and 14 browser tests. Local logs are in `TestResults/story-13-1/resume/`. The proof tests ran against the patched working tree, outside module CI.

## Plan Change Log

2026-12-24 — The owner additionally requested the YamlDotNet audit fix. Require at least 18.1.2 in both AppHost graphs. Regenerate only the external compatibility locks after aligning the overlay to the pinned Builds catalog's EventStore 7.5.0. Preserve the historical fixture, signed inputs and dependency audits.

## Review Triage Log

Quick review — 1 high, 3 medium, 0 low, 1 false, 0 uncertain.

- False, rejected. The Builds checkout differed from the index at entry and stays untouched. The approved record uses the committed pointer.
- High, patch. The stored chain comparison allowed a removed decision, changed ADR or mismatched Markdown. Recheck the published bindings when present.
- Medium, patch. Comparing only HEAD and working files misses staged mutations. Match the protected stage-zero entries too.
- Medium, patch. The EventStore worktree check missed retained submodule objects. Resolve them offline if the checkout is absent.
- Medium, patch. Git accepts names the validation schema excludes. Check all disclosed paths before producing the payload.

### Resumed quick review, 2026-12-25

These are the fixes selected in the December 25 review, plus the staged identity diagnostic. Keep the approved artifacts unchanged.

- High, patch. Removing both published outputs skips the stored decision because the absence check consults only disk.
- High, patch. The head scan misses successors held only in the index or hidden by Git filename quoting.
- High, patch. The five published inputs and outputs sit outside the frozen index check, so a staged substitution can pass.
- High, patch. Publication checks only output bytes after writing. Changed inputs can pass and one missing output can interrupt rollback.
- Medium, patch. Staged identity changes bypass the classifier that distinguishes an identity mismatch from a byte mutation.
- Medium, patch. Strict decoding of the whole tree rejects unrelated non-UTF-8 paths before scope selection.
- Medium, patch. Git reports a negative ancestry test with exit 1, which the wrapper treats as unavailable history.
- Medium, patch. An unknown xUnit encoding escapes the XML classifier as a lookup error.
- Medium, patch. Literal parent components in an ordinary approval path fail the symlink check.
- Medium, patch. ADR rereads and publication I/O can report unrelated historical failure codes.
- Medium, patch. A pipe in a dependency name splits the rendered identities across extra table columns.
- Medium, patch. Branch-only clones lack the approved commit. The remote tag lookup returned 2 and the prerequisites omit offline Git and EventStore objects.
- Low, patch. The frozen narrative mentions an earlier EventStore pointer. Explain why the candidate and binding resolution govern.
- Medium, patch. The shared fixture discards the real decision before exercising the cross-commit replay.
- Medium, patch. The movement oracle trusts reported endpoints and assumes both modes are gitlinks.
- Medium, patch. Removing all EventStore objects cannot demonstrate individual historical mode, substitution and missing-blob checks.
- Medium, patch. Pin tests miss schema semantics, run pairings, duplicate JSON keys, orphan Markdown and the closure predecessor.
- Medium, patch. Preflight failure and deleting both outputs between attempts leave rollback and idempotence untested.
- Low, patch. Live globs, leaked source files and interrupted config cleanup can contaminate the shared fixture.
- Medium, patch. The successor note omitted the four agreed schema constraints.
- Medium, patch. The last full run used older pins. Revalidate the committed solution and all individual projects.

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

The original review covered 22 story files and 16 supporting paths. Both schemas validated and the approved pair regenerated identically twice at the reviewed revision. A later revision rejected the same decision. All 16 protected files matched with an empty diff. History verified 114 blobs, 67 identities and the 27/2/2 runs. Seven gitlinks moved at closure and twelve through the review checkout. The chain had 17 predecessors and zero current heads.

The ten dependency files used in that review match `31449ab3f3ca59e868dbe7277e2ab50c64672e34` on main. Its isolated checkout used the gitlinks now recorded at `bc7f53266b9d7fe83e931a96f7d3a8de798d7a4d`. The root submodule check, 46 proof tests and seven overlay tests passed. Builds 6.23.2 prepared both mappings. Source AppHost restore and the mapped Release build passed. Both AppHost graphs resolved YamlDotNet 18.1.2 with auditing enabled. The locked MinimalModule restore preserved four external hashes, its Release build and seven assertions passed, and the fixture and overlay checks passed nine tests and two subtests. The 11-project run remained open at that review.

#### Decisions

- [x] [Review][Decision] **Medium** — Preserve access to the approved revision [docs/release-evidence/projection-proof-history-validation-v1.json:1044]. A branch-only clone returned `HISTORICAL_OBJECT_UNRESOLVABLE` (exit 2). Fetching the local evidence tag restored PASS. At review time `git ls-remote --exit-code origin 'refs/tags/evidence/projection-proof-checkpoint-a*'` returned 2.
  - Option 1 is to retain and distribute the original evidence tag through the authorized publication process.
  - Option 2 is to request a new owner decision on an available candidate and retain the original as history.
  - Prefer option 1 because it preserves the approved bytes and their exact Git objects.
- [x] [Review][Decision] **Medium** — Decide how to enforce run identities [docs/release-evidence/projection-proof-history-validation-v1.schema.json:271-310]. Draft 2020-12 validation accepted two deterministic runs with different counts. Full replay enforces the correct IDs and totals.
  - Option 1 is to keep the approved schema and require verifier checks with regression tests.
  - Option 2 is to tighten the schema and obtain a fresh decision for the changed payload.
  - Prefer option 1 to preserve existing approval and keep the verifier authoritative.

#### Patches

- [x] [Review][Patch] **High** — Reject removal of both tracked publication files while allowing genuine pre-publication checks [scripts/verify_projection_proof_chain.py:146-159]
- [x] [Review][Patch] **High** — Include staged successors in the zero-head scan. An index-only v3 proof currently passes [scripts/verify_projection_proof_chain.py:140-145]
- [x] [Review][Patch] **High** — Check published ADR, schemas and pair against Git and the index. Staged substitutions currently pass with restored working files [scripts/verify_projection_proof_chain.py:104-159]
- [x] [Review][Patch] **High** — Recheck reviewed inputs before reporting successful publication and roll back newly written files on drift. An ADR edit during the first write went undetected [scripts/generate_projection_proof_history_validation.py:51-64]
- [x] [Review][Patch] **Medium** — Record mapped solution and individual project results for the updated pins. The 3,729-test result used Builds 6.23.0 [_bmad-output/initiative-conversations/tickets/epic-current-projection-proof-lifecycle/tickets/story-validate-historical-proof-and-approve-predecessor-chain-adr-plan.md:87-93]
- [x] [Review][Patch] **Medium** — Classify an unsupported xUnit encoding as `HISTORICAL_PROOF_MUTATED` instead of leaking a `LookupError` traceback [scripts/verify_projection_proof_history.py:292-301]
- [x] [Review][Patch] **Medium** — Keep an unrelated non-UTF-8 Git filename outside the disclosure scope from breaking historical verification [scripts/verify_projection_proof_history.py:77-84]
- [x] [Review][Patch] **Medium** — Distinguish a negative ancestry test for existing commits from missing Git objects [scripts/verify_projection_proof_history.py:59-69]
- [x] [Review][Patch] **Medium** — Escape table delimiters in dependency paths so both object identities remain visible in Markdown [scripts/verify_projection_proof_chain.py:99-100]
- [x] [Review][Patch] **Medium** — Exercise the checked-in pair after HEAD advances. The synthetic fixture removes the published decision before testing [tests/review/test_projection_proof_history.py:55-73]
- [x] [Review][Patch] **Medium** — Assert candidate, closure and HEAD endpoints independently of the reported movement ranges [tests/review/test_projection_proof_history.py:89-105]
- [x] [Review][Patch] **Medium** — Assert the actual modes on both sides when a gitlink becomes a file or symlink [tests/review/test_projection_proof_history.py:101-105]
- [x] [Review][Patch] **Medium** — Exercise historical mode, substituted blob and individual missing blob failures beyond the working-file checks [tests/review/test_projection_proof_history.py:114-159]
- [x] [Review][Patch] **Medium** — Validate good and bad chain instances against the admitted schema independently of the byte pin [tests/review/test_projection_proof_history.py:172-193]
- [x] [Review][Patch] **Low** — Explain in additive guidance why the recorded EventStore gitlink `e6459019` governs despite the frozen narrative naming `defb426f` [scripts/verify_projection_proof_history.py:214-221]
- [x] [Review][Patch] **Low** — Document Git and offline object prerequisites outside the approved ADR (D-PREREQUISITES) [docs/adrs/0004-projection-proof-supersession-lifecycle.md:62-74]

#### Rejected

- False at the updated revision — The dependency correction aligned the CLI with Builds. Both mappings prepared with 6.23.2.
- False at the updated revision — The compatibility overlay now selects the Builds catalog's EventStore 7.5.1.
- False — Requiring the reviewed commit to be a main ancestor would exclude the deliberately tagged approved revision.
- False at the updated revision — The independent producer mismatch report was superseded by the matching 6.23.2 CLI and Builds commit.
- False at the updated revision — The independent stale-lock report was superseded by a locked restore preserving all four hashes.
- False — ADR 0004 assigns human authentication to the trusted channel. The embedded decision matches the local receipt.
- False — The lifecycle calls for endpoint comparisons, so intervening changes that cancel out are outside the report.
- False — The CI-owned edits came from upstream commits before the story implementation.

### 2026-12-25

**Code review complete.** 3 `decision-needed`, 21 `patch`, 0 `defer`, 0 rejected.

Medium-depth sharded review of the 13 Story 13.1 files (`427bc1fc` → equivalent story files at `82e6788e` on `main`, `cleanroom: false`) across four parallel lenses (`two-pass-scripts`, `two-pass-evidence-docs`, `two-pass-tests`, `two-pass-seam`). Live checks at `HEAD` passed: `scripts/check-root-submodules.py` (`PASS`), `scripts/verify_projection_proof_history.py` (`PASS`), `scripts/verify_projection_proof_chain.py --no-current-head` (`PASS`), and `pytest -q tests/review/test_projection_proof_history.py` (`46 passed`). All 16 open patches and 2 open decisions from `2026-12-24` remain open (`0` resolved because no Story 13.1 code, schema, or test file changed after `87e79abf`), plus 1 new `decision-needed` and 5 new `patch` findings.

#### Decisions

- [x] [Review][Decision] Preserve remote access to approved revision `aa7c33f4` — Resolved via Option 1 -> `[Review][Patch]`: publish and retain `refs/tags/evidence/projection-proof-checkpoint-a` on `origin` through the authorized publication process and document the fetch prerequisite without altering approved bytes.
- [x] [Review][Decision] Decide how to enforce run identities and pass counts in the validation schema — Resolved via Option 1 -> `[Review][Patch]`: keep the approved Checkpoint A schema unchanged, treat the verifier as authoritative, and add regression tests for duplicate run IDs and mismatched pass counts.
- [x] [Review][Decision] Decide whether to tighten Checkpoint A schema path, nullability, and `$id` drift now or in Checkpoint B — Resolved via Option 1 -> `[Review][Patch]`: keep the approved Checkpoint A schemas unchanged and record a Story 13.2 handoff note in `tickets.toml` to tighten path regex, non-vacuous change, `uniqueItems`, and absolute `$id` in Checkpoint B.

#### Patches

- [x] [Review][Patch] Publish `refs/tags/evidence/projection-proof-checkpoint-a` via authorized push and document its fetch prerequisite outside ADR 0004 [docs/release-evidence/projection-proof-history-validation-v1.json:1039-1044]
- [x] [Review][Patch] Add regression tests confirming `verify_projection_proof_chain.py` rejects duplicate run IDs and mismatched `(id, passed)` pairings while keeping the approved validation schema unchanged [tests/review/test_projection_proof_history.py:281-317]
- [x] [Review][Patch] Record Story 13.2 handoff note in `tickets.toml` to tighten path regex, non-vacuous change, `uniqueItems`, and absolute `$id` in Checkpoint B's schema [_bmad-output/initiative-conversations/tickets/epic-current-projection-proof-lifecycle/tickets/tickets.toml:27]
- [x] [Review][Patch] Reject deletion of both tracked publication files while allowing pre-publication checks [scripts/verify_projection_proof_chain.py:146-159]
- [x] [Review][Patch] Scan Git index and use `ls-tree -z` in zero-head guard [scripts/verify_projection_proof_chain.py:140-145]
- [x] [Review][Patch] Verify published ADR, schemas, and validation pair against Git `HEAD` and stage-0 index [scripts/verify_projection_proof_chain.py:104-159]
- [x] [Review][Patch] Recheck reviewed inputs after writes and roll back safely (`missing_ok=True`) on drift [scripts/generate_projection_proof_history_validation.py:51-64]
- [x] [Review][Patch] Accept valid relative `--approval` paths such as `../approval.json` without weakening symlink rejection [scripts/generate_projection_proof_history_validation.py:32-35]
- [x] [Review][Patch] Record mapped solution build and 11-project native test results for the current committed pins and replace dangling commit references [_bmad-output/initiative-conversations/tickets/epic-current-projection-proof-lifecycle/tickets/story-validate-historical-proof-and-approve-predecessor-chain-adr-plan.md:87-93]
- [x] [Review][Patch] Classify unsupported xUnit XML encodings as `HISTORICAL_PROOF_MUTATED` instead of leaking `LookupError` [scripts/verify_projection_proof_history.py:292-301]
- [x] [Review][Patch] Keep unrelated non-UTF-8 paths in `HEAD` from breaking historical verification [scripts/verify_projection_proof_history.py:77-84]
- [x] [Review][Patch] Distinguish negative `git merge-base --is-ancestor` (exit 1) from missing Git objects (exit 128) [scripts/verify_projection_proof_history.py:59-69]
- [x] [Review][Patch] Escape Markdown table delimiters (`|`) in disclosed dependency paths [scripts/verify_projection_proof_chain.py:99-100]
- [x] [Review][Patch] Exercise the checked-in Checkpoint A pair and cross-commit replay after `HEAD` advances [tests/review/test_projection_proof_history.py:55-73]
- [x] [Review][Patch] Assert historical movement endpoints independently of verifier output [tests/review/test_projection_proof_history.py:89-105]
- [x] [Review][Patch] Assert actual Git modes on both sides of gitlink-to-file/symlink transitions [tests/review/test_projection_proof_history.py:101-105]
- [x] [Review][Patch] Exercise historical mode, substituted blob, and single missing blob failures beyond working-tree checks [tests/review/test_projection_proof_history.py:114-169]
- [x] [Review][Patch] Validate good and bad chain and validation instances against the JSON Schemas independently of the SHA-256 byte pin [tests/review/test_projection_proof_history.py:172-193]
- [x] [Review][Patch] Exercise generator partial-write rollback and idempotent re-run instead of failing only at pre-flight [tests/review/test_projection_proof_history.py:250-278]
- [x] [Review][Patch] Add negative tests for `validate_decision()`, `strict_json()` duplicate keys, orphan Markdown, and the 17th predecessor [tests/review/test_projection_proof_history.py:196-206]
- [x] [Review][Patch] Explain in additive guidance why recorded EventStore gitlink `e6459019` governs over frozen narrative `defb426f` [scripts/verify_projection_proof_history.py:214-221]
- [x] [Review][Patch] Document Git and offline object/tag prerequisites outside approved ADR 0004 [docs/adrs/0004-projection-proof-supersession-lifecycle.md:62-74]
- [x] [Review][Patch] Pass `code=INVALID` for `ADR`/`SCHEMA` reads in `payload()` and avoid mislabeling chain/generator runtime errors as `HISTORICAL_IDENTITY_MISMATCH` [scripts/generate_projection_proof_history_validation.py:24-25]
- [x] [Review][Patch] Harden module-scoped `clone` fixture against stray globs, leaked source writes, and `git config --unset` teardown aborts [tests/review/test_projection_proof_history.py:24-30]

#### Rejected

- None (all 8 prior-rejected items from `2026-12-24` remained respected and were not re-raised).

### 2026-12-25 (post-patch re-review)

**Code review complete.** 0 `decision-needed`, 7 `patch`, 0 `defer`, 1 rejected.

Medium-depth sharded review of the 14 Story 13.1 files (`427bc1fc` → `fbaea432` `HEAD`, `cleanroom: false`) across four parallel fresh-context lenses (`two-pass-scripts`, `two-pass-evidence-docs`, `two-pass-tests`, `two-pass-seam`). Live checks at `fbaea432` passed: `python3 scripts/check-root-submodules.py --repository .` (`PASS`), `python3 scripts/verify_projection_proof_history.py --repository .` (`PASS`), `python3 scripts/verify_projection_proof_chain.py --repository . --no-current-head` (`PASS`), `uv run --frozen pytest -q tests/review/test_projection_proof_history.py` (`80 passed`), and `git ls-remote --exit-code origin refs/tags/evidence/projection-proof-checkpoint-a` (`aa7c33f433d776c3c856e2b8e1b4474f59ddd55b`). All approved Checkpoint A artifacts remain byte-identical and all 16 frozen historical files have zero diff.

#### Patches

- [x] [Review][Patch] Require `ADR`, `SCHEMA`, and `RECORD_SCHEMA` in `HEAD` and index whenever the publication pair is staged or committed, and add an untracked-input regression test [scripts/verify_projection_proof_chain.py:138-148]
- [x] [Review][Patch] Scan `docs/release-evidence/` recursively in the zero-head guard and restrict `v2` exemptions to the exact six frozen predecessor paths [scripts/verify_projection_proof_chain.py:131-136]
- [x] [Review][Patch] Exercise pre-existing identical outputs, `samestat` inode replacement, and exact `Failure.code` assertions in `test_publication_rechecks_inputs_and_rolls_back_its_own_writes` [tests/review/test_projection_proof_history.py:620-655]
- [x] [Review][Patch] Validate concrete valid and invalid `#/$defs/successor` and `#/$defs/change` sub-instances against `projection-proof-chain-v1.schema.json` [tests/review/test_projection_proof_history.py:546-570]
- [x] [Review][Patch] Use `.as_posix()`, `re.escape()`, and byte-level Git index input instead of OS-native `str(Path)` and lone-surrogate argv in the proof review tests [tests/review/test_projection_proof_history.py:217]
- [x] [Review][Patch] Populate EventStore working-tree files during `test_unavailable_historical_objects_block_instead_of_using_current_files` so working-tree fallback resistance is falsifiable [tests/review/test_projection_proof_history.py:151-159]
- [x] [Review][Patch] Replace the unreachable review reference with reachable `main` commit `82e6788e` [_bmad-output/initiative-conversations/tickets/epic-current-projection-proof-lifecycle/tickets/story-validate-historical-proof-and-approve-predecessor-chain-adr-plan.md:206]

#### Rejected

- Refuted — `scripts/generate_projection_proof_history_validation.py:20-23` intentionally calls `verify_chain(root, predecessors)` with `history=None`: `scripts/verify_projection_proof_chain.py:169-182,187` separates fresh payload computation (`--print-payload`) from full stored-record replay, `scripts/generate_projection_proof_history_validation.py:57-72` already verifies conflicting outputs before writing and rechecks every output byte, approval, payload digest, and `HEAD` after writing, and `tests/review/test_projection_proof_history.py:343-345` explicitly asserts the distinct `PROOF_HISTORY_VALIDATION_INVALID` vs `PROOF_CHAIN_SCHEMA_INVALID` error codes.

### 2026-12-26

**Code review complete.** 0 `decision-needed`, 2 `patch`, 1 `defer`, 0 rejected.

Medium-depth incremental re-review of the 4 changed Story 13.1 files (`fbaea432` → `fc0b6e18` `HEAD`, `cleanroom: false`, `scale_tier: focused` scaled to two parallel fresh-context lenses `two-pass-scripts-tests` and `two-pass-docs-seam`). Live checks at `fc0b6e18` passed: `python3 scripts/check-root-submodules.py --repository .` (`PASS`), `python3 scripts/verify_projection_proof_history.py --repository .` (`PASS`), `python3 scripts/verify_projection_proof_chain.py --repository . --no-current-head` (`PASS`), `uv run --frozen pytest -q tests/review/test_projection_proof_history.py` (`98 passed`), and `git ls-remote --exit-code origin refs/tags/evidence/projection-proof-checkpoint-a` (`aa7c33f433d776c3c856e2b8e1b4474f59ddd55b`). All 7 post-patch findings from `2026-12-25` are verified fixed, all 16 frozen v2/historical evidence files have zero diff since `aa7c33f4`, and all 5 approved Checkpoint A artifacts remain byte-identical since `87e79abf`. Two defects remain in the new prior-publication deletion guard and its regression test.

#### Patches

- [ ] [Review][Patch] Pass `--full-history` to `git rev-list` in `check_publication` so TREESAME merge-pruning cannot bypass the prior-publication deletion guard [scripts/verify_projection_proof_chain.py:153-156]
- [ ] [Review][Patch] Exercise genuine linear and merge deletion commits on detached `HEAD` (plus failure detail and CLI checks) in `test_committed_removal_cannot_reopen_prepublication` [tests/review/test_projection_proof_history.py:469-494]

#### Deferred

- [x] [Review][Defer] Add `docs/adrs/0005-shared-epoch-addendum.md text eol=lf` to `.gitattributes` so its pinned SHA-256 survives `core.autocrlf=true` checkouts [docs/adrs/index.md:38-43] — deferred: out of scope for Story 13.1 (Epic 13 owns ADR 0004, already pinned at `.gitattributes:174`; ADR 0005 addendum and its approval table at `docs/adrs/index.md:19,32-45` belong to sibling Epic 16 / Stories 16.2–16.4 bundled into commit `4dfbf902`)

#### Rejected

- None.

## Verification & AC Proof

### 2026-12-25 post-patch fixes

The seven patches apply to the working tree at `efd30e1041c3e1850b3fa26d3dadd0b9405fd4af`. The owner approved the payload for the original baseline `aa7c33f4`. The remote evidence tag still resolves to that revision. The earlier review's story files match `82e6788e` on `main`.

Before the verifier change, 13 regression cases reproduced the publication and recursive scan gaps. Afterward, `run-with-temp uv run --frozen pytest -q tests/review/test_projection_proof_history.py` passed all 98 tests. The same suite passed under Python 3.14.4. Both proof commands and the root submodule check under [Verification](#verification) exited 0. Local results are in `TestResults/story-13-1/re-review-efd30e10/`.

| ID | Implementation (file:line) | Executed Test / Command | Observed Result |
| --- | --- | --- | --- |
| R1 — Recorded history verification | `scripts/verify_projection_proof_history.py:335` | Historical verifier | 114 blobs, 67 identities and runs of 27, 2 and 2 passes |
| R1 — Current-worktree independence | `scripts/verify_projection_proof_history.py:203` | `test_reconstructs_historical_inventory_independently_of_current_sources` | Changed local sources preserved PASS |
| R1 — Post-candidate movement disclosure | `scripts/verify_projection_proof_history.py:118` | Historical verifier and `test_actual_modes_and_escaped_paths_in_movement` | Seven gitlinks moved at closure and twelve from closure to HEAD. An unrelated non-UTF-8 filename stayed outside the disclosure. |
| R1 — Missing-object failure | `tests/review/test_projection_proof_history.py:153` | `test_unavailable_historical_objects_block_instead_of_using_current_files` | Exit 2 with `HISTORICAL_OBJECT_UNRESOLVABLE` despite all eight matching EventStore files on disk. Restoring object access returned PASS. |
| R1 — Tampered-history failure | `scripts/verify_projection_proof_history.py:319` | One-byte mutation in a disposable clone and `test_one_historical_blob_fault` | `HISTORICAL_PROOF_MUTATED` for a byte change and `HISTORICAL_IDENTITY_MISMATCH` for mode or blob substitution |
| R1 — Closed predecessor-chain schema | `scripts/verify_projection_proof_chain.py:172` | Chain verifier and `test_successor_and_change_definitions_validate_concrete_instances` | 17 predecessors and zero heads. Both definitions admitted valid instances and rejected invalid ones independently. |
| R1 — Invalid schema rejection | `scripts/verify_projection_proof_chain.py:132` | Fake `currentHead`, nested proofs, v2 aliases, staged and committed pairs with untracked inputs | `PROOF_CHAIN_SCHEMA_INVALID` across disk, index and committed trees. Restoring the schema returned PASS. |
| R1 — Owner approval binding | `scripts/generate_projection_proof_history_validation.py:85` | `--print-payload` and two `--approval` runs in a disposable checkout of `aa7c33f4` | Jérôme Piquot's embedded decision matched the ADR, schemas and reviewed payload. Both generated pairs matched the approved bytes. |
| R1 — Missing approval rejection | `scripts/generate_projection_proof_history_validation.py:34` | Generator without approval and replay of the old approval at current HEAD | Both exited 1 with `PROOF_LIFECYCLE_APPROVAL_MISSING` |
| R1 — Historical immutability · FR-20 / SM-C1 | `tests/review/test_projection_proof_history.py:777` | Publication rollback faults, `sha256sum --check` and `git diff --exit-code HEAD` | Rollback preserved pre-existing files and another writer's replacement. All 16 frozen files and five Checkpoint A artifacts retained their bytes with an empty diff. |
| Historical boundary | `scripts/verify_projection_proof_history.py:335` | Historical verifier and chain replay | Readiness stays blocked with no authority effect. Story 13.2 still requires Story 16.4. |

## Review

Two independent reviewers completed both passes at medium depth over the 14 story files and their callers. Both identified the same additional defect. Removing both published outputs in a later commit let the verifier skip replay. A regression test reproduced the false PASS with a private Git tree and index. The verifier now checks prior publication history when both paths are absent from HEAD. The deletion test and the original pre-publication replay both pass. No coverage gaps or rejected findings remain from these passes.

The review leaves the release owner's decision and both approved schemas intact. No current head, readiness decision or release authority was created.

### Mapped verification

The disposable checkout used the committed product and gitlinks at `efd30e10`. The focused checks used the patched Python files in the working tree. The runbook's `dotnet tool run hexalith-module -- prepare-build --manifest module/hexalith.module-manifest.v2.json --mode "$mode" --workspace "$TMPDIR/$mode-mapping" --output json` returned `HXW009` in both source and package mode. `.config/dotnet-tools.json` selects CLI 6.23.2. Running the same arguments with the installed Builds CLI 6.23.4 matched the committed producer `82ffd849` and prepared both mappings without changing project dependencies.

The isolated AppHost started, reported its resource state and stopped. The Debug source build and `PublicQueryCompatibilityTests` passed. The package mapping resolved EventStore 7.6.0, Tenants 8.2.6 and YamlDotNet 18.1.2. `dotnet restore Hexalith.Conversations.slnx -m:1` and `dotnet build Hexalith.Conversations.slnx --no-restore -m:1` passed in Release with zero warnings and errors. `uv run --frozen pytest` passed all 56 tooling tests.

With `HEXALITH_RUN_APPHOST_BOUNDARY_TESTS=true`, each of the 11 mapped projects passed `dotnet test --project <project.csproj> --no-build --no-restore`. All 3,729 native tests passed with zero skips, including 60 integration tests, 26 AppHost tests and 14 browser tests. See `TestResults/story-13-1/re-review-efd30e10/mapped.log` and the individual project logs.

Story 13.1 is built for independent re-review. Story 13.2 stays blocked by Story 16.4.
