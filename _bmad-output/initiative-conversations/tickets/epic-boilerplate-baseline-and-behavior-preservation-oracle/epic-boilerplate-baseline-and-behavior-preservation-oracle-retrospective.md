---
epic: epic-boilerplate-baseline-and-behavior-preservation-oracle
title: 'Epic 1 Retrospective: Boilerplate Baseline & Behavior-Preservation Oracle'
---

# Retrospective — Epic 1: Boilerplate Baseline & Behavior-Preservation Oracle

- **Project:** Conversations (Hexalith.Conversations Boilerplate Reduction — behavior-preservation refactor)
- **Epic:** 1 — *Boilerplate Baseline & Behavior-Preservation Oracle* (Phase 0, gate-zero)
- **Date:** 2026-06-03
- **Facilitator:** Amelia (Developer)
- **Mode:** Autonomous (YOLO) — facilitated by the dev agent; no live user input. All "user-input" decision points were resolved data-drivenly from sprint-status, the five story files, the epics/PRD/addendum, and `project-context.md`.
- **Retrospective type:** First retrospective for the initiative (no Epic 0 / no prior retro to follow through on).

---

## 1. Epic Summary & Metrics

| Metric | Value |
|--------|-------|
| Stories completed | **5 / 5 (100%)** — 1.1, 1.2, 1.3, 1.4, 1.5 all `done` |
| Production (`src/`) code changed | **0 lines** (every story is test-only + evidence-artifact by design) |
| Conformance oracle growth | **248 → 260 → 294 → 316 → 323 → 331 → 348** tests (monotonic; strength only increased) |
| New evidence artifacts under `docs/release-evidence/` | 5 artifact families (`release-baseline-v1`, `public-contract-shape-baseline-v1`, `oracle-blind-spot-analysis-v1`, `at-risk-test-register-v1`, `consume-promote-keep-inventory-v1`, `classification-change-procedure-v1`) |
| Senior-dev review outcomes | 5 / 5 **Approved (auto-fix applied)** — 0 CRITICAL, 0 HIGH outstanding (one HIGH in 1.4 found *and* auto-fixed) |
| Blockers / production incidents | 0 |
| FRs delivered | FR-1, FR-2 (+ the non-FR oracle work FR-20 depends on) |
| Duration | Story 1.1 on 2026-06-02; 1.2–1.5 all on 2026-06-03 (story-automator, claude-opus-4-8 1M) |

**What Epic 1 delivered:** the *trusted oracle* and the *decision spine* the whole initiative leans on —
1. the 14-suite conformance oracle pinned green on unmodified `main` + a 196-type public-contract-shape snapshot (1.1),
2. measured oracle blind spots + live-decision-code characterization tests that now catch fail-open mutations (1.2),
3. the three internal-coupled tests re-expressed against the public surface + the at-risk register seeding the FR-20 removed-test ledger (1.3),
4. the accepted Consume/Promote/Keep inventory + recorded baseline plumbing-LOC (1.4),
5. the dispute-resolution + reclassification escape-hatch with a teeth-bearing validator (1.5).

**Team (agents that participated, inferred from story records):** Amelia (Developer / story-automator dev + autonomous senior-dev reviewer), with the conformance oracle and `project-context.md` acting as the standing quality authority. Jerome (Project Lead) is the named reviewer-of-record on every story.

---

## 2. What Went Well

1. **The behavior-preservation discipline held perfectly.** Zero `src/` changes across all five stories, verified by `git status` each time. The "gate-zero, no code moves" contract was never violated — exactly what a Phase-0 oracle epic requires.

2. **The oracle got materially *stronger*, never weaker.** Test count rose monotonically (248 → 348) and every review confirmed "assertion strength only holds or increases." The oracle now does its job.

3. **A genuine, high-value behavioral discovery (Story 1.2).** The headline finding: the 14 conformance suites were asserting a *synthetic scenario engine*, not the live `Server` decision code — a fail-open mutation rode green through the oracle. Backfilled live-decision-code characterization tests now turn the oracle **RED** under a deliberately-flipped tenant guard / dropped audit pairing / broken dedup / leaked redaction / suppressed-stale-downgrade. This is the single most important thing Epic 1 produced: the oracle is now trustworthy *for the refactor it exists to guard.*

4. **A reusable evidence-artifact pattern emerged and propagated.** The `ReleaseConformanceArtifactGenerationTest` / `PublicContractShapeSnapshotGenerationTest` shape (repo-root discovery → deterministic indented-JSON write → re-read + re-validate + content-safety scan) became the de-facto standard and was reused cleanly in 1.2, 1.3, 1.4, 1.5. Consistency made each subsequent artifact cheaper and more trustworthy.

5. **Honest measurement under pressure (Story 1.4).** The addendum's first-pass ≈18,000 plumbing-LOC (~50%) was **corrected down to 13,289 (37.15%)** with a recorded rationale (governance + hydration resolved Keep-now per OQ-3; Contracts/Testing domain surface attributed Keep). The team made the SM-1 denominator *smaller and more honest* rather than rounding to flatter the later Epic-5 reduction metric.

6. **Good judgment where a soft instruction conflicted with a hard guardrail (Story 1.3).** The story suggested *physically moving* the governance safety-net test into the oracle; the dev correctly **kept the original in place** (no-deletion guardrail dominates) and **added** the re-expression to the oracle. The right call, recorded.

7. **The autonomous senior-dev review loop caught real defects.** It was not rubber-stamping — 1.4's review found a genuine **AC1 violation** (a `Fixtures/**` glob re-included a file already carved to another row → file-level double-count, declared paths summing to 35,820 not 35,769) and a **validator giving false assurance** (compared path strings, not resolved files). Both were real and both were fixed.

8. **A lesson was applied *within* the epic.** Story 1.4 hit an `ObjectDisposedException` (returning `JsonElement`s from a disposed `JsonDocument`) and fixed it with `.Clone()`. Story 1.5 *explicitly reused* the `.Clone()`-detached-areas pattern — intra-epic learning transfer.

---

## 3. Challenges & Growth Areas (systems, not people)

1. **Recurring stale-test-count / documentation drift — the #1 systemic pattern (5 / 5 stories).** Every single story's senior-dev review had to correct numbers the dev recorded before the count settled:
   - 1.1: recorded 252 → actual **260**; File List missing `ReleaseBaselineValidationTest.cs`; staging inconsistency.
   - 1.2: recorded 286 / 281 → actual **294**.
   - 1.3: recorded 315 / +21 → actual **316 / +22**; an AC-strengthening edit left unstaged.
   - 1.4: documentation-adjacent (the double-count + the LOC reconciliation that only held on hand-entered numbers).
   - 1.5: recorded "9 facts / 340" → actual **17 facts / 348**.
   **Root cause (systemic, not individual):** the Dev Agent Record is written *before* the QA gap-coverage pass adds tests (1.5 went 9 → 17 facts *after* the dev wrote the record). The dev-writes-then-review-corrects loop structurally guarantees a stale count unless the record is regenerated last.

2. **A test-parallelism race has been deferred four times.** First observed in 1.2: `PublicContractShapeSnapshotGenerationTest` (writes a committed evidence file) races `ReleaseBaselineValidationTest` (reads it) under xUnit parallelism → transient `JsonReaderException` ("end of data"). Carried forward as "accepted, observed-once" through 1.3, 1.4 (where it actually flaked once during review), and 1.5. The committed file stays byte-identical, but this is **real test-infrastructure debt that will become a flaky CI gate** once Epic 2's heavier refactoring increases run frequency and parallel pressure.

3. **The oracle is still structurally coupled to the plumbing it must outlive.** `Hexalith.Conversations.Conformance.Tests.csproj` references `Hexalith.Conversations.Server`, and several suites (`TelemetryCardinality`, `TelemetryRedaction`, `ConformanceStatus` engine/fixtures) plus the three Story 1.2 `Live*` characterization tests bind to `Server.Diagnostics` / `Server.TenantAccess`. This is *coupled-by-design-retarget-in-owning-story* (telemetry → 3.3, tenant-access → 3.2, projection → 2.5, idempotency → 2.2), not a bug — but the oracle is not yet fully refactor-survivable, and the retarget obligation is now spread across multiple later stories.

4. **One carry-forward gap is unreachable from the oracle.** The live governance audit *gate* (fail-closed-on-sink-failure) is `internal`, visible only to `Server.Tests`. Story 1.2 pinned the *public materialized pairing invariant* as a proxy; 1.3 handed the internal gate to **Story 2.1** with rationale. It is logged, not closed.

---

## 4. Key Insights / Lessons Learned

- **L1 — Coverage ≠ assertion ≠ live-path exercise.** The defining lesson: a green conformance suite asserting a synthetic mirror of the decision code is *not* a behavior-preservation oracle. Test the **live** decision path, and prove it by fault-injection (flip the branch, watch a test go red). This is now baked into the oracle and must be the standard for every Epic 2/3 remove-and-replace.
- **L2 — Records must be generated last, or they will be stale.** 5/5 stories prove the human-curated count drifts. The fix is mechanical, not motivational.
- **L3 — Validators need teeth against *reality*, not internal consistency.** A validator that checks the artifact agrees with itself (path strings, hand-entered sums) passed while the live tree was double-counted. Validators must resolve to actual files / recompute from real data ("fold-and-recheck"). 1.5 internalized this with the fold-and-recheck `expectedPlumbingAfter` test.
- **L4 — Deferred test-infra debt compounds under refactor load.** The parallelism race was cheap to fix in 1.2 and is now a four-story-old liability heading into the highest-churn phase.
- **L5 — Honest baselines beat flattering ones.** Correcting 18k→13.3k now protects SM-1's credibility in Epic 5.

---

## 5. Previous-Retro Follow-Through

**N/A — this is the first retrospective of the initiative.** Epic 1 is gate-zero; there is no Epic 0 and no prior retro. Action items below establish the baseline the *next* retro will measure follow-through against.

---

## 6. Next Epic Preview — Epic 2: Consume Existing Technical-Module Surface (Phase 1)

**Scope:** 7 stories (2.1–2.7), one FR each — wire Conversations onto the EventStore SDK / Commons surface it hand-rolled around or never wired: shared two-line domain host (2.1/FR-3), `EventStoreAggregate<TState>` base (2.2/FR-7), SDK query-handler + cursor codec, remove hand-rolled HMAC cursor (2.3/FR-4), shared read-model store + write policy (2.4/FR-5), SDK projection seam (2.5/FR-6), shared serialization helpers (2.6/FR-8), shared EventStore.Testing assertions/fakes (2.7/FR-9). Confirmed low-risk, Conversations-internal, **no EventStore/Commons backward-compat edits required.** Every story carries the standing FR-20 conformance gate.

**Dependencies on Epic 1 (all satisfied):**
- **Oracle (1.1–1.3)** is the safety net every Epic 2 story diffs against — green at 348, with live-code characterization in place so remove-and-replace is genuinely guarded.
- **Inventory (1.4)** gives each Epic 2 story its traceable mandate — Consume rows already cross-reference owning stories 2.1–2.7.
- **At-risk register (1.3)** tells **2.2** (idempotency-bridge plumbing) and **2.5** (projection-materializer plumbing) exactly which plumbing-only tests to retire *with their code* and log in the FR-20 ledger.
- **Escape-hatch (1.5)** lets **2.6** reclassify the `generic-serialization-converters` row Consume→Promote (the modeled worked example) if Commons' public `TypeMapper.GetMap()` can't satisfy it — append-only, no silent change.

**Readiness verdict:** Epic 2's plan is **sound** — no Epic-1 discovery invalidates it. The "oracle asserts the mirror" finding was *closed* and actually strengthens Epic 2's guard rails. The plumbing-LOC correction affects Epic 5's metric framing, not Epic 2's scope.

**Significant-discovery check:** **No epic-plan-invalidating discovery.** The two notable findings (oracle-vs-live-code; 18k→13.3k LOC correction) are both *resolved/recorded*, not open risks. No Epic 2 planning-review session required.

---

## 7. Action Items

> Owners are roles; in this autonomous setup the dev agent (Amelia) executes and the autonomous senior-dev review verifies. Timing is expressed as gates, not dates (AI-paced).

### Process

| # | Action | Owner | Done-when |
|---|--------|-------|-----------|
| P1 | **Generate the Dev Agent Record's test counts / File List from the final `dotnet test` run as the last step** (after any QA gap-coverage pass), instead of hand-writing them mid-story. Eliminates the 5/5 stale-count finding. | Dev workflow | An Epic 2 story reaches review with counts already matching the working tree (zero count-correction findings). |
| P2 | **Run the QA gap-coverage pass *before* the Dev Agent Record is finalized**, or re-finalize the record after it. (1.5's 9→17 fact jump is the proximate cause of its stale count.) | Dev workflow | Record fact-count == committed validator fact-count at first review. |

### Technical Debt

| # | Action | Owner | Priority | Notes |
|---|--------|-------|----------|-------|
| T1 | **Fix the snapshot-generator/reader test-parallelism race** — make `PublicContractShapeSnapshotGenerationTest` (writer) and `ReleaseBaselineValidationTest` (reader) non-parallel via an xUnit `[Collection]`, or have the generator write to a temp file. Test-only change. | Dev | **HIGH** — fix *before* Epic 2 raises run frequency/parallel pressure and it becomes a flaky CI gate. | Open since 1.2; flaked once in 1.4 review. |
| T2 | **Honor the `Conformance.Tests → Server` retarget plan** as each owning story lands (telemetry → 3.3, tenant-access → 3.2, projection → 2.5, idempotency → 2.2), driving toward the register's recorded structural end-state so the oracle is fully refactor-survivable by Story 5.1. | Dev | MEDIUM | Tracked in `at-risk-test-register-v1.json` `projectReferenceDisposition`. |
| T3 | **Surface or retire the internal governance audit gate** (fail-closed-on-sink-failure, currently `internal` / oracle-unreachable) in **Story 2.1** per the 1.3 register disposition. | Dev | MEDIUM | Public proxy invariant is pinned; the internal gate is the residual. |

### Documentation

| # | Action | Owner | Done-when |
|---|--------|-------|-----------|
| D1 | Verify project docs (architecture / API / README / config / ADRs) against the *actual* Epic 1 result and update only verified discrepancies. | Tech writer / Dev | See §9 below — executed as part of this retrospective run. |

### Team Agreements

- **A1** — A conformance behavior is only "pinned" when a deliberate fault-injection turns a test RED. "Green" alone is not evidence (the L1 lesson).
- **A2** — No plumbing-only test is deleted in an Epic 2/3 story without a matching FR-20 ledger entry traceable to its `at-risk-test-register-v1` row.
- **A3** — Any Consume→Promote (or other) reclassification goes through `classification-change-procedure-v1` as an append-only `changeLog` entry — never a silent edit.

---

## 8. Epic 1 Readiness Assessment

| Dimension | Status |
|-----------|--------|
| Stories complete | ✅ 5/5 `done` |
| Conformance / quality | ✅ Oracle 348 green; strength monotonically increased; fail-open catches demonstrated for all five release-gate behaviors |
| Public contract shape | ✅ Unchanged (no `src/` change); 196-type snapshot frozen for Story 5.1 diff |
| Deployment | N/A — no runtime artifact; this is a documentation/test/evidence epic |
| Stakeholder acceptance | ✅ Each story Approved by reviewer-of-record (Jerome) via autonomous senior-dev review |
| Technical health | 🟡 Solid; two tracked liabilities carried into Epic 2 (T1 parallelism race — HIGH; T2 oracle structural coupling — MEDIUM, by-design-deferred) |
| Unresolved blockers | None blocking Epic 2 |

**Verdict:** Epic 1 is **complete and clear to proceed to Epic 2.** Recommend closing **T1 (test-parallelism race)** before Epic 2's first remove-and-replace story, since Epic 2 stresses exactly the test-run cadence that triggers it.

---

## 9. Documentation Verification (executed in this run)

Per the run mandate, candidate docs were checked against the *actual* Epic 1 implementation. **Critical fact: Epic 1 changed zero production code** — so most implementation-divergence checks are vacuous by construction. Findings and dispositions are recorded in the companion section appended below after verification against the code/artifacts.

*(See "Doc-Update Verification Log" appended at end of this file.)*

---

## 10. Next Steps

1. Review this retrospective.
2. Close **T1** (parallelism race) — cheap, test-only, prevents a flaky Epic 2 gate.
3. Begin Epic 2 with **Story 2.1** (shared domain host) — the oracle, inventory, register, and escape-hatch are all in place to support it; also pick up T3 (internal audit gate) there.
4. Carry the at-risk register forward as the live FR-20 ledger; carry T2 retarget obligations into 2.2 / 2.5 / 3.2 / 3.3.
5. No Epic 2 planning-review session needed (no significant discovery).

---

---

## Doc-Update Verification Log

**Method:** each candidate doc was read, compared against the *actual* implementation code / artifacts, and given a disposition. **Governing fact:** Epic 1 changed **zero `src/` production code** — therefore no architecture/API/README/config doc can have *diverged from implementation as a result of Epic 1*. Candidate discrepancies were verified individually; only verified, Epic-1-attributable discrepancies were updated. Pre-existing gaps and additive enhancements were recorded but not silently rewritten into curated docs I did not author.

| # | Doc | Candidate concern (from Epic 1 learnings) | Verified against code/artifacts | Disposition |
|---|-----|--------------------------------------------|----------------------------------|-------------|
| 1 | `_bmad-output/planning-artifacts/prds/.../addendum.md` §A | First-pass plumbing estimate **≈18,000 LOC (~50%)** vs Story 1.4's accepted **13,289 (37.15%)** | **Verified discrepancy.** Addendum self-labels as first-pass; Story 1.4 measured/accepted the corrected figure in `consume-promote-keep-inventory-v1.json` and deliberately left the addendum byte-stable. A reader of line 7 would not know confirmation already happened. | **UPDATED** — added an additive forward-pointer note to the confirmed figure + canonical inventory. Historical estimate preserved (no overwrite; honors 1.4's recorded decision + "no silent change"). |
| 2 | `README.md` (root) | "intentionally non-operative scaffold … without implementing read models, governance commands" reads stale vs the implemented aggregate/projection/governance code | **Verified — core claim is TRUE.** `Server/Program.cs` throws `NotImplementedException`; `ServiceDefaults` is a 13-line marker; `AppHost` a 10-line placeholder. The module genuinely does **not run as a service** (host wiring is Epic 2 Story 2.1). "Non-operative scaffold" is accurate at the runtime level. Epic 1 introduced none of this. | **DISCARDED** — code matches the doc's core claim; not an Epic-1 discrepancy. |
| 3 | `tests/README.md` | "Architecture" test-project list omits `Hexalith.Conversations.Conformance.Tests` — the oracle Epic 1 grew 248→348 | **Verified omission, but pre-existing** — the Conformance.Tests project existed before Epic 1 (it ran at 248 on the `main` baseline). The omission is not an Epic-1-introduced discrepancy. | **DISCARDED** (recorded as a recommendation: add the conformance oracle project to the test-architecture list in a future docs pass — it is now the linchpin of the initiative). |
| 4 | `_bmad-output/project-context.md` | New patterns emerged in Epic 1 (release-evidence generator/validator pattern; live-decision-code oracle testing) — file's own rule says "update when new patterns emerge" | **No discrepancy** — nothing in `project-context.md` is now *false*; these are *additions*, not divergences. | **DISCARDED** (recommendation only: optionally codify "test the live decision path, prove it with fault-injection" and the release-evidence artifact pattern into the Testing Rules in a deliberate curation pass). |
| 5 | `docs/adrs/0001-idempotency-contract.md`, `0002-...-project-assignment-ownership.md` | ADRs describe code decisions | **No divergence** — Epic 1 changed no idempotency/project-assignment code. | **DISCARDED** — code matches docs. |
| 6 | `docs/integration-guide.md`, `projection-read-models.md`, `responsibility-boundaries.md`, `conversation-publication-events.md`, `architecture.md` | Describe production behavior/architecture | **No Epic-1 divergence** — Epic 1 introduced zero behavioral/architectural code change. | **DISCARDED** — outside Epic 1's change surface; no verified discrepancy. |

**Net doc changes from this retrospective:** **1 file updated** (`addendum.md` — additive forward-pointer note). All other candidates verified and discarded as either code-matches-doc or pre-existing/out-of-scope, with two recommendations recorded for a future deliberate docs-curation pass (items 3 & 4).

---

*Retrospective generated autonomously by the BMAD retrospective workflow (YOLO mode) on 2026-06-03. All decisions data-driven from sprint-status, the five Epic 1 story files, the epics/PRD/addendum, and `project-context.md`. No live user input was solicited.*
