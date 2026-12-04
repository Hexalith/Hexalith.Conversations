---
type: epic
title: "Boilerplate Baseline & Behavior-Preservation Oracle"
parent: initiative-conversations
covers:
  - "R1"
  - "R2"
  - "R20"
sources:
  - "_bmad-output/initiative-conversations/prd-Conversations-2026-06-02/prd-Conversations-2026-06-02.md"
  - "_bmad-output/initiative-conversations/prd-Conversations-2026-06-02/epics.md"
companions:
  - "_bmad-output/initiative-conversations/architecture-conversations/architecture-conversations.md"
after: []
status: done
risk: high
---

# Epic 1: Boilerplate Baseline & Behavior-Preservation Oracle

## Description

Maintainers establish a trusted conformance oracle, public contract snapshot, and accepted Consume/Promote/Keep boilerplate classification spine before refactoring.

## Outcome

Maintainers establish a trusted conformance oracle, public contract snapshot, and accepted Consume/Promote/Keep boilerplate classification spine before refactoring.

## Requirements

- R1 (parent R1): Canonical boilerplate inventory exists and is accepted — a single maintained artifact lists every `Hexalith.Conversations.*` source area with exactly one Consume/Promote/Keep classification, evidence (file paths, approximate LOC), and (for Consume/Promote) the target technical-module capability; the baseline plumbing-LOC figure for SM-1 is derived from it and recorded.
- R2 (parent R2): Classification disagreements are resolvable, not silent — any Consume/Promote/Keep call can be challenged and the resolution recorded with rationale; no area is left unclassified or dual-classified at acceptance; reclassifications after acceptance carry a logged rationale.
- R3 (parent R20): Behavior and contracts are provably preserved — the full release-gate conformance suite (tenant isolation, idempotency, contract validation, redaction replay, provider portability, projection freshness, governance audit-pairing) passes on the refactored module; public/adopter-facing contract shapes are unchanged (or changes explicitly approved and recorded); every removed test is justified as plumbing-only in the change record — no conformance test silently dropped.

## Constraints

- Inherited initiative constraints apply: DAPR infrastructure-agnostic, simple and pragmatic, reuse existing Hexalith platform modules, FR-20/SM-C1 behavior preservation, fail-closed tenant isolation, and universal SM-C2 hot-path performance.

## Done when

- Every story entry in `tickets/tickets.toml` reaches `done` with its acceptance criteria and verification checks passing.
- All required conformance, build, and evidence gates for Epic 1 pass with zero regressions.

## Boundaries

- Scope is bounded to the stories defined for Epic 1 in `tickets/tickets.toml`; sibling epic deliverables remain owned by their respective epics.

## References

- parent — `_bmad-output/initiative-conversations/initiative-conversations.md`, section Requirements
- prd — `_bmad-output/initiative-conversations/prd-Conversations-2026-06-02/prd-Conversations-2026-06-02.md`
- epics — `_bmad-output/initiative-conversations/prd-Conversations-2026-06-02/epics.md`
- architecture — `_bmad-output/initiative-conversations/architecture-conversations/architecture-conversations.md`

## Notes

- Retrospective: epic-boilerplate-baseline-and-behavior-preservation-oracle-retrospective.md
