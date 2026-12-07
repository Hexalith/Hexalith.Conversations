---
title: "Story 16.4 Owner Handoff — Tenant Index Recovery and Rollback Plan"
template: migration-plan
version: 1.0.0
category: risk-and-ops
status: final
created: "2026-12-06"
updated: "2026-12-07"
sources:
  - "../../../prd-Conversations-2026-06-02/epics.md"
  - "../tickets/tickets.toml"
  - "../../../archive-v6/sprint-status.yaml"
  - "../../../../../module/platform-handoff.md"
  - "../../../../../docs/adrs/0005-conversation-derived-key-lifecycle.md"
  - "../../../../../docs/integration-guide.md"
  - "../../../../../src/Hexalith.Conversations.Server/Program.cs"
  - "../../../../../src/Hexalith.Conversations.Server/Projections/ConversationProjectionReadModelKeys.cs"
  - "../../../../../src/Hexalith.Conversations.Server/Projections/ConversationProjectionReadStore.cs"
  - "../../../../../src/Hexalith.Conversations.Server/Projections/ConversationProjectionReadModelWriter.cs"
  - "../../../../../tests/Hexalith.Conversations.IntegrationTests/Epic16/Story16_2TenantIndexLiveTests.cs"
  - "../../../../../tests/Hexalith.Conversations.IntegrationTests/Projections/DerivedKeyPriorBinaryRollbackHarness.cs"
  - "../../../../../references/Hexalith.EventStore/src/Hexalith.EventStore.Server/Projections/SharedProjectionSourceRosterActor.cs"
  - "../../../../../references/Hexalith.EventStore/src/Hexalith.EventStore.Server/Projections/SharedProjectionSourceBeginProducer.cs"
  - "../../../../../references/Hexalith.EventStore/src/Hexalith.EventStore.Server/Projections/SharedProjectionSourceWriteFence.cs"
  - "../../../../../references/Hexalith.EventStore/src/Hexalith.EventStore.Server/Actors/AggregateActor.cs"
  - "../../../../../references/Hexalith.EventStore/src/Hexalith.EventStore/Controllers/AdminProjectionRebuildController.cs"
  - "../../../../../references/Hexalith.EventStore/src/Hexalith.EventStore.DomainService/DomainSharedProjectionRebuildDispatcher.cs"
  - "../../../../../references/Hexalith.EventStore/src/Hexalith.EventStore.DomainService/IAsyncDomainSharedProjectionRebuildHandler.cs"
  - "../../../../../references/Hexalith.EventStore/src/Hexalith.EventStore.Client/Projections/SharedProjectionEpochCoordinator.cs"
  - "../../../../../references/Hexalith.Platform/src/Hexalith.Platform.Composition/Declarations/conversations.json"
---

# Story 16.4 Owner Handoff — Tenant Index Recovery and Rollback Plan

> **Status: OPEN / FENCED.** Conversations baseline `08cf8cd4e80403e8486ff30b39e30fcc8864c4eb` establishes fail-closed containment only. It does not recover missing, legacy, or suspect tenant indexes. Keep affected list routes fenced and leave Story 16.4 (`16-4-recover-missing-and-legacy-tenant-indexes-truthfully`) open until EventStore, Conversations Projection, and Platform attach verified deployed receipts for all five recovery gates and the Dapr/Redis rollback rehearsal.

## Table of Contents

- [Summary](#summary)
- [Scope and blast radius](#scope-and-blast-radius)
- [Parity and verification proof](#parity-and-verification-proof)
- [Rollback and point of no return](#rollback-and-point-of-no-return)
- [Coexistence and backfill](#coexistence-and-backfill)
- [Cutover sequence](#cutover-sequence)
- [Communication and decommission](#communication-and-decommission)
- [Open questions](#open-questions)

## Summary

Commit `08cf8cd4e80403e8486ff30b39e30fcc8864c4eb` removes `ConversationTenantIndexInitializer` and `InitializeTenantIndexAsync`, stopping `TenantCreated` from publishing a version 2 `Ready(empty)` index on absence. That containment prevents new false-`Current` publications, but tenant-wide recovery remains unproven: pinned EventStore (`573d2757f05905fc0ccbf04cfe80e2f53ab8dce8`) ships no deployed `IInstallationCoverageAuthority`, Platform (`2673f5f020647b5746eaa576c453f8bd98d05056`) does not enable `EventStore:SharedProjectionSourceCapture` for domain `conversation`, and Conversations (`08cf8cd4`) has not enrolled in `IAsyncDomainSharedProjectionRebuildHandler` or `SharedProjectionEpochCoordinator`.

### Settled architectural strategy

- **Cutover & concurrent appends (SDK enrollment):** Enroll `conversation-list` directly in EventStore's [`IAsyncDomainSharedProjectionRebuildHandler`](../../../../../references/Hexalith.EventStore/src/Hexalith.EventStore.DomainService/IAsyncDomainSharedProjectionRebuildHandler.cs) and [`SharedProjectionEpochCoordinator`](../../../../../references/Hexalith.EventStore/src/Hexalith.EventStore.Client/Projections/SharedProjectionEpochCoordinator.cs) rather than building a Conversations-local CAS cutover. Record the SDK epoch/journal control keys in an [ADR 0005](../../../../../docs/adrs/0005-conversation-derived-key-lifecycle.md) addendum and confirm hot-path list latency against SM-C2.
- **Tenant census & empty-tenant proof (minimal authority within existing cap):** EventStore delivers a concrete `IInstallationCoverageAuthority` backed by an authoritative store-key scan (`IsCleanInstall = true` for virgin tenants; full sorted `InitialOwners` scan for legacy tenants) under `EventStore:SharedProjectionSourceCapture:EnabledDomains = ["conversation"]`. Keep `SharedProjectionSourceRosterActor`'s existing `10,000`-owner / `1,000`-pending-intent cap and fail closed above it.
- **Platform fencing (hybrid):** Apply **whole-route read fencing and whole-writer pausing/holding** during any rollback or mixed-version overlap with `a84aa527` (`08cf8cd4^`). After roll-forward to `08cf8cd4` (zero `a84aa527` replicas running), drop the write fence and retain a **tenant-scoped read fence** (falling back to whole-route if tenant scoping cannot be proven at every hop) on missing, legacy, rollback-provisioned, and suspect-`Ready` scopes until Gates 1–5 pass.
- **Handoff documentation:** Keep [`module/platform-handoff.md`](../../../../../module/platform-handoff.md#tenant-index-recovery-and-rollback-ad-7-stories-162-and-164) as the concise operator runbook entry point linked to this Epic 16 Migration Plan.

| Dimension | Verified state at `08cf8cd4` | Required state to lift fences and close Story 16.4 |
| --- | --- | --- |
| **Containment (fail-closed reads)** | Verified in code and focused Dapr/Redis tests (`Unavailable` / `503` on missing index; `Rebuilding` / `200` on v1 or partial replay) | Preserved; affected list routes remain fenced at ingress and internal query paths until recovery passes |
| **Tenant census / empty-tenant proof** | Unproven — zero production `IInstallationCoverageAuthority` in `573d2757`; empty roster or `TenantCreated` proves nothing | Deployed EventStore authority certifies every `conversation` stream or clean zero-history scope under mandatory writer fence |
| **Fenced stream heads & gap-free replay** | Unproven — single-stream replay cannot promote index to `Ready` | EventStore seals fenced heads (`AppendFenceHeld`); replay covers `1..Sequence` per stream with zero gaps into non-serving generation |
| **Atomic cutover & concurrent appends** | Unproven — Conversations uses single-key read-model CAS, not `SharedProjectionEpochCoordinator` | Enrolled `IAsyncDomainSharedProjectionRebuildHandler` + `SharedProjectionEpochCoordinator` preserves concurrent and post-cut appends across kill/retry and rejects stale wins |
| **Dapr/Redis rollback rehearsal** | Unproven against immediate parent `a84aa527` (`08cf8cd4^`); existing test covers pre-v2 `61711c3a` only | Deployed Dapr/Redis rehearsal proves read and write fences block false `Current` before and after roll-forward over `a84aa527` |
| **Ticket & fresh-tenant qualification** | Story 16.4 `backlog`; Story 9.3 fresh-tenant `Current` list blocked | Story 16.4 stays open until owners attach receipts and post-reopen probes pass |

```mermaid
flowchart LR
    F["1. Fence affected list routes<br/>and unsafe writers"] --> C["2. EventStore census or<br/>clean zero-history receipt"]
    C --> H["3. Seal fenced stream heads<br/>under append fence"]
    H --> R["4. Gap-free replay into<br/>non-serving generation"]
    R --> K["5. Atomic epoch cutover +<br/>post-cut journal catch-up"]
    K --> P["6. Persisted & query parity<br/>+ rollback rehearsal pass"]
    P --> O["7. Reopen verified scope<br/>and run post-reopen probes"]
    P -- "Any mismatch or<br/>suspect provenance" --> F
```

## Scope and blast radius

### Pinned baseline tuple

| Repository | Pinned revision | Role in Story 16.4 |
| --- | --- | --- |
| `Hexalith.Conversations` (current) | `08cf8cd4e80403e8486ff30b39e30fcc8864c4eb` | Fail-closed containment; removes `ConversationTenantIndexInitializer` |
| `Hexalith.Conversations` (rollback target) | `a84aa527367058d23d962061913a357bdf79d9ae` (`08cf8cd4^`) | Immediate parent; still registers create-only v2 `TenantCreated` initializer |
| `Hexalith.Conversations` (historical v1) | `61711c3ab66782e827be6e8f517bdcf1f9807f7c` | Pre-v2 binary covered by existing rollback test; rewrites v2 to v1 and reports `Current` on absence |
| `Hexalith.EventStore` | `573d2757f05905fc0ccbf04cfe80e2f53ab8dce8` | Owns authoritative streams, `SharedProjectionSourceRosterActor`, write fence, and admin rebuild endpoint |
| `Hexalith.Platform` | `2673f5f020647b5746eaa576c453f8bd98d05056` | Owns ingress, Dapr components, Redis store, subscriptions, invocation policies, and rollout fencing |
| `Hexalith.Tenants` | `e8bbeaa6e6a48f59041e36d9799ea1288ce7cc43` | Owns `tenants.events` (`TenantCreated`, membership) and tenant authorization projection |

### Verified fail-closed behavior vs. unproven recovery path

| Area | Verified at `08cf8cd4` (proven evidence) | Unproven / missing (blocks reopening and Story 16.4) |
| --- | --- | --- |
| **`TenantCreated` handling** | Routes only to `TenantProjectionEventHandler`; neither first delivery nor exact redelivery creates or modifies the Conversations index ([`ConversationTenantIndexDeliveryTest.cs`](../../../../../tests/Hexalith.Conversations.Server.Tests/TenantAccess/ConversationTenantIndexDeliveryTest.cs)). | Does not establish a `Ready(empty)` index for a genuinely new tenant; fresh-tenant `GET /api/v1/conversations` returns `Unavailable` (`503`). |
| **List read mapping** | `ConversationProjectionReadStore` never writes (`readRepair = false`, [ADR 0005](../../../../../docs/adrs/0005-conversation-derived-key-lifecycle.md)). Missing index → `Unavailable` (`503`); v1 or v2 `Rebuilding` → `Rebuilding` (`200`, verified rows only); gap in `Ready` → `Rebuilding` / `gap_detected` (`200`); duplicate/contradictory metadata → `Unavailable` / `metadata_contradictory` (`503`); unauthorized/nonexistent tenant → `Forbidden` before any index read. | A `Ready(empty)` key previously written by `a84aa527` is byte-for-byte indistinguishable on disk from a legitimate `Ready` index; `08cf8cd4` still returns `Current` if that key is read without an external read fence. |
| **Detail and single-stream progress** | Index loss preserves per-conversation detail keys; detail without a matching index row reads `Rebuilding` / `mixed_generation`; single-stream delivery/replay advances missing or v1 index to v2 `Rebuilding` with verified watermarks only ([`Story16_2TenantIndexLiveTests.cs`](../../../../../tests/Hexalith.Conversations.IntegrationTests/Epic16/Story16_2TenantIndexLiveTests.cs)). | Single-stream replay cannot prove tenant-wide completeness and can never promote the index to `Ready`. |
| **Live test boundaries** | `Story16_2TenantIndexLiveTests` exercises production consumer, projection, and query logic over local Dapr/Redis across host recreation, index deletion, exact `TenantCreated` redelivery, tenant isolation, and pre-v2 (`61711c3a`) rollback. | Delayed-delivery test reads its fixture stream from in-memory `InMemoryStateManager` actor state, not the deployed EventStore gateway; seeded `Ready` control proves the reader only, not empty history; rollback test loads `61711c3a`, not immediate parent `a84aa527` or deployed Platform fences. |
| **EventStore source census & write fence** | `SharedProjectionSourceRosterActor`, `SharedProjectionSourceBeginProducer`, `DaprSharedProjectionSourceWriteFence`, and `POST /api/v1/admin/projections/{tenantId}/{domain}/{projectionType}/shared-source-rebuild/{operationId}` exist in `573d2757`. | **Zero production `IInstallationCoverageAuthority` exists** in `Hexalith.EventStore/src/`; absent authority makes `InstallAsync`, `BeginWriteAsync`, and `BeginCaptureAsync` return `false`. `EventStore:SharedProjectionSourceCapture:EnabledDomains` defaults to `[]` and does not include `conversation`. Roster actor caps at `MaxOwners = 10_000` and `MaxPendingIntents = 1_000`. |
| **Conversations shared-rebuild cutover** | DomainService SDK maps `POST /project/rebuild/shared/v1` and Platform manifest declares `eventstore` → `conversation` invocation rule for it ([`conversations.json`](../../../../../references/Hexalith.Platform/src/Hexalith.Platform.Composition/Declarations/conversations.json#L466-L472)). | Conversations implements **no** `IAsyncDomainSharedProjectionRebuildHandler` and does not use `SharedProjectionEpochCoordinator`; single-key CAS on `projection:conversations-index:{base64url(tenantId)}` proves neither source coverage nor concurrent-append preservation across cutover. |
| **Packaged client journey** | Story 9.3 contract requires `Current` detail and list on a fresh tenant. | Blocked on `08cf8cd4`; operators must not hand-seed an index to pass qualification ([`docs/integration-guide.md`](../../../../../docs/integration-guide.md)). |

### Touched surfaces, stores, and consumers

| Surface / Resource | Owner | Exact identifier / route / key | Fence / invariant role |
| --- | --- | --- | --- |
| Public list API | Platform + Conversations API | `GET /api/v1/conversations` on app `conversations-api` | Must stay fenced for missing, legacy, rollback-provisioned, and suspect-`Ready` scopes |
| Public detail API | Platform + Conversations API | `GET /api/v1/conversations/{conversationId}` on `conversations-api` | May remain open only with compatible auth and independently healthy detail data |
| Gateway query entry | EventStore + Platform | `POST /api/v1/queries/submit` (`domain = conversations`, `queryType = conversation-list`) | Internal read-fence target; must block affected scopes |
| Domain query endpoint | Conversations + Platform | `POST /query` on app `conversation` (`conversation-list`) | Internal read-fence target; direct callers must not bypass ingress fence |
| Tenants event subscription | Platform + Tenants | Pub/sub `Tenants:PubSubName`, topic `tenants.events`, route `POST /tenants/events` on `conversation` (DLQ `tenants-dead-letter`) | Must fence `a84aa527` consumer without acknowledging dropped messages |
| Projection & rebuild routes | EventStore + Conversations | `POST /project`, `/project/v2/reconcile`, `/project/rebuild/*`, `/project/rebuild/shared/v1` on `conversation` | Must fence unsafe writers during rollback; `/project/rebuild/shared/v1` carries enrolled recovery |
| Admin rebuild trigger | EventStore | `POST /api/v1/admin/projections/{tenantId}/{domain}/{projectionType}/shared-source-rebuild/{operationId}` (`GlobalAdministrator`, 64-hex `CatalogFingerprint`) | Operator entry point once EventStore coverage authority and Conversations handler are wired |
| Read-model state store | Platform + Conversations | `EventStore:Projections:ReadModelStateStoreName` (Redis via Dapr); key `projection:conversations-index:{base64url(tenantId)}`, six sibling [ADR 0005](../../../../../docs/adrs/0005-conversation-derived-key-lifecycle.md) families, plus SDK epoch/journal control keys (pending ADR 0005 addendum) | No TTL, no eviction on non-ledger keys, ETag CAS and create-only (`first-write`) required; preserve all authoritative streams and derived evidence |
| Tenants auth state | Tenants + Platform | `tenants-projection:v1:*` in shared read-model store | Remains authoritative for tenant membership and `Forbidden` checks; never used as list-coverage proof |

### Binding invariants and blast-radius constraints

- **INV-1 — EventStore sole write authority:** EventStore streams remain the sole durable domain record; no read path writes, repairs, or backfills derived keys, and operators never hand-seed, clear, or overwrite production tenant-index keys or reissue commands/side effects.
- **INV-2 — Zero false `Current`:** No affected tenant receives `Current` (empty or populated) without deployed proof of complete tenant coverage (or certified clean zero history) through a fenced cutover.
- **INV-3 — Cross-tenant isolation:** Recovery and fencing on an affected tenant must leave unaffected tenants' persisted ETags and query outputs untouched, and cross-tenant reads remain `Forbidden`.
- **INV-4 — Fail-closed capacity bounds:** Recovery fails closed if a tenant exceeds `SharedProjectionSourceRosterActor` bounds (`10,000` owners across `64–74` partitions, `1,000` concurrent `PendingIntents`) or `SharedProjectionEpochCoordinator` bounds (`MaxJournalEntries = 128`, `MaxJournalBytes = 64 KiB`, `MaxEpochStateBytes = 512 KiB`). Scaling beyond `10,000` streams per tenant is deferred to a separate EventStore scale story rather than rewriting sharded rosters in Story 16.4.

## Parity and verification proof

EventStore, Conversations Projection, and Platform must produce and cross-verify five deployed evidence gates on the target provider for the exact `(tenantId, domain = "conversation")` scope before Platform lifts any read fence. A `200 OK` from `Begin` or `Commit` alone never constitutes completion.

### Gate 1 — Complete tenant stream census or durable zero-history proof (Owner: EventStore)

1. **Deployed authority:** Provide a production `IInstallationCoverageAuthority` wired into `SharedProjectionSourceRosterActor` that authorizes `SharedProjectionSourceInstallation` for `(tenantId, "conversation")` and records durable, content-free `CoverageReceipt` and `WriterEnforcementReceipt` artifacts.
2. **Legacy / populated census (`IsCleanInstall = false`):** Scan EventStore's authoritative backing state store for all `{tenantId}:conversation:*` actor metadata keys (never read models), reconcile every applicable stream into sorted `InitialOwners` with SHA-256 `InitialOwnersDigest` — including pre-enrollment streams and streams with no Conversations index row or projection delivery receipt — and install via `InstallAsync`.
3. **Genuinely empty tenant proof (`IsCleanInstall = true`):** With `EventStore:SharedProjectionSourceCapture:EnabledDomains` already enforcing `"conversation"` (so `AggregateActor` rejects writes to uninstalled scopes), verify zero `{tenantId}:conversation:*` streams exist in the backing EventStore state store, issue receipts, and install `IsCleanInstall = true, InitialOwners = []`. An empty roster without an approved installation receipt, a missing index key, `TenantCreated`, or a healthy Tenants checkpoint proves nothing.
4. **Writer-enforcement audit:** Enumerate every authoritative `conversation` stream writer — command persistence ([`AggregateActor.cs`](../../../../../references/Hexalith.EventStore/src/Hexalith.EventStore.Server/Actors/AggregateActor.cs#L1633-L1651)), actor erasure ([`AggregateActor.cs`](../../../../../references/Hexalith.EventStore/src/Hexalith.EventStore.Server/Actors/AggregateActor.cs#L2408-L2417)), and any enabled import, migration, or restore path — and prove `RequiresRegistration("conversation") == true` with zero bypasses. Verify an uninstalled or unauthorized write fails closed before event persistence.
5. **Scale check:** Confirm the tenant's owner count and peak in-flight writes fit within `MaxOwners = 10_000` and `MaxPendingIntents = 1_000` (fail closed if exceeded).

### Gate 2 — Fenced stream heads (Owner: EventStore)

1. **Pending-intent settlement:** Resolve every `PendingIntents` entry returned by `ReadPendingWritesAsync` against the authoritative aggregate actor head (`IAggregateActor.GetStreamMetadataAsync`) and settle via `CompleteWriteAsync` before `BeginCaptureAsync` succeeds.
2. **Fenced head capture:** Hold `AppendFenceHeld = true` across all `64–74` partitions while reading each owner's `AggregateStreamMetadata` and scanning authoritative history (`1..CurrentSequence`, strictly monotonic `GlobalPosition`) to build per-owner `(Sequence, Position, IsErased, HistoryFingerprint)`.
3. **Immutable seal:** Persist every partition via `WriteCapturedPageAsync` and seal one `(CaptureRevision, CaptureOwnerCount, CaptureInventoryFingerprint, ProjectionType, CatalogFingerprint)` via `SealCaptureAsync`. Retain the operation ID, receipts, source barrier, partition/owner counts, inventory fingerprint, and per-stream `(Sequence, Position, HistoryFingerprint)` without message content.
4. **Concurrency race proof:** Execute live concurrency probes racing (a) an append to an existing conversation stream and (b) a first append creating a brand-new conversation stream against `BeginCaptureAsync` → `SealCaptureAsync` → `ReleaseAppendFenceAsync`. Prove every committed event lands deterministically either inside the sealed cut (matching captured `Sequence`/`Position`/`HistoryFingerprint`) or in durable post-cut delivery after `ReleaseAppendFenceAsync`.
5. **Fail-closed abort proof:** Verify that an unresolved write intent, failed partition read/write, count conflict, or history-prefix mismatch aborts capture (`AbortUnsealedCaptureAsync` / `AbortRejectedCaptureAsync`) and blocks publication.

### Gate 3 — Gap-free replay (Owners: EventStore + Conversations Projection)

1. **Ordered replay into non-serving generation:** Stream every sealed owner's full history (`1..Sequence`) through `POST /project/rebuild/shared/v1` (`BeginPart`/`Begin` → `Accumulate`/`AccumulatePart`/`AccumulateComplete` → `Finalize` → `Stage`) into a non-serving generation/epoch while retaining the erasure hold until `MarkOwnersAccumulatedAsync`.
2. **Full-input manifest reconciliation:** Reconcile the domain service's accumulated manifest against the EventStore sealed cut: exact `CaptureOwnerCount`, exact `CaptureInventoryFingerprint`, contiguous `1..Sequence` per stream, applied per-stream watermarks, authorized summary rows, and valid `conversation` / `resolution-proof` / `resolution-metadata` / `resolution-selection` / `dispatch-ledger` bindings.
3. **Gap and duplicate checks:** Prove that a missing stream, missing sequence number, head mismatch, or broken generation/dispatch binding blocks `Finalize`/`Stage`/`Commit`. Prove that duplicate `AccumulatePart` / `Accumulate` / live deliveries converge idempotently and never mask a sequence gap.

### Gate 4 — Atomic cutover preserving concurrent appends through interruption and retry (Owners: Conversations Projection + EventStore)

1. **SDK enrollment:** Implement and register `IAsyncDomainSharedProjectionRebuildHandler` in `Hexalith.Conversations.Server`, enroll `ConversationAsyncProjectionHandler` (`ProjectAsync`, `ReconcileAsync`, retry, rebuild) and `ConversationProjectionReadStore` in `SharedProjectionEpochCoordinator`, register the route in `SharedEpochProjectionTypes`, record the SDK epoch/journal control keys in an ADR 0005 addendum, and verify list read latency against SM-C2.
2. **Conditional publication record:** Capture the expected prior generation/epoch/ETag, the winning conditional `Commit` write, and the newly selected serving generation.
3. **Concurrent and post-cut append preservation:** Commit new events to existing streams and create brand-new conversation streams *after* `ReleaseAppendFenceAsync` and *before* `Commit` and catch-up finish. Prove every post-cut append journals durably, survives the epoch switch, and appears in the active generation without loss or watermark regression.
4. **Zero-history race proof (critical for fresh tenants):** Race a first conversation creation/append *between* a clean zero-history certification and `Commit` / reopening. Prove the tenant does **not** publish or expose `Current(empty)` hiding the committed conversation.
5. **Interruption, retry, and superseded-completion matrix:** Inject hard interruptions (process kill, Dapr sidecar restart, transport timeout) at four exact boundaries and retry the exact same `operationId` and pending dispatches:
   - **I-1:** Mid-capture before `SealCaptureAsync` → clean abort or deterministic resume; zero serving-state mutation.
   - **I-2:** Mid-`Accumulate` / before `Finalize` → non-serving scratch resumes idempotently; readers keep seeing prior safe state.
   - **I-3:** After `Stage` before `Commit` → retry commits the exact staged generation once; readers never observe partial state.
   - **I-4:** After conditional `Commit` persists in Redis but *before* HTTP response acknowledgement, `CompleteCaptureAsync`, or post-cut journal catch-up → retry returns `AlreadyCompleted` / `Committed`, finishes `CompleteCaptureAsync` and catch-up cleanly, and does not double-apply events.
   - **Superseded completion:** Submit a delayed/stale completion or stale-lease live write from a prior epoch/operation ID after `Commit` → verify conditional rejection with zero overwrite or watermark regression.

### Gate 5 — Persisted and query-visible parity (Owners: Platform + EventStore + Conversations Projection)

1. **Store-to-source reconciliation:** Compare the persisted Redis records (selected epoch/generation, `projection:conversations-index:{base64url(tenantId)}` entries and watermarks, `conversation` details, `resolution-proof`) against the sealed source cut plus post-cut delivery receipts through a recorded verification barrier with zero unaccounted pending dispatches.
2. **Full-page query parity:** Paginate `conversation-list` from first page to terminal null cursor through the deployed public and internal paths (pre-reopen diagnostic or scoped verifier) and compare every row against an independently computed authorized result set.
3. **Isolation & negative auth checks:** Verify an unaffected healthy peer tenant's persisted index ETag and list output are byte-identical before and after recovery, and confirm cross-tenant credentials still receive `Forbidden`.

## Rollback and point of no return

### Why immediate-parent rollback (`a84aa527` / `08cf8cd4^`) is uniquely hazardous

Unlike the pre-v2 binary (`61711c3a`, which rewrites v2 to v1 and is automatically detected as `Rebuilding` after roll-forward), the immediate parent `a84aa527367058d23d962061913a357bdf79d9ae` writes **schema version 2 `Ready(empty)`** (`schemaVersion = 2, lifecycle = 2, watermarks = {}`) via `ConversationTenantIndexInitializer` → `InitializeTenantIndexAsync` (create-only ETag `""`).

- **Point of no return on an unfenced write:** Once `a84aa527` writes `Ready(empty)` to Redis for a tenant whose index was missing (or whose first `TenantCreated` arrived after a conversation committed with no index key), **roll-forward to `08cf8cd4` does NOT detect or downgrade that record.** On disk it is indistinguishable from a legitimate empty `Ready` index.
- **Consequence:** Any scope with suspected index loss, rollback overlap without proven write fencing, or unknown provenance MUST remain read-fenced even *after* rolling forward to `08cf8cd4`, until Gates 1–5 pass.

### Platform fencing rule (hybrid strategy)

- **During rollback or mixed-version overlap with `a84aa527`:** Use a **whole-route read fence and whole-writer pause/hold** across the deployment (zero custom per-tenant pub/sub routing).
- **After roll-forward to `08cf8cd4` (zero `a84aa527` replicas running):** Lift the write fence (as `08cf8cd4` cannot write false `Ready(empty)`) and retain a **tenant-scoped read fence** on missing, legacy, rollback-provisioned, and suspect-`Ready` scopes (or keep the whole-route read fence if tenant-scoped enforcement cannot be proved at ingress, gateway, and domain `/query`).

### Platform Dapr/Redis rollback rehearsal against `a84aa527` (`08cf8cd4^`) — PENDING

Run this rehearsal on a production-equivalent Platform deployment (`2673f5f0`) with synthetic tenants, real EventStore (`573d2757`), real Dapr sidecars, and real Redis, reusing the **same logical read-model keyspace** across binary swaps in each arm.

**Mandatory environment capture (attach to rehearsal receipt):**
- Exact container image digests and Git commits for `conversations-api`, `conversation` (`08cf8cd4` and `a84aa527`), `eventstore`, and `tenants`; route-catalog fingerprint; Dapr CLI/runtime and Redis versions; Dapr app IDs (`conversations-api`, `conversation`, `eventstore`); `EventStore:Projections:ReadModelStateStoreName` component name and Redis key prefix; Redis `maxmemory-policy` / persistence config confirming no TTL and no eviction on `projection:conversations-index:*`; verified ETag CAS and create-only (`first-write`) semantics on the Redis state component.
- Effective policy snapshot for ingress routes, gateway query policy, Dapr invocation allowlists, pub/sub `tenants.events` subscription/DLQ, and background workers. **Do not assume a Dapr invocation allowlist fences `/tenants/events` pub/sub deliveries or same-process background workers — probe every surface independently.**

| Step | Arm / Binary | Action | Exact verification & pass/fail gate |
| --- | --- | --- | --- |
| **1. Baseline** | Clean arm · `08cf8cd4` | Seed five disposable synthetic scopes: **(S1)** populated tenant with ≥2 streams including one unprojected/pre-enrollment stream, **(S2)** independent healthy control tenant, **(S3)** v1 legacy index fixture, **(S4)** rollback-provisioned tenant candidate, **(S5)** genuinely empty tenant candidate. Verify S1 list and detail, then delete *only* S1's `projection:conversations-index:{base64url(S1)}` in Redis and restart app + sidecar. Preserve source streams, detail keys, dispatch ledgers, and Tenants auth keys. Redeliver exact `TenantCreated` for S1. | S1 list returns `Unavailable` (`503`); Redis key stays absent; S1 detail key ETag is unchanged and detail reads `Rebuilding` / `mixed_generation`; single-stream replay moves S1 to v2 `Rebuilding` (`200`, verified row only); S3 reads `Rebuilding`; S2 stays `Current` with unchanged ETag. |
| **2. Unfenced hazard control (isolated, disconnected from traffic)** | Isolated control arm · `a84aa527` → `08cf8cd4` | Deploy `a84aa527` (`08cf8cd4^`) with no fences on isolated disposable scopes: **(H1)** populated tenant after index deletion + exact `TenantCreated` redelivery; **(H2)** delayed first `TenantCreated` after a conversation commits with no list key. Then roll forward to `08cf8cd4` over H1/H2's persisted Redis keys. | Confirm `ConversationTenantIndexInitializer` ran and wrote `schemaVersion=2, lifecycle=2 (Ready), watermarks={}` via create-only write. Authorized member probe on `a84aa527` captures **false `Current(empty)` (`200`)** despite durable history. After roll-forward to `08cf8cd4`, private diagnostic probe proves `08cf8cd4` **still trusts** that persisted `Ready(empty)` shape (confirming why read fences must stay closed after roll-forward). Keep H1/H2 isolated from the fenced arm. |
| **3. Apply whole-route read & whole-writer fences BEFORE deploying `a84aa527`** | Fenced arm · `08cf8cd4` | Before any `a84aa527` instance starts: **(a) Whole-route read fence:** block `GET /api/v1/conversations` at public ingress AND block `conversation-list` at gateway `POST /api/v1/queries/submit` and domain `POST /query`, drain in-flight requests, and purge cached list results. **(b) Whole-writer fence:** pause/hold `tenants.events` delivery to `a84aa527` durably (never ACK-drop) and disable/block EventStore projection dispatch, retry, reconcile, and rebuild writes (`EventStore:Projections:WorkersEnabled=false` or Dapr invocation deny on `/project*`) toward `a84aa527`. Keep tenant authorization active. | All affected read entry points return fenced/degraded rejection before parent deploy; zero in-flight list queries remain; pub/sub subscription and projection dispatchers hold work durably with zero ACK-drops; unauthorized callers still receive `Forbidden`. |
| **4. Prove fences under `a84aa527` overlap and restarts (before roll-forward)** | Fenced arm · `a84aa527` running (overlap + app/sidecar restart) | Deploy `a84aa527`. With valid affected-tenant credentials, probe public ingress, gateway query submit, and domain `/query` before overlap, during overlap, and after app + Dapr sidecar restarts. Trigger `TenantCreated` first delivery (S4, S5), exact redelivery (S1, S3), and live/retry/rebuild projection deliveries through deployed paths. | **Zero** affected probes return `Current` (100% blocked or degraded). Pair every ingress/gateway/delivery log line with before/after Redis inspection (`EXISTS`, `schemaVersion`, `lifecycle`, `watermarks`, `ETag`): prove `a84aa527` created or mutated **zero** affected keys, every held delivery is durably accounted for, and any allowed write is attributed to compatible `08cf8cd4`. |
| **5. Roll forward WITHOUT reopening affected scopes (after roll-forward)** | Fenced arm · redeploy `08cf8cd4` (or recovery successor) + restart | Redeploy `08cf8cd4` while keeping affected list scopes fenced (whole-route or verified tenant-scoped read fence; if tenant-scoped, verify healthy peer S2 reads `Current` as positive control). Include a fenced scope carrying the persisted suspect `Ready(empty)` record from Step 2 (H1/H2 copy) alongside S1, S3, S4, and S5. Repeat all public and internal list probes before and after app + Dapr sidecar restart. Release held deliveries only once zero `a84aa527` replicas remain. | **Zero** external or internal callers see `Current` on any fenced scope — **including the fenced suspect-`Ready(empty)` scope**, even when a private diagnostic probe confirms the on-disk `Ready` shape. Confirm zero `a84aa527` replicas remain eligible; absent keys (S1, S5) remain absent after `TenantCreated` redelivery; S3 and partial S1 read `Rebuilding` on diagnostic probe; held deliveries survive restart and drain through compatible `08cf8cd4` with zero loss and zero double application; S4 (provisioned during rollback) stays fenced regardless of absent or suspect-`Ready` state. |

### Abort triggers during production rollback or recovery

- Any probe on an affected scope returns `Current` (`200`) before Gates 1–5 and Step 5 pass → immediately keep/restore ingress + gateway + domain fences and halt rollout.
- Any Redis mutation on an affected tenant-index key attributed to `a84aa527` or an unrecognized writer → mark scope suspect-provenance, keep read fence closed, and require full Gate 1–5 recovery.
- Any unacknowledged drop of a `tenants.events` or projection delivery, or any watermark regression → halt drain and investigate from preserved EventStore streams.

## Coexistence and backfill

### Coexistence rules across `08cf8cd4`, `a84aa527`, and the SDK-enrolled successor

1. **No concurrent mixed writers on affected keys:** `a84aa527` (`ConversationTenantIndexInitializer` + CAS writer) and `61711c3a` (v1 writer) must never hold write eligibility against shared `projection:conversations-index:*` keys alongside `08cf8cd4` or the `SharedProjectionEpochCoordinator`-enrolled successor.
2. **Read coexistence:** Compatible readers (`08cf8cd4`) safely read v1 (`Rebuilding`), v2 `Rebuilding`, and absent (`Unavailable`), but cannot distinguish legitimate `Ready` from `a84aa527`-created suspect `Ready(empty)`. External read fencing at ingress, gateway, and domain `/query` bridges that gap until epoch-backed cutover replaces untrusted records.
3. **Backfill mechanics (no ad-hoc backfill):** Per [ADR 0005](../../../../../docs/adrs/0005-conversation-derived-key-lifecycle.md), readers and ad-hoc jobs never backfill. Full tenant-wide recovery runs exclusively through the resumable, partitioned EventStore shared-source rebuild (`SharedProjectionSourceBeginProducer` → `POST /project/rebuild/shared/v1`), bounded to `200` owners per `BeginPart` (`≤ 524,288` bytes) and `≤ 2 MiB` per owner `AccumulatePart` request, with `operationId` idempotency across crashes and restarts.
4. **Live updates during backfill:** Ordinary appends pause only during the bounded `BeginCaptureAsync` → `SealCaptureAsync` → `ReleaseAppendFenceAsync` window (`AppendFenceHeld = true`). Post-cut appends commit normally to EventStore and journal durably through `SharedProjectionEpochCoordinator` for post-cut catch-up; actor erasure stays fenced until `MarkOwnersAccumulatedAsync`.

```mermaid
sequenceDiagram
    participant Op as Operator / Platform
    participant ES as EventStore Roster & Producer
    participant Dom as Conversations Domain (/project/rebuild/shared/v1)
    participant Redis as Dapr/Redis Read-Model Store

    Note over Op,Redis: Affected list routes fenced at ingress, gateway, and /query
    Op->>ES: Install certified coverage / clean-empty receipt (IInstallationCoverageAuthority)
    Op->>ES: POST shared-source-rebuild/{operationId} (CatalogFingerprint)
    ES->>ES: Settle PendingIntents -> BeginCapture (AppendFenceHeld = true)
    ES->>ES: Scan 1..Sequence per owner -> SealCapture (InventoryFingerprint)
    ES->>Dom: BeginPart / Begin (sealed watermarks + fingerprint)
    ES->>ES: ReleaseAppendFence (concurrent appends resume to coordinator journal)
    loop Every sealed owner (bounded <= 2 MiB parts)
        ES->>Dom: Accumulate / AccumulatePart / AccumulateComplete
        Dom->>Redis: Write non-serving epoch/generation state
    end
    ES->>ES: MarkOwnersAccumulated (release erasure hold)
    ES->>Dom: Finalize -> Stage -> Commit (conditional epoch switch)
    Dom->>Redis: Atomic epoch pointer switch + drain post-cut journal
    ES->>ES: CompleteCapture
    Op->>Redis: Verify Gate 5 persisted & query-visible parity
    Op->>Op: Lift list fence for verified scope & run post-reopen probes
```

## Cutover sequence

| Phase | Owner | Action | Entry gate | Mechanical parity / pass check | Abort / fallback path |
| --- | --- | --- | --- | --- | --- |
| **Phase 0 — Containment** | Platform | Keep affected list routes fenced at `GET /api/v1/conversations`, gateway `/api/v1/queries/submit`, and domain `/query`; preserve all EventStore streams and derived keys | `08cf8cd4` deployed | All affected list probes blocked or `Unavailable`/`Rebuilding`; zero false `Current`; Story 16.4 remains `backlog` | Do not advance; keep fences closed |
| **Phase 1 — Rollback rehearsal** | Platform (with EventStore & Conversations) | Execute Steps 1–5 of the Dapr/Redis rollback rehearsal against `a84aa527` (`08cf8cd4^`) on production-equivalent staging | Clean synthetic rehearsal topology + image digests recorded | Step 2 reproduces hazard; Steps 3–5 prove zero false `Current` before and after roll-forward (including fenced suspect-`Ready` scope) and zero unattributed Redis writes | Fix fence gap in Platform policies/subscriptions and re-run Steps 3–5 from clean fixture |
| **Phase 2 — Authority & SDK handler rollout** | EventStore + Conversations + Platform | Deploy production `IInstallationCoverageAuthority`, enable `EventStore:SharedProjectionSourceCapture:EnabledDomains = ["conversation"]`, and deploy `IAsyncDomainSharedProjectionRebuildHandler` + `SharedProjectionEpochCoordinator` reader/writer (with ADR 0005 addendum & SM-C2 check) | Phase 1 rehearsal receipt signed | Health checks pass; uninstalled writes reject before persistence; `/project/rebuild/shared/v1` responds to authorized `eventstore` caller; SM-C2 list read check passes | Roll back behind active whole-route read & whole-writer fences per Phase 1 procedure |
| **Phase 3 — Census & fenced capture** | EventStore | Install certified `CoverageReceipt` + `WriterEnforcementReceipt` (legacy backing-store scan or `IsCleanInstall = true`) and invoke `POST /api/v1/admin/projections/{tenantId}/conversation/{projectionType}/shared-source-rebuild/{operationId}` (`GlobalAdministrator`, 64-hex `CatalogFingerprint`) through `BeginCapture` → `SealCapture` | Phase 2 live + Gate 1 writer audit passed | Durable `SharedProjectionSourceCaptureProgress` sealed with matching `CaptureOwnerCount`, `CaptureInventoryFingerprint`, and zero unresolved `PendingIntents`; concurrency race proof passed | `AbortUnsealedCapture` / `AbortRejectedCapture`; keep tenant fenced |
| **Phase 4 — Replay, cutover & catch-up** | EventStore + Conversations Projection | Run `Begin` → `Accumulate*` → `Finalize` → `Stage` → `Commit` → `CompleteCapture` and drain `SharedProjectionEpochCoordinator` post-cut journal through verification barrier | Phase 3 sealed cut | Gate 3 full-input manifest matches sealed cut with zero gaps; Gate 4 kill/retry & superseded-completion checks pass; post-cut appends present with monotonic watermarks | Retry exact `operationId` (idempotent); if non-recoverable, keep fence closed and preserve state |
| **Phase 5 — Parity & go/no-go reopen** | Platform (verifying EventStore + Conversations receipts) | Cross-verify Gate 5 persisted Redis state and full paginated query parity, peer tenant untouched, cross-tenant `Forbidden`; lift list fence for the verified scope only; run post-reopen probes on every list route | Gates 1–5 + Phase 1 rehearsal receipts linked in protected operator record | Post-reopen probes match proven serving generation on every list path; zero unaccounted dispatches; `Current(empty)` only with durable empty-scope proof | Immediately re-apply read fence on any mismatch, unaccounted delivery, or uncertain provenance |

## Communication and decommission

- **Concise operator summary & handoff link:** [`module/platform-handoff.md`](../../../../../module/platform-handoff.md#tenant-index-recovery-and-rollback-ad-7-stories-162-and-164) remains the concise operator summary pointing to this plan for the full phased cutover, architecture trade-offs, and rollback rehearsal tables.
- **Protected operator receipt (no PII or secrets):** Correlate route decisions, delivery logs, and persisted Redis state in a protected operator record linking:
  1. **EventStore:** deployed `IInstallationCoverageAuthority` identity, `CoverageReceipt`, `WriterEnforcementReceipt`, `operationId`, `CaptureRevision`, `CaptureOwnerCount`, `CaptureInventoryFingerprint`, and per-stream `(Sequence, Position, HistoryFingerprint)`.
  2. **Conversations Projection:** full-input replay manifest, per-stream watermarks, conditional `Commit` epoch/generation/ETag proof, interruption/retry results, SM-C2 check, and post-cut catch-up verification barrier.
  3. **Platform:** both binary digests (`08cf8cd4` and `a84aa527`), catalog fingerprint, Dapr/Redis versions and store config, effective read/write fence matrix, Step 1–5 rehearsal results before and after roll-forward, and post-reopen probe results.
  - Omit event bodies, conversation content, credentials, and raw tokens from all receipts.
- **Ticket & qualification discipline:**
  - Leave Story 16.4 (`16-4-recover-missing-and-legacy-tenant-indexes-truthfully`) **open (`backlog`)** until all owner receipts and post-reopen probe confirmations are attached.
  - Keep Story 9.3 fresh-tenant installed-package qualification blocked on `08cf8cd4` (do not seed an index to pass it).
  - Keep tenant erase qualification separate from Story 16.4 recovery.
- **Decommission gate:** Retire rollback compatibility fences for `a84aa527` only after (a) zero `a84aa527` or pre-v2 images remain deployable in active Platform release channels, (b) every affected and unknown-provenance tenant scope has passed Phase 5 reopening or explicit disposition, and (c) the post-cutover soak window completes with zero false-`Current` or watermark-regression alerts (Platform names the soak duration and protected receipt path before Phase 1; see `OQ-2`).

## Open questions

| ID | Question | Owner | Needed by |
| --- | --- | --- | --- |
| **OQ-1** | Which EventStore component/package implements `IInstallationCoverageAuthority` and the provider-specific backing-store key scan for `{tenantId}:conversation:*`? | EventStore owner | Before Phase 2 |
| **OQ-2** | Where is the protected operator receipt stored, what is the post-cutover soak window duration, and does Platform have a tenant-scoped read-fence knob for post-roll-forward steady state (or will it retain the whole-route read fence until all scopes recover)? | Platform owner | Before Phase 1 rehearsal |
| **OQ-3** | What is the exact ADR 0005 addendum entry for `SharedProjectionEpochCoordinator`'s control/journal keys, and does the enrolled read path stay within the SM-C2 P95 budget? | Conversations Projection owner | Before Phase 2 |
