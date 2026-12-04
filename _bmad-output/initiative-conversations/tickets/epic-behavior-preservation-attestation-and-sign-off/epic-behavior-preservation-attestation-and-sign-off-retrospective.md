---
epic: epic-behavior-preservation-attestation-and-sign-off
title: 'Epic 5 Retrospective: Behavior-Preservation Attestation & Sign-off'
---

# Retrospective - Epic 5: Behavior-Preservation Attestation & Sign-off

- **Project:** Conversations
- **Epic:** 5 - *Behavior-Preservation Attestation & Sign-off*
- **Retrospective date:** 2026-06-27
- **Facilitator:** Amelia (Developer)
- **Mode:** Autonomous, data-driven #YOLO run. No live user input was requested or captured; Project Lead input is synthesized from sprint status, Epic 5 story files, Epic 4 retrospective, PRD/epics/architecture context, release evidence, implementation records, and current repository documentation.

---

## 1. Epic Summary

Epic 5 completed the capstone release-evidence work for FR-20. It did not make conformance green for the first time; it assembled, reconciled, and validated the evidence proving the behavior-preservation gate held across the boilerplate-reduction initiative.

| Metric | Result |
| --- | --- |
| Stories completed | 3 / 3 |
| FR covered | FR-20 |
| Primary artifacts | `final-conformance-contract-diff-v1.{json,md}`, `removed-test-justification-ledger-reconciliation-v1.{json,md}`, `success-metric-report-and-attestation-v1.{json,md}` |
| Final conformance after Story 5.3 | 384 / 384 passed, 0 errors, 0 failed, 0 skipped |
| Release-gate suite continuity | 14 unique `*ConformanceSuiteTest` classes retained |
| Public contract shape | 196 baseline / 196 final exported public contract types; diff empty |
| Removed-test ledger | 1 actual dead-plumbing test removal reconciled; no release-gate suite silently removed |
| SM-1 | 13,289 baseline plumbing LOC; 9,360 removed/externalized; 70.43% directional reduction; target status `unknown-accepted` because OQ-2 remains unconfirmed |
| SM-2 | 29 files / 468 LOC vs estimated 58 files / 1,460 LOC; 50.00% file and 67.95% LOC directional reduction; target status `unconfirmed-estimate-only` |
| Attestation state | `ready-for-signature`, decision pending; no human/security/platform compliance sign-off claimed |

## 2. Team Participants

- Jerome - Project Lead, reviewer-of-record, and synthesized decision authority.
- Amelia - Developer / facilitator.
- Alice - Product Owner perspective, represented through PRD, epic acceptance criteria, and release-owner readiness needs.
- Charlie - Senior Developer review perspective, represented through Epic 5 review notes and auto-fix records.
- Murat - Test architecture perspective, represented through conformance counts, fallback runner use, and validation tests.
- Winston - Architecture perspective, represented through residual-risk handling and platform/module boundary discipline.
- Paige - Technical Writer perspective, represented through release-evidence clarity and documentation updates.

## 3. Epic Review Discussion

Amelia (Developer): "Sprint status shows all three Epic 5 stories are done and the retrospective was optional. I am auto-confirming Epic 5 as the retrospective target."

Alice (Product Owner): "The epic delivered the release-owner packet we needed: final behavior proof, removed-test reconciliation, success metrics, and a signable attestation."

Murat (Test Architect): "The important number is the final one: 384 conformance tests passed after the Story 5.3 validation and review fixes. The public contract shape stayed unchanged."

Charlie (Senior Dev): "The reviews mattered. Story 5.3 initially had evidence-boundary weaknesses, including accidental root submodule gitlink changes and validation that was not strong enough. Those were fixed before done."

Winston (Architect): "The strongest architectural outcome is honesty. The report does not pretend OQ-2 is closed, does not hide the projection read-store population deferral, and does not claim platform compliance sign-off."

Jerome (Project Lead): "The release evidence is usable because it distinguishes measured facts from decisions still pending."

## 4. What Went Well

### FR-20 was proven through artifacts, not prose

Story 5.1 produced final conformance and contract-shape evidence. Story 5.2 reconciled the removed-test ledger and retained `Conformance.Tests -> Server` coupling honestly. Story 5.3 assembled the success-metric report and signable attestation from hashed source artifacts.

### Behavior-preservation evidence held

The final evidence records:

- Story 5.1 conformance: 365 / 365.
- Story 5.2 conformance after ledger validation: 374 / 374.
- Story 5.3 final conformance after attestation validation: 384 / 384.
- Public contract type count unchanged: 196 / 196.
- Public contract-shape baseline diff empty.
- Release-gate suite class set unchanged at 14 classes.

### Removed-test survivability was handled carefully

The ledger records one actual test removal and classifies it as dead plumbing with an exact removed test path, removed shim source, owning commit, rationale, and offset evidence. The "re-express, never delete" governance audit-pairing safety net remains present in the conformance project.

### The final report avoids false sign-off

The success-metric report is signable but not signed. It names the evidence bundle, records a deterministic hash, carries decision fields as pending, and explicitly rejects claims of human approval, security approval, SOC2/ISO approval, vulnerability-disclosure approval, pen-test approval, or platform CISO approval.

### Review feedback strengthened the evidence boundary

The Story 5.3 review fixes added source-hash recomputation, repository containment checks, signable payload hash verification, exact final changed-file checks, submodule gitlink exclusion, and row-ID matching against the accepted inventory. That turns the attestation from a generated report into a guarded evidence artifact.

## 5. Challenges and Growth Areas

### Evidence-boundary defects appeared late

Story 5.3 review found several issues that should become standard guardrails earlier in future evidence stories:

- accidental root submodule gitlink changes,
- misleading current-commit wording,
- SM-1 row evidence outside the hashed source manifest,
- disposition values outside the accepted vocabulary,
- validation that did not recompute source hashes or signable payload hash,
- validation that did not prove the final changed-file boundary,
- validation that did not prove SM-1 row IDs exactly matched Consume/Promote inventory rows.

All were fixed, but review was still the point of discovery.

### Verification-record drift persisted

The pattern from Epic 4 did not disappear immediately:

- Story 5.1 review corrected generated timestamp consistency, file-list coverage, and drift-prevention strength.
- Story 5.2 review corrected the exact actual-removal path and made the conformance count delta explicit.
- Story 5.3 review corrected evidence-boundary and validation gaps.

The team improved the final guard in Story 5.3, but the workflow still needs a reusable "final evidence record" check before review.

### Some residual risks remain decision work, not implementation defects

Epic 5 correctly carried unresolved items instead of hiding them:

- OQ-2 numeric target confirmation remains unconfirmed.
- Projection read-store population proof is deferred for an explicit architecture decision or accepted risk decision.
- `Conformance.Tests -> Server` coupling remains because safe removal would weaken or break current release-gate checks.
- Inherited platform controls are outside the module evidence boundary.
- Local VSTest socket limitations remain environment-specific; the xUnit executable fallback is the accepted mitigation.

## 6. Previous Retrospective Follow-through

| Item | Epic 4 commitment | Epic 5 result |
| --- | --- | --- |
| A1 | Mechanical final-record check for Epic 5 stories | In progress. Story 5.3 now has strong evidence-boundary validation, but Stories 5.1 and 5.2 still needed review corrections. |
| A2 | Promote xUnit v3 executable fallback into reusable guidance | Completed. `tests/README.md` documents the VSTest socket fallback and root README links to it. |
| A3 | Resolve OQ-2 or explicitly record unresolved status | Completed. Story 5.3 records SM-1 as `unknown-accepted` and SM-2 as `unconfirmed-estimate-only`. |
| A4 | Consume SM-2 JSON directly in Story 5.3 | Completed. The success-metric report consumes `minimal-module-authoring-cost-sm2-baseline-v1.json`. |
| A5 | Prove or explicitly defer projection read-store population | Completed as an explicit deferral. Story 5.3 carries it as a residual risk requiring release-owner acceptance or separate proof. |
| A6 | Reconcile scaffold/project-reference guards against live files | Completed for the final attestation boundary. Story 5.3 validation proves intended changed files and excludes submodule gitlinks; Story 5.2 validation proves the current conformance project reference disposition. |
| A7 | Reconcile retained `Conformance.Tests -> Server` reference | Completed. Story 5.2 records `retain-residual-coupling` with the exact live coupling inventory. |

## 7. Key Lessons

1. **Final evidence needs self-checking guards.** Source hashes, manifest containment, changed-file boundaries, and vocabulary checks should be generated and validated together.
2. **Ready for signature is not signed.** The final artifact is useful precisely because pending decisions remain pending.
3. **Residual coupling can be acceptable when it is explicit.** Removing `Conformance.Tests -> Server` would weaken evidence today, so the honest outcome is retained coupling with a follow-up path.
4. **Directional metrics are not target approval.** SM-1 and SM-2 look strong, but OQ-2 still controls whether the target is officially accepted.
5. **Environment limitations need a canonical mitigation.** The xUnit executable fallback is now documented and repeatedly proven.

## 8. Next Work Preview

No Epic 6 is defined in the loaded roadmap. The immediate next work is release decision and residual-risk handling, not a new feature epic.

Preparation needed before treating the attestation as approved:

- Release owner decides whether to sign or request more evidence.
- OQ-2 target interpretation is either approved, revised, or left explicitly unconfirmed.
- Projection read-store population deferral is accepted or converted into a proof story.
- Residual `Conformance.Tests -> Server` coupling gets an owner for eventual decoupling or continued acceptance.
- Platform-control evidence remains separated from Conversations module evidence.

## 9. Significant Discovery Check

No discovery requires rewriting the completed Epic 5 story structure. The significant discoveries affect release governance:

| Discovery | Impact |
| --- | --- |
| The final attestation is ready for signature but unsigned | Release-owner approval remains a separate decision. |
| OQ-2 remains unconfirmed | SM-1/SM-2 target status must not be called pass. |
| Projection read-store population is deferred | Sign-off needs explicit acceptance or follow-up proof. |
| Residual conformance-to-server coupling remains | Future structural-survivability work should address it without weakening release-gate checks. |
| Story 5.3 validation needed review strengthening | Future evidence stories should start with the final Story 5.3 guard pattern. |

## 10. Action Items

| # | Action | Owner | Done-when |
| --- | --- | --- | --- |
| A1 | Record the release-owner decision for `success-metric-report-and-attestation-v1` without changing the evidence generated by the implementation agent. | Release owner | Signature status, decision, signer, and approval reference are updated through an approved release-owner process or a new signed artifact. |
| A2 | Make an explicit OQ-2 decision for SM-1 and SM-2 target interpretation. | Product / Release owner | The project records whether the directional 70.43% SM-1 and 50.00% / 67.95% SM-2 metrics satisfy, revise, or leave open the target assumptions. |
| A3 | Create or approve an architecture decision for projection read-store population proof vs accepted deferral. | Architect / Developer | The residual risk is either closed with production-path proof or accepted with a named boundary and owner. |
| A4 | Decide the long-term path for residual `Conformance.Tests -> Server` coupling. | Architect / Quality | The coupling is either removed through equal-or-stronger public/test surfaces or retained as an accepted structural risk. |
| A5 | Promote the Story 5.3 evidence-boundary validation pattern into reusable dev/review guidance. | Dev workflow | Future evidence stories validate source hashes, manifest containment, signable payload hash, changed-file set, submodule exclusion, and inventory row identity before review. |
| A6 | Keep release-facing documentation aligned with Epic 5 attestation state. | Tech writer / Release owner | README, integration guide, and compatibility policy describe the current ready-for-signature evidence without claiming approval. |

## 11. Documentation Update Audit

Candidate documentation reviewed after the retrospective:

| Document | Verification | Result |
| --- | --- | --- |
| `README.md` | Compared the "through Epic 4" module summary against Epic 5 release artifacts and final conformance evidence. | Updated to reference Epic 5 and the final release-evidence/attestation artifacts. |
| `docs/integration-guide.md` | Compared "shipped Epic 4" wording against current v1 release-evidence state. | Updated to describe the shipped v1 surfaces, including release evidence. |
| `docs/release-evidence/contract-compatibility-policy.md` | Compared "later stories" wording against existing Epic 5 evidence artifacts. | Updated to point at the current Epic 5 evidence boundary and unsigned attestation state. |
| `tests/README.md` | Checked whether the VSTest socket fallback was already documented. | No update needed; current guidance matches the implemented fallback pattern. |
| `docs/responsibility-boundaries.md` | Checked responsibility-boundary references against conformance tests and `conformance-manifest-v1-fixture.json`. | No update needed; provider-portability and platform-evidence references are backed by current conformance artifacts. |
| `_bmad-output/initiative-conversations/architecture-conversations/architecture-conversations.md` | Checked release-evidence guidance against current implementation. | No update needed; the architecture remains directionally correct and is not the release-attestation source of truth. |

## 12. Readiness Assessment

| Dimension | Assessment |
| --- | --- |
| Story completion | Complete: all three Epic 5 stories are `done`. |
| Behavior preservation | Strong: final conformance 384 / 384 and public contract-shape diff empty. |
| Release evidence | Strong: final artifact bundle is machine-readable, hashed, validated, and ready for release-owner decision. |
| Removed-test governance | Strong: no release-gate suite was silently removed; one dead-plumbing removal is reconciled. |
| Metrics | Strong directional evidence; target interpretation remains gated by OQ-2. |
| Residual risks | Explicit and signable, but not resolved by implementation. |
| Documentation integrity | Updated where verified stale; no speculative doc changes made. |

## 13. Commitments

- Treat `success-metric-report-and-attestation-v1.json` as the authoritative release-owner input.
- Do not claim release sign-off until a real approval exists.
- Keep OQ-2, projection read-store population, residual Server coupling, and inherited platform controls visible in release decisions.
- Reuse the Story 5.3 evidence-boundary guard pattern for future evidence work.
- Keep documentation synchronized with evidence state, not aspiration.

## 14. Follow-up Resolution — 2026-07-14

Epic 4 action A1 and Epic 5 action A5 were completed after the retrospective through the approved Sprint Change Proposal `sprint-change-proposal-2026-07-14-epic-5-final-record-check.md`:

- `tests/Test-StoryFinalRecord.ps1` now checks final TRX counts, the completion record's exact File List, tracked/staged/baseline-relative/untracked paths, changed evidence identities and pairs, frozen pre-existing files/gitlinks, and full public-contract-shape state.
- `tests/Test-StoryFinalRecord.Tests.ps1` passes eight disposable-repository scenarios covering the green path and injected count, path, evidence, dirty-state, gitlink, and contract drift.
- `_bmad-output/initiative-conversations/tests/epic-5-final-record-check.json` is the authoritative live/historical result; its Markdown companion is rendered from the JSON facts.
- Historical Story 5.1, 5.2, and 5.3 record consistency is checked at 365 / 365, 374 / 374, and 384 / 384 respectively. Story 5.2's omitted `test-summary.md` path is recorded through a separate approved amendment so the hash-bound story and signed Story 5.3 evidence remain byte-identical.
- The current Release conformance tree passes 389 / 389 with the new non-mutating full public-contract comparison. Concurrent OQ-2 work and root gitlink state are exact-hash/identity exclusions, not attributed to this correction.

## 15. Corrective Follow-up — 2026-08-22

The July 14 result above was closed prematurely. Its authoritative JSON records `status: fail`: the live File List included an unexpected planning artifact, and the executable-input fingerprint still expected `PENDING_FINAL_RUN`. The original failed JSON and rendered Markdown remain unchanged; the approved corrective amendment records their SHA-256 identities and explicitly does not reconstruct the former uncommitted working tree.

The separately generated successor audit validates the amendment, the historical Story 5.1–5.3 records, the frozen pre-existing state, and the focused non-mutating public-contract comparison. The focused comparison passes 5 / 5 and the checker fixture suite passes 12 / 12. After the concurrently committed tree was re-evaluated, the broad Release conformance result is 438 / 453 with 15 failures, so the successor result is truthfully `BLOCKED`.

Consequently, this correction does not close Epic 4 action A1. Its sprint-status entry returns to `in-progress`; the final-record spec also remains `in-progress`. Resolution requires a later, fully green successor audit after the current-tree conformance failures are handled under their own authority.

---

Retrospective generated by the BMAD retrospective workflow for Epic 5.

## 16. Dated Successor Verification — 2026-10-08

The new `epic-5-final-record-successor-2026-10-08-check.json` and rendered Markdown evaluate a fresh clean boundary; the July `FAIL` and August `BLOCKED` pairs remain byte-identical historical results. Both current CI conformance tiers pass 418 / 418 with the existing exclusions under `docs/runbooks/current-change-validation.md`. An unfiltered execution separately reproduces 483 / 489 with six named historical failures, retained as `FAIL` in raw XML and the authoritative report.

The gate now binds both tier receipts, recomputes their counters, rejects duplicate executed cases, and validates the exact previously approved v1 contract delta. The user Quality approval from October 7 covers the measured 23 added and four changed types; no further drift is accepted. The immutable v1 baseline and signed release evidence remain unchanged, while the non-mutating full current shape equals its approved 219-type successor.

The 25 adversarial scenarios cover the additional receipt and approval boundaries. Epic 4 A1 and Epic 5 A5 close only after the dated final gate passes, with exact paths, evidence hashes, binary/source fingerprints, and frozen root gitlink identities verified. This does not reopen Epic 5 or alter the original retrospective findings.
