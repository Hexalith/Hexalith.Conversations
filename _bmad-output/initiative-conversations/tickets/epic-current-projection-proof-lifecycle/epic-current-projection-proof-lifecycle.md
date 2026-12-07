---
type: epic
title: "Current Projection-Proof Lifecycle"
parent: initiative-conversations
covers:
  - "R28"
sources:
  - "_bmad-output/initiative-conversations/prd-Conversations-2026-06-02/prd-Conversations-2026-06-02.md"
  - "_bmad-output/initiative-conversations/prd-Conversations-2026-06-02/epics.md"
companions:
  - "_bmad-output/initiative-conversations/architecture-conversations/architecture-conversations.md"
after:
  - "epic-reliable-mechanical-completion-records"
  - "epic-portable-conformance-oracle"
  - "epic-operational-projection-correctness-and-recovery"
risk: high
---

# Epic 13: Current Projection-Proof Lifecycle

## Description

Release owners receive immutable historical projection-proof validation plus one predecessor-bound current projection proof.

## Outcome

Release owners receive immutable historical projection-proof validation plus one predecessor-bound current projection proof.

## Requirements

- R1 (parent R28): Validate immutable historical projection proofs and produce one predecessor-bound current projection proof chain.

## Constraints

- Inherited initiative constraints apply: DAPR infrastructure-agnostic, simple and pragmatic, reuse existing Hexalith platform modules, FR-20/SM-C1 behavior preservation, fail-closed tenant isolation, and universal SM-C2 hot-path performance.

## Done when

- Every story entry in `tickets/tickets.toml` reaches `done` with its acceptance criteria and verification checks passing.
- All required conformance, build, and evidence gates for Epic 13 pass with zero regressions.

## Boundaries

- Scope is bounded to the stories defined for Epic 13 in `tickets/tickets.toml`; sibling epic deliverables remain owned by their respective epics.

## References

- parent — `_bmad-output/initiative-conversations/initiative-conversations.md`, section Requirements
- prd — `_bmad-output/initiative-conversations/prd-Conversations-2026-06-02/prd-Conversations-2026-06-02.md`
- epics — `_bmad-output/initiative-conversations/prd-Conversations-2026-06-02/epics.md`
- architecture — `_bmad-output/initiative-conversations/architecture-conversations/architecture-conversations.md`

## Notes

- Waits on epic-reliable-mechanical-completion-records because: mechanical completion records
- Waits on epic-portable-conformance-oracle because: portable conformance oracle
- Waits on epic-operational-projection-correctness-and-recovery because: operational projection correctness and recovery
- Decision: (2026-12-07) Cross-epic impact from Story 16.4 Migration Plan (`migration-plan-story-16-4-tenant-index-recovery.md`): Story 16.4's external gate block (EventStore `IInstallationCoverageAuthority` + Gates 1–2, Platform Dapr/Redis rollback rehearsal vs `a84aa527`, Conversations Projection `SharedProjectionEpochCoordinator` enrollment + Gates 3–5) holds Epic 16 open and blocks current-head v3 projection proof generation and closure (Stories 13.2–13.3). Owner decision (2026-12-07): keep Story 13.1 (`Exact predecessors: 7.4, 9.2`, plus Epic 7 retro item 33) gated under Epic 13's whole-epic wait on Epic 16 for now; revisit uncoupling Story 13.1 only if Story 16.5 finishes while Story 16.4 remains externally blocked.
