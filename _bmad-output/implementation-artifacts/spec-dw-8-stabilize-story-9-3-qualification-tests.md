---
title: 'Stabilize cancellation and listener teardown checks'
type: 'bugfix'
created: '2026-11-30'
status: 'done'
route: 'oneshot'
review_loop_iteration: 0
context: ['{project-root}/docs/runbooks/current-change-validation.md']
---

<frozen-after-approval reason="human-owned intent">

## Intent

Investigate DW-8 under Story 9.3 and address test scheduling and fixture teardown races identified during qualification. Preserve the proof that a caller can cancel while the authority invocation remains blocked, and that live fixture listeners close after teardown. Verify both affected lanes with a dedicated implementing agent, then run the full mapped build and tests before closing the ledger entry.

</frozen-after-approval>

## Implementation Notes

- CI run [45473981314](https://github.com/Hexalith/Hexalith.Conversations/actions/runs/45473981314) timed out while the worker test waited for authority entry. The test launches the caller on a dedicated thread, verifies cancellation while the authority remains blocked, and releases the test authority even when setup or an assertion fails.
- The Story 16.3 fixture waits up to five seconds for its named listeners after disposing resources. A listener that stays open fails with its endpoint and port. The earlier teardown failure did not identify its port.
- Both affected Release projects built cleanly. The final cancellation change passed 20 single-processor cases and the full 41-case worker admission class. All five Story 16.3 scenarios passed in three live runs. Loopback controls confirmed that the probe accepts delayed shutdown and reports a persistent listener.
- The latest baseline CI run and the full local run surfaced contention failures in two Story 16.1 tests. Separate commits `42f5c82a5ab3bbeeae68cb5d3dfa4a178b992b60` and `eb361113b657f75cddb76a851e1a248b0150e391` teach the fixture to redeliver a distinct message through the peer after the competing delivery completes. The fixture requires the peer to process the message and still checks that both replicas observe the same healthy persisted state. All seven Story 16.1 tests passed in 12 live repetitions, including observed peer redelivery after both supported contention outcomes.
- The mapped Release solution build finished with zero warnings and errors. All 3,311 tests in 11 .NET projects passed with zero skips, including 59 live integration tests. The 27 Python tooling tests ran via the documented `uv` command, and all nine packaged-client tests passed. Package validation passed for five package and symbol pairs, both isolated consumers, and seven minimal-module compatibility assertions.

## Review Triage Log

- Medium. Bounded failure cleanup now releases the authority, drains the worker and any entered hook, and observes late faults while preserving the original failure.
- Low. The adjacent authority-acquisition theory calls the worker directly. The production deadline currently schedules the authority off-thread. Adapting that theory to guard a future inline invocation would require changing its separate deadline and cancellation setup.
- Medium. The build notes record the original timeout, the unknown listener identity, and the verification results.
