---
type: epic
title: "Operational Projection Correctness And Recovery"
parent: initiative-conversations
covers:
  - "R31"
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

# Epic 16: Operational Projection Correctness And Recovery

## Description

Operators and authorized callers receive durable event-fed tenant authorization, deterministic replay time, truthful missing/legacy index recovery, and supported-host freshness telemetry.

## Outcome

Operators and authorized callers receive durable event-fed tenant authorization, deterministic replay time, truthful missing/legacy index recovery, and supported-host freshness telemetry.

## Requirements

- R1 (parent R31): Deliver durable tenant-access projection state, deterministic replay time, truthful missing/legacy index recovery, AppHost reconciliation diagnostics, and supported-host freshness telemetry.

## Constraints

- Inherited initiative constraints apply: DAPR infrastructure-agnostic, simple and pragmatic, reuse existing Hexalith platform modules, FR-20/SM-C1 behavior preservation, fail-closed tenant isolation, and universal SM-C2 hot-path performance.

## Done when

- Every story entry in `tickets/tickets.toml` reaches `done` with its acceptance criteria and verification checks passing.
- All required conformance, build, and evidence gates for Epic 16 pass with zero regressions.

## Boundaries

- Scope is bounded to the stories defined for Epic 16 in `tickets/tickets.toml`; sibling epic deliverables remain owned by their respective epics.

## References

- parent — `_bmad-output/initiative-conversations/initiative-conversations.md`, section Requirements
- prd — `_bmad-output/initiative-conversations/prd-Conversations-2026-06-02/prd-Conversations-2026-06-02.md`
- epics — `_bmad-output/initiative-conversations/prd-Conversations-2026-06-02/epics.md`
- architecture — `_bmad-output/initiative-conversations/architecture-conversations/architecture-conversations.md`

## Notes

- Retrospective: epic-operational-projection-correctness-and-recovery-retrospective.md
- Waits on epic-reliable-mechanical-completion-records because: mechanical completion records
