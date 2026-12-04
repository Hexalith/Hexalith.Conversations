---
type: epic
title: "Consume Existing Technical-Module Surface"
parent: initiative-conversations
covers:
  - "R3"
  - "R4"
  - "R5"
  - "R6"
  - "R7"
  - "R8"
  - "R9"
sources:
  - "_bmad-output/initiative-conversations/prd-Conversations-2026-06-02/prd-Conversations-2026-06-02.md"
  - "_bmad-output/initiative-conversations/prd-Conversations-2026-06-02/epics.md"
companions:
  - "_bmad-output/initiative-conversations/architecture-conversations/architecture-conversations.md"
after:
  - "epic-boilerplate-baseline-and-behavior-preservation-oracle"
status: done
risk: medium
---

# Epic 2: Consume Existing Technical-Module Surface

## Description

Conversations replaces hand-rolled plumbing with existing Hexalith.EventStore and Hexalith.Commons SDK seams while preserving 100% of conformance behavior.

## Outcome

Conversations replaces hand-rolled plumbing with existing Hexalith.EventStore and Hexalith.Commons SDK seams while preserving 100% of conformance behavior.

## Requirements

- R1 (parent R3): Domain-service host adoption — Conversations runs on the shared two-line domain-service host (assembly-scanning registration + endpoint mapping) instead of bespoke DI/host wiring; all canonical endpoints (process/replay/query/project/admin metadata) resolve via the shared host; hand-written per-feature `ServiceCollectionExtensions` that merely re-implement SDK discovery are removed.
- R2 (parent R4): Query handling via SDK query-handler + cursor seams — Conversations implements query handlers against the SDK query-handler seam and uses the SDK cursor codec; hand-rolled HMAC cursor signing/validation is removed; conversation-specific filters/response shapes remain; cursor round-trip/pagination re-resolves identically.
- R3 (parent R5): Read-model persistence via shared store + write policy — Conversations persists/updates read models through the shared read-model store and optimistic-concurrency write policy; hand-written Dapr state-store calls and merge-on-write loops are removed; no lost updates under concurrent writes.
- R4 (parent R6): Projection handling via SDK projection seam — Conversations implements projections against the SDK full-replay projection seam; generic replay/dispatch orchestration is delegated; conversation-specific field selection, freshness formula, and evidence construction remain; rebuild/freshness conformance passes.
- R5 (parent R7): Aggregate scaffolding via base-class conventions — Conversations relies on the `EventStoreAggregate<TState>` reflection-based command dispatch and state replay; redundant manual routing / idempotency-bridge shims are removed; aggregate command/state/event behavior is unchanged.
- R6 (parent R8): Serialization via shared converters / type registration — Conversations uses shared serialization helpers (type mapper / generic converters / source-generated context base) for generic patterns; generic value converters with no domain rules are replaced; only converters encoding genuine domain rules remain; serialized contract shapes are byte/shape-compatible.
- R7 (parent R9): Testing via shared assertions/fakes/defaults — Conversations test projects consume shared EventStore.Testing assertions/fakes and shared ServiceDefaults; duplicate in-module fakes/assertions are removed; domain-specific conformance fixtures (redaction, provider-portability, tenant-isolation) remain.

## Constraints

- Inherited initiative constraints apply: DAPR infrastructure-agnostic, simple and pragmatic, reuse existing Hexalith platform modules, FR-20/SM-C1 behavior preservation, fail-closed tenant isolation, and universal SM-C2 hot-path performance.

## Done when

- Every story entry in `tickets/tickets.toml` reaches `done` with its acceptance criteria and verification checks passing.
- All required conformance, build, and evidence gates for Epic 2 pass with zero regressions.

## Boundaries

- Scope is bounded to the stories defined for Epic 2 in `tickets/tickets.toml`; sibling epic deliverables remain owned by their respective epics.

## References

- parent — `_bmad-output/initiative-conversations/initiative-conversations.md`, section Requirements
- prd — `_bmad-output/initiative-conversations/prd-Conversations-2026-06-02/prd-Conversations-2026-06-02.md`
- epics — `_bmad-output/initiative-conversations/prd-Conversations-2026-06-02/epics.md`
- architecture — `_bmad-output/initiative-conversations/architecture-conversations/architecture-conversations.md`

## Notes

- Retrospective: epic-consume-existing-technical-module-surface-retrospective.md
- Waits on epic-boilerplate-baseline-and-behavior-preservation-oracle because: golden conformance baseline and accepted inventory
