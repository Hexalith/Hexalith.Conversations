---
type: initiative
title: "Conversations Boilerplate Reduction"
sources:
  - "_bmad-output/initiative-conversations/prd-Conversations-2026-06-02/prd-Conversations-2026-06-02.md"
companions:
  - "_bmad-output/initiative-conversations/prd-Conversations-2026-06-02/addendum.md"
  - "_bmad-output/initiative-conversations/prd-Conversations-2026-06-02/epics.md"
  - "_bmad-output/initiative-conversations/architecture-conversations/architecture-conversations.md"
  - "_bmad-output/initiative-conversations/architecture-Conversations-2026-08-02/architecture-Conversations-2026-08-02.md"
  - "_bmad-output/initiative-conversations/ux-Conversations-2026-08-18/ux-Conversations-2026-08-18.md"
  - "_bmad-output/initiative-conversations/ux-design-specification/ux-design-specification.md"
  - "_bmad-output/initiative-conversations/ux-design-specification/ux-requirement-map.md"
  - "_bmad-output/project-context.md"
  - "docs/runbooks/current-change-validation.md"
status: in-progress
risk: high
---

# Conversations Boilerplate Reduction

## Description

Internal developer-platform refactoring initiative that thins the `Hexalith.Conversations` domain module by consuming existing technical-module capabilities, extending and promoting reusable boilerplate into shared Hexalith platform modules, and proving behavior preservation, operational correctness, and a reusable thin-module authoring surface.

## Outcome

Domain-module authors stand up and maintain Hexalith business-domain modules with minimal hand-authored plumbing (SM-1 >= 40% plumbing reduction, SM-2 >= 50% fewer minimal-module files) while preserving 100% of external Conversations contracts, conformance behavior (FR-20 / SM-C1), and universal hot-path performance (SM-C2).

## Requirements

- R1 (FR-1): Canonical boilerplate inventory exists and is accepted — a single maintained artifact lists every `Hexalith.Conversations.*` source area with exactly one Consume/Promote/Keep classification, evidence (file paths, approximate LOC), and (for Consume/Promote) the target technical-module capability; the baseline plumbing-LOC figure for SM-1 is derived from it and recorded.
- R2 (FR-2): Classification disagreements are resolvable, not silent — any Consume/Promote/Keep call can be challenged and the resolution recorded with rationale; no area is left unclassified or dual-classified at acceptance; reclassifications after acceptance carry a logged rationale.
- R3 (FR-3): Domain-service host adoption — Conversations runs on the shared two-line domain-service host (assembly-scanning registration + endpoint mapping) instead of bespoke DI/host wiring; all canonical endpoints (process/replay/query/project/admin metadata) resolve via the shared host; hand-written per-feature `ServiceCollectionExtensions` that merely re-implement SDK discovery are removed.
- R4 (FR-4): Query handling via SDK query-handler + cursor seams — Conversations implements query handlers against the SDK query-handler seam and uses the SDK cursor codec; hand-rolled HMAC cursor signing/validation is removed; conversation-specific filters/response shapes remain; cursor round-trip/pagination re-resolves identically.
- R5 (FR-5): Read-model persistence via shared store + write policy — Conversations persists/updates read models through the shared read-model store and optimistic-concurrency write policy; hand-written Dapr state-store calls and merge-on-write loops are removed; no lost updates under concurrent writes.
- R6 (FR-6): Projection handling via SDK projection seam — Conversations implements projections against the SDK full-replay projection seam; generic replay/dispatch orchestration is delegated; conversation-specific field selection, freshness formula, and evidence construction remain; rebuild/freshness conformance passes.
- R7 (FR-7): Aggregate scaffolding via base-class conventions — Conversations relies on the `EventStoreAggregate<TState>` reflection-based command dispatch and state replay; redundant manual routing / idempotency-bridge shims are removed; aggregate command/state/event behavior is unchanged.
- R8 (FR-8): Serialization via shared converters / type registration — Conversations uses shared serialization helpers (type mapper / generic converters / source-generated context base) for generic patterns; generic value converters with no domain rules are replaced; only converters encoding genuine domain rules remain; serialized contract shapes are byte/shape-compatible.
- R9 (FR-9): Testing via shared assertions/fakes/defaults — Conversations test projects consume shared EventStore.Testing assertions/fakes and shared ServiceDefaults; duplicate in-module fakes/assertions are removed; domain-specific conformance fixtures (redaction, provider-portability, tenant-isolation) remain.
- R10 (FR-10): Shared ServiceDefaults — a domain module configures observability, health checks, resilience, and service discovery through a shared ServiceDefaults capability with extension hooks for module-specific instrumentation (e.g. Redis/Dapr); Conversations' ServiceDefaults reduces to module-specific hooks; health/telemetry endpoint behavior preserved.
- R11 (FR-11): Generic tenant-access projection handler + registration — a domain module wires fail-closed tenant-access projection handling and DI via a generic shared `TenantAccessProjectionHandler<TEvent,TProjection>` (+ registration) parameterized by domain types; the hand-written Conversations handler and bespoke registration are replaced; fail-closed behavior (missing/stale/unavailable/disabled/ambiguous/insufficient) and duplicate/out-of-order/replay tolerance preserved.
- R12 (FR-12): Generic typed-HttpClient client registration — a domain module registers its typed HTTP client with options binding/validation via a shared domain-agnostic helper instead of a copied `AddXxxClient()` pair; options validation (missing/relative URL rejection) preserved.
- R13 (FR-13): Shared Aspire/Dapr domain-module hosting base — a domain module attaches AppHost/Aspire + Dapr sidecar topology (shared vs isolated modes) via a shared hosting capability parameterized by app-id/component names; Conversations' Aspire wiring expressed through the shared capability; resource wiring (state-store, pub/sub, sidecar) equivalent to today.
- R14 (FR-14): Shared JSON-context base / polymorphic type registration — a domain module declares serializable type lists against a shared source-generated JSON-context base / polymorphic registration helper; resolver combination/registration boilerplate is provided by the shared base; polymorphic (de)serialization of event/command hierarchies preserved.
- R15 (FR-15): Diagnostics/telemetry scaffolding helper — a domain module instruments metrics via a shared meter/counter/classifier scaffolding helper, supplying only metric names and bounded dimension vocabularies; only domain metric names/dimension enums remain in the module; emitted metric names and cardinality preserved.
- R16 (FR-16): Compile-time command/event contract metadata *(conditional)* — a domain module declares command/event domain+type metadata via shared contract interfaces (`ICommandContract`/`IEventContract`, parallel to `IQueryContract`) instead of magic-string type names — **only if** Conversations consumes it within pilot scope; if deferred, recorded as backlog with rationale (does not block FR-20).
- R17 (FR-17): Conversations consumes every in-scope promotion — Conversations depends on and uses each promoted capability (FR-10..FR-16 as built); for each, the superseded local implementation is deleted (not merely bypassed); Conversations builds and all conformance suites pass against the promoted libraries.
- R18 (FR-18): Documented thin authoring template — a developer can follow a documented authoring template (minimal module skeleton + checklist of shared capabilities to wire: host, aggregate base, handler seams, tenant-access, client, Aspire, serialization, telemetry, each with adoption one-liners); validated against the post-refactor Conversations module.
- R19 (FR-19): New-module authoring cost is measured — a measured "minimal valid domain module" figure (files + LOC for a do-nothing-but-valid module on the template) is recorded and traceable to the template, as the SM-2 baseline.
- R20 (FR-20): Behavior and contracts are provably preserved — the full release-gate conformance suite (tenant isolation, idempotency, contract validation, redaction replay, provider portability, projection freshness, governance audit-pairing) passes on the refactored module; public/adopter-facing contract shapes are unchanged (or changes explicitly approved and recorded); every removed test is justified as plumbing-only in the change record — no conformance test silently dropped.
- R21 (Epic-6): Rebaseline planning authority onto platform-owned hosting and mechanically block incomplete submodule promotions.
- R22 (Epic-7): Produce deterministic, candidate-bound mechanical completion records from machine results and Git objects.
- R23 (Epic-8): Maintain deterministic zero-gap preserved UX dispositions (52 decisions, 28 acceptances) and isolated browser evidence runs.
- R24 (Epic-9): Provide a structurally tiered portable conformance oracle and verify published client compatibility, typed errors, and read-scope isolation.
- R25 (Epic-10): Enforce one hardened non-shipping evidence-integrity boundary across workflows and frozen readers.
- R26 (Epic-11): Validate platform-hosted thin-module authoring guidance, minimal fixture reproducibility, package qualification, and SM-2 v2 evidence.
- R27 (Epic-12): Restore correctness-preserving projection hot-path performance to satisfy the universal SM-C2 P95 rule across create, append, list, and open.
- R28 (Epic-13): Validate immutable historical projection proofs and produce one predecessor-bound current projection proof chain.
- R29 (Epic-14): Assemble one zero-gap, candidate-bound v3 preservation manifest covering all requirements, contracts, tests, UX, and evidence obligations.
- R30 (Epic-15): Revalidate all preservation, topology, correctness, and metric gates and generate the signable superseding release attestation for Gate RG-15.
- R31 (Epic-16): Deliver durable tenant-access projection state, deterministic replay time, truthful missing/legacy index recovery, AppHost reconciliation diagnostics, and supported-host freshness telemetry.
- R32 (CAP-1): Planning and execution consumers can determine the current Conversations planning authority, the execution rules for the remaining stories, and which earlier hold states and verdicts are historical. Success: A consumer opens the `architecture.md` companion at **Current planning entry point**, takes acceptance from the November 20 PRD, work from the 20 November sprint supplement and delivery from the sprint tracker, applies **Current execution rules · 24 November 2026** in the canonical `epics.md` to Stories 12.3–12.4, 13.1–13.3, 14.1–14.3 and 15.1–15.2 and Gate RG-15, and treats the V15 hold, the AR-15 status, the V14 Epic 16 rejection, the V22 marker and the V29 `FAIL` as historical records that gate neither entry nor completion.

## Constraints

- Stay infrastructure-agnostic with DAPR; rely on official DAPR documentation and Microsoft Learn as primary technical references.
- Keep implementation simple and pragmatic; do not implement features already existing in other Hexalith modules (`Hexalith.EventStore`, `Hexalith.Memories`, `Hexalith.FrontComposer`, `Hexalith.Commons`, `Hexalith.Tenants`, etc.).
- Behavior preservation (FR-20 / SM-C1) is dominant and inviolable: 100% of the frozen preservation denominator and public contract shapes are preserved; no conformance test is silently dropped.
- Tenant access fails closed before every read, write, rebuild, export, tool, UI, worker, admin, or verification path; cross-tenant access and disclosure remain impossible.
- Universal SM-C2 performance gate: every command and read hot path (`HP-CREATE`, `HP-APPEND`, `HP-LIST`, `HP-OPEN`) satisfies post P95 <= 105% of baseline P95 under a comparable envelope.
- Additive, backward-compatible technical-module APIs (NFR6) across root-declared submodules without initializing nested submodules; `.slnx`, central package management, .NET 10 / C# 14, warnings-as-errors, and individual xUnit v3 project runs.
- `FR-16` remains deferred and excluded from pilot acceptance; preserved UX scope (52 decisions, 28 acceptances) remains non-activated.
- Routine current work follows `docs/runbooks/current-change-validation.md` and the 2026-11-21 architecture entry point + 2026-11-24 execution rules; V15–V29 hold verdicts remain immutable historical record.
- The 2026-11-21 **Current planning entry point** in `architecture.md`, with its clarifications of the inherited decisions, is the current planning authority together with every earlier invariant it does not clarify. `architecture.md` is controlling; this kernel narrows none of its decisions or inherited security, privacy, authority and fail-closed rules.
- The November 20 PRD sets acceptance, the 20 November sprint supplement in the canonical `epics.md` names the work, and `_bmad-output/initiative-conversations/archive-v6/sprint-status.yaml` records delivery.
- AD-3 for current work: routine changes follow current policy, and every push requires a passing `python3 references/Hexalith.Builds/check.py` from the module root.
- **Current execution rules · 24 November 2026** governs Stories 12.3–12.4, 13.1–13.3, 14.1–14.3 and 15.1–15.2 and Gate RG-15. A story enters when the hard-entry predecessors named in its epic are `done` in the tracker. Its candidate is the committed `HEAD` with every root-declared gitlink, checked by `python3 scripts/check-root-submodules.py --repository .`. It completes through the routine path of the current change validation runbook.
- For that work the `PC` binding, the fixed ten-path gitlink inventory, `PC_UNBOUND`, `AUTHORITY_MISMATCH`, `v9/story-contracts` files, the v9 schema identity and `v9-authority-bundle-v1.json` are not prerequisites; an existing contract such as `12.3.json` may still supply scenarios. Each story spec states every acceptance scenario with its command and expected result, builds a named generator or verifier only when that scenario's evidence requires it, runs test assemblies in the producer-selected configuration and the current target framework, records each replacement of a `bin/Release/net10.0` path, and runs the v2 final record and `--verify-inserted-record` only when it requires them. A waived scenario is recorded as waived, never as `PASS`.
- Scenario intents, fault cases and evidence deliverables stand: the projection proof v3 chain in Epic 13, the v3 preservation manifest in Epic 14, and the release revalidation and attestation v2 in Epic 15. Story 15.1 also waits for Stories 8.3, 9.3–9.5, 11.4, 16.4 and 16.5.
- RG-15 remains the only route to release closure: an independent review followed by an explicit release-owner decision. The universal SM-C2 rule, the pending preservation approval and the other release gates keep their requirements; the execution rules remove ceremony only.
- The tracker marks Stories 16.1–16.3 `done` under story-scoped waivers whose native evidence covers those stories only; production provider parity, the operating envelope and exporter verification need their own evidence. Stories 16.4 and 16.5 take acceptance from the 20 November supplement and the entry point's AD-7 and AD-5 clarifications.
- Historical record, read through the runbook's **Historical boundary**: the V15 AD-3 recomputation that kept the execution hold `ACTIVE` on `V21_DESCENDANT_GITLINK_DRIFT`; V15's AR-15 status `BLOCKED_BOOTSTRAP_AUTHORITY`, superseded by V16 and V22; V15's rejection of the V14 Epic 16 carriers as execution-sufficient, with its per-story AD-5 through AD-8 entry gates; the V22 marker; and V29's `FAIL` with hold `ACTIVE` and all four authority flags false. Earlier blocks, records and verdicts keep their bytes and meaning; none gates entry or completion of current work, and no consumer or story claims any hold lifted.
- Preserve the canonical PRD and addendum; exactly 124/124 functional requirements comprising 20 initiative FRs and 104 `Feature-FR`s; all 77 `Feature-NFR`s; FR-16 as the sole deferred and non-activated initiative requirement; all 52 UX decisions; and all 28 UX acceptance IDs.
- Preserve Epics 1–5 and completed Stories 6.1, 6.2, and 6.7, including their completed records, accepted baselines, signed evidence, and submodule bindings, as immutable history.
- This update changes only the bmad-spec package. Architecture, PRD, epics, UX artifacts, tracker, story status, product code, dependencies, submodules, gitlinks, completed records, signed evidence, and public value sets remain unchanged.
- Every file in `companions:` is adopted and read-only to bmad-spec; its original wording and authority remain intact.

## Done when

- All 16 epics reach their bounded exit criteria and all tracked stories in `tickets/tickets.toml` are `done`.
- Preservation manifest (Epic 14) proves 100% zero-gap coverage across all 124 FRs (20 initiative + 104 preserved), 77 preserved NFRs, 52 UX decisions, and 28 UX acceptances.
- Universal SM-C2 (Epic 12), operational projection recovery & freshness (Epic 16), published client & compatibility verification (Epic 9), and clean-checkout package qualification (Epic 11) pass with reproducible evidence.
- Superseding release attestation (Epic 15) is assembled for independent Gate RG-15 closure.

## Boundaries

- Out of scope: fleet migration of sibling domain modules (`Folders`, `Projects`, `Memories`, `Parties`, `Tenants`); new Conversations product features or UX activation; activating deferred `FR-16`; introducing new persistence/transport substrates outside EventStore/Dapr.
- Must not change: completed Epics 1–6 records, accepted baselines, signed historical evidence, and public Conversations wire/contract semantics.
- Non-goal: Claiming any hold lifted, completing AR-15, or reviving V9–V29 authority, publication or validator machinery as a gate.
- Non-goal: Changing product, technical, requirement, UX, execution-rule, evidence or completed-history semantics, or rewriting earlier blocks, records or verdicts.
- Non-goal: Making the RG-15 release decision, changing story status, starting implementation, accepting a story, releasing, or pushing.

## References

- prd — `_bmad-output/initiative-conversations/prd-Conversations-2026-06-02/prd-Conversations-2026-06-02.md`
- addendum — `_bmad-output/initiative-conversations/prd-Conversations-2026-06-02/addendum.md`
- architecture — `_bmad-output/initiative-conversations/architecture-conversations/architecture-conversations.md`
- architecture — `_bmad-output/initiative-conversations/architecture-Conversations-2026-08-02/architecture-Conversations-2026-08-02.md`
- design — `_bmad-output/initiative-conversations/ux-Conversations-2026-08-18/ux-Conversations-2026-08-18.md`
- design — `_bmad-output/initiative-conversations/ux-design-specification/ux-design-specification.md`
- epics — `_bmad-output/initiative-conversations/prd-Conversations-2026-06-02/epics.md`
- design — `_bmad-output/initiative-conversations/ux-design-specification/ux-requirement-map.md`
- runbook — `docs/runbooks/current-change-validation.md`
- project — _bmad-output/project-context.md
- current — docs/runbooks/current-change-validation.md

## Notes

- Action item: (Epic 4, owner: Dev workflow, status: in-progress) Add a mechanical final-record check for Epic 5 story completion that verifies test counts, file lists, changed docs/evidence, and public-contract-shape diff state from the final working tree.
- Action item: (Epic 5, owner: Tech writer/Release owner, status: open) Keep release-facing documentation aligned with Epic 5 attestation state without claiming approval.
- Action item: (Epic 7, owner: Dev workflow, status: open) [epic-7-retro-item-33-make-historical-mode-flag-post-candidate] Make historical mode flag post-candidate gitlink/path movement (6.2: 7 gitlinks, 6.7: 2) via an additive fixture version, and add the 7.1-7.4 closures to historical verification, before Story 13.1 consumes it.
- Action item: (Epic 7, owner: Dev workflow / Tech writer, status: open) [epic-7-retro-item-34-reconcile-gate-documentation-and-routes] Reconcile gate documentation and routes: current-change-validation.md and the ci.yml comment, in-review placement, record_gate_failed in the v9 blocker branch, step-05 twin waiver alignment, and the stale V14 sprint-status header comment.
- Action item: (Epic 7, owner: Dev workflow, status: open) [epic-7-retro-item-36-reduce-the-completion-protocol-s-commit] Reduce the completion protocol's commit cost: let candidate retention mask review-findings sections or freeze the candidate after review, and batch root-gitlink refreshes between stories.
- Action item: (Epic 7, owner: Dev workflow / Reviewer, status: open) [epic-7-retro-item-37-keep-an-independent-mutation-style-revie] Keep an independent mutation-style review before done for every gate or evidence story, with at least one can-this-guard-fail probe per new blocker; never mark done while the suite result is unconfirmed.
- Action item: (Epic 8, owner: Dev workflow / Successor story implementers, status: open) [epic-8-retro-item-39-successor-gate-compatibility] Resolve the six recorded successor-gate compatibility questions against actual outputs at their first applicable gate runs: theory TRX names, explicit Python verdicts and full summaries, build output discovery and rebuild ordering (9.2/11.2), and allowed retrospective status closures. Retain concrete probe evidence and route genuine defects through the normal dev loop.
- Action item: (Epic 9, owner: Quality / CI owner, status: open) [epic-9-retro-item-40-add-a-routine-current-tree-conformance-c] Add a routine current-tree conformance check that fails when an approved assertion is absent from both tiers, duplicated, or moved without a reviewed disposition; repair the verifier for the current CI form and prove the missing-linked-file fault fails after a clean Release restore.
- Decision: (2026-12-17) Track A-1 remediation through the [Epic 9 follow-ups](tickets/epic-portable-conformance-oracle/epic-portable-conformance-oracle.md#notes). Quality / CI keeps the action open pending the case decisions and passing current evidence.
- Action item: (Epic 16, owner: Story 16.3 owner / Dev workflow, status: open) [epic-16-retro-item-49-commit-story-16-3-completion-across-repositories] Commit and push Story 16.3's uncommitted completion: EventStore test files first, then a root build(deps) gitlink bump, then the 16.3 resolution commit (spec, sprint row, tests, evidence) with validated commitlint; add a done-transition check that fails on content dirt in any changed submodule.
- Action item: (Epic 16, owner: Release / CI owner, EventStore owner, status: open) [epic-16-retro-item-50-restore-package-mode-ci] Restore package-mode CI: repair the root Platform/Builds/tool tuple (HXW011/HXW009/HXW010), publish an EventStore release containing d24bd5166 and bump HexalithEventStoreVersion, track that dependency in deferred-work.md, and prove green build-and-test and aspire-tests with nonzero Story16_3EvidenceTests; add a /pushall package-mode preflight.
- Action item: (Epic 16, owner: Conversations AppHost owner, status: open) [epic-16-retro-item-51-fix-keycloak-realm-client-description] Shorten the conversations-tenant-access Keycloak client description to 255 characters or fewer, add a topology test bounding every realm client description, and rerun the default-Keycloak AppHost baseline.
- Action item: (Epic 16, owner: Projection owner / Domain owner, status: open) [epic-16-retro-item-52-reconcile-duplicate-event-identity-semantics] Decide and align duplicate-identity semantics between ConversationReplayVerifier (same EventId at a later position is a no-op for ParticipantAdded/ProjectChanged) and the 16.2 AD-8 binding (contradictory); separate MessageId and EventId namespaces; add a projection test over a domain-accepted duplicate history and decide how contradictory input for an existing generation becomes read-visible.
- Action item: (Epic 16, owner: Release owner / Tech writer, status: open) [epic-16-retro-item-53-disclose-epic-16-public-behavior-changes] Publish release notes and handoff text for the 16.1 unsafe-tenant denial change, LastEvaluatedAt replay-anchor/epoch semantics, the list 200-to-503 change, and internal replay fields on the legacy /project response (or exclude them).
- Action item: (Epic 16, owner: Conversations / Platform handoff owner, status: open) [epic-16-retro-item-54-correct-platform-handoff-safety-claims] Correct module/platform-handoff.md: stuck revocations keep prior grants authorizing (add a lag alert owner action), rolling-update guidance for the 16.2 index, the DAPR_EXECUTABLE_NOT_FOUND scope, the stale release-train item, and the publish-mode gateway origin.
- Action item: (Epic 16, owner: Test owner, status: open) [epic-16-retro-item-55-harden-epic-16-live-lane-boundaries] Assert the v2 Ready lifecycle and watermarks after each 16.3 recovery, move Story16_1LiveSidecar onto DaprDiagnostics.RequireDaprExecutable, give the 16.1/16.2 lanes a private or port-resolved Redis, and reuse Story16_1Replica in 16.2.
- Action item: (Epic 16, owner: EventStore owner, status: open) [epic-16-retro-item-56-publish-versioned-replay-canonicalizer] Expose a public, versioned EventStore canonicalizer with golden vectors for ReplayStateHash and retire the InternalsVisibleTo entry for Hexalith.Conversations.Server.
- Action item: (Epic 16, owner: Product / Release owner, status: in-progress) [epic-16-retro-item-57-reconcile-epic-16-planning-authority] Reconcile epic-16-context.md, epic-16-prerequisites-v1/epic.md, AR-2, the stale sprint-status 12.1 question comment and the 16.1 release-train ledger entry with the as-built and waived state so Epic 12-15 specs stop re-importing the hold.
- Action item: (Epic 16, owner: Dev workflow / Evidence tooling owner, status: open) [epic-16-retro-item-58-retire-epic-16-successor-tooling] Retire the Epic 16 tooling and prerequisite pytest suites through conftest.py, mark the tooling v1-v3 and adoption packages historical, and close the tooling-v3 re-bind deferral as retired.
- Action item: (Epic 16, owner: Release / Repository owner, status: open) [epic-16-retro-item-59-decide-qualification-evidence-retention] Decide retention of the ~2.2 GB of tracked Epic 16 qualification binaries and tool caches (keep, or replace with digest manifests in a separately approved history-preserving step); add an ignore guard for module/validation/**/isolated/ and keep tool caches out of evidence capture and /pushall.
- Action item: (Epic 16, owner: Dev workflow, status: open) [epic-16-retro-item-60-pass-known-deferrals-to-code-review] Feed each story spec's open deferred-work.md entries to bmad-code-review lenses as known items so review passes stop re-reporting carried deferrals.
- Assumption: `docs/runbooks/current-change-validation.md` is an adopted companion because both cited sections route completion and historical interpretation through it.
- Decision: (2026-12-07) Adopted the finalized Story 16.4 Migration Plan as a companion on Epic 16, marked Story 16.4 externally blocked on EventStore (`IInstallationCoverageAuthority`, `EnabledDomains`, Gates 1–2, `OQ-1`), Platform (Dapr/Redis rollback rehearsal vs `a84aa527`, fencing/receipt/soak policy, `OQ-2`), and Conversations Projection (`IAsyncDomainSharedProjectionRebuildHandler` + `SharedProjectionEpochCoordinator`, ADR 0005 addendum, SM-C2 check, `OQ-3`, Gates 3–5), recorded cross-epic impact across Epics 12–15 and done Story 9.3 fresh-tenant `Current` list re-qualification, reordered Epic 16 ahead of Epics 12–15 in `tickets/tickets.toml` to clear `order_conflict`, closed completed Epics 7 and 10 (`status: done`, unlocking Story 16.5), accepted Story 12.3 as a pre-16.4 slice via normal review (with Story 12.4 gated on Story 16.4 for final SM-C2), and kept Story 13.1 whole-epic gated behind Epic 16 for now.
