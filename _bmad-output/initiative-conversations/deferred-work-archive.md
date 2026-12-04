### DW-1: Bound caller-stamped Agent and governance occurrences

origin: Story 9.3 remaining-patch review, 2026-11-25
location: src/Hexalith.Conversations/Aggregates/ConversationAggregate.OccurrenceBounds.cs
subject: Mutation timing and recovery
reason: A future caller occurrence could advance the last event time beyond the domain clock.
status: done 2026-11-30
archived: 2026-11-30
resolution: EventStore rejects new future occurrences and preserves exact no-op retries. Commit bf928f8e61764d0f9a034ab9cefeb1aa5ac6f523.

### DW-2: Document recovery after a pilot API clock rejection

origin: Story 9.3 remaining-patch review, 2026-11-25
location: module/platform-handoff.md
subject: Mutation timing and recovery
reason: A corrected API clock cannot change the terminal result retained under the original key.
status: done 2026-11-30
archived: 2026-11-30
resolution: The runbook explains evidence for a fresh attempt, and tests cover the old-key and new-key API outcomes. Commit 497ab2352f9ec3ea7be33e9a5c67a9127cefd79c.

### DW-3: Document recovery after an earlier caller occurrence is rejected

origin: Story 9.3 remaining-patch review, 2026-11-25
location: docs/integration-guide.md
subject: Mutation timing and recovery
reason: The adopter guide omitted how to proceed after a concurrency-related timestamp rejection.
status: done 2026-11-30
archived: 2026-11-30
resolution: The guide and replay tests cover fresh intent, historical occurrences, and exact retries. Commit 2ae7cad9695d541a1fd2f52e81c4b48dee8ba8dc.

### DW-4: Order equal-time detail evidence by source position

origin: Story 9.3 remaining-patch review, 2026-11-25
location: src/Hexalith.Conversations.Server/Projections/ConversationProjectionMaterializer.cs
subject: Detail presentation
reason: Equal-time evidence used entry identifiers, which could reverse message append order.
status: done 2026-11-30
archived: 2026-11-30
resolution: Materialization uses source order. Edited messages keep their append position for sorting and their edit position for citation. Commit b0e19682f4d54d70951c2c986bfea7ec318bc7cc.

### DW-5: Verify effective gateway retention in the qualification runner

origin: Story 9.3 remaining-patch review, 2026-11-25
location: tests/packaged-client-journey/run.py
subject: Packaged-client qualification
reason: A gateway command line can override values shown in its Aspire environment.
status: done 2026-11-30
archived: 2026-11-30
resolution: The runner derives effective retention from the reported launch and application arguments and rejects unverifiable settings. Commit f0672e3270de9244a5e472b5df06200887a8bbd5.

### DW-6: Align the Builds CLI with the owned producer

origin: Story 9.3 remaining-patch review, 2026-11-25
location: .config/dotnet-tools.json
subject: Packaged-client qualification
reason: The pinned CLI and direct Builds release differed, producing HXW009.
status: done 2026-11-30
archived: 2026-11-30
resolution: The exact 6.12.1 producer passed both source and package preparation. Commit 20927ca59ae9bd453a2979303beefb7bb69a3f2b.

### DW-7: Run packaged-client helper tests in CI

origin: Story 9.3 remaining-patch review, 2026-11-25
location: .github/actions/after-unit-tests/action.yml
subject: Packaged-client qualification
reason: The packaged-client runner and outage tests previously ran only locally.
status: done 2026-11-30
archived: 2026-11-30
resolution: The existing module action discovers and runs both test modules. Commit 3716047aafe7930ec0ea081571a92a0593512726.

### DW-8: Investigate intermittent worker-cancellation and listener teardown failures

origin: Story 9.3 remaining-patch review, 2026-11-25
location: Story 9.3 remaining-patch review, CI run 45473981314
subject: Packaged-client qualification
reason: The ledger records two intermittent failures and passing reruns.
status: done 2026-11-30
archived: 2026-11-30
resolution: The cancellation test isolates caller scheduling and releases the blocked authority on failure. The live fixture waits for named listeners to close and reports any port still reachable at its five-second deadline. Focused runs and the full Release build and test suite passed. Commit e59fa59462b417a6530612909af64e5e5a96eadd. [Verification](../implementation-artifacts/spec-dw-8-stabilize-story-9-3-qualification-tests.md)

### DW-10: Map the Builds dependency in the source enrollment fixture

origin: Story 9.3 remaining-patch review, 2026-11-25
location: tests/Hexalith.Conversations.Contracts.Tests/PlatformEnrollmentMappingTest.cs
subject: Packaged-client qualification
reason: The original fixture left its Builds Tooling dependency unmapped.
status: done 2026-11-30
archived: 2026-11-30
resolution: Already resolved by the Story 9.3 follow-up in 23c40a3f. Excluded from the seven implementations.

### DW-11: Verify tenant index redelivery after an ambiguous failure

origin: Story 12.3 verification and review, 2026-11-27
location: tests/Hexalith.Conversations.Server.Tests/TenantAccess/ConversationTenantIndexInitializerTest.cs
subject: Tenant index recovery
reason: The older regression expected same-host redelivery to proceed after the index write raised an ambiguous failure.
status: done 2026-11-30
archived: 2026-11-30
resolution: Already resolved by cad112d45ee4c5da1d8da2b3a3c8e4320ed599e4. The test verifies the same-host fence and successful recovery after restart. Fresh mapped Debug and Release verification passed. Excluded from the implementation count.

### DW-12: Verify dispatch ledger recovery through Dapr and Redis

origin: Story 12.3 code review, 2026-11-27
location: tests/Hexalith.Conversations.IntegrationTests/Epic16/Story16_3EvidenceTests.cs
subject: Live projection dispatch recovery
reason: The canonical live route and injected persistence failure were covered without reading the dispatch ledger through the same adapter.
status: done 2026-11-30
archived: 2026-11-30
resolution: The live regression verifies authenticated failure and reconcile outcomes, pending and completed Dapr state, and the index and detail generation for the original dispatch. Commit 41ef78bbc798dc6b68a331d53730bde38a37c53a.

### DW-13: Reject an exact-version package restored from the wrong feed

origin: Story 12.3 code review, 2026-11-27
location: tests/tooling/test_package_contract.py
subject: Package qualification
reason: The consumer tests had no negative case for a successfully restored candidate ID and version from a different source.
status: done 2026-11-30
archived: 2026-11-30
resolution: Actual NuGet restores and source metadata prove the maintainer command rejects a package from the wrong feed before build in both consumers. Commit 100a2cac4bf3bc2449688de2cf5a47fc099889bd.
