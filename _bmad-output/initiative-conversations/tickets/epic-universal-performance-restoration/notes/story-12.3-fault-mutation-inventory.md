# Story 12.3 fault mutation inventory

The [frozen Story 12.3 spec](../tickets/story-implement-correctness-preserving-list-open-optimization-and-migration-behavior-plan.md)
requires both native fault scenarios and a mutation matrix. The following
table separates the two types of evidence. A native check exercises injected
state or an adapter failure against the unmodified candidate. A compiled
mutation changes production source in a disposable copy and requires the
named blocker. A receipt mutation only checks that the proof tool rejects or
forwards bad evidence. A dash means no dedicated compiled mutant exists.

| Fault or invariant | Native check | Dedicated compiled mutation |
|---|---|---|
| Extra read fan-out | AC-12.3-01 measures page 1, page 2 and Open at all three scales. | `real-fanout-unbounded` adds a redundant Open read. |
| Cold serializer metadata omission | AC-12.3-01 gates overlapping cold List and Open requests and checks the same-key/batch retry, warm traces and zero writes. AC-12.3-02 also checks that malformed data and missing metadata for an unrelated type do not trigger retries. | — |
| Missing tenant index | AC-12.3-02 checks List is unavailable and Open is non-disclosing. | `real-invalid-state-fail-closed` treats the missing index as ready. |
| Duplicate indexed identity | AC-12.3-02 checks contradictory List and rebuilding Open. | `duplicate-index-row` permits multiple matches during Open. |
| Stale detail against a newer index | AC-12.3-02 changes only the generation position and checks withholding, rebuilding and suppression of the continuation. | `stale-detail` omits the indexed-summary match. |
| Advanced summary against an older watermark | AC-12.3-02 checks a contradictory index. | `advanced-watermark` permits an advanced summary. |
| Malformed index lifecycle/schema and known fields | AC-12.3-02 checks invalid lifecycle/schema, known fields and sibling summaries. | `malformed-lifecycle-schema` accepts an unknown index version. `malformed-sibling-summary` accepts missing sibling freshness during Open. |
| Malformed or incomplete detail JSON | AC-12.3-02 checks invalid details/wrappers, including parseable malformed fields. | `malformed-detail-wrapper` misreports a deserialization failure. `incomplete-detail-header` silently defaults an absent lifecycle during List. |
| Misfiled detail under a tenant key | AC-12.3-02 checks withheld List, forbidden Open and no foreign summaries. | `misfiled-detail` reclassifies a tenant mismatch as rebuilding. |
| Pending dispatch | AC-12.3-02 checks the pending row is withheld while its healthy sibling remains visible. | `pending-dispatch` ignores the pending Open marker. |
| Inconsistent ledger identity | AC-12.3-02 checks that a mismatched ledger withholds the row. | `inconsistent-ledger` removes the ledger tenant check. |
| Inconsistent bulk response | AC-12.3-02 checks a malformed provider response. | `inconsistent-bulk-response` misreports the provider inconsistency as forbidden. |
| Stored generation-token conflicts | AC-12.3-02 checks v1/token contradiction, malformed tokens and rejection of a stale valid-shaped token with changed rows. | `legacy-index-with-token`, `malformed-optional-token` and `stale-generation-token` each trip their own assertion. |
| Read-side repair | AC-12.3-02, AC-12.3-03 and AC-12.3-04 assert no unauthorized writes. | `real-read-side-repair` writes an index during a read. |
| Tenant/cursor collision | AC-12.3-03 checks tenant separation and unauthorized cursor outcomes. | `real-tenant-disclosure` ignores the continuation guard. |
| Legacy migration and cursor continuity | AC-12.3-03 exercises legacy records and prior-binary compatibility. | `real-transition-unsafe` replaces the generation digest with a constant. |
| Retry, out-of-order delivery and equal-position conflict | AC-12.3-03 exercises deterministic convergence with retained state. | `real-replay-nondeterministic` removes the dispatch tie-breaker. |
| Concurrent lifecycle writes | AC-12.3-03 checks no lost updates and readable materialized state. | — |
| Deletion, interrupted rebuild, replay and rollback | AC-12.3-03 checks partially published reads, SDK retry, persisted state and prior-binary replay. | — |
| Dapr partial write before detail | AC-12.3-04 blocks the detail write after publishing the pending index marker. | `partial-write-before-detail` ignores incompleteness that has not reached the indexed page. |
| Dapr partial write after detail | AC-12.3-04 blocks the index merge after committing the detail. | `partial-write-after-detail` treats the partially persisted conversation as nonexistent. |
| Dapr latency | AC-12.3-04 injects delay into the reads and runs concurrent Opens over the real adapter. | `healthy-latency` prematurely cancels the healthy page read. |
| Dapr mid-page outage | AC-12.3-04 stops the sidecar after the index read, before the actual page bulk read. | `mid-page-store-outage` maps the outage to the wrong page outcome. |
| Dapr full outage | AC-12.3-04 also runs List and Open while the sidecar is stopped, then restarts it. | `full-store-outage` misreports the failed detail GET as forbidden instead of unavailable. |
| Dapr misfiled poison | AC-12.3-04 overwrites a tenant's detail key with a different tenant's payload and checks non-disclosure. | `stored-poison` returns the row the page verifier marked inconsistent. |
| Dapr malformed persisted record | AC-12.3-04 writes type-invalid summary/detail fields through the live store and checks fail-closed reads. | `malformed-redis-record` misreports the List deserialization failure as forbidden. |
| Dapr retry | AC-12.3-04 repeats a partially completed write and checks both queries recover. | `partial-write-retry` leaves the matching pending dispatch in place. |
| Dapr concurrency | AC-12.3-04 runs six competing writers and checks the final page. | `concurrent-write-loss` replaces retained sibling rows instead of merging them. |
| Public query contract | AC-12.3-05 checks frozen snapshots, interfaces, filters, ordering, cursors, nested wire shapes and denied/absent equivalence. | `real_public_contract_ordering_mutation` reverses the ordinal tie-breaker. No separate wire-name or interface mutant. |

The [131-case admitted JUnit inventory](../../_bmad/scripts/tests/story-12.3-fault-matrix-cases.txt)
also includes proof-tool checks for missing or stale receipt bindings, terminal run
errors, incomplete scale profiles, narrowed JUnit coverage, committed scenario drift,
source and predecessor drift, schema closure, ADR and key grammar drift, synthetic lane failures, and forbidden SDK calls,
including staging `VerifyAsync`. Those mutations validate proof admission.
They do not count as compiled production mutants. The new compiled probes
require the exact named failed test and scenario diagnostic, the exact proof
blocker set, and restoration of the proof fixture. They check the original
source and unmangled binaries are unchanged. Where the native lane tests both
entry points or several malformed JSON variants of the same fault family, the
table identifies the particular path each mutant proves. The frozen
AC-12.3-07 language has not been changed.
