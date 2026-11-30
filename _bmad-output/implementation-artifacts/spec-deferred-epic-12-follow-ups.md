---
title: 'Complete eligible Epic 12 deferred follow-ups'
type: 'chore'
created: '2026-11-30'
status: 'done'
route: 'oneshot'
review_loop_iteration: 0
context: ['{project-root}/docs/runbooks/current-change-validation.md']
---

<frozen-after-approval reason="human-owned intent">

## Intent

Use the highest-priority eligible finding to select a parent in the Conversations deferred-work ledger. Implement and verify up to seven findings from sibling subjects under that parent, with a dedicated agent and individual commit for each. Record dispositions, run the full build and maintained test suite, update the ledger in a separate commit, and push verified changes to main.

</frozen-after-approval>

## Implementation Notes

- The Story 9.3 batch is already published. Its remaining retention qualification requires an enrolled deployment with pre-change status records.
- The Epic 12 follow-ups start with tenant index redelivery, live projection dispatch recovery, and package feed provenance. Verify that the reported gaps remain present before changing code. Preserve the previous Story 12 acceptance records and approved decisions.
- DW-11 was already resolved by `cad112d45ee4c5da1d8da2b3a3c8e4320ed599e4`. Fresh source-mode Debug and package-mode Release builds each passed the exact initializer test with zero skips.
- DW-12 extends the existing live recovery scenario to read the pending and completed dispatch ledger through the Dapr adapter. The dispatch ID, wire responses, stored generation, index and detail all refer to the same operation. The dedicated agent verified all five live recovery scenarios with zero skips. Implementation commit `41ef78bbc798dc6b68a331d53730bde38a37c53a`.
- DW-13 exercises the maintainer command with real NuGet restores from two disposable feeds. It verifies the exact restored source and requires both the public and testing consumers to reject a misplaced package before build. All 14 focused package contract tests passed, including both wrong-feed subcases. An in-memory control that omitted verification for the testing consumer failed at the attempted build. Implementation commit `100a2cac4bf3bc2449688de2cf5a47fc099889bd`.
- The mapped Release solution built with zero warnings and errors. All 3,311 tests across 11 .NET test projects passed with zero skips, including the browser, AppHost and Dapr integration lanes. All 28 Python tooling tests and all nine packaged-client runner tests passed. Validation passed for five package and symbol pairs, both package-only consumers and seven isolated minimal-module compatibility assertions. The browser harness regenerated seven tracked screenshots. The original files were restored before the ledger update.

## Review Triage Log

- Medium. The live scenario now checks the initial and reconcile response outcomes over the authenticated receiver for the original dispatch ID.
- Medium. The recovered detail and index must both refer to the original completed ledger, even when the query can read an older row whose ledger has expired.
- Medium. The wrong-feed cases now enter through the maintainer command.
- Medium. The wrong-feed cases independently verify rejection in both package consumers.
