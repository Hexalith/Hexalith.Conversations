---
type: epic
title: "Universal Performance Restoration"
parent: initiative-conversations
covers:
  - "R27"
sources:
  - "_bmad-output/initiative-conversations/prd-Conversations-2026-06-02/prd-Conversations-2026-06-02.md"
  - "_bmad-output/initiative-conversations/prd-Conversations-2026-06-02/epics.md"
companions:
  - "_bmad-output/initiative-conversations/architecture-conversations/architecture-conversations.md"
after:
  - "epic-prd-alignment-and-preservation-reconciliation"
  - "epic-operational-projection-correctness-and-recovery"
status: in-progress
risk: high
---

# Epic 12: Universal Performance Restoration

## Description

Operators receive correctness-preserving projection performance satisfying the universal SM-C2 P95 threshold across all four hot paths.

## Outcome

Operators receive correctness-preserving projection performance satisfying the universal SM-C2 P95 threshold across all four hot paths.

## Requirements

- R1 (parent R27): Restore correctness-preserving projection hot-path performance to satisfy the universal SM-C2 P95 rule across create, append, list, and open.

## Constraints

- Inherited initiative constraints apply: DAPR infrastructure-agnostic, simple and pragmatic, reuse existing Hexalith platform modules, FR-20/SM-C1 behavior preservation, fail-closed tenant isolation, and universal SM-C2 hot-path performance.

## Done when

- Every story entry in `tickets/tickets.toml` reaches `done` with its acceptance criteria and verification checks passing.
- All required conformance, build, and evidence gates for Epic 12 pass with zero regressions.

## Boundaries

- Scope is bounded to the stories defined for Epic 12 in `tickets/tickets.toml`; sibling epic deliverables remain owned by their respective epics.

## References

- parent — `_bmad-output/initiative-conversations/initiative-conversations.md`, section Requirements
- prd — `_bmad-output/initiative-conversations/prd-Conversations-2026-06-02/prd-Conversations-2026-06-02.md`
- epics — `_bmad-output/initiative-conversations/prd-Conversations-2026-06-02/epics.md`
- architecture — `_bmad-output/initiative-conversations/architecture-conversations/architecture-conversations.md`

## Notes

- Waits on epic-prd-alignment-and-preservation-reconciliation because: platform-owned hosting
- Waits on epic-operational-projection-correctness-and-recovery because: operational projection correctness and recovery
- Decision: (2026-12-07) Cross-epic impact from Story 16.4 Migration Plan (`migration-plan-story-16-4-tenant-index-recovery.md`): baseline `08cf8cd4` removes `TenantCreated` index creation and Story 16.4's settled strategy enrolls `conversation-list` in EventStore's `IAsyncDomainSharedProjectionRebuildHandler` + `SharedProjectionEpochCoordinator` with an ADR 0005 addendum (`OQ-3`). Owner decision (2026-12-07): accept in-review Story 12.3 (`baseline_revision: f8d81ca8`, plan untouched) through normal review as a pre-16.4 optimization slice without reopening it; keep planned Story 12.4 blocked on both Story 12.3 and Story 16.4 so final four-row universal SM-C2 P95 evidence covers the enrolled `SharedProjectionEpochCoordinator` list read path.
