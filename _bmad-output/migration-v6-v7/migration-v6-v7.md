---
type: migration
title: "Migration Plan: BMad Method v6 to v7 (Conversations)"
status: draft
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
- **Outside `_bmad-output/` and `_bmad/`:** Searched repository with `git grep` — **0 references** to `planning-artifacts` or `implementation-artifacts` found.
- **`_bmad/custom/` overrides:** Inspected `bmad-build.toml`, `bmad-build-auto.toml`, `bmad-review.toml`, `config.toml`, `config.user.toml` — none reference old planning/implementation paths.
- **Active initiative:** Set `active_initiative = "initiative-conversations"` under `[core]` in `_bmad/custom/config.user.toml`.
- **Git commits:** Commit current working tree state (retired skill removal + v6 cleanup + migration plan) before step 6, and commit after each migration step (6–14) using Conventional Commits validated with the repo's commitlint. Never stage `.v6-v7-migration-backup-20261204-1950/`. Never push.

## 7. Verification Checklist (To Be Recorded After Execution)

- [ ] 1. Every file from v6 source folders is under `initiative-conversations/` (incl. `archive-v6/`), `backlog/`, or `archive/`, or listed as left in place with reason.
- [ ] 2. Every moved document folder kept its v6 name and every file in it, and holds a main file named after the folder or a router. `initiative-conversations/`, `backlog/`, and `archive/` exist, with `.gitkeep` where empty.
- [ ] 3. Dated/numbered versions of documents are all present under their own names as planned.
- [ ] 4. `uv run _bmad/method/scripts/tickets.py --project-root . status initiative-conversations` exits 0; story counts match archived `sprint-status.yaml` (64 stories across 16 epics).
- [ ] 5. Every story is one `[[entry]]`, every started/completed story has one `story-<slug>-plan.md` (50 plans; 14 backlog entries with no plan), no epic story leaf files written; `tickets.py find` resolves plans.
- [ ] 6. Every plan has a build `type` and mapped `status` (`done` stays `done`, `review` stays `in-review`, `in-progress` stays `in-progress`, nothing relabeled `built`); supported baselines preserved; missing baseline (`8.3`) disclosed; retrospectives sit directly in their epic folder with `epic` metadata.
- [ ] 7. Every epic `covers` id is a line in initiative Requirements, every entry `covers` id is a line in its epic Requirements, and every PRD coverage-map FR has at least one entry.
- [ ] 8. No `spec-<slug>/` folder holding `spec-<slug>.md` remains under `_bmad-output/`; `spec-Conversations` folded into `initiative-conversations.md` + `.memlog.md` with no stray `CAP-` id outside allowed locations.
- [ ] 9. Every live path in `inputDocuments:`, `sources:`, `companions:`, References, and prose links resolves from its new folder (pre-existing dead v6 links listed separately).
- [ ] 10. `_bmad/custom/config.user.toml` sets `[core]` `active_initiative = "initiative-conversations"` and `core.output_folder` resolves to `_bmad-output`.
- [ ] 11. No module config key moved inside the renamed planning folder (`modules.tea.test_artifacts` stays at `_bmad-output/test-artifacts`).
- [ ] 12. Store remains tracked in this git repo with no duplicate tracking; backup excluded from all commits.
- [ ] 13. `.v6-v7-migration-backup-20261204-1950/` holds every file from `_bmad/` and `_bmad-output/` before migration, untouched and uncommitted.
- [ ] 14. Plan records every question, answer, reason, backup path, files identified, and verification result.
