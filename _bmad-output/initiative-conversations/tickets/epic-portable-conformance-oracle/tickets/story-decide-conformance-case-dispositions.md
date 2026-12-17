---
id: 6
type: story
title: "Decide conformance case dispositions"
parent: epic-portable-conformance-oracle
covers: [R1, R2]
context:
  - _bmad-output/test-artifacts/trace/traceability-matrix-epic-conversations--e9.md
  - _bmad-output/test-artifacts/trace/missing-cases-epic-conversations--e9.csv
  - docs/release-evidence/story-9.2-final-record-v2.json
  - docs/release-evidence/preservation-traceability-manifest-v3-owner-approval.json
after: [2]
refined: true
hitl: true
risk: high
---

# Decide conformance case dispositions

## Description

The Quality / CI owner records a disposition for each of the 95 proposed retirements and the one TestSupport mapping. Engineering receives the reviewed inventory and the case obligations it must prove.

## Dependencies

- Story 9.2, structural tiers and execution proof, supplies the accepted 415-case floor and its original tier assignments. It is complete.
- The December 17 trace and CSV supply the 109 audited IDs. The FR-20 PRD and the Owner-approved preservation manifest govern which cases can be retired or mapped.

## Requirements

- **R1** Quality / CI shall record a case-level disposition for each of the 109 audited IDs.
- **R1** Quality / CI shall decide each of the 95 retirement proposals under H01–H13 against the governing requirement.
- **R1** If the preservation floor protects a case, then Quality / CI shall retain its exact identity, approved tier, and assertion strength.
- **R1** When approving a retirement, Quality / CI shall record a plumbing-only justification linked to the archived evidence.
- **R1** If a proposal would alter a preservation requirement, then Quality / CI shall refer it to the requirement owner for decision.
- **R2** For CSV row 96, Quality / CI shall record whether a fresh TestSupport result corroborates the exact portable assertion.
- **R2** Quality / CI shall hand off reviewed dispositions and retained obligations to both engineering stories in one append-only ledger.

## Verification

| Check | Expected record |
| --- | --- |
| Join the decision ledger to the December 17 CSV | 109 unique IDs. Each row has its old tier, obligation, disposition, approved tier and exact successor where applicable, decision scope, rationale, owner, dated approval reference, and evidence link. The 13 G rows explicitly require evidence. |
| Compare the H01–H13 IDs with the FR-20 manifest and required obligations | Quality / CI records a decision for each of the 95. The 71 matches in the approved additions stay exact. Review the 18 other H rows in the pending candidate for their remaining obligations. Cases with missing authority stay blocking. |
| Review row 96, `AC-9.2-06#0153` | Compare `SignablePayloadHashShouldMatchSourceArtifactManifest` to `EvidenceManifestTests.SignablePayloadShouldBeRecomputed` in TestSupport. A fresh TestSupport PASS may corroborate the declared-order payload assertion. Restore the exact approved portable case for preservation credit. |
| Inspect retained and pending rows | Rejected retirement proposals flow into engineering coverage. Pending dispositions remain visible and block A-1. Confirm H02 procedure closure and the live obligations in H03 rows 39 and 46 before retiring any related check. |

## References

- parent — `_bmad-output/initiative-conversations/tickets/epic-portable-conformance-oracle/epic-portable-conformance-oracle.md`, Requirements and Notes
- audit — `_bmad-output/test-artifacts/trace/traceability-matrix-epic-conversations--e9.md`, Review decision and Grouped traceability matrix
- cases — `_bmad-output/test-artifacts/trace/missing-cases-epic-conversations--e9.csv`
- preservation — `_bmad-output/initiative-conversations/prd-Conversations-2026-06-02/prd-Conversations-2026-06-02.md`, FR-20
- preservation — `docs/release-evidence/preservation-traceability-manifest-v3.json`, `testDenominator` and required obligations
- approval — `docs/release-evidence/preservation-traceability-manifest-v3-owner-approval.json`, `approvedContract`

## Notes

- The December 17 requester approval covers the remediation plan. Individual retirements and mappings require a recorded Quality / CI decision under FR-20.
- High risk because a wrong decision can remove a release-gate obligation. Independently recompute the case overlaps against the manifest digest named in the detached approval.
