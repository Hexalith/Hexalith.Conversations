---
id: 7
type: story
title: "Restore focused conformance coverage"
parent: epic-portable-conformance-oracle
covers: [R1, R2]
context:
  - _bmad-output/test-artifacts/trace/traceability-matrix-epic-conversations--e9.md
  - _bmad-output/test-artifacts/trace/missing-cases-epic-conversations--e9.csv
  - docs/runbooks/current-change-validation.md
after: [6]
refined: true
hitl: true
risk: high
---

# Restore focused conformance coverage

## Description

Conversations Engineering covers the eight cases in the projection, baseline pointer, on-disk fixture, and signed-source groups, plus other retained cases handed off by Quality / CI. Quality / CI reviews the assertion strength and the mapping from each case to its passing evidence.

## Dependencies and handoff

- Story 9.6, case dispositions, supplies the reviewed case inventory, protected IDs, approved execution locations, and remaining obligations.
- Story 9.8, exact tier execution, uses these results and covers the five shared inventory and removal-accountability cases in G1–G2.

## Requirements

- **R1** For G3, engineering shall bind fresh projection results to each reviewed outcome for rows 66 and 68.
- **R1** For G4, engineering shall verify the v1 pointer resolves to the committed snapshot for the declared assembly and its 196 exported types.
- **R1** For G5, engineering shall validate the fixture bytes reread from disk after generation.
- **R1** For G6, engineering shall verify the signed source blobs, report, decision, and allowed supersessions against the pinned source revision.
- **R2** Engineering shall provide a passing case in the approved tier for each retained conformance obligation assigned by Story 9.6.
- **R1** When engineering proposes any mapping, consolidation, or assertion change, Quality / CI shall check it against the original obligations and FR-20.

## Verification

| December 17 CSV rows | Expected evidence |
| --- | --- |
| G3 — 66, 68 | Fresh project receipts exercise coordinator dispatch through Dapr Redis, persisted detail and index, retries and duplicate convergence, outage, tenant isolation, deletion, and replay. Quality / CI explicitly reviews the replay list freshness and cross-tenant barrier differences before crediting existing tests. |
| G4 — 74 | A wrong filename, missing snapshot, mismatched assembly, or wrong count fails the v1 pointer check. The current snapshot/live-export comparison also passes. |
| G5 — 77 | A private temporary-file round trip rereads and validates the bytes. Check the original committed path read-only while its delivery obligation is retained. |
| G6 — 97, 101–103 | Release-evidence verification binds the signed source commit, report and decision. Altered hashes, escaping paths, nonregular blobs, and unauthorized supersession fail. Keep the historical-only receipt work outside routine module CI and keep all exact portable executions protected by FR-20. |
| Remaining handoff cases | Restore any required portable E1 execution and any other retained cases from rejected retirement proposals that fall outside the G1–G2 checker. Supply one reviewed case-to-result mapping per ID, with each result from the source revision under verification. |

## References

- parent — `_bmad-output/initiative-conversations/tickets/epic-portable-conformance-oracle/epic-portable-conformance-oracle.md`, Requirements and Notes
- audit — `_bmad-output/test-artifacts/trace/traceability-matrix-epic-conversations--e9.md`, Test gaps and Direct checks on the supplied revision
- cases — `_bmad-output/test-artifacts/trace/missing-cases-epic-conversations--e9.csv`, exact identities and accepted ledger entries
- runbook — `docs/runbooks/current-change-validation.md`, Mapped build and tests and Historical boundary

## Notes

- High risk because narrower projection or signed-source checks could miss a retained obligation. Exercise a replay or isolation counterexample and verify the restored check catches it.
