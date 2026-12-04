---
epic: epic-unified-evidence-boundary
date: 2026-10-18
verdict: accepted-with-open-items
criteria: declared
headless: false
title: 'Epic 10 Retrospective: Unified Evidence Boundary'
---

# Epic 10 retrospective — Unified Evidence Boundary

## Epic summary

**Current outcome: `accepted-with-open-items` after the A-3/A-4 repair.** The final
reassessment below verifies the restored integrated fault coverage and both
mutation proofs. The rejected assessment at `12e532f`, earlier checkpoint and
A-1/A-2 closures remain dated evidence. Accepted records are unchanged; this
follow-up does not republish Story 10.4 acceptance or start Epic 11.

The original-run inventory, findings and observations follow. The resumed
assessment at the end records the integrated source, current findings and
finalization; it takes precedence where the evidence changed.

Jerome explicitly selected Epic 10. The script-backed completeness check returned `story_count: 4`, `pending_stories: []`, and retrospective status `optional`. All four story rows are `done`; the epic row remains `in-progress`.

The evidence range is `2f2621aa4b40b0d44c62bf5e1e98727e7a182fec..2b3b9c3` (`7deb0e1^..2b3b9c3`), including the first Story 10.1 implementation commit. The deterministic Git inventory reports 182 non-merge commits, 169 changed paths, no merges and no unmeasured merge work. Intervening agent-runtime changes and dependency updates are distinguished from Epic 10 tooling.

Evidence available: the authoritative V14 epic carrier and amendments, Epic 10 context, all four completed specs and their review logs, four final-record JSON/Markdown pairs, retained receipts, the full Git diff and per-story subject attribution, current sprint status, and the Epic 9 retrospective. No story-session transcripts were located; process conclusions will use committed review logs and history only.

| Evidence | Source |
| --- | --- |
| Declared outcome, entry, exit and original ACs | `_bmad-output/planning-artifacts/prds/prd-Conversations-2026-06-02/epics.md:2751`; original workflow/guidance amendments at line 4005 onward |
| Effective epic context | `_bmad-output/initiative-conversations/archive-v6/epic-10-context.md` |
| Story 10.1 | `_bmad-output/initiative-conversations/tickets/epic-unified-evidence-boundary/tickets/story-provide-neutral-testsupport-helpers-and-a-safe-git-facts-runner-plan.md` |
| Story 10.2 | `_bmad-output/initiative-conversations/tickets/epic-unified-evidence-boundary/tickets/story-implement-manifest-hash-ledger-exact-diff-and-gitlink-invariants-plan.md` |
| Story 10.3 | `_bmad-output/initiative-conversations/tickets/epic-unified-evidence-boundary/tickets/story-provide-the-evidence-boundary-verifier-and-integrate-every-workflow-surface-plan.md` |
| Story 10.4, abbreviated below as “10.4 spec” | `_bmad-output/initiative-conversations/tickets/epic-unified-evidence-boundary/tickets/story-migrate-frozen-readers-repair-gate-spans-publish-the-runbook-and-prove-fault-injection-plan.md` |
| Records and retained receipts | `docs/release-evidence/story-10.{1,2,3,4}-final-record-v2.{json,md}`, `artifacts/v9/10.{1,2,3,4}/` |
| Previous retrospective and outstanding actions | `_bmad-output/initiative-conversations/tickets/epic-portable-conformance-oracle/epic-portable-conformance-oracle-retrospective.md`, `_bmad-output/implementation-artifacts/sprint-status.yaml:138` |

The subject-based Git pre-pass attributes 59 commits to 10.1, 20 to 10.2, 35 to 10.3 and nine to 10.4. Subjects without a story ID include substantial implementation work; those counts are attribution evidence, not a complete story partition. All 169 path measurements have zero unmeasured binary revisions. Net endpoint diff: 52,795 additions and 12,431 deletions. The full staged review diff and deterministic inventory are retained for this run as `/tmp/epic-10-retro-full.diff` and `/tmp/epic-10-retro-git-evidence.json`; these temporary files are not durable acceptance artifacts.

## Findings

### Original checkpoint findings and dispositions

| ID / view | Evidence and consequence | Instance disposition / prevention |
| --- | --- | --- |
| F-1 / verification gap | Routine repository CI invokes `_bmad/scripts/tests` and `tests/tooling/test_evidence_boundary_current.py` (`.github/workflows/ci.yml:137`). The importer at `tests/tooling/test_evidence_boundary_current.py:881-891` selects several adoption-test prefixes but omits `test_adoption_output_hardlink_cannot_overwrite_a_source` (`tests/tooling/test_evidence_boundary_adoption.py:169`). That existing test asserts rejection and source-byte preservation for Story 10.4's separate writer; the Story 10.3 hardlink test exercises a different function. Repeating CI collection with `-k adoption_output_hardlink` selected zero tests, with 1,838 deselected. Removing the adoption writer's `samefile` protection (`_bmad/scripts/evidence_boundary_adoption.py:397`) would therefore lose the protection without this direct regression entering routine CI. | **Fix now**, proposed A-1. Import the existing test into the current CI lane and retain the behavioral assertion; no new test framework is needed. |
| F-2 / adversarial evidence limit | `observed_fault()` accepts either `FAIL` or `BLOCKED` for every fault and records code, assertion count and restoration, without the observed state or exit (`tests/tooling/test_evidence_boundary_adoption.py:40`). The generator validates the expected fault/code association and restoration (`_bmad/scripts/generate_story_record.py:9487`), so an unavailable-history receipt does not independently establish the required `BLOCKED/2` distinction. The post-acceptance review already defers this exact issue (the 10.4 spec at line 125); dedicated runtime tests still pin the real unavailable-history behavior. | **Defer** to the next approved source candidate, proposed A-2. Persist and independently require the original state/exit for availability faults when receipts are regenerated. No actual false runtime `PASS` was established. |
| F-3 / candidate compatibility | The accepted records are bound to four immutable source candidates, not to every later `main`. At current HEAD `2b3b9c3`, the scoped 10.4 verifier returns `FAIL`, with `AUTHORITY_BINDING_INVALID` and `CHANGED_PATH_SET_MISMATCH` (522 evaluated rows), and insertion verification returns `RECORD_CONTENT_DRIFT: publication boundary or later source changed`. Later agent-runtime and CI dependency changes are visible between `476369f` and HEAD. This exact descendant restriction is already documented in the 10.4 spec at line 125; `v2_10_4_descendant_errors()` enforces it (`_bmad/scripts/generate_story_record.py:9583`). | **Accept as a historical boundary**; separately verify the accepted completion checkpoint. Downstream work must name the accepted predecessor and use its own approved current scope. Do not relabel the current-head failure as a pass or rewrite the accepted pair. |
| F-4 / aggregate size and process | Across the recorded range the generator grows from 8,271 to 9,822 lines (165 to 204 top-level definitions); its test file grows from 10,054 to 12,156 lines. Eighteen commit subjects retract or withdraw evidence after publication, including `5ad98c1`, `765fea1`, `583b7d9`, `6c46db4`, `071d3e2` and `6908c52`. The completed specs record repeated review repairs and remeasurement. These measurements show protocol and maintenance cost, not a size-only correctness defect. | **Defer** under existing Epic 7 actions 36–37; avoid another duplicate action. Freeze and review sources before publication, and retain independent negative probes. Process inference is limited to committed records; session transcripts were unavailable. |
| F-5 / edge-case cross-story invariant | `v2_10_4_assertion_rows()` checks uniqueness of `(id, subject)` (`_bmad/scripts/generate_story_record.py:9385`), while the shared ledger rejects a second evaluated `id` regardless of subject (`tests/Hexalith.Conversations.TestSupport/AssertionLedger.cs:31`). A direct call with two passing rows sharing `id: repeated` and differing subjects is accepted by the Python receipt parser. No duplicate IDs were found in the retained 10.3 or 10.4 record ledgers; this is an unguarded malformed-receipt path. | **Fix now**, proposed with A-2. Enforce shared identity semantics at receipt consumption and add a same-ID/different-subject negative case before the next approved publication. |

The three independent `bmad-review` lenses produced one grounded finding each: verification-gap → F-1, adversarial → F-2, edge-case-hunter → F-5. The parent re-opened each primary source, reproduced the identity acceptance and CI collection gap, and consolidated them here. No severity ranking was added. Unsupported and intentionally accepted alternatives are not defects. Team discussion was not requested.

### Aggregate views checked

The neutral helper and runner projects are non-packable and non-publishable. The helper has no production-project reference; the runner references only TestSupport (`tests/Hexalith.Conversations.TestSupport/*.csproj`, `tests/Hexalith.Conversations.TestSupport.Runner/*.csproj`). The Python current verifier calls that runner, adoption reuses the current verifier, and the final-record generator consumes both. This is the intended shared tooling boundary; no new production dependency was found in these project declarations. The full range includes unrelated runtime changes, which are not treated as Epic 10 delivery.

The duplication check was scoped to the migrated readers and the new verifier modules. Shared discovery, containment, hash and Git seams replace local reader plumbing; the retained entry snapshot enumerates all 27 before/after blobs and allowed substitutions (`artifacts/v9/10.4/reader-entry-v1.json`). No repository-wide clone analysis was run. God-class inspection identified the existing generator's growth above, without asserting that every new definition should become a separate module.

An independent aggregate cross-check also evaluated both helper projects' Debug and Release MSBuild properties/reference items: both remain non-packable/non-publishable, with no helper dependency on production assemblies and only the helper reference from Runner. It independently reconstructed all 27 current readers from the baseline blobs, enumerated substitutions and sole approved count correction, with no discrepancy; the snapshot SHA-256 is `34e2d2ae3aab0580ab4338a9eec1f2f8590b8dbca6f3949aad519a0148b133f9`. Raw Git inspection confirms exactly nine approved mode-`160000` transitions and three unchanged roots between `1915a47` and source candidate `7e5a4b7`. Original reader/workflow inventories and Story 10.4 contract remain byte-identical to epic entry. This check inspected sources and Git facts; it did not rerun the native conformance suites.

The portable-tier helper exception is explicit and narrow: only the exact neutral helper is permitted, and its evaluated references, pack and publish properties are guarded (`_bmad/scripts/verify_conformance_tiering.py:164`, `tests/tooling/test_evidence_boundary_adoption.py:220`). The 10.4 post-acceptance disposition accepts that exception; no unexplained shipped dependency was found.

Spec reconciliation uses the effective owner amendments: ten surviving installed workflow bodies plus render parity replace retired aliases; the single approved assertion correction is 10 to 12 submodules; nine exact approved gitlink transitions supersede preservation only for their named endpoints. Original inventories and predecessor evidence remain provenance (the 10.4 spec at lines 26–49, `_bmad/scripts/evidence_boundary_adoption.py:21-104`). The historical carrier's original commands are not silently interpreted as current operational requirements.

## Behavior verification

The changed behavior is evidence tooling. This run exercises the real verifier CLI and the native Git/helper implementation; no product AppHost behavior is claimed for the unrelated runtime work in the broad Git range.

| Check | Observation |
| --- | --- |
| Four accepted record pairs | `v2_verify_pair()` returns no blockers for 10.1, 10.2, 10.3 and 10.4. Their summaries are respectively `7/7/0/0/0/0`, `9/9/0/0/0/0`, `8/8/0/0/0/0`, and `9/9/0/0/0/0`. |
| Closed record schema | All four accepted JSON records validate against `_bmad/schemas/story-final-record-v2.schema.json`, with zero schema errors. |
| Retained measured files | Recomputed SHA-256 values match every existing referenced artifact under `artifacts/v9/`: 5 for 10.1, 8 for 10.2, 7 for 10.3, and 9 for 10.4 (the last includes the entry snapshot). This is retained-byte verification, not a claim that all historical native binaries were rebuilt. |
| Shared helper build and execution | `dotnet build tests/Hexalith.Conversations.TestSupport.Tests/Hexalith.Conversations.TestSupport.Tests.csproj --configuration Debug --no-restore -m:1` succeeds with zero warnings/errors. Direct built-assembly execution with `-automated sync -failSkips` passes 41 tests, with zero failed, skipped or not-run cases. |
| Current-head scoped verifier | The runbook's 10.4 command without `--output` returns `FAIL` with the two F-3 blockers, 522 evaluated assertions. |
| Current-head insertion verification | The effective 10.4 `--verify-inserted-record` command exits 1 with `RECORD_CONTENT_DRIFT`, as F-3 documents. |
| Accepted completion checkpoint | The real scoped verifier against a detached temporary checkout at `476369f` exits 0: `PASS`, zero blockers, 522 evaluated assertions. The same checkpoint's insertion verification exits 0 and re-derives the exact `9/9/0/0/0/0` record. Neither command rewrites the accepted pair. |
| Independent final-record workflow guards | Both exact Story 7.3 contract commands pass at the accepted checkpoint: AC-7.3-01 presence/placement and AC-7.3-02 parity. Outputs are confined to the disposable checkout. |
| Unavailable-history behavior | The actual 10.4 verifier against the accepted checkout, with unavailable candidate `ffffffffffffffffffffffffffffffffffffffff`, exits 2: `BLOCKED`, `REVISION_INVALID`, eight ledger rows. No green result is inferred from missing history. |
| F-1 direct regression and CI collection | Explicit `python3 -m pytest -q tests/tooling/test_evidence_boundary_adoption.py -k adoption_output_hardlink -p no:cacheprovider` passes one test (85 deselected). The exact routine CI collection with that selector collects zero (1,838 deselected). |
| F-2/F-5 read-only probes | A synthetic `FAIL`/`GIT_UNAVAILABLE` observation is accepted by `observed_fault()` without a recorded original result/exit. Two passing rows with equal IDs and different subjects are accepted by `v2_10_4_assertion_rows()`. Neither probe modifies repository bytes. Retained 10.3/10.4 ledgers contain no repeated IDs. |
| Focused Python regressions | 825 passed, 1,044 deselected, zero failed/errors/skipped. The run includes current/adoption tooling, Story 10.1–10.4 generator regressions, result-schema checks, complete fault matrices and promotion-span coupling. There were 350 warnings, including existing `record_property`/JUnit-family warnings; no acceptance receipts were regenerated. |

The exact focused Python invocation was:

```bash
python3 -m pytest -q tests/tooling/test_evidence_boundary_current.py tests/tooling/test_evidence_boundary_adoption.py _bmad/scripts/tests/test_generate_story_record.py _bmad/scripts/tests/test_evidence_boundary_result_schema.py _bmad/scripts/tests/test_verify_evidence_boundary.py _bmad/scripts/tests/test_verify_submodule_promotion.py -k 'story101 or story102 or story103 or story104 or current or adoption or complete_fault_matrix or evidence_gate_span_coupling or result_schema' -p no:cacheprovider --junitxml=/tmp/epic-10-retro-focused.xml
```

Two attempted workflow probes used an alternative output location and were rejected with `ARGUMENT_INVALID`; reruns use the exact contract-declared paths in the temporary checkout. These argument errors are not product findings.

The exact current-head commands behind F-3 were:

```bash
python3 _bmad/scripts/verify_evidence_boundary.py --repository . --authority-bundle _bmad-output/initiative-conversations/v9-authority-bundle-v1.json --current-binding _bmad-output/initiative-conversations/story-10.4-current-binding-v1.json --baseline 1915a47123737859e3ac31872fa787fa8c0bd1e3 --candidate HEAD --verify-workflows --format json
python3 _bmad/scripts/generate_story_record.py --repository . --contract _bmad-output/initiative-conversations/story-10.4-current-contract-v1.json --verify-inserted-record _bmad-output/initiative-conversations/tickets/epic-unified-evidence-boundary/tickets/story-migrate-frozen-readers-repair-gate-spans-publish-the-runbook-and-prove-fault-injection-plan.md
```

Their results are `FAIL`/1 and `RECORD_CONTENT_DRIFT`/1, respectively. Repeating the same invocations with the script paths resolved absolutely and `--repository /tmp/epic-10-retro-accepted-28pg7ljw/checkout` at detached `476369f` yields `PASS`/0 and the original record/0. The disposable checkout initialized no submodules and was removed after verification. Native results, focused-test output and CLI JSON are retained under `/tmp/epic-10-retro-*` for this session; durable acceptance receipts remain the committed ones.

All current-head observations above precede this retrospective's sprint-status edits. They describe the `2b3b9c3` checkout as inspected, not a fresh acceptance claim for the later tracking changes.

## Previous-retro follow-through

Every earlier-epic action not already `done` was considered. “No closure evidence” below is limited to the Epic 10 diff, current tracker and cited artifacts; it does not assert that no work occurred elsewhere. Jerome confirmed the Epic 5 reusable-guidance action's `open → done` transition during this retrospective. Only that prior-item transition is authorized; all other prior statuses remain unchanged.

| Exact selector | Evidence / proposed transition |
| --- | --- |
| Epic `4` + action `Add a mechanical final-record check for Epic 5 story completion that verifies test counts, file lists, changed docs/evidence, and public-contract-shape diff state from the final working tree.` | The retained tracker reference is the separate `_bmad-output/initiative-conversations/tests/epic-5-final-record-successor-2026-10-08-check.json`. Epic 10 establishes reusable integrity and completion guards, but supplies no new Epic 5 final-state closure. Retain `in-progress`; no transition proposed. |
| Epic `5` + action `Promote the Story 5.3 evidence-boundary validation pattern into reusable dev/review guidance.` | **Landed:** current runbook, three project customizations, ten installed routes/render parity, 27-reader migration and compatible 10.4 record are all bound; accepted-checkpoint boundary/insertion and both workflow guards pass. Sources: `docs/runbooks/evidence-boundary-validation.md:1-89`, `_bmad/custom/bmad-{build,build-auto,review}.toml`, accepted 10.4 record and the behavior table above. **Jerome confirmed `done`** during this retrospective. This closes reusable guidance, not release approval. |
| Epic `5` + action `Keep release-facing documentation aligned with Epic 5 attestation state without claiming approval.` | Continuing obligation. The 10.4 runbook explicitly grants no release authorization and historical evidence is preserved, but no finite release-owner closure is supplied. Retain `open`; no transition proposed. |
| `epic-6-retro-item-27-create-approved-successor-work-for-a-dur` | Story 16.1 remains backlog in sprint status; no durable tenant-access projection closure is in this tooling epic. No closure evidence found; retain `open`. |
| `epic-6-retro-item-28-create-approved-successor-work-for-deter` | Story 16.2 remains backlog; no deterministic replay/index completion evidence is in this scope. Retain `open`. |
| `epic-6-retro-item-29-add-explicit-preflight-diagnostics-for-a` | Story 16.3 remains backlog; this run does not exercise AppHost preflight or terminal reconciliation. No closure evidence found; retain `open`. |
| `epic-7-retro-item-33-make-historical-mode-flag-post-candidate` | The new 10.3/10.4 candidate routes do not establish additive 6.2/6.7 historical fixtures or the complete 7.1–7.4 closure set. No full closure evidence found; retain `open`. |
| `epic-7-retro-item-34-reconcile-gate-documentation-and-routes` | Partial progress: Story 10.3 restores current completion guards and both pass. The tracker header still carries the V14 hold/backlog wording (`sprint-status.yaml:41`), and the complete earlier route/waiver list is not closed. No transition proposed; retain `open`. |
| `epic-7-retro-item-35-reconcile-epic-7-planning-authority-and` | Epic 10 context now distinguishes approved current scope from historical requirements, but no complete Epic 7 authority/context reconciliation appears in the changed paths. Retain `open`. |
| `epic-7-retro-item-36-reduce-the-completion-protocol-s-commit` | F-4's 18 withdrawal/retraction subjects and 10.3 baseline refreshes show the cost remains. Retain `open`. |
| `epic-7-retro-item-37-keep-an-independent-mutation-style-revie` | All four specs retain independent review and mutation evidence. This is positive follow-through for Epic 10; it does not establish universal closure of the standing process obligation. Retain `open`. |
| `epic-8-retro-item-39-successor-gate-compatibility` | Native/Python receipt identity and lifecycle paths receive further coverage, but the action also requires later 11.2 build/discovery evidence and all six named questions. No complete closure found; retain `open`. |
| `epic-9-retro-item-40-add-a-routine-current-tree-conformance-c` | The portable helper exception was repaired (`_bmad/scripts/verify_conformance_tiering.py`, commits `2b9e090`, `c1ba908`), but current CI still excludes the tier freeze controls. No routine approved-assertion continuity/missing-linked-file closure is established by this diff. Retain `open`. |

## Action items

The original run proposed the following two owned items; both were subsequently
closed as recorded below. The resumed assessment adds A-3/A-4 rather than
rewriting those historical closures. No bound source, spec intent, receipt or
accepted record is edited by this retrospective.

| ID | Action and completion check | Owner | Finding |
| --- | --- | --- | --- |
| A-1 (`epic-10-retro-item-41-run-adoption-hardlink-in-ci`) | Add the existing Story 10.4 output-hardlink regression to the routine current-lane importer. The exact CI collection must select it, and its execution must prove `EVIDENCE_OUTPUT_FORBIDDEN` plus unchanged protected source bytes. Retain a failing mutation check when the writer's collision guard is removed. | Quality / CI owner | F-1 |
| A-2 (`epic-10-retro-item-42-harden-receipt-state-and-identity`) | At the next approved evidence-tooling source candidate, align receipt assertion uniqueness with shared `AssertionLedger` IDs and retain the observed verifier result/exit in fault receipts. Reject same-ID/different-subject rows and require `BLOCKED/2` for unavailable Git/history. Regenerate candidate-bound acceptance evidence through the normal development workflow; preserve prior accepted records as history. | Evidence tooling owner | F-2, F-5 |

Existing Epic 7 actions 36–37 continue to own F-4's protocol cost and negative-review practice. The additional post-acceptance maintenance deferrals in the 10.4 spec remain there; this retrospective does not auto-apply or silently close them.

## Acceptance verdict

**Prior integrated verdict: `rejected`. Criteria: declared.** The resumed assessment at
`12e532f` supersedes the original checkpoint decision: Story 10.4's explicit
review-loop requirement to mutate the actual frozen authority chain is not
demonstrated by the integrated fault suite (F-7 below). All stories are still
`done`; completeness alone does not establish that requirement. No human
acceptance override was supplied.

The original assessment was `accepted-with-open-items`. Its accepted-checkpoint
evidence is retained in the following table; it does not certify later integrated
source changes.

| Declared criterion | Evidence |
| --- | --- |
| Neutral safe Git facts and helper boundary | 10.1 pair verifies at source candidate `79f4b126ca66d419a584855936ce56a1266cce67`, summary `7/7/0/0/0/0`; current Debug helper suite passes 41 cases. Helper/runner project declarations retain their non-shipping boundary. |
| Manifest, payload, exact diff, raw gitlink, root and nonempty-ledger invariants | 10.2 pair verifies at `5a119ff283a8f81906a52d983e50b04b76fae0ed`, summary `9/9/0/0/0/0`; its predecessor list is exactly `[10.1]`. Retained measurements hash correctly and current native helper tests pass. |
| Scoped verifier, distinct states and current workflow/guidance integration | 10.3 pair verifies at `6908c5264c388cca1b094400c5abfa320482c5e3`, summary `8/8/0/0/0/0`, predecessor `[10.2]`. Ten approved installed routes and their rendered parity are preserved by the 10.4 successor scope; both independent completion guards pass. |
| Frozen-reader migration, exact approved corrections, fault injection, promotion spans and runbook | 10.4 pair verifies at `7e5a4b765a4437f361fac7e7bb4f13e5b7cf3ec8`, summary `9/9/0/0/0/0`, predecessor `[10.3]`. Accepted checkpoint `476369f` passes actual boundary verification and full insertion rederivation. All 27 original entry identities, one explicit assertion correction and nine approved gitlink transitions remain bound. |
| Compatible completed epic | `detect-epic --epic 10` reports four story keys, `pending_stories: []`. The 10.4 rederivation verifies its predecessor and receipt chain; each earlier accepted pair also passes digest/schema verification. |

F-1, F-2 and F-5 concern future regression assurance and malformed evidence consumption. They do not establish a failed accepted AC or a defect in the retained measurements. The later current-head `FAIL` remains visible under F-3; acceptance here is explicitly of the compatible accepted story checkpoints, without a claim that every future main commit lies within their frozen source boundary. Sprint retrospective `done` means the retrospective ran; acceptance is encoded only in this document's frontmatter.

## Open questions

- Downstream Epic 11/15 consumers must bind the accepted 10.4 record and use their own approved current scope; current-head replay of the old 10.4 scope is deliberately red after unrelated source changes.
- The Epic 10 parent row remains `in-progress` although all four stories are `done`. The bundled retrospective updater changes the retrospective key only; it does not decide the epic lifecycle status.
- Jerome confirmed closing the reusable-guidance action from Epic 5; finalization applies that one prior-item transition through the bundled status script.

## Finalization

The bundled `sprint_status.py update` completed successfully: `ok: true`, `retro_key_found: true`, retrospective `optional → done`, `action_items_added: 2`, `action_items_updated: 1`, `last_updated: 10-18-2026 10:58`, echoed verdict `accepted-with-open-items`. The single prior-item update is exactly the Epic 5 guidance action Jerome confirmed; its status is now `done`. All other prior statuses are preserved. Both new actions are `open` and reference this document. The parent epic row remains `in-progress` because the bundled updater does not modify it.

The updater's default YAML width initially wrapped long keys with trailing whitespace. A second invocation of the same updater used an in-memory emitter width of 4,096, with no status/action flags, preserving every status and eliminating that formatting churn. It reported zero actions added/updated. No skill source or YAML was hand-edited. Final `git diff --check`, document frontmatter, action selectors, and tracker consistency checks pass.

The document and sprint tracking are the only repository changes. No source fix, record regeneration, commit or push was performed. The temporary detached checkout was removed after its passing checks.

## A-1/A-2 follow-up closure — 2026-10-18

Both actions are **done**, implemented under the current-change policy in
`spec-epic-10-retro-a1-a2-receipt-regressions.md`. The reviewed source candidate is
`b5d73776054437087bee67b3d3bd5b2ed2dc1393`.

| Action | Closure evidence |
| --- | --- |
| A-1 | Exact routine CI collection selects the existing adoption output-hardlink regression. It passes with `EVIDENCE_OUTPUT_FORBIDDEN` and unchanged protected bytes; the retained `tests/tooling/check_adoption_hardlink_mutation.py` proves the unmodified test passes and removing the collision guard makes it fail. The routine hardlink/producer selection passes 12 tests. |
| A-2 | Receipt consumption enforces ID-only uniqueness and observed result/exit agreement, including `BLOCKED/2` for unavailable Git/history. New composed guidance assertions have distinct IDs. All 102 focused generator tests pass, including publication/review/completion, malformed receipts and historical compatibility. The 28 freshly measured adoption fault cases pass and their actual receipts are independently consumed. |

Fresh candidate-stamped fault receipts are retained separately at
`_bmad-output/initiative-conversations/tests/epic-10-retro-a1-a2-faults.xml`,
SHA-256 `91292d3e9135e4bd0f64e7f4cee3c6e3b6d7e86a8227c531b8480f301149802a`.
Both availability cases explicitly retain `BLOCKED/2`. Other scenarios used for
isolated parser validation are fixtures; this is not a new full 10.4 acceptance
publication or a current-head replay of the old boundary.

The exact accepted raw AC-09 envelope contains three repeated guidance IDs that
were flattened into unique IDs by the historical final record. Current producers
now separate those identities. Exact candidate/content pins preserve readability
of that accepted envelope and the old adoption fault receipt; altered inputs do
not inherit compatibility. All four accepted pairs still pass digest/schema
verification, and 139 evidence/binding/contract files remain byte-identical.
The original retrospective verdict, accepted records, story specs, and parent
epic status remain historical facts. Independent review findings were fixed and
rechecked, with no remaining issues or new deferrals. No remote push was made.

## Resumed assessment — 2026-10-18, before A-3/A-4 remediation

Jerome requested Epic 10 again after the follow-up closures and integration
changes. This assessment resumes the existing report. Earlier observations above
remain dated evidence; they are not fresh measurements of the integrated tree.

### Evidence inventory

- Inspected source revision: `12e532fbcafbfd2ecfaa48f871a76769168a0d4b`, on
  `main`, with a clean working tree before this report update.
- `detect-epic --epic 10` reports four stories, all `done`, no pending stories,
  and retrospective `done`. A-1 and A-2 are already `done` in the tracker;
  the parent epic remains `in-progress`.
- Extended epic range: `7deb0e1^..12e532f`. The deterministic Git pre-pass
  reports 188 non-merge commits, 173 changed paths, and no merges. The fresh
  review scope is `2b3b9c3..12e532f`: six commits, 30 paths, 1,360 additions
  and 97 deletions. This includes follow-up evidence code, documentation,
  tracking, and seven gitlink movements; gitlink contents are outside this
  code review.
- New evidence includes commits `b5d7377`, `1fe47c3`, and `61e0a3e`, the
  A-1/A-2 follow-up spec and retained JUnit, and the Story 10.4 review-loop
  requirements and integration changes. The original report supplies the
  completed analysis of the original delivery range. No new session
  transcripts were supplied; process conclusions remain limited to committed
  specifications, review logs and history.
- All four accepted record pairs still pass digest and closed-schema checks.
  The retained follow-up receipt still has SHA-256
  `91292d3e9135e4bd0f64e7f4cee3c6e3b6d7e86a8227c531b8480f301149802a`,
  28 cases stamped with `b5d73776054437087bee67b3d3bd5b2ed2dc1393`, and
  `BLOCKED/2` for both availability faults. These are historical byte and
  structure checks, not new acceptance publication.

### Reconciled findings

| ID | Finding and source | Instance disposition / prevention |
| --- | --- | --- |
| F-6 | The retained mutation checker removes only `and not collision` (`tests/tooling/check_adoption_hardlink_mutation.py:23`). The integrated writer also rejects multiply linked outputs through `st_nlink == 1` (`_bmad/scripts/evidence_boundary_adoption.py:491`). The exact checker command now passes both pytest invocations, then exits 1 with `Expected a failing mutation, got 0`. Its source-preservation regression still passes; no source overwrite was demonstrated. | **Fix now**, proposed A-3. Update the isolated mutant to exercise the complete hardlink protection and keep baseline-pass/mutant-fail checks. Repeat the mutation proof after guard composition changes. |
| F-7 | Story 10.4 explicitly requires seven faults against the actual frozen authority document (`10.4 spec:97`). The integrated `test_complete_fault_matrix_chain` instead builds a three-row `chain.md` and calls `chains` (`tests/tooling/test_evidence_boundary_adoption.py:162-174`). That route calls `ChainTable`; the new `authorityChains` route calls the separate `AuthorityChain` implementation (`tests/Hexalith.Conversations.TestSupport.Runner/Program.cs:229-252`). The sole real-document regression checks positive input and trailing bytes (`tests/tooling/test_evidence_boundary_adoption.py:579-591`). The required real-document mutations exist at branch source `c48ff6493a15bc6843dfaf7a9c722028b56d6676` but are absent at integrated `12e532f`. Thus the branch verification claims (`10.4 spec:149`, `docs/runbooks/evidence-boundary-validation.md:144`) do not demonstrate current integrated fault coverage. | **Fix now**, proposed A-4; this is an unmet declared verification requirement. Restore actual-document fault coverage through the real `authorityChains` route, including exact blockers, evaluated ledgers and byte restoration. Validate the resulting integration tree rather than inferring its proof from branch results or matching case names. |

The parent independently reopened both implementations, executed the failing
mutation command, and compared the branch and integrated Git blobs. Searches for
`AuthorityChain`, `FrozenAuthorityChain` and all seven `CHAIN_*` names found no
additional owned-repository test covering the required mutations. The native
`AdoptionSeamTests` also exercise the separate synthetic `ChainTable` seam.
All seven retained chain receipts have before-hash
`6ba0fcfcdb61d2ae0b90e58a373d24bae763942781e70e92fd1fdae70da18784`,
the synthetic fixture's hash, in both original AC-06 and the A-1/A-2 receipt.

The independent review lenses overlap on F-6; adversarial review and the edge
claims check also identify F-7. A two-space extra BEGIN comment passes the
isolated authority helper while a canonical extra BEGIN fails. This observation
is not promoted to another defect or used in the verdict: marker whitespace
grammar is not explicit, and the full adoption path independently pins authority
bytes. No end-to-end acceptance bypass was established.

### Aggregate reconciliation

The helper and runner remain non-packable/non-publishable, with no production
reference in the helper and only TestSupport referenced by the runner. The new
orchestration API shares bounded process capture; ordinary Git retains its
30-second maximum. Changed C# helper and runner files retain CRLF. No new
production layer dependency was found in these declarations; package evaluation
and product runtime were not re-exercised for this documentation task.

The generator grows from 9,822 lines / 204 top-level definitions at `2b3b9c3`
to 9,900 / 205 at `12e532f`; its tests grow from 12,156 to 12,538 lines.
The adoption module grows from 412 to 504 lines. These measured maintenance
costs continue under existing Epic 7 actions 36–37 (F-4), without a duplicate
size-only defect. Duplication inspection is limited to changed helper, verifier,
and receipt seams; no repository-wide clone scan was run.

The branch publication `b2db48690f5d94b67f746b59f36dc519e80e8ae0` names source
`c48ff6493a15bc6843dfaf7a9c722028b56d6676`; the installed accepted pair still
names `7e5a4b765a4437f361fac7e7bb4f13e5b7cf3ec8`. Git confirms the accepted
pairs and `artifacts/v9/10.{1,2,3,4}/` have no changes across the resumed range.
Neither branch measurements nor retained main receipts are relabelled as fresh
proof of the integrated source. The current policy does not require reviving a
retired authority gate merely because later work changes its historical scope.

### Previous-retro follow-through on resumption

The earlier per-item selector table remains the follow-through record. Every
earlier-epic item still open or in progress was rechecked against the resumed
path inventory and current tracker; no additional complete closure evidence
was found in those paths. No prior-item status transition is proposed or
written. In particular, Epic 9 item 40 remains open: CI still excludes
`ConformanceOracleTieringValidationTest` (`.github/workflows/ci.yml:247-269`)
and this integration adds no routine approved-assertion continuity gate.
Epic 7 items 36–37 retain the protocol-cost and independent-negative-review
follow-through. A-1/A-2 remain `done`; F-6 concerns a subsequent integration
regression in A-1's mutation harness, with a separate action.

### New proposed actions

| ID | Proposed action and completion check | Owner | Source |
| --- | --- | --- | --- |
| A-3 (`epic-10-retro-item-43-repair-hardlink-mutation-proof`) | Repair the isolated hardlink mutant for the integrated writer's collision and link-count protections. The unchanged regression must pass first, the intended mutant must make it fail, and the checker must exit zero only for that sequence. Preserve rejection-code and source-byte assertions. | Quality / CI owner | F-6 |
| A-4 (`epic-10-retro-item-44-restore-authority-chain-fault-proof`) | Restore the seven required actual frozen-authority-chain mutations through `authorityChains` in the integrated CI selection. Require exact blocker codes, evaluated ledgers and byte-identical restoration, and make a disabled authority guard fail those tests. Reconcile branch-only proof claims with measured integrated results before claiming current Story 10.4 acceptance. Preserve accepted historical records; any new publication needs its own approved scope. | Evidence tooling owner | F-7; Story 10.4 review-loop requirement at line 97 |

These are proposals for the development workflow; this retrospective applies
neither remediation nor a specification change. Team discussion was not
requested. The current machine verdict is `rejected` because F-7 leaves an
explicit declared verification requirement unmet. F-6 is an additional open
maintenance issue. Expected failure of an old frozen boundary on later source
or gitlink changes is recorded separately and is not the reason for rejection.

### Fresh behavior verification

The changed runtime is evidence tooling. The actual verifier CLI, native helper
assembly, output writer regression and receipt/lifecycle parser are exercised
here; no product AppHost or broad product-conformance result is claimed.

| Check | Observed result at the resumed source |
| --- | --- |
| Helper Debug build | Zero warnings and errors. |
| Direct native helper execution | 44 passed, zero failed/errors/skipped/not-run. This includes owning-root reads, deterministic mutable-HEAD handling and the separate orchestration budget. |
| Exact routine CI collection | `-k 'adoption_output_hardlink or test_fault_receipt_'` selects 12 cases from the current CI lane, including the hardlink regression. |
| Focused routine CI execution | 61 passed, 1,884 deselected, zero failures/errors/skips: current importer, ownership/alias protections, receipt producer, real-document positive/trailing-boundary case, fault matrix and promotion spans. Passing synthetic chain tests do not resolve F-7. |
| Focused generator/parser/lifecycle execution | 152 passed, 1,165 deselected, zero failures/errors/skips. Real Git publication and insertion pass; altered inserted bytes, installed receipts, independent snapshot declarations and malformed committed XML are rejected. |
| Hardlink mutation command | Exit 1: baseline and mutant each pass one case; then `RuntimeError: Expected a failing mutation, got 0` (F-6). |
| Current scoped CLI | Exit 1, `FAIL`, 534 ledger rows, blockers `AUTHORITY_BINDING_INVALID`, `CHANGED_PATH_SET_MISMATCH`, `EVIDENCE_BOUNDARY_GITLINK`. These later source and gitlink changes are outside the old frozen scope; no historical result is converted to a pass. |
| Current insertion verification | Exit 1, `FAIL`, `RECORD_CONTENT_DRIFT`. No accepted pair is regenerated. |
| Unavailable candidate CLI | Candidate `ffffffffffffffffffffffffffffffffffffffff`: exit 2, `BLOCKED`, `REVISION_INVALID`, eight ledger rows. |
| Original pairs and follow-up receipt | Four pairs pass digest/schema checks; the 28-case follow-up receipt retains its original digest, source stamp, and both availability `BLOCKED/2` observations. |

All three completed focused runs pass. They do not substitute for the seven
missing actual-chain fault cases, and do not make the separate failing mutation
checker pass. No broad product or full-current-CI result is claimed.

Exact fresh commands (logs and XML under
`/tmp/epic-10-retro-resume-ad8jx6td/`, session-only artifacts):

```bash
dotnet build tests/Hexalith.Conversations.TestSupport.Tests/Hexalith.Conversations.TestSupport.Tests.csproj --configuration Debug --no-restore -m:1
dotnet tests/Hexalith.Conversations.TestSupport.Tests/bin/Debug/net10.0/Hexalith.Conversations.TestSupport.Tests.dll -automated sync -failSkips -xml /tmp/epic-10-retro-resume-ad8jx6td/helper.xml
python3 -m pytest --collect-only -q -p no:cacheprovider _bmad/scripts/tests tests/tooling/test_evidence_boundary_current.py --ignore=_bmad/scripts/tests/test_verify_epic_6_completion_supersession.py -k 'adoption_output_hardlink or test_fault_receipt_'
python3 -m pytest -q -ra -p no:cacheprovider _bmad/scripts/tests tests/tooling/test_evidence_boundary_current.py --ignore=_bmad/scripts/tests/test_verify_epic_6_completion_supersession.py -k 'adoption_output_ or test_fault_receipt_ or frozen_authority_chain or runbook_acceptance_sequence or complete_fault_matrix or evidence_gate_span_coupling' -o junit_family=xunit1 --junitxml=/tmp/epic-10-retro-resume-ad8jx6td/ci-focused.xml
python3 -m pytest -q -ra -p no:cacheprovider _bmad/scripts/tests/test_generate_story_record.py -k 'story104 or story103_schema_keeps_accepted' -o junit_family=xunit1 --junitxml=/tmp/epic-10-retro-resume-ad8jx6td/generator.xml
python3 tests/tooling/check_adoption_hardlink_mutation.py
python3 _bmad/scripts/verify_evidence_boundary.py --repository . --authority-bundle _bmad-output/initiative-conversations/v9-authority-bundle-v1.json --current-binding _bmad-output/initiative-conversations/story-10.4-current-binding-v1.json --baseline 1915a47123737859e3ac31872fa787fa8c0bd1e3 --candidate 12e532fbcafbfd2ecfaa48f871a76769168a0d4b --verify-workflows --format json
python3 _bmad/scripts/generate_story_record.py --repository . --contract _bmad-output/initiative-conversations/story-10.4-current-contract-v1.json --verify-inserted-record _bmad-output/initiative-conversations/tickets/epic-unified-evidence-boundary/tickets/story-migrate-frozen-readers-repair-gate-spans-publish-the-runbook-and-prove-fault-injection-plan.md
python3 _bmad/scripts/verify_evidence_boundary.py --repository . --authority-bundle _bmad-output/initiative-conversations/v9-authority-bundle-v1.json --current-binding _bmad-output/initiative-conversations/story-10.4-current-binding-v1.json --baseline 1915a47123737859e3ac31872fa787fa8c0bd1e3 --candidate ffffffffffffffffffffffffffffffffffffffff --verify-workflows --format json
```

An initial broader rerun used a six-file Python selection spanning prior-story
tests and both imported and direct adoption cases, then was interrupted
intentionally to restrict repetition to the changed follow-up paths. It exited
2 after 113 passing tests, 1,055 deselected; it is incomplete,
not a passing broad gate. The completed focused checks above and the final
parser result below are the validation claimed by this resumed assessment.

### Finalization

The report is complete with current machine verdict `rejected`, two new
proposed actions and no human override. The bundled tracker updater returned
`ok: true`, retrospective `done → done`, `action_items_added: 2`,
`action_items_updated: 0`, `last_updated: 10-18-2026 13:44`, and echoed verdict
`rejected`. A-3/A-4 are open and reference this report. All earlier action
statuses, all story statuses and the parent epic status are preserved.

As in the original run, the updater's in-memory YAML emitter width was set to
4,096 to preserve long-key formatting; its comment-preserving update, validation
and rollback logic were unchanged. No tracker YAML or skill source was
hand-edited. Semantic comparison against the inspected revision confirms only
the timestamp and two appended actions changed. Report frontmatter and current
verdict agree, fresh XML counts match the reported results, accepted evidence
is unchanged, and final whitespace checks pass. The retrospective report and
sprint tracker are the only changed repository files.

## A-3/A-4 integrated reassessment — 2026-10-18

### Evidence inventory

Jerome requested remediation of A-3/A-4, current CI diagnosis, completed-action
updates and a retrospective rerun before Epic 11. This resumes the existing
analysis; the earlier checkpoint and rejected integration assessments remain
dated evidence. The new review scope is the working-tree follow-up described in
`spec-epic-10-retro-a3-a4-integrated-fault-proof.md`, based on
`e233a7140cd73a69459b09144efb3361ed8d836b`. It is not a new source-bound Story
10.4 acceptance publication. Historical boundary and insertion failures recorded
above retain their original meaning.

The script-backed `detect-epic --epic 10` check again finds four stories and no
pending story keys. A-1/A-2 are already done; A-3/A-4 were open at entry. The
parent epic remains in progress and Epic 11 remains backlog. The deterministic
Git inventory for `7deb0e1^..e233a7140cd73a69459b09144efb3361ed8d836b` contains
189 non-merge commits, 173 changed paths and no merges. Original story/epic
reconciliation and previous-retro follow-through remain in the earlier report;
this rerun checks the follow-up delta and its interactions. No additional story
session transcripts were found, so no new session-process inference is made.

Latest inspected CI is
[run 39125796786](https://github.com/Hexalith/Hexalith.Conversations/actions/runs/39125796786)
at the base revision. Windows has one generated-output alias failure; release
tooling has two pytest import errors; conformance has 326 portable passes and
90 internal passes with five historical adoption-replay failures. These repeat
the previous run. Product build/tests and Admin Web pass. Fresh working-tree
measurements are recorded separately under `TestResults/epic-10-retro-a3-a4/`;
they do not describe a remote CI run of uncommitted changes.

### Reconciled findings and aggregate checks

| Finding | Measured disposition and prevention |
| --- | --- |
| F-6 / A-3 | **Resolved.** The checker disables both `collision` and `st_nlink` protections in memory, first requires the ordinary regression to pass, then requires its exact rejection assertion to fail. Exact code and source-byte assertions remain in the baseline regression. Missing collection, fixture/teardown failures, unrelated assertions, `BLOCKED` and unrelated blockers cannot count as a killed mutant. |
| F-7 / A-4 | **Resolved.** All seven cases mutate a disposable copy of the actual authority document and call `authorityChains`, reaching the compiled `AuthorityChain` and independently pinned V2–V12/V14 identities. The tests assert exact blockers, evaluated marker/table rows and byte-identical restoration. Disabling that compiled method in temporary sources makes all seven named rejection assertions fail. Branch-only claims are no longer used as integrated proof. |
| Windows CI | **Source fix verified by inspection and Linux helper coverage.** Windows segment aliases now trim trailing dots/spaces before forbidden-output comparison. The original Windows assertions remain in its CI lane. A new Windows-host CI run is still needed to observe this fix there. |
| Release-tooling CI | **Resolved locally.** The job now installs the existing locked Python environment and runs unchanged `npm test` within it. All 52 stdlib tests pass; pytest function cases remain owned by the repository job. |
| Conformance CI | **Resolved locally under current policy.** Only the five native adoption ACs that replay the full frozen publication/gitlink boundary are excluded from routine conformance. Their source and explicit historical commands remain intact. Live helper, reader, guidance, fault and wrapper coverage remain in the Python lane; both current native tiers pass. |

The independent aggregate inspection found no product source, package,
project-reference or gitlink changes. TestSupport and Runner remain nonpackable
and nonpublishable. Both mutation commands reuse one outcome-accounting helper;
the authority checker imports it without a reverse dependency. Existing native
synthetic `ChainTable` tests remain separate. The large generator is unchanged;
its earlier maintenance findings continue under Epic 7 items 36–37.

The build's blind review and retrospective's adversarial, edge-case and
verification-gap lenses were run independently. Review caught generic assertion
failures qualifying as proof, then unrelated verifier states qualifying through
a named assertion; both were fixed and rechecked. Four negative cases now reject
unrelated chain/hardlink outcomes. A draft integration smoke test was replaced
with a focused wrapper dispatch/merge regression to avoid restoring a historical
boundary replay to routine validation. The new fault-regression runbook records
both required mutation commands and the historical/current conformance split.
The final edge and verification lenses are clean; the adversarial reviewer
confirmed both concrete findings resolved. No new deferral was introduced.

### Fresh behavior verification

These results exercise the real CLI writer, compiled helper transport and
compiled authority guard. The mutation sources exist only in temporary copies;
workspace authority bytes and accepted receipts are never mutated. XML receipts
are operational working-tree results. Their existing HEAD stamps identify the
base revision, while `source-snapshot.json` explicitly identifies the measured
dirty-tree source bytes. No immutable source-candidate publication is claimed.

| Check | Final result |
| --- | --- |
| TestSupport Debug build and direct native execution | Zero warnings/errors; 44 passed, zero failed/skipped/not-run. |
| Exact routine Python CI selection, Python 3.11 locked environment | 66 passed, 1,884 deselected, zero failures/errors/skips. Includes 28 adoption faults, seven real chain cases, wrapper dispatch/merge, output protections, receipt semantics and promotion spans. |
| Focused receipt/parser/historical-readability selection | 99 passed, 1,218 deselected, zero failures/errors/skips in the locked environment. |
| Hardlink mutation command | Exit 0: baseline 1/1; disabling both protections fails the named rejection assertion. |
| Compiled authority mutation command | Exit 0: baseline 7/7; disabled guard causes exactly seven named rejection assertions to fail. |
| Current native conformance | 326/326 portable and 90/90 internal; zero failures/errors/skips. Debug project builds pass; existing dependency outputs were reused with `--no-restore -m:1 -p:BuildProjectReferences=false`. The CI class/method exclusions were read directly from the final workflow. |
| Locked release-tooling command | `uv run --frozen --no-sync npm test`: 52 tests passed. |
| Independent receipt audit | Exactly 28 adoption faults. All seven chain cases have actual-document hash `7098e7355522f503e136dc8c5e84ce5c873cb5bad08b92aa54495811c54853b6`, equal before/after bytes and seven or eight ledger rows. Both availability faults retain `BLOCKED/2`; all other faults retain `FAIL/1`. |
| Historical preservation | All four accepted record pairs pass digest/schema verification. Forty-nine evidence, contract, original spec, authority, schema and guidance files remain byte-identical to the base. The A-1/A-2 receipt retains SHA-256 `91292d3e9135e4bd0f64e7f4cee3c6e3b6d7e86a8227c531b8480f301149802a`. |

The exact chain blocker sets are singleton `EVIDENCE_CHAIN_TABLE_INVALID` for
`CHAIN_CHANGED`, `CHAIN_MISSING`, `CHAIN_REORDERED`, `CHAIN_DUPLICATE_ROW`, and
singleton `EVIDENCE_CHAIN_MARKER_INVALID` for `CHAIN_NESTED`, `CHAIN_DUPLICATE`,
`CHAIN_UNTERMINATED`. Each fault receipt independently records the original
result/exit and restored digest.

An initial broader generator selection was stopped deliberately while rederiving
historical publication/lifecycle fixtures: exit 2 after 21 passes and 1,165
deselections. That run is incomplete. The completed 99-case focused run above
is the parser validation claimed here. System-Python runs also passed before
the final locked-environment runs; they are separate logs.

Reproduction commands and expectations are in
`docs/runbooks/epic-10-fault-regressions.md`. Exact argument arrays, output digests,
raw native XML/TRX, pytest XML and both mutation logs are under
`TestResults/epic-10-retro-a3-a4/`, with final Python runs under `locked/`.
The six source paths in `source-snapshot.json` are the workflow, new runbook,
`EvidenceManifest.cs`, both mutation checkers and adoption test module. Their
canonical sorted JSON path/SHA-256 list has digest
`2fa3a51410ef5274c0efffec1cf3204d5cdb67527540aa14fac0e6d46cda9f8d`.
The independently audited counts, authority hash and source digest are retained
in `final-audit.json`. These operational files are separate from accepted evidence.

### Previous-retro follow-through and actions

The earlier exact-selector follow-through table remains the prior-epic record.
Rechecking this delta supplies no new closure evidence for other outstanding
items. Epic 9 item 40 and Epic 7 items 36–37 remain open; the parent epic status
is unchanged. A-1/A-2 remain done. A-3 and A-4 now satisfy their stated completion
checks and are the only action-status transitions requested in this rerun.

### Acceptance verdict

**Current verdict: `accepted-with-open-items`. Criteria: declared.** All four
stories are done, the compatible accepted checkpoint evidence remains valid,
and the missing integrated chain proof and stale hardlink proof are repaired
and measured. F-6/F-7 no longer justify rejection. Earlier named maintenance
deferrals remain tracked; no human override was used.

Historical current-head boundary/insertion failures above are preserved. This
routine follow-up has no dotted story contract and does not require a new
historical evidence publication: those completion/boundary gates are
`not-applicable` to this change. No old `FAIL` or `BLOCKED` is converted to `PASS`.
The base CI run still describes the old source: repository tooling was pending
at the final inspection, while product build/tests, Admin Web and Aspire passed.
A fresh Windows CI observation and remote CI for these uncommitted edits remain
unavailable. No Epic 11 work, release authorization or parent-epic transition is
performed by this verdict.

### Finalization

The bundled status updater returned `ok: true`, retrospective `done → done`,
`action_items_added: 0`, `action_items_updated: 2`, `last_updated: 10-18-2026
14:32`, and verdict `accepted-with-open-items`. The invocation explicitly
authorized marking completed actions; only A-3/A-4 changed to done. Semantic
comparison confirms all other action, story and epic statuses are preserved.
As in the previous run, the updater's in-memory YAML width was set to 4,096;
its validation, atomic write and rollback logic were unchanged. No tracker YAML
or skill source was hand-edited.

Final XML counters, source hashes, historical bytes, frontmatter/verdict,
action selectors and whitespace checks pass. There are no new action items or
unresolved review findings. Original acceptance artifacts and story specs remain
unchanged. Work remains uncommitted, with no push or Epic 11 implementation.
