---
title: "Recover missing and legacy tenant indexes truthfully"
type: feature
ticket: 4
created: '2026-12-25'
status: in-progress
blocked_at: "2026-12-07"
blocked_reason: >-
  Recovery awaits qualified EventStore delivery and source coverage,
  epoch enrollment, matched SM-C2, the signed Platform rehearsal,
  deployed Gates 1–5 and reopening probes.
baseline_revision: 'efd30e1041c3e1850b3fa26d3dadd0b9405fd4af'
route: full
route_source: auto
risk: high
review: ''
review_source: ''
lenses_ran: []
review_loop_iteration: 0
context:
  - _bmad-output/initiative-conversations/architecture-conversations/architecture-conversations.md
  - _bmad-output/initiative-conversations/tickets/epic-operational-projection-correctness-and-recovery/migration-plan-story-16-4-tenant-index-recovery/migration-plan-story-16-4-tenant-index-recovery.md
  - docs/adrs/0005-conversation-derived-key-lifecycle.md
  - docs/runbooks/current-change-validation.md
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Traces:** R1

**Problem:** After index loss, a rollback writer can hide retained conversations behind a valid-looking empty index.

**Approach:** Contain index loss until certified tenant-wide replay, atomic cutover and verified catch-up are available.

**Decisions**

1. Proceed locally. Defer enrollment pending EventStore coverage, empty-tenant writer registration and dispatch provenance guarantees.
2. Keep whole-route fencing after roll-forward until Platform proves tenant fencing at ingress, gateway and domain. Platform owns receipt storage and soak duration.
3. Draft the ADR 0005 addendum and list benchmark design now.

## Boundaries & Constraints

**Always:** INV-1 EventStore alone owns history. INV-2 Require coverage before reporting Current. INV-3 Authorize before reading and isolate tenants. INV-4 Fail closed above 10,000 owners, 1,000 pending intents, 128 journal entries, 64 KiB journal or 512 KiB epoch state.

**Never:** Repair on read, seed production keys, repeat side effects or change erasure, telemetry (16.5) or the four-path verdict (12.4).

## I/O & Edge-Case Matrix

| ID | Scenario | Input / State | Expected Output / Behavior | Error Handling |
|---|---|---|---|---|
| INV-1, INV-2 | Loss | Delete only test index, restart, redeliver TenantCreated | 503 Unavailable, detail key unchanged | Single-stream progress stays Rebuilding |
| R1 | Legacy | v1 or partial v2 | 200 Rebuilding with verified rows only | Withhold unsafe continuation |
| INV-2 | Rollback | Old writer creates Ready(empty) over history | Private probe reproduces false Current after roll-forward | Keep traffic fenced |
| INV-2 | New tenant | Certified zero history | Current empty after catch-up | Include racing first append or withhold Current |
| INV-3 | Peer | Recover another tenant | Peer ETag and pages unchanged | Deny cross-tenant access |
| INV-4 | Overflow | Any bound exceeded | Preserve serving generation | Block promotion |

</frozen-after-approval>

## Code Map

- At the consumed EventStore pin, `SharedProjectionSourceRosterActor` lacks a production `IInstallationCoverageAuthority`. Capture defaults off. [Platform 5.12](../../../../../references/Hexalith.Platform/_bmad-output/initiative-platform/tickets/epic-gate-every-release-on-exact-release-staging-evidence/tickets/story-rehearse-conversations-tenant-index-rollback-and-verify-reopening.md) owns staging.
- `conversation-list` reads `conversation` / `conversation-read-model`. FullReplay and SharedEpoch are mutually exclusive. Single-stream `PlanRebuildIndex` cannot certify coverage.

## Tasks & Acceptance

**Local containment and design**

- [x] `module/platform-handoff.md` — document current gaps, whole-route fencing and observable reopening criteria.
- [x] `tests/Hexalith.Conversations.Server.Tests/Queries/ConversationTenantIndexReadMatrixTest.cs` — verify read-only behavior and denial across missing, legacy and suspect indexes.
- [x] `tests/Hexalith.Conversations.IntegrationTests/Epic16/Story16_2TenantIndexLiveTests.cs` — use `DerivedKeyPriorBinaryRollbackHarness.LoadPriorBinary` with the migration plan's immediate parent. Exercise delayed first delivery and redelivery after loss in isolated Redis.
- [x] `docs/adrs/0005-shared-epoch-addendum.md` and `docs/adrs/index.md` — propose generation, journal, receipt, checkpoint, chunk and session key lifecycles, migration, rollback and matched two-page HP-LIST methodology. Preserve signed ADR 0005.

**Deferred until owner prerequisites are met**

- [ ] `src/Hexalith.Conversations.Server/Projections/ConversationAsyncProjectionHandler.cs` and `src/Hexalith.Conversations.Server/Projections/ConversationProjectionReadModelWriter.cs` — replace FullReplay with `IAsyncDomainSharedProjectionPartitionedRebuildHandler`. Materialize bounded partitions, prune stale rows and fence retries, reconciliation and journal folds through `SharedProjectionEpochCoordinator`.
- [ ] `src/Hexalith.Conversations.Server/Projections/ConversationProjectionReadStore.cs` and `src/Hexalith.Conversations.Server/Queries/GetConversationAdvisoryMetadataDomainQueryHandler.cs` — pin `ValidatePageAsync`, detail and proofs to one generation. Suppress Current on stale or degraded reads.
- [ ] `tests/Hexalith.Conversations.IntegrationTests/Epic16/Story16_4TenantIndexRecoveryTests.cs` — inspect Redis through Dapr after gaps, duplicates, append races, stale completions and all four migration-plan interruptions.
- [ ] `tests/Hexalith.Conversations.IntegrationTests/Performance/SmC2HotPathBenchmark.cs` — measure enrolled HP-LIST under the approved method.

**Acceptance criteria**

- R1 — WHEN recovery completes, authorized pages shall match gap-free replay through every sealed head plus verified catch-up.
- INV-2 — IF any owner, fingerprint, sequence or dispatch proof disagrees, THEN publication shall fail.
- R1 — WHEN the same operation resumes after interruption, the result shall match uninterrupted recovery without duplicate effects or watermark regression.
- INV-2 — WHILE rollback writers remain eligible, all three list routes shall remain fenced.
- INV-1 — WHILE writes are paused, Platform shall retain deliveries durably.
- R1 — WHEN measured under matched conditions, enrolled list P95 shall stay within 1.05 times baseline.

## Implementation Notes

### Owner decision · 2026-12-25

The projection and release owners [approved the exact ADR 0005 addendum](../../../../../docs/adrs/index.md#adr-0005-addendum-approval), including the matched measurement design. The reviewed file retains its approved bytes. Reopening remains gated on separate deployed evidence.

### EventStore candidate and evidence review · 2026-12-25

The separate EventStore checkout at `9cb3ce35058d1a61d85612210992676c8a71bd04` has an unpublished opt-in patch. It registers a sole writer on Begin, preserves original verified dispatch metadata in journal checkpoints and reconciles a frozen metadata inventory against independent coverage and writer receipts. The provider must supply authenticated evidence for the actual store and all its writers. The patch grants no default authority. Conversations still consumes `1b4c6f5a6d5cdb407686a8726feb6cc0838da47e` in source mode and 7.6.0 in package mode.

The isolated package-mode patch passed 84 DomainService and 96 Server tests with zero skips, including interruption and retry of a 129-event dispatch, the empty-tenant race, 10,000 owners and 1,000 pending writes. The tests used in-memory state and controlled grants. They do not prove deployed coverage, the Conversations cutover or all five overflow limits. The EventStore source-mode command `aspire start --isolated --non-interactive --apphost src/Hexalith.EventStore.AppHost/Hexalith.EventStore.AppHost.csproj` stopped at FrontComposer `Directory.Build.targets(92,5)` because EventStore 7.6.0 lacks qualification. The package-mode AppHost started and was stopped after inspection.

The [SM-C2 method](../../../../../docs/release-evidence/sm-c2-measurement-method-v2.md) baseline gitlink and fixture basis matched. All four historical algorithm self-checks reproduced the specified P95 and bootstrap bounds. The v1 fixture disagreement remains open. There are no enrolled HP-LIST samples.

The unsigned local review subject `LOCAL-REVIEW.json` has SHA-256 `332a629c568c4407bcedf75a04c0d3245d61ceb76cbcb215017f2827a42eef9a`. The accompanying Platform worksheet is unfilled. Neither can authorize rollout, rollback or reopening. Keep the whole-route read fence until the [operator handoff](../../../../../module/platform-handoff.md) conditions are met.

### Local containment and design · 2026-12-25

The [operator handoff](../../../../../module/platform-handoff.md) retains the whole-route read fence after roll-forward until Platform proves tenant isolation at all three hops. The [approved addendum](../../../../../docs/adrs/0005-shared-epoch-addendum.md) records the key lifecycle, migration and matched two-page HP-LIST design. Signed ADR 0005 and Conversations production code are unchanged.

| Matrix scenario | Local result and limits |
| --- | --- |
| Loss | PASS. After host and sidecar restart and exact redelivery, the index stayed absent, the detail value and ETag matched, and single-stream progress stayed `Rebuilding`. |
| Legacy | PASS. A missing detail between verified rows suppressed the cursor for both v1 and partial v2. |
| Rollback | PASS for the private hazard control. The immediate parent returned false `Current(empty)` on delayed delivery and exact redelivery. The current reader did the same after roll-forward and sidecar restart. EventStore actor history was in memory and projection state used isolated Dapr/Redis. Deployed fencing remains BLOCKED. |
| Peer | PASS for local containment. The healthy peer's page and index ETag stayed unchanged. Denied list, detail and advisory queries made zero store calls. Recovery parity remains BLOCKED. |
| New tenant and overflow | BLOCKED. A seeded empty index tests only the reader. Certified zero history, a racing first append and preservation of the serving generation on overflow require enrollment. |

Historical evidence validation is `not-applicable` to this local change. The signed rehearsal, deployed recovery gates and reopening probes remain BLOCKED. No rollout or reopening is authorized.

### Local verification

The mapped Debug run passed 66 server tests and six live tests. The Release build had zero warnings and errors. All 3,744 tests in 11 projects passed with zero skips, including the live AppHost boundary and `ListRequestShouldMapTenantIndexStatesToHttpStatus` for HTTP 503 and 200. All 56 Python tooling tests passed. Local logs and focused xUnit reports are in `.artifacts/tenant-index-verify164.EW5pv4/`.

In both `source` and `package` modes, the pinned 6.23.2 CLI returned `HXW009` for `dotnet tool run hexalith-module -- prepare-build --manifest module/hexalith.module-manifest.v2.json --mode "$mode" --workspace "$TMPDIR/$mode-mapping" --output json`. Its version differs from the owned Builds producer. The installed 6.23.4 CLI matched that producer and prepared both mappings with the same arguments. Repository pins are unchanged.

## Plan Change Log

## Review Triage Log

## Design Notes

Keep one writer. At the consumed pin, `BeginAsync` requires registration even for zero owners. Ordinary dispatch registers only with events and passes single events to `FoldCatchUpAsync` without the original dispatch ID or verified native proof.

## Verification

Under the [mapped procedure](../../../../../docs/runbooks/current-change-validation.md), require `dotnet build Hexalith.Conversations.slnx -m:1`, `dotnet test --project "$project" --no-build --no-restore` per maintained project and `uv run --frozen pytest` to pass.

Require signed rehearsal before rollout and deployed Gates 1–5 before reopening. Reject wrong-build or wrong-tenant receipts. Re-fence on failed ingress, gateway or domain probes.
