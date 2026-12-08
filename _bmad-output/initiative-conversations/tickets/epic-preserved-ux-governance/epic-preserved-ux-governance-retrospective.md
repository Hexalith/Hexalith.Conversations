---
epic: epic-preserved-ux-governance
date: 2026-10-06
updated: 2026-12-08
verdict: accepted-with-open-items
criteria: declared
headless: false
phase: complete
title: 'Epic 8 Retrospective: Preserved UX Governance'
---

# Epic 8 Retrospective: Preserved UX Governance

## Epic summary

### December update: Story 8.3 and epic closure readiness

The [epic specification](epic-preserved-ux-governance.md#done-when) still records Epic 8 as `in-progress`. The current ticket-tree status reports all three stories `done`, with none merely `built` or unfinished. The [ticket entries](tickets/tickets.toml) cover R1, which restates the [initiative's R23](../../initiative-conversations.md#requirements). `tickets.py trace` found no uncovered requirement or dangling coverage and no declared invariant or OKR IDs at epic scope. All three plans exist. Trace reports `clean: false` because the plans do not repeat the literal `R1` identifier. This is a plan-to-ticket traceability gap, not missing coverage in the ticket entries or a failed execution gate.

The October review of the [versioned disposition contract](tickets/story-generate-the-versioned-ux-disposition-contract-plan.md) and [zero-gap validator](tickets/story-enforce-the-52-decision-28-acceptance-zero-gap-validator-plan.md) remains the evidence for Stories 8.1 and 8.2. The recorded baselines split that range at `8f2594d` into `92638b8..8f2594d` (40 commits) and `8f2594d..e8bba8a` (26 commits). The accepted disposition bundle and both final-record pairs are byte-identical between the October review head and `d91998d8`.

The [browser evidence isolation plan](tickets/story-isolate-browser-evidence-from-reviewed-baselines-plan.md) for Story 8.3 has no declared baseline. The evidence uses the implementation range `fb8e2008^..fb8e2008` and the fix and acceptance range `180efecf^..d91998d8`, excluding unrelated intervening work. The baseline relocation in `c21a19c3` is checked separately. `git range-diff 9254a2cb^! 180efecf^!` reports the two fix commits as equal. Acceptance commit `d91998d8` changes the Story 8.3 plan from `built` to `done` and records its closure evidence. It does not change the epic lifecycle or any executable source.

The [verification and closure entries](tickets/story-isolate-browser-evidence-from-reviewed-baselines-plan.md#verification), the [archived Epic 8 context](../../archive-v6/epic-8-context.md), the [current-change runbook](../../../../docs/runbooks/current-change-validation.md#admin-web-browser-evidence), and the [local review receipts](../../../../TestResults/story-8.3-review.Hc984f/) support this update. The receipts are ignored build output and are not required to travel with the committed plan. No Story 8.3 session transcript was used. The supplemental review covers the browser harness, manifest and patch consumer, and baseline relocation. It does not re-review unrelated commits or replay the October gates.

### October review: Stories 8.1 and 8.2

Epic 8 was selected explicitly by Jerome. Stories 8.1 and 8.2 are `done` in their specs and sprint status. The script-backed completeness check reports `story_count: 2`, `pending_stories: []`, and `retro_status: optional`.

The review range is `92638b8a2d48f12626db13afcb1f45554cbf3683..e8bba8a3185fa95544cd1cf17ac7d96582d4da48`: Story 8.1's recorded pre-change baseline through the current committed Epic 8 follow-up. The staged and concurrently evolving agent-integration work is outside this range and is preserved.

Declared criteria: `_bmad-output/planning-artifacts/prds/prd-Conversations-2026-06-02/epics.md:2542` through the Epic 8 exit. Story specs, frozen `v9/story-contracts/8.{1,2}.json`, disposition schema/JSON/Markdown, both final-record pairs, sprint status, Epic 7 retrospective, current-change runbook, and review/deferred-work records are available. The range contains 66 non-merge commits and 30 paths (8 root gitlinks). Subject attribution is 36 commits to 8.1 and 22 to 8.2; 8 name neither story, including both initial implementation/spec commits, the successor gate extension, two owner gitlink refreshes, CI correction, and follow-up tests. No merge or binary churn was unmeasured.

Executable evidence is available under `artifacts/v9/8.{1,2}/`: all five retained 8.1 TRX files and all ten 8.2 receipts match their final-record SHA-256. The current Release assembly matches 8.2; 8.1 records the earlier build. Six matching top-level Claude session files were found for 2026-10-02 through 2026-10-06; two include the same 8.2 Review 4 invocation. Session analysis is narrowed to user instructions and the relevant completion summaries, not every tool event or subagent transcript. No matching top-level Codex session was found by the exact workspace/date query. The review uses committed history and spec triage for uncovered sessions.

A temporary independent checkout at `/tmp/epic-8-retro-p6tqgz2c/checkout` exercises committed code without reading the staged Agents feature. A second checkout tests the 8.2 closure. Neither initializes submodules. Phase 3 team discussion was not requested.

Source-path shorthand below resolves as follows: scripts are under `_bmad/scripts/`, Python script tests under `_bmad/scripts/tests/`, named release records under `docs/release-evidence/`, and named runbooks under `docs/runbooks/`. Epic/spec/deferred files are under `_bmad-output/implementation-artifacts/`; planning contracts are under `_bmad-output/initiative-conversations/v9/story-contracts/`. `spec-8-1-…md` means `spec-8-1-generate-the-versioned-ux-disposition-contract.md`; `spec-8-2-…md` means `spec-8-2-enforce-the-52-decision-28-acceptance-zero-gap-validator.md`. The governing `prds/…/epics.md` is the full declared-criteria path above. C# validator names resolve under `tests/Hexalith.Conversations.Conformance.Tests/`.

## Findings

Source line numbers refer to review head `e8bba8a` unless another revision is named. Three independent `bmad-review` lenses reviewed the staged code diff. Edge-case and verification-gap lenses returned no new findings; adversarial review returned seven already recorded deferrals. Aggregate derivation ran separately. The primary sources were re-read before retaining findings below. No new blocking acceptance defect survived consolidation.

### Wins confirmed by the evidence

| Observation | Evidence | Disposition / prevention lesson |
| --- | --- | --- |
| Both final-record pairs satisfy their closed schema and deterministic JSON/Markdown parity; all 18 commands equal the frozen story contracts. | `docs/release-evidence/story-8.{1,2}-final-record-v2.json`, matching Markdown, `_bmad/schemas/story-final-record-v2.schema.json`, and `v9/story-contracts/8.{1,2}.json`; independent schema/pair/command comparison in this retrospective. Summaries are exactly `7/7/0/0/0/0` and `11/11/0/0/0/0`. | Accept. Check command equality and the complete pair at the story boundary. |
| The Story 8.1 → 8.2 handoff preserves canonical sources and the accepted disposition. | `generate_story_record.py:6312` checks predecessor pair, ancestry, committed source/output hashes, and inventories; `test_generate_story_record.py:8033` and `:8060` exercise correct and incompatible bindings. Actual Git diff over the epic contains no canonical UX source, frozen 8.x contract, or Story 7.4 record change. | Accept. Preserve predecessor bytes and validate compatibility independently. |
| Negative evidence demonstrates detection and recovery rather than only a success count. | `story-8.2-final-record-v2.json` contains 15 observed fixtures covering 13 blocker categories; each records exit 1 with exactly its expected blocker, equal before/after hashes, and successful baseline/restored checks. Producer harness: `test_generate_ux_preservation_disposition.py:270`; consumer: `generate_story_record.py:6440`. | Accept. Keep a failing mutation plus restored PASS for every new blocker. |
| Completion candidates remained final through their respective closures. | `git diff --name-only 7f91d33..c6023dd` and `28bc212..5a7c422` contain only the corresponding spec, sprint status, and record pair; no source or gitlink moved. At `5a7c422`, original-path inserted-record verification reproduced the accepted JSON byte-for-byte. | Accept. Inspect the closure commit, not only the earlier candidate. |
| Product scope stayed preserved. | `git diff --name-only 92638b8..e8bba8a -- src` is empty. Actual verifier and C# checks retain `preserved-not-activated`, source order, canonical ownership, and historical mappings. | Accept. UX preservation evidence grants no product activation or release authority. |

### Deferred findings and accepted deviations

| ID | Finding / checked scope | Instance disposition and owner | Prevention / next evidence needed |
| --- | --- | --- | --- |
| F-1 | The additional CI exclusion removes the rc.2 Client export comparison along with the retired fixed-446 assertion comparison. Contracts retain a separate snapshot; current Client exports lack an equivalent inventory check. | **Defer**, Client developer / Quality. Existing owner decision: `spec-8-2-…md:109`; ledger: `deferred-work.md:455`; exclusion: `.github/workflows/ci.yml:183`. The owner chose a snapshot after the in-flight Agents Client changes are committed. Action A-1 tracks that dependency. | Replace a retired composite check with current checks for each still-required behavior. Keep the pinned exclusion test, which passes in this retrospective. |
| F-2 | Six successor compatibility questions remain explicitly unverified against future implementations: theory TRX names, domain `status` vs execution verdict, fixture build output paths, partial summaries, gate build/restamping, and the retained sprint mask's Story 8.1-only action closures. These are recorded risks, not demonstrated Epic 8 failures. | **Defer**, Dev workflow. `deferred-work.md:432`–`:449`; inspected branches at `generate_story_record.py:5887`, `:5913`, `:5933`, `:5964`, `:5857`, and `:4754`. Action A-2 groups the future checks. | Settle each against the first implementing contract and actual output. Do not change frozen contracts or invent evidence for generators that do not yet exist. |
| F-3 | The record module grew from 6,247 to 7,369 lines and from 126 to 142 top-level functions; `v2_generate` grew from 454 to 512 lines. It now owns successor command execution and UX bindings as well as Git, history, parsing, retention, and rendering. UX derivation loads it for pair verification, and record generation loads UX derivation. | **Defer**, Dev workflow. AST measurements at both range endpoints; `generate_story_record.py:5786`, `:6055`, `:6312`, `:6527`; `generate_ux_preservation_disposition.py:283`. Continuation of Epic 7 G-1, not a size-based correctness claim. | A future maintenance slice can extract stable Git facts and pair verification behind unchanged behavior. There is no import-time recursion; dynamic loading occurs inside functions. No production dependency changed. |
| F-4 | The newly compiled Epic 8 context repeats ACTIVE entry/hold-lift and historical resolver ceremony despite the current-change policy. | **Defer**, Product / Release owner and Tech writer. `epic-8-context.md:26`, `:30` vs `current-change-validation.md:31`, `:39`. Extend existing Epic 7 item 35; do not create a second action or authority successor. | Separate immutable historical hold facts from current operational instructions. The two specs name the current runbook and explicitly require their own final records. |
| D-1 | Eight root gitlinks changed over the overall range, although story implementation guards prohibit gitlink changes. The changes occurred between stories or in the original 8.2 spec-add commit. | **Accept as-is** under the recorded owner decision. `ffbf33d`, `8f2594d`, `f415298`; `spec-8-2-…md:74`, `:151`. The four `f415298` movements are disclosed; 8.2 independently fixes the original spec-add boundary and forbids later movement. | State both the planning baseline and implementation boundary explicitly. Do not represent a baseline-wide prohibition as mechanically checked when scope starts later. |
| D-2 | Story 8.2 retains candidate `28bc212` and its accepted record, while subsequent test, runbook, and exclusion-list fixes are routine follow-ups outside that record. | **Accept as-is** under the owner decision in `spec-8-2-…md:107`. Follow-ups: `2c300fb`, `1b98f9d`, `329e019`, `e8bba8a`; they are included in this retrospective's review range. | Keep the original accepted bytes immutable and disclose which later fixes the record does not bind. Current tests cover the follow-ups. |
| D-3 | The accepted 8.2 TRX binds its original absolute repository path. A different-path clone fails; original-path restoration in a private mount namespace passes. | **Accept as-is**, evidence owner. Exact documented behavior: `story-final-record-generation.md:1351`. Archive hash and all 263 file hashes/sizes/nanosecond timestamps verified here. | Retain the archive, manifest, and recovery instructions; rebuilding is new evidence, not recovery of the original bytes. |

### Aggregate and review scope

Architecture analysis covers root tooling imports and changed project surfaces; submodule internals are outside scope. Duplication analysis compares the identified validation responsibilities, not a repository-wide clone detector. Independently declared 52/28 inventories and source reconciliations agree; the 15-entry producer/consumer fault catalogs agree. C# and Story 8.2 reuse the shared Python verifier for canonical rendering/schema parity. No competing renderer or divergent catalog was found.

Size analysis ranks non-merge churn and then measures actual ASTs. The new 499-line UX generator has 11 functions (largest 109 lines), so its focused responsibilities do not warrant calling it a second oversized module. Generated record churn is reported as churn, not object complexity.

`bmad-review` read the epic diff narrowed to executable Python, both Python test suites, both changed C# validators, final-record schema, CI, and the release-tooling test. Stories, the runbook, and prior triage supplied context. Generated evidence was checked separately by schema, hashes, command equality, canonical derivation, and receipt replay; no prose/editorial lens ran. The three code lenses checked current behavior, not hypothetical unimplemented product screens.

### Process lessons

The range contains ten explicit record-retraction commits and fourteen subjects mentioning closure/completion/checklists. Examples: `518df28`, `cb8560e`, `b7c9f9b`, `dc03a87`, `abd8bdf`, `bd3a3f8`. Both stories reached a done state before later reviews hardened their evidence guards; the current instances are fixed and tested. This continues Epic 7 items 36–37: review before freezing the accepted candidate, measure protocol cost, and prove guards can fail. The retrospective does not infer unseen session motives from these commit counts.

### December findings: Story 8.3 browser evidence isolation

The additional adversarial, edge-case, and verification-gap lenses covered the test harness and refresh tooling. The changes share one path and manifest helper across the two browser lanes and do not change production code, project references, or CI workflows. The shared Builds workflow at the pinned revision `9168d852` already collects `TestResults/shared-ci/**`. The October findings above remain historical. The [revised Epic 8 context](../../archive-v6/epic-8-context.md#technical-decisions) now separates the earlier record and hold history from current browser-test validation, which addresses the Epic 8 context instance of F-4 without closing the wider Epic 7 item.

| Observation | Evidence | Disposition / prevention |
| --- | --- | --- |
| Browser evidence writes are isolated from the reviewed baselines. Both lanes share one run ID per process. Failed or incomplete lanes retain observations but do not publish a passing manifest. | Implementation `fb8e2008`, [shared evidence helper](../../../../tests/Hexalith.Conversations.Admin.Web.Tests/Support/BrowserEvidencePaths.cs), and the three [recorded verification runs](tickets/story-isolate-browser-evidence-from-reviewed-baselines-plan.md#verification). | Accept. Keep the two-process isolation check and separate configurable-parent check when changing this harness. |
| Moving the reviewed evidence broke patch preparation. The fix restores reads from the relocated baseline and stops the documented command chain before preview on preparation failure. | `c21a19c3` moved 50 baseline paths byte-for-byte. Fix `9254a2cb` (identical to `180efecf` on main) updates the [patch tool](../../../../scripts/prepare-browser-baseline-update.py) and [runbook](../../../../docs/runbooks/current-change-validation.md#admin-web-browser-evidence). The retained ten-file patch replays at `d91998d8`. | Fixed in the accepted story. Exercise the actual patch consumer after moving baseline paths. Use A-3 for recurring coverage. |
| The checked-in historical responsive matrix still contains the 39 old screenshot paths from before the relocation. The corresponding screenshot files exist at their new location. | [Tracked viewport matrix](../../evidence/3-8a-responsive-layout-mobile-safe-triage/viewport-matrix.json), `c21a19c3`, and the patch tool's screenshot-path rewrite. The replay verifies the rewritten matrix in the disposable checkout only. | Accept the preserved historical bytes for this story. A maintainer can approve and apply a separate refresh if current links are needed. |
| The port-selection race, the lack of producing-revision metadata, and the lack of automated patch and manifest assertions remain follow-ups. A non-default Git configuration can also alter the patch format. | [Deferred-work ledger](../../deferred-work.md#story-83-review-follow-up) and its Story 12.3 review entries. A disposable probe of the patch-producing Git invocation confirmed that `color.ui=always` can give an empty successful preview of a nonempty diff, and `diff.context=0` can give a preview of a patch Git then refuses to apply. Neither occurred in the accepted replay. | Defer without treating these as a failure of the required acceptance runs. Fold the Git settings into the existing patch/manifest test follow-up (A-3). Keep the port and provenance work on the existing ledger. |
| The runbook example uses one patch filename per checkout and shows an unquoted input placeholder. Concurrent manual preparations could replace the previewed patch, and a pasted path with spaces needs quoting. | [Preparation and apply commands](../../../../docs/runbooks/current-change-validation.md#admin-web-browser-evidence). The recorded custom-parent run itself succeeds. | Defer runbook hardening with A-3. Use a distinct patch path per selected run and quote the input. This is separate from browser-run isolation. |

## Behavior verification

### October verification of Stories 8.1 and 8.2

The actual read-only CLI at the committed review head exits 0 and reports 52 decisions / 28 acceptance criteria. The focused UX Python suite passes 64 tests. The accepted, digest-matching 8.2 Release assembly runs all six UX conformance facts against the review-head source checkout: 6 passed / 0 failed / 0 skipped / 0 not-run. Both final-record JSON files validate against the closed v2 schema and both JSON/Markdown pairs verify without blockers. All 18 scenario commands equal the frozen contract commands.

The closure replay at a different repository path exits 1 with `TEST_FAILED` and `ASSERTION_LEDGER_EMPTY` for AC-8.2-01: the absolute test-DLL path in the retained TRX differs. This known repository-path binding is documented at `docs/runbooks/story-final-record-generation.md:1351`. Restoring the independent `5a7c422` checkout at the original path inside a private user/mount namespace yields exit 0 and stdout byte-identical to the accepted 8.2 JSON. The namespace preserves the user's actual workspace and index.

The durable 8.2 archive at `/mnt/d/hexalith-evidence/conversations/story-8.2/28bc212f9831efe577c5f4cd7feb3c63b08663c2.tar` has SHA-256 `4590ac211fbf27760fc45a2bb1aa2a9b9fcc341c038f7691804f55ff8daec277`, equal to its sidecar and the review decision. Every one of its 263 manifest files has the expected content digest, size, and nanosecond timestamp. No archive file was rewritten.

| Actual check | Command / method | Observed result |
| --- | --- | --- |
| Preserved bundle | `python3 _bmad/scripts/generate_ux_preservation_disposition.py --repository . --contract _bmad-output/initiative-conversations/v9/story-contracts/8.1.json --output-schema docs/release-evidence/ux-preservation-disposition-v1.schema.json --output-json docs/release-evidence/ux-preservation-disposition-v1.json --output-markdown docs/release-evidence/ux-preservation-disposition-v1.md --verify` | Exit 0; PASS; 52/28. |
| Generator/verifier and fault matrix | `python3 -m pytest -q _bmad/scripts/tests/test_generate_ux_preservation_disposition.py --junitxml=/tmp/epic-8-retro-p6tqgz2c/ux-suite.xml` | Exit 0; 64 passed; no skips/failures. Thirty pytest warnings concern JUnit-family property compatibility; the required properties are present and consumed. |
| Record-generator regressions | `python3 -m pytest -q _bmad/scripts/tests/test_generate_story_record.py --junitxml=/tmp/epic-8-retro-p6tqgz2c/record-suite.xml` | Exit 0; 562 passed; no skips/failures. Twenty-six warnings concern the same JUnit-family property compatibility. Together the two changed Python suites pass 626 tests. |
| All six positive UX facts | `dotnet tests/Hexalith.Conversations.Conformance.Tests/bin/Release/net10.0/Hexalith.Conversations.Conformance.Tests.dll -automated sync -failSkips -class Hexalith.Conversations.Conformance.Tests.UxPreservationDispositionValidationTest -trx /tmp/epic-8-retro-p6tqgz2c/ux-class.trx` | Exit 0; 6 passed, 0 failed/skipped/not-run. Uses the original digest-matching 8.2 Release build against the review-head checkout; no rebuild claimed. |
| Actual executable negative path | Included real-process CLI fixture at `test_generate_ux_preservation_disposition.py:465` | Real clean Git clone passes, a source mutation returns the expected blocker, exact restoration passes again. This exercises the tooling, not only mocked functions. |
| Closure replay | `python3 _bmad/scripts/generate_story_record.py --repository . --contract _bmad-output/initiative-conversations/v9/story-contracts/8.2.json --verify-inserted-record _bmad-output/initiative-conversations/tickets/epic-preserved-ux-governance/tickets/story-enforce-the-52-decision-28-acceptance-zero-gap-validator-plan.md` at `5a7c422`, in the documented original-path namespace | Exit 0; exact accepted JSON bytes; `11/11/0/0/0/0`. |
| Current CI exclusion | `python3 -m pytest -q tests/tooling/test_release_tooling.py -k ci_and_security_automation_cover_release_boundary --junitxml=/tmp/epic-8-retro-p6tqgz2c/conformance-selection.xml` | Exit 0; 1 passed / 21 deselected. |
| Wider release-tooling lane | `python3 -m pytest -q tests/tooling/test_release_tooling.py --junitxml=/tmp/epic-8-retro-p6tqgz2c/release-tooling.xml` | 21 passed, 1 environment-blocked failure. Exact failing command: `dotnet msbuild /tmp/epic-8-retro-p6tqgz2c/checkout/src/Hexalith.Conversations.Contracts/Hexalith.Conversations.Contracts.csproj -nologo -p:Configuration=Debug -p:CI=false -getProperty:UseHexalithProjectReferences`; exit 1 / MSB4019, missing imported Hexalith.Builds props in the intentionally uninitialized clone. The focused changed check above passes. No submodule was initialized to remove this unrelated blocker. |

Logs and machine-readable results from this run are retained under `/tmp/epic-8-retro-p6tqgz2c/`; that is temporary audit evidence, not durable release storage. Product runtime was not started: this epic changes governance tooling and conformance validation, and the `src` diff is empty. No live product UX or release claim follows.

### Story 8.3 retained evidence and independent replay

| Check | Result and source |
| --- | --- |
| Mapped Release build and test regressions | The [build-plan review verification](tickets/story-isolate-browser-evidence-from-reviewed-baselines-plan.md#verification) records zero build warnings or errors and 3,724 passing native tests across 11 projects with zero skips, including live AppHost, integration, and both conformance projects. The retained build and project logs corroborate those counts. The review also records 37 maintained tooling tests and 12 packaged-client tooling tests passing. |
| Default and custom-parent browser evidence | The two default runs overlap in the retained TRX timestamps. Both and the third run under a custom parent containing spaces passed all 14 Admin Web tests with no failures or skips. This update checked the three distinct run IDs, both lane manifests per run, all 49 generated file digests per run, 84 responsive rows with 39 resolving screenshot references, and 15 accessibility rows. The [closure evidence](tickets/story-isolate-browser-evidence-from-reviewed-baselines-plan.md#closure-evidence) records clean Git status for the runs. |
| Explicit baseline refresh | In a clean disposable checkout of `d91998d8`, `python3 scripts/prepare-browser-baseline-update.py <retained-run-directory>` produced a patch byte-identical to the retained preview. Preparation left Git status clean. The ten-file patch passed `git apply --check` and applied under the relocated evidence path. All 39 rewritten screenshot references resolved and the manual accessibility notes remained byte-identical. No patch was applied to the working repository. |
| Rejection and normalization | The [plan's verification](tickets/story-isolate-browser-evidence-from-reviewed-baselines-plan.md#verification) and retained negative-check log record incomplete, altered, and mixed runs refused with no patch, CRLF summaries producing identical patch bytes, and failed preparation stopping before preview. Independent probes confirmed the three rejections and the CRLF result with a fixture. |

This update reviewed and replayed the retained Story 8.3 evidence. It did not rebuild the solution, rerun the browser processes, or claim a new CI result.

## Previous-retro follow-through

### October follow-through snapshot

Every earlier-epic entry not already `done` in the current sprint ledger is listed below. Epic 7 items 30–32 already show `done`; this retrospective verifies the intended delivered seams (successor command support, contract retention, candidate stamps, and current CI suite selection) without claiming that all future output shapes have been exercised.

| Exact selector | Current evidence | Proposed transition |
| --- | --- | --- |
| Epic `4` + action `Add a mechanical final-record check for Epic 5 story completion that verifies test counts, file lists, changed docs/evidence, and public-contract-shape diff state from the final working tree.` | The Epic 5-specific obligation remains unresolved. Prior retro `epic-7-retro-2026-10-01.md:122` and corrective amendment `tests/epic-5-final-record-corrective-amendment-2026-08-22.md:19`; no new Epic 5 historical check in the epic diff. | None; retain `in-progress`. |
| Epic `5` + action `Promote the Story 5.3 evidence-boundary validation pattern into reusable dev/review guidance.` | Reusable historical runbook exists; the declared closure still requires Story 10.4 (`prds/…/epics.md:4153`), which remains backlog. | None; retain `open`. |
| Epic `5` + action `Keep release-facing documentation aligned with Epic 5 attestation state without claiming approval.` | Current-change runbook and final-record runbook distinguish historical records from current authority; existing Epic 5 signed decision is preserved. This is a continuing obligation, not a finite delivery proved by Epic 8. | None; retain `open`. |
| `epic-6-retro-item-27-create-approved-successor-work-for-a-dur` | Story 16.1 exists; the V14 mapping says A4 remains open until its compatible final record passes (`prds/…/epics.md:4374`). Story 16.1 is backlog. | The prior retro's unconfirmed `in-progress` proposal remains unconfirmed; retain `open`. |
| `epic-6-retro-item-28-create-approved-successor-work-for-deter` | Story 16.2 exists with deterministic replay/missing-index criteria (`:4415`), under the same explicit final-record closure rule; backlog. | Same prior unconfirmed proposal; retain `open`. |
| `epic-6-retro-item-29-add-explicit-preflight-diagnostics-for-a` | Story 16.3 exists with preflight and live reconciliation criteria (`:4447`), under the same closure rule; backlog. | Same prior unconfirmed proposal; retain `open`. |
| `epic-7-retro-item-33-make-historical-mode-flag-post-candidate` | Historical closure coverage is still unchanged: the Epic 8 diff does not extend the historical fixture. No evidence of landing; required before Story 13.1. | None; retain `open`. |
| `epic-7-retro-item-34-reconcile-gate-documentation-and-routes` | Partial progress: current runbook and CI accurately describe automation, but `step-04-review.md:15` still changes to `in-review` before the completion gate; the v9 blocker lacks `record_gate_failed`; the V14 sprint header remains stale (`sprint-status.yaml:41`). | Partial evidence supports `in-progress`, not `done`; not applied without confirmation. |
| `epic-7-retro-item-35-reconcile-epic-7-planning-authority-and` | No evidence of complete reconciliation. `epic-7-context.md:38` and `:44` still require the waived terminal ceremony; new Epic 8 context repeats entry ceremony (F-4). | None; retain `open`, extending the existing scope to Epic 8 context. |
| `epic-7-retro-item-36-reduce-the-completion-protocol-s-commit` | No evidence that the protocol cost was reduced: ten retractions remain in this range, and review changes still trigger regeneration. | None; retain `open`. |
| `epic-7-retro-item-37-keep-an-independent-mutation-style-revie` | Practice is demonstrated by the reviews and executable mutation tests, but earlier done/reopen cycles persist and no durable workflow requirement was added in this range. | Partial evidence only; retain `open`. |

No newly completed previous action was identified, so no `done` transition is offered or written. Previously unconfirmed proposals stay unchanged. Earlier item status changes remain subject to Jerome's confirmation through the skill's supported `--set-action-status` route.

## Action items

These are **proposed work, not applied fixes**. They consolidate recorded deferrals into dispatchable sprint items. Existing Epic 7 items 33–37 remain their own owners for history, documentation, planning, protocol cost, and review practice; they are not duplicated here.

| ID | Proposed action | Owner | Source / completion evidence |
| --- | --- | --- | --- |
| A-1 | After the authorized Agents Client work is committed and reviewed, add a current exported-Client API snapshot to the active CI lane, retaining the exclusion-list guard. Capture the reviewed surface and prove an unapproved export change fails it. | Client developer / Quality | F-1; `deferred-work.md:455`; owner dependency in `spec-8-2-…md:109`. |
| A-2 | Resolve the six recorded successor-gate compatibility questions against actual implementations at their first applicable gate runs: theory TRX selectors, explicit Python verdicts/full summaries, build output discovery and rebuild ordering (9.2/11.2), and allowed retrospective status closures. Keep concrete output/probe evidence and route genuine defects through the normal dev loop. | Dev workflow / Successor story implementers | F-2; `deferred-work.md:432`–`:449`. Completion requires dispositions backed by the real contract outputs, not generic speculative changes. |
| A-3 | Extend the existing deferred browser manifest and patch tests to exercise the relocated baseline, invalid inputs, and patch application under non-default Git color and context settings. Make the documented input quoted and the preview/apply path specific to the selected run. | Admin Web test maintainer / Quality | [Deferred-work ledger](../../deferred-work.md), "Add automated tests for scripts/prepare-browser-baseline-update.py and the BrowserEvidencePaths manifest contract." This proposal expands that item without creating a duplicate ticket. |

F-3's module extraction remains deferred maintenance; F-4 is routed to existing item 35. No product UI, frozen planning contract, accepted record, or source was edited by this retrospective.

## Decision records

No new ADR is proposed. Story 8.3's run-directory and patch mechanics are bounded, reversible test-tooling choices documented in its plan and runbook.

## Acceptance verdict

**Verdict: `accepted-with-open-items`. Criteria: declared. Epic 8 is ready for a separate Product Owner closure decision.** This is the retrospective's evidence-based recommendation, not an epic status transition.

| Declared criterion | Evidence supporting acceptance |
| --- | --- |
| Hard predecessor 7.4 and compatible candidates | 8.1 binds immutable 7.4; 8.2 binds the verified 8.1 pair and disposition hashes. Candidate ancestry and canonical source/output compatibility are checked independently. |
| 8.1 deterministic closed schema/JSON/Markdown with ordered 52/28 inventory and non-current historical mappings | Actual read-only canonical verifier, deterministic-generation tests, all positive C# facts, source-order reconciliation, unchanged canonical sources, and exact output hashes. |
| 8.1 scoped product/UI preservation and `7/7/0/0/0/0` | Empty epic `src` diff; actual candidate scope check; accepted schema/pair, matching retained five TRX digests and frozen commands. |
| 8.2 complete ordered zero-gap inventory and mandatory fault/restoration coverage | Six passing facts; all 13 blocker categories / 15 fixtures; exact lane/matrix attribution and restoration parity; immutable predecessor bundle. |
| 8.2 bound final record with `11/11/0/0/0/0` | Successful closure replay reproduces accepted JSON; retained receipts/build hashes and 263-file durable archive verified. |
| 8.3 isolated browser evidence and an explicit, reviewable baseline refresh | Three passing, distinct browser runs with matching manifests and clean tracked state. The accepted fix restores the refresh after relocation, and the retained patch independently replays at `d91998d8`. |

| [Epic “Done when” criterion](epic-preserved-ux-governance.md#done-when) | Assessment |
| --- | --- |
| Every story entry reaches `done` with its acceptance criteria and verification passing. | **Met.** Ticket-tree status reports 8.1 (disposition contract), 8.2 (zero-gap validator), and 8.3 (browser evidence isolation) all `done`. The October evidence remains valid for 8.1 and 8.2. The December closure and receipts support 8.3. |
| All required conformance, build, and evidence gates for Epic 8 pass with zero regressions. | **Met on the accepted evidence.** The October zero-gap and final-record gates passed. The focused October checkout's unrelated wider-lane environment blocker is retained above and is not counted as a pass. The mapped December build, native and tooling lanes, and evidence checks passed. The retained browser baseline patch was independently replayed successfully. Story 8.3 did not require a separate historical final record or a product UI activation gate. |

The remaining findings are maintenance, documentation, or future verification work. The literal R1 plan trace gap does not erase the story-to-requirement coverage or the execution evidence. Historical ACTIVE records remain historical facts. This verdict does not lift a hold, approve a release, or activate product UI scope.

## Open questions

- Future successor output implementations will settle F-2; their first gate runs must retain that evidence.
- The exact original 8.1 binary is no longer at the working build path. A digest search of 40 retained Conformance DLL paths in `/tmp` and `/var/tmp` found no match. This retrospective verifies its record/pair and retained TRX digests, and re-executes the unchanged UX facts with the accepted 8.2 binary; a complete 8.1 closure replay is not claimed unless its original build archive is recovered.
- The Product Owner's separate closure decision is pending. The [epic](epic-preserved-ux-governance.md) remains `in-progress` and all three stories remain `done`.
- If the historical responsive matrix is needed as a current browsable baseline, a maintainer must separately choose and approve a refresh. This update did not rewrite the historical matrix.

## Finalization

The December retrospective update leaves the epic, ticket tree, plans, historical evidence, and tracked follow-up status unchanged. Publishing this retrospective does not close the epic.

### October finalization record for Stories 8.1 and 8.2

The bundled `sprint_status.py update` ran with `--epic 8 --set-retro-done`, the two proposed actions, this document as `--ref`, and `--verdict accepted-with-open-items`. Result: `ok: true`, `retro_key_found: true`, retrospective `optional → done`, `action_items_added: 2`, `action_items_updated: 0`, and `last_updated: 10-06-2026 14:28`. No previous-item status flag was passed.

Stable action selectors: A-1 = `epic-8-retro-item-38-client-public-surface-snapshot`; A-2 = `epic-8-retro-item-39-successor-gate-compatibility`. Both are proposed and tracked `open`, with a reference to this document. The retro key records completion of this review; acceptance is read from the frontmatter. Only this retrospective and the scripted sprint update were authored by this run.

The writer's default line width introduced wrapping/trailing whitespace. A temporary wrapper reused the bundled update/validation functions with the YAML emitter width raised to 10,000; no skill source or sprint value was hand-edited. Its idempotent second update added/changed zero actions, and `git diff --check` passes. The resulting sprint diff is limited to `last_updated`, the retrospective key, and the two new entries.

Concurrent-work boundary: an external session committed `3448125` during finalization, including an early 48-line working skeleton and Agents changes. This run created no commit and did not stage files. Its final analysis continues to use the explicitly recorded `e8bba8a` range; the completed report and sprint update remain working-tree changes after that external commit. A-1's Client snapshot must use the separately reviewed current Agents surface, not this epic's older surface.
