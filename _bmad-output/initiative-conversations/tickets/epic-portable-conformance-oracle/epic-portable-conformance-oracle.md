---
type: epic
title: "Portable Conformance Oracle"
parent: initiative-conversations
covers:
  - "R20"
  - "R24"
sources:
  - "_bmad-output/initiative-conversations/prd-Conversations-2026-06-02/prd-Conversations-2026-06-02.md"
  - "_bmad-output/initiative-conversations/prd-Conversations-2026-06-02/epics.md"
companions:
  - "_bmad-output/initiative-conversations/architecture-conversations/architecture-conversations.md"
after:
  - "epic-reliable-mechanical-completion-records"
status: done
risk: high
---

# Epic 9: Portable Conformance Oracle

## Description

Domain authors receive a structurally tiered conformance oracle, verified published client compatibility, typed error preservation, and strict read-scope enforcement.

## Outcome

Domain authors receive a structurally tiered conformance oracle, verified published client compatibility, typed error preservation, and strict read-scope enforcement.

## Requirements

- R1 (parent R20): Behavior and contracts are provably preserved — the full release-gate conformance suite (tenant isolation, idempotency, contract validation, redaction replay, provider portability, projection freshness, governance audit-pairing) passes on the refactored module; public/adopter-facing contract shapes are unchanged (or changes explicitly approved and recorded); every removed test is justified as plumbing-only in the change record — no conformance test silently dropped.
- R2 (parent R24): Provide a structurally tiered portable conformance oracle and verify published client compatibility, typed errors, and read-scope isolation.

## Constraints

- Inherited initiative constraints apply: DAPR infrastructure-agnostic, simple and pragmatic, reuse existing Hexalith platform modules, FR-20/SM-C1 behavior preservation, fail-closed tenant isolation, and universal SM-C2 hot-path performance.

## Done when

- Every story entry in `tickets/tickets.toml` reaches `done` with its acceptance criteria and verification checks passing.
- All required conformance, build, and evidence gates for Epic 9 pass with zero regressions.
- Quality / CI records the A-1 case decisions and accepts current evidence that each retained case passed exactly once in its approved tier. External receipts support approved mappings within the FR-20 and tiering rules. Protected cases require their own passing tier results.

## Boundaries

- Scope is bounded to the stories defined for Epic 9 in `tickets/tickets.toml`; sibling epic deliverables remain owned by their respective epics.

## References

- parent — `_bmad-output/initiative-conversations/initiative-conversations.md`, section Requirements
- prd — `_bmad-output/initiative-conversations/prd-Conversations-2026-06-02/prd-Conversations-2026-06-02.md`
- epics — `_bmad-output/initiative-conversations/prd-Conversations-2026-06-02/epics.md`
- architecture — `_bmad-output/initiative-conversations/architecture-conversations/architecture-conversations.md`

## Notes

- Retrospective: epic-portable-conformance-oracle-retrospective.md
- Waits on epic-reliable-mechanical-completion-records because: mechanical completion-record pipeline
- Decision: (2026-12-07) Cross-epic impact from Story 16.4 Migration Plan (`migration-plan-story-16-4-tenant-index-recovery.md`): Story 16.4 containment (`08cf8cd4`) removed unsafe `TenantCreated` index creation, so done Story 9.3's fresh-tenant `Current` list qualification does not pass on `08cf8cd4` (manual index seeding is forbidden per `docs/integration-guide.md`). Fresh-tenant `Current` list re-qualification must run after Story 16.4 delivers certified zero-history/recovery proof before Epic 15 / RG-15 closure.
- Decision: (2026-12-17) Keep A-1, the current-tree conformance check, open. The [December 17 trace](../../../test-artifacts/trace/traceability-matrix-epic-conversations--e9.md#review-decision) and [case CSV](../../../test-artifacts/trace/missing-cases-epic-conversations--e9.csv) identify 109 missing portable cases. Run [9.6, case dispositions](tickets/story-decide-conformance-case-dispositions.md), first to settle 95 retirement proposals and one cross-project mapping. Then run [9.7, focused coverage](tickets/story-restore-focused-conformance-coverage.md), and [9.8, exact tier execution](tickets/story-verify-retained-conformance-cases-execute-exactly-once.md). Together the engineering stories cover the 13 known gaps plus any obligations Quality / CI retains. Quality / CI records the decisions and accepts the fresh passing evidence before closing A-1.
- Source conflict: The trace proposes retiring or substituting some exact IDs protected by the [Owner-approved FR-20 preservation floor](../../../../docs/release-evidence/preservation-traceability-manifest-v3-owner-approval.json). The overlap includes 71 retirement proposals, the cross-project mapping, and seven of the test gaps.
- Decision: (2026-12-17) Apply the existing FR-20 preservation rules to the audit proposals. Carry protected cases forward under their exact IDs and approved tiers. Record any proposed scope change with the preservation requirement owner while retaining the current obligation. Use the resulting coverage evidence for downstream preservation or release work through its existing acceptance rules.
- Decision: (2026-12-20) Marked Stories 9.6 and 9.7 `done` alongside `done` Story 9.8 after Quality / CI approved A-1 closure in [`story-9.8-a1-closure-record-v1.json`](../../../../docs/release-evidence/story-9.8-a1-closure-record-v1.json) (`approvalId: story-9.8-a1-quality-ci-2026-12-20`, `A-1: "closed"`, passing CI run `50664170199`).

## Product Owner closure decision — 2026-12-20

Decision: Close Epic 9 (`status: done`) directly after independent Closure validation passed on all three **Done when** criteria, Requirements `R1`–`R2`, and Constraints; follow-up retrospective covering Stories 9.3–9.8 is waived by owner decision because Stories 9.6–9.8 completed independent code reviews, fault probes, clean Release/CI verification, and Quality / CI sign-off.

- All 8 stories (`9.1`–`9.8`) are `done` with verified evidence (`story-9.1-final-record-v2.json`, `story-9.2-final-record-v2.json`, packaged client/error/discovery verification in `9.3`–`9.5`, approved v2 dispositions in `9.6`, immutable `v1`/`v2` coverage reports in `9.7`, and `conformance-case-coverage-v3.json` + `story-9.8-a1-closure-record-v1.json` + `story-9.8-a1-quality-approval-v1.json` in `9.8`).
- All 9 artifact digests in `story-9.8-a1-closure-record-v1.json` match disk; `test_conformance_membership.py` (`19/19`) and `pytest -q tests/review` (`185/185`) pass live; `conformance-membership-decisions-v1.json` (`limits` prose) and `conformance-case-coverage-v3.json` (`status` prose) remain untouched to preserve their pinned digests.
- Explicit carry-forwards (none silently dropped): Story 9.3 fresh-tenant `Current` list re-qualification runs after Story 16.4 before Epic 15 / Gate RG-15 (2026-12-07 Decision); Story 9.3 deployment boundaries (`DW-9`, published container images, production identity rollout), Story 9.7 `tests/review/` harness deferrals (`F2`, `F4`, `F7`–`F10`), minor Story 9.4/9.5 edge items, and historical retro `F-4`/`F-5` remain tracked in `deferred-work.md` and Epic 7 items 36–37.
- This closure clears the Epic 9 dependency only; it grants no FR-20 manifest approval (Epic 14), SM-C2 sign-off (Epic 12), tenant-wide recovery proof (Story 16.4), or Gate RG-15 release authorization (Epic 15). The v7 `tickets/` tree is authoritative (`archive-v6/sprint-status.yaml` remains frozen historical archive).
