---
epic: epic-thin-authoring-template-and-authoring-cost-proof
title: 'Epic 4 Retrospective: Thin Authoring Template & Authoring-Cost Proof'
---

# Retrospective - Epic 4: Thin Authoring Template & Authoring-Cost Proof

- **Project:** Conversations
- **Epic:** 4 - *Thin Authoring Template & Authoring-Cost Proof*
- **Retrospective date:** 2026-06-26
- **Facilitator:** Amelia (Developer)
- **Mode:** Autonomous, data-driven #YOLO run. No live user input was requested or captured; Project Lead input is synthesized from sprint status, Epic 4 story files, the Epic 3 retrospective, PRD/epics/architecture context, release evidence, and implementation records.

---

## 1. Epic Summary

Epic 4 converted the completed Epics 2-3 refactor into reusable authoring evidence. It delivered the canonical domain-module authoring template, validation proof against live Conversations source, and the SM-2 minimal-module authoring-cost baseline for Epic 5.

| Metric | Result |
| --- | --- |
| Stories completed | 2 / 2 |
| FRs covered | FR-18, FR-19 |
| Primary artifacts | `docs/domain-module-authoring-template.md`, `docs/release-evidence/thin-authoring-template-validation-v1.md`, `docs/release-evidence/minimal-module-authoring-cost-sm2-baseline-v1.{json,md}` |
| Template validation | Focused documentation tests added and passed |
| SM-2 template baseline | 29 files / 468 LOC |
| Pre-initiative equivalent | 58 files / 1,460 LOC, estimated, low confidence |
| Directional reduction | 50.00% files / 67.95% LOC |
| OQ-2 status | Unconfirmed; target not declared resolved |
| Public contract-shape diff | Empty |
| Product runtime behavior | No intended runtime behavior change |

## 2. Team Participants

- Jerome - Project Lead, reviewer-of-record, and synthesized decision authority.
- Amelia - Developer / facilitator.
- Alice - Product Owner perspective, represented through PRD and epic acceptance criteria.
- Charlie - Senior Developer review perspective, represented through Story 4.1 and 4.2 review notes.
- Murat - Test architecture perspective, represented through focused documentation validation, xUnit executable fallback, and release-gate concerns.
- Winston - Architecture perspective, represented through template boundary, optional/deferred surface discipline, and Epic 5 readiness risks.
- Paige - Technical Writer perspective, represented through template clarity and validation evidence.

## 3. Epic Review Discussion

Amelia (Developer): "Epic 4 is complete by sprint status: Story 4.1 and Story 4.2 are both done, while the retrospective was still optional. I am auto-confirming Epic 4 as the retrospective target."

Alice (Product Owner): "The main product outcome landed: FR-18 and FR-19 now have concrete artifacts instead of being aspirations."

Paige (Technical Writer): "The strongest part is traceability. The template does not just describe desired architecture; the validation note maps each checklist row to live Conversations source or release evidence."

Charlie (Senior Dev): "The team kept the most important guardrail: optional and deferred surfaces stayed optional. `Admin.Web`, FrontComposer trust components, publication subscribers, governance workflows, and FR-16 public DTO metadata did not leak into the minimal SM-2 count."

Murat (Test Architect): "Quality evidence is focused and useful. Story 4.1 added drift checks for the template, and Story 4.2 added JSON/Markdown consistency checks for the SM-2 artifact."

Jerome (Project Lead): "The project needs Epic 5 to treat the SM-2 comparison honestly. The baseline is accepted; the pre-initiative equivalent is still an estimate."

## 4. What Went Well

### The template is grounded in implementation

Story 4.1 did not invent a future Hexalith module shape. It validated the template against the actual post-refactor Conversations code:

- shared host through `AddEventStoreDomainService(...)` and `UseEventStoreDomainService()`,
- aggregate base through `EventStoreAggregate<ConversationState>`,
- query/cursor through `IDomainQueryHandler`, `AddEventStoreQueryCursorCodec(...)`, `QueryCursorScope`, and domain bounds,
- read model through `AddEventStoreReadModelStore()`, `IReadModelStore`, and `ReadModelWritePolicy`,
- projection through `IDomainProjectionHandler` delegation into the domain materializer,
- tenant access through the Commons tenant-access registration and Conversations-safe denial vocabulary,
- client, Aspire/Dapr, ServiceDefaults, serialization, telemetry, and testing/evidence through their live anchors.

### Optional and deferred boundaries held

Epic 3 warned that Epic 4 could overclaim the template. Epic 4 avoided that:

- FR-16 command/event metadata stayed optional instead of becoming mandatory public DTO coupling.
- `Admin.Web` and FrontComposer trust surfaces stayed outside the minimal skeleton.
- Governance workflows, publication subscribers, and operator UI were excluded unless a domain explicitly needs them.
- ServiceDefaults and Testing were counted only if present.

### SM-2 evidence is machine-readable

Story 4.2 created a JSON artifact that Epic 5 can consume without prose parsing. It exposes stable fields for `templateMinimal`, `preInitiativeEquivalent`, `comparison`, `oq2Status`, `measurementDate`, and source references. That directly prepares Story 5.3.

### Measurement honesty improved

The artifact records the 29-file / 468-LOC template minimal baseline as accepted, but labels the pre-initiative equivalent as estimated and low confidence. It computes reduction percentages from stated values without claiming OQ-2 is closed.

### Test fallback became operational practice

Both stories used the xUnit v3 executable fallback when VSTest socket creation was blocked. Story 4.2 made that guidance explicit in its story notes and recorded the environment-limited Admin Web lane without misclassifying it as a product regression.

## 5. Challenges and Growth Areas

### Stale verification metadata recurred

The Epic 3 retrospective called out stale final story records. Epic 4 repeated the pattern:

- Story 4.1 review corrected focused/full contracts test counts.
- Story 4.2 review corrected focused validator and Contracts suite counts.

The reviews caught and fixed the issue, but review is still compensating for a workflow gap.

### The SM-2 baseline is manifest-only

Story 4.2 chose a logical manifest instead of compiling a throwaway module. This was allowed by the story and disclosed clearly, but Epic 5 must not overstate it as proof of a compiled new-module skeleton.

### An evidence-only story still needed one integration guard repair

Story 4.2 updated `tests/Hexalith.Conversations.IntegrationTests/ScaffoldSmokeTest.cs` because its exact project-reference expectations had become stale after Epic 3 promotions. The review accepted this as justified, but it shows final attestation depends on keeping scaffold/reference guards aligned with actual project files.

### Prior technical carry-forwards remain unresolved

Epic 4 was documentation/evidence scope, so it did not close:

- the projection read-store population decision,
- the retained `Conformance.Tests -> Server` reference,
- the final removed-test ledger reconciliation,
- OQ-2 numeric target confirmation,
- OQ-5 hot-path performance budget.

Those are Epic 5 readiness risks, not Epic 4 failures.

## 6. Previous Retrospective Follow-through

| Item | Epic 3 commitment | Epic 4 result |
| --- | --- | --- |
| A1 | Make final story record generation mechanical | Not addressed. Stale verification counts recurred in both Epic 4 stories. |
| A2 | Add a blocking submodule promotion completion gate | Not exercised. Epic 4 did not promote submodule code; the gate still needs implementation before any future promotion work. |
| A3 | Document the VSTest fallback | In progress. Story 4.2 documented and used the fallback, but there is still no central reusable workflow/runbook update. |
| A4 | Resolve or explicitly defer read-store population | Not addressed. Carry to Epic 5. |
| A5 | Reconcile retained `Conformance.Tests -> Server` reference | Not addressed. Carry to Epic 5 ledger work. |
| A6 | Keep EventStore metadata optional in the template | Completed. Story 4.1 AC-6 and both template docs preserve the optional/deferred disposition. |
| A7 | Complete Story 4.1 review with optional/deferred attention | Completed. Review approved and specifically validated optional/deferred surfaces. |
| A8 | Execute Story 4.2 against the accepted Story 4.1 boundary | Completed. The SM-2 artifact used the accepted included/excluded categories and did not add optional surfaces. |

## 7. Key Lessons

1. **A template is only useful if every instruction maps to live source.** Story 4.1's validation table is the right durable shape.

2. **Measurement artifacts need both machine fields and human caveats.** Story 4.2 gives Epic 5 structured fields while preserving the OQ-2 limitation in prose.

3. **Low-confidence estimates can be valuable if they are labeled.** The pre-initiative equivalent supports directional comparison but cannot close the target decision alone.

4. **Documentation stories still need adversarial review.** Both stories had non-code evidence drift that review corrected.

5. **Exact scaffold/reference tests are useful but require upkeep.** Story 4.2 exposed stale integration expectations left by earlier promotion work.

## 8. Next Epic Preview

Epic 5 is the behavior-preservation attestation and sign-off epic:

- Story 5.1 runs final full-module conformance and consolidates public contract-shape diff evidence.
- Story 5.2 reconciles removed-test justifications against the FR-20 ledger.
- Story 5.3 assembles success metrics and the signable attestation.

Dependencies from Epic 4 into Epic 5:

- Story 5.3 should consume `minimal-module-authoring-cost-sm2-baseline-v1.json` directly for SM-2.
- Story 5.3 must preserve `oq2Status: unconfirmed` unless a separate approved target decision closes OQ-2.
- Story 5.1 and 5.3 should cite the template and validation docs as evidence that FR-18 and FR-19 are complete.
- Story 5.2 and 5.3 should treat the repeated stale-count fixes as evidence that final record generation needs a mechanical check before attestation.

No Epic 5 plan-invalidating discovery was found. The main risk is attestation overclaiming, especially around OQ-2 and manifest-only measurement proof.

## 9. Significant Discovery Check

Significant discoveries were detected, but they do not require changing Epic 5's story structure. They require stricter wording and acceptance evidence inside Epic 5:

| Discovery | Impact |
| --- | --- |
| SM-2 comparison is directional, not target-closing | Story 5.3 must not claim OQ-2 is resolved from a low-confidence estimate. |
| Story final records still drift | Story 5.1-5.3 should mechanically derive final verification summaries before status changes. |
| Scaffold reference expectations can lag promoted project references | Final attestation should verify exact project-reference guards against live `.csproj` files. |
| Projection read-store population remains a carry-forward | Epic 5 needs an explicit proof or accepted deferral before sign-off. |

## 10. Action Items

| # | Action | Owner | Done-when |
| --- | --- | --- | --- |
| A1 | Add a mechanical final-record check for Epic 5 story completion that verifies test counts, file lists, changed docs/evidence, and public-contract-shape diff state from the final working tree. | Dev workflow | Epic 5 reviews no longer correct stale verification counts or missing file-list entries. |
| A2 | Promote the xUnit v3 executable fallback from story-local notes into reusable test workflow guidance. | Test workflow | Story records can cite one canonical fallback rule when VSTest socket creation is blocked. |
| A3 | Resolve OQ-2 or explicitly record it as unresolved in Story 5.3 before interpreting SM-1 or SM-2 target status. | Product / Release owner | The success-metric report distinguishes accepted measurements from target confirmation. |
| A4 | Consume `minimal-module-authoring-cost-sm2-baseline-v1.json` directly in the Story 5.3 success-metric report. | Release owner | SM-2 values in the report match the JSON artifact exactly. |
| A5 | Prove or explicitly defer the projection read-store population gap before final attestation. | Developer / Architect | Story 5 evidence either proves the production projection-write path or records an accepted deferral. |
| A6 | Reconcile exact scaffold/project-reference guards against live project files as part of final attestation. | Developer / Quality | Scaffold guard expectations match current `.csproj` references without stale Epic 3 assumptions. |
| A7 | Reconcile the retained `Conformance.Tests -> Server` reference during Story 5.2 ledger work. | Developer / Quality | The ledger either removes the dependency or records an approved reason it remains. |

## 11. Readiness Assessment

| Dimension | Assessment |
| --- | --- |
| Story completion | Complete: both Epic 4 stories are `done`. |
| Template readiness | Strong: template and validation note are grounded in live source and evidence. |
| SM-2 readiness | Good for baseline reporting; not sufficient to close OQ-2 by itself. |
| Behavior preservation | Strong for Epic 4 scope: docs/evidence only, public contract-shape diff empty, focused tests green. |
| Documentation integrity | Strong for authored artifacts; process still needs mechanical final-record checks. |
| Next epic readiness | Adequate with action items A1-A7 carried into Epic 5. |

## 12. Commitments

- Treat Epic 4 artifacts as accepted inputs to Epic 5, not as substitutes for Epic 5 attestation.
- Keep OQ-2 honest until an approved decision closes the target question.
- Do not overstate manifest-only SM-2 measurement as a compiled throwaway-module proof.
- Require mechanical final evidence checks before Story 5 status changes.
- Resolve or explicitly defer remaining Epic 2/Epic 3 technical carry-forwards before final sign-off.

---

Retrospective generated by the BMAD retrospective workflow for Epic 4.
