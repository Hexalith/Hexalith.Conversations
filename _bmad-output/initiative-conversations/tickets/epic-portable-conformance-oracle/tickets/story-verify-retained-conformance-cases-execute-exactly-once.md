---
id: 8
type: story
title: "Verify retained conformance cases execute exactly once"
parent: epic-portable-conformance-oracle
covers: [R1, R2]
context:
  - _bmad-output/test-artifacts/trace/traceability-matrix-epic-conversations--e9.md
  - _bmad-output/test-artifacts/trace/missing-cases-epic-conversations--e9.csv
  - docs/release-evidence/story-9.2-final-record-v2.json
  - docs/runbooks/current-change-validation.md
after: [6, 7]
refined: true
hitl: true
risk: high
---

# Verify retained conformance cases execute exactly once

## Description

Conversations Engineering covers the five G1–G2 cases and delivers the routine check for reviewed membership and execution in the portable and module-internal tiers. Quality / CI reviews the passing run and fault evidence for A-1.

## Dependencies

- Story 9.6, case dispositions, supplies the approved inventory, retained IDs, and review decisions.
- Story 9.7, focused coverage, supplies the successor mappings and test coverage the current run must verify.
- The Hexalith.CiCd owner enables any required centrally owned CI integration. The module supplies a product check through the supported custom-action mechanism.

## Requirements

- **R2** Engineering shall derive the current inventory from the immutable 415-case Story 9.2 floor and the append-only reviewed decisions.
- **R2** The checker shall require each retained conformance case to compile in exactly its approved portable or module-internal tier.
- **R2** The checker shall require exactly one passing result in the approved tier for each retained conformance case.
- **R2** The checker shall bind each result to the tested revision, assembly, test definition, and stable case identity.
- **R2** When Quality / CI approves an addition, the checker shall record it separately from the original floor.
- **R1** For G1, the checker shall reconcile the original 14 suites and approved additions with evaluated compilation and the two result sets.
- **R1** For G2, the checker shall reject a removal without an owned plumbing-only justification or passing evidence for a required replacement.
- **R2** For G2, the checker shall reject internal Server dependencies outside the justified inventory.
- **R2** The checker shall reject a breach of portable tier boundaries.
- **R1** Before closing A-1, Quality / CI shall record its acceptance of the case decisions, current passing run, and fault and integration evidence.

## Verification

| Check | Expected result |
| --- | --- |
| G1 — CSV rows 60, 73, 79 | Account for the 14 baseline suite names and derived membership. Bind the historical Story 5.1 counts (214/248/196) independently of the current run. Exercise receipt faults and retain the case-specific diagnostics unless Quality / CI explicitly approves retiring an obsolete historical receipt rule within FR-20. |
| G2 — CSV rows 78, 85 | Reconcile actual removals with their owners and approved reasons, verify protected replacements and the governance safety net, and account for the observed 14 Server-importing files versus 13 historically. Review the `DerivedProjectionKeyConformanceTest` dependency in the module-internal tier. |
| Clean current tree | Run both conformance projects without filters after a clean package-mapped Release restore. Use evaluated project data and fresh raw results from the same revision. Report zero unexplained differences, zero missing or duplicate retained cases, zero unapproved moves, and zero failed, skipped, or unexecuted retained cases. Keep distinct theory inputs distinct even when displayed names collide. |
| Dispositions and external results | Reject stale, duplicate, malformed, or orphaned decisions. Verify any explicitly approved external evidence against fresh execution of its named project or evidence check. The E1 TestSupport result supplies corroboration while the exact portable case supplies its own passing result. |
| Before and after | The preserved December 17 inputs with no dispositions reproduce 109 unresolved IDs. On the remediated candidate, remove the portable `CoreFixtureContentSafetyTest.cs` link in a disposable workspace. Exactly nine additional retained IDs must be flagged. Restore the link and verify the clean run passes. |
| Faults and growth | Duplicate execution, an unreviewed tier move, a skip, a failure, stale or altered receipts, and a missing successor each fail. An independently identified, reviewed addition passes without offsetting a missing baseline case. |
| Routine CI and closure | Exercise the product membership check in the CiCd-supported lane and record the passing run link. Record the approved decision inventory, revision and receipt digests, reconciliation, and fault evidence in the A-1 closure record. Preserve historical replay of `af51d8f`. |

## References

- parent — `_bmad-output/initiative-conversations/tickets/epic-portable-conformance-oracle/epic-portable-conformance-oracle.md`, Requirements and Done when
- action — `_bmad-output/initiative-conversations/tickets/epic-portable-conformance-oracle/epic-portable-conformance-oracle-retrospective.md`, A-1
- audit — `_bmad-output/test-artifacts/trace/traceability-matrix-epic-conversations--e9.md`, Smallest remediation plan, Reconciliation, and Grouped traceability matrix
- cases — `_bmad-output/test-artifacts/trace/missing-cases-epic-conversations--e9.csv`
- evidence — `docs/release-evidence/story-9.2-final-record-v2.json`, AC-9.2-06 and AC-9.2-07
- architecture — `_bmad-output/initiative-conversations/architecture-conversations/architecture-conversations.md`, Conformance Oracle Tiering Amendment
- runbook — `docs/runbooks/current-change-validation.md`, Routine path and Mapped build and tests

## Notes

- Use evaluated build and execution data for the current check. Route workflow changes through Hexalith.CiCd and keep workflow text checks, story records, and historical receipt verification outside routine module CI.
- High risk because a false pass could hide a dropped assertion. Have Quality / CI repeat a fault probe against the same candidate and confirm the failing case IDs.
