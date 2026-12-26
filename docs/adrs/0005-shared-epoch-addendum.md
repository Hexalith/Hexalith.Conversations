# ADR 0005 addendum — tenant index recovery with shared epochs

**Proposed, 2026-12-25.** The Conversations projection and release owners
must approve this successor before enrollment for Story 16.4. The
[signed ADR 0005](0005-conversation-derived-key-lifecycle.md) and its
evidence remain unchanged. This proposal grants no deployment or reopening
approval.

## Context

The current writer uses `FullReplay` for one conversation. Its index update
can verify individual rows but cannot discover a stream with no row. The
removed tenant initializer could publish `Ready(empty)` after index loss.
Rolling forward leaves that value indistinguishable from a legitimate empty
collection. Readers cannot infer coverage from its bytes, a successful
conditional write or a healthy Tenants checkpoint.

## Decision

Use `conversations-derived-keys-v3` for generation selection. EventStore
alone owns history. Keep one Conversations projection route for
`conversation` / `conversation-read-model`. Replace `FullReplay` with
`SharedEpoch` and implement `IAsyncDomainSharedProjectionPartitionedRebuildHandler`
only after EventStore can certify coverage, register the writer for zero
owners before `BeginAsync`, and deliver original dispatch identity and
verified native proof to the journal fold. Today's ordinary dispatch registers
on events and passes individual events without those bindings.

### Keys and lifecycle

Use the configured `EventStore:Projections:ReadModelStateStoreName` throughout
the rebuild. The EventStore SDK at `1b4c6f5a6d5cdb407686a8726feb6cc0838da47e`
derives and owns the physical keys below. Conversations produces logical
mutations only. Keep the seven ADR 0005 key templates as logical names for
the tenant index, conversation, dispatch ledger, resolution metadata,
selection, proof and fence. Never mix a raw legacy value into an epoch read.

In the table, `S` is the [SDK scope hash](../../references/Hexalith.EventStore/src/Hexalith.EventStore.Client/Projections/SharedProjectionScope.cs)
for the store, tenant and domain. Use the family as both the aggregate ID
and projection type and the literal `shared-epoch` as the batch ID.
The [batch scope](../../references/Hexalith.EventStore/src/Hexalith.EventStore.Client/Projections/ReadModelBatchScope.cs)
uses length-prefixed components and unpadded base64url SHA-256. `H` denotes
uppercase hexadecimal SHA-256 over UTF-8 bytes. `NUL` separates components.
`G` is a generation and `E` an epoch. The SDK serializes these and positions
as invariant decimal integers. The [session key builder](../../references/Hexalith.EventStore/src/Hexalith.EventStore.DomainService/DomainSharedProjectionRebuildSessionKey.cs)
derives `J` as unpadded base64url SHA-256 over tenant, domain, projection
type and operation ID, each prefixed by its four-byte big-endian byte length.

| Family and physical key | Writer, visibility and retirement |
| --- | --- |
| Epoch and journal · `shared-epoch:S` | The [coordinator](../../references/Hexalith.EventStore/src/Hexalith.EventStore.Client/Projections/SharedProjectionEpochCoordinator.cs) registers the sole writer and guards the lease, cut, stage, active generation and journal by ETag. The journal lives inside this record. Persist a delivery and its checkpoint before acknowledgement. Retain pending or failed work until the verified fold or covered replay records completion. Keep the epoch durable across restarts. |
| Generation · `shared-generation:S:G:H(logicalKey)` | Stage a complete replacement privately. Only the winning conditional commit selects it. Apply live, retry and reconciliation changes through the same coordinator. Retain the prior generation until no serving, retry or rollback dependency remains. Only SDK retirement may reclaim superseded values. |
| Streamed staging · `shared-epoch:S:stage-page:E:H(operationId):ordinal` and `shared-epoch:S:stage-key:E:H(operationId NUL logicalKey)` | The coordinator reserves each page and records its digest, keys and their positions. Reject conflicting retries. After promotion, clean only the staging metadata. On abort, remove the private staged values before retiring their metadata. |
| [Batch markers](../../references/Hexalith.EventStore/src/Hexalith.EventStore.Client/Projections/ReadModelBatchKeys.cs) · `hxrmb:v1:marker:<batchScopeHash>` and `hxrmb:v1:completion:<batchScopeHash>` | The SDK scopes each batch by its stable identity. Preserve any `:manifest` and `:scratch-compensation` records until the batch settles. Let the SDK retire terminal markers. Never infer tenant coverage from batch completion. |
| Delivery receipt · `shared-receipt:S:E:H(stream NUL position)` | The coordinator records the delivery digest on successful processing. Matching retries converge. Conflicts block publication. Retain receipts across epoch transitions while a late delivery can require them. These are separate from Platform's signed evidence. |
| Owner checkpoint · `shared-checkpoint:S:H(stream)` | The coordinator seeds the promoted owner's sequence and position and advances them with verified folds. Reject gaps and regression. Retain across epochs. A checkpoint alone cannot verify earlier bytes or certify tenant completeness. |
| [Captured identities](../../references/Hexalith.EventStore/src/Hexalith.EventStore.Client/Projections/SharedProjectionCapturedIdentityStore.cs) · `shared-identity-v1:<namespaceHash>` | The SDK binds scope, stream, operation and epoch to `:inventory:` pages, immutable `:node:` records and `:message:` identities. Keep sealed evidence through handoff and retries. Retire only through the SDK's fenced inventory lifecycle, independently of scratch cleanup. |
| [Chunks](../../references/Hexalith.EventStore/src/Hexalith.EventStore.Client/Projections/SharedProjectionChunkStore.cs) · `shared-chunk:S:H(purpose NUL identity):ordinal` | The SDK reserves, writes and verifies chunk counts and digests for large captures, deliveries, prepared folds or stages. Missing or conflicting parts block progress. Resume cleanup only after the parent releases its references. |
| [Rebuild session](../../references/Hexalith.EventStore/src/Hexalith.EventStore.DomainService/DomainSharedProjectionRebuildDispatcher.cs) · `readmodel:internal:shared-rebuild:v1:J` | The dispatcher fences begin pages with `shared-begin-lease:H(tenant NUL domain NUL projectionType)`. Session suffixes cover `:begin:` pages, `:transport:` parts and fragments, and `:partition:` manifests, chunks, hash pages and retirement records. Match the exact operation, catalog and inventory on resume. Reclaim private scratch through SDK completion or abort, preserving terminal retry evidence. |

No query writes, repair, independent backfill, eviction or time-based cleanup.
Only the dispatch ledger keeps its original `RedeliveryWindow` expiry.
Retry must preserve its deadline and permanent proof. Use complete replacement
generations in this proposal. Sparse copy-on-write pointers and cross-tenant
control indexes require separate review before use. Keep payload-bearing
scratch private and exclude event bodies, conversation content and credentials
from operational receipts.

### Migration and rollback

1. Follow the [Platform handoff](../../module/platform-handoff.md#tenant-index-recovery-and-rollback-ad-7-stories-162-and-164).
   Require a signed exact-build rehearsal before rollout. Fence all list
   routes and pause all projection and tenant-event writers during binary
   overlap. Hold deliveries durably. Once old writers are ineligible,
   drain held work through compatible writers under the read fence.
   Preserve legacy keys as evidence. Never seed, delete or rewrite
   production keys manually.
2. With registration enforced on every source writer, certify a complete
   tenant census or clean zero history. Settle intents, fence appends, seal
   owner counts, heads and fingerprints, then begin the epoch before releasing
   the append fence. Keep the existing erasure hold through accumulation.
3. Replay each sealed stream from sequence 1 through its head into bounded
   non-serving partitions. Limit begin parts to 200 owners and 512 KiB and
   accumulation parts to 2 MiB. Reconcile all owners, positions, fingerprints,
   dispatch identities and native proofs. Omit stale rows from the replacement.
   Any disagreement or gap blocks publication.
4. Journal concurrent appends, including new owners. Require the expected
   prior generation, lease and ETag for commit. Reject stale completions.
   Complete capture and verify catch-up to a recorded barrier. Preserve the
   serving generation and block promotion above 10,000 owners, 1,000 pending
   intents, 128 journal entries, 64 KiB of journal data or 512 KiB of epoch
   state. Never truncate to fit.
5. Authorize before reading. Pin list candidates, page validation, detail,
   ledger and advisory proofs to one selected generation. Recheck selection
   and reject a superseded cursor. Withhold unverified rows and unsafe
   continuations. Suppress `Current` on stale, degraded, mixed or incomplete
   reads. A racing first append must appear through catch-up or keep the
   tenant fenced, even after a certified empty cut.
6. On rollback restore whole-route and whole-writer fences before switching
   binaries. Never dual-write, reverse-copy keys or repeat side effects.
   Resume held work only through compatible replicas once old writers are
   ineligible. Rebuild from EventStore behind the read fence. Require the
   signed rehearsal and deployed Gates 1–5 before reopening. Probe all three
   routes immediately after reopening and restore the fences on any mismatch.

## Consequences

Generation selection gives all consumers one publication boundary. Retaining
two generations increases storage during recovery. Page validation adds
reads and must pass the HP-LIST check below.

## Alternatives considered

A tenant-index compare-and-swap alone cannot prove coverage or protect
post-cut appends. A second writer or read-side repair could recreate the
original false-empty failure. Continue to withhold affected lists until the
owners can certify recovery.

## Verification

Compare uninterrupted recovery with retries of the same operation before
seal, during accumulation, after stage and after a persisted commit with a
lost acknowledgement. Inspect Dapr/Redis state, monotonic watermarks, exact
authorized pages to the last cursor, peer ETags and denied cross-tenant reads.
Require zero lost or duplicated effects.

### Matched two-page HP-LIST design

Use the [approved SM-C2 method v2](../release-evidence/sm-c2-measurement-method-v2.md)
after key approval and enrollment. Preserve the unresolved v1 fixture-hash
disagreement. Remeasure the method's pinned baseline and the enrolled candidate
as a pair. Keep the workload and harness identical apart from approved
repetition constants. Record both revisions, dependency identities and the
environment before observation.

1. Use the same quiet host, Release, SDK 11.0.100, runtime 11.0.0, concurrency
   one, `-parallel none -maxThreads 1` and the method's environment restrictions.
   Warm both in-process production paths. Seed 100 matching synthetic summary, detail
   and dispatch records with equivalent verified coverage and authorization.
2. Time one operation as two `ConversationQueryHandler.ListAsync` calls through
   `ConversationProjectionReadStore`, using one business filter and the same
   ordering. Request 25 rows, then pass that response's cursor for the next
   25. Include authorization, generation selection and page validation.
   Require both pages current with the expected 50 distinct rows in order.
3. Alternate baseline then candidate four times. Each session has five
   unmeasured repetitions and 50 measured repetitions, each of 2,000
   operations. Pool all 200 raw samples per side in order. Never trim or
   selectively rerun. Drift or a failed session voids the pair.
4. Use nearest-rank P95 and the method's 10,000-resample bootstrap for
   candidate minus baseline. Require a 95% interval half-width at most 5% of
   baseline P95 and candidate P95 at most 1.05 times baseline. Missing,
   incomparable or noisy results are inconclusive. This design supplies no
   measurement and leaves the four-path release verdict unchanged.
