---
epic: epic-portable-conformance-oracle
date: 2026-10-10
verdict: accepted-with-open-items
criteria: declared
headless: false
phase: complete
title: 'Epic 9 Retrospective: Portable Conformance Oracle'
---

# Epic 9 Retrospective: Portable Conformance Oracle

## Epic summary

Epic 9 was explicitly selected. The script-backed completeness check reports `story_count: 2`, both stories `done`, `pending_stories: []`, and retrospective status `optional`. The review range is `602f6f52f283f72213826e44f6cd87de05d0d948..5cf5735`, from Story 9.1's recorded pre-change baseline through the last Story 9.2 follow-up before this retrospective. Its 68 commits and 180 changed paths include concurrent work outside Epic 9; findings identify relevant paths and commits rather than attribute all range churn to the epic. The `git_evidence.py` pre-pass attributes 12 commit subjects to 9.1, 20 to 9.2, and 36 to neither. There are no merges or unmeasured binary revisions. The retrospective verdict is pending analysis.

The declared goal and criteria are in `_bmad-output/initiative-conversations/archive-v6/epic-9-context.md`, both `spec-9-*.md` files, `_bmad-output/planning-artifacts/v9/story-contracts/9.{1,2}.json`, and the canonical backlog at `_bmad-output/planning-artifacts/prds/prd-Conversations-2026-06-02/epics.md:2643-2751`. The architecture at `_bmad-output/initiative-conversations/architecture-conversations/architecture-conversations.md` supplies layering context. The Story 9.1 disposition and final record, Story 9.2 v7 migration approval and final record, test/CI changes, sprint status, and Epic 8 retrospective are present. Retained Story 9.1 pre-split capture and Story 9.2 tier TRX/binaries exist under `artifacts/v9/`; the latter four files match the final record's SHA-256 values. October 6-10 Codex session logs exist; this retrospective limits process conclusions to the story review logs and commit history rather than reading every tool event. No product-runtime session replay is claimed.

The range crosses unrelated Agents, release, dependency, and submodule work. The diff-scope review uses the 11,976-line executable-code diff for the conformance generators/verifiers, their tests, the two conformance projects, solution, and CI. It does not judge unrelated runtime changes. Root submodule interiors are outside the aggregate diff. Phase 3 team discussion was not requested.

## Findings

| ID / view | Sourced finding and consequence | Disposition / prevention |
| --- | --- | --- |
| F-1 / cross-story verification gap | Routine CI builds and runs both tiers but excludes both `ConformanceOracleTieringValidationTest` classes and no longer invokes the combined tier verifier or fault fixtures. A concrete example is deleting `CoreFixtureContentSafetyTest.cs` from the portable project's linked `Compile` list: the internal project already removes that file, so its assertions would disappear from both binaries while the remaining tests could pass. The retained portable control checks only resolved dependencies. Sources: `.github/workflows/ci.yml:189-214`, `tests/Hexalith.Conversations.Conformance.Portable.Tests/Hexalith.Conversations.Conformance.Portable.Tests.csproj:37`, `tests/Hexalith.Conversations.Conformance.Tests/Hexalith.Conversations.Conformance.Tests.csproj:37`, `PortableCompileSurfaceValidationTest.cs:13-16`, `Story92/ConformanceOracleTieringValidationTest.cs:13-16`, and removal commit `5cf5735`. | **Fix now**, Quality / CI owner: A-1. The retirement was intentional and owner-approved in `5cf5735`; preserve the ability to add new tests while checking that approved frozen identities still compile and execute in exactly one tier. |
| F-2 / current verifier integration | The existing current-tree structure command cannot serve as A-1 unchanged. At this HEAD, `uv run --no-cache python3 _bmad/scripts/verify_conformance_tiering.py --repository . --current-tree --structure-only` exits 1 with `TIER_NOT_DECLARED: CI must invoke each exact tier once: internal`; `declarations()` still expects the internal command without the newly added exclusion and later expects the removed verifier/fault steps. Sources: `_bmad/scripts/verify_conformance_tiering.py:378-417`, `.github/workflows/ci.yml:211-214`, commit `5cf5735`; command result in this run. | **Fix now**, same A-1: make the current verifier understand the approved current CI form or give the inventory check a separate current mode. Keep the accepted-candidate declaration check reproducible. |
| F-3 / historical evidence boundary | The accepted Story 9.2 JSON/Markdown pair remains valid, but current-head `--verify-inserted-record` exits 1 with `CANDIDATE_NOT_FINAL`, naming the CI, deferred ledger, and verifier/test changes after candidate `af51d8f`. The follow-up commit explicitly retained the accepted record and retired live freeze checks; it did not claim a fresh candidate record. Sources: `docs/release-evidence/story-9.2-final-record-v2.json` (`candidate.commit`), `5cf5735`, `docs/runbooks/current-change-validation.md:31-35`, and the command diagnostic in this run. | **Accept as a documented historical boundary.** Consumers must bind the accepted candidate and separately inspect later changes. A current-head final-record replay is not evidenced by the accepted pair. |
| F-4 / historical verification edge | The retained execution verifier permits distinct frozen theory result names to reuse one TRX definition `testId`, so it cannot independently prove per-case definition association. This was reproduced by the adversarial lens with a read-only synthetic call and was already logged before this retrospective. Sources: `_bmad/scripts/verify_conformance_tiering.py:841-855`, `_bmad-output/implementation-artifacts/deferred-work.md:523-524`. | **Defer**, Quality owner, to the existing ledger item; bind an independently verifiable case identity when the historical verifier is next revised. This is an evidence-strength limit, not a demonstrated loss of an accepted test case. |
| F-5 / aggregate size and process | The shared final-record generator grew from 7,369 to 8,271 lines and from 146 to 165 top-level definitions across the range; the new tiering generator and verifier are 2,707 and 1,201 lines. Seven mainline commits retract a Story 9.1 or 9.2 record after publication (`4f5f79c`, `62b0ec6`, `9c6ff6d`, `c3c7502`, `8700f92`, `84291f8`, `2b6cc2b`). The accepted review process found and repaired several real defects, but the repeated publication cycles show a costly evidence protocol. Sources: both endpoint file measurements, `_bmad/scripts/generate_story_record.py:6728,6951`, the cited commits, and the story specs' Review Triage Logs. | **Defer** maintenance to the earlier Epic 7 protocol/review items 36-37; avoid a duplicate action here. No size-only correctness defect is claimed. |

The architecture view found a deliberate test-tooling split: the portable project declares Contracts, Client, and Testing references, while the internal project retains Server (`tests/Hexalith.Conversations.Conformance.Portable.Tests/*.csproj:7-12`; `tests/Hexalith.Conversations.Conformance.Tests/*.csproj:8-12`). Both projects are in the solution and CI. None of the 32 subject-attributed Story 9.1/9.2 commits changed a `src/` path; the full range's product-source changes belong to intervening work and were excluded from the epic code review. The verifier imports the Story 9.1 source model and the record generator imports the Story 9.2 verifier (`verify_conformance_tiering.py:37`; `generate_story_record.py:6951`), so this inspection found no competing assertion classifier. This is a scoped inspection of Epic 9 code, not a repository-wide clone search.

The three `bmad-review` code lenses checked the staged Epic 9 executable diff. Edge-case review found no additional unhandled current case. Adversarial review confirmed F-1 and F-4; verification-gap review independently found F-1. The local portable-surface probe also fails on this machine's mixed Release restore assets, but the evaluated SDK-added project references are packable transitive dependencies; this run did not show the clean CI restore failing, so it is recorded as a verification limit below rather than a product defect. The accepted 9.2 final record binds 14 reviewed successor rows and reports equal before/after strength-inventory digests; no new spec-to-implementation assertion drift was established.

## Behavior verification

The changed behavior is conformance governance tooling, so this run exercised its read-only commands and inspected retained executable evidence. The product AppHost was not run; subject-attributed Epic 9 commits changed no product `src/` file, and the unrelated runtime paths in the broad range were outside this retrospective.

| Check | Observed result |
| --- | --- |
| Accepted record pairs | Direct `v2_verify_pair` call returned no blockers for both pairs. The records report `9/9/0/0/0/0` for 9.1 and `10/10/0/0/0/0` for 9.2; candidate commits are `5e83c6d` and `af51d8f`. |
| Story 9.2 retained execution | Portable assembly and TRX and internal assembly and TRX each match the final record's SHA-256. The record reports portable 326/326, internal 92/92, 415 retained cases before and after, three controls, and zero failed/skipped/not-run. This checks retained bytes and recorded facts; it is not a fresh tier build or full current run. |
| Story 9.1 freeze `--verify` at current HEAD | Exit 1, `CONFORMANCE_ASSERTION_UNKNOWN` for the later Story 9.2 `BothTiersShouldBeDeclaredEverywhere` control. The freeze command is historical after the split; no current Story 9.1 pass is claimed. |
| Story 9.2 `--current-tree --structure-only` | Exit 1, `TIER_NOT_DECLARED` at the current CI command shape (F-2). |
| Story 9.2 `--current-tree --surface-only` | Exit 1, `PORTABLE_TIER_NONPORTABLE_REFERENCE` in this local restored asset graph. `ResolveReferences` exposes SDK-added source-project references to Commons and EventStore that the Release project graph does not reach. Clean CI restore behavior was not reproduced. |
| Current-head `--verify-inserted-record` for 9.2 | Exit 1, `CANDIDATE_NOT_FINAL` because `5cf5735` changed non-lifecycle inputs after the accepted candidate (F-3). |
| Focused hermetic surface regressions | `uv run --frozen --no-sync python3 -m pytest -q _bmad/scripts/tests/test_generate_story_record.py -k 'story92_portable_surface_guards_python_only or story92_portable_surface_accepts_source_reference_closure' -p no:cacheprovider` passed 15 tests in the adversarial review. |

No fresh full two-tier execution was claimed. The current local asset state blocks the live surface check, and the accepted record is intentionally historical after `5cf5735`.

## Previous-retro follow-through

The Epic 8 retrospective exists. All earlier-epic entries still not `done` in `_bmad-output/implementation-artifacts/sprint-status.yaml:138-339` were checked below. None has complete new closure evidence in Epic 9, so this run proposes no prior-item status transition and passes no `--set-action-status` flag. `epic-8-retro-item-38-client-public-surface-snapshot` was already `done` and needs no transition.

| Exact selector in sprint status | Evidence and conclusion | Proposed transition |
| --- | --- | --- |
| Epic `4` + action `Add a mechanical final-record check for Epic 5 story completion that verifies test counts, file lists, changed docs/evidence, and public-contract-shape diff state from the final working tree.` | The Epic 9 diff supplies no Epic 5 corrective closure. Prior retro `epic-8-retro-2026-10-06.md:90` records the same gap. | None; retain `in-progress`. |
| Epic `5` + action `Promote the Story 5.3 evidence-boundary validation pattern into reusable dev/review guidance.` | Epic 10.4, named as the intended closure in the prior retro (`epic-8-retro-2026-10-06.md:92`), remains backlog in sprint status. | None; retain `open`. |
| Epic `5` + action `Keep release-facing documentation aligned with Epic 5 attestation state without claiming approval.` | This remains a continuing documentation obligation (`epic-8-retro-2026-10-06.md:93`); no finite closure was found in the Epic 9 paths. | None; retain `open`. |
| `epic-6-retro-item-27-create-approved-successor-work-for-a-dur` | Story 16.1 is still backlog in sprint status; its final record was not in this epic's evidence. | None; retain `open`. |
| `epic-6-retro-item-28-create-approved-successor-work-for-deter` | Story 16.2 is still backlog in sprint status; no replay/timestamp closure was found in the Epic 9 diff. | None; retain `open`. |
| `epic-6-retro-item-29-add-explicit-preflight-diagnostics-for-a` | Story 16.3 is still backlog in sprint status; no AppHost preflight closure was found in the Epic 9 diff. | None; retain `open`. |
| `epic-7-retro-item-33-make-historical-mode-flag-post-candidate` | The Story 9.2 retained candidate route is specific to 9.2; no additive 6.2/6.7 historical fixture closure is evidenced. See the action text at `sprint-status.yaml:292-297`. | None; retain `open`. |
| `epic-7-retro-item-34-reconcile-gate-documentation-and-routes` | The current-change runbook remains present, but this range does not close the prior retro's outstanding route/sprint-header list (`epic-8-retro-2026-10-06.md:98`). | None; retain `open`. |
| `epic-7-retro-item-35-reconcile-epic-7-planning-authority-and` | `epic-9-context.md:21-27` still carries historical authority language; no complete authority reconciliation was identified. | None; retain `open`. |
| `epic-7-retro-item-36-reduce-the-completion-protocol-s-commit` | Seven Epic 9 mainline record retractions show that the commit-cost issue remains (F-5). | None; retain `open`. |
| `epic-7-retro-item-37-keep-an-independent-mutation-style-revie` | Both story specs record independent reviews and mutation/fault checks, but this does not prove a durable general workflow rule; Story 9.2 also required follow-up after completion. | None; retain `open`. |
| `epic-8-retro-item-39-successor-gate-compatibility` | Story 9.2's accepted record and retained TRX resolve part of the build/result questions, while the six-question cross-successor action also covers future 11.2 and route behavior (`epic-8-retro-2026-10-06.md:111-112`). No full closure evidence was found. | None; retain `open`. |

## Action items

These are proposed remediation, not applied fixes.

| ID | Proposed action and completion check | Owner | Source |
| --- | --- | --- | --- |
| A-1 | Add a routine current-tree conformance check that fails when any previously approved assertion is absent from both tiers, assigned twice, or moved without a reviewed disposition, while allowing later approved additions. Repair the current-tree declaration mode to accept the intentionally retired CI form. Demonstrate a missing linked file such as `CoreFixtureContentSafetyTest.cs` fails this check and an unchanged tree passes in a clean Release restore. Preserve the accepted `af51d8f` evidence as historical. | Quality / CI owner | F-1 and F-2; `.github/workflows/ci.yml:189-214`; `_bmad/scripts/verify_conformance_tiering.py:378-417,548-555`. |

F-4 remains in the existing deferred-work ledger. F-5 is covered by Epic 7 items 36-37, and F-3 documents the accepted record's candidate boundary.

## Acceptance verdict

**Verdict: `accepted-with-open-items`. Criteria: declared.** The machine decision is based on the accepted Story 9.1/9.2 candidates and the current source inspection. No human override was supplied.

| Declared criterion | Evidence |
| --- | --- |
| Story 9.1 freezes every assertion with an approved tier and unchanged strength | The generated disposition has 452 frozen rows split 376 portable / 76 internal, plus seven validation additions. Its JSON/Markdown pair and the 9.1 final-record pair verify; the record reports `9/9/0/0/0/0`. Sources: `docs/release-evidence/conformance-oracle-tiering-disposition-v2.json`, `story-9.1-final-record-v2.json`, `spec-9-1-…md:68-83`. |
| Two structural tiers with portable shipped-surface references | The portable project declares only Contracts, Client, and Testing, the internal project retains Server, both are declared in the solution and current CI, and accepted Story 9.2 AC01-05 are recorded PASS. Sources: the two `.csproj` files, `Hexalith.Conversations.slnx`, `.github/workflows/ci.yml:168-214`, `story-9.2-final-record-v2.json`. |
| Complete monotonic execution, FR-20 preservation, and required faults | The retained 9.2 assemblies/results match the record hashes. It reports 326/326 portable and 92/92 internal, the same 415 frozen cases before/after, three live controls, zero failed/skipped/not-run, and `10/10/0/0/0/0`. Sources: `story-9.2-final-record-v2.json` (`conformanceExecution.execution`, `summary`) and retained `artifacts/v9/9.2/{portable,internal}.trx`. |
| Compatible exit and no unfinished stories | Story 9.2 names the Story 9.1 record/disposition digest and both accepted pairs verify. `detect-epic --epic 9` reports `story_count: 2`, `pending_stories: []`; both specs and sprint story rows are `done`. |

F-1/F-2 leave a current CI assurance gap after the owner-approved retirement of frozen acceptance checks. They do not show that an approved assertion was actually lost or that the accepted candidate failed its criteria. F-3 confines the record's claim to its candidate; the later 5cf5735 follow-up is reviewed here and is not silently treated as part of that record. This is why the verdict carries an open item rather than a clean acceptance. Sprint retrospective `done` will mean this review ran; the verdict is in this document.

## Open questions

- Future Epic 10/15 consumers should state whether they require a current-head closure record or can bind the accepted `af51d8f` Story 9.2 record plus separately reviewed follow-ups. The current-head replay command returns `CANDIDATE_NOT_FINAL`.
- A clean CI-style Release restore was not recreated during this retrospective. The local `--surface-only` failure is tied to SDK-added source references in existing assets; it does not establish a CI failure. A-1's completion check includes a clean restore.
- Sprint status still labels `epic-9: in-progress` while both stories are `done`. The bundled retrospective update changes only `epic-9-retrospective`; an epic lifecycle status decision lies outside that script.

## Finalization

The bundled `sprint_status.py update` completed with `ok: true`, `retro_key_found: true`, retrospective `optional → done`, `action_items_added: 1`, `action_items_updated: 0`, `last_updated: 10-10-2026 20:06`, and echoed verdict `accepted-with-open-items`. The appended action points to this document. No previous action status was changed.
