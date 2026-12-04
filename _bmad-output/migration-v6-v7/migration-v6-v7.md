---
type: migration
title: "Migration Plan: BMad Method v6 to v7 (Conversations)"
status: done
created: "2026-12-04"
---

# Migration Plan: BMad Method v6 → v7 (`initiative-conversations`)

## 1. User Answers & Constraints

| Question | Answer | Rationale / Notes |
| --- | --- | --- |
| Source folders | `_bmad-output/planning-artifacts` (277 files), `_bmad-output/implementation-artifacts` (361 files), `_bmad-output/specs/spec-Conversations/` (2 files); none elsewhere | Confirmed defaults (`Yes; none elsewhere`). |
| Repository / workspace (`workspace`) | No — keep `_bmad-output/` inside this repository as-is | Confirmed default. No new workspace or separate store repository created. |
| Active stories (`11-4` in-progress; `8-3`, `9-5`, `12-3` in review) | Migrate now preserving `in-progress` / `in-review` statuses | Confirmed default for continuing v7 setup immediately. |
| Older / dated planning documents | Keep all dated/numbered documents in `initiative-conversations/` | Confirmed default; no documents moved to `archive/`. |
| Standalone `spec-*.md` build records (91 unnumbered + 3 `spec-5-4-ext-conv-ai-1-*`) | Leave as direct build input outside the ticket tree in `_bmad-output/implementation-artifacts/` | Confirmed default; never create an epic for standalone runs. |
| Unstarted story files | Fold into `tickets.toml` entries and archive originals in `archive-v6/` | Confirmed default (none of the 14 `backlog` stories currently have a classic `<N>-<M>` story file). |
| Additional project guardrails (user-supplied) | Stay infrastructure-agnostic with DAPR; keep implementation simple and pragmatic; do not implement features already existing in other Hexalith modules (EventStore, Memories, FrontComposer, etc.); use DAPR documentation website and Microsoft Learn | Recorded in `initiative-conversations.md` under `## Constraints`. |

## 2. Backup

- **Path:** `.v6-v7-migration-backup-20261204-1950/` (with `.gitignore` containing `*`; never committed, moved, or edited)
- **Contents verified:**
  - `_bmad/` (backed up by `migrate_v6.py --clean` prior to removing v6 leftovers)
  - `_bmad-output/` (**735 / 735 files** verified identical count)

## 3. Detected v6 Signals

- `_bmad-output/planning-artifacts/epics.md` and canonical `_bmad-output/planning-artifacts/prds/prd-Conversations-2026-06-02/epics.md`
- `_bmad-output/implementation-artifacts/sprint-status.yaml` (16 epics, 64 tracked stories, 60 action items: 19 `open`/`in-progress`, 41 `done`)
- Dated run folders: `prds/prd-Conversations-2026-06-02/prd.md`, `architecture/architecture-Conversations-2026-08-02/ARCHITECTURE-SPINE.md`, `ux-designs/ux-Conversations-2026-08-18/DESIGN.md`
- 66 numbered story/build-record files (`<N>-<M>-*.md` and `spec-<N>-<M>-*.md`) + 12 epic retrospectives
- `_bmad-output/specs/spec-Conversations/SPEC.md` + `.memlog.md` (no `stories.yaml`)

## 4. Target Layout & File Moves

### 4.1 Initiative & Planning Documents

| Source | Destination | Action |
| --- | --- | --- |
| `_bmad-output/planning-artifacts/` | `_bmad-output/initiative-conversations/` | `git mv` folder whole |
| `.../prds/prd-Conversations-2026-06-02/` | `_bmad-output/initiative-conversations/prd-Conversations-2026-06-02/` | Move up; rename `prd.md` → `prd-Conversations-2026-06-02.md` (add frontmatter `type`/`title`/`created` if missing); remove empty `prds/` |
| `.../architecture/architecture-Conversations-2026-08-02/` | `_bmad-output/initiative-conversations/architecture-Conversations-2026-08-02/` | Move up; rename `ARCHITECTURE-SPINE.md` → `architecture-Conversations-2026-08-02.md`; remove empty `architecture/` |
| `.../ux-designs/ux-Conversations-2026-08-18/` | `_bmad-output/initiative-conversations/ux-Conversations-2026-08-18/` | Move up; add router `ux-Conversations-2026-08-18.md` beside `DESIGN.md` and `EXPERIENCE.md`; remove empty `ux-designs/` |
| `.../architecture.md` | `_bmad-output/initiative-conversations/architecture-conversations/architecture-conversations.md` | Wrap bare-type flat file into folder named with project slug |
| `.../ux-design-specification.md`, `ux-design-directions.html`, `ux-requirement-map.md` | `_bmad-output/initiative-conversations/ux-design-specification/` | Move together into unit folder with `ux-design-specification.md` as main file |
| `.../implementation-readiness.md` | `_bmad-output/initiative-conversations/implementation-readiness-conversations/implementation-readiness-conversations.md` | Wrap bare-type flat file into folder |
| `.../implementation-readiness-report-*.md` (7 files) | `_bmad-output/initiative-conversations/<stem>/<stem>.md` | Wrap each dated report into its stem folder |
| `.../sprint-change-proposal-*.md` (31 files) | `_bmad-output/initiative-conversations/<stem>/<stem>.md` | Wrap each dated proposal into its stem folder |
| `.../epics.md` (root draft + Epic 7 route block) | `_bmad-output/initiative-conversations/archive-v6/epics.md` | Archive unchanged (`git mv`) |
| Unrecognized planning files/folders (`epic-16-*`, `oq-1-evidence/`, `v9/`, `*.json`, `epic-6-current-execution-view-*.md`, `production-operational-envelope-v1.md`, `v20-story-7.1-prepublication-correction-v1.md`) | Stay inside `_bmad-output/initiative-conversations/` unchanged | Carried along with renamed planning folder per rule |
| `_bmad-output/specs/spec-Conversations/` (`SPEC.md`, `.memlog.md`) | Move into `initiative-conversations/spec-Conversations/` (`SPEC.md` → `spec-Conversations.md`), then fold into `initiative-conversations/initiative-conversations.md` + `.memlog.md` via `migrate_v6.py --fold-specs _bmad-output` | Removes `spec-Conversations/` and empty `_bmad-output/specs/` after folding `CAP-1`, constraints, non-goals, assumptions, companions, and `.memlog.md` |
| *(created)* | `_bmad-output/backlog/.gitkeep` | Always created |
| `_bmad-output/archive/` | Stays at `_bmad-output/archive/` | Existing file `conversations-product-contract-2026-05-31.md` untouched |

### 4.2 Epics & Retrospectives (`_bmad-output/initiative-conversations/tickets/`)

| ID | Epic Folder (`tickets/epic-<slug>`) | v6 Status (`sprint-status.yaml`) | v7 `status` | Retrospective | `after` |
| --- | --- | --- | --- | --- | --- |
| 1 | `epic-boilerplate-baseline-and-behavior-preservation-oracle` | `done` | `done` | `epic-1-retro-2026-06-03.md` → `epic-boilerplate-baseline-and-behavior-preservation-oracle-retrospective.md` | `[]` |
| 2 | `epic-consume-existing-technical-module-surface` | `done` | `done` | `epic-2-retro-2026-06-03.md` → `...-retrospective.md` | `[1]` |
| 3 | `epic-promote-adopt-per-capability-pipeline` | `done` | `done` | `epic-3-retro-2026-06-24.md` → `...-retrospective.md` | `[2]` |
| 4 | `epic-thin-authoring-template-and-authoring-cost-proof` | `done` | `done` | `epic-4-retro-2026-06-26.md` → `...-retrospective.md` | `[3]` |
| 5 | `epic-behavior-preservation-attestation-and-sign-off` | `done` | `done` | `epic-5-retro-2026-06-27.md` → `...-retrospective.md` | `[4]` |
| 6 | `epic-prd-alignment-and-preservation-reconciliation` | `done` | `done` | `epic-6-retro-2026-08-03.md` → `...-retrospective.md` | `[5]` |
| 7 | `epic-reliable-mechanical-completion-records` | `in-progress` *(all 4 stories + retro done)* | `in-progress` | `epic-7-retro-2026-10-01.md` → `...-retrospective.md` | `[6]` |
| 8 | `epic-preserved-ux-governance` | `in-progress` | `in-progress` | `epic-8-retro-2026-10-06.md` → `...-retrospective.md` | `[7]` |
| 9 | `epic-portable-conformance-oracle` | `in-progress` | `in-progress` | `epic-9-retro-2026-10-10.md` → `...-retrospective.md` | `[7]` |
| 10 | `epic-unified-evidence-boundary` | `in-progress` *(all 4 stories + retro done)* | `in-progress` | `epic-10-retro-2026-10-18.md` → `...-retrospective.md` | `[7, 9]` |
| 11 | `epic-thin-module-authoring-proof` | `in-progress` | `in-progress` | `epic-11-retro-2026-10-21.md` → `...-retrospective.md` | `[6, 7, 10]` |
| 12 | `epic-universal-performance-restoration` | `in-progress` | `in-progress` | *(optional — none)* | `[6, 16]` |
| 13 | `epic-current-projection-proof-lifecycle` | `backlog` | *(omitted)* | *(optional — none)* | `[7, 9, 16]` |
| 14 | `epic-complete-preservation-manifest` | `backlog` | *(omitted)* | *(optional — none)* | `[8, 9, 10, 13, 16]` |
| 15 | `epic-superseding-release-attestation` | `backlog` | *(omitted)* | *(optional — none)* | `[7, 8, 9, 10, 11, 12, 13, 14, 16]` |
| 16 | `epic-operational-projection-correctness-and-recovery` | `in-progress` | `in-progress` | `epic-16-retro-2026-11-16.md` → `...-retrospective.md` | `[7]` |

### 4.3 Story Entries & Build Records (64 tracked stories)

Every tracked story in `sprint-status.yaml` becomes an `[[entry]]` in its epic's `tickets/tickets.toml` with `v6_key = "<N>-<M>-<slug>"`. No epic story leaf files are written.

| Epic | Stories (64 total) | v7 Status & Plan Mapping | Notes / Discrepancies |
| --- | --- | --- | --- |
| 1 | `1.1`–`1.5` (5) | All `done` → `story-<slug>-plan.md` (`baseline_revision` preserved; `1.2` quoted `"223316"`) | All 5 have baselines |
| 2 | `2.1`–`2.7` (7) | All `done` → `story-<slug>-plan.md` | All 7 have baselines |
| 3 | `3.1`–`3.7` (7) | All `done` → `story-<slug>-plan.md` (`3.3` quoted `"5310494"`) | All 7 have baselines |
| 4 | `4.1`–`4.2` (2) | All `done` → `story-<slug>-plan.md` | Both have baselines |
| 5 | `5.1`–`5.3` (3) | All `done` → `story-<slug>-plan.md` | All 3 have baselines |
| 6 | `6.1`, `6.2`, `6.7` (3) | All `done` → `story-<slug>-plan.md`. For `6.2`, primary plan is `6-2-migrate-conversations-to-platform-owned-hosting.md`; 2 superseded specs (`spec-6-2-*.md`) folded under `## Prior builds` and archived in `archive-v6/` | 4 superseded Epic 6 files (`spec-6-3-*`, `spec-6-4-*`, `6-8-*`, `6-12-*`) archived unchanged in `archive-v6/` |
| 7 | `7.1`–`7.4` (4) | All `done` → `story-<slug>-plan.md`. For `7.1`, primary plan is `spec-7-1-...-3.md` (`done`); 4 earlier records (`spec-7-1-...md`, `...-2.md`, `spec-7-1-schema-checkpoint-authority-publication.md`, `spec-7-1-schemas.md`) folded under `## Prior builds` and archived in `archive-v6/` | All 4 have baselines |
| 8 | `8.1`, `8.2`, `8.3` (3) | `8.1`–`8.2` `done`; `8.3` **`in-review`** (tracker says `review`, file says `done`) | **Missing `baseline_revision` on `8.3`** (disclosed, not inferred) |
| 9 | `9.1`–`9.5` (5) | `9.1`–`9.4` `done`; `9.5` **`in-review`** (tracker says `review`, file says `done`) | All 5 have baselines |
| 10 | `10.1`–`10.4` (4) | All `done` → `story-<slug>-plan.md` | All 4 have baselines |
| 11 | `11.1`–`11.4` (4) | `11.1`–`11.3` `done`; `11.4` **`in-progress`** | All 4 have baselines |
| 12 | `12.1`–`12.4` (4) | `12.1`–`12.2` `done`; `12.3` **`in-review`** (tracker says `review`, file says `done`); `12.4` `backlog` (entry only, no plan) | `12.1`–`12.3` have baselines |
| 13 | `13.1`–`13.3` (3) | All `backlog` (entries only, no plans) | — |
| 14 | `14.1`–`14.3` (3) | All `backlog` (entries only, no plans) | — |
| 15 | `15.1`–`15.2` (2) | All `backlog` (entries only, no plans) | — |
| 16 | `16.1`–`16.5` (5) | `16.1`–`16.3` `done`; `16.4`–`16.5` `backlog` (entries only, no plans) | `16.1`–`16.3` have baselines |

### 4.4 Archived v6 Tracking Sources (`initiative-conversations/archive-v6/`)

- `epics.md` (root `planning-artifacts/epics.md`)
- `sprint-status.yaml`
- `epic-6-context.md`, `epic-7-context.md`, `epic-8-context.md`, `epic-9-context.md`, `epic-10-context.md`, `epic-11-context.md`, `epic-12-context.md`, `epic-16-context.md`
- Prior/superseded build records for `6.2` (2 files) and `7.1` (4 files)
- Superseded Epic 6 partial/draft story files not in `sprint-status.yaml` (`spec-6-3-*`, `spec-6-4-*`, `6-8-*`, `6-12-*`)

### 4.5 Other Implementation Evidence & Notes

- `deferred-work.md`, `deferred-work-archive.md` → `_bmad-output/initiative-conversations/` (unchanged)
- `sprint-status-provenance-v1.md`, `g6-2026-09-27-conversations-toolkit-pin-candidate.md`, `v29-c1-protected-branch-exception-attestation-v1.md`, `apphost-*.xml/json`, `evidence/`, `identitymodel-evidence/`, `preservation-traceability-v3/`, `preservation-traceability-v3-rc2/`, `tests/` → `_bmad-output/initiative-conversations/` (unchanged)
- Epic-specific notes moved unchanged into their epic folder:
  - `story-7-1-*`, `story-7-2-*` (3 files) → `tickets/epic-reliable-mechanical-completion-records/`
  - `story-12.3-fault-mutation-inventory.md` → `tickets/epic-universal-performance-restoration/`
  - `epic-16-*`, `story-16-*` (19 files) → `tickets/epic-operational-projection-correctness-and-recovery/`

### 4.6 Files Left in Place (With Reasons)

| Path | Reason |
| --- | --- |
| `_bmad-output/implementation-artifacts/spec-*.md` (91 unnumbered standalone specs + 3 `spec-5-4-ext-conv-ai-1-*` extension specs) | Direct build input outside the ticket tree per user choice (never create an epic for standalone runs). |
| `_bmad-output/project-context.md` | Left in place by rule (`bmad-project-context` offers to absorb it). |
| `_bmad-output/test-artifacts/` | Claimed by TEA module (`modules.tea.test_artifacts`); handled by TEA migrations. |
| `_bmad-output/archive/` | Existing archive folder; untouched. |
| `_bmad-output/process-notes/` | Unrecognized folder not owned by this migration; moving it is the user's call. |

## 5. Action Items Carried Forward

All 19 `open` or `in-progress` items from `sprint-status.yaml`'s `action_items` (1 from Epic 4, 1 from Epic 5, 4 from Epic 7, 1 from Epic 8, 1 from Epic 9, 11 from Epic 16) will be recorded as `Action item:` lines in `initiative-conversations/initiative-conversations.md` under `## Notes` with their owner and epic. The 41 `done` items are dropped.

## 6. Path Rewrites & Configuration Changes

- **Inside `_bmad-output/`:** Rewrite live references in non-archived moved files (`inputDocuments:`, `sources:`, `companions:`, `References`, prose links) from old `planning-artifacts/` and `implementation-artifacts/` paths to their new paths, and recompute relative links in moved files. Archived files (`archive-v6/`, `archive/`) and files left in place stay unchanged.
- **Outside `_bmad-output/` and `_bmad/` (not edited — listed for user follow-up):**
  - Active docs/scripts/config files referencing old `planning-artifacts` or `implementation-artifacts` paths:
    - `.gitattributes` (line 54)
    - `.gitignore` (lines 125–126, 445–449)
    - `PROJECT_CONTEXT.md` (line 6)
    - `README.md` (lines 124–125)
    - `docs/adrs/index.md` (lines 7–8)
    - `docs/minimal-module-file-layout-disclosure.md` (lines 11, 14, 72, 87)
    - `docs/responsibility-boundaries.md` (lines 163–164)
    - `docs/runbooks/current-change-validation.md` (lines 147–148, 192, 210, 225, 267–268)
    - `docs/runbooks/evidence-boundary-validation.md` (lines 152, 165–168, 188, 299, 309, 328)
    - `docs/runbooks/story-7.1-ad4-acceptance.md` (lines 6, 8–9, 101)
    - `docs/runbooks/story-final-record-generation.md` (lines 42, 308, 336, 380, 453, 480, 693, 799, 813, 917, 1152, 1218, +14 more)
    - `docs/runbooks/submodule-promotion-completion-gate.md` (line 142)
    - `docs/runbooks/v21-review-disposition.md` (lines 4, 12, 14, 62)
    - `eng/verify-ext-conv-ai-1-live.ps1` (line 112)
    - `module/README.md` (lines 27, 50, 73, 110, 209, 305–306)
    - `module/platform-handoff.md` (lines 79, 260, 415)
    - `scripts/prepare-browser-baseline-update.py` (line 14)
    - `tests/README.md` (lines 99, 167)
  - Historical evidence/validation snapshots (immutable provenance): `artifacts/` (12 files), `docs/implementation/` (9 files), `docs/release-evidence/` (87 files), `module/validation/` (historical qualification logs).
- **`_bmad/custom/` overrides:** Inspected `bmad-build.toml`, `bmad-build-auto.toml`, `bmad-review.toml`, `config.toml`, `config.user.toml` — none reference old planning/implementation paths.
- **Active initiative:** Set `active_initiative = "initiative-conversations"` under `[core]` in `_bmad/custom/config.user.toml`.
- **Git commits:** Commit current working tree state (retired skill removal + v6 cleanup + migration plan) before step 6, and commit after each migration step (6–14) using Conventional Commits validated with the repo's commitlint. Never stage `.v6-v7-migration-backup-20261204-1950/`. Never push.

## 7. Verification Checklist (Verified 2026-12-04)

- [x] 1. **PASS** — Backup held 736 files; live `_bmad-output/` holds 772 files (all v6 planning/implementation/spec files placed under `initiative-conversations/`, `archive-v6/`, or explicitly left in place with reasons).
- [x] 2. **PASS** — Every moved document folder kept its v6 name and files and holds a main file named after the folder or a router (`ux-Conversations-2026-08-18.md`); `initiative-conversations/`, `backlog/.gitkeep`, and `archive/` all exist.
- [x] 3. **PASS** — All 7 dated `implementation-readiness-report-*` folders and 31 dated `sprint-change-proposal-*` folders preserved under their own names.
- [x] 4. **PASS** — `uv run _bmad/method/scripts/tickets.py --project-root . status initiative-conversations` exited `0` with `problems: None`, 16 epics, and 64 stories (`done: 49`, `review: 3`, `in-progress: 1`, `planned: 11`), matching archived `sprint-status.yaml` exactly.
- [x] 5. **PASS** — 64 `[[entry]]` rows, 53 `story-<slug>-plan.md` plans (all non-backlog stories), 11 backlog entries with no plan, 0 epic story leaf files; `tickets.py find` verified on `1.1`, `6.2`, `7.1`, `8.3`, `9.5`, `11.4`, `12.3`, `12.4`.
- [x] 6. **PASS** — All 53 plans carry valid build `type` and mapped `status` (`done` stays `done`, `review` → `in-review`, `in-progress` stays `in-progress`); supported baselines preserved; missing baseline on `8.3` (`story-isolate-browser-evidence-from-reviewed-baselines-plan.md`) disclosed; all 12 retrospectives sit directly in their epic folder with `epic:` metadata and no `ticket:` or leaf `type:`.
- [x] 7. **PASS** — Every epic `covers` id resolves in `initiative-conversations.md` Requirements, every entry `covers` id resolves in its epic Requirements, and all `FR-1`–`FR-20` (`R1`–`R20`) are covered (`cov_issues: []`, `missing_FRs: []`).
- [x] 8. **PASS** — Zero `spec-<slug>/spec-<slug>.md` folders remain under `_bmad-output/`; `spec-Conversations` folded into `initiative-conversations.md` (`R32 (CAP-1)`) and `.memlog.md` with zero stray `CAP-` ids outside allowed locations.
- [x] 9. **PASS** — Rewrote 1,792 live paths across 170 moved Markdown files; 0 dead `sources:` or `companions:` paths in the initiative and all 16 epics; archived files and files left in place stayed untouched.
- [x] 10. **PASS** — `resolve_config.py` confirms `core.active_initiative = "initiative-conversations"` (from `_bmad/custom/config.user.toml`) and `core.output_folder = "{project-root}/_bmad-output"`.
- [x] 11. **PASS** — `modules.tea.test_artifacts` (`{project-root}/_bmad-output/test-artifacts`) sits outside `planning-artifacts/` and remains valid unchanged.
- [x] 12. **PASS** — Store remains tracked in this repository with clean `git mv` history (commits `4ab90cf6`, `92542014`, `893d6ac1`, `7391489f`, `c21a19c3`, `3913bbab`), no duplicate tracking, and `references/Hexalith.Builds` untouched.
- [x] 13. **PASS** — `.v6-v7-migration-backup-20261204-1950/` holds full `_bmad/` and `_bmad-output/` copies with `.gitignore` containing `*`, untouched and present in 0 commits.
- [x] 14. **PASS** — This plan records every question, answer, guardrail, backup path, moved/left file, external reference list, and verified checklist outcome.
