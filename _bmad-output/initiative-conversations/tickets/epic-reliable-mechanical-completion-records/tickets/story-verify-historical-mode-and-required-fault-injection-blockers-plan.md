---
ticket: 4
status: done
type: feature
baseline_revision: "fd0d4ed85734fba9aca7b246b2f52b4774dd776c"
title: Verify historical mode and required fault-injection blockers
v6_key: 7-4-verify-historical-mode-and-required-fault-injection-blockers
created: '2026-10-01'
route: dispatch
review_loop_iteration: 0
context: []
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** The v2 generator rejects Story 7.4's historical command and binds no observed fault or restoration evidence.

**Approach:** Add contract-driven historical verification, execute the frozen 13 faults in isolated repositories, and bind their measured results into a deterministic Story 7.4 record.

## Boundaries & Constraints

**Always:** Run the six commands in `_bmad-output/initiative-conversations/v9/story-contracts/7.4.json` unchanged through `uv run --frozen --no-sync`. Preserve its inventory/digest and exit 0/PASS, 1/FAIL, 2/BLOCKED. Verify predecessor pairs 7.1–7.3 and their chain. Follow the current-change runbook and Story 7.3 completion gate, including scoped candidate, record-only, and lifecycle commits after review; no push is included.

Verify committed bytes, trees, modes, gitlinks, and commit-bound evidence. Compare closed records against closure commits. Story 6.1 has no recorded candidate. Original TRX/binaries and raw promotion results were uncommitted; label archived declarations recorded-only. State that former uncommitted state is not reconstructed. Preserve the pre-generator disposition.

**Never:** Change the contract, closed/predecessor records, product, dependencies, gitlinks, submodules, or workflows. Traverse submodules, reconstruct transient evidence, claim CI enforcement, or require V23–V29 current authority gates.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected behavior | Blocker |
| --- | --- | --- | --- |
| Historical | Closed 6.1/6.2/6.7 records | Acceptance-result v1, nonempty ledger, explicit limits | `HISTORICAL_BLOB_UNRESOLVED`, `HISTORICAL_RECORD_DRIFT` |
| Faults | Every frozen mutation executes against a passing fixture | Observed required blocker and equal before/after hashes | `FAULT_NOT_DETECTED`, `FIXTURE_NOT_RESTORED` |
| Required lane | Missing, skipped, not run, or empty | FAIL; never not-applicable | Existing test/ledger blocker |

</frozen-after-approval>

## Code Map

- Generator: preserve `verify_historical`; reuse committed tree/blob readers, `v2_scenario_from_acceptance`, `v2_verified_predecessor`, and retention/insertion helpers.
- Tests: reuse `CLOSED_RECORDS`, v2 fixture builders, `v2_snapshot`, 7.2 restoration helpers, and 7.3 workflow faults.
- Historical closure anchors: 6.1 `16e3d3db4530719aa06129ba06b34bd78f7995eb`; 6.2 `e480c3f3176cdc3d911baf91eb3e7a8cd38874aa`; 6.7 `29def441408becfbbbdc5c59b9af14a7717cb21f`. Current bytes match; recorded revisions resolve.
- Required fault blockers: `COUNT` → `TEST_COUNT_INCONSISTENT`; `SUBMODULE_PATH` → `SUBMODULE_INTERNAL_PATH`; `CANDIDATE` → `CANDIDATE_NOT_FINAL`; `GITLINK` → `GITLINK_SCOPE_MISMATCH`; `RESULT_MISSING/STALE` → `TEST_RESULTS_MISSING/STALE`; `RESULT_FAILED/SKIPPED/NOT_RUN` → `TEST_FAILED/SKIPPED/NOT_RUN`; `LEDGER_EMPTY` → `ASSERTION_LEDGER_EMPTY`; `WORKFLOW_REMOVED/DISPLACED` → `WORKFLOW_INTEGRATION_MISSING/DISPLACED`; `MARKDOWN_DIGEST` → `RECORD_CONTENT_DRIFT`.

## Tasks & Acceptance

**Execution:**

- [x] `_bmad/scripts/fixtures/story-7.4-history-v1.json` — pin closure references; derive blob/digest bindings from Git; enumerate evidence and limits.
- [x] `_bmad/schemas/story-final-record-v2.schema.json` — add closed 7.4-only history/predecessor and observed fault/restoration fields; preserve older validation.
- [x] `_bmad/scripts/generate_story_record.py` — implement historical CLI/result reader, bound-fact checks, fault metadata, predecessor chain, retention/insertion, and rendering.
- [x] `_bmad/scripts/tests/test_generate_story_record.py` — add exact AC-02…05 selectors; emit measured fault metadata in JUnit properties. Cover incomplete/duplicate/unknown faults, wrong blockers, restoration drift, historical missing/drifted objects, deterministic output, retention/insertion, and unchanged 7.1–7.3 pairs.
- [x] `docs/runbooks/story-final-record-generation.md` — document commands, verification limits, metadata, new blockers, and completion procedure.
- [x] `docs/release-evidence/story-7.4-final-record-v2.{json,md}`, this spec, and `sprint-status.yaml` — implement and verify committed-candidate retention and insertion; completion execution is captured in the generated record region.

### Review Findings

#### Code review: code group (2026-10-01)

Scope: `git diff fd0d4ed..0602e74` limited to `_bmad/scripts/generate_story_record.py`, `_bmad/schemas/story-final-record-v2.schema.json`, `_bmad/scripts/tests/test_generate_story_record.py`, and `docs/runbooks/story-final-record-generation.md`. The generated record, history fixture, spec, sprint, and gitlink paths need a separate run. The pair committed at `5d55d57` was retracted by `783de1e` before these findings were written.

- [x] [Review][Decision] Classify Git failures swallowed inside the legacy historical verifier — `v2_history_facts` calls `verify_historical`, whose `try_resolve_commit` and parse-section handlers turn `GateError` into findings. A Git timeout there changes the warnings or blockers and surfaces as `HISTORICAL_RECORD_DRIFT` exit `1`, while Implementation Notes require timeouts to keep `BLOCKED`/exit `2`. Resolved by the owner (2026-10-01): record every Git failure raised during the legacy call and convert it to `BLOCKED` `GIT_COMMAND_FAILED`. (edge)
- [x] [Review][Patch] Re-raise Git failures swallowed during the legacy `verify_historical` call as `GIT_COMMAND_FAILED` [_bmad/scripts/generate_story_record.py:5295]
- [x] [Review][Patch] Propagate `GIT_COMMAND_FAILED` from a `BLOCKED` AC-7.4-01 receipt so AC-06 reports `BLOCKED` exit `2`, not `TEST_RESULTS_FAILED` exit `1` [_bmad/scripts/generate_story_record.py:3714] — (edge, verification-gap Other)
- [x] [Review][Patch] Measure restoration after each fault's own undo, before the safety-net rewrite, and give `RESULT_MISSING` and `RESULT_STALE` real undos [_bmad/scripts/tests/test_generate_story_record.py:6234] — the `finally` block rewrites every saved file's bytes, mode, and mtime before `after_hash`, so `FIXTURE_NOT_RESTORED` cannot fire for a file mutation. (acceptance, blind)
- [x] [Review][Patch] Label the detection assertions `FAULT_NOT_DETECTED` as restoration already labels `FIXTURE_NOT_RESTORED` [_bmad/scripts/tests/test_generate_story_record.py:6231] — a genuinely undetected mutation fails a bare `assert`, and AC-06 then reports only `TEST_FAILED`. (acceptance)
- [x] [Review][Patch] Constrain `observedFault` semantics: `observedExitCode` `1`, the frozen per-ID `expectedBlocker`, and `observedBlockers` containing it [_bmad/schemas/story-final-record-v2.schema.json:1225] — baseline and restored exits are constants, but a record with exit `0`, empty blockers, and a wrong mapping validates. (acceptance, blind)
- [x] [Review][Patch] Test `HISTORICAL_*` propagation from a failing AC-7.4-01 receipt in bundle mode [_bmad/scripts/tests/test_generate_story_record.py:6559] — removing the 7.4 tuple passes all 43 Story 7.4 tests. (verification-gap)
- [x] [Review][Patch] Test a committed mode-only change to a closed record [_bmad/scripts/tests/test_generate_story_record.py:6369] — removing the `tree_entry` clause returns `PASS`. (verification-gap)
- [x] [Review][Patch] Test a fault row whose `expectedBlocker` disagrees with the frozen mapping in both lanes [_bmad/scripts/tests/test_generate_story_record.py:6402] — (verification-gap)
- [x] [Review][Patch] Test fault metadata whose `id` disagrees with its testcase parameter [_bmad/scripts/tests/test_generate_story_record.py:6402] — swapping two cases' properties passes once the name check is disabled, because lanes are sorted by ID. (verification-gap, blind)
- [x] [Review][Patch] Test historical-mode argument validation: `--format bundle`, `--output-markdown`, and a repeated `--historical` [_bmad/scripts/generate_story_record.py:3010] — (verification-gap, blind)
- [x] [Review][Patch] Assert that Story 7.4 fault rows require the observed fields [_bmad/scripts/tests/test_generate_story_record.py:6526] — deleting the `then` branch `items` still accepts bare `{id, expectedBlocker}` rows. (verification-gap)
- [x] [Review][Patch] Assert the Story 7.4 Markdown fault and historical tables [_bmad/scripts/generate_story_record.py:4198] — (verification-gap)
- [x] [Review][Patch] Assert that Story 7.1–7.3 records still reject observed-fault rows [_bmad/scripts/tests/test_generate_story_record.py:6772] — (verification-gap)
- [x] [Review][Patch] Stop claiming commit-bound evidence for closed stories that bind no evidence identities [_bmad/scripts/generate_story_record.py:5311] — 6.1 and 6.7 bind none, yet their ledger rows read `bound-blobs-and-commit-bound-evidence` `PASS`. (acceptance, blind)
- [x] [Review][Patch] Disclose that `SUBMODULE_PATH` is injected at the Git-output boundary rather than written into the fixture [docs/runbooks/story-final-record-generation.md:1114] — (acceptance, blind)
- [x] [Review][Patch] Detect `--historical=<value>` as historical mode so its flag-specific error is reachable [_bmad/scripts/generate_story_record.py:3010] — (blind)
- [x] [Review][Patch] Cover malformed fault-metadata JSON and a testcase with two fault properties [_bmad/scripts/tests/test_generate_story_record.py:6402] — (blind)
- [x] [Review][Patch] Complete the runbook's Story 7.4 blockers and name the completion checks it requires [docs/runbooks/story-final-record-generation.md:1132] — `AUTHORITY_BINDING_INVALID` now covers the 7.3 pair and chain; the conformance class and verifier commands are unnamed. (blind)
- [x] [Review][Patch] Show retained warning codes in the Markdown closed-story table [_bmad/scripts/generate_story_record.py:4186] — the disposition limit refers to warnings the rendering omits. (blind)

##### Rejected (code group 2026-10-01)

- `false` — The test fault mapping is read from the generator, but every observation is single-blocker, so value drift fails the containment assertion; the schema's exact 13-ID coverage rejects added or removed IDs. (acceptance)
- `false` — The spec's I/O row requires the observed required blocker; containment matches it, and the contract does not require exclusivity. (acceptance)
- `low` — The schema does not pin per-story dispositions, but runtime fixture equality does; per-story branches guard a forged standalone record. (acceptance)
- `low` — Remaining uncaught historical exceptions need an internal bug or corrupted immutable closure objects; argument and alias errors intentionally write nothing; the bundle re-derives facts and binds the candidate, so a stale receipt cannot pass. (acceptance, blind, edge)
- `false` — The generator's lane-equality check binds AC-04 to AC-03's hashes, as the contract requires; AC-05's "a required lane" runs through the shared generator route. (blind)
- `low` — The evidence-identity key regex is over-inclusive, but its output is pinned and deterministic; correcting it regenerates the fixture. (blind)
- `false` — Limitation subjects are intentional AC-02 assertions, an omitted `acceptance-results-bound-to-candidate` subject under-claims, and no frozen anchor has an empty archived-declaration list. (blind)
- `false` — Gitlinks come from two sources, but the anchors are frozen with immutable trees and the measured facts equal the pinned facts. (blind, edge)
- `low` — Positional scenario selection and `shlex` errors need a forbidden change to the digest-bound contract. (blind, edge)
- `false` — `run_git` raises `GIT_COMMAND_FAILED` for any exit outside its allowed codes, and the `gitmodules-permission` case covers the `root_submodule_paths` hardening. (blind)
- `low` — `record_property` warns under xunit2, but the properties are written (13 in AC-7.4-03) and no `-W error` is configured; changing the JUnit family affects every lane. (blind)
- `low` — The fixture tests use workspace objects to verify the real closure objects; committed evidence comes from a clean committed candidate. (blind)
- `low` — The schema whitespace reformat is cosmetic, tree and blob IDs share the commit shape, and pinned story IDs are intentional (B8). (blind)
- `low` — Declaration extraction runs on immutable anchor Markdown, and its output is pinned. (blind)
- `low` — Repeated Git subprocesses cost only time; batching them is a refactor. (blind)
- `low` — A bound result vanishing between its digest and re-read is a race that fails closed. (blind)
- `low` — Running from the wrong directory reports `BLOCKED` `INTERNAL_ERROR` instead of `ARGUMENT_INVALID`, failing closed. (edge)
- `low` — A closed record vanishing during the legacy reopen is a race that fails closed. (edge)
- `low` — A FIFO or directory replacing a closed record is contrived. (edge)
- `false` — Story 6.1 declares no path under `references/`, so `HEAD`'s `.gitmodules` cannot change its warnings. (edge)
- `false` — The contract maps unresolvable objects to exit `1` `HISTORICAL_BLOB_UNRESOLVED`, and CI checks out with `fetch-depth: 0`. (edge)
- `low` — A Story 7.2 pair without `measurements`, or a contract with other scenario IDs, needs a tampered pinned input and fails closed. (edge)
- `low` — An output-parent symlink swap between the check and the write needs a concurrent local attacker. (edge)
- `low` — The `root_submodule_paths` change raises only for an unborn `HEAD` in v1 historical mode. (edge)

**Acceptance Criteria:**

- Given historical anchors, when AC-01/02 execute, then bindings verify read-only and former state is explicitly unclaimed.
- Given the frozen faults, when AC-03/04 execute, then every required blocker is observed and every fixture restores byte-identically.
- Given a vacuous required lane, when AC-05 executes, then the generator fails with the applicable existing blocker.
- Given five current passing results, when AC-06 executes twice, then identical bytes bind the contract, inventory, 7.1–7.3 digests, historical results, fault ledger, and restoration hashes with the required summary.

## Implementation Notes

- Historical verification reads the pinned closure commits, recorded root revisions,
  root trees and gitlinks, and 160 bound ordinary root blobs. Story 6.1 binds its
  closure bytes where no candidate was recorded; its baseline supplies only paths
  absent at closure. Archived test and promotion declarations remain recorded-only.
  The fixture also binds 67 committed Story 6.2 evidence identities.
- Story 7.4 alone adds closed historical/predecessor and observed fault fields.
  Historical acceptance inputs and ledgers must equal the remeasured facts; every
  fault lane must bind all 13 exact blockers and equal restoration hashes. Stable
  rereads must match the scenario's measured artifact digest.
- Story 7.4 uses the existing record-only candidate retention and designated-spec
  insertion procedure. Story 7.1–7.3 pairs remain byte-identical. The final committed
  candidate, six contract commands, record-only commit, insertion verification, and
  lifecycle commit form the completion gate recorded below; no push is included.

- Missing historical commit/tree/blob objects use Git's explicit absent-object
  probe result to report `HISTORICAL_BLOB_UNRESOLVED`/exit 1. Git execution,
  timeout, permission, and unexpected probe failures preserve `BLOCKED`/exit 2.

## Spec Change Log

## Review Triage Log

| ID | Finding | Verdict | Evidence and route |
| --- | --- | --- | --- |
| B1 | Five gitlink updates appear in the review diff. | false | The initial workspace already contained these updates; external commit `a4f9cb6a30fa4da6927a4d0813f92d64ca74ad92` committed them and the ready spec. This build has made no commits or gitlink changes. Reject; preserve the external commit. |
| B2 | Historical output follows a parent symlink into a submodule. | high | `v2_output_target` checks repository containment but permits a physically resolved root-gitlink descendant; the reviewer reproduced PASS and a submodule write. Patch the historical destination check before writing. |
| B3 | Installed closed-record reads cross a submodule parent symlink. | high | `contained_file` permits any resolved path inside the umbrella repository, and the new historical caller does not exclude resolved root-gitlink descendants. The reviewer reproduced PASS after relocating closed records beneath a gitlink. Patch the historical read boundary before the legacy verifier runs. |
| B4 | Git execution failure preserves a previous PASS historical receipt. | medium | `v2_historical` catches only `V2Stop`; `GateError` escapes to generator-failure stdout without replacing the declared receipt. The reviewer reproduced a timeout after PASS. Patch the established historical receipt path to emit acceptance-result v1 BLOCKED on execution failure. |
| B5 | `.gitmodules` probe permission failures become missing-content FAIL. | medium | `root_submodule_paths` treats every probe exit 128 as absence; the historical caller then misclassifies the existing blob. Preserve Git/environment errors as BLOCKED with a direct correction to the probe handling. |
| B6 | Closed-record permission failure becomes proven content drift. | medium | The new historical read catches every `OSError` and replaces installed bytes with `None`, producing FAIL/1 even when permission denied prevents inspection. Patch the distinction between absent/drifted bytes and environmental read errors. |
| B7 | Schema accepts duplicate required fault IDs. | medium | Parent isolated validation accepted thirteen distinct objects repeating COUNT and omitting MARKDOWN_DIGEST. Runtime rejects them, but standalone record schema consumers accept the incomplete matrix. Patch the 7.4-only structural ID coverage. |
| B8 | Schema accepts duplicate historical story IDs. | medium | Parent isolated validation accepted a second 6.1 record in place of 6.2. Patch the three pinned identities and their existing order in the new branch. |
| B9 | Schema accepts duplicate predecessor IDs. | medium | Parent isolated validation accepted 7.1 in place of 7.3. Patch the 7.4 predecessor branch to require the existing 7.1–7.3 identities in order. |
| B10 | Schema accepts arbitrary replacement historical limits. | medium | Parent isolated validation accepted five unrelated strings, removing all required limitations. Patch the new branch to require the five defined statements. |
| E1 | Closed bytes change before the legacy verifier reopens them. | high | Parent reproduced PASS by appending an unparsed paragraph at `verify_historical` entry after the initial equality check. Patch a stable equality check after verification, preserving read-error classification. |
| E2 | A changed historical contract can direct output over a closed record. | high | Parent isolated reproduction changed AC-01 output to the 6.1 path; the command returned PASS and overwrote it. Patch the historical caller to require the exact frozen output path before any write. |
| V1 | Duplicate-fault test misses the distinct-ID guard. | medium | Pre-verified review demonstrated that `[duplicate]` fails the earlier testcase/metadata check and a removed set guard remains undetected. Patch the duplicate fixture to retain matching suffixes, distinct testcase identities, and distinct metadata objects. |
| V2 | Markdown historical limits lack independent verification. | medium | Pre-verified review removed all rendered limitation lines and the deterministic retention/insertion test still passed. Patch independent assertions for each required generated and inserted limitation. |

All surviving findings were corrected with direct patches: the demonstrated states
require no new public surface or intent change. No findings are deferred. Parent reproduction
evidence is archived at `/tmp/bmad-7-4-verification-7axu3wkx/triage-evidence.json`.

## Verification

- Full post-review suite: `uv run --frozen --no-sync python3 -m pytest -q _bmad/scripts/tests/test_generate_story_record.py`
  — exit 0; **415 passed** in 280.56 seconds, with no failures or skips. Log:
  `/tmp/bmad-7-4-verification-7axu3wkx/full-post-review-pytest.log`.

- Review patch regressions: 28 passed, 387 deselected; subsequent fixture-message
  checks: 11 passed, 404 deselected. Logs: `/tmp/story-7-4-review-fixes-pytest.log`
  and `/tmp/story-7-4-fixture-message-pytest.log`. All nine new fixture messages
  passed pinned commitlint; evidence: `/tmp/story-7-4-fixture-commitlint.log`.
- Post-review Debug build:
  `dotnet build tests/Hexalith.Conversations.Conformance.Tests/Hexalith.Conversations.Conformance.Tests.csproj --configuration Debug -m:1 /nr:false`
  — exit 0, zero warnings/errors. The resulting Debug executable's focused
  `StoryFinalRecordGenerationValidationTest` class passed all 10 tests with
  zero errors, failures, skips, or not-run tests. Logs are
  `/tmp/bmad-7-4-verification-7axu3wkx/debug-build-post-review.log` and
  `/tmp/bmad-7-4-verification-7axu3wkx/csharp-focused-post-review.log`.
- Workflow verification: the frozen Story 7.3 AC-01/02 arguments were passed to
  the verifier in process, redirecting only its output writer to the audit
  directory. All 33 and 22 assertions passed; original archived outputs remained
  byte-identical. The CLI rejects arbitrary temporary output paths, so the writer
  redirection preserved both the exact contract arguments and archived evidence.
  Script and receipts: `/tmp/bmad-7-4-verification-7axu3wkx/check-workflows.py` and
  `workflow-post-review-AC-7.3-{01,02}.json` in the same directory.
- Root-submodule checker and whitespace check: exit 0 after review patches.

- Focused missing-object patch checks: `uv run --frozen --no-sync python3 -m pytest -q _bmad/scripts/tests/test_generate_story_record.py -k 'missing_tree_or_blob or historical_git_environment_failures or historical_missing_or_drifted_objects or missing_recorded_baseline or historical_mode_states_worktree_limit or deterministic_record_retention_and_insertion'`
  — exit 0; 16 passed, 390 deselected; log:
  `/tmp/story-7-4-missing-object-pytest.log`.

- `uv run --frozen --no-sync python3 -m pytest -q _bmad/scripts/tests/test_generate_story_record.py`
  — earlier implementation run: exit 0; 397 passed, no failed/skipped/not-run tests; log:
  `/tmp/story-7-4-final-pytest.log`.
- Focused historical and deterministic retention/insertion checks passed; the full
  suite includes all frozen faults and restoration checks, incomplete/duplicate/
  unknown/wrong-blocker metadata, vacuous required lanes, historical missing/drifted
  facts, predecessor-chain drift, closed schemas, and stable artifact reread races.

- Full generator pytest suite and the six contract commands; no failed/skipped/not-run required lane.
- Focused C# `StoryFinalRecordGenerationValidationTest` after a Debug test-project build; workflow verifier with temporary outputs preserving archived 7.3 evidence.
- `python3 scripts/check-root-submodules.py --repository .` and `git diff --check`.
- Planning baseline: `uv run --frozen --no-sync python3 -m pytest -q _bmad/scripts/tests/test_generate_story_record.py -k historical` — exit 0, nine passed.

<!-- STORY-FINAL-RECORD:BEGIN -->
# Story 7.4 Final Record

<!-- hexalith.conversations.story-final-record.v2 markdown projection -->

Generated by `_bmad/scripts/generate_story_record.py` from the committed candidate, measured JUnit results, and acceptance results. The JSON record is authoritative; this rendering is bound to it by digest.

- Schema: `hexalith.conversations.story-final-record.v2`
- Result: `PASS`
- Story: `7.4`
- Candidate: `ba1b47622ad8d72e0ea70f01e4e695e49413c1ee`
- JSON content SHA-256 (all three digest fields zeroed): `d9751d2fbf6b76a984e279cc5f47b2290d5767570de39f54d66ce7eb7d11f082`

## Authority

| Field | Value |
| --- | --- |
| Epic | `epic-6-authority-2026-08-03-v10` |
| Architecture | `conversations-architecture-2026-08-03-v10` |
| Planning candidate | `1e9a61126d3b7a55b514b7c7c8942d5af03355e5` |
| Bundle digest | `159eec0cb13d2af422c46e9490e51432495ea61c0d034832a502c9598ff4f055` |

## Root gitlinks

| Path | Mode | Commit |
| --- | --- | --- |
| `references/Hexalith.AI.Tools` | `160000` | `3f194e17174994d308ec84af9ee2b5aa68674d0d` |
| `references/Hexalith.Builds` | `160000` | `611f7e882ec615bad534de73149c7e95431b4cd4` |
| `references/Hexalith.Commons` | `160000` | `c13dc6679aa91144b6d541078f3f20019d79c2eb` |
| `references/Hexalith.EventStore` | `160000` | `8096455e4f23f2912998e36738058b8e3d961be6` |
| `references/Hexalith.Folders` | `160000` | `c292ead0c730e7b8389e25a3d70d746f14fbe8d0` |
| `references/Hexalith.FrontComposer` | `160000` | `0e8fc836ec2292589ad800df67630a9b36bcbb5c` |
| `references/Hexalith.Memories` | `160000` | `ece4edc4c9a37a62b34d3b7c8aa901fc363c038c` |
| `references/Hexalith.Parties` | `160000` | `937cb2a343aaa74963db9bb867a2c3a01ff48677` |
| `references/Hexalith.Projects` | `160000` | `9506193e11d85ef65580207da48e5671624d9e2d` |
| `references/Hexalith.Tenants` | `160000` | `3ce15d103227fb7767820fc89c51b75b86401ff3` |

## Inventory

| Inventory | SHA-256 |
| --- | --- |
| `V9-7.4-ENTRY-v1` | `4d6bb01942d41d315ad4f3b08070a3cfe8ddcc2cae1b8981fee9b64d55ebe911` |

## Predecessors

- `7.3`

## Scenarios

| Scenario | Exit | Result | Blockers | Assertions | Result file | Result file SHA-256 |
| --- | --- | --- | --- | --- | --- | --- |
| `AC-7.4-01` | `0` | `PASS` | `none` | `20` | `artifacts/v9/7.4/AC-7.4-01.json` | `9ba49aa93a72cecba04b96c9c4801ea23f8721850ddbceb38aad2c8c943d0026` |
| `AC-7.4-02` | `0` | `PASS` | `none` | `1` | `artifacts/v9/7.4/AC-7.4-02.xml` | `64e20310d9dec58047fa256f30915698da923d38633d04a6fb0a3c90acff6349` |
| `AC-7.4-03` | `0` | `PASS` | `none` | `13` | `artifacts/v9/7.4/AC-7.4-03.xml` | `7ac020159c1707ca461fa3ab8f40d329e167b1ff11ddfb3cd4a72fa5720489c1` |
| `AC-7.4-04` | `0` | `PASS` | `none` | `13` | `artifacts/v9/7.4/AC-7.4-04.xml` | `cda5a3b0e83a31f075f2141ef9470c60cfcd73a0f6fa68b7f2832fdef16e719f` |
| `AC-7.4-05` | `0` | `PASS` | `none` | `4` | `artifacts/v9/7.4/AC-7.4-05.xml` | `0dff84ade6db3b92b02b042720b5086d4f854601811974d4f7bf00da67f6db75` |
| `AC-7.4-06` | `0` | `PASS` | `none` | `13` | none | none |

### `AC-7.4-01`

Command: `python3 _bmad/scripts/generate_story_record.py --repository . --contract _bmad-output/initiative-conversations/v9/story-contracts/7.4.json --historical --format json --output-json artifacts/v9/7.4/AC-7.4-01.json`

| Assertion | Subject | State |
| --- | --- | --- |
| `AC-7.4-01#0001` | `history::A former uncommitted working tree is not reconstructed and is not claimed.` | `PASS` |
| `AC-7.4-01#0002` | `history::Original TRX, test binaries, and raw promotion results were uncommitted; archived declarations are recorded-only.` | `PASS` |
| `AC-7.4-01#0003` | `history::Story 6.1 has no recorded candidate; its closure commit is not a reconstructed candidate.` | `PASS` |
| `AC-7.4-01#0004` | `history::Pre-generator findings retain their approved warning disposition.` | `PASS` |
| `AC-7.4-01#0005` | `history::Only root Git objects are read; submodule contents, former runtime state, and CI enforcement are not verified.` | `PASS` |
| `AC-7.4-01#0006` | `history::6.1::closure-record-bytes-modes-and-digest` | `PASS` |
| `AC-7.4-01#0007` | `history::6.1::root-commits-trees-and-gitlinks` | `PASS` |
| `AC-7.4-01#0008` | `history::6.1::bound-blobs-no-commit-bound-evidence` | `PASS` |
| `AC-7.4-01#0009` | `history::6.1::archived-declarations-recorded-only` | `PASS` |
| `AC-7.4-01#0010` | `history::6.1::disposition::pre-generator` | `PASS` |
| `AC-7.4-01#0011` | `history::6.2::closure-record-bytes-modes-and-digest` | `PASS` |
| `AC-7.4-01#0012` | `history::6.2::root-commits-trees-and-gitlinks` | `PASS` |
| `AC-7.4-01#0013` | `history::6.2::bound-blobs-and-commit-bound-evidence` | `PASS` |
| `AC-7.4-01#0014` | `history::6.2::archived-declarations-recorded-only` | `PASS` |
| `AC-7.4-01#0015` | `history::6.2::disposition::generated` | `PASS` |
| `AC-7.4-01#0016` | `history::6.7::closure-record-bytes-modes-and-digest` | `PASS` |
| `AC-7.4-01#0017` | `history::6.7::root-commits-trees-and-gitlinks` | `PASS` |
| `AC-7.4-01#0018` | `history::6.7::bound-blobs-no-commit-bound-evidence` | `PASS` |
| `AC-7.4-01#0019` | `history::6.7::archived-declarations-recorded-only` | `PASS` |
| `AC-7.4-01#0020` | `history::6.7::disposition::pre-generator` | `PASS` |

### `AC-7.4-02`

Command: `python3 -m pytest -q _bmad/scripts/tests/test_generate_story_record.py -k v2_historical_mode_states_worktree_limit --junitxml=artifacts/v9/7.4/AC-7.4-02.xml`

| Assertion | Subject | State |
| --- | --- | --- |
| `AC-7.4-02#0001` | `_bmad.scripts.tests.test_generate_story_record::test_v2_historical_mode_states_worktree_limit` | `PASS` |

### `AC-7.4-03`

Command: `python3 -m pytest -q _bmad/scripts/tests/test_generate_story_record.py -k v2_complete_fault_matrix --junitxml=artifacts/v9/7.4/AC-7.4-03.xml`

| Assertion | Subject | State |
| --- | --- | --- |
| `AC-7.4-03#0001` | `_bmad.scripts.tests.test_generate_story_record::test_v2_complete_fault_matrix[COUNT]` | `PASS` |
| `AC-7.4-03#0002` | `_bmad.scripts.tests.test_generate_story_record::test_v2_complete_fault_matrix[SUBMODULE_PATH]` | `PASS` |
| `AC-7.4-03#0003` | `_bmad.scripts.tests.test_generate_story_record::test_v2_complete_fault_matrix[CANDIDATE]` | `PASS` |
| `AC-7.4-03#0004` | `_bmad.scripts.tests.test_generate_story_record::test_v2_complete_fault_matrix[GITLINK]` | `PASS` |
| `AC-7.4-03#0005` | `_bmad.scripts.tests.test_generate_story_record::test_v2_complete_fault_matrix[RESULT_MISSING]` | `PASS` |
| `AC-7.4-03#0006` | `_bmad.scripts.tests.test_generate_story_record::test_v2_complete_fault_matrix[RESULT_STALE]` | `PASS` |
| `AC-7.4-03#0007` | `_bmad.scripts.tests.test_generate_story_record::test_v2_complete_fault_matrix[RESULT_FAILED]` | `PASS` |
| `AC-7.4-03#0008` | `_bmad.scripts.tests.test_generate_story_record::test_v2_complete_fault_matrix[RESULT_SKIPPED]` | `PASS` |
| `AC-7.4-03#0009` | `_bmad.scripts.tests.test_generate_story_record::test_v2_complete_fault_matrix[RESULT_NOT_RUN]` | `PASS` |
| `AC-7.4-03#0010` | `_bmad.scripts.tests.test_generate_story_record::test_v2_complete_fault_matrix[LEDGER_EMPTY]` | `PASS` |
| `AC-7.4-03#0011` | `_bmad.scripts.tests.test_generate_story_record::test_v2_complete_fault_matrix[WORKFLOW_REMOVED]` | `PASS` |
| `AC-7.4-03#0012` | `_bmad.scripts.tests.test_generate_story_record::test_v2_complete_fault_matrix[WORKFLOW_DISPLACED]` | `PASS` |
| `AC-7.4-03#0013` | `_bmad.scripts.tests.test_generate_story_record::test_v2_complete_fault_matrix[MARKDOWN_DIGEST]` | `PASS` |

### `AC-7.4-04`

Command: `python3 -m pytest -q _bmad/scripts/tests/test_generate_story_record.py -k v2_fault_fixtures_restore_byte_identically --junitxml=artifacts/v9/7.4/AC-7.4-04.xml`

| Assertion | Subject | State |
| --- | --- | --- |
| `AC-7.4-04#0001` | `_bmad.scripts.tests.test_generate_story_record::test_v2_fault_fixtures_restore_byte_identically[COUNT]` | `PASS` |
| `AC-7.4-04#0002` | `_bmad.scripts.tests.test_generate_story_record::test_v2_fault_fixtures_restore_byte_identically[SUBMODULE_PATH]` | `PASS` |
| `AC-7.4-04#0003` | `_bmad.scripts.tests.test_generate_story_record::test_v2_fault_fixtures_restore_byte_identically[CANDIDATE]` | `PASS` |
| `AC-7.4-04#0004` | `_bmad.scripts.tests.test_generate_story_record::test_v2_fault_fixtures_restore_byte_identically[GITLINK]` | `PASS` |
| `AC-7.4-04#0005` | `_bmad.scripts.tests.test_generate_story_record::test_v2_fault_fixtures_restore_byte_identically[RESULT_MISSING]` | `PASS` |
| `AC-7.4-04#0006` | `_bmad.scripts.tests.test_generate_story_record::test_v2_fault_fixtures_restore_byte_identically[RESULT_STALE]` | `PASS` |
| `AC-7.4-04#0007` | `_bmad.scripts.tests.test_generate_story_record::test_v2_fault_fixtures_restore_byte_identically[RESULT_FAILED]` | `PASS` |
| `AC-7.4-04#0008` | `_bmad.scripts.tests.test_generate_story_record::test_v2_fault_fixtures_restore_byte_identically[RESULT_SKIPPED]` | `PASS` |
| `AC-7.4-04#0009` | `_bmad.scripts.tests.test_generate_story_record::test_v2_fault_fixtures_restore_byte_identically[RESULT_NOT_RUN]` | `PASS` |
| `AC-7.4-04#0010` | `_bmad.scripts.tests.test_generate_story_record::test_v2_fault_fixtures_restore_byte_identically[LEDGER_EMPTY]` | `PASS` |
| `AC-7.4-04#0011` | `_bmad.scripts.tests.test_generate_story_record::test_v2_fault_fixtures_restore_byte_identically[WORKFLOW_REMOVED]` | `PASS` |
| `AC-7.4-04#0012` | `_bmad.scripts.tests.test_generate_story_record::test_v2_fault_fixtures_restore_byte_identically[WORKFLOW_DISPLACED]` | `PASS` |
| `AC-7.4-04#0013` | `_bmad.scripts.tests.test_generate_story_record::test_v2_fault_fixtures_restore_byte_identically[MARKDOWN_DIGEST]` | `PASS` |

### `AC-7.4-05`

Command: `python3 -m pytest -q _bmad/scripts/tests/test_generate_story_record.py -k v2_required_lane_cannot_pass_vacuously --junitxml=artifacts/v9/7.4/AC-7.4-05.xml`

| Assertion | Subject | State |
| --- | --- | --- |
| `AC-7.4-05#0001` | `_bmad.scripts.tests.test_generate_story_record::test_v2_required_lane_cannot_pass_vacuously[missing-TEST_RESULTS_MISSING]` | `PASS` |
| `AC-7.4-05#0002` | `_bmad.scripts.tests.test_generate_story_record::test_v2_required_lane_cannot_pass_vacuously[skipped-TEST_SKIPPED]` | `PASS` |
| `AC-7.4-05#0003` | `_bmad.scripts.tests.test_generate_story_record::test_v2_required_lane_cannot_pass_vacuously[not-run-TEST_NOT_RUN]` | `PASS` |
| `AC-7.4-05#0004` | `_bmad.scripts.tests.test_generate_story_record::test_v2_required_lane_cannot_pass_vacuously[empty-ASSERTION_LEDGER_EMPTY]` | `PASS` |

### `AC-7.4-06`

Command: `python3 _bmad/scripts/generate_story_record.py --repository . --contract _bmad-output/initiative-conversations/v9/story-contracts/7.4.json --format bundle --output-json docs/release-evidence/story-7.4-final-record-v2.json --output-markdown docs/release-evidence/story-7.4-final-record-v2.md`

| Assertion | Subject | State |
| --- | --- | --- |
| `AC-7.4-06#0001` | `generator::contract-schema-and-identity` | `PASS` |
| `AC-7.4-06#0002` | `generator::authority-bundle-digest-recomputed` | `PASS` |
| `AC-7.4-06#0003` | `generator::raw-gitlinks-equal-root-gitmodules` | `PASS` |
| `AC-7.4-06#0004` | `generator::committed-candidate-worktree-clean` | `PASS` |
| `AC-7.4-06#0005` | `generator::predecessor-scenarios-pass-with-ledgers` | `PASS` |
| `AC-7.4-06#0006` | `generator::declared-output-paths` | `PASS` |
| `AC-7.4-06#0007` | `generator::record-schema-valid` | `PASS` |
| `AC-7.4-06#0008` | `generator::deterministic-rendering` | `PASS` |
| `AC-7.4-06#0009` | `generator::json-markdown-digest-cross-binding` | `PASS` |
| `AC-7.4-06#0010` | `generator::historical-closure-facts-equal-acceptance-result` | `PASS` |
| `AC-7.4-06#0011` | `generator::predecessor-records-7.1-7.3-and-chain-verified` | `PASS` |
| `AC-7.4-06#0012` | `generator::all-thirteen-required-fault-blockers-observed` | `PASS` |
| `AC-7.4-06#0013` | `generator::all-thirteen-fixtures-restored-byte-identically` | `PASS` |

## Story 7.4 historical verification

- Contract SHA-256: `2a8f4ee3bb7e5f03e9e7846cc9f28d4dfeae441bf5274c67e9daf4eaf7c592ed`
- Historical fixture: `_bmad/scripts/fixtures/story-7.4-history-v1.json`
- Historical fixture SHA-256: `602a343c7d067b73f8ef3c24c536831e1b5059781bff5591158e176b3f485511`

| Predecessor | Record | SHA-256 |
| --- | --- | --- |
| `7.1` | `docs/release-evidence/story-7.1-final-record-v2.json` | `0a4ede3074fca55853f2fd59f065677cacea3eb700491cbc87594e117557e2f9` |
| `7.2` | `docs/release-evidence/story-7.2-final-record-v2.json` | `063a71b65e69f73f34c69e50dc516794fab5dc5377b0d20f34c85ff274a3bd5f` |
| `7.3` | `docs/release-evidence/story-7.3-final-record-v2.json` | `3825d891725e12235a54bf11f90af3811607869a9f0dd0331423b12646b07eaa` |

| Closed story | Classification | Closure | Recorded candidate | Bound blobs | Retained warnings |
| --- | --- | --- | --- | --- | --- |
| `6.1` | `pre-generator` | `16e3d3db4530719aa06129ba06b34bd78f7995eb` | none recorded | `9` | `CANDIDATE_NOT_FINAL, RECORD_NOT_DERIVED` |
| `6.2` | `generated` | `e480c3f3176cdc3d911baf91eb3e7a8cd38874aa` | `2971ab79efcf3ef11d4fba7b9139d7cae457a3f9` | `114` | none |
| `6.7` | `pre-generator` | `29def441408becfbbbdc5c59b9af14a7717cb21f` | `aa2b6b7d05d277e1c083252462b9c8244914970e` | `37` | `RECORD_NOT_DERIVED` |

- A former uncommitted working tree is not reconstructed and is not claimed.
- Original TRX, test binaries, and raw promotion results were uncommitted; archived declarations are recorded-only.
- Story 6.1 has no recorded candidate; its closure commit is not a reconstructed candidate.
- Pre-generator findings retain their approved warning disposition.
- Only root Git objects are read; submodule contents, former runtime state, and CI enforcement are not verified.

## Fault injection

| Fault | Expected blocker | Observed exit | Observed blockers | Before SHA-256 | After SHA-256 |
| --- | --- | --- | --- | --- | --- |
| `COUNT` | `TEST_COUNT_INCONSISTENT` | `1` | `TEST_COUNT_INCONSISTENT` | `f973cd21b7983fe33d4167118ef55156f776a99673fd9988474e816c9c25c3e6` | `f973cd21b7983fe33d4167118ef55156f776a99673fd9988474e816c9c25c3e6` |
| `SUBMODULE_PATH` | `SUBMODULE_INTERNAL_PATH` | `1` | `SUBMODULE_INTERNAL_PATH` | `f973cd21b7983fe33d4167118ef55156f776a99673fd9988474e816c9c25c3e6` | `f973cd21b7983fe33d4167118ef55156f776a99673fd9988474e816c9c25c3e6` |
| `CANDIDATE` | `CANDIDATE_NOT_FINAL` | `1` | `CANDIDATE_NOT_FINAL` | `62bc95b2a18fb361318fe0417a0ea47fae898947c7c570878b21a3ba694c818f` | `62bc95b2a18fb361318fe0417a0ea47fae898947c7c570878b21a3ba694c818f` |
| `GITLINK` | `GITLINK_SCOPE_MISMATCH` | `1` | `GITLINK_SCOPE_MISMATCH` | `f973cd21b7983fe33d4167118ef55156f776a99673fd9988474e816c9c25c3e6` | `f973cd21b7983fe33d4167118ef55156f776a99673fd9988474e816c9c25c3e6` |
| `RESULT_MISSING` | `TEST_RESULTS_MISSING` | `1` | `TEST_RESULTS_MISSING` | `f973cd21b7983fe33d4167118ef55156f776a99673fd9988474e816c9c25c3e6` | `f973cd21b7983fe33d4167118ef55156f776a99673fd9988474e816c9c25c3e6` |
| `RESULT_STALE` | `TEST_RESULTS_STALE` | `1` | `TEST_RESULTS_STALE` | `f973cd21b7983fe33d4167118ef55156f776a99673fd9988474e816c9c25c3e6` | `f973cd21b7983fe33d4167118ef55156f776a99673fd9988474e816c9c25c3e6` |
| `RESULT_FAILED` | `TEST_FAILED` | `1` | `TEST_FAILED` | `f973cd21b7983fe33d4167118ef55156f776a99673fd9988474e816c9c25c3e6` | `f973cd21b7983fe33d4167118ef55156f776a99673fd9988474e816c9c25c3e6` |
| `RESULT_SKIPPED` | `TEST_SKIPPED` | `1` | `TEST_SKIPPED` | `f973cd21b7983fe33d4167118ef55156f776a99673fd9988474e816c9c25c3e6` | `f973cd21b7983fe33d4167118ef55156f776a99673fd9988474e816c9c25c3e6` |
| `RESULT_NOT_RUN` | `TEST_NOT_RUN` | `1` | `TEST_NOT_RUN` | `f973cd21b7983fe33d4167118ef55156f776a99673fd9988474e816c9c25c3e6` | `f973cd21b7983fe33d4167118ef55156f776a99673fd9988474e816c9c25c3e6` |
| `LEDGER_EMPTY` | `ASSERTION_LEDGER_EMPTY` | `1` | `ASSERTION_LEDGER_EMPTY` | `f973cd21b7983fe33d4167118ef55156f776a99673fd9988474e816c9c25c3e6` | `f973cd21b7983fe33d4167118ef55156f776a99673fd9988474e816c9c25c3e6` |
| `WORKFLOW_REMOVED` | `WORKFLOW_INTEGRATION_MISSING` | `1` | `WORKFLOW_INTEGRATION_MISSING` | `39980f2aff1d017530dedf9152d3fd9981652d19bcbb538fd8a4e8361b22f7c9` | `39980f2aff1d017530dedf9152d3fd9981652d19bcbb538fd8a4e8361b22f7c9` |
| `WORKFLOW_DISPLACED` | `WORKFLOW_INTEGRATION_DISPLACED` | `1` | `WORKFLOW_INTEGRATION_DISPLACED` | `39980f2aff1d017530dedf9152d3fd9981652d19bcbb538fd8a4e8361b22f7c9` | `39980f2aff1d017530dedf9152d3fd9981652d19bcbb538fd8a4e8361b22f7c9` |
| `MARKDOWN_DIGEST` | `RECORD_CONTENT_DRIFT` | `1` | `RECORD_CONTENT_DRIFT` | `1075a16ed9956cf0a293e925048087404876c42bcfa259e29ddc79e31733929c` | `1075a16ed9956cf0a293e925048087404876c42bcfa259e29ddc79e31733929c` |

## Outputs

| Output | Path |
| --- | --- |
| JSON | `docs/release-evidence/story-7.4-final-record-v2.json` |
| Markdown | `docs/release-evidence/story-7.4-final-record-v2.md` |

## Rollback boundary

remove only Story 7.4 historical/fault fixtures, results, and records; retain Stories 7.1-7.3 and never mutate a closed record.

## Summary

| Required | Passed | Failed | Blocked | Skipped | Not run |
| --- | --- | --- | --- | --- | --- |
| `6` | `6` | `0` | `0` | `0` | `0` |
<!-- STORY-FINAL-RECORD:END -->
