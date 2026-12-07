---
type: epic
title: "Superseding Release Attestation"
parent: initiative-conversations
covers:
  - "R20"
  - "R30"
sources:
  - "_bmad-output/initiative-conversations/prd-Conversations-2026-06-02/prd-Conversations-2026-06-02.md"
  - "_bmad-output/initiative-conversations/prd-Conversations-2026-06-02/epics.md"
companions:
  - "_bmad-output/initiative-conversations/architecture-conversations/architecture-conversations.md"
after:
  - "epic-reliable-mechanical-completion-records"
  - "epic-preserved-ux-governance"
  - "epic-portable-conformance-oracle"
  - "epic-unified-evidence-boundary"
  - "epic-thin-module-authoring-proof"
  - "epic-universal-performance-restoration"
  - "epic-current-projection-proof-lifecycle"
  - "epic-complete-preservation-manifest"
  - "epic-operational-projection-correctness-and-recovery"
risk: high
---

# Epic 15: Superseding Release Attestation

## Description

Release owners receive bounded full revalidation evidence and a signable additive superseding attestation feeding Gate RG-15.

## Outcome

Release owners receive bounded full revalidation evidence and a signable additive superseding attestation feeding Gate RG-15.

## Requirements

- R1 (parent R20): Behavior and contracts are provably preserved — the full release-gate conformance suite (tenant isolation, idempotency, contract validation, redaction replay, provider portability, projection freshness, governance audit-pairing) passes on the refactored module; public/adopter-facing contract shapes are unchanged (or changes explicitly approved and recorded); every removed test is justified as plumbing-only in the change record — no conformance test silently dropped.
- R2 (parent R30): Revalidate all preservation, topology, correctness, and metric gates and generate the signable superseding release attestation for Gate RG-15.

## Constraints

- Inherited initiative constraints apply: DAPR infrastructure-agnostic, simple and pragmatic, reuse existing Hexalith platform modules, FR-20/SM-C1 behavior preservation, fail-closed tenant isolation, and universal SM-C2 hot-path performance.

## Done when

- Every story entry in `tickets/tickets.toml` reaches `done` with its acceptance criteria and verification checks passing.
- All required conformance, build, and evidence gates for Epic 15 pass with zero regressions.

## Boundaries

- Scope is bounded to the stories defined for Epic 15 in `tickets/tickets.toml`; sibling epic deliverables remain owned by their respective epics.

## References

- parent — `_bmad-output/initiative-conversations/initiative-conversations.md`, section Requirements
- prd — `_bmad-output/initiative-conversations/prd-Conversations-2026-06-02/prd-Conversations-2026-06-02.md`
- epics — `_bmad-output/initiative-conversations/prd-Conversations-2026-06-02/epics.md`
- architecture — `_bmad-output/initiative-conversations/architecture-conversations/architecture-conversations.md`

## Notes

- Waits on epic-reliable-mechanical-completion-records because: mechanical completion records
- Waits on epic-preserved-ux-governance because: preserved UX governance
- Waits on epic-portable-conformance-oracle because: portable conformance oracle
- Waits on epic-unified-evidence-boundary because: unified evidence boundary
- Waits on epic-thin-module-authoring-proof because: thin-module authoring proof
- Waits on epic-universal-performance-restoration because: universal performance restoration
- Waits on epic-current-projection-proof-lifecycle because: current projection-proof lifecycle
- Waits on epic-complete-preservation-manifest because: complete preservation manifest
- Waits on epic-operational-projection-correctness-and-recovery because: operational projection correctness and recovery
- Decision: (2026-12-07) Cross-epic impact from Story 16.4 Migration Plan (`migration-plan-story-16-4-tenant-index-recovery.md`): Story 16.4's external gate block holds Epic 15 (Stories 15.1–15.2) and Gate RG-15 blocked directly (Story 16.4 open, affected list routes fenced, and Story 9.3 fresh-tenant `Current` packaged-client qualification blocked on `08cf8cd4` with manual index seeding forbidden) and transitively via Epics 12, 13, 14, and Story 16.5.
