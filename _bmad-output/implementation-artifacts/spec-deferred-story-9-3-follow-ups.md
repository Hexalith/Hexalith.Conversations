---
title: 'Complete deferred Story 9.3 follow-ups'
type: 'chore'
created: '2026-11-30'
status: 'done'
route: 'oneshot'
review_loop_iteration: 0
context: ['{project-root}/docs/runbooks/current-change-validation.md']
---

<frozen-after-approval reason="human-owned intent">

## Intent

Complete seven eligible entries from the checked-in ledger under one parent, using an individual implementing and verifying agent and a separate validated commit for each entry. Start with Story 9.3, where an unchecked caller occurrence can advance a conversation's event clock and affect later operations. Prioritize write correctness and recovery, then adopter-facing read consistency and qualification. Keep existing event provenance and idempotency behavior. Record skipped entries and their reasons. Run the full build and maintained tests, commit any validation fixes separately, close verified entries in a separate ledger commit, and push directly to `main` after the shared check passes.

</frozen-after-approval>

## Implementation Notes

- Assign local `DW-` IDs to the selected legacy entries and use those IDs in commit messages and the ledger dispositions. The selected parent is Story 9.3. Its sibling subjects are mutation timing and recovery, detail presentation, and packaged-client qualification.
- Work in this order: caller future timestamp bound, confirmed pilot clock-rejection recovery, earlier caller occurrence recovery, equal-time detail evidence order, effective gateway retention, Builds CLI producer alignment, and packaged-client runner test enrollment. Consider the flake and deployed retention entries if an earlier item is unavailable. The source enrollment mapping entry has a recorded resolution.
- The maintained qualification uses the exact Builds producer tagged `v6.12.1`. At batch entry, `main` pinned CLI 6.11.3. The initial shared check also reported that the isolated compatibility overlay selected EventStore 5.7.1 while the direct Builds catalog selected 5.8.0.
- The occurrence bound applies when EventStore dispatches a new write. Pure replay and exact retries preserve their recorded occurrences.
- Equal-time evidence uses its durable source position. An edited message still cites the latest visible edit and sorts by its original append position. Existing detail rows use the new order after reprojection.

- The mapped Release solution build passed with zero warnings and errors. All 3,311 tests in 11 native projects passed, including all 14 browser, 26 AppHost, and 59 Dapr integration tests. Python tooling passed 27 tests and the packaged-client runner passed nine. The five package and symbol pairs, public and testing consumers, and seven isolated compatibility assertions passed.

## Review Triage Log

- Medium. Gateway status identifies a terminal validation failure without its detailed domain reason. The recovery procedure now requires independent host-clock evidence and confirmation that the mutation had no effect.
- Medium. A Current projection may already trail the event that caused the rejection. The adopter guide now calls out lag before the read and concurrent writes afterward.
- Medium. Aspire's Platform snapshot includes `dotnet run` launcher options and the application-argument separator. The retention verifier handles that launch shape and checks the resulting application's overrides.
- Medium. Equivalence reporting in the existing rebuild verifier omits evidence entries. This batch changes materialization order. The existing focused replay and ordering checks compare the materialized evidence directly.
- False. The static governance helper calls identified in review belong to non-packable, test-only command harnesses with no production registration or persistence path. EventStore selects the clock-aware overloads for live commands.
- Medium coverage limitation. Pilot API tests use controlled gateway receipts, and the stale-occurrence tests exercise pure domain decisions. Separate admission tests check clock and identity rules. These checks do not claim a deployed pilot journey.
