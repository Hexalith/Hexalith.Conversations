---
epic: epic-thin-module-authoring-proof
date: 2026-10-21
verdict: accepted-with-open-items
criteria: declared
headless: false
title: 'Epic 11 Retrospective: Thin-Module Authoring Proof'
---

# Epic 11 retrospective — Thin-Module Authoring Proof

## Epic summary

**Outcome: `accepted-with-open-items`.** All three declared, owner-amended checkpoints verify. Four owned remediation/disclosure proposals remain open. The complete focused regression selection passes; sprint tracking marks the retrospective `done` and records four proposed actions as `open`.

Jerome selected Epic 11. `detect-epic --epic 11` reports three story keys, all done, `pending_stories: []`, and retrospective status `optional`.

Evidence range: `ed81a80ea0a8cb0c6e31f4755f082b8913389e6c..2fec61f840b0e62b539d7225a5a0471e3bb7b349` (parent of first implementation `122a63d` through entry HEAD). The Git pre-pass reports 61 commits, 165 measured paths, zero merges and five unmeasured binary revisions (receipt archives); subject attribution names 11.1 in ten commits, 11.2 in eleven, 11.3 in thirteen. Unattributed commits and intervening Story 6.4 runtime work are included in the diff but distinguished from Epic 11 delivery.

Available evidence: effective Epic 11 context and governing epic/story contracts; three completed implementation specs and committed review logs; A/B/C generated evidence, final-record pairs and retained native/fault receipts; full Git diff and per-story attribution; current architecture, sprint status, previous Epic 10 retrospective. No session transcript was found under the output artifacts; process conclusions are limited to committed logs and history. Binary receipt archives and submodule internals are not expanded as Epic 11 implementation evidence.

Temporary analysis artifacts: `/tmp/epic11-retro-x92n5v7u/epic.diff`, `claims.txt`, `git-evidence.json`. These are supporting session files, not durable acceptance receipts.

| Evidence | Primary source |
| --- | --- |
| Epic exit and story acceptance | `_bmad-output/planning-artifacts/prds/prd-Conversations-2026-06-02/epics.md:2984`; immutable `v9/story-contracts/11.{1,2,3}.json` |
| Effective ownership and scope | `_bmad-output/initiative-conversations/archive-v6/epic-11-context.md`; architecture `:333`, `:365`; three `spec-11-{1,2,3}-*.md` owner-decision blocks |
| Checkpoint A | `thin-authoring-guidance-v2.{json,md}`, `story-11.1-final-record-v2.{json,md}`, `artifacts/v9/11.1/` |
| Checkpoint B | `thin-module-fixture-proof-v1.{json,md}`, `story-11.2-final-record-v2.{json,md}`, frozen fixture, `artifacts/v9/11.2/` |
| Checkpoint C | `minimal-module-authoring-cost-sm2-v2.{json,md}`, `story-11.3-final-record-v2.{json,md}`, `artifacts/v9/11.3/` |
| Tracking and predecessor lessons | `sprint-status.yaml`, `epic-10-retro-2026-10-18.md`, `deferred-work.md:578` onward |

Evidence filenames above without directories resolve under `docs/release-evidence/`; implementation/tracker filenames resolve under `_bmad-output/implementation-artifacts/`. Fixture source labels below resolve under `tests/fixtures/Hexalith.Conversations.MinimalModule/`.

## Findings

### F-1 — Malformed fixture inventories can pass individual validators

**Sources:** `_bmad/scripts/verify_minimal_module_fixture.py:250`, `:279`, `:296`, `:435`; edge-case-hunter lens, independently reproduced.

`check_inventory` counts a symlink in the discovered path set but skips its row without a blocker. Replacing the fixture README with a symlink to identical bytes outside the repository made the actual `--inventory-only` CLI return **PASS/0**, the frozen inventory digest and `fixtureFileCount: 12`. The valid control returns 13. Separately, removing the AppHost project from the solution leaves all four project files present; `check_graph` reports no blockers with only three solution projects. That second observation is a direct graph-check probe, not a claim that full proof regeneration would accept the changed source.

All mutations ran in disposable copies and source bytes were restored. The committed fixture has all 13 regular files and all four solution projects; C's independent measurement and predecessor digests still pass. **Instance: fix now, proposed A-1. Prevention:** assert exact evaluated row and solution-project sets, and retain both negative cases alongside the valid controls. Probe results: `/tmp/epic11-retro-x92n5v7u/{symlink-cli-probe,malformed-input-probes}.json`.

### F-2 — A/B output writers retain the alias boundary already closed at C

**Sources:** fixture verifier `:672-681`, guidance verifier `:110`, guidance generator `:432`, fixture-proof generator `:380`; safe replacement helpers in `_bmad/scripts/generate_story_record.py:4841`, `:4893`; earlier deferrals in `deferred-work.md:578`, `:601`.

A/B open the requested output directly. A disposable hardlink between `alias.json` and a protected source made `write_report` overwrite the source with the report. This is an actual file-write observation, not a race claim. C uses the existing contained/replacement writer. No accepted evidence or workspace source was changed by the probe.

**Instance: defer to an approved A/B maintenance candidate, consolidated A-2. Prevention:** use the established contained, atomic replacement seam and prove source and historical-evidence bytes survive symlink/hardlink output aliases. Existing A/B output-path robustness deferrals are consolidated, not rediscovered as a new accepted-record failure.

### F-3 — Checkpoint B proves today's fixture but lacks continuous compatibility and command-registration proof

**Sources:** `MinimalModuleFixtureTests.cs:48`, `:60`; platform `DomainServiceRequestRouter.cs:157`; `.github/workflows/ci.yml:24`, `:136`; fixture stand-ins at `_bmad/scripts/tests/test_minimal_module_fixture.py:112`; existing ledger entries `deferred-work.md:595`, `:610`. These file labels refer to the fixture test file and the root-declared EventStore source, respectively.

The six tests pass now, but command handling constructs `ConversationAggregate` directly; registration assertions cover projection/query/subscriber services, not the keyed command processor. A broken domain-key registration could escape that suite. Routine CI also excludes the fixture solution and uses stub platform files in the Python fault fixtures. That suite proves verifier behavior, not ongoing compilation against the real public API.

**Instance: defer, consolidated A-3. Prevention:** add a public in-process registered-command resolution assertion and an explicit platform-backed fixture validation lane. Preserve the approved no-live-Dapr scope. These are existing tracked gaps; the current successful fixture build/run is useful positive evidence, not closure of either gap.

### F-4 — File-count comparability needs an explicit convention exception

**Sources:** shared baseline `references/Hexalith.AI.Tools/hexalith-llm-instructions.md:25`; fixture `ConversationModule.cs:19`, `:49`, `:72`, `:89`, `:103`; `ConversationAggregate.cs:9`, `:22`; frozen Story 11.2 spec `:24`, `:79`; SM-2 v2 JSON `:406`, `:469`. Adversarial lens; the parent re-read every declaration and the frozen inventory.

The frozen inventory puts five top-level types in `ConversationModule.cs` and two in `ConversationAggregate.cs`. Normal Hexalith authoring guidance requires one type per file. The explicitly approved 13-path inventory authorizes this fixture shape; this retrospective preserves it. Separating those five additional types would give **18 files**, or **68.97%** reduction against 58 estimated files, still above the inclusive 50% target. That is a hypothetical comparability calculation, not a replacement measurement.

**Instance: accept the frozen fixture as-is; propose the disclosure/spec reconciliation in A-4. Prevention:** describe the scoped convention exception and file-layout sensitivity in future authoring-cost claims. Do not rewrite accepted evidence or split the fixture during a retrospective.

### F-5 — Protocol cost and tooling coupling remain visible across stories

**Sources:** deterministic Git report and independently repeated AST import analysis (`/tmp/epic11-retro-x92n5v7u/import-aggregate.json`) for the declared range; `_bmad/scripts/generate_story_record.py`; its test file; import seams at generator `:9881`, `:10151`, `:10412`, fixture verifier `:536`, `:579`, candidate verifier `:15`; committed review/withdrawal history.

The record generator grows **9,900 → 10,801 lines**, **205 → 225** top-level definitions; its test file grows **12,538 → 13,738** lines. AST import analysis of eight new tools plus the existing record/current helpers finds **2 → 28** local directed edges and a seven-module strongly connected component, including deferred imports. These metrics establish maintenance coupling, not an import-time or runtime failure. Five withdrawal subjects and one refreshed-evidence subject occur in the range; the 11.2 JSON record alone records 3,216 added/2,675 deleted lines over eleven revisions.

**Instance: defer under existing Epic 7 items 36–37; no duplicate action. Prevention:** finish source review before publication, batch dependency refreshes at story boundaries, and preserve independent failing mutation probes. Process conclusions use committed records only; no session transcript was found.

### Aggregate coverage and positive findings

Architecture review finds four fixture projects with seven project references: three fixture-local and four direct platform references. The proof binds five resolved platform projects/assemblies. Registration, projection/query dispatch and event processing remain on public EventStore seams; Epic 11 adds no deployed Conversations runtime component. The 37 production `src/` changes in the same range belong to the separately recorded Story 6.4 prerequisite and are not attributed to this epic.

Exact AST duplication analysis of the eight new tools finds four small duplicate-body pairs (hash, canonical JSON, JSON rendering, exception initialization); repeated eight-line windows collapse to output-writing and exit-reporting regions. This is a scoped exact comparison, not repository-wide fuzzy clone analysis. F-2 routes the repeated output-writing defect. No duplicated platform runtime ownership was established.

Spec reconciliation uses the explicit approved amendments: A substitutes committed-candidate/predecessor checks for the then-absent generic verifier; B proves public platform behavior in-process; C retains the accepted 58-file/1,460-LOC estimate with low comparison confidence. The v1 SM-2 JSON/Markdown and historical guidance validation file have zero endpoint diff. The independently verified SM-1 value remains exactly **13,289**. Sources: the three frozen owner-decision blocks, `verify_sm2_evidence.py`, and unchanged historical blobs.

The three independent `bmad-review` lenses returned six observations, retained as `/tmp/epic11-retro-x92n5v7u/review-findings.json` and attributed above. The parent rechecked every surviving claim against primary sources, reproduced F-1/F-2, merged related instances and consolidated existing deferrals. No team discussion was requested.

## Behavior verification

Current guidance verification is PASS/0. The independently executed SM-2 CLI returns PASS/0 with 138 passing assertions, recomputing 13 files / 451 physical LOC / 396 nonblank LOC and 77.59% file reduction; comparison confidence remains low. The A–C candidate CLI at inspected HEAD returns PASS/0 with 88 assertions and no blockers. Sources: `/tmp/epic11-retro-x92n5v7u/{guidance,sm2,candidate}.json`.

A fresh locked fixture restore and Debug build pass; build reports zero warnings/errors. All six in-process platform fixture tests pass with zero failures/skips/not-run (`/tmp/epic11-retro-x92n5v7u/fixture-current.trx`). The native run covers registration, command/event replay, projection/query dispatch, platform endpoint ownership and event consumption. It does not establish live HTTP/Dapr operation; that scope is explicitly excluded by the approved Story 11.2 owner decision at line 42.

Initial insertion probes at current HEAD returned `RECORD_CONTENT_DRIFT` for 11.1/11.2 (later sources/gitlinks exceed their historical descendant boundary), and `WORKTREE_NOT_CLEAN` for 11.3 because this working retrospective is a new file. These are retained as distinct observations, not converted to passes. Clean disposable-checkout verification subsequently passes at each compatible completion checkpoint: 11.1 at `cc7647d` with **7/7/0/0/0/0**, 11.2 at `984daa8` with **8/8/0/0/0/0**, and 11.3 at entry HEAD `2fec61f` with **7/7/0/0/0/0**. The full insertion CLI re-derives and checks the committed pair and verbatim spec region. No submodule was initialized in that checkout. Results: `/tmp/epic11-retro-x92n5v7u/accepted-insertion-11.{1,2,3}.log`. Initial attempts with absolute spec paths were rejected as invalid designated-spec arguments; corrected invocations use the exact repository-relative paths.

The initial unfiltered four-file Python run was deliberately narrowed after **530 passing cases** and no reported failures; it ended with `KeyboardInterrupt`/exit **2**, so it is **not** recorded as a completed full-suite pass. Much of the remaining selection covers older epics' historical generator routes. The complete relevant selection below includes every test in the three new validator suites and all Story 11.1/11.2/11.3 record-route tests. **Focused result: 245 passed, 1,317 deselected, zero failures/errors/skips, exit 0.** The run includes all named A/B/C fault matrices and relevant generator routes. Its 28 warnings concern the existing `record_property` / JUnit-family compatibility warning. Raw result: `/tmp/epic11-retro-x92n5v7u/epic11-focused.xml`.

Reproduction commands (run from the repository root; temporary receipts preserve accepted files):

```bash
python3 _bmad/scripts/verify_thin_authoring_guidance.py --repository . --evidence docs/release-evidence/thin-authoring-guidance-v2.json --markdown docs/release-evidence/thin-authoring-guidance-v2.md --require-review-decision
python3 _bmad/scripts/verify_sm2_evidence.py --repository . --evidence docs/release-evidence/minimal-module-authoring-cost-sm2-v2.json --markdown docs/release-evidence/minimal-module-authoring-cost-sm2-v2.md --require-oq2-decision
python3 _bmad/scripts/verify_story_candidate.py --repository . --authority-bundle _bmad-output/initiative-conversations/v9-authority-bundle-v1.json --contract _bmad-output/initiative-conversations/v9/story-contracts/11.3.json --candidate 2fec61f840b0e62b539d7225a5a0471e3bb7b349
dotnet restore tests/fixtures/Hexalith.Conversations.MinimalModule/Hexalith.Conversations.MinimalModule.slnx --locked-mode -p:NuGetAudit=false
dotnet build tests/fixtures/Hexalith.Conversations.MinimalModule/Hexalith.Conversations.MinimalModule.slnx --configuration Debug --no-restore --nologo -m:1 -p:NuGetAudit=false -p:MinVerVersionOverride=1.0.0
dotnet tests/fixtures/Hexalith.Conversations.MinimalModule/tests/Hexalith.Conversations.MinimalModule.Tests/bin/Debug/net10.0/Hexalith.Conversations.MinimalModule.Tests.dll -automated sync -failSkips -parallel none -trx /tmp/epic11-retro-x92n5v7u/fixture-current.trx
python3 -m pytest -q -p no:cacheprovider _bmad/scripts/tests/test_thin_authoring_guidance.py _bmad/scripts/tests/test_minimal_module_fixture.py _bmad/scripts/tests/test_sm2_evidence.py _bmad/scripts/tests/test_generate_story_record.py -k 'test_thin_authoring_guidance or test_minimal_module_fixture or test_sm2_evidence or story_11' --junitxml=/tmp/epic11-retro-x92n5v7u/epic11-focused.xml
```

The clean-checkout insertion command uses the exact story-specific contract/spec at each revision listed above:

```bash
python3 _bmad/scripts/generate_story_record.py --repository . --contract _bmad-output/initiative-conversations/v9/story-contracts/11.3.json --verify-inserted-record _bmad-output/initiative-conversations/tickets/epic-thin-module-authoring-proof/tickets/story-generate-authoritative-sm-2-v2-evidence-and-decide-oq-2-plan.md
```

## Previous-retro follow-through

The immediately previous Epic 10 retrospective records A-1 through A-4 closed after its repair; sprint status agrees (`epic-10-retro-item-41` through `-44`, all `done`). Those completed items were not reopened. Every earlier action whose current tracker status is not `done` is listed below. “No closure evidence” is limited to the Epic 11 diff, current tracker and cited artifacts. It is not a claim that no work exists elsewhere.

| Exact selector | Observed follow-through / proposed status |
| --- | --- |
| Epic `4` + action `Add a mechanical final-record check for Epic 5 story completion that verifies test counts, file lists, changed docs/evidence, and public-contract-shape diff state from the final working tree.` | Tracker retains the dated October 8 successor check reference. Epic 11 provides no new Epic 5 final-state closure; retain `in-progress`, no transition proposed. |
| Epic `5` + action `Keep release-facing documentation aligned with Epic 5 attestation state without claiming approval.` | Continuing release-owner obligation; v1 history remains unchanged and the new SM-2 claim is estimate-qualified. No finite closure evidence; retain `open`. |
| `epic-6-retro-item-27-create-approved-successor-work-for-a-dur` | Story 16.1 remains backlog (`sprint-status.yaml:134`); this authoring-proof epic supplies no durable tenant-access convergence closure. No transition proposed. |
| `epic-6-retro-item-28-create-approved-successor-work-for-deter` | Story 16.2 remains backlog (`:135`); no deterministic replay/index closure in this scope. No transition proposed. |
| `epic-6-retro-item-29-add-explicit-preflight-diagnostics-for-a` | Story 16.3 remains backlog (`:136`); live AppHost preflight/terminal reconciliation is outside the approved fixture proof. No transition proposed. |
| `epic-7-retro-item-33-make-historical-mode-flag-post-candidate` | C checks its own original A/B chain and raw gitlinks; no additive 6.2/6.7 historical fixture or complete 7.1–7.4 historical verification closure appears in this diff. Retain `open`. |
| `epic-7-retro-item-34-reconcile-gate-documentation-and-routes` | CI commentary now describes the frozen reader scope (`ci.yml:269`, `docs/runbooks/epic-10-fault-regressions.md`), but the complete route/waiver/header reconciliation is not established. Retain `open`. |
| `epic-7-retro-item-35-reconcile-epic-7-planning-authority-and` | No Epic 7 authority/context reconciliation appears in the 165 changed paths. No closure evidence; retain `open`. |
| `epic-7-retro-item-36-reduce-the-completion-protocol-s-commit` | F-5 measures continuing publication/review churn and coupling. Retain `open`; this already owns the process lesson. |
| `epic-7-retro-item-37-keep-an-independent-mutation-style-revie` | Three story review logs and C's observed fault/restoration receipts show positive follow-through; a standing workflow obligation has no finite closure established by this epic. Retain `open`. |
| `epic-8-retro-item-39-successor-gate-compatibility` | B resolves real build/discovery/configuration issues and this run repeats a clean restore/build/test, but the six-question cross-gate closure and allowed retro-status transitions are not collectively evidenced. Retain `open`. |
| `epic-9-retro-item-40-add-a-routine-current-tree-conformance-c` | Routine CI still excludes `ConformanceOracleTieringValidationTest` (`ci.yml:260`, `:273`); no complete approved-assertion continuity/missing-linked-file closure appears. Retain `open`. |

No previous-item status transition is proposed, so no `--set-action-status` authorization is needed or used.

## Action items

All four items below are **proposed**. This retrospective applies no source fix, fixture change, spec reconciliation or evidence republication. Owner names identify accountable roles, not a claim that they have accepted the assignment.

| ID | Action / completion evidence | Proposed owner | Sources |
| --- | --- | --- | --- |
| `epic-11-retro-item-45-enforce-fixture-inventory-and-solution-equality` | Reject symlinked/missing evaluated rows with `MINIMAL_FIXTURE_INVENTORY_DRIFT`; require the solution's project set to equal all four frozen projects. Preserve a passing control, a real inventory-only CLI symlink failure, and a missing-AppHost graph failure with byte restoration. | Fixture verifier owner / Quality | F-1 |
| `epic-11-retro-item-46-unify-ab-output-alias-protection` | In an approved A/B maintenance candidate, reuse the established contained atomic writer for generated pairs and receipts. Exercise symlink/hardlink output aliases and require unchanged source/historical bytes. Consolidate the existing A/B writer deferrals; retain accepted publications. | Evidence tooling owner | F-2 |
| `epic-11-retro-item-47-prove-registered-fixture-commands-and-current-platform-compatibility` | Consolidate the two existing B verification gaps: exercise `CreateConversation` through the registered public in-process command processor, and add a selected platform-backed fixture restore/build/six-test lane with zero failures/skips. Explicitly retain the no-live-Dapr scope and dependency/toolchain requirements. | Platform integration / CI owner | F-3; `deferred-work.md:595`, `:610` |
| `epic-11-retro-item-48-disclose-fixture-file-layout-exception` | Publish a scoped disclosure/spec reconciliation that explains the frozen multi-type files and 13-versus-18 file sensitivity. Preserve the measured 13-file artifact and the accepted estimate's low comparison confidence; use the normal one-type convention for future comparable measurements unless explicitly excepted. | Architecture / Product owner | F-4 |

Existing Epic 7 actions 36–37 retain ownership of the protocol/coupling lesson (F-5).

## Acceptance verdict

**Machine verdict: `accepted-with-open-items`. Criteria: declared, with the explicit owner amendments recorded in each implementation spec. No human override was supplied.**

| Declared criterion | Decision evidence |
| --- | --- |
| A: platform-owned thin guidance, one non-shipping counted test AppHost, named reviewer approval and deterministic evidence | Current guidance verifier passes with required review decision. Original A insertion re-verifies at `cc7647d`, summary **7/7/0/0/0/0**. The approved substitute candidate/predecessor binding is retained. |
| B: frozen minimal fixture restores/builds, public API use, non-vacuous in-process platform behavior and generated proof | Original B insertion re-verifies at `984daa8`, summary **8/8/0/0/0/0**. Current locked restore and Debug build pass with zero warnings/errors; all **6** fixture tests pass with zero failures/skips/not-run. Original Release measurements remain bound in the accepted receipts; this Debug rerun does not replace them. |
| C: independently counted complete authoring inventory, qualified OQ-2 decision, compatible A–C chain and immutable history | Independent CLI recomputes **13 files, 451 physical LOC, 396 nonblank LOC**, **77.59%** file reduction against the accepted 58-file estimate, `measurementConfidence: high`, `comparisonConfidence: low`, `oq2Decision: accepted`. Its **138** assertion rows pass; the head candidate chain's **88** rows pass. |
| Exact final record and mandatory measured faults | Current-head C insertion independently re-derives summary **7/7/0/0/0/0**, original A/B bindings and **28** observed/restored C faults. Required historical baselines remain byte-identical and SM-1 remains **13,289**. |
| Epic completeness | Script-backed `story_count: 3`, `pending_stories: []`; every selected story is `done`. |

F-1/F-2 identify reproducible malformed-input/output handling defects; they do not show an incorrect count or false receipt in the intact committed artifacts. F-3 carries existing future-regression coverage gaps. F-4 preserves an explicitly approved inventory while proposing disclosure of its convention difference. All remain named, owned and open. The acceptance decision covers Epic 11's scoped deliverables and its estimate-qualified target attainment; production release and live Dapr acceptance require their own evidence.

## Open questions

- The machine verdict covers the declared, owner-amended Epic 11 criteria; no human acceptance override has been supplied.
- The remaining estimated-reference uncertainty is intentional: the owner retained the 58-file/1,460-LOC reference and forbade adding a reference fixture in 11.3. A fully empirical before/after benchmark requires separately authorized scope.
- The architecture assigns the existing AppHost baseline interpretation to the baseline and runtime owners before Epic 12 / Story 16.3 (`architecture.md:3190`). This retrospective establishes the approved repository-fixture proof and does not settle that wider interpretation.
- No story-session transcript was located. Runtime HTTP/Dapr topology and unrelated Story 6.4 product behavior were not exercised as Epic 11 acceptance.

Finalization used the bundled comment-preserving `sprint_status.py update` command with `--epic 11 --set-retro-done`, the four explicit action IDs above, the retrospective reference and `--verdict accepted-with-open-items`. It returned `ok: true`, `action_items_added: 4`, `action_items_updated: 0`; the story rows and earlier action statuses were preserved. The epic row remains `in-progress`; the retro key means the retrospective ran, and the machine acceptance verdict lives in this document.

The initial tracker serialization introduced wrapped scalars and trailing spaces (`git diff --check`, exit 2). A formatting-only rerun through the same bundled writer used a wide emitter, appended zero further actions and changed zero action statuses. Parsed before/after equality confirms only the timestamp, retrospective key and four appended items differ; final `git diff --check` passes. No skill source was edited.
