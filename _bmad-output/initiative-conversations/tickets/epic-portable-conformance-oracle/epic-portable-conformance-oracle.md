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
