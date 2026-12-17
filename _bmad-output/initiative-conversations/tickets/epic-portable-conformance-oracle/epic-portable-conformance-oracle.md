---
type: epic
title: "Portable Conformance Oracle"
parent: initiative-conversations
covers:
  - "R20"
  - "R24"
sources:
  - "_bmad-output/initiative-conversations/prd-Conversations-2026-06-02/prd-Conversations-2026-06-02.md"
  - "_bmad-output/initiative-conversations/prd-Conversations-2026-06-02/epics.md"
companions:
  - "_bmad-output/initiative-conversations/architecture-conversations/architecture-conversations.md"
after:
  - "epic-reliable-mechanical-completion-records"
status: in-progress
risk: high
---

# Epic 9: Portable Conformance Oracle

## Description

Domain authors receive a structurally tiered conformance oracle, verified published client compatibility, typed error preservation, and strict read-scope enforcement.

## Outcome

Domain authors receive a structurally tiered conformance oracle, verified published client compatibility, typed error preservation, and strict read-scope enforcement.

## Requirements

- R1 (parent R20): Behavior and contracts are provably preserved — the full release-gate conformance suite (tenant isolation, idempotency, contract validation, redaction replay, provider portability, projection freshness, governance audit-pairing) passes on the refactored module; public/adopter-facing contract shapes are unchanged (or changes explicitly approved and recorded); every removed test is justified as plumbing-only in the change record — no conformance test silently dropped.
- R2 (parent R24): Provide a structurally tiered portable conformance oracle and verify published client compatibility, typed errors, and read-scope isolation.

## Constraints

- Inherited initiative constraints apply: DAPR infrastructure-agnostic, simple and pragmatic, reuse existing Hexalith platform modules, FR-20/SM-C1 behavior preservation, fail-closed tenant isolation, and universal SM-C2 hot-path performance.

## Done when

- Every story entry in `tickets/tickets.toml` reaches `done` with its acceptance criteria and verification checks passing.
- All required conformance, build, and evidence gates for Epic 9 pass with zero regressions.
- Quality / CI records the A-1 case decisions and accepts current evidence that each retained case passed exactly once in its approved tier. External receipts support approved mappings within the FR-20 and tiering rules. Protected cases require their own passing tier results.

## Boundaries

- Scope is bounded to the stories defined for Epic 9 in `tickets/tickets.toml`; sibling epic deliverables remain owned by their respective epics.

## References

- parent — `_bmad-output/initiative-conversations/initiative-conversations.md`, section Requirements
- prd — `_bmad-output/initiative-conversations/prd-Conversations-2026-06-02/prd-Conversations-2026-06-02.md`
- epics — `_bmad-output/initiative-conversations/prd-Conversations-2026-06-02/epics.md`
- architecture — `_bmad-output/initiative-conversations/architecture-conversations/architecture-conversations.md`

## Notes

- Retrospective: epic-portable-conformance-oracle-retrospective.md
- Waits on epic-reliable-mechanical-completion-records because: mechanical completion-record pipeline
- Decision: (2026-12-07) Cross-epic impact from Story 16.4 Migration Plan (`migration-plan-story-16-4-tenant-index-recovery.md`): Story 16.4 containment (`08cf8cd4`) removed unsafe `TenantCreated` index creation, so done Story 9.3's fresh-tenant `Current` list qualification does not pass on `08cf8cd4` (manual index seeding is forbidden per `docs/integration-guide.md`). Fresh-tenant `Current` list re-qualification must run after Story 16.4 delivers certified zero-history/recovery proof before Epic 15 / RG-15 closure.
- Decision: (2026-12-17) Keep A-1, the current-tree conformance check, open. The [December 17 trace](../../../test-artifacts/trace/traceability-matrix-epic-conversations--e9.md#review-decision) and [case CSV](../../../test-artifacts/trace/missing-cases-epic-conversations--e9.csv) identify 109 missing portable cases. Run [9.6, case dispositions](tickets/story-decide-conformance-case-dispositions.md), first to settle 95 retirement proposals and one cross-project mapping. Then run [9.7, focused coverage](tickets/story-restore-focused-conformance-coverage.md), and [9.8, exact tier execution](tickets/story-verify-retained-conformance-cases-execute-exactly-once.md). Together the engineering stories cover the 13 known gaps plus any obligations Quality / CI retains. Quality / CI records the decisions and accepts the fresh passing evidence before closing A-1.
- Source conflict: The trace proposes retiring or substituting some exact IDs protected by the [Owner-approved FR-20 preservation floor](../../../../docs/release-evidence/preservation-traceability-manifest-v3-owner-approval.json). The overlap includes 71 retirement proposals, the cross-project mapping, and seven of the test gaps.
- Decision: (2026-12-17) Apply the existing FR-20 preservation rules to the audit proposals. Carry protected cases forward under their exact IDs and approved tiers. Record any proposed scope change with the preservation requirement owner while retaining the current obligation. Use the resulting coverage evidence for downstream preservation or release work through its existing acceptance rules.
