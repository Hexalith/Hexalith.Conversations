---
type: epic
title: "Preserved UX Governance"
parent: initiative-conversations
covers:
  - "R23"
sources:
  - "_bmad-output/initiative-conversations/prd-Conversations-2026-06-02/prd-Conversations-2026-06-02.md"
  - "_bmad-output/initiative-conversations/prd-Conversations-2026-06-02/epics.md"
companions:
  - "_bmad-output/initiative-conversations/architecture-conversations/architecture-conversations.md"
after:
  - "epic-reliable-mechanical-completion-records"
status: done
risk: medium
---

# Epic 8: Preserved UX Governance

## Description

Product and release owners receive deterministic zero-gap UX disposition contracts and isolated browser evidence runs without activating product UI scope.

## Outcome

Product and release owners receive deterministic zero-gap UX disposition contracts and isolated browser evidence runs without activating product UI scope.

## Requirements

- R1 (parent R23): Maintain deterministic zero-gap preserved UX dispositions (52 decisions, 28 acceptances) and isolated browser evidence runs.

## Constraints

- Inherited initiative constraints apply: DAPR infrastructure-agnostic, simple and pragmatic, reuse existing Hexalith platform modules, FR-20/SM-C1 behavior preservation, fail-closed tenant isolation, and universal SM-C2 hot-path performance.

## Done when

- Every story entry in `tickets/tickets.toml` reaches `done` with its acceptance criteria and verification checks passing.
- All required conformance, build, and evidence gates for Epic 8 pass with zero regressions.

## Boundaries

- Scope is bounded to the stories defined for Epic 8 in `tickets/tickets.toml`; sibling epic deliverables remain owned by their respective epics.

## References

- parent — `_bmad-output/initiative-conversations/initiative-conversations.md`, section Requirements
- prd — `_bmad-output/initiative-conversations/prd-Conversations-2026-06-02/prd-Conversations-2026-06-02.md`
- epics — `_bmad-output/initiative-conversations/prd-Conversations-2026-06-02/epics.md`
- architecture — `_bmad-output/initiative-conversations/architecture-conversations/architecture-conversations.md`

## Notes

- Retrospective: epic-preserved-ux-governance-retrospective.md
- Waits on epic-reliable-mechanical-completion-records because: mechanical completion-record pipeline

## Product Owner closure decision — 2026-12-08

Decision: Close Epic 8 (`status: done`) as `accepted-with-open-items`, as approved by the Product Owner. Both **Done when** criteria are met on the evidence in the [retrospective at commit `e03896ac`](epic-preserved-ux-governance-retrospective.md#acceptance-verdict).

- All three stories are `done` with accepted verification. Story 8.1 delivered the versioned disposition contract, Story 8.2 proved zero-gap coverage of 52 UX decisions and 28 acceptances, and Story 8.3 verified isolated browser runs and a reviewable baseline refresh.
- Required Epic 8 conformance, build, and evidence checks passed on the accepted records and replays. The wider October lane blocked by missing build imports was not counted as a pass. The missing literal `R1` citations in the plans are a traceability gap, not missing coverage or a failed execution check.
- Keep the remaining follow-ups open, including successor-gate compatibility checks and deferred browser manifest and refresh-patch tests. The Client API snapshot was already completed in `602f6f52` and is not reopened. This closure clears the Epic 8 dependency only. It does not activate product UI, approve the preservation manifest, or authorize release under Gate RG-15.
