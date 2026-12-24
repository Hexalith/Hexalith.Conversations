# ADR 0004 — Projection proof supersession lifecycle

- Status — Proposed. Acceptance requires a named release owner's dated approval
  of these exact bytes and the [chain schema](../release-evidence/projection-proof-chain-v1.schema.json)
  in the generated Checkpoint A record. Editing either invalidates approval.
- Date — 2026-12-24
- Decision owners — Conversations projection owner and release owner
- Scope — Story 13.1, FR-20 / SM-C1, [ADR 0003](0003-projection-read-store-population-proof.md)

## Context

Story 6.2 recorded production and promotion at `856ee997cd35eb1d432fcb288a75a7b5bf3c5b58`, finalized one test
binding at `850228fcbd99ea35005fb329100e930d83b222c1`, measured the story candidate at `2971ab79efcf3ef11d4fba7b9139d7cae457a3f9` and closed
at `e480c3f3176cdc3d911baf91eb3e7a8cd38874aa`. The promotion and closure each moved seven gitlinks, with
different membership. The original validator's requirement that dependencies
stand still cannot establish assurance for later releases.

## Decision

Keep signed v1, the v2 JSON and Markdown, all three xUnit receipts, the binding
resolution sidecar and the Story 7.4 and 9.2 records immutable. The Story 6.2
closure record is the Markdown blob located by Story 7.4. Resolve raw blobs
and modes at their recorded commits, including EventStore's own tree at
`e645901928eed9759e28e1086f23dc96875c3ac3`. Historical PASS attests to those identities only. Remote availability
and worktree cleanliness are observations from the original promotion gate.
Later commits cannot reproduce those observations.

Checkpoint A permits **zero current heads**. Each predecessor file is bound
by its full lowercase SHA-256. Report promotion separately from production to
closure and story candidate to closure. For later drift compare the closure
with committed HEAD over the historical file inventory and all root gitlinks,
including additions and removals. A moved gitlink identifies a dependency
revision, without requiring the corresponding worktree to match it.

A future checkpoint must explicitly admit exactly one approved current head.
Each successor must bind its immediate predecessor artifacts, identify the
candidate and list each changed dependency by path, old and new identity,
named owner and rationale. Projection code, hosting or dispatch dependencies,
store and query behavior, tests and platform pins require review. In-scope
drift without a successor blocks current assurance with
`PROJECTION_PROOF_SUPERSESSION_REQUIRED`. Unrelated drift remains disclosed.
The successor needs fresh deterministic, gateway/Dapr, persisted state, query,
tenant isolation, deletion and replay evidence under ADR 0003. Later closure
must verify the full chain and rerun the latest approved head.

## Consequences

The release owner approves this lifecycle only. Historical verification and
approval grant no readiness, release authority, waiver or hold lift. They
change no behavior. To roll back, withdraw the additive checkpoint records
and tooling together and restore the ADR index. Recheck all frozen hashes
and the empty evidence diff. Never promote v2 to current during rollback.

## Alternatives considered

Editing v2 would erase the original basis for review. Comparing its source
hashes to today's checkout would reject legitimate later work. Treating a
passing historical run as current would hide dependency drift.

## Verification and approval

Use Python 3.12+ from the repository root outside routine CI.

```sh
python3 scripts/verify_projection_proof_history.py --repository .
python3 scripts/verify_projection_proof_chain.py --repository . --no-current-head
python3 scripts/generate_projection_proof_history_validation.py --repository . --print-payload
```

The last command prints the review payload and its SHA-256 without publishing.
The digest covers sorted, compact UTF-8 JSON with literal Unicode and no trailing
newline. Review the committed inventory, both schema digests and the ADR digest.
After explicit approval, supply a regular JSON file with exactly these fields
to the generator via `--approval FILE`.

| Field | Required value |
| --- | --- |
| `decision` | `approved` |
| `role` | `release-owner` |
| `approver` | Release owner's name |
| `decidedAtUtc` | Decision time in `YYYY-MM-DDTHH:MM:SSZ` form |
| `boundAdrSha256` | Reviewed ADR digest |
| `boundChainSchemaSha256` | Reviewed chain schema digest |
| `boundSignablePayloadSha256` | Reviewed payload digest |

The owner supplies the decision through a trusted channel. Digest matching
checks scope and freshness. It cannot authenticate the person. Retain the
decision with the generated JSON and Markdown. A changed input needs a new
review. Do not edit the decision text to indicate acceptance.
