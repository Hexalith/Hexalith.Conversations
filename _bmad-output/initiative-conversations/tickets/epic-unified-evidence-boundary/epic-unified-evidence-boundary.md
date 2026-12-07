---
type: epic
title: "Unified Evidence Boundary"
parent: initiative-conversations
covers:
  - "R25"
sources:
  - "_bmad-output/initiative-conversations/prd-Conversations-2026-06-02/prd-Conversations-2026-06-02.md"
  - "_bmad-output/initiative-conversations/prd-Conversations-2026-06-02/epics.md"
companions:
  - "_bmad-output/initiative-conversations/architecture-conversations/architecture-conversations.md"
after:
  - "epic-reliable-mechanical-completion-records"
  - "epic-portable-conformance-oracle"
status: done
risk: high
---

# Epic 10: Unified Evidence Boundary

## Description

Reviewers receive one hardened non-shipping evidence-integrity boundary across governed workflows and frozen evidence readers.

## Outcome

Reviewers receive one hardened non-shipping evidence-integrity boundary across governed workflows and frozen evidence readers.

## Requirements

- R1 (parent R25): Enforce one hardened non-shipping evidence-integrity boundary across workflows and frozen readers.

## Constraints

- Inherited initiative constraints apply: DAPR infrastructure-agnostic, simple and pragmatic, reuse existing Hexalith platform modules, FR-20/SM-C1 behavior preservation, fail-closed tenant isolation, and universal SM-C2 hot-path performance.

## Done when

- Every story entry in `tickets/tickets.toml` reaches `done` with its acceptance criteria and verification checks passing.
- All required conformance, build, and evidence gates for Epic 10 pass with zero regressions.

## Boundaries

- Scope is bounded to the stories defined for Epic 10 in `tickets/tickets.toml`; sibling epic deliverables remain owned by their respective epics.

## References

- parent — `_bmad-output/initiative-conversations/initiative-conversations.md`, section Requirements
- prd — `_bmad-output/initiative-conversations/prd-Conversations-2026-06-02/prd-Conversations-2026-06-02.md`
- epics — `_bmad-output/initiative-conversations/prd-Conversations-2026-06-02/epics.md`
- architecture — `_bmad-output/initiative-conversations/architecture-conversations/architecture-conversations.md`

## Notes

- Retrospective: epic-unified-evidence-boundary-retrospective.md
- Waits on epic-reliable-mechanical-completion-records because: mechanical completion-record pipeline
- Waits on epic-portable-conformance-oracle because: structural portable conformance oracle
- Migration note: Preserved `status: in-progress` verbatim from v6 `sprint-status.yaml` although all tracked stories and retrospective are `done`.

## Product Owner closure decision — 2026-12-07

Decision: Close Epic 10 (`status: done`). Both **Done when** criteria are met.

- All four stories (Stories 10.1–10.4) are `done`, the [Epic 10 retrospective](epic-unified-evidence-boundary-retrospective.md) is `done` (`verdict: accepted-with-open-items` after A-3/A-4 repair), all Epic 10 retrospective action items (41–44) are `done`, and downstream Epic 11 is already closed.
