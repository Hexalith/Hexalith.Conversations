---
epic: epic-consume-existing-technical-module-surface
title: 'Epic 2 Retrospective: Consume Existing Technical-Module Surface'
---

# Retrospective — Epic 2: Consume Existing Technical-Module Surface

- **Project:** Conversations (Hexalith.Conversations Boilerplate Reduction — behavior-preservation refactor)
- **Epic:** 2 — *Consume Existing Technical-Module Surface* (Phase 1)
- **Date:** 2026-06-03
- **Facilitator:** Amelia (Developer)
- **Mode:** Autonomous (YOLO) — facilitated by the dev agent; no live user input. All "user-input" decision points were resolved data-drivenly from sprint-status, the seven Epic 2 story files, the Epic 1 retrospective, and the epics/PRD/addendum.
- **Retrospective type:** Second retrospective for the initiative (follows Epic 1's `epic-1-retro-2026-06-03.md`).

---

## 1. Epic Summary & Metrics

| Metric | Value |
|--------|-------|
| Stories completed | **7 / 7 (100%)** — 2.1–2.7 all `done` |
| FRs delivered | FR-3, FR-4, FR-5, FR-6, FR-7, FR-8, FR-9 (one per story) |
| Production (`src/`) code changed | Yes for 2.1–2.5 (first `src/` changes of the whole initiative); **test-only** for 2.6 and 2.7 |
| Conformance oracle growth | **348 → 351 → 352 → 353 → 354 → 355 → 356 → 360** (monotonic, **+12 net**, never regressed) |
| Public contract-shape diff | **Empty on every story** (196-type baseline byte-unchanged) |
| Senior-dev review outcomes | 7 / 7 **Approved (auto-fix applied)**. **1 CRITICAL** (Story 2.2 — submodule build break), the rest MEDIUM/LOW record-accuracy |
| Disposition corrections | **4 / 7 stories** (2.4, 2.5, 2.6, 2.7) corrected the upfront Epic-1 inventory/epics label |
| Blockers / production incidents | 0 production incidents; 1 build-break caught in review (2.2) |
| Duration | All seven stories on 2026-06-03 (story-automator, claude-opus-4-8 1M) |

**What Epic 2 delivered:** Conversations now *runs on and consumes* the shared EventStore SDK / Commons surface it had hand-rolled around or never wired —

1. the shared two-line domain-service host replacing the `NotImplementedException` stub (2.1 / FR-3),
2. `EventStoreAggregate<TState>` base-class dispatch/replay with the dead idempotency-bridge shim deleted (2.2 / FR-7),
3. the SDK query-handler + cursor-codec seam replacing hand-rolled HMAC cursor signing (2.3 / FR-4),
4. read-model persistence via the shared store + `ReadModelWritePolicy` (2.4 / FR-5),
5. projections against the SDK `IDomainProjectionHandler` full-replay seam, domain logic kept intact (2.5 / FR-6),
6. a verified-and-recorded serialization disposition (2.6 / FR-8 — bulk deferred to FR-14/3.6),
7. a verified-and-recorded testing-fakes disposition (2.7 / FR-9 — duplicates already absent; the real consume landed in 2.4).

**Team (agents inferred from story records):** Amelia (Developer / story-automator dev + autonomous senior-dev reviewer), with the conformance oracle, the `StoryNNStructuralDispositions` ledger, and the Consume/Promote/Keep inventory acting as the standing quality authority. Jerome (Project Lead) is the named reviewer-of-record on every story.

---

## 2. What Went Well

1. **Behavior preservation held under the first real refactor load.** Despite 2.1–2.5 making the initiative's first-ever `src/` changes (host, aggregate base, cursor, store, projection seam), the contract-shape diff stayed **empty on every single story** and the conformance oracle never regressed (348→360). The Epic 1 oracle did exactly the job it was built for.

2. **The oracle grew stronger, not just bigger.** +12 net, monotonic, and several of those were *strengthenings*: Story 2.3's cursor scope now binds tenant/caller/filter/sort **pre-read**, so those mismatches fail closed with **zero reads** — strictly stronger than the deleted HMAC path. Growth came almost entirely from ledger-validation facts and fault-injection "teeth," characteristic of a behavior-preservation refactor.

3. **The assembly-scan seam-adoption pattern proved itself and was reused three times.** Born in 2.1 (host discovers Server-assembly handlers, no `Program.cs` edit), it was mirrored cleanly for `IDomainQueryHandler` (2.3) and `IDomainProjectionHandler` (2.5): add a thin handler to the Server assembly, prove the path with a dispatch-teeth test (matched reaches handler / unmatched surfaces the SDK miss), keep the domain logic untouched. A genuine reusable recipe.

4. **The decision-spine machinery absorbed a 57% mislabel rate with zero silent changes.** Four of seven stories corrected the upfront classification, yet every correction flowed through the Story 1.5 escape hatch + the `StoryNNStructuralDispositions` ledger + the inventory `changeLog` — append-only, frozen `approxLoc` never mutated, oracle never weakened. The Epic 1 spine was stress-tested hard and held.

5. **Reviews were adversarial, not rubber-stamp — and caught a real build break.** Story 2.2's review validated the "352 green" claim against the *working tree* and found the Release build was actually broken (submodule working trees drifted off committed gitlinks, dropping `Hexalith.Tenants.Client.Subscription` → CS0234). That CRITICAL would have shipped a false-green record under a credulous review.

6. **Reviewers preserved valuable work over literal AC adherence (2.6).** The dev added a sound `GenericValueConverterSkeletonTest` despite "add no test" guidance; the reviewer kept and documented it rather than deleting passing work — the right judgment call.

7. **Honesty about absent consume targets.** 2.6 and 2.7 could have manufactured busywork to "consume" non-existent shared surface. Instead they verified (greps against `src/` at specific Commons/EventStore gitlinks), recorded negative findings, and deferred the genuine work to FR-14/Story 3.6 — net-zero swaps where a swap would have weakened the oracle. Discipline over theater.

8. **The thin-adapter discipline kept domain logic single-sourced.** 2.5 kept `ConversationProjectionMaterializer.Project(...)` as the *single shared entry point* for both the new seam handler and the rebuild verifier — no duplicated replay loop, no sync-over-async shortcut.

---

## 3. Challenges & Growth Areas (systems, not people)

1. **Dev Agent Record count-drift recurred in 7 / 7 stories — Epic 1's #1 finding, committed-to and not fixed.** Every story's review corrected a stale count: 2.1 (525→527), 2.2 (183→185), 2.3 (530→535), 2.4 (545→548), 2.5 (556→561), 2.6 (587→603), 2.7 (357→360). This is the *exact* P1/P2 action item from the Epic 1 retro — "generate the record from the final `dotnet test` run as the last step." It was marked done as an `[x]` task each story yet **the count still drifted every time**, because QA gap-coverage tests land *after* the record is written and the record is not actually regenerated last. The action item treated a structural ordering problem as a checklist item. **This must become a mechanical/automated step, not an instruction.**

2. **Submodule gitlink drift was the dominant infrastructure hazard.** Surfaced as the lone CRITICAL in 2.2 (broke the Release build, contradicted a green claim), then found *again* in 2.3 (all four submodules drifted on activation). It was converted into a standing pre-build checklist item for 2.4–2.7 (verified clean each time) — good adaptation — but the underlying drift mechanism is still environmental and unguarded; it will recur in Epic 3's *cross-submodule promote* work, where drift is far more dangerous because those stories legitimately edit submodules.

3. **The upfront inventory was systematically optimistic about consumable surface.** 4/7 corrections (2.4 remove-and-replace→greenfield-adopt; 2.5 Promote→Consume; 2.6 Consume→defer-to-FR-14; 2.7 Consume→Keep-misclassification). The back-half stories effectively *became* the verification pass the Epic-1 inventory deferred. One error (2.7) was a genuine semantic conflation — Story 1.4 conflated "git repository" with "data-repository fake." The spine absorbed it, but the inventory's `targetCapability` claims were never reconciled against actual SDK/Commons gitlinks at authoring time.

4. **The read-store population gap is a genuine open architectural thread.** 2.4 built `ConversationProjectionReadModelWriter` but did not wire it; 2.5 correctly declined to drive it from the synchronous seam (no sync-over-async) and **explicitly flagged it as still-open**. Result: the production query side reads a read store that the projection path does not populate. This is the single most important unresolved item crossing into Epic 3 — and it was honestly surfaced, not buried.

5. **Composition/DI gaps repeated across seam adoptions.** The two-line host discovers the handler *type* but not its dependency graph — 2.3 (query boundary), 2.4 (read-store binding), 2.5 (handler registration) each had to add explicit `AddConversation*` registration. A pattern worth codifying so the next module author doesn't rediscover it three times.

6. **Test-parallelism race (Epic-1 T1) — resolved early, credit where due.** Story 2.1 closed the four-story-old `ReleaseEvidenceArtifactCollection` race via a shared non-parallel `[Collection]`, verified across 5 runs. The one Epic-1 HIGH liability that *was* paid down before it became a flaky CI gate.

7. **Admin.Web Playwright/Chromium lane failed on all 7 stories** — environmental (Chromium not installed), correctly not chased, but it means that lane provided zero signal all epic.

---

## 4. Key Insights / Lessons Learned

- **L1 — An action item that doesn't change the mechanism doesn't change the outcome.** P1/P2 (count drift) recurred 7/7 because "generate the record last" stayed an instruction the human/agent could mark done without the ordering actually being enforced. Lessons that depend on discipline at the exact moment discipline is scarce (end of story, post-QA) must be *mechanized*. (Epic 1's own L2 said this; Epic 2 proves saying it isn't enough.)
- **L2 — The inventory should verify, not assume, consumable surface.** Every label that assumed "a duplicate exists to remove" or "a promote target must be built" was wrong in 2.4–2.7. Future inventories should run the same greps each consuming story ran, *at authoring time*, and distinguish three states explicitly: *duplicate-exists-to-remove* vs *shared-surface-exists-to-adopt* vs *capability-must-still-be-built*.
- **L3 — Adversarial review against the working tree is non-negotiable.** Only 2.2's review re-running the build against actual gitlinks caught a false-green record. A review that trusts the record would have shipped a broken build. Validate claims against reality (git status, re-run suite, grep), never against the narrative.
- **L4 — Surfacing an open thread is a deliverable, not a failure.** 2.5's read-store population gap was flagged loudly with rationale (sync-vs-async) rather than papered over with a sync-over-async hack. That honesty is what lets Epic 3 plan for it instead of discovering it mid-story.
- **L5 — A frozen baseline forces honest accounting.** The frozen `approxLoc` / `plumbingBaselineLoc` repeatedly forced corrections through the `challenge/upheld` changeLog shape rather than a quiet relabel — which is *correct*: a real Consume→Keep relabel would have silently dropped the SM-1 denominator and broken reconciliation. The immutability constraint did its job.

---

## 5. Previous-Retro Follow-Through (Epic 1 → Epic 2)

Epic 1's retro committed to **2 process actions, 3 technical-debt actions, and 3 team agreements.** Scorecard:

| Item | Commitment | Status in Epic 2 | Evidence |
|------|-----------|------------------|----------|
| **P1** | Generate Dev Agent Record counts from final test run as the **last** step | ❌ **Not addressed** | Count drift recurred in **all 7** stories (2.1–2.7). The proximate cause (QA tests land after the record) was never structurally fixed. |
| **P2** | Run QA gap-coverage pass before finalizing the record | ❌ **Not addressed** | Same 7/7 recurrence; 2.6 (587→603, +16) and 2.7 (357→360) are textbook post-record QA additions. |
| **T1** | Fix the snapshot-generator/reader parallelism race before Epic 2 | ✅ **Completed** | Story 2.1 added the `ReleaseEvidenceArtifactCollection` non-parallel `[Collection]`, verified across 5 runs. No flake recurred in 2.2–2.7. |
| **T2** | Honor `Conformance.Tests → Server` retarget as each owning story lands | ⏳ **On track (by design)** | 2.2 and 2.5 deliberately left the reference untouched because **3.3 is the last owning story** of {2.2, 2.5, 3.2, 3.3}; removing it early would break the others. Correctly deferred, not ignored. |
| **T3** | Surface or retire the internal governance audit gate in Story 2.1 | ✅ **Addressed** | 2.1 kept it `internal` (making it public would break the contract-shape gate, AC-6), observed it via the public command-handler surface, and proved fault-injection (`throw;` → RED). Logged, as intended. |
| **A1** | A behavior is "pinned" only when fault-injection turns a test RED | ✅ **Held** | Applied every story: 2.1 audit gate, 2.2 dispatch ("No Handle method found"), 2.3 cursor fail-closed, 2.4 ETag-conflict injection, 2.5 degraded-state reason codes. |
| **A2** | No plumbing-only test deleted without a matching FR-20 ledger entry | ✅ **Held** | 2.2's bridge-test deletion logged via `CL-shared-host-api-challenge-1` + Story22 ledger row. |
| **A3** | Reclassifications go through `classification-change-procedure-v1` as append-only changeLog | ✅ **Held** | `CL-generic-serialization-converters-challenge-1` (2.6), `CL-duplicate-test-fakes-challenge-1` (2.7). |

**Follow-through verdict: 2 completed, 1 addressed, 1 on-track, 3 agreements held, 2 not addressed.** The technical-debt and agreement commitments (the *mechanized* ones — a `[Collection]`, a ledger gate, a changeLog procedure) were honored without exception. The two **process** commitments (the *discipline-dependent* ones) failed completely. This is the central continuity lesson: **Epic 1's machinery worked; Epic 1's good intentions did not.**

---

## 6. Next Epic Preview — Epic 3: Promote → Adopt (per-capability pipeline)

**Scope:** 7 stories (3.1–3.7), each a self-contained **promote → generalize → test-in-technical-module → Conversations adopts → delete-local-if-exists → conformance green** pipeline. 3.1 is a deliberate tracer-bullet (typed-HttpClient registration, lowest-risk). Split by reality: *promote-then-delete-local* (3.1 client, 3.2 tenant-access, 3.3 telemetry) vs *greenfield-adopt* (3.4 ServiceDefaults, 3.5 Aspire/Dapr, 3.6 JSON-context). 3.7 (`ICommandContract`/`IEventContract`) is conditional on OQ-4.

**The fundamental shift:** Epic 2 was Conversations-internal with **no submodule backward-compat edits required**. Epic 3 **edits the EventStore/Commons/Tenants/FrontComposer submodules** to promote shared capabilities, under a hard NFR6 additive/backward-compatible gate (sibling modules Folders/Projects/Memories/Parties/Tenants must compile green in CI). The risk surface changes character entirely.

**Dependencies on Epic 2 (status):**
- **2.6 → 3.6 is a direct hand-off.** 2.6 verified the shared JSON-context base / `NameTypeMapper` publicize work does not exist and **deferred it to FR-14/Story 3.6**, pinning `ContractSerializationTest` + `GenericValueConverterSkeletonTest` as the byte-exact characterization 3.6 must preserve. 3.6 inherits a precise mandate.
- **T2 retarget completes in 3.3** — the last owning story of the `Conformance.Tests → Server` reference. 3.2 (tenant-access) and 3.3 (telemetry) must execute the retarget toward the recorded structural end-state.
- **2.2's `ConversationReplayVerifier` Apply-switch** is flagged as an Epic-3 promote-later candidate (a public per-event SDK apply seam).
- **The read-store population gap (2.4/2.5)** needs an owner — it is not currently assigned to a specific Epic-3 story and should be slotted before or alongside the projection-adjacent work.

**Gating precondition (OQ-1):** No promote story starts until the landing zone (existing technical module vs new shared module) for *its* capability is resolved by the downstream `bmad-create-architecture` workflow. **"Don't promote into the dark."** This is an explicit per-story precondition and is currently **unresolved** — Epic 3 cannot begin Story 3.1 until OQ-1 is answered.

---

## 7. Action Items

> Owners are roles; in this autonomous setup the dev agent (Amelia) executes and the autonomous senior-dev review verifies. Timing is expressed as gates, not dates (AI-paced).

### Process

| # | Action | Owner | Done-when |
|---|--------|-------|-----------|
| **P1** | **Mechanize the Dev Agent Record count generation** — make the record's test counts / File List a *generated* artifact from the final `dotnet test` + `git status` run, emitted as the literal last build step, so it *cannot* be hand-stale. The instruction-only version failed 7/7 in Epic 2; this must be a script/hook, not a checklist item. | Dev workflow | An Epic 3 story reaches review with counts matching the working tree and **zero count-correction findings** for two consecutive stories. |
| **P2** | **Add a pre-build submodule-gitlink verification gate** to the story-automator activation, asserting every root-level submodule working tree matches its recorded gitlink before any build (the 2.4–2.7 manual habit, automated). Critical now that Epic 3 *intentionally* edits submodules. | Dev workflow | No Epic 3 story review finds a submodule-drift build break. |
| **P3** | **At inventory/story-authoring time, verify the consume/promote target exists** by running the same greps the consuming story would run, and label it explicitly *exists-to-remove* / *exists-to-adopt* / *must-build*. Prevents the 4/7 mid-story disposition corrections from recurring in Epic 3. | Dev / inventory owner | Epic 3 disposition-correction rate < Epic 2's 57%. |

### Technical Debt

| # | Action | Owner | Priority | Notes |
|---|--------|-------|----------|-------|
| **T1** | **Assign and resolve the read-store population gap** — the 2.4 `ConversationProjectionReadModelWriter` is built-but-unwired; decide the async projection-write path (gateway-driven persistence vs an async projection-write seam) and wire it. The production query side currently reads an unpopulated store. | Dev / Architect | **HIGH** — functional gap, not just hygiene; slot before Epic 3's projection-adjacent work. | Flagged open by 2.5 with rationale (sync-vs-async). |
| **T2** | **Complete the `Conformance.Tests → Server` retarget by Story 3.3** (the last owning story), driving the oracle to its recorded refactor-survivable end-state before Story 5.1. | Dev | MEDIUM | Carried from Epic 1 T2; 2.2/2.5 correctly deferred. |
| **T3** | **Visibility hygiene (2.4 LOW-1):** `ConversationProjectionReadStore` / Writer / IndexReadModel are `public` but could be `internal` (NFR8 spirit). Fold into the read-store wiring work (T1). | Dev | LOW | Deferred from 2.4. |
| **T4** | **Per-conversation write generation guard (2.4 LOW-2):** current write is full-replace with no generation guard; reconcile with replay-ordering when the writer is driven (T1). | Dev | LOW | Coupled to T1. |
| **T5** | **`ConversationReplayVerifier` Apply-switch (2.2):** evaluate promoting a public per-event SDK apply seam during Epic 3. | Dev | LOW | Epic-3 promote-later candidate. |

### Documentation

| # | Action | Owner | Done-when |
|---|--------|-------|-----------|
| **D1** | Verify project docs (README, architecture, ADRs, config, integration guides) against the *actual* Epic 2 result — now that 2.1–2.5 made the **first real `src/` changes** (host wiring, aggregate base, cursor, store, projection seam) — and update only verified discrepancies. | Tech writer / Dev | See §9 below — executed as part of this retrospective run. |

### Team Agreements

- **A1 (carried):** A conformance behavior is "pinned" only when a deliberate fault-injection turns a test RED. (Held 7/7 in Epic 2; keep.)
- **A2 (carried):** No plumbing-only test deleted without a matching FR-20 ledger entry. (Held; keep.)
- **A3 (carried):** Reclassifications go through `classification-change-procedure-v1` as an append-only changeLog. (Held; keep.)
- **A4 (new):** Process action items that depend on end-of-story discipline must be **mechanized** (script/hook/gate), not recorded as instructions. An instruction that recurs as a finding is a missing automation. (Born from P1/P2's 7/7 failure.)
- **A5 (new):** Every Epic 3 promote story proves NFR6 by building the dependent sibling modules (Folders/Projects/Memories/Parties/Tenants) green in CI **before** the local-delete step, and lands as a separate root-level submodule commit + pointer bump (never recurse into nested submodules).

---

## 8. Significant-Discovery Check

**No epic-plan-invalidating discovery for Epic 3's *direction*** — the promote→adopt pipeline remains the right shape. But three findings **must feed Epic 3 planning** before kickoff:

1. **OQ-1 (landing zones) is an unmet hard precondition.** Epic 3 Story 3.1 cannot start until the architecture workflow resolves where each promoted capability lands. This is already a per-story gate; flagging it as the *first* Epic-3 action.
2. **The read-store population gap (T1) needs an explicit owner story.** It is currently unassigned and is a functional gap, not hygiene.
3. **The inventory's optimism (4/7 corrections) means Epic 3's promote-then-delete-local stories (3.1/3.2/3.3) should verify the "real local copy exists to delete" claim up front** — the same failure mode that turned 2.4/2.5/2.6/2.7 into verification passes. 3.2 (tenant-access ~80 LOC) and 3.3 (telemetry) claim real copies exist; confirm before authoring.

**Verdict:** **No Epic 3 planning-review session required to change direction**, but **OQ-1 resolution + read-store-gap ownership are mandatory pre-kickoff gates.**

---

## 9. Epic 2 Readiness Assessment

| Dimension | Status |
|-----------|--------|
| Stories complete | ✅ 7/7 `done` |
| Conformance / quality | ✅ Oracle 360 green; strength monotonically increased (348→360); fault-injection teeth on all five release-gate behaviors held |
| Public contract shape | ✅ Unchanged — 196-type baseline byte-stable, empty diff on every story |
| Deployment | N/A — no runtime deployment; the host now *wires* but the module is not yet deployed as a running service |
| Stakeholder acceptance | ✅ Each story Approved by reviewer-of-record (Jerome) via autonomous senior-dev review |
| Technical health | 🟡 Solid; **one functional gap (read-store population, T1 — HIGH)** and four low-priority debts carried into Epic 3 |
| Unresolved blockers | None block Epic 2 closure; **OQ-1 + read-store-gap ownership block Epic 3 *kickoff*** |

**Verdict:** Epic 2 is **complete and clear to close.** Before Epic 3 begins: **(1)** resolve OQ-1 landing zones, **(2)** assign the read-store population gap (T1), **(3)** mechanize the count-record (P1) and add the submodule-gitlink gate (P2) — because Epic 3 edits submodules where drift is far more dangerous.

---

## 10. Next Steps

1. Review this retrospective.
2. **Mechanize P1 (count record) and add the P2 submodule-gitlink gate** before Epic 3 — the two Epic-1 process commitments that failed 7/7, now re-framed as automation (A4).
3. **Resolve OQ-1 landing zones** via the `bmad-create-architecture` workflow — Epic 3 Story 3.1 cannot start until this is answered ("don't promote into the dark").
4. **Assign the read-store population gap (T1)** to a specific Epic-3 story before projection-adjacent work.
5. Begin Epic 3 with **Story 3.1** (typed-HttpClient tracer-bullet) once OQ-1 is resolved; carry T2 retarget into 3.2/3.3 and complete it in 3.3.
6. No Epic 3 direction-change planning session needed (no plan-invalidating discovery).

---

## 11. Documentation Verification (executed in this run)

Per the run mandate, candidate docs were checked against the *actual* Epic 2 implementation. **Critical fact: unlike Epic 1, Epic 2 made real `src/` changes (2.1–2.5)** — so implementation-divergence checks are substantive here, not vacuous. Findings and dispositions are in the **"Doc-Update Verification Log"** appended below after verification against the code.

---

---

## Doc-Update Verification Log

**Method:** a candidate doc list was assembled from Epic 2's actual change surface (the first real `src/` changes of the initiative — host wiring, aggregate base class, SDK cursor codec, shared read-model store, projection-handler seam). Each candidate was read, compared against the *actual* source under `src/` (claims verified at `file:line`, not reasoned abstractly), and given a disposition. **Governing fact:** Epic 2 preserved public contract shapes (empty diff every story) and domain behavior — so behavioral/contract docs are unaffected, while *scaffold-status / hosting* claims are the real divergence risk because 2.1 wired the previously-stubbed host.

| # | Doc | Candidate concern (from Epic 2 changes) | Verified against code | Disposition |
|---|-----|------------------------------------------|------------------------|-------------|
| 1 | `README.md` (root) | Line 5 "intentionally non-operative … without implementing … read models" — Epic 1 retro **discarded** this update because `Server/Program.cs` then threw `NotImplementedException`. | **Verified discrepancy, now Epic-2-attributable.** `Server/Program.cs:22-43` is a real host (`AddEventStoreDomainService` + `UseEventStoreDomainService` + `AddConversationTenantAccess` + `AddDaprClient` + `AddConversationQueries`); `ConversationAggregate : EventStoreAggregate<ConversationState>`; `ConversationProjectionReadStore` persists via shared `IReadModelStore`. The "non-operative / no read models" claim is now false. | **UPDATED** — rewrote line 5 to state the host is wired onto the shared domain-service host with aggregate/query/read-model/projection/tenant-auth implemented as of Epic 2, while honestly preserving that full runtime topology (Aspire/Dapr, ServiceDefaults) remains a placeholder pending Epic 3 (AppHost is still an Admin.Web-only placeholder; `ServiceDefaultsAssemblyMarker` is still empty). No overstatement of operability. |
| 2 | `docs/projection-read-models.md` | 2.4 read-model store + 2.5 projection-seam refactor could contradict the materializer/freshness description. | **No divergence.** `ConversationProjectionMaterializer.Project(...)` is kept as the shared replay entry point (`:23-24`); the new `ConversationProjectionHandler` (`:32,98`) delegates to it. The doc describes idempotency/gap/freshness behavior, which is unchanged, and never claims *who invokes* the materializer. | **DISCARDED** — code matches doc. |
| 3 | `docs/responsibility-boundaries.md` | Architecture/ownership doc. | **No divergence** — pure ownership/boundary description; Epic 2 touched none of those surfaces. | **DISCARDED**. |
| 4 | `docs/integration-guide.md` | Adopter-facing workflow; host wiring changed. | **No divergence** — contracts preserved (empty diff); `:39` "globally runnable host" refers to the doc/sample deliverable, not a claim about the Server. | **DISCARDED**. |
| 5 | `docs/conversation-publication-events.md` | Event dedup/delivery contract. | **No divergence** — contract-level (dedup tuple, at-least-once); unchanged by the base-class/seam refactor. | **DISCARDED**. |
| 6 | `docs/adrs/0001-idempotency-contract.md` | 2.2 aggregate base-class + dead idempotency-bridge deletion. | **No divergence** — the idempotency *contract* is preserved; 2.2 deleted only a dead shim and kept aggregate behavior. | **DISCARDED** — code matches doc. |
| 7 | `docs/adrs/0002-conversation-project-assignment-ownership.md` | Authored under "Story 2.2"; assignment behavior. | **No divergence** — explicit-clear / replay / no-op semantics unchanged by the base-class refactor. | **DISCARDED**. |
| 8 | `tests/README.md` | Test-architecture list; "scaffold" / "future topology" language. | **No divergence** — "scaffold" describes the test framework; "future topology smoke checks" describes the integration project; unaffected by Epic 2 src changes. (Carried recommendation from Epic 1: add `Conformance.Tests` to the architecture list in a future deliberate docs pass — still not Epic-2-attributable.) | **DISCARDED** (recommendation only). |

**Net doc changes from this retrospective: 1 file updated** (`README.md` — line 5 corrected from "non-operative scaffold / no read models" to the actual Epic-2 wired-host state, with runtime-topology caveats preserved). All other candidates verified and discarded as code-matches-doc, because Epic 2's changes live below the altitude those docs describe and contract shapes were preserved. One recommendation (tests/README architecture list) carried forward for a future curation pass.

---

*Retrospective generated autonomously by the BMAD retrospective workflow (YOLO mode) on 2026-06-03. All decisions data-driven from sprint-status, the seven Epic 2 story files, the Epic 1 retrospective, and the epics/PRD/addendum. No live user input was solicited. Documentation verified against actual `src/` code; 1 verified discrepancy updated (README), 7 candidates discarded as code-matches-doc.*
