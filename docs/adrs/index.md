# Architecture Decision Records

This tracker lists decisions required before dependent Conversations behavior is implemented. Story 1.1 creates the decision scaffolding only; future stories must link to an accepted ADR, an approved readiness-gate decision, or an explicit waiver before implementing dependent behavior.

## Readiness Sources

- [Readiness Gates](../../_bmad-output/implementation-artifacts/readiness-gates.md)
- [Readiness Gate Decisions, 2026-05-17](../../_bmad-output/implementation-artifacts/readiness-gate-decisions-2026-05-17.md)

## Decision Topics

| Topic | Current source | Status |
| --- | --- | --- |
| Idempotency contract | [ADR 0001](0001-idempotency-contract.md) | Accepted |
| Conversation project assignment ownership | [ADR 0002](0002-conversation-project-assignment-ownership.md) | Accepted |
| Projection read-store population proof | [ADR 0003](0003-projection-read-store-population-proof.md) | Accepted |
| Projection proof supersession lifecycle | [ADR 0004](0004-projection-proof-supersession-lifecycle.md) | Accepted on 2026-12-24 for [Checkpoint A](../release-evidence/projection-proof-history-validation-v1.md) with zero current heads |
| Conversation derived-key ownership, lifecycle, and rollback | [ADR 0005](0005-conversation-derived-key-lifecycle.md) | Accepted (2026-11-16; owner approval bound to its digest in `docs/release-evidence/derived-key-lifecycle-decision-v1.json`) |
| Tenant index recovery, shared epoch keys and HP-LIST measurement | [ADR 0005 addendum](0005-shared-epoch-addendum.md) | [Accepted by both owners on 2026-12-25](#adr-0005-addendum-approval) |
| Tenant projection freshness | Readiness gate decision plus ADR required for production durability | Proposed |
| Governance audit pairing | ADR required before governance commands | Proposed |
| Event schema evolution | ADR required before versioned events | Proposed |
| Redaction replay | ADR required before redaction behavior | Proposed |
| Party hydration degraded states | Readiness gate decision plus ADR required before read hydration | Proposed |
| FrontComposer trust boundaries | ADR required before admin UI contracts | Proposed |
| Retention, deletion, tombstoning, legal hold, export, and derived-index lifecycle | Readiness gate decision plus ADR required before governance lifecycle behavior | Proposed |
| EventStore envelope ownership | Readiness gate decision exists | Decided externally |
| Command availability metadata | Readiness gate decision exists | Decided externally |
| Temporal evidence anchor | Readiness gate decision exists | Decided externally |
| Projection freshness blocking semantics | Readiness gate decision exists | Decided externally |

## ADR 0005 addendum approval

On 2026-12-25 the requester, acting as the Conversations projection owner
and release owner, approved the exact [shared epoch addendum](0005-shared-epoch-addendum.md)
with the decision “I approve this exact addendum as both owners”.

| Approved subject | SHA-256 of the reviewed file |
| --- | --- |
| `conversations-derived-keys-v3` lifecycle and matched two-page HP-LIST design | `77dd46009275a5f6017f2221a55cd927ae840558c23f5e7d4374ae29afd7bb03` |

The reviewed text retains its original proposal heading to preserve its
digest. This decision covers the design only. Measurement, deployed source
coverage, the signed Platform rehearsal and reopening still require their
own evidence.

## Template

Use [ADR 0000](0000-template.md) for new decision records.
