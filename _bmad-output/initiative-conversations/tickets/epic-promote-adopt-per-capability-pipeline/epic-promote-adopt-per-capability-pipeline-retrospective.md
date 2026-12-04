---
epic: epic-promote-adopt-per-capability-pipeline
title: 'Epic 3 Retrospective: Promote -> Adopt (Per-Capability Pipeline)'
---

# Retrospective - Epic 3: Promote -> Adopt (per-capability pipeline)

- **Project:** Conversations
- **Epic:** 3 - *Promote -> Adopt (per-capability pipeline)*
- **Retrospective date:** 2026-06-24
- **Facilitator:** Amelia (Developer)
- **Mode:** Autonomous, data-driven. No live user input was captured; findings are derived from sprint status, Epic 3 story files, the Epic 2 retrospective, Epic 4 planning/story context, and release evidence.

---

## 1. Epic Summary

Epic 3 completed the promotion pipeline that Epic 2 prepared. The team moved repeated boilerplate into shared technical-module surfaces, adopted those surfaces back into Conversations, and kept the behavior-preservation gates green.

| Metric | Result |
| --- | --- |
| Stories completed | 7 / 7 |
| FRs covered | FR-10, FR-11, FR-12, FR-13, FR-14, FR-15, FR-16 conditional, FR-17 adoption steps |
| Final conformance evidence | 361 passing conformance tests |
| Public contract-shape diff | Empty throughout the epic |
| Shared surfaces promoted | Commons.Http, Commons.TenantAccess, Commons.Diagnostics, Commons.ServiceDefaults, Commons.Aspire, Commons.Publication, Commons.Serialization, EventStore command/event metadata |
| Main adoption pattern | Thin facades and adapters, not public contract reshaping |
| Production incidents | None recorded |

## 2. Team Participants

- Jerome - Project Lead and reviewer-of-record in story records
- Amelia - Developer / facilitator
- Charlie - Senior Developer review role represented by autonomous adversarial reviews
- Murat - Test architecture concerns represented through conformance, release-gate, and direct xUnit evidence
- Winston - Architecture concerns represented through landing-zone, submodule, and boundary decisions
- Paige - Documentation concerns represented through runbook and Story 4.1 handoff evidence

## 3. What Went Well

### Promotion pipeline became real

Epic 3 proved the pipeline across multiple capability types:

- Story 3.1 established the promote -> test -> adopt -> delete-or-facade -> conformance -> sibling proof -> submodule commit -> root gitlink pattern.
- Stories 3.2 through 3.6 repeated the pattern across tenant access, telemetry, ServiceDefaults, Aspire/Dapr hosting, publication, and serialization.
- Story 3.7 used the same discipline to build only the safe EventStore metadata subset and defer unsafe Conversations DTO adoption.

This was a meaningful step up from Epic 2. Epic 2 mostly consumed existing platform surface; Epic 3 changed shared modules while preserving dependent behavior.

### Behavior preservation held

Every story kept the public contract-shape diff empty. Conformance reached 361 and stayed stable from Story 3.3 onward. The strongest examples:

- Story 3.2 preserved fail-closed tenant access through a shared neutral evaluator plus Conversations-owned denial vocabulary.
- Story 3.3 preserved all seven metric counters, meter name, dimension keys, boolean tokens, lowercase enum tokens, and safe log event names.
- Story 3.4 preserved the existing ServiceDefaults runtime path through EventStore DomainService and avoided double registration.
- Story 3.6 preserved the 13 public event names and exact-before-suffix projection type lookup.
- Story 3.7 refused to reshape public DTOs for metadata adoption.

### Thin facades were the right compromise

The team repeatedly chose to delete duplicated mechanics while preserving stable domain entrypoints:

- `AddHexalithConversationsClient` stayed as a thin facade over the shared HTTP registration helper.
- Tenant access kept Conversations decision, requirement, denial, guard, and signal vocabulary over the shared evaluator.
- Telemetry emitters became wrappers over Commons diagnostics while retaining the Conversations metric contract.
- Serialization reduced ruleless converter skeletons to adapters over Commons while keeping prefixed identifier converters local.

That decision avoided unnecessary consumer churn and protected NFR6.

### Explicit deferral beat forced implementation

Story 3.7 is a positive example, not a failure. EventStore gained additive command/event metadata support, but Conversations public DTO adoption was deferred because it would have violated one or more stop conditions:

- public PascalCase command/event vocabularies must remain separate from EventStore kebab-case routing metadata,
- `CreateConversationCommand` must not grow a public aggregate identity,
- `Hexalith.Conversations.Contracts` must stay free of EventStore infrastructure coupling,
- public contract shape must remain unchanged.

The story recorded the deferral honestly instead of manufacturing a marker interface adoption that removed no real boilerplate.

### Reviews caught real release risks

The senior reviews repeatedly found uncommitted submodule changes, stale file lists, stale counts, or green-claim gaps before they became release evidence:

- Story 3.1 corrected a false Commons gitlink claim.
- Story 3.3 resolved an uncommitted Commons diagnostics promotion before final status.
- Story 3.4 fixed a red Commons ServiceDefaults test commit and a flaky meter-listener test.
- Story 3.6 committed review-hardening tests that had been left dirty in Commons and the umbrella.
- Story 3.7 committed uncommitted EventStore resolver test coverage and corrected the client test count.

This is strong evidence that adversarial review remained necessary and valuable.

## 4. Challenges and Growth Areas

### Finalization mechanics still rely too much on review

Epic 2's biggest process lesson was that story records and file lists drift if they are not generated from the final gate outputs. Epic 3 improved the discipline but did not eliminate the failure mode. Review still had to correct:

- stale test counts,
- incomplete File Lists,
- uncommitted submodule tests,
- root gitlink mismatch or ambiguity,
- outdated Completion Notes.

The core issue is unchanged: the workflow still permits a story to claim finality before the final source, submodule, and evidence state are mechanically verified.

### Submodule mechanics remained the primary operational hazard

Epic 3 intentionally touched Commons and EventStore. That was the point of the epic, but it exposed the same pattern repeatedly:

- submodule commits existed but root gitlinks lagged,
- root gitlinks were bumped in the working tree but not yet captured in the story commit,
- review-hardening tests were added after a submodule commit and initially left dirty,
- story text claimed a clean state that did not match `git status`.

The runbook helped, but the gate needs to be blocking and mechanical.

### VSTest execution was often unavailable in the sandbox

Several stories could not execute `dotnet test` through the usual VSTest path because local socket or named-pipe creation was blocked. The team documented this and used compiled xUnit v3 executables as the execution gate. That workaround was consistent and transparent, but the fallback should be made explicit in the test guidance so future records do not look like partial validation.

### Some shared surfaces now need real consumers

Story 3.7 added EventStore command/event metadata resolvers, but review noted they currently have tests and no production consumer. That is acceptable for a conditional FR-16 platform surface, but it should not quietly become permanent unused platform API.

### One Epic 2 technical thread is still not fully closed

The Epic 2 retro carried a high-priority read-store population concern. Epic 3 did not clearly close it. Story 3.5 promoted publication mechanics and modeled the AppHost, and Story 4.1 documents read-model/write-policy adoption, but the retrospective evidence does not prove that the projection write path is fully exercised by a production projection flow. This needs an explicit decision before final attestation.

## 5. Previous Retrospective Follow-through

Epic 2 committed process, technical, and team actions for Epic 3. Follow-through was mixed.

| Item | Epic 2 commitment | Epic 3 result |
| --- | --- | --- |
| P1 | Mechanize Dev Agent Record count/file-list generation | Not fully addressed. Review still corrected stale counts and File Lists in multiple stories. |
| P2 | Add submodule-gitlink verification gate | Partially addressed. Stories inspected gitlinks and avoided recursive submodules, but review still found dirty submodules and pointer finalization gaps. |
| P3 | Verify consume/promote target exists during story authoring | Mostly addressed. Landing zones and scope splits were explicit; Story 3.7 used stop conditions instead of forcing unsafe adoption. |
| T1 | Assign and resolve read-store population gap | Not clearly addressed. Carry forward as a final-attestation risk. |
| T2 | Complete `Conformance.Tests -> Server` retarget by Story 3.3 | Reframed honestly. Story 3.3 retained the reference and ledgered exact remaining live coupling instead of claiming closure. |
| T3/T4 | Visibility and write-generation follow-ups around read-store work | No clear closure evidence. Carry forward with T1. |
| T5 | Evaluate `ConversationReplayVerifier` apply-switch promotion | No clear closure evidence. Low priority unless Epic 5 ledger reconciliation requires it. |
| A1 | Fault-injection proves behavior is pinned | Held. Story reviews repeatedly verified behavior by tests and focused regressions. |
| A2 | No plumbing-only test removed without FR-20 ledger entry | Held. Ledger discipline remained visible. |
| A3 | Reclassifications go through append-only procedure | Held where scope changed; Story 3.6 explicitly avoided mutating frozen inventory. |
| A4 | Discipline-dependent process actions must be mechanized | Not yet achieved. The recurring metadata/submodule corrections show this remains open. |
| A5 | Promote stories prove NFR6 and submodule mechanics | Held with caveats. Gates were green, but review often had to complete final mechanics. |

## 6. Key Lessons

1. **Thin adapters are the safest way to extract shared mechanics from a pre-release domain module.** They removed boilerplate while preserving domain vocabulary and public entrypoints.

2. **A runbook is not a gate.** The promote/adopt runbook improved behavior, but story completion still needs a mechanical check for dirty submodules, root gitlink state, file-list drift, and final test counts.

3. **Conditional requirements need explicit stop conditions.** Story 3.7 succeeded because it named the exact public-contract hazards before implementation and stopped at the safe subset.

4. **Source-generated serialization and polymorphic lookup need contract-shape discipline.** Story 3.6 showed that shared helpers can remove ceremony without forcing contracts into platform-specific interfaces.

5. **Review-hardening tests must be committed as part of the same completion boundary.** Several stories had correct review additions that were initially left outside the committed submodule or umbrella state.

## 7. Next Epic Preview

Epic 4 is already in progress.

- Story 4.1 is in review and creates the thin authoring template plus validation evidence.
- Story 4.2 remains backlog and must measure the minimal-module authoring cost against the Story 4.1 boundary.

Dependencies from Epic 3 into Epic 4:

- The template must describe live post-refactor Conversations, not the desired future state.
- FR-16 public DTO metadata adoption must stay optional/deferred, not a mandatory template step.
- `Admin.Web` and FrontComposer surfaces must remain optional unless a domain needs operator UI.
- The SM-2 measurement boundary must exclude optional surfaces and include only the minimal valid domain-module skeleton categories.
- Story 4.2 should reuse the validation anchors from Story 4.1 rather than redefining scope.

No plan-invalidating discovery was found for Epic 4. The main risk is overclaiming the template, especially around read-model population and optional metadata/UI surfaces.

## 8. Action Items

| # | Action | Owner | Done-when |
| --- | --- | --- | --- |
| A1 | Make final story record generation mechanical: final test counts, File List, submodule state, and root gitlink state must be generated or checked from the final working tree. | Dev workflow | Reviews stop finding stale counts, missing files, or dirty submodule evidence. |
| A2 | Add a blocking completion gate for submodule promotions: submodule commit, pushed/available commit where required, clean submodule worktree, and root gitlink captured in the umbrella commit. | Dev workflow | A story cannot move to `done` with submodule work only described in prose. |
| A3 | Document the approved VSTest fallback: when sandbox socket creation blocks `dotnet test`, build the project and run the compiled xUnit v3 executable, recording both facts. | Test workflow | Future story records use the same wording and evidence shape. |
| A4 | Resolve or explicitly defer the read-store population gap with evidence. | Developer / Architect | A production projection-write path is proven, or Epic 5 records an explicit accepted deferral. |
| A5 | Reconcile the retained `Conformance.Tests -> Server` reference in Epic 5. | Developer / Quality | The ledger either removes the dependency or records a signed reason it remains. |
| A6 | Keep EventStore command/event metadata resolvers out of the mandatory template until a production consumer exists. | Architect / EventStore owner | Story 4.1 and 4.2 do not present resolver adoption as a required new-module step. |
| A7 | Complete Story 4.1 review with special attention to optional/deferred surfaces and read-model wording. | Tech writer / Reviewer | Template validation does not overstate current runtime guarantees. |
| A8 | Execute Story 4.2 against the Story 4.1 measurement boundary without adding optional UI, metadata, or governance surfaces into the minimal count. | Developer / Release owner | SM-2 is traceable to the accepted template boundary. |

## 9. Readiness Assessment

| Dimension | Assessment |
| --- | --- |
| Story completion | Complete: all 7 Epic 3 stories are `done`. |
| Behavior preservation | Strong: conformance stayed green and public contract-shape diff stayed empty. |
| Shared-module promotion | Strong but operationally sensitive: all promotions landed, but submodule finalization required review pressure. |
| Documentation readiness | Improving: runbook and Story 4.1 template evidence are in place or in review. |
| Technical health | Solid for promoted mechanics; read-store population and retained conformance coupling need explicit closure or deferral. |
| Next epic readiness | Adequate: Epic 4 can proceed, with action items A7 and A8 guarding against overclaiming. |

## 10. Significant Discovery Check

No significant discovery requires changing Epic 4 direction. Epic 4 remains the right follow-on: turn the post-refactor module into a template, then measure minimal authoring cost.

The important discoveries are process and attestation risks, not Epic 4 scope changes:

- completion evidence still needs mechanical enforcement,
- submodule promotion finalization needs a blocking gate,
- read-store population status must be clarified before final sign-off,
- FR-16 metadata should remain optional until it has a real production consumer.

## 11. Commitments

- Carry A1 and A2 as process gates into remaining Epic 4 and Epic 5 work.
- Treat A4 and A5 as Epic 5 attestation blockers unless they are explicitly resolved earlier.
- Keep Story 4.2 measurement scoped to the accepted Story 4.1 minimal boundary.
- Do not promote optional surfaces into mandatory template requirements without explicit product/architecture approval.

---

Retrospective generated by the BMAD retrospective workflow for Epic 3.
