---
type: epic
title: "Thin Authoring Template & Authoring-Cost Proof"
parent: initiative-conversations
covers:
  - "R18"
  - "R19"
sources:
  - "_bmad-output/initiative-conversations/prd-Conversations-2026-06-02/prd-Conversations-2026-06-02.md"
  - "_bmad-output/initiative-conversations/prd-Conversations-2026-06-02/epics.md"
companions:
  - "_bmad-output/initiative-conversations/architecture-conversations/architecture-conversations.md"
after:
  - "epic-promote-adopt-per-capability-pipeline"
status: done
risk: medium
---

# Epic 4: Thin Authoring Template & Authoring-Cost Proof

## Description

Module authors receive a documented thin authoring template validated against post-refactor Conversations and a measured SM-2 minimal-module baseline.

## Outcome

Module authors receive a documented thin authoring template validated against post-refactor Conversations and a measured SM-2 minimal-module baseline.

## Requirements

- R1 (parent R18): Documented thin authoring template — a developer can follow a documented authoring template (minimal module skeleton + checklist of shared capabilities to wire: host, aggregate base, handler seams, tenant-access, client, Aspire, serialization, telemetry, each with adoption one-liners); validated against the post-refactor Conversations module.
- R2 (parent R19): New-module authoring cost is measured — a measured "minimal valid domain module" figure (files + LOC for a do-nothing-but-valid module on the template) is recorded and traceable to the template, as the SM-2 baseline.

## Constraints

- Inherited initiative constraints apply: DAPR infrastructure-agnostic, simple and pragmatic, reuse existing Hexalith platform modules, FR-20/SM-C1 behavior preservation, fail-closed tenant isolation, and universal SM-C2 hot-path performance.

## Done when

- Every story entry in `tickets/tickets.toml` reaches `done` with its acceptance criteria and verification checks passing.
- All required conformance, build, and evidence gates for Epic 4 pass with zero regressions.

## Boundaries

- Scope is bounded to the stories defined for Epic 4 in `tickets/tickets.toml`; sibling epic deliverables remain owned by their respective epics.

## References

- parent — `_bmad-output/initiative-conversations/initiative-conversations.md`, section Requirements
- prd — `_bmad-output/initiative-conversations/prd-Conversations-2026-06-02/prd-Conversations-2026-06-02.md`
- epics — `_bmad-output/initiative-conversations/prd-Conversations-2026-06-02/epics.md`
- architecture — `_bmad-output/initiative-conversations/architecture-conversations/architecture-conversations.md`

## Notes

- Retrospective: epic-thin-authoring-template-and-authoring-cost-proof-retrospective.md
- Waits on epic-promote-adopt-per-capability-pipeline because: promoted and adopted shared capabilities
