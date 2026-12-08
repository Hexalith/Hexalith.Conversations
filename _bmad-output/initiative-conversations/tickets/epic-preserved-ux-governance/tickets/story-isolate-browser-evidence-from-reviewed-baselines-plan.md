---
ticket: 3
status: done
type: bugfix
title: Isolate browser evidence from reviewed baselines
v6_key: 8-3-isolate-browser-evidence-from-reviewed-baselines
created: '2026-11-30'
route: oneshot
review: quick
review_source: pinned
lenses_ran: [quick]
review_loop_iteration: 0
context:
- docs/runbooks/current-change-validation.md
- _bmad-output/initiative-conversations/archive-v6/epic-8-context.md
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** Responsive and accessibility browser tests overwrite shared reviewed evidence. Concurrent runs can replace one another's artifacts and modify tracked files.

**Approach:** Give each process a unique evidence directory under the default CI collection path or a caller-selected parent. Keep the existing browser assertions and failure output, and provide a deliberate baseline update with a reviewable diff. Verify two simultaneous full Admin Web runs in a clean checkout and check the caller-selected parent separately.

</frozen-after-approval>

## Implementation Notes

- Both browser lanes share a unique run directory under
  `TestResults/shared-ci/browser-evidence`. The current shared CI artifact already
  collects that path. `HEXALITH_BROWSER_EVIDENCE_PARENT` overrides the parent.
- Failure summaries retain partial observations and report whether the lane completed.
  Successful lanes write manifests that bind their output files to the same run.
- `scripts/prepare-browser-baseline-update.py` prepares a full Git patch against
  the reviewed baseline. The maintainer applies it explicitly after review.
  The current-change runbook documents the commands.

### Verification

- Mapped package restore and Release solution build passed with zero build
  warnings or errors. Individual `dotnet test --project <project> --no-build
  --no-restore` runs passed 3,311 tests across 11 projects with zero skips,
  including the enabled live AppHost lane and IntegrationTests. The maintained
  tooling and packaged-client tooling suites passed 28 and 9 tests respectively.
- Ran the candidate Release Admin Web assembly twice concurrently in a clean
  disposable sparse checkout with `-failSkips -showLiveOutput -result-trx` and
  distinct report paths. Both exited 0 with 14 passed, zero failed, and zero
  skipped. Their default directories were
  `run-56ac7ba6bd27497b8496b8ee9b7bc4e8` and
  `run-5ebfe2232d334eeba4cbb645ab9973de`. Git porcelain was empty before and after.
- A third full run used an external parent with a space in its path. It exited
  0 with 14 passed and reported `run-6088db95ec174e9093421954c539ab3a` under that
  parent. Every run had 84 responsive rows, 39 resolvable screenshot references,
  and 15 accessibility rows. All 49 generated files in each run matched their
  manifest digests.
- The baseline command rejected incomplete, altered, and mixed-run inputs.
  Windows-style summary line endings produced the same patch. The passing run's
  nine-file patch applied in the disposable checkout and the manual accessibility
  notes remained byte-identical.
- After the evidence files moved, the baseline command generated an applicable
  ten-file patch from a passing run without modifying the checkout. The patch
  used the current evidence paths, including the rewritten screenshot references,
  and left manual notes out. An invalid run stopped the documented preparation
  chain before the patch preview.
- The review rerun built the mapped Release solution with zero warnings and
  errors. All 3,724 tests across 11 native projects passed with no skips, including
  the live AppHost and integration tests. The maintained tooling suite passed 37
  tests, and the packaged-client tooling suite passed 12 tests.
- Two simultaneous default Admin Web runs and a run with a custom parent
  containing spaces each passed all 14 tests. They produced three distinct evidence
  directories, matched all file digests, and left the checkout clean. The refresh
  applied to a disposable baseline with all screenshot references resolving and
  the manual accessibility notes byte-identical. Incomplete, altered, and mixed
  runs produced no patch, and CRLF summaries generated the identical patch.

### Closure evidence

- Accepted on 2026-12-08 from the verification above and fix `9254a2cb244bb792ca3a646eee5200ec32a04903`, which has identical story changes in current history at `180efecf`. The fix restores baseline refresh at the relocated evidence path and stops before preview when preparation fails.
- The recorded Release build completed with zero warnings or errors. The review rerun passed 3,724 tests across 11 native projects without skips, plus 37 maintained tooling tests and 12 packaged-client tooling tests. Two concurrent default Admin Web runs and one custom-parent run each passed all 14 tests, produced isolated evidence with matching digests, and left the checkout clean. The refresh applied in a disposable checkout without changing the manual accessibility notes.
- Epic 8 remains in progress pending retrospective coverage of Story 8.3.

## Review Triage Log

- Medium, patched. Incomplete runs now show failed completion even when all observed
  rows passed. The baseline command rejects missing or altered manifests.
- Medium, patched. Patch preparation uses committed baseline bytes and leaves
  working-tree application to the maintainer, so a failed preparation cannot
  overwrite existing edits or partially refresh the baseline.
- Medium, patched. The patch builder verifies raw file digests before normalizing
  generated baseline text to LF.
- Medium, patched. Both lane manifests must identify the same run.
- Medium, patched. The documented Git patch includes added screenshots and preserves
  manually maintained accessibility notes.
- Low, patched. The runbook gives the native xUnit console switch and the default
  CI artifact location.
- Medium, deferred. The pre-existing test host chooses and releases a loopback port
  before starting its child. A competing healthy process could win that port before
  the child exits. No port collision occurred in the acceptance runs.
- Medium, patched. The ticket-tree migration moved both baselines in
  `c21a19c3dfbe345405bcb8cb7a6b33d9908c04d9`. Before the fix, a passing run could
  not produce a patch because `git show` looked in the old directory. The script
  and runbook now target the current baseline location.
- False. The native runner reports the exact per-run path with the documented
  `-showLiveOutput` switch. Default CI collection includes every run without
  depending on console output. A caller selecting a different parent controls
  collection for that parent.
- Medium, patched. A bad run exited 1 during preparation while both subsequent
  `git apply --allow-empty` invocations exited 0 on the empty file. The runbook
  now checks preparation and diff preview together, before the separate review
  and apply step.
