---
title: "Decide conformance case dispositions"
type: chore
ticket: 6
created: '2026-12-18'
status: built
assignee: "Quality / CI owner"
baseline_revision: 'ac6ed4c6e34e3560a4f9a5db1c8ec2c783f7599d'
route: full
route_source: auto
risk: high
review: quick
review_source: pinned
lenses_ran: [quick]
review_loop_iteration: 0
context:
  - _bmad-output/test-artifacts/trace/traceability-matrix-epic-conversations--e9.md
  - _bmad-output/test-artifacts/trace/missing-cases-epic-conversations--e9.csv
  - docs/release-evidence/story-9.2-final-record-v2.json
  - docs/release-evidence/preservation-traceability-manifest-v3-owner-approval.json
  - docs/release-evidence/preservation-traceability-manifest-v3.json
  - _bmad-output/initiative-conversations/prd-Conversations-2026-06-02/prd-Conversations-2026-06-02.md
  - _bmad-output/initiative-conversations/architecture-conversations/architecture-conversations.md
  - docs/runbooks/current-change-validation.md
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Traces:** R1, R2

**Problem:** The December 17 audit found 109 missing portable cases. Treating its recommendations as decisions could remove required assertions from the release gate.

**Approach:** Reconcile each case to its accepted execution and preservation obligations. Present one append-only ledger for Quality / CI review and engineering handoff. Recommend retaining all 109 at full strength.

## Boundaries & Constraints

**Always:** Follow FR-20, SM-C1 and the architecture tiering amendment. Preserve exact IDs, approved tiers and assertion strength. Keep A-1 open. Plan approval and prior membership approvals confer no case decision authority.

**Never:** Rewrite audit inputs, approvals or signed evidence. Leave coverage restoration to 9.7 and the routine execution checker and closure to 9.8. Leave CI, production, dependencies and submodules untouched.

## I/O & Edge-Case Matrix

| ID | Scenario | Input / State | Expected Output / Behavior | Error Handling |
|---|---|---|---|---|
| R1 | Protected proposals | 71 approved additions and 18 pending H cases with required closures | Retain exact portable checks | Refer any scope change to the requirement owner while retaining coverage |
| R1 | UX archive | H13 rows 104–109 outside rc.1 | Keep all six under the 9.2 floor pending review | No implicit retirement |
| R1 | Test gaps | 13 G rows | Each requires fresh evidence, including seven approved and six pending additions | No credit from other passing cases |
| R2 | Row 96 | Fresh TestSupport result | Only a verified PASS corroborates the declared-order payload | Record any failure or blocker and always require the original portable case |
| R1, R2 | Missing authority | Unreviewed proposal or mapping | Identify the pending owner decision | Block completion and A-1 |

</frozen-after-approval>

## Code Map

- The trace's Review decision pins the CSV bytes. Join `case_id` and `accepted_ledger` to Story 9.2 PASS subjects and IDs in AC-9.2-06/07. Expand executed results from the hash-bound `conformanceExecution.beforeDisposition`. Expect 325 portable and 90 internal cases, excluding three controls.
- Verify rc.1 against the detached `manifestBinding.sha256`. Match `testDenominator` sets and `obligations[].closure.testIds` independently. Its `immutabilityPolicy` includes pending additions. Use Story 9.2 for tiers.
- Under `docs/release-evidence/`, review `classification-change-procedure-v1.md`, `consume-promote-keep-inventory-v1.json` and `consume-promote-keep-story-6-2-disposition-v1.json`. Three upheld challenges do not establish H02 closure. Keep H03 row 39 unique path ownership and row 46 signed inventory and consumed ServiceDefaults path proof.

## Tasks & Acceptance

**Execution:**

- [x] `tests/Hexalith.Conversations.TestSupport.Tests/EvidenceManifestTests.cs` — compare the existing test with row 96's accepted source. Capture a fresh result, revision, assembly, method and receipt digest without editing the test.
- [x] `docs/release-evidence/conformance-case-dispositions-v1.json` — enumerate all cases and their source evidence, decisions proposed, live obligations and destinations. Review each H01–H13 proposal against its requirement. Route G1–G2 to 9.8 and other retained coverage to 9.7. Supply the entire inventory to 9.8.
- [x] `tests/review/test_conformance_dispositions.py` — independently check the matrix outside routine CI. Exercise duplicate, missing, foreign, altered-tier, unapproved retirement, pending obligation and false substitution faults.
- [x] `docs/release-evidence/conformance-case-dispositions-v1.json` — present the exact inventory to Quality / CI. Append only explicit decisions bound to the reviewed IDs and evidence. Recheck the ledger after review.

**Acceptance Criteria:**

- R1 — When joined by exact identity, the ledger shall cover the 109 audited IDs once each, including individual outcomes for all 95 retirement proposals.
- R1 — Each case shall identify its original tier, obligation, disposition, approved tier, applicable exact successor, scope, rationale, accountable owner, evidence link and dated approval reference or explicit pending state.
- R1 — If a retirement is approved, its record shall link an owned plumbing-only justification to archived evidence and establish that no required obligation is lost.
- R2 — When Quality / CI reviews row 96, the decision shall distinguish corroboration from the portable execution required for preservation.
- R2 — When review completes, both stories shall receive the same reviewed ledger with every retained and rejected-retirement obligation assigned.

## Implementation Notes

- 2026-12-18 — Plan approved. Prepared [the ledger](../../../../../docs/release-evidence/conformance-case-dispositions-v1.json) with immutable inventory SHA-256 `dbf299b13f2ed6d893f866e6752c4add72ffdbbae5ca73d19125e84a12963e20`. All 109 accepted source locations matched. The 79 approved and 24 pending additions have 103 required closures. Six UX cases retain their Story 9.2 obligations. Quality / CI review requested for all 109. A-1 remains open.
- [Row 96 receipt](../../../../../docs/release-evidence/conformance-case-dispositions-v1-row96.trx.xml) — 1/1 passed in Debug. A second disposable build at the same revision reproduced the result. Independently recomputed the declared-order payload for all 32 rows. [Manual review tests](../../../../../tests/review/test_conformance_dispositions.py) passed 17/17, including rejection of false approvals and substitutions. These checks cover the proposal only.
- `dotnet tool run hexalith-module -- prepare-build --manifest module/hexalith.module-manifest.v2.json --mode source --workspace "$TMPDIR/source-mapping" --output json` exited 1 with HXW009 on 6.17.6. Running the same preparation through the installed Builds 6.19.1 CLI matching the committed producer succeeded with the exact root gitlinks. `aspire run --detach --non-interactive` failed with NU1903 on Microsoft.Bcl.Cryptography 10.0.2. No dependency or audit changes were made.

- 2026-12-18 — [Quality / CI approval](../../../../../docs/release-evidence/conformance-case-dispositions-v1-quality-approval.json) accepted all 109 proposals. The appended decision lists each ID and binds the unchanged submission. Reject all 95 retirements, require fresh evidence for 13 gaps and credit TestSupport for corroboration only. Story 9.7 receives 104 restorations. Story 9.8 receives five and verifies the entire inventory. Review checks passed 26/26, including nine decision faults. A-1 stays open.

- `tickets.py note epic-portable-conformance-oracle 7` and the same command for entry 8 refused notes because both tickets already have plans. Their existing dependencies point to 9.6. Use the approved ledger for both handoffs.

## Plan Change Log

## Review Triage Log

Quick review, 2026-12-18. High 0, medium 1, low 1, false 0, maybe-false 0.

- Medium, patched. Git reported no EOL rule for the LF audit CSV. Pinned that path to LF and disabled text conversion for the raw receipt. Both hashes matched under automatic CRLF checkout.
- Low, patched. The original verification instructions referred to the 6.17.6 CLI that returned HXW009. The procedure below now selects the installed 6.19.1 producer and passes its environment to each command. The documented rerun passed 1/1 with zero build warnings and errors.

## Design Notes

Keep the original rows immutable. Append dated decisions referencing explicit case sets so grouped approvals remain auditable. Keep evidence status separate from approval status.

## Verification

For row 96, HXW009 on 6.17.6 required the installed 6.19.1 producer at the recorded revision. Run from the module root with the root references available locally. The runbook's `mapped` function passes the complete source environment to restore, Debug build and execution. Inspect the single result and keep the new receipt separate from the reviewed bytes.

```bash
run-with-temp bash -es <<'SH'
root=$PWD
git clone -q --shared "$root" "$TMPDIR/checkout"
cd "$TMPDIR/checkout"
git checkout -q --detach ac6ed4c6e34e3560a4f9a5db1c8ec2c783f7599d
while read -r mode type revision path; do
    [[ $mode == 160000 ]] || continue
    git clone -q --shared --no-checkout "$root/$path" "$path"
    git -C "$path" checkout -q --detach "$revision"
    git -C "$path" remote set-url origin "$(git -C "$root/$path" remote get-url origin)"
done < <(git ls-tree HEAD references/)
git remote set-url origin "$(git -C "$root" remote get-url origin)"
source <(sed -n '/^mapped() {/,/^}/p' docs/runbooks/current-change-validation.md)
source_result="$TMPDIR/source.json"
dotnet ~/.nuget/packages/hexalith.builds.module.cli/6.19.1/tools/net11.0/any/Hexalith.Builds.Module.Cli.dll prepare-build \
    --manifest module/hexalith.module-manifest.v2.json --mode source \
    --workspace "$TMPDIR/source-mapping" --output json > "$source_result"
project=tests/Hexalith.Conversations.TestSupport.Tests/Hexalith.Conversations.TestSupport.Tests.csproj
mapped "$source_result" dotnet restore "$project" -m:1
mapped "$source_result" dotnet build "$project" --no-restore -m:1
mapped "$source_result" dotnet tests/Hexalith.Conversations.TestSupport.Tests/bin/Debug/net11.0/Hexalith.Conversations.TestSupport.Tests.dll \
    -method Hexalith.Conversations.TestSupport.Tests.EvidenceManifestTests.SignablePayloadShouldBeRecomputed \
    -failSkips -trx "$TMPDIR/row96.trx" || result=$?
mkdir -p "$root/.artifacts"
receipt=$(mktemp "$root/.artifacts/row96.XXXXXXXX.trx")
cp "$TMPDIR/row96.trx" "$receipt"
sha256sum "$receipt"
cat "$receipt"
exit "${result:-0}"
SH
```

- `run-with-temp uv run --frozen pytest -q -p no:cacheprovider tests/review/test_conformance_dispositions.py` must reproduce the exact joins and reject each fault. Inspect dated owner evidence separately before accepting decisions.
