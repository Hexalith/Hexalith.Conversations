---
type: epic
title: "PRD Alignment And Preservation Reconciliation"
parent: initiative-conversations
covers:
  - "R20"
  - "R21"
sources:
  - "_bmad-output/initiative-conversations/prd-Conversations-2026-06-02/prd-Conversations-2026-06-02.md"
  - "_bmad-output/initiative-conversations/prd-Conversations-2026-06-02/epics.md"
companions:
  - "_bmad-output/initiative-conversations/architecture-conversations/architecture-conversations.md"
after:
  - "epic-behavior-preservation-attestation-and-sign-off"
status: done
risk: high
---

# Epic 6: PRD Alignment And Preservation Reconciliation

## Description

Planning authority, platform-owned hosting migration, and submodule-promotion completion gates are aligned with the preservation contract.

## Outcome

Planning authority, platform-owned hosting migration, and submodule-promotion completion gates are aligned with the preservation contract.

## Requirements

- R1 (parent R20): Behavior and contracts are provably preserved — the full release-gate conformance suite (tenant isolation, idempotency, contract validation, redaction replay, provider portability, projection freshness, governance audit-pairing) passes on the refactored module; public/adopter-facing contract shapes are unchanged (or changes explicitly approved and recorded); every removed test is justified as plumbing-only in the change record — no conformance test silently dropped.
- R2 (parent R21): Rebaseline planning authority onto platform-owned hosting and mechanically block incomplete submodule promotions.

## Constraints

- Inherited initiative constraints apply: DAPR infrastructure-agnostic, simple and pragmatic, reuse existing Hexalith platform modules, FR-20/SM-C1 behavior preservation, fail-closed tenant isolation, and universal SM-C2 hot-path performance.

## Done when

- Every story entry in `tickets/tickets.toml` reaches `done` with its acceptance criteria and verification checks passing.
- All required conformance, build, and evidence gates for Epic 6 pass with zero regressions.

## Boundaries

- Scope is bounded to the stories defined for Epic 6 in `tickets/tickets.toml`; sibling epic deliverables remain owned by their respective epics.

## References

- parent — `_bmad-output/initiative-conversations/initiative-conversations.md`, section Requirements
- prd — `_bmad-output/initiative-conversations/prd-Conversations-2026-06-02/prd-Conversations-2026-06-02.md`
- epics — `_bmad-output/initiative-conversations/prd-Conversations-2026-06-02/epics.md`
- architecture — `_bmad-output/initiative-conversations/architecture-conversations/architecture-conversations.md`

## Notes

- Retrospective: epic-prd-alignment-and-preservation-reconciliation-retrospective.md
- Waits on epic-behavior-preservation-attestation-and-sign-off because: initial behavior-preservation attestation baseline
