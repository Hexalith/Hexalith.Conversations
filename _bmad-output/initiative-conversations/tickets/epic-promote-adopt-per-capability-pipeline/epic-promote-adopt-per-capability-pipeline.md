---
type: epic
title: "Promote -> Adopt (Per-Capability Pipeline)"
parent: initiative-conversations
covers:
  - "R10"
  - "R11"
  - "R12"
  - "R13"
  - "R14"
  - "R15"
  - "R16"
  - "R17"
sources:
  - "_bmad-output/initiative-conversations/prd-Conversations-2026-06-02/prd-Conversations-2026-06-02.md"
  - "_bmad-output/initiative-conversations/prd-Conversations-2026-06-02/epics.md"
companions:
  - "_bmad-output/initiative-conversations/architecture-conversations/architecture-conversations.md"
after:
  - "epic-consume-existing-technical-module-surface"
status: done
risk: high
---

# Epic 3: Promote -> Adopt (Per-Capability Pipeline)

## Description

Cross-module boilerplate is promoted into shared technical modules with additive APIs and adopted by Conversations while removing superseded local copies.

## Outcome

Cross-module boilerplate is promoted into shared technical modules with additive APIs and adopted by Conversations while removing superseded local copies.

## Requirements

- R1 (parent R10): Shared ServiceDefaults — a domain module configures observability, health checks, resilience, and service discovery through a shared ServiceDefaults capability with extension hooks for module-specific instrumentation (e.g. Redis/Dapr); Conversations' ServiceDefaults reduces to module-specific hooks; health/telemetry endpoint behavior preserved.
- R2 (parent R11): Generic tenant-access projection handler + registration — a domain module wires fail-closed tenant-access projection handling and DI via a generic shared `TenantAccessProjectionHandler<TEvent,TProjection>` (+ registration) parameterized by domain types; the hand-written Conversations handler and bespoke registration are replaced; fail-closed behavior (missing/stale/unavailable/disabled/ambiguous/insufficient) and duplicate/out-of-order/replay tolerance preserved.
- R3 (parent R12): Generic typed-HttpClient client registration — a domain module registers its typed HTTP client with options binding/validation via a shared domain-agnostic helper instead of a copied `AddXxxClient()` pair; options validation (missing/relative URL rejection) preserved.
- R4 (parent R13): Shared Aspire/Dapr domain-module hosting base — a domain module attaches AppHost/Aspire + Dapr sidecar topology (shared vs isolated modes) via a shared hosting capability parameterized by app-id/component names; Conversations' Aspire wiring expressed through the shared capability; resource wiring (state-store, pub/sub, sidecar) equivalent to today.
- R5 (parent R14): Shared JSON-context base / polymorphic type registration — a domain module declares serializable type lists against a shared source-generated JSON-context base / polymorphic registration helper; resolver combination/registration boilerplate is provided by the shared base; polymorphic (de)serialization of event/command hierarchies preserved.
- R6 (parent R15): Diagnostics/telemetry scaffolding helper — a domain module instruments metrics via a shared meter/counter/classifier scaffolding helper, supplying only metric names and bounded dimension vocabularies; only domain metric names/dimension enums remain in the module; emitted metric names and cardinality preserved.
- R7 (parent R16): Compile-time command/event contract metadata *(conditional)* — a domain module declares command/event domain+type metadata via shared contract interfaces (`ICommandContract`/`IEventContract`, parallel to `IQueryContract`) instead of magic-string type names — **only if** Conversations consumes it within pilot scope; if deferred, recorded as backlog with rationale (does not block FR-20).
- R8 (parent R17): Conversations consumes every in-scope promotion — Conversations depends on and uses each promoted capability (FR-10..FR-16 as built); for each, the superseded local implementation is deleted (not merely bypassed); Conversations builds and all conformance suites pass against the promoted libraries.

## Constraints

- Inherited initiative constraints apply: DAPR infrastructure-agnostic, simple and pragmatic, reuse existing Hexalith platform modules, FR-20/SM-C1 behavior preservation, fail-closed tenant isolation, and universal SM-C2 hot-path performance.

## Done when

- Every story entry in `tickets/tickets.toml` reaches `done` with its acceptance criteria and verification checks passing.
- All required conformance, build, and evidence gates for Epic 3 pass with zero regressions.

## Boundaries

- Scope is bounded to the stories defined for Epic 3 in `tickets/tickets.toml`; sibling epic deliverables remain owned by their respective epics.

## References

- parent — `_bmad-output/initiative-conversations/initiative-conversations.md`, section Requirements
- prd — `_bmad-output/initiative-conversations/prd-Conversations-2026-06-02/prd-Conversations-2026-06-02.md`
- epics — `_bmad-output/initiative-conversations/prd-Conversations-2026-06-02/epics.md`
- architecture — `_bmad-output/initiative-conversations/architecture-conversations/architecture-conversations.md`

## Notes

- Retrospective: epic-promote-adopt-per-capability-pipeline-retrospective.md
- Waits on epic-consume-existing-technical-module-surface because: consumed SDK seams and OQ-1 landing-zone mapping
