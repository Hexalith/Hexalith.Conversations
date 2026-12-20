---
title: "Verify retained conformance cases execute exactly once"
type: feature
ticket: 8
created: '2026-12-20'
status: done
assignee: "Conversations Engineering"
baseline_revision: 'db19d906b238107cffbe35fce7584163421bc194'
route: full
route_source: auto
risk: high
review: quick
review_source: pinned
lenses_ran: [quick]
review_loop_iteration: 0
context:
  - _bmad-output/test-artifacts/trace/traceability-matrix-epic-conversations--e9.md
  - _bmad-output/test-artifacts/trace/missing-cases-epic-conversations--e9.csv
  - docs/release-evidence/story-9.2-final-record-v2.json
  - docs/runbooks/current-change-validation.md
  - _bmad-output/initiative-conversations/architecture-conversations/architecture-conversations.md
  - docs/release-evidence/conformance-case-dispositions-v2.json
  - docs/release-evidence/conformance-case-dispositions-v2-quality-approval.json
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Traces:** R1, R2

**Problem:** Epic 9 action A-1 remains open because no routine checker verifies that every retained conformance assertion compiles once in its approved tier and passes once in fresh unfiltered Release results, and five G1–G2 cases (CSV rows 60, 73, 78, 79, 85) remain unrestored. Removing a linked file such as `CoreFixtureContentSafetyTest.cs` can silently drop nine assertions while remaining tests pass.

**Approach:** Restore the five G1–G2 cases (rows 60, 73, 78, 79, 85) in `tests/review/portable/` at full Story 9.2 strength, deliver one shared stdlib Python two-tier conformance membership and execution checker (`scripts/verify-conformance-membership.py`) wired in `--mode product` into `.github/actions/after-unit-tests/action.yml` and verified in `--mode full` (`-p:ConformanceEvidenceReview=true`), and produce clean package-mapped Release verification and fault-probe evidence for Quality / CI review before A-1 closure.

**Decisions (2026-12-20):**
- **Base & submodules (1A):** Rebase the 5 local Story 9.7 commits onto `origin/main` (`1ad0c2365975a2d47c4d7ae958257cbbaf6b6db3`) and sync local `references/Hexalith.Builds` (`v6.22.4`) and `references/Hexalith.Platform` (`v2.19.6`) checkouts before implementation; keep accepted Story 9.7 `v1`/`v2` reports byte-identical.
- **Two-mode routine CI & review boundary (2A):** Keep rows 60, 73, 78, 79, 85 in `tests/review/portable/` alongside Story 9.7's 102 cases. Run `scripts/verify-conformance-membership.py --mode product` in `.github/actions/after-unit-tests/action.yml` on the already-built Release conformance DLLs (`dotnet <dll> -failSkips -trx`), enforcing 308/308 product floor cases, reviewed product additions, portable-surface & `Server`-import boundaries, and exact accounting of the 107 review-lane-only cases (no `Hexalith.CiCd` PR). Run `--mode full` with `-p:ConformanceEvidenceReview=true` for 415/415 enforcement. Removing `CoreFixtureContentSafetyTest.cs` fails both modes on the exact 9 IDs.
- **Lean harness hardening (3B):** Land `F1`, `F3`, `F5`, `F6`, `F11` in `tests/review/` (pin accepted `conformance-case-coverage-v2.json` alongside `v1`, advance `REPORT` to `v3`, isolate git diff/apply config, replace `run-with-temp` with portable `mktemp -d` + `trap`, subtract `--deleted` in `source_files()`, guard `patch` path) plus Story 9.6 `F16` (`d00e628f -> 8c0ac918` CSV rebase note); leave `F2`, `F4`, `F7`–`F10` deferred.
- **Lean append-only reviewed ledger (4A):** Author `docs/release-evidence/conformance-membership-decisions-v1.json` without modifying frozen artifacts: list the 2 ordinary-restored Story 9.7 rows (74, 77) so the 107 review-lane-only IDs derive from Story 9.6's immutable v2 ledger, record `DerivedProjectionKeyConformanceTest.cs` (`Hexalith.Conversations.Server.Projections`, `module-internal`) as the 14th `Server`-importing file, enumerate approved post-9.2 additions compactly by `(tier, className, methodName, expectedCaseCount)` with unique TRX `testId` checks, record `F16`, and hold `status: "pending-quality-ci-review"` until Story 9.8 Quality / CI sign-off.

## Boundaries & Constraints

**Always:** Derive retained membership from the immutable 415-case Story 9.2 floor (`story-9.2-final-record-v2.json` + `conformance-oracle-tiering-disposition-v2.json`) and append-only reviewed decisions (`conformance-case-dispositions-v2.json`). Preserve FR-20, SM-C1, accepted Story 9.2 (`af51d8f`) replay, Story 9.6 v1/v2 ledgers, Story 9.7 accepted `conformance-case-coverage-v1.json` (`3ae293af...`) and `v2.json` (`a275264b...`), and portable tier boundaries (`verify_portable_surface.py`). Use evaluated MSBuild compilation and fresh unfiltered Release TRX results bound to revision, assembly digest, test definition, and stable case identity (preserving distinct theory inputs when display names collide). Keep workflow YAML text checks, story records, and historical receipt verification outside routine module CI. Require explicit Quality / CI approval before closing A-1.

**Never:** Edit `Hexalith.CiCd`-owned files (`.github/workflows/**`, `.github/hexalith-ci.json`, `.github/dependabot.yml`, `references/Hexalith.Builds` gitlink, owned instruction blocks, `.claude/settings.json` denies). Encode the 109 cases as an exclusion list, allow an addition to offset a missing baseline case, grant portable credit from external TestSupport passes alone, widen public contracts to move tests, reference `Server` from the portable tier, or overwrite accepted evidence reports.

## I/O & Edge-Case Matrix

| ID | Scenario | Input / State | Expected Output / Behavior | Error Handling |
|---|---|---|---|---|
| R1 | G1 — rows 60, 73, 79 | Restored rc.2 fault diagnostics (`5ad5d3c0`), 14-suite two-tier metadata discovery, and Story 5.1 (`214/248/196`) continuity | All 3 pass at full strength; historical Story 5.1 counts stay bound independently of current counts | Fail with exact case-specific diagnostic codes on any mutation or suite drift |
| R1, R2 | G2 — rows 78, 85 | Actual removals, never-delete re-expressions, governance safety net, and live `Server`-importing files (14 vs 13 historical) | Reconcile removals & replacements; account for `DerivedProjectionKeyConformanceTest.cs` (`Server.Projections`) in module-internal tier | Reject unowned removals, missing replacements, or unexplained `Server` imports |
| R2 | Clean current tree (Release) | Clean package-mapped Release restore, evaluated MSBuild `<Compile>`, unfiltered portable & internal TRX from same revision | Zero unexplained differences, zero missing/duplicate/moved/failed/skipped retained cases; colliding theory labels stay distinct by `testId` | Non-zero exit listing exact violating case IDs and defect codes |
| R2 | Dispositions & E1 row 96 | Valid v2 ledger + row 96 TestSupport corroboration + portable fact | Accept valid append-only decisions; row 96 corroborates only while portable fact supplies its own PASS | Reject stale, duplicate, malformed, or orphaned decisions and unverified external receipts |
| R1, R2 | Before-and-after & 9-ID fault probe | Dec 17 inputs with no dispositions; remediated tree with `CoreFixtureContentSafetyTest.cs` link removed in scratch | Dec 17 reproduces exactly 109 unresolved IDs; missing link flags exactly 9 additional retained IDs; restored tree passes | Fail if unresolved count or flagged 9-ID set differs |
| R2 | Faults, boundary breach & growth | Duplicate execution, unreviewed move, skip/fail, stale/altered receipt, missing successor, portable boundary breach, reviewed addition | Every fault fails with stable code; independently identified reviewed addition passes without offsetting a missing baseline case | Fail closed; never mask missing floor case with an addition |
| R1 | Routine CI & A-1 closure | Module CI hook (`after-unit-tests`) + A-1 closure evidence package | Routine check passes under `Hexalith.Builds/check.py` constraints; A-1 record stays `open` until Quality / CI records acceptance | Halt A-1 closure on any failing/blocked gate or missing approval |

</frozen-after-approval>

## Code Map

- `scripts/verify-conformance-membership.py` (new) -- Python 3.12+ stdlib routine & full two-tier conformance membership, compilation, boundary, and execution verifier (reusable from `after-unit-tests` and release review).
- `tests/tooling/test_conformance_membership.py` (new) -- `unittest`-discoverable unit & fault-injection tests (Dec 17 109-ID replay, missing `CoreFixtureContentSafetyTest.cs` 9-ID probe, duplicate, move, skip, fail, stale/altered TRX, colliding theory labels, invalid dispositions, reviewed addition without baseline offset, coupling & portable-surface breach).
- `.github/actions/after-unit-tests/action.yml` -- Module-owned composite CI hook; add stdlib `unittest` check + routine `verify-conformance-membership.py` invocation on built Release conformance DLLs (must obey `guard_actions.py`: no solution-wide `dotnet build`/`dotnet test`).
- `tests/compatibility/verify_portable_surface.py` -- Existing MSBuild/assets/ReferencePath portable boundary verifier; reuse directly from the new checker.
- `tests/review/portable/PreservationTraceabilityManifestValidationTest.cs` -- Add Row 60 (`FaultInjectedCandidatesShouldFailWithStableDiagnostics`) reading frozen rc.2 receipts at `Rc2PublicationCommit` (`5ad5d3c0fb57c6ce5f5bbd4567ae9b5a5397e60d`) via `ReviewEvidence.Blob`.
- `tests/review/portable/ReleaseBaselineValidationTest.cs` + `tests/review/portable/ConformanceTierAssemblyInventory.cs` (new) -- Add Row 73 (`BaselineEnumeratedSuiteClassesShouldMatchTheActualSuiteClassesInTheAssembly`) using `PEReader`/`MetadataReader` across both tier DLLs without loading `Server`.
- `tests/review/portable/RemovedTestJustificationLedgerReconciliationValidationTest.cs` -- Add Rows 78, 79, 85 (`ActualRemovalsShouldBeDeadPlumbingAndNeverDeleteRowsShouldStillExist`, `ConformanceSuiteContinuityShouldMatchCurrentTreeAndStoryFiveOneEvidence`, `ProjectReferenceDispositionShouldMatchCurrentProjectAndServerUsingInventory` reconciling 13 historical + `DerivedProjectionKeyConformanceTest.cs` append-only review record).
- `tests/review/capture_conformance.py`, `tests/review/test_conformance_coverage.py`, `tests/review/test_conformance_dispositions.py` -- Pin accepted `conformance-case-coverage-v2.json`, advance `REPORT` to `v3`, apply lean hardening (`F1`, `F3`, `F5`, `F6`, `F11`), and extend verification to cover all 109/415 cases.
- `docs/release-evidence/conformance-membership-decisions-v1.json` (new) -- Append-only reviewed additions, `DerivedProjectionKeyConformanceTest.cs` residual coupling record, and `F16` rebase note (`d00e628f -> 8c0ac918`).
- `docs/release-evidence/story-9.8-a1-closure-record-v1.json` (new) -- Candidate A-1 closure evidence (revision, receipt digests, 415-case reconciliation, fault probes, CI run link; `A-1: "open"` until Quality / CI approves).
- Immutable (DO NOT MODIFY): `docs/release-evidence/story-9.2-final-record-v2.json`, `docs/release-evidence/conformance-oracle-tiering-disposition-v2.json`, `docs/release-evidence/removed-test-justification-ledger-reconciliation-v1.json`, `docs/release-evidence/conformance-case-dispositions-v1/v2*.json`, `docs/release-evidence/conformance-case-coverage-v1/v2.json`, `_bmad-output/test-artifacts/trace/missing-cases-epic-conversations--e9.csv`, and all `Hexalith.CiCd`-owned files.

## Tasks & Acceptance

**Execution:**
- [x] Rebase the 5 local Story 9.7 commits onto `origin/main`, sync local `references/Hexalith.Builds` (`v6.22.4`) and `references/Hexalith.Platform` (`v2.19.6`), update `baseline_revision` to the rebased base SHA, and confirm clean package-mapped Release restore succeeds.
- [x] `docs/release-evidence/conformance-membership-decisions-v1.json` -- author the lean append-only reviewed-inventory ledger (2 ordinary-restored rows 74/77, `DerivedProjectionKeyConformanceTest.cs` residual coupling, post-9.2 additions grouped by `(tier, className, methodName, expectedCaseCount)`, `F16` rebase note, pending Quality / CI sign-off) without altering any frozen artifact.
- [x] `tests/review/portable/PreservationTraceabilityManifestValidationTest.cs`, `tests/review/portable/ConformanceTierAssemblyInventory.cs`, `tests/review/portable/ReleaseBaselineValidationTest.cs`, `tests/review/portable/RemovedTestJustificationLedgerReconciliationValidationTest.cs` -- restore the 5 G1–G2 cases (rows 60, 73, 78, 79, 85) at full Story 9.2 strength, preserving portable tier boundaries and independent Story 5.1 (`214/248/196`) bindings.
- [x] `scripts/verify-conformance-membership.py` -- implement the stdlib two-tier conformance verifier (`--mode product` and `--mode full`) combining evaluated MSBuild `<Compile>` inspection, PE/assembly & `Server`-import checks, `verify_portable_surface.py`, strict 1:1 TRX bijection (`testId`, `executionId`, `TestMethod`, `codeBase`, assembly SHA-256, revision), immutable 415-case floor + append-only decisions, and separate additions reporting.
- [x] `tests/tooling/test_conformance_membership.py` -- test Dec 17 109-ID reproduction, disposable-workspace `CoreFixtureContentSafetyTest.cs` link removal (exact 9 additional IDs) and restoration, duplicate/move/skip/fail/stale/altered TRX faults, malformed/stale/orphaned dispositions, colliding theory labels, reviewed addition without baseline offset, coupling drift, and portable boundary breach.
- [x] `tests/review/capture_conformance.py` and `tests/review/test_conformance_coverage.py` -- land lean hardening (`F1`, `F3`, `F5`, `F6`, `F11`: pin accepted `conformance-case-coverage-v2.json`, advance `REPORT` to `v3`, git config isolation, portable `mktemp -d`, `--deleted` handling, patch path guard) and integrate Story 9.8's 5 cases + full 415-case reconciliation.
- [x] `.github/actions/after-unit-tests/action.yml` -- wire the routine product membership check and its `unittest` suite in compliance with `Hexalith.Builds/check.py`.
- [x] Run full package-mapped Release build, unfiltered two-tier execution, disposable 9-ID fault probe, full maintained test projects, `python3 references/Hexalith.Builds/check.py`, and record candidate evidence in `docs/release-evidence/story-9.8-a1-closure-record-v1.json` (and CI run link after push) for Quality / CI A-1 sign-off.

**Acceptance Criteria:**
- R2: WHEN the checker evaluates the clean current tree against the immutable 415-case Story 9.2 floor and append-only decisions, it shall verify every retained case compiles once in its approved tier and has exactly one passing Release TRX result bound to revision, assembly digest, test definition, and stable `testId` (preserving distinct theory inputs when display names collide).
- R1: WHEN G1 cases (rows 60, 73, 79) execute, the system shall verify all 14 baseline suites across both tiers, bind Story 5.1 counts (`214/248/196`) independently of current counts, and assert every case-specific rc.2 receipt fault code.
- R1, R2: WHEN G2 cases (rows 78, 85) and the coupling check execute, the system shall verify owned plumbing-only removals, protected replacements, the governance safety net, and exact `Server`-importing files (accounting for `DerivedProjectionKeyConformanceTest.cs` in module-internal while rejecting unexplained imports and any portable boundary breach).
- R2: WHEN Quality / CI-reviewed additions exist, the checker shall report them separately from the 415-case floor and shall fail if any baseline case is missing even when total passing count increases.
- R1, R2: WHEN fault probes run (Dec 17 unapproved inputs, missing `CoreFixtureContentSafetyTest.cs` link in scratch, duplicate execution, unreviewed move, skip/fail, stale/altered receipt, missing successor, malformed/stale/orphaned decision), the checker shall fail with exact IDs (109 for Dec 17; exactly 9 additional IDs for the missing link) and pass after restoration.
- R1: WHEN routine CI runs `after-unit-tests`, the module product membership check shall execute cleanly under `Hexalith.CiCd` ownership rules while preserving `af51d8f` replay and keeping A-1 open until Quality / CI records acceptance.

## Implementation Notes

- Rebased the 5 local Story 9.7 commits onto `origin/main` (`1ad0c236`) to `db19d906b238107cffbe35fce7584163421bc194` (subsequently pushed to `origin/main`) with `references/Hexalith.Builds` at `v6.22.4` (`27a6f6b1`) and `references/Hexalith.Platform` at `v2.19.6` (`a07e8cbd`).
- Restored the 5 G1–G2 cases (rows 60, 73, 78, 79, 85) in `tests/review/portable/` at full Story 9.2 strength, reading frozen rc.2 receipts at `5ad5d3c0`/`df482b4e` via `ReviewEvidence.Blob`, discovering all 14 suites across both tier DLLs via `PEReader`/`MetadataReader` (`ConformanceTierAssemblyInventory.cs`), and reconciling the 13 frozen Story 5.2 `Server`-importing files plus `DerivedProjectionKeyConformanceTest.cs` (`Hexalith.Conversations.Server.Projections`, `module-internal`).
- Delivered stdlib Python verifier `scripts/verify-conformance-membership.py` (`--mode product` and `--mode full`), wired `--mode product` and `tests/tooling/test_conformance_membership.py` into `.github/actions/after-unit-tests/action.yml`, and landed lean harness hardening (`F1`, `F3`, `F5`, `F6`, `F11`) in `tests/review/` (pinning accepted `v1` and `v2`, advancing `REPORT` to `v3`).
- Collected clean package-mapped Release 4-lane evidence (`conformance-case-coverage-v3.json`, capture `a885121d-3375-4de9-811b-d0474678954d`), applied all 6 `quick` review patches (PE `SourceRevisionId` revision checks + full `review_directory` bindings, strict `decisions`/`reviewStatus`/metadata validation, evaluated `internal_compile` + comprehensive C# `Server` import scanner, `ConformanceEvidenceReview=true` forwarding in `verify_portable_surface.py`, `GitFacts.CaptureText` delegation in Row 60, and 5 additional unit fault tests bringing `test_conformance_membership.py` to 19/19), then re-collected fresh Release evidence (`conformance-case-coverage-v3.json`, capture `6645dec6-1fd2-47d7-b67b-699fc9d08c99`, SHA-256 `69920b23a1ea8ae7d942bf3bdfa811eded66625f947763b65bb874c7ab378261`, `candidateSha256: e0825530837e8e7befe908b84a4ce0545bcae70eceb72cff1e48debdc7c9e44f`, `415/415` floor, `98/98` additions, `14/14` suites, `portableSurfaceVerified=true` in both product and full modes).
- Verified all 11 maintained `.NET` test projects individually (`0` failures, `0` skips), `uv run --frozen pytest` (`56` passed, `54` subtests passed), `uv run --frozen pytest -q tests/review` (`185/185` passed), `--reconcile 6645dec6-1fd2-47d7-b67b-699fc9d08c99`, Dec 17 (`109` missing), live disposable `CoreFixtureContentSafetyTest.cs` link removal (`9` missing + `MISSING_COMPILE_SOURCE`, then `308/308` PASS on restore), and `python3 references/Hexalith.Builds/check.py` (exit 0 on a clean isolated commit).
- Recorded candidate closure evidence in `docs/release-evidence/story-9.8-a1-closure-record-v1.json` with `"status": "pending-quality-ci-review"`, `"A-1": "open"`, and passing CI run `https://github.com/Hexalith/Hexalith.Conversations/actions/runs/50664170199` on commit `58fe7d089908b520014fd1746f766628ebfd0476` (`After unit tests hook`: `test_conformance_membership.py` 19/19 passed; `verify-conformance-membership.py --mode product --configuration Release`: `PASS (product): floor=308/308 (reviewLaneOnly=107), additions=95/95, suites=14/14, serverCouplingFiles=14`; both `ci / Build and tests` and `windows-testsupport-windows` succeeded).

### Quality / CI acceptance and A-1 closure

On 2026-12-20 the conversation user replied “approve” as Quality / CI owner to the Story 9.8 A-1 approval packet. Detached approval record [story-9.8-a1-quality-approval-v1.json](../../../../../docs/release-evidence/story-9.8-a1-quality-approval-v1.json) (`approvalId: story-9.8-a1-quality-ci-2026-12-20`, SHA-256 `238699ceb8ab763fbc8dc3cafd2cf524311a6d06d9a4107dfc903d2ac852290d`) accepts the reviewed membership decisions (`conformance-membership-decisions-v1.json`, `DerivedProjectionKeyConformanceTest.cs` module-internal coupling, 98 post-9.2 additions, `F16` rebase note), the accepted Release coverage report (`conformance-case-coverage-v3.json`, SHA-256 `69920b23a1ea8ae7d942bf3bdfa811eded66625f947763b65bb874c7ab378261`, capture `6645dec6-1fd2-47d7-b67b-699fc9d08c99`, `415/415` floor, `109/109` Story 9.6 cases), the fault-injection probes, and passing CI run `50664170199`, and closes Epic 9 action **A-1** (`status: "approved"`, `A-1: "closed"`). All FR-20 and SM-C1 obligations remain in force, `v1`/`v2`/`v3` coverage reports are pinned immutable, and Story 16.4 retains its tenant-wide recovery obligation.

## Plan Change Log

## Review Triage Log

Pass 1 (`quick` lens): **4 high / 2 medium / 0 low / 0 false / 0 maybe-false**.

| Finding | Verdict | Route | Evidence and action |
|---|---|---|---|
| Q1 (`scripts/verify-conformance-membership.py:1105-1125, 1181-1286`) | high | patch | Verified: compiled Release DLLs embed `+<40-hex>` SourceRevisionId (`1.0.0+db19d906...`) but the verifier never checks DLL revision against `effective_revision`; `review_directory` skips `baselineRevision`, cross-tier `candidateSha256`, `runId`, and required `assemblySha256` checks. Patch to enforce DLL revision extraction/matching and complete `review_directory` bindings. |
| Q2 (`scripts/verify-conformance-membership.py:399-426, 513-530`) | high | patch | Verified: `decisions["decisions"]`, `residualServerCouplingAdditions[*]["reviewStatus"]`, `historicalProvenanceNotes`, and top-level metadata are unchecked, allowing `"status": "approved"` and `"A-1": "closed"` with `"decisions": []` or `"reviewStatus": "rejected"`. Patch to validate all fields and require valid approval records and approved `reviewStatus` before closure. |
| Q3 (`scripts/verify-conformance-membership.py:646-653, 756-786`, `RemovedTestJustificationLedgerReconciliationValidationTest.cs:27, 286-302, 331-354`) | medium | patch | Verified: coupling scan checks top-level `*.cs` instead of evaluated `internal_compile` / subdirectories, matches only bare `using Hexalith.Conversations.Server`, and Row 85 only checks portable-project exclusion on `couplingAdditions`. Patch both files to scan evaluated/all non-`bin`/`obj` sources, detect `global using`/`using static`/alias/fully-qualified `Hexalith.Conversations.Server` forms, and check all 14 files against portable. |
| Q4 (`scripts/verify-conformance-membership.py:731-744`, `tests/compatibility/verify_portable_surface.py:33-58`) | high | patch | Verified: `--mode full` calls `verify_portable_surface.py` without `-p:ConformanceEvidenceReview=true`, so non-packable references conditioned on `ConformanceEvidenceReview` bypass portable surface verification. Patch `verify_portable_surface.py` to accept optional `extra_properties` and forward `ConformanceEvidenceReview=true` in `--mode full`. |
| Q5 (`tests/review/portable/PreservationTraceabilityManifestValidationTest.cs:666-770, 871-895`) | high | patch | Verified: `RunProcessInDirectory` duplicates `GitFacts.CaptureText`, inherits ambient `GIT_DIR`/`GIT_INDEX_FILE` into mutating scratch `git` commands, and reads stdout/stderr sequentially with no timeout. Patch to delegate directly to `GitFacts.CaptureText`. |
| Q6 (`tests/tooling/test_conformance_membership.py:333-380, 709-815`) | medium | patch | Verified: unit fault suite omits tests for tampered `row96` external receipt, `MISSING_COMPILE_SOURCE`, `MISSING_REVIEW_SOURCE`, `DUPLICATE_COMPILE_ITEM`, and `SUITE_CLASS_DRIFT`, and contains a dead `if False else` expression. Patch to remove dead branch and add unit tests covering these faults plus Q1–Q4. |

## Design Notes

- **Exact TRX identity & F-4 closure:** Require a 1:1 bijection across `Results/UnitTestResult`, `TestEntries/TestEntry`, and `TestDefinitions/UnitTest` keyed by `testId` + `executionId` + `(className, name, codeBase)`. Distinct xUnit v3 theory inputs with colliding truncated display labels (e.g., `LegacyParameterNormalizationShouldRefuseOtherAssemblyIdentities`) carry distinct `testId` GUIDs and remain distinct rather than deduplicated.
- **Evaluated compilation without loading `Server` in portable:** Query `dotnet msbuild -getItem:Compile -getProperty:TargetPath` on both conformance `.csproj` files to verify evaluated `<Compile>` membership, and inspect compiled DLL metadata via `PEReader`/`MetadataReader` (C# Row 73) without loading internal runtime types into the portable process.
- **Stdlib Python for CI:** `scripts/verify-conformance-membership.py` and `tests/tooling/test_conformance_membership.py` use Python 3.12+ standard library only so `.github/actions/after-unit-tests/action.yml` runs without `uv` or `pytest`, invoking built Release DLLs directly (`dotnet <dll> -failSkips -trx <tmp>`) to satisfy `guard_actions.py`.
- **Immutability:** Accepted `story-9.2-final-record-v2.json`, `conformance-case-dispositions-v1/v2.json`, `conformance-case-coverage-v1/v2.json`, and `removed-test-justification-ledger-reconciliation-v1.json` stay byte-identical; Story 9.8 writes additive files only.

## Verification

**Commands:**
- `env -u GITHUB_ENV -u GITHUB_PATH -u GITHUB_OUTPUT -u GITHUB_STATE -u GITHUB_STEP_SUMMARY python3 -m unittest discover -s tests/tooling -p test_conformance_membership.py` -- expected: all membership, boundary, Dec 17 (109 IDs), and 9-ID missing-link fault tests pass.
- `uv run --frozen pytest` and `uv run --frozen pytest -q tests/review` -- expected: all tooling and review tests pass with `conformance-case-coverage-v1/v2` digests intact.
- Package-mapped Release restore/build of `Hexalith.Conversations.slnx`, unfiltered execution of both conformance tiers (default + `-p:ConformanceEvidenceReview=true`), `scripts/verify-conformance-membership.py` (`--mode product` and `--mode full`), and all maintained test projects run individually per `docs/runbooks/current-change-validation.md` -- expected: 0 failures, 0 skips, 0 unexplained differences across all 415 retained cases.
- `python3 references/Hexalith.Builds/check.py` -- expected: PASS before push.

**Manual checks (if no CLI):**
- Quality / CI reviews `docs/release-evidence/conformance-membership-decisions-v1.json` (including `DerivedProjectionKeyConformanceTest.cs` and post-9.2 additions), the passing Release run, fault-probe evidence (and optional repeated fault probe), and the passing CI run link before recording A-1 acceptance.
