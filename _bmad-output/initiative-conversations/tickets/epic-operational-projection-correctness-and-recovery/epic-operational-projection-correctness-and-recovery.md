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
  - "_bmad-output/initiative-conversations/tickets/epic-operational-projection-correctness-and-recovery/migration-plan-story-16-4-tenant-index-recovery/migration-plan-story-16-4-tenant-index-recovery.md"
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
- Story 16.4 containment baseline (`08cf8cd4`): affected `conversation-list` routes remain fenced at ingress (`GET /api/v1/conversations`), gateway (`/api/v1/queries/submit`), and domain `/query` (whole-route read + whole-writer fence during any overlap with `a84aa527`; write fence dropped and tenant-scoped or whole-route read fence retained after roll-forward to `08cf8cd4`) until EventStore, Conversations Projection, and Platform attach verified deployed receipts for Gates 1–5 and the Dapr/Redis rollback rehearsal against `a84aa527`.
- Story 16.4 settled architectural strategy: enroll `conversation-list` in EventStore's `IAsyncDomainSharedProjectionRebuildHandler` + `SharedProjectionEpochCoordinator` with an ADR 0005 addendum for SDK control/journal keys and SM-C2 list latency confirmation; EventStore delivers a production `IInstallationCoverageAuthority` (authoritative backing-store key scan under `EventStore:SharedProjectionSourceCapture:EnabledDomains = ["conversation"]`).
- Story 16.4 binding invariants (adopted Migration Plan): EventStore streams remain sole write authority with no read-side repair or manual index seeding (`INV-1`); zero false `Current` without deployed coverage or certified clean zero-history proof (`INV-2`); cross-tenant isolation preserved (`INV-3`); fail-closed capacity bounds at `10,000` owners / `1,000` pending intents and `SharedProjectionEpochCoordinator` journal/epoch limits (`INV-4`, scaling above `10,000` streams per tenant deferred to a separate EventStore scale story).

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
- migration-plan — `_bmad-output/initiative-conversations/tickets/epic-operational-projection-correctness-and-recovery/migration-plan-story-16-4-tenant-index-recovery/migration-plan-story-16-4-tenant-index-recovery.md`

## Notes

- Retrospective: epic-operational-projection-correctness-and-recovery-retrospective.md
- Waits on epic-reliable-mechanical-completion-records because: mechanical completion records
- Decision: (2026-12-07) Adopted the finalized Story 16.4 Migration Plan (`migration-plan-story-16-4-tenant-index-recovery.md`) as a read-only companion on Epic 16. Recorded Story 16.4 as externally blocked on EventStore (`IInstallationCoverageAuthority`, `EnabledDomains`, Gates 1–2), Platform (Dapr/Redis rollback rehearsal against `a84aa527`, fencing/receipt/soak policy), and Conversations Projection (`IAsyncDomainSharedProjectionRebuildHandler` + `SharedProjectionEpochCoordinator` enrollment, ADR 0005 addendum, SM-C2 check, Gates 3–5). Story 16.5 remains unblocked by Story 16.4 and can execute independently once Epic 7 closure is confirmed.
- Open question: (OQ-1, owner: EventStore, needed before Phase 2) Which EventStore component/package implements `IInstallationCoverageAuthority` and the provider-specific backing-store key scan for `{tenantId}:conversation:*`?
- Open question: (OQ-2, owner: Platform, needed before Phase 1 rehearsal) Where is the protected operator receipt stored, what is the post-cutover soak window duration, and does Platform have a tenant-scoped read-fence knob for post-roll-forward steady state (or will it retain the whole-route read fence until all scopes recover)?
- Open question: (OQ-3, owner: Conversations Projection, needed before Phase 2) What is the exact ADR 0005 addendum entry for `SharedProjectionEpochCoordinator`'s control/journal keys, and does the enrolled read path stay within the SM-C2 P95 budget?
- Unadopted draft run: `notes/story-16-1-planning-history-2026-11-01-before-runtime-plan.md` (`status: draft`) remains unfinished historical notes and is intentionally excluded from `companions:`.
