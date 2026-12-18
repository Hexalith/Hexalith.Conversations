---
title: "Decide conformance case dispositions"
type: chore
ticket: 6
created: '2026-12-18'
status: built
assignee: "Quality / CI owner"
baseline_revision: '47607579840c580ee8bd5b09b1b5370748a45af7'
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
- The pre-rebase run used Builds 6.19.1 after HXW009 with the manifest tool. Its AppHost NU1903 result was historical. The cryptography fix at `f647471005f02a3257f3d47bd67229ac9744ed54` precedes the refresh. The mapped AppHost started, reported resources and stopped successfully on the new baseline.

- 2026-12-18 — [Quality / CI approval](../../../../../docs/release-evidence/conformance-case-dispositions-v1-quality-approval.json) accepted all 109 proposals. The appended decision lists each ID and binds the unchanged submission. Reject all 95 retirements, require fresh evidence for 13 gaps and credit TestSupport for corroboration only. Story 9.7 receives 104 restorations. Story 9.8 receives five and verifies the entire inventory. Review checks passed 26/26, including nine decision faults. A-1 stays open.

- `tickets.py note epic-portable-conformance-oracle 7` and the same command for entry 8 refused notes because both tickets already have plans. Their existing dependencies point to 9.6. Use the approved ledger for both handoffs.

### Quality / CI renewal approved · 2026-12-18

The [v2 ledger](../../../../../docs/release-evidence/conformance-case-dispositions-v2.json) inherits the v1 inventory. Replace only `row96` and `handoff.artifact` before applying the existing canonical digest rule. The new inventory SHA-256 is `aa5c16e4c7e6de5cb0f4547971660303a498e60a67c897beef484a811aaed192`. The [fresh receipt](../../../../../docs/release-evidence/conformance-case-dispositions-v2-row96.trx.xml) records 1/1 PASS, zero skips. The Debug build had zero warnings and errors. Only the declared-order payload is corroborated.

- [x] Quality / CI answered “I approve as Quality / CI owner” to [renewal request story-9.6-quality-ci-renewal-aa5c16e4c7e6](../../../../../docs/release-evidence/conformance-case-dispositions-v2-review-request.json). The [renewed approval](../../../../../docs/release-evidence/conformance-case-dispositions-v2-quality-approval.json) binds the submission, original authority, CSV and fresh receipt. Its ledger hash covers the pre-decision v2 file. Reconstruct those bytes by setting `decisions` to an empty list and encoding the file in original key order with two-space indentation, literal UTF-8 and a final LF.
- [x] Appended the decision for all 109 IDs. Both engineering stories receive the same approved v2 inventory. Retain all exact portable obligations at full strength, reject 95 retirements, keep 13 gaps and require row 96's own PASS. The 104/5 split is unchanged. A-1 stays open.
- [x] Rechecked all 109 accepted source spans and record references, all 27 source blobs, both approval bindings and the declared-order payload. The manual review suite passed 93/93 in the working tree and in a separate checkout with only the seven Story 9.6 changes. The native case passed 1/1 on capture and on two clean replays. Missing-receipt probes returned 1 after test success and preserved failure 27. The preparation probe preserved diagnostic output and failure 31. Whitespace and automatic CRLF checks passed. Historical V23–V29 reproduction is not applicable under the current-change runbook.

## Plan Change Log

- 2026-12-18 — F1, F3, F12 and F18. Preserve the approved v1 submission, decision, receipt and detached approval byte-for-byte. The additive successor uses reachable `47607579840c580ee8bd5b09b1b5370748a45af7` with its exact root gitlinks. TestSupport, the attestation, trace and CSV match the prior capture. The prior baseline `ac6ed4c6e34e3560a4f9a5db1c8ec2c783f7599d` rebased to `7be85985ce6f1b22f9f0bb2204a61f55f31338d2`. For deferred F16 the CSV's `d00e628fe47d0b02aa6531e7db7a70c897752cde` rebased to `8c0ac918fdecd81fd1f03e1851fe4ff9f0146032`. These mappings describe history only. Neither old object is required by verification.

## Review Triage Log

Quick review, 2026-12-18. High 0, medium 1, low 1, false 0, maybe-false 0.

- Medium, patched. Git reported no EOL rule for the LF audit CSV. Pinned that path to LF and disabled text conversion for the raw receipt. Both hashes matched under automatic CRLF checkout.
- Low, patched. The original verification instructions referred to the 6.17.6 CLI that returned HXW009. The original procedure selected the installed 6.19.1 producer and passed its environment to each command. The documented rerun passed 1/1 with zero build warnings and errors.

Quick review on resumption, 2026-12-18. The complete working-tree diff included independent work already present at entry. Only the Story 9.6 findings changed this submission.

- Medium, patched. Two fault fixtures still unpacked a single decision. They now select the frozen first entry and exercise a valid append plus later evidence faults.
- Medium, patched. Comparing the request to the live ledger would reject an append. Reconstruct and hash the submitted v2 bytes, then validate each decision and its bound approval independently.
- Medium, outside 9.6. The existing 9.7 reconciler imports only v1. Its future handoff must consume the renewed v2 inventory and decision together.
- Medium, outside 9.6. The independent 9.7 coverage report and reconciler had different digests at inspection. That report grants no credit here.
- Medium, outside 9.6. The separate coverage and projection checks concatenate class and method names. Row 96 compares them individually and tests a shifted separator.
- False for this change. Coverage restoration and integration edits were already present before resumption. Left those files untouched.
- False for this change. The existing Builds checkout differs from the index. The isolated capture used the committed gitlink and left the checkout and index unchanged.

## Design Notes

Keep the original rows immutable. Append dated decisions referencing explicit case sets so grouped approvals remain auditable. Keep evidence status separate from approval status.

## Verification

Run from the module root with the direct references present. This replays the reachable revision with its Builds 6.21.0 package, without changing the tool manifest or live submodules. Save each new receipt separately. Record the assembly and receipt hashes together for each run. The accepted Debug assembly SHA-256 is `e8b12b395fb7cf192af558547b46a06ec97096dd3707b8d9a0ae476db2bdc866`. A separate checkout passed 1/1 with assembly `26a0b5539a1e7aa0443b9ee5a46181445b989c386b60cbecb4d8428879d8f924` and receipt `fa574ab6b9866f9aacef907d07d3750d52b0d6457c764b16db6d03493a84198c`. The post-review replay passed with assembly `ae26fcabba13599157e3abad663db8193c7a9770d2f62145e09c77f3ea1b066e` and receipt `a57a3b32a0b6629a8b289c3b304e638c77f5074566c2209994529ae292857664`. The result reproduced. Binary identity across disposable Debug builds was not established. (On hosts without `run-with-temp`, use the [runbook's private directory and cleanup](../../../../../docs/runbooks/current-change-validation.md#mapped-build-and-tests) with `mktemp -d`, `trap` and exported `TMPDIR`, `TMP` and `TEMP`.)

```bash
run-with-temp bash <<'SH'
set -euo pipefail
root=$PWD
revision=47607579840c580ee8bd5b09b1b5370748a45af7
git merge-base --is-ancestor "$revision" HEAD
git clone -q --shared --no-checkout "$root" "$TMPDIR/checkout"
cd "$TMPDIR/checkout"
git checkout -q --detach "$revision"
git ls-tree HEAD references/ > "$TMPDIR/tree"
while read -r mode type pin path; do
    [[ $mode == 160000 ]] || continue
    origin=$(git -C "$root/$path" remote get-url origin)
    git clone -q --shared --no-checkout "$root/$path" "$path"
    git -C "$path" checkout -q --detach "$pin"
    git -C "$path" remote set-url origin "$origin"
done < "$TMPDIR/tree"
origin=$(git -C "$root" remote get-url origin)
git remote set-url origin "$origin"
sed -n '/^mapped() {/,/^}/p' docs/runbooks/current-change-validation.md > "$TMPDIR/mapped.sh"
source "$TMPDIR/mapped.sh"
package=${NUGET_PACKAGES:-$HOME/.nuget/packages}/hexalith.builds.module.cli/6.21.0/hexalith.builds.module.cli.6.21.0.nupkg
if [[ ! -f $package ]]; then
    dotnet tool install Hexalith.Builds.Module.Cli --version 6.21.0 --tool-path "$TMPDIR/tools"
    package="$TMPDIR/tools/.store/hexalith.builds.module.cli/6.21.0/hexalith.builds.module.cli/6.21.0/hexalith.builds.module.cli.6.21.0.nupkg"
fi
test -f "$package"
echo "0ad5cf79fc1de9f01ce11427e9b878f7b1b18772848a6faafd26c1439b1e477b  $package" | sha256sum -c -
python3 -m zipfile -e "$package" "$TMPDIR/producer"
source_result="$TMPDIR/source.json"
dotnet "$TMPDIR/producer/tools/net11.0/any/Hexalith.Builds.Module.Cli.dll" prepare-build \
    --manifest module/hexalith.module-manifest.v2.json --mode source \
    --workspace "$TMPDIR/source-mapping" --output json > "$source_result" || {
    status=$?
    cat "$source_result" >&2
    exit "$status"
}
project=tests/Hexalith.Conversations.TestSupport.Tests/Hexalith.Conversations.TestSupport.Tests.csproj
mapped "$source_result" dotnet restore "$project" -m:1
mapped "$source_result" dotnet build "$project" --no-restore -m:1
assembly=tests/Hexalith.Conversations.TestSupport.Tests/bin/Debug/net11.0/Hexalith.Conversations.TestSupport.Tests.dll
git rev-parse HEAD
sha256sum "$assembly"
result=0
mapped "$source_result" dotnet "$assembly" \
    -method Hexalith.Conversations.TestSupport.Tests.EvidenceManifestTests.SignablePayloadShouldBeRecomputed \
    -failSkips -result-trx "$TMPDIR/row96.trx" || result=$?
if [[ ! -s $TMPDIR/row96.trx ]]; then
    echo "Missing or empty row96.trx (test exit $result)" >&2
    if (( result == 0 )); then result=1; fi
    exit "$result"
fi
mkdir -p "$root/.artifacts"
receipt=$(mktemp "$root/.artifacts/row96.XXXXXXXX.trx")
cp "$TMPDIR/row96.trx" "$receipt"
sha256sum "$receipt"
if (( result == 0 )); then
    cd "$root"
    uv run --frozen python - "$receipt" <<'PY'
import runpy
import sys
import xml.etree.ElementTree as ET

review = runpy.run_path("tests/review/test_conformance_dispositions.py")
evidence = review["read_json"](review["SUCCESSOR"])["row96"]
root = ET.parse(sys.argv[1]).getroot()
result, = root.findall("Results/UnitTestResult", {"": review["TRX"]})
evidence["executedAtUtc"] = result.attrib["startTime"]
review["check_result"](root, evidence)
PY
fi
exit "$result"
SH
```

- `run-with-temp uv run --frozen pytest -q -p no:cacheprovider tests/review/test_conformance_dispositions.py` must reproduce the exact joins, verify both receipts, recompute the refreshed digest and reject each fault. Inspect dated owner evidence separately before accepting decisions.

## Code Review

### 2026-12-18

**Code review complete.** 9 `decision-needed`, 27 `patch`, 1 `defer`, 11 rejected.

Scope: Group A (5 files, 550 patch lines from `ac6ed4c6..db482f49`, verified byte-identical to rebased `7be85985..9abd03b3` and `HEAD` `47607579`). Lenses: `blind-hunter`, `edge-case-hunter`, `verification-gap`, `intent-alignment` (0 failed). Remaining follow-up group: Group B (`docs/release-evidence/conformance-case-dispositions-v1.json`, +3,402 lines). Prior uncommitted Group C items were committed upstream in `47607579`.

- [x] [Review][Decision] F1 (high): Pinned row 96 revision ac6ed4c6 is unreachable after rebase [_bmad-output/initiative-conversations/tickets/epic-portable-conformance-oracle/tickets/story-decide-conformance-case-dispositions-plan.md:8,82,110, tests/review/test_conformance_dispositions.py:17, _bmad-output/initiative-conversations/tickets/epic-portable-conformance-oracle/tickets/story-decide-conformance-case-dispositions-plan.md:8,110, docs/release-evidence/conformance-case-dispositions-v1.json:297] — baseline_revision (plan:8), the verification checkout (plan:110), REVISION (test_conformance_dispositions.py:17), and row96.revision (conformance-case-dispositions-v1.json:297) pin pre-rebase commit ac6ed4c6e34e3560a4f9a5db1c8ec2c783f7599d, which git pull --rebase rewrote to 7be85985ce6f1b22f9f0bb2204a61f55f31338d2 and which is now unreachable from all Git refs and HEAD/main/origin/main. Sixteen files differ between ac6ed4c6 and 7be85985, including references/Hexalith.Builds (bfa77871/v6.19.1 to 3dd0b297/v6.21.0), .github/hexalith-ci.json, and Directory.Build.props (adding Microsoft.Bcl.Cryptography to Hexalith.Conversations.AppHost, making the NU1903 note at plan:82 stale on main), though TestSupport, attestation, CSV, and trace markdown remained byte-identical. Fresh clones and post-GC checkouts cannot check out ac6ed4c6 or reproduce the verification script. Options: Option A (Recommended): Re-run row 96 on a reachable commit on `main` (e.g. `7be85985` or current `HEAD` `47607579`), record a fresh TRX receipt and revision, update `baseline_revision`/`REVISION`/`plan.md:82,110` and `conformance-case-dispositions-v1.json`, and obtain a fresh Quality / CI approval for the updated `inventorySha256` — because fresh clones and post-GC checkouts can never check out dangling `ac6ed4c6`; Option B: Keep the approved `inventory` bytes and `ac6ed4c6` receipt untouched, record the `ac6ed4c6 -> 7be85985` rebase mapping (plus the `NU1903` fix in `f6474710` and byte-identity of TestSupport/attestation/CSV/trace) in `plan.md`, and treat `ac6ed4c6` as a superseded pre-rebase capture rather than re-running or re-approving. Recommended: Option A — because fresh clones and post-GC checkouts can never check out dangling `ac6ed4c6`. Resolved: patch (Option A — re-anchor on reachable commit on main, refresh row 96, update ledger/plan/REVISION, and request fresh Quality / CI approval.)
- [x] [Review][Decision] F3 (medium): check_corroboration does not verify Git reachability or commit-blob contents for row 96's revision [tests/review/test_conformance_dispositions.py:283-291, tests/review/test_conformance_dispositions.py:17,283-291, tests/review/test_conformance_dispositions.py:283-284] — check_corroboration compares evidence['revision'] == REVISION as strings and hashes the live working-tree source and helper files via bound_file instead of checking that revision is reachable from HEAD (e.g. git merge-base --is-ancestor) and hashing git show <revision>:<path>. It already misses the unreachable ac6ed4c6 commit, would accept mismatched historical blobs, omits literal path checks outside INVENTORY_SHA256, and will break downstream pytest -q tests/review runs (including Story 9.7) on any unrelated later edit to EvidenceManifestTests.cs or EvidenceManifest.cs. Options: Option A (Recommended, paired with F1 Option A): Verify `git merge-base --is-ancestor <revision> HEAD` and hash `git show <revision>:<path>` for `source` and `helper` once row 96 is pinned to a reachable commit (optionally keeping a separate drift check against the live tree) — because historical receipts should not break on unrelated later edits to `TestSupport`; Option B (paired with F1 Option B): Hash `git show <revision>:<path>` only when `revision` exists locally (or verify against the mapped reachable commit `7be85985` via `git show 7be85985:<path>`) and keep `ac6ed4c6` without an `is-ancestor` assertion so `pytest` stays green while avoiding re-approval. Recommended: Option A — because historical receipts should not break on unrelated later edits to `TestSupport`. Resolved: patch (Option A — verify git merge-base --is-ancestor and hash git show <revision>:<path> for source and helper.)
- [x] [Review][Decision] F8 (medium): check_decisions hardcodes len(decisions) == 1 and single-approval pins, contradicting append-only contract [tests/review/test_conformance_dispositions.py:212-228,352-353, tests/review/test_conformance_dispositions.py:212,223,228,352-353] — check_decisions enforces len(decisions) == 1, literal approval ID/date/owner, APPROVAL_SHA256, DECISION_SHA256, and magic counts 95/13 rather than deriving counts from inventory and validating each appended entry, blocking legitimate subsequent appends to the append-only ledger without rewriting test constants. As a result, test_review_faults['unapproved-decision'] (lines 352-353) passes solely by tripping len(decisions) == 1 rather than verifying approval validation on an appended entry. Options: Option A (Recommended): Keep `decisions[0]` pinned to `DECISION_SHA256` in `check_review`, allow `len(decisions) >= 1` in the semantic validator, derive counts (`95`/`13`) from `inventory['cases']`, and validate schema + bound approval file + non-empty decision fields on every appended entry (so `unapproved-decision` truly exercises approval validation) — because it honors the append-only ledger contract without losing immutability of `decisions[0]`; Option B: Keep `len(decisions) == 1` as a frozen Story 9.6 snapshot contract, document in `plan.md` that later appends require updating the test, and update `unapproved-decision` to mutate/replace `decisions[0]` against the semantic helper. Recommended: Option A — because it honors the append-only ledger contract without losing immutability of `decisions[0]`. Resolved: patch (Option A — pin decisions[0] to DECISION_SHA256 in check_review, allow len(decisions) >= 1 in semantic validator, derive counts from inventory, and validate every appended entry.)
- [x] [Review][Decision] F12 (medium): quality-approval.json omits provenance and binding fields present in peer approvals [docs/release-evidence/conformance-case-dispositions-v1-quality-approval.json:1-11] — Compared with peer approval records (preservation-traceability-manifest-v3-owner-approval.json and conformance-oracle-tiering-migration-approval-v7.json), conformance-case-dispositions-v1-quality-approval.json omits schemaVersion, status, UTC timestamp or datePrecision, a durable conversation/session/PR/issue ID or authority reference, the target revision SHA, the canonical digest rule explaining inventorySha256, and repo-relative path/SHA-256 bindings to the ledger path and row 96 TRX (and CSV); scope also omits the 104/5 split and does not name mappingApproval directly. (Anonymous self-attested 'conversation user' itself matches the v7 migration approval convention.) Because recorded approvals must not be rewritten, addressing this requires a supplemental or renewed Quality / CI approval. Options: Option A (Recommended if re-approving under F1 Option A): Record a new/supplemental Quality / CI approval JSON adding `schemaVersion`, `status`, UTC timestamp/`datePrecision`, target revision SHA, canonical digest rule, durable session/authority reference, `reviewedArtifacts` (ledger path, row 96 TRX, and CSV digests), 104/5 split, and explicit `mappingApproval` note — without rewriting the original approval file; Option B: Leave `conformance-case-dispositions-v1-quality-approval.json` frozen as-is (consistent with the minimal self-attested v7 migration approval) and note the omission of `reviewedArtifacts`/`schemaVersion` in `plan.md`. Recommended: Option A — restores peer-level standalone provenance (if re-approving under F1 Option A) without rewriting the original approval file. Resolved: patch (Option A — create a new fuller Quality / CI approval JSON without rewriting the original, once the refreshed inventory is ready and user approves.)
- [x] [Review][Decision] F13 (medium): Verification script hardcodes unpinned 6.19.1 CLI path in ~/.nuget/packages [_bmad-output/initiative-conversations/tickets/epic-portable-conformance-oracle/tickets/story-decide-conformance-case-dispositions-plan.md:120] — plan.md:120 hardcodes dotnet ~/.nuget/packages/hexalith.builds.module.cli/6.19.1/tools/net11.0/any/Hexalith.Builds.Module.Cli.dll without restoring it, ignoring NUGET_PACKAGES, bypassing .config/dotnet-tools.json (6.17.6), omitting any package digest, and diverging from v6.21.0 on main (and docs/runbooks/current-change-validation.md:56). It fails whenever 6.19.1 is absent from the default NuGet cache or NUGET_PACKAGES is customized. Options: Option A (Recommended): Update `plan.md:120` to respect `${NUGET_PACKAGES:-$HOME/.nuget/packages}`, add an explicit restore/existence check for the matching CLI version (e.g. `6.21.0` if re-anchored under F1 Option A, or `6.19.1` for `ac6ed4c6`), and record its package SHA-256 — without touching `.config/dotnet-tools.json` (honoring `plan.md:41`); Option B: Bump `.config/dotnet-tools.json` from `6.17.6` to `6.21.0` and switch `plan.md:120` back to `dotnet tool run hexalith-module` (matches `current-change-validation.md:56`, but changes a tool dependency outside Story 9.6's frozen boundary). Recommended: Option A — without touching `.config/dotnet-tools.json` (honoring `plan.md:41`). Resolved: patch (Option A — use ${NUGET_PACKAGES:-$HOME/.nuget/packages}, add explicit restore/existence check and SHA-256 for 6.21.0 CLI without touching .config/dotnet-tools.json.)
- [x] [Review][Decision] F17 (low): Handoff pointer missing from Story 9.8 plan stub [_bmad-output/initiative-conversations/tickets/epic-portable-conformance-oracle/tickets/story-decide-conformance-case-dispositions-plan.md:76,86, _bmad-output/initiative-conversations/tickets/epic-portable-conformance-oracle/tickets/story-verify-retained-conformance-cases-execute-exactly-once-plan.md:1-6] — In the diff (after tickets.py note refused entries 7 and 8), neither Story 9.7's plan, Story 9.8's plan, tickets.toml, nor the epic file received a ledger handoff link. Commit 47607579 subsequently linked both the ledger and approval record in Story 9.7's plan, leaving Story 9.8's plan as a 5-line draft stub referencing neither file (though Story 9.8 depends on 9.6 in tickets.toml and the ledger records handoff.recipients: ['9.7', '9.8']). Options: Option A (Recommended): Leave Story 9.8's draft plan stub untouched until Story 9.8 is planned (matching how Story 9.7 picked up the ledger and approval links in `47607579`), since Story 9.8 already depends on 9.6 in `tickets.toml` and the ledger lists `handoff.recipients: ['9.7', '9.8']`; Option B: Add a `context:` entry referencing `conformance-case-dispositions-v1.json` and `conformance-case-dispositions-v1-quality-approval.json` to Story 9.8's draft plan stub now. Recommended: Option A — avoids editing an unplanned sibling stub when Story 9.8 already depends on 9.6 and the ledger lists both recipients. Resolved: rejected (Option A — leave Story 9.8 draft stub untouched until Story 9.8 planning; already tracked by 9.8 dependency on 9.6 and ledger handoff.recipients.)
- [x] [Review][Decision] F18 (low): Row 96 evidence records no assembly SHA-256 [docs/release-evidence/conformance-case-dispositions-v1-row96.trx.xml:1, tests/review/test_conformance_dispositions.py:310] — Neither inventory.row96 nor the raw TRX receipt records an assembly SHA-256 (standard VSTest TRX also embeds no commit SHA); check_result verifies only the basename of the Debug /tmp/... codeBase path. Because row 96 has portableCredit: false and is corroboration-only, this is a minor provenance gap. Options: Option A (Recommended unless re-running under F1 Option A): Keep `row96` without `assemblySha256` because row 96 has `portableCredit: false` (corroboration only) and the plan task did not require an assembly digest; Story 9.7 enforces assembly digests for actual preservation credit; Option B: Capture and store `assemblySha256` alongside the fresh row 96 receipt if re-running under F1 Option A, and update the verification script to print it. Recommended: Option A — row 96 grants no preservation credit and the plan did not require an assembly digest (switch to Option B only if re-running under F1 Option A). Resolved: patch (Option B — capture and record assemblySha256 alongside the fresh row 96 receipt and print it in the verification script.)
- [x] [Review][Decision] F27 (low): check_cases does not validate acceptedSource revision/sourcePath prefix or resolve af51d8f spans [tests/review/test_conformance_dispositions.py:155-156] — Lines 155-156 compare acceptedSource and acceptedRecord only against the hash-bound CSV strings, without asserting that acceptedSource begins with the revision and frozen[name]['sourcePath'] or resolving the 109 line spans at af51d8f and story-9.2-final-record-v2.json (despite plan:80 recording that all 109 matched). Options: Option A (Recommended): Assert the `acceptedSource` prefix (`f'{revision[:7]}:{frozen[name]["sourcePath"]}:'`) in `check_cases` (fast, no Git subprocesses), keeping the 109 line-span check at `af51d8f` as a one-time audit note (and Story 9.7 directly reads those spans); Option B: Also shell out to `git show af51d8f:<path>` inside `test_conformance_dispositions.py` to confirm all 109 `acceptedSource` line ranges (and `story-9.2-final-record-v2.json` line numbers) resolve on every test run. Recommended: Option A — fast prefix verification without adding 109 Git subprocess calls to every run. Resolved: patch (Option A — assert acceptedSource prefix f'{revision[:7]}:{frozen[name]["sourcePath"]}:' in check_cases.)
- [x] [Review][Decision] F37 (low): Verification commands rely on host-local run-with-temp outside the repository [_bmad-output/initiative-conversations/tickets/epic-portable-conformance-oracle/tickets/story-decide-conformance-case-dispositions-plan.md:106,138] — BH bullet 3b: Both verification commands invoke run-with-temp, which lives at /home/administrator/.local/bin/run-with-temp outside the repository, rather than using the portable mktemp -d + trap pattern from docs/runbooks/current-change-validation.md:61-63. Options: Option A (Recommended): Keep `run-with-temp` for consistency with peer story plans (e.g. Stories 9.7, 12.2, 16.3) and add a one-line parenthetical noting `mktemp -d` + `trap` from `current-change-validation.md:61-63` as the portable equivalent; Option B: Replace `run-with-temp` inline with `scratch=$(mktemp -d); trap 'rm -rf -- "$scratch"' EXIT; export TMPDIR="$scratch" TMP="$scratch" TEMP="$scratch"` to match `current-change-validation.md:61-63`. Recommended: Option A — stays consistent with peer story plans while pointing non-local operators to the portable runbook pattern. Resolved: patch (Option A — keep run-with-temp and add a one-line parenthetical noting mktemp -d + trap from current-change-validation.md:61-63.)

- [x] [Review][Patch] F2 (medium): test_decision_faults is masked by DECISION_SHA256 and APPROVAL_SHA256 inside check_decisions [tests/review/test_conformance_dispositions.py:215-258, tests/review/test_conformance_dispositions.py:249-250, tests/review/test_conformance_dispositions.py:228-258, tests/review/test_conformance_dispositions.py:209-258]
- [x] [Review][Patch] F4 (medium): Required R1 scope, governing-requirement, rationale, and metadata fields lack semantic assertions outside digest pins [tests/review/test_conformance_dispositions.py:138-194,209-228, tests/review/test_conformance_dispositions.py:150-166, tests/review/test_conformance_dispositions.py:169-194, tests/review/test_conformance_dispositions.py:138-194,209-228,268-269,324-363, tests/review/test_conformance_dispositions.py:138-194]
- [x] [Review][Patch] F5 (medium): Top-level ledger digestRule is never checked and sits outside digest pins [tests/review/test_conformance_dispositions.py:198-206]
- [x] [Review][Patch] F6 (medium): Inner object schemas allow unexpected stray keys outside digest pins [tests/review/test_conformance_dispositions.py:198, tests/review/test_conformance_dispositions.py:150-166]
- [x] [Review][Patch] F7 (medium): bound_file accepts intra-repo symlinks and Windows drive-relative paths and has no fault tests [tests/review/test_conformance_dispositions.py:42-48]
- [x] [Review][Patch] F9 (medium): check_result accepts None == None or empty string IDs for UnitTest and Execution linkage [tests/review/test_conformance_dispositions.py:305-307, tests/review/test_conformance_dispositions.py:304-307]
- [x] [Review][Patch] F10 (medium): check_result uses wildcard XML namespaces and skips UnitTest/@storage and TestEntry [tests/review/test_conformance_dispositions.py:294-310, tests/review/test_conformance_dispositions.py:295-308]
- [x] [Review][Patch] F11 (medium): .gitattributes omits -text diff for byte-hashed CRLF row-96 C# files [.gitattributes:195-197]
- [x] [Review][Patch] F14 (medium): prepare-build failure diagnostic is discarded on nonzero exit [_bmad-output/initiative-conversations/tickets/epic-portable-conformance-oracle/tickets/story-decide-conformance-case-dispositions-plan.md:120-122]
- [x] [Review][Patch] F15 (medium): Verification script leaves result uninitialized and masks exit status when row96.trx is absent [_bmad-output/initiative-conversations/tickets/epic-portable-conformance-oracle/tickets/story-decide-conformance-case-dispositions-plan.md:126-134, _bmad-output/initiative-conversations/tickets/epic-portable-conformance-oracle/tickets/story-decide-conformance-case-dispositions-plan.md:128-134]
- [x] [Review][Patch] F19 (low): test_decision_faults omits fault cases for several check_decisions fields [tests/review/test_conformance_dispositions.py:231-258]
- [x] [Review][Patch] F20 (low): test_row96_requires_the_exact_passing_result only mutates three UnitTestResult attributes [tests/review/test_conformance_dispositions.py:313-321]
- [x] [Review][Patch] F21 (low): accepted_cases omits migration status/role, storyId, and completePassingExecution checks [tests/review/test_conformance_dispositions.py:63-108, tests/review/test_conformance_dispositions.py:67-69]
- [x] [Review][Patch] F22 (low): accepted_cases uses dict() on changedAssertionRows instead of unique_keys [tests/review/test_conformance_dispositions.py:68]
- [x] [Review][Patch] F23 (low): accepted_cases skips unexpected lane values and empty executed results [tests/review/test_conformance_dispositions.py:73-75]
- [x] [Review][Patch] F24 (low): preservation converts testDenominator testIds lists to set() without duplicate checks [tests/review/test_conformance_dispositions.py:118-120, tests/review/test_conformance_dispositions.py:118-124]
- [x] [Review][Patch] F25 (low): audited_cases Review decision split matches ### subsection, ignores duplicates, or raises IndexError [tests/review/test_conformance_dispositions.py:53]
- [x] [Review][Patch] F26 (low): audited_cases DictReader silently accepts duplicate headers and extra/missing columns [tests/review/test_conformance_dispositions.py:56-57]
- [x] [Review][Patch] F28 (low): test_inventory_and_sources omits source-key path binding and tierApproval content check [tests/review/test_conformance_dispositions.py:261-280]
- [x] [Review][Patch] F29 (low): migrationRowSha256 comparison accepts None == None [tests/review/test_conformance_dispositions.py:162]
- [x] [Review][Patch] F30 (low): check_cases does not assert exact 104/5 coverageStory counts [tests/review/test_conformance_dispositions.py:169-194]
- [x] [Review][Patch] F31 (low): Attestation payload check does not reject embedded tab, CR, or LF delimiters [tests/review/test_conformance_dispositions.py:278]
- [x] [Review][Patch] F32 (low): check_result allows omitted failure/error attributes in TRX Counters [tests/review/test_conformance_dispositions.py:298-300]
- [x] [Review][Patch] F33 (low): check_result checks global METHOD instead of evidence['method'] [tests/review/test_conformance_dispositions.py:302]
- [x] [Review][Patch] F34 (low): check_result TestMethod concatenation raises TypeError when absent and permits dot shift [tests/review/test_conformance_dispositions.py:309]
- [x] [Review][Patch] F35 (low): check_result codeBase check raises TypeError when absent and fails on Windows separators on POSIX [tests/review/test_conformance_dispositions.py:310]
- [x] [Review][Patch] F36 (low): Verification script ignores failing substitutions under bash -e [_bmad-output/initiative-conversations/tickets/epic-portable-conformance-oracle/tickets/story-decide-conformance-case-dispositions-plan.md:115-118]

- [x] [Review][Defer] F16 (medium): auditRevision d00e628f is unreachable from HEAD and all refs after rebase [tests/review/test_conformance_dispositions.py:149, docs/release-evidence/conformance-case-dispositions-v1.json:15] — deferred: Pre-existing/upstream provenance break — `d00e628f` is the `reviewed_revision` inside the frozen December 17 audit CSV committed in `7be85985` (rewritten from `d00e628f` to `8c0ac918` during the same `git pull --rebase`). Story 9.6's plan forbids rewriting audit inputs (`plan.md:41`). Record the `d00e628f -> 8c0ac918` mapping when documenting the rebase (or under Story 9.8 / Epic 14 evidence consolidation) without modifying the CSV.

#### Rejected

- R1 (`false`): Patch omits primary ledger conformance-case-dispositions-v1.json [/tmp/bmad-code-review-diff.52ZsV2wx.patch] — false (intentional Step 1 chunking; ledger belongs to follow-up Group B) The ledger is committed in db482f49 / 9abd03b3 and byte-identical at HEAD; it was intentionally excluded because the user selected Group A chunking in Step 1, scheduling the ledger for Group B.
- R14 (`low`): owner field is overloaded across case and decision layers [tests/review/test_conformance_dispositions.py:167,219-220] — low (rarely causes confusion given explicit assertions and role field; renaming inside frozen inventory/decisions would force re-hashing and re-approval, far more than a direct correction) Verified both fields plus decision['role'] are asserted against exact strings; the naming overlap causes no wrong result and is purely a minor clarity issue inside the frozen ledger schema.
- R24 (`low`): check_result raises ValueError instead of AssertionError on missing/duplicate XML elements [tests/review/test_conformance_dispositions.py:295-308] — low (ValueError already fails pytest unambiguously; replacing idiomatic tuple unpacking with a helper only changes exception class for narrow fault tests) Verified lines 295-308 use tuple unpacking; pytest still fails loudly on ValueError, so this only matters inside a fault test expecting strictly AssertionError.
- R41 (`false`): preservation silently drops non-required obligations [tests/review/test_conformance_dispositions.py:126-129] — false (intentional filter matching required-obligation contract) Filtering for preservationState == 'required' intentionally implements the spec ('required obligations'); all 969 obligations in rc.1 are 'required', and asserting == 'required' would falsely reject a future optional obligation.
- R42 (`low`): preservation does not guard closure testIds being null or a string [tests/review/test_conformance_dispositions.py:126-129] — low (unreachable on the frozen schema-bound rc.1 manifest; purely defensive extra check) Verified line 127 calls .get('testIds', []) without isinstance(..., list); rc.1 is a frozen SHA-256- and schema-bound manifest whose testIds are JSON arrays, so this cannot happen on the committed file.
- R60 (`false`): Patch omits conformance-case-dispositions-v1.json [/tmp/bmad-code-review-diff.52ZsV2wx.patch] — false (intentional Step 1 chunking; ledger belongs to follow-up Group B) Intentional Step 1 Group A chunking selected by the user; the ledger is committed in 9abd03b3 and reserved for follow-up Group B.
- R64 (`false`): Primary ledger omitted from the patch file [/tmp/bmad-code-review-diff.52ZsV2wx.patch] — false (intentional Step 1 chunking; ledger belongs to follow-up Group B) Intentional Step 1 Group A chunking selected by the user; the ledger is committed in 9abd03b3 and reserved for follow-up Group B.
- R65 (`false`): Normalized proposal plus grouped decision differs from flat per-row resolved records [docs/release-evidence/conformance-case-dispositions-v1.json:6,2921,3267-3400] — false (intentional append-only design per frozen plan intent; changing it would edit/violate frozen intent) Plan line 35 (frozen intent) specifies one append-only ledger and plan line 99 explicitly prescribes keeping original rows immutable and appending grouped decisions; decisions[0] approves each listed case's proposal and sets row96: 'corroboration only'.
- R66 (`false`): Blanket retention of all 95 H proposals and H13 pre-review wording [_bmad-output/initiative-conversations/tickets/epic-portable-conformance-oracle/tickets/story-decide-conformance-case-dispositions-plan.md:48] — false (matches frozen plan intent and Quality / CI decision; changing it would edit frozen intent) Plan line 35 (frozen intent) explicitly directs recommending retention of all 109 at full strength, and line 48 describes the pre-review state prior to Quality / CI's decision (no implicit retirement); Quality / CI then retained all six while keeping A-1 open.
- R71 (`false`): Row 96 used Debug/source mode and prose-only C# equivalence comparison [_bmad-output/initiative-conversations/tickets/epic-portable-conformance-oracle/tickets/story-decide-conformance-case-dispositions-plan.md:81,103] — false (intentional, disclosed corroboration-only execution matching runbook) Source mode selects Debug per docs/runbooks/current-change-validation.md:58, is explicitly disclosed, and row 96 carries portableCredit: false (corroboration only); source/helper bytes are SHA-256-pinned and IA confirmed the C# equivalence matches both files.
- R74 (`false`): tests/review/ sits outside pyproject.toml testpaths and routine CI [tests/review/test_conformance_dispositions.py] — false (intentional placement required by plan and repo CI/CD policy) Explicitly required by plan line 67 ('outside routine CI') and AGENTS.md CI/CD policy forbidding story-evidence checks in module CI.
