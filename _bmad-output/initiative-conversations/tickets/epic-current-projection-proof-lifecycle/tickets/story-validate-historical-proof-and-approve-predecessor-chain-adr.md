---
id: 1
type: story
title: "Validate historical proof and approve predecessor-chain ADR/schema"
parent: epic-current-projection-proof-lifecycle
covers: [R1]
context:
  - docs/adrs/0003-projection-read-store-population-proof.md
  - docs/adrs/index.md
  - docs/release-evidence/projection-read-store-population-proof-v2.json
  - docs/release-evidence/projection-read-store-population-proof-v2.md
  - docs/release-evidence/projection-read-store-population-proof-v2-binding-resolution.json
  - docs/release-evidence/story-7.4-final-record-v2.json
  - docs/release-evidence/story-9.2-final-record-v2.json
  - docs/runbooks/current-change-validation.md
after: ["7.4", "9.2"]
refined: true
hitl: true
risk: high
---

# Validate historical proof and approve predecessor-chain ADR/schema

## Description

Validate the frozen Story 6.2 v2 projection proof at its recorded historical revisions with explicit post-candidate gitlink movement disclosure, without making any current-head v3 claim. The release owner reviews and approves ADR 0004 and the closed predecessor-chain schema before Checkpoint A completes.

## Requirements

- **R1 — Recorded history verification:** WHEN invoked on the frozen v2 proof, the verifier shall confirm every recorded blob, hash, mode, and gitlink at its recorded revision.
- **R1 — Current-worktree independence:** WHEN unrelated later commits or gitlinks advance after the recorded candidate, the verifier shall preserve the historical pass without comparing v2 to current bytes.
- **R1 — Post-candidate movement disclosure:** WHEN Story 6.2 candidate gitlinks (`2971ab79`) differ at closure (`e480c3f3`) or later commits, the verifier shall report each moved gitlink alongside the historical pass.
- **R1 — Missing-object failure:** IF a recorded historical Git object is unavailable, THEN the verifier shall exit non-zero with an unresolvable-object error code.
- **R1 — Tampered-history failure:** IF any frozen v2 proof byte, hash, mode, or recorded identity mismatches, THEN the verifier shall fail closed with a mutation error code.
- **R1 — Closed predecessor-chain schema:** WHEN inspecting ADR 0004 and the chain schema at Checkpoint A, the verifier shall confirm a closed schema with zero current heads.
- **R1 — Invalid schema rejection:** IF the chain schema permits open fields, missing predecessor hashes, or an active current head, THEN the verifier shall fail closed with a schema-invalid error.
- **R1 — Owner approval binding:** WHEN the release owner approves ADR 0004 and the chain schema, the validation generator shall bind their digests in the Checkpoint A record.
- **R1 — Missing approval rejection:** IF release-owner approval of ADR 0004 or the chain schema is absent, THEN the validation generator shall fail closed with an approval-missing error.
- **R1 — Historical immutability:** WHEN Story 13.1 executes or rolls back, the workflow shall leave every byte of the frozen v2 projection proof unchanged.

## Invariants & Boundaries

- Binding invariants: `FR-20 / SM-C1` (behavior and evidence preservation), `Historical boundary` (frozen v2 proof and signed v1 evidence remain immutable; Checkpoint A makes no current-readiness or release claim).
- Must not change: `docs/release-evidence/projection-read-store-population-proof-v2.json`, `.md`, its three `.xunit.xml` result files, `projection-read-store-population-proof-v2-binding-resolution.json`, `story-7.4-final-record-v2.json`, `story-9.2-final-record-v2.json`, or any `Hexalith.CiCd`-owned file.

## Verification

| Case / ID | Input / Condition | Expected Observable Output | Check Method |
| --- | --- | --- | --- |
| R1 — History pass | Frozen v2 proof, binding resolution (`856ee997` / `850228fc` / `e6459019`), and Story 6.2 recorded candidate (`2971ab79`) / closure (`e480c3f3`) | Exit `0`, `PASS`; every recorded blob, hash, mode, and gitlink verifies at its recorded revision | Historical verifier CLI |
| R1 — Worktree independence & movement | Story 6.2 candidate (`2971ab79`) vs closure (`e480c3f3`, 7 moved gitlinks) and current `HEAD` | Historical result remains `PASS` without comparing v2 to current bytes, and candidate-to-closure and later gitlink movement is reported explicitly | Automated fault/unit test + CLI |
| R1 — Missing or mutated object | Disposable mutation of a v2 byte, hash, mode, recorded identity, or unresolvable Git object | Non-zero exit with stable `HISTORICAL_PROOF_MUTATED`, `HISTORICAL_IDENTITY_MISMATCH`, or `HISTORICAL_OBJECT_UNRESOLVABLE` error | Automated negative tests |
| R1 — Chain schema & ADR 0004 | `docs/adrs/0004-projection-proof-supersession-lifecycle.md` and `docs/release-evidence/projection-proof-chain-v1.schema.json` with `--no-current-head` | Exit `0`, closed predecessor-linked schema with zero current heads; open schema or active current head fails with `PROOF_CHAIN_SCHEMA_INVALID` | Chain verifier CLI + negative tests |
| R1 — Owner approval & record | Release-owner approval bound to exact ADR 0004 and chain-schema digests | Generates `projection-proof-history-validation-v1.json` and deterministic `.md` with exact digests; missing approval fails with `PROOF_LIFECYCLE_APPROVAL_MISSING` | Generator CLI + negative tests |
| R1 — Immutability | Git diff and SHA-256 check on all frozen v2 proof files before and after run | Zero byte changes to all frozen v2 files (`projection-read-store-population-proof-v2.json` SHA-256 `b4bcdb5b181be66780f251ad8a3b563b7554e34e0fb4d255d46a3a17addfaf7c`) | Digest & `git diff` check |

Verify: Run the historical verifier, chain-schema check, and unit fault suite on current `HEAD`, confirm all frozen v2 digests are unchanged, and inspect the release-owner approval bound in `docs/release-evidence/projection-proof-history-validation-v1.json`.

## References

- parent — `_bmad-output/initiative-conversations/tickets/epic-current-projection-proof-lifecycle/epic-current-projection-proof-lifecycle.md`, Requirements and Notes
- epics — `_bmad-output/initiative-conversations/prd-Conversations-2026-06-02/epics.md`, Story 13.1 and Current execution rules (24 November 2026)
- architecture — `docs/adrs/0003-projection-read-store-population-proof.md`, Decision and Verification
- architecture — `docs/adrs/index.md`, Decision Topics (slot 0004 unassigned)
- evidence — `docs/release-evidence/projection-read-store-population-proof-v2.json`, sourceBoundary and results
- evidence — `docs/release-evidence/projection-read-store-population-proof-v2-binding-resolution.json`, bindingRevisionSets and currentReadiness
- evidence — `docs/release-evidence/story-7.4-final-record-v2.json`, Story 6.2 historical verification
- evidence — `docs/release-evidence/story-9.2-final-record-v2.json`, predecessor record and candidate binding
- runbook — `docs/runbooks/current-change-validation.md`, Routine path and Historical boundary

## Notes

- Governed by the 2026-11-24 Current execution rules: v9 story contracts (`13.1.json`), `v9-authority-bundle-v1.json`, `PC` binding, and the deleted v6 `_bmad/scripts/generate_story_record.py` are not prerequisites. Build focused Python 3.12+ stdlib verifier and generator scripts only for the scenarios listed in Verification, keeping story-evidence checks outside routine module CI.
- Deliverables: `docs/adrs/0004-projection-proof-supersession-lifecycle.md` (plus `docs/adrs/index.md` entry), `docs/release-evidence/projection-proof-chain-v1.schema.json`, `docs/release-evidence/projection-proof-history-validation-v1.schema.json`, `docs/release-evidence/projection-proof-history-validation-v1.json`, deterministic `docs/release-evidence/projection-proof-history-validation-v1.md`, and an explicit detached or embedded release-owner approval record.
- Rollback boundary: removing Story 13.1 deletes only ADR 0004, the new schema/validation/approval files, and the Story 13.1 verifier/tests without altering any v2 proof byte.
- Human-in-the-loop step (`hitl: true`): the release owner reviews and records explicit approval of ADR 0004 and the closed chain schema before Checkpoint A closes.
- High-risk extra check: verify in a disposable clone (outside the live working tree) that tampering with a single byte of a frozen v2 proof file or adding a fake `currentHead` to the chain schema fails closed, and that restoring the original bytes returns `PASS`.
- Decision: (2026-12-20) Absorbs the post-candidate gitlink/path movement disclosure from `epic-7-retro-item-33` for Story 6.2 (`2971ab79` -> `e480c3f3` and later commits); the obsolete v6 fixture requirement for Stories 6.7 and 7.1–7.4 is retired per the Epic 13 Notes decision.
- Handoff to Story 13.2: when Story 13.2 is refined under the 2026-11-24 rules, bind it to `projection-proof-history-validation-v1.json`, ADR 0004, and `projection-proof-chain-v1.schema.json` rather than a v2 story final record.
