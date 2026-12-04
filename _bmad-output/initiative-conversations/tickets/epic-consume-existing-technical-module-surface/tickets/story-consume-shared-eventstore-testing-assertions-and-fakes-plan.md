---
ticket: 7
status: done
type: refactor
baseline_revision: "582526e9cb5f12551c38ff9e24fc1fdba4e609ee"
title: Consume shared EventStore.Testing assertions and fakes
v6_key: 2-7-consume-shared-eventstore-testing-assertions-and-fakes
---

# Story 2.7: Consume shared EventStore.Testing assertions and fakes

Status: done

<!-- Note: Validation is optional. Run validate-create-story for quality check before dev-story. -->

## Story

As a Conversations maintainer,
I want the test projects to consume the shared `Hexalith.EventStore.Testing` assertions/fakes **wherever an in-module duplicate of them actually exists** — so duplicate in-module fakes and assertion helpers disappear and the module leans on the shared, tested equivalents,
so that the test scaffolding has one home, the conformance oracle is unweakened, and any part of FR-9 whose named "duplicate" turns out **not** to exist (or not to map to a shared equivalent) is honestly recorded via the Story 1.5 escape hatch rather than faked.

This is the **seventh and final consume story of Epic 2** (Consume Existing Technical-Module Surface) and covers **FR-9** (test-scaffolding consume). It is **test-only** — no `src/` production code changes. Relevant NFRs: **NFR1** (behavior preservation — the oracle must stay byte-identical in strength), **NFR7** (net10.0 / nullable / warnings-as-errors / CPM unchanged), **NFR8** (public/adopter-facing contract shapes untouched — this story does not touch contracts at all). Epic 2 is **Consume-only and confirmed to require no EventStore/Commons backward-compat edits** (epics §Epic-2).

> **READ THIS FIRST — disposition correction (the inventory's named "duplicate" is a misclassification; the genuine consume already landed in Story 2.4), mirroring the 2.4 / 2.5 / 2.6 precedents.** The inventory area `duplicate-test-fakes` (`docs/release-evidence/consume-promote-keep-inventory-v1.json`, **Consume**, **FR-9**, **51 LOC** frozen) names its `targetCapability` as *"Hexalith.EventStore.Testing assertions + in-memory repository fakes"* and its single attributed file is **`src/Hexalith.Conversations.Testing/Fixtures/RepositoryTestContext.cs`**. **Verified at the current tree (`582526e`): that file is a git-repository-root path locator** — a `sealed record RepositoryTestContext(string RootDirectory)` exposing `SolutionPath` / `SourceDirectory` / `TestDirectory` and a `Locate()` that walks up from `AppContext.BaseDirectory` until it finds `Directory.Packages.props` + `Hexalith.Conversations.slnx`. It has **zero overlap** with the EventStore.Testing surface — EventStore.Testing ships **no** repository-root locator; its `InMemory*` types are *data-store* fakes (`InMemoryStateManager : IActorStateManager`, `InMemoryReadModelStore : IReadModelStore`, `InMemoryCommandStatusStore`, …), not a filesystem repo locator. The Story 1.4 inventory conflated two senses of *"repository"* — **git repo locator** (what this file is) vs **data-repository fake** (what EventStore.Testing offers). **There is no shared equivalent to swap `RepositoryTestContext` for**, so it cannot be "removed and replaced"; it is domain/infra test scaffolding that belongs with **Keep**. Separately, the three concrete duplication targets named in the epics AC — `DomainResultAssertions`, `FakeEventStoreGatewayClient`, `InMemoryStateManager` — have **no in-module re-implementations at all** (verified: zero `IActorStateManager` implementors, zero `IEventStoreGatewayClient`/`*GatewayClient` test classes, zero `static class *Assertions` / `this DomainResult` extension types anywhere under `tests/` or `src/`). And the **genuine** EventStore.Testing fake-consume **already happened in Story 2.4**: `Hexalith.Conversations.Server.Tests` already references `Hexalith.EventStore.Testing` and uses the canonical `InMemoryReadModelStore` for its projection-persistence + fail-closed tests. So the honest Epic-2 outcome for FR-9 is: **(1)** establish & record that there is nothing left to remove-and-replace (no duplicate of the three named types; the one inventory "duplicate" is a misclassified repo locator with no shared equivalent); **(2)** confirm the real consume already landed in 2.4; **(3)** optionally adopt a shared EventStore.Testing assertion **only** where it is strictly equal-or-stronger than the existing assertion (record decision — see the assertion-strength warning below); **(4)** leave all nine domain conformance fixtures + Factories untouched; **(5)** record `story27StructuralDispositions` in the FR-20 ledger **and** an append-only inventory `changeLog` entry per `classification-change-procedure-v1` (this story re-scopes/corrects an accepted Consume area, so — like 2.6 — it takes a changeLog entry; **do not mutate any frozen `approxLoc`** — 51 / 1704 stay). [Source: docs/release-evidence/consume-promote-keep-inventory-v1.json#areas/duplicate-test-fakes; src/Hexalith.Conversations.Testing/Fixtures/RepositoryTestContext.cs]

> **ASSERTION-STRENGTH WARNING — do NOT blanket-swap to `DomainResultAssertions` (the AC-3 / "no oracle weakening" tripwire).** The aggregate command/state/event tests under `tests/Hexalith.Conversations.Tests/` assert `DomainResult` outcomes **directly and more strongly** than the shared helpers do. Concretely:
> - `DomainResultAssertions.ShouldBeRejection(result)` asserts only that the result *is* a rejection. The Conversations tests do **more**: they extract the rejection event (`result.Events.Single().ShouldBeOfType<ConversationRejectedDomainEvent>()`) and assert its **fields** (reason / code / message). Swapping these to `ShouldBeRejection` would **drop** the field assertions → **assertion weakening → forbidden** (AC-3).
> - `DomainResultAssertions.ShouldBeSuccess(result, expectedCount)` + `ShouldContainEvent<TEvent>(result)` are roughly equivalent to the existing `result.IsSuccess.ShouldBeTrue()` + `result.Events.Single().ShouldBeOfType<TEvent>()` **only** when the test asserts exactly success-and-a-typed-event and nothing more. Adopt the shared helper **only** in those strict-match cases; keep the direct assertions everywhere the test inspects event payload fields, ordering, or rejection detail.
> The domain-specific `SingleRejection(...)` extractor (if present) and the `FakeProjectionReadStore` / domain `Fake*` doubles are **not** EventStore.Testing duplicates (they implement Conversations-owned interfaces like `IConversationProjectionReadStore`) — **keep them**. The net of this story may legitimately be **zero or very few** assertion swaps; that is an acceptable, honest outcome — the value is the verified-gap finding + recording, exactly as in 2.6.

## Acceptance Criteria

1. **(AC-1 — establish and record that there is no in-module duplicate of the three named shared types to remove; correct the inventory's `duplicate-test-fakes` misclassification)**
   Given the epics names `DomainResultAssertions`, `FakeEventStoreGatewayClient`, and `InMemoryStateManager` as the duplication targets, and given the inventory classifies `duplicate-test-fakes` (single file `RepositoryTestContext.cs`, 51 LOC) as **Consume → FR-9** with target *"EventStore.Testing assertions + in-memory repository fakes"*, when the test tree is verified against the current commit (`582526e`), then it is established and recorded that: (a) there are **zero** in-module re-implementations of `DomainResultAssertions` (no `static class *Assertions` / `this DomainResult` extension), `FakeEventStoreGatewayClient` (no test class implements `IEventStoreGatewayClient`), or `InMemoryStateManager` (no test class implements `IActorStateManager`); (b) `RepositoryTestContext.cs` is a **git-repository-root path locator** with **no EventStore.Testing equivalent** (EventStore.Testing ships no repo-root locator; its `InMemory*` types are data-store fakes), so it is **misclassified** as a duplicate and is correctly **Keep** (domain/infra scaffolding). The misclassification is corrected non-silently via the Story 1.5 escape hatch (see AC-5). **No production `src/` change.**

2. **(AC-2 — confirm the genuine EventStore.Testing fake-consume already landed in Story 2.4; perform any further consume only where it is strictly equal-or-stronger)**
   Given the only genuine in-module use of an EventStore.Testing fake is `Hexalith.Conversations.Server.Tests` consuming the canonical `InMemoryReadModelStore` (adopted in Story 2.4 for `ConversationProjectionReadModelPersistenceTest` + `ConversationProjectionReadStoreFailClosedTest`), when the FR-9 consume scope is re-examined, then it is recorded that the substantive EventStore.Testing fake-consume **already exists** and is preserved. Where a shared EventStore.Testing assertion (`DomainResultAssertions.ShouldBeSuccess` / `ShouldContainEvent<T>` / envelope/sequence helpers) can replace an in-module assertion **with strictly equal-or-greater assertion strength and zero loss of any field/ordering/rejection-detail check**, it is adopted; **otherwise the direct assertion is kept** (no weakening — AC-4). Forcing a swap that drops any existing assertion is **explicitly out of scope**. Record the decision (which swaps, if any, and why the rest were kept) in the Dev Agent Record.

3. **(AC-3 — domain-specific conformance fixtures remain unchanged in the module)**
   Given the domain-specific conformance fixtures (the nine fixtures under `src/Hexalith.Conversations.Testing/Fixtures/` — redaction, provider-portability, tenant-isolation, idempotency, contract-validation, event-schema-evolution, platform-evidence-separation, buyer-acceptance-demo, conformance-core — plus the `Factories/ConversationTestIds` and the assembly marker), when this story completes, then they are **unchanged** (the inventory `domain-conformance-fixtures` Keep area, 1704 LOC). The Conversations-owned domain test doubles (`FakeProjectionReadStore : IConversationProjectionReadStore`, `FakeTenantAccessService`, `FakeParticipantDirectory`, `FakeMeterFactory`, etc.) are **not** EventStore.Testing duplicates and are **kept**. No frozen `approxLoc` is mutated (51 / 1704 stay).

4. **(AC-4 — test-only change; the conformance oracle stays 100% green and its assertion strength is not reduced)**
   Given this is a test-only change, when the full suite runs, then the conformance oracle is **100% green** and its **assertion strength is not reduced** versus the Story 1.1 baseline (no test deleted, no test weakened — verified). The conformance project is **monotonic vs the 2.6 close of 356**. The **public contract-shape diff** vs the Story 1.1 snapshot (`docs/release-evidence/public-contract-shape-baseline-v1.json`, 196 types) is **empty** (this story touches no contracts). No hot-path regression (NFR1).

5. **(AC-5 — disposition correction logged in the FR-20 ledger and inventory changeLog; standing conformance gate holds)**
   The disposition correction (FR-9: no in-module duplicate of the three named types exists to remove; `RepositoryTestContext` is a misclassified repo-root locator → Keep, not a Consume/EventStore.Testing duplicate; the genuine fake-consume already landed in Story 2.4) is recorded as an **append-only** `story27StructuralDispositions` section in the FR-20 at-risk register (`tests/Hexalith.Conversations.Conformance.Tests/AtRiskTestRegisterGenerationTest.cs` → **regenerate** `docs/release-evidence/at-risk-test-register-v1.{json,md}`; **never hand-edit** the JSON), following the `story22`…`story26StructuralDispositions` precedent, with a matching validation fact (e.g. `EveryStory27StructuralDispositionShouldBeAnchoredAndGreen`). Because this **corrects/re-scopes an accepted area's Consume disposition** (`duplicate-test-fakes` → the consume target is empty / the file is Keep), an append-only `changeLog` entry is added to `consume-promote-keep-inventory-v1.json` per `classification-change-procedure-v1` (mirroring `CL-shared-host-api-challenge-1` / `CL-generic-serialization-converters-challenge-1`: `entryId`/`type`/`areaId`/`date`/`raisedBy`/`rationale`/`resolution`/`resolutionRationale`; include `from`/`to` only if a literal disposition string changes), with **no frozen `approxLoc` mutated**. The **full conformance suite is 100% green** on the story branch and **monotonic vs 356** (the new ledger validation fact holds-or-grows it; **no test is retired** by this story). The **public contract-shape diff** is **empty**. The `Conformance.Tests → Server` project reference is **left untouched** (3.3 is the last owning story). No hot-path regression (NFR1/NFR2).

## Tasks / Subtasks

- [x] **Task 1 — Verify the duplicate-fake surface & the inventory's `duplicate-test-fakes` area (read-only baseline)** (AC: 1, 2, 3)
  - [x] **Verify zero in-module duplicates of the three named shared types** (read-only):
    - `grep -rnE ":\s*IActorStateManager|class \w*StateManager" tests src --include=*.cs` → expect **empty** (no `InMemoryStateManager` duplicate).
    - `grep -rnE ":\s*IEventStoreGatewayClient|class \w*GatewayClient" tests --include=*.cs` → expect **empty** (no `FakeEventStoreGatewayClient` duplicate; Conversations tests do not operate at the gateway level).
    - `grep -rnE "static class \w*Assert|this DomainResult|DomainResultAssertions" tests src --include=*.cs` → expect **empty** (no in-module `DomainResultAssertions`).
  - [x] **Read `src/Hexalith.Conversations.Testing/Fixtures/RepositoryTestContext.cs`** and confirm it is a git-repo-root path locator (`RootDirectory`/`SolutionPath`/`SourceDirectory`/`TestDirectory`/`Locate()`), with **no** EventStore.Testing equivalent (EventStore.Testing's `InMemory*` are data-store fakes, not a repo locator). Confirm its only consumer is `tests/Hexalith.Conversations.IntegrationTests/Testing/RepositoryTestContextTest.cs` (1 test) — both stay.
  - [x] **Confirm the genuine consume already landed in 2.4:** `tests/Hexalith.Conversations.Server.Tests/Hexalith.Conversations.Server.Tests.csproj` references `Hexalith.EventStore.Testing` (conditional local/external) and `ConversationProjectionReadModelPersistenceTest.cs` + `ConversationProjectionReadStoreFailClosedTest.cs` already use `InMemoryReadModelStore` from `Hexalith.EventStore.Testing.Fakes`. Record this as the existing, preserved FR-9 consume.
  - [x] **Survey the aggregate `DomainResult` assertion style** in `tests/Hexalith.Conversations.Tests/` (e.g. `Aggregates/ConversationAggregateRedactionTest.cs`): note that rejection-path tests assert the `ConversationRejectedDomainEvent` **fields** (stronger than `ShouldBeRejection`) and success-path tests assert a typed single event. Identify the **strict-match-only** candidates (success + single typed event, nothing more) that could adopt `DomainResultAssertions.ShouldBeSuccess`/`ShouldContainEvent<T>` **without** dropping any assertion. Expect few or none.
  - [x] **Before building, verify root-level submodule gitlinks are at recorded commits** (non-recursive — CLAUDE.md; never `--init --recursive`): EventStore `ad2c957`, Commons `30620b9`, FrontComposer `451830b`, Parties `485616f`, Tenants `5b4424e`, Folders `26ef107`, Projects `b941ba4`, Memories `089c5fd`, AI.Tools `45a8780`, Builds `a749c08` (clean at `582526e`). Submodule drift broke the 2.2 Release build — **CRITICAL carry-forward**. Initialize only root-level submodules as needed to build.
- [x] **Task 2 — Perform the available consume, or record the negative finding (test-only, no weakening)** (AC: 2)
  - [x] If (and only if) Task 1 found a strict-match aggregate assertion that `DomainResultAssertions.ShouldBeSuccess`/`ShouldContainEvent<T>` can replace with **strictly equal-or-greater strength** (no dropped field/ordering/rejection check), adopt it. Add `using Hexalith.EventStore.Testing.Assertions;` only in the touched test file(s). The owning test project must already (or now) reference `Hexalith.EventStore.Testing` — if a test project that needs the assertion does not yet reference it, add the **ProjectReference** mirroring the Server.Tests conditional pattern (local `..\..\Hexalith.EventStore\src\Hexalith.EventStore.Testing\…` + `HexalithEventStoreRoot` external condition); do **not** add a package version (it is a project reference, CPM unaffected).
  - [x] Otherwise, make **no test-logic change** and record the negative finding (the direct assertions are stronger; swapping would weaken the oracle → forbidden). Either way, record the decision + rationale in the Dev Agent Record. Keep ITANEO header, file-scoped namespace, nullable-/warnings-as-errors-clean.
  - [x] **Do NOT** delete `RepositoryTestContext.cs` or any domain `Fake*`/fixture (AC-3) — none is an EventStore.Testing duplicate.
- [x] **Task 3 — Confirm test-only, oracle green & un-weakened; contract shape untouched** (AC: 3, 4)
  - [x] Run the affected per-project suites (`tests/Hexalith.Conversations.Tests/`, `…Server.Tests/`, `…Conformance.Tests/`, plus any test project whose csproj changed). Confirm green.
  - [x] Confirm **no test deleted and no assertion weakened** vs the Story 1.1 baseline (the central AC-4 invariant for a test-only story). Confirm the nine `Fixtures/*` + `Factories/ConversationTestIds` are byte-unchanged (AC-3).
  - [x] Confirm the public-contract-shape baseline JSON is **byte-unchanged** (empty diff) — this story touches no `src/` contracts.
- [x] **Task 4 — Record the disposition correction in the FR-20 ledger and the inventory changeLog** (AC: 1, 3, 5)
  - [x] Extend `AtRiskTestRegisterGenerationTest.cs` with an **append-only** `story27StructuralDispositions` section recording: (1) the **FR-9 finding** — zero in-module duplicates of `DomainResultAssertions`/`FakeEventStoreGatewayClient`/`InMemoryStateManager` exist to remove; (2) the **`duplicate-test-fakes` correction** — `RepositoryTestContext.cs` is a git-repo-root locator with no EventStore.Testing equivalent → **Keep**, not a Consume duplicate (Story 1.4 conflated git-repo vs data-repository); (3) the **genuine consume already landed in Story 2.4** (`InMemoryReadModelStore` in Server.Tests) and is preserved; (4) the **AC-2 result** (which assertion swaps were adopted, if any, or the negative finding that direct assertions are stronger). Add the validation fact `EveryStory27StructuralDispositionShouldBeAnchoredAndGreen`. **Regenerate** the `.json` via the test; update the companion `.md`. Append-only — do not rewrite accepted `story22`…`story26` rows.
  - [x] **Inventory changeLog (this story DOES need one — same as 2.6):** because the `duplicate-test-fakes` Consume area is corrected (its named consume target does not match its single file; the file is Keep / the consume target is empty), append a `changeLog` entry to `consume-promote-keep-inventory-v1.json` per `classification-change-procedure-v1`, mirroring `CL-shared-host-api-challenge-1` / `CL-generic-serialization-converters-challenge-1` (`entryId` e.g. `CL-duplicate-test-fakes-challenge-1`; `type` = `reclassification` if the dev relabels the area's disposition `Consume → Keep`, else `challenge`/`upheld` if it keeps the label but records the consume target as empty/satisfied-in-2.4; `areaId` = `duplicate-test-fakes`; `date`; `raisedBy` = "Story 2.7 (FR-9) dev agent"; `rationale`; `resolution`; `resolutionRationale`; include `from`/`to` only if the literal disposition string changes). **Do not mutate any area's frozen `approxLoc` (51 / 1704).** Record which path (reclassification vs challenge/upheld) was taken and why.
- [x] **Task 5 — Run the standing conformance gate and generate the Dev Agent Record last** (AC: 4, 5)
  - [x] Build `Hexalith.Conversations.slnx` **Release** (0 warnings — warnings-as-errors). Run the full conformance suite + per-project test projects (`dotnet test tests/Hexalith.Conversations.Conformance.Tests/`, `…Tests/`, `…Server.Tests/`, etc. — **not solution-wide**). Confirm green; conformance project **monotonic vs 356** (the 2.6 close; the new `story27` validation fact holds-or-grows it — **no test is retired** by this story). Public-contract-shape baseline JSON **byte-unchanged** (diff empty).
  - [x] **T2 / projectReference disposition:** the `Conformance.Tests → Server` project reference is removed only by the **last** owning story of {2.2, 2.5, 3.2, 3.3}. **2.7 is not in that set → leave the reference untouched.**
  - [x] **Generate the Dev Agent Record test counts / File List from the final `dotnet test` run as the LAST step** (Epic 1 retro P1/P2 + the recurring 2.2/2.3/2.4/2.5/2.6 count-drift hazard — generate it last so the record matches the working tree at first review).

## Dev Notes

### The central scoping reality — why FR-9 has little-to-nothing left to "remove-and-replace" in Epic 2 (resolve & record)

The epics frames FR-9 as *remove-and-replace, test-only*: replace in-module duplicates of `DomainResultAssertions`, `FakeEventStoreGatewayClient`, and `InMemoryStateManager` with the shared EventStore.Testing equivalents. **Verified against the current tree (`582526e`), none of those duplicates exist:**

- **No `DomainResultAssertions` duplicate** — there is no `static class *Assertions`, no `this DomainResult` extension method, no `DomainResultAssertions` type anywhere under `tests/` or `src/`. Aggregate tests assert `DomainResult` **directly** (`result.IsSuccess.ShouldBeTrue()`, `result.Events.Single().ShouldBeOfType<TEvent>()`, and rejection-field assertions on `ConversationRejectedDomainEvent`).
- **No `FakeEventStoreGatewayClient` duplicate** — no test class implements `IEventStoreGatewayClient`; Conversations tests exercise aggregates, handlers, projections, and read stores, not the gateway transport.
- **No `InMemoryStateManager` duplicate** — no test class implements `IActorStateManager`; Conversations tests do not test Dapr actor state management directly.

The inventory's `duplicate-test-fakes` area (Consume, 51 LOC) attributes a **single** file — `RepositoryTestContext.cs` — as the duplicate. But that file is a **git-repository-root path locator** (`Locate()` walks up to the folder containing `Directory.Packages.props` + the `.slnx`), exposing `SolutionPath`/`SourceDirectory`/`TestDirectory`. **EventStore.Testing has no such type** — its `InMemory*` family (`InMemoryStateManager`, `InMemoryReadModelStore`, `InMemoryCommandStatusStore`, `InMemoryCommandArchiveStore`) are *data-store* fakes. The Story 1.4 inventory conflated *"repository"* (the git repo) with *"repository"* (a data-repository fake). So `RepositoryTestContext` has **no shared equivalent to consume** and is correctly **Keep** (domain/infra scaffolding) — a misclassification to correct via the Story 1.5 escape hatch.

Crucially, the **genuine** EventStore.Testing fake-consume FR-9 calls for **already landed in Story 2.4**: `Hexalith.Conversations.Server.Tests` references `Hexalith.EventStore.Testing` and uses the canonical `InMemoryReadModelStore` for `ConversationProjectionReadModelPersistenceTest` (no-lost-update / idempotent-merge) and `ConversationProjectionReadStoreFailClosedTest` (fail-closed read boundary). That is the real "duplicate in-module fake removed in favor of the shared equivalent" outcome — it happened where a genuine fit existed, one story earlier.

So 2.7's honest job is the **decision-spine work** Story 1.5 / FR-2 exists for: verify there is nothing left to remove, correct the `duplicate-test-fakes` misclassification, confirm the 2.4 consume is preserved, adopt a shared assertion only where it does not weaken the oracle, keep every domain fixture, and **record the correction non-silently**. This is the same epics-label-vs-reality correction Story 2.4 (`remove-and-replace`→`greenfield-adopt`), 2.5 (`Promote`→`Consume`), and 2.6 (Consume target re-scoped to FR-14/3.6) made — and like 2.6 it **corrects an accepted area**, so it also takes an inventory `changeLog` entry.

### Why this story is not a no-op

It produces concrete, reviewable artifacts without weakening the oracle: (1) a **verified-gap finding** that FR-9's three named duplicate targets do not exist in-module; (2) a **corrected misclassification** of `duplicate-test-fakes` (`RepositoryTestContext` is Keep, not an EventStore.Testing duplicate) recorded via the Story 1.5 escape hatch + inventory changeLog; (3) a **confirmation** that the real fake-consume (`InMemoryReadModelStore`) already landed in 2.4 and is preserved; (4) optionally, a small number of **strictly-non-weakening assertion adoptions** (or the recorded decision that none qualify). The alternative — blanket-swapping aggregate assertions to `DomainResultAssertions.ShouldBeRejection` — would **drop** the rejection-field checks and **weaken the oracle**, violating AC-4. **Do not do that.**

### The assertion-strength tripwire (AC-2 / AC-4) — keep, don't weaken

`DomainResultAssertions` (shared) exposes `ShouldBeSuccess(result, expectedCount)`, `ShouldBeRejection(result)`, `ShouldBeNoOp(result)`, `ShouldContainEvent<TEvent>(result)`. These are coarse outcome checks. The Conversations aggregate tests assert **more**:

- Rejection paths: `result.Events.Single().ShouldBeOfType<ConversationRejectedDomainEvent>()` **plus field assertions** on the rejection (reason/code/message). `ShouldBeRejection` asserts only "is a rejection" → swapping **loses** the field checks. **Keep the direct assertions.**
- Success paths: `result.IsSuccess.ShouldBeTrue()` + `result.Events.Single().ShouldBeOfType<TEvent>()` (+ often payload-field assertions). Adopt `ShouldBeSuccess`/`ShouldContainEvent<T>` **only** where the test asserts exactly that and nothing more; keep direct assertions where payload fields / counts / ordering are checked.

Rule: a swap is allowed **iff** the shared helper asserts a superset (or exact equal) of what the direct code asserts. When in doubt, **keep the direct assertion and record the decision** — the story retires/weakens nothing.

### Kept / untouched (do NOT modify)

| Area | Files | Why |
|---|---|---|
| Domain conformance fixtures (Keep, 1704 LOC) | the nine `src/Hexalith.Conversations.Testing/Fixtures/*ConformanceFixtures.cs` + `BuyerAcceptanceDemoFixtures.cs` + `ConversationConformanceCoreFixtures.cs` + `Factories/ConversationTestIds.cs` + `TestingAssemblyMarker.cs` | Domain conformance specifications & test data — Keep by design (AC-3); not EventStore.Testing duplicates. |
| Repo-root locator (misclassified; Keep) | `src/Hexalith.Conversations.Testing/Fixtures/RepositoryTestContext.cs` + `tests/…IntegrationTests/Testing/RepositoryTestContextTest.cs` | Git-repo-root path locator; **no EventStore.Testing equivalent** — keep in place; reclassify Consume→Keep in the inventory changeLog. |
| Conversations-owned domain test doubles | `FakeProjectionReadStore : IConversationProjectionReadStore`, `FakeTenantAccessService`, `FakeParticipantDirectory`, `FakeMeterFactory`, `InMemoryProjectionRepository`, etc. | Implement **Conversations-owned** interfaces — not EventStore.Testing duplicates; Keep. |
| Already-consumed shared fake (preserve) | `InMemoryReadModelStore` usage in `tests/…Server.Tests/Projections/ConversationProjectionReadModel*Test.cs` (from Story 2.4) | The genuine FR-9 consume — already shared; do not revert or re-wrap. |

### Scope Boundaries — what this story does and does NOT do

**DOES (FR-9, Consume — Epic 2, test-only, no submodule edit):**
- Verify and record that no in-module duplicate of the three named EventStore.Testing types exists to remove.
- Correct the `duplicate-test-fakes` misclassification (`RepositoryTestContext` = Keep) via the Story 1.5 escape hatch + inventory changeLog.
- Confirm the genuine `InMemoryReadModelStore` consume (Story 2.4) is preserved.
- Adopt a shared EventStore.Testing assertion **only** where strictly non-weakening; else record the negative finding.
- Record `story27StructuralDispositions` + an inventory `changeLog` entry; keep all nine domain fixtures.

**DOES NOT (actively avoid scope creep):**
- **Do NOT** delete or modify `RepositoryTestContext.cs`, any `Fixtures/*`, `Factories/ConversationTestIds`, or any domain `Fake*` double — none is an EventStore.Testing duplicate (AC-3).
- **Do NOT** blanket-swap aggregate assertions to `DomainResultAssertions` — it would drop rejection-field/payload checks and **weaken** the oracle (AC-4). Swap only on strict-superset matches.
- **Do NOT** touch any `src/` production code (this is test-only; the public contract-shape diff must stay empty).
- **Do NOT** consume "shared ServiceDefaults" here — the epics story-*statement* mentions it, but ServiceDefaults adoption into Conversations' empty slot is **Story 3.4** (greenfield-adopt, Epic 3); the AC body scopes 2.7 to the EventStore.Testing fakes/assertions only. Record this boundary.
- **Do NOT** change query/cursor (2.3), read-model store (2.4), projection (2.5), or serialization (2.6) internals.
- **Do NOT** remove the `Conformance.Tests → Server` project reference (3.3 owns that — Task 5 T2).
- **Do NOT** mutate any inventory area's frozen `approxLoc` (51 / 1704 stay).

### Standing conformance gate (applies to every Epic 2–4 story)

Suite 100% green on the branch; public contract-shape diff vs the Story 1.1 snapshot empty or explicitly approved & recorded; the local copy deleted **where one exists** (here: nothing is deleted — `RepositoryTestContext` is Keep, the named duplicates don't exist, and the real consume already landed in 2.4 — recorded as the disposition); no test deleted/weakened without a recorded FR-20 ledger justification (here: no test is retired or weakened). Conformance project **monotonic vs 356** (Story 2.6 close). [Source: epics.md#Epic-2 standing-conformance-gate; 2.6 close = 356]

### Carry-forward technical-debt awareness (do not let it flake the gate)

- **Submodule working-tree drift (CRITICAL — broke the 2.2 Release build):** verify all root-level gitlinks at recorded commits before building (list in Task 1). Root-level, non-recursive (CLAUDE.md). Never `git submodule update --init --recursive`. `git submodule status` shows them deinitialized (`-` prefix) at clean `582526e` — initialize only root-level ones as needed to build. [Source: 2.2 §1 / 2.3 / 2.4 / 2.5 / 2.6 Debug Log]
- **Generate the Dev Agent Record (counts + File List) LAST** from the final `dotnet test` run — the count drifted in every Epic-1 story, 2.2, 2.3 (530→535), 2.4 (545→548), 2.5 (556→561), and **2.6 (Contracts.Tests 587→603, caught in review)**. [Source: epic-1-retro P1/P2; 2.3/2.4/2.5/2.6 MEDIUM findings]
- **Conformance/Contracts/Server tests run per-project**, not solution-wide. Use `Hexalith.Conversations.slnx` for restore/build only. [Source: 2.2 Project Structure Notes]
- **T1 parallelism race (closed by 2.1):** any Conformance test that reads/writes `docs/release-evidence/*` must stay inside the existing `ReleaseEvidenceArtifactCollection` `[Collection]`. [Source: epic-1-retro §7 T1]
- **T2 / projectReference disposition:** the `Conformance.Tests → Server` reference is removed only by the **last** owning story of {2.2, 2.5, 3.2, 3.3}; **2.7 is not in that set → leave it untouched.** [Source: 2.3/2.4/2.5/2.6 Dev Notes; 1.3 AC3]
- **Admin.Web Playwright E2E lane** needs Chromium — environmental (2 failures), unrelated; do not chase it. [Source: 2.1–2.6 Completion Notes]
- **Append-only ledger / changeLog:** never rewrite accepted `storyNNStructuralDispositions` rows or accepted inventory rows; reclassifications go through `classification-change-procedure-v1`'s append-only `changeLog`. [Source: 1.5; 2.2 CL-shared-host-api-challenge-1; 2.6 CL-generic-serialization-converters-challenge-1]

### Project Structure Notes

- Module follows the Hexalith shape: `Contracts`, `Client`, `Server`, `Admin.Web`, `AppHost`, `ServiceDefaults`, `Testing`, with `tests/Hexalith.Conversations.*.Tests` mirrors. The shared in-module test project is `src/Hexalith.Conversations.Testing` (a packable/referenced test-support assembly — `Fixtures/*` conformance specs + `Factories/ConversationTestIds` + `RepositoryTestContext`). The seven test projects: `Hexalith.Conversations.Tests` (domain aggregates), `…Server.Tests`, `…Conformance.Tests`, `…Contracts.Tests`, `…IntegrationTests`, `…Admin.Web.Tests`, `…Client.Tests`. Only `…Server.Tests` currently references `Hexalith.EventStore.Testing` (conditional local/external). Evidence artifacts under `docs/release-evidence/` are written by generation tests, never hand-edited.
- Inventory: `duplicate-test-fakes` (`Testing/Fixtures/RepositoryTestContext.cs`, **Consume**, **FR-9**, **51 LOC** frozen) is this story's area; `domain-conformance-fixtures` (the nine fixtures + Factories + assembly marker, **Keep**, **1704 LOC**) is the paired Keep area. Together = addendum area 11 (Testing, 1755 = 51 + 1704). Do not mutate either `approxLoc`. [Source: `docs/release-evidence/consume-promote-keep-inventory-v1.json`]

### References

- [Source: _bmad-output/initiative-conversations/prd-Conversations-2026-06-02/epics.md#Story-2.7] — story statement + ACs (duplicate `DomainResultAssertions`/`FakeEventStoreGatewayClient`/`InMemoryStateManager` removed in favor of shared equivalents; domain conformance fixtures unchanged; test-only; oracle 100% green & assertion strength not reduced vs the 1.1 baseline) + standing gate. Note the story-*statement*'s "shared ServiceDefaults" is Story 3.4 territory (greenfield-adopt), not in the 2.7 AC body.
- [Source: _bmad-output/initiative-conversations/prd-Conversations-2026-06-02/epics.md#FR-9] — test scaffolding: consume EventStore.Testing assertions/fakes + shared ServiceDefaults; keep domain conformance scenarios.
- [Source: _bmad-output/initiative-conversations/prd-Conversations-2026-06-02/addendum.md#B] — EventStore.Testing surface to consume: `DomainResultAssertions`, envelope/sequence/isolation assertions, `FakeEventStoreGatewayClient`, `InMemoryStateManager`, terminatable compliance (FR-9).
- [Source: src/Hexalith.Conversations.Testing/Fixtures/RepositoryTestContext.cs] — the inventory's single `duplicate-test-fakes` file: a **git-repo-root path locator** (`Locate()`, `SolutionPath`/`SourceDirectory`/`TestDirectory`), **not** an EventStore.Testing duplicate → Keep.
- [Source: tests/Hexalith.Conversations.IntegrationTests/Testing/RepositoryTestContextTest.cs] — the 1 consumer of `RepositoryTestContext` (`LocateShouldFindRepositoryRoot`); stays.
- [Source: tests/Hexalith.Conversations.Server.Tests/Hexalith.Conversations.Server.Tests.csproj] — already references `Hexalith.EventStore.Testing` (conditional local `..\..\Hexalith.EventStore\src\Hexalith.EventStore.Testing\…` + `HexalithEventStoreRoot` external).
- [Source: tests/Hexalith.Conversations.Server.Tests/Projections/ConversationProjectionReadModelPersistenceTest.cs, ConversationProjectionReadStoreFailClosedTest.cs] — the genuine FR-9 consume already landed in Story 2.4: `using Hexalith.EventStore.Testing.Fakes;` + `InMemoryReadModelStore`. Preserve.
- [Source: tests/Hexalith.Conversations.Tests/Aggregates/ConversationAggregateRedactionTest.cs] — the aggregate `DomainResult` assertion style (rejection-field assertions on `ConversationRejectedDomainEvent` are stronger than `DomainResultAssertions.ShouldBeRejection`) — the AC-4 no-weakening tripwire.
- [Source: Hexalith.EventStore/src/Hexalith.EventStore.Testing/Assertions/DomainResultAssertions.cs] — shared helpers: `ShouldBeSuccess(result,count)`, `ShouldBeRejection(result)`, `ShouldBeNoOp(result)`, `ShouldContainEvent<TEvent>(result)`. Adopt only on strict-superset matches.
- [Source: Hexalith.EventStore/src/Hexalith.EventStore.Testing/Fakes/{InMemoryStateManager,FakeEventStoreGatewayClient,InMemoryReadModelStore}.cs] — the three shared types named by FR-9; `InMemoryStateManager : IActorStateManager`, `FakeEventStoreGatewayClient : IEventStoreGatewayClient` — confirm no in-module re-implementations exist.
- [Source: docs/release-evidence/consume-promote-keep-inventory-v1.json] — `duplicate-test-fakes` (Consume, FR-9, 51) + `domain-conformance-fixtures` (Keep, 1704); `targetCapability`/`notes` (the "RepositoryTestContext.cs … single duplicate-fake file" line); `changeLog` (format of `CL-shared-host-api-challenge-1` / `CL-generic-serialization-converters-challenge-1`); `versioningConvention` (append-only).
- [Source: docs/release-evidence/at-risk-test-register-v1.{json,md}] — FR-20 ledger; `storyNNStructuralDispositions` idiom + `EveryStoryNNStructuralDispositionShouldBeAnchoredAndGreen` validation-fact idiom; regenerate via the generation test, never hand-edit.
- [Source: docs/release-evidence/classification-change-procedure-v1.{md,json}] — Story 1.5 escape hatch; append-only `changeLog`; `changeLogEntrySchema`; reclassification vs challenge/upheld distinction.
- [Source: docs/release-evidence/public-contract-shape-baseline-v1.json] — 196-type baseline; this test-only story must keep the diff empty.
- [Source: _bmad-output/initiative-conversations/tickets/epic-consume-existing-technical-module-surface/tickets/story-adopt-shared-serialization-helpers-for-generic-converters-plan.md] — prior story; gate at 356; the verify-record-correct pattern + inventory `changeLog` step (`CL-generic-serialization-converters-challenge-1`); count-drift hazard (587→603); the "swap to EventStore.Testing fakes is 2.7" hand-off.
- [Source: _bmad-output/initiative-conversations/tickets/epic-consume-existing-technical-module-surface/tickets/story-persist-read-models-via-the-shared-store-write-policy-plan.md] — where the genuine `InMemoryReadModelStore` EventStore.Testing consume + the Server.Tests → EventStore.Testing reference landed.

## Developer Context

### Technical Requirements (dev agent guardrails)

- .NET 10 (`net10.0`), SDK pinned `10.0.300` (`global.json`). Nullable enabled, implicit usings, **warnings-as-errors** — do not suppress. File-scoped namespaces, Allman braces, `_camelCase` private fields, `Async` suffix, CRLF, `.ConfigureAwait(false)` on awaits in library code (test methods are exempt from CA2007 only where the analyzer is configured so — match the surrounding test file). ITANEO copyright header on every created/edited source file.
- Central Package Management (`Directory.Packages.props`) — never put package versions in `.csproj`; never introduce a new package or version. Any EventStore.Testing adoption rides an existing/new **ProjectReference** (mirror the Server.Tests conditional pattern), not a package version.
- Keep the change **test-only** and scoped to Conversations test artifacts + the ledger/inventory updates this story mandates. **Do not edit** any `src/` production code, and **do not edit** EventStore/Tenants/Parties/FrontComposer/Commons sources (Epic 2 is Consume-only).

### Architecture Compliance

- "Follow sibling module layout: `tests/Hexalith.Conversations.*.Tests` beside `src/Hexalith.Conversations.*`." — adopt the shared `Hexalith.EventStore.Testing` helpers via ProjectReference per the established Server.Tests pattern.
- "Prefer Hexalith testing helpers where available: `Hexalith.EventStore.Testing`, `Hexalith.Tenants.Testing`, and local in-memory fakes." — exactly this story's intent, but only where a genuine duplicate exists (none of the three named ones do; the real one already landed in 2.4).
- "Keep conformance-style tests explicit and named; tenant isolation, audit pairing, idempotency, and redaction replay are release-gate concerns." — the nine domain fixtures stay (AC-3); do not fold them into shared helpers.
- "Open questions in the PRD must not be silently assumed closed by implementation" / FR-2 "no area left … silently" — the FR-9 correction is recorded non-silently in the ledger **and** the inventory changeLog.
- "Never initialize nested submodules / no `--init --recursive`." — root-level only; verify gitlinks first.

### Library / Framework Requirements

- **`Hexalith.EventStore.Testing`** — the shared assertions/fakes (`Assertions.DomainResultAssertions`, `Fakes.InMemoryReadModelStore`/`InMemoryStateManager`/`FakeEventStoreGatewayClient`, envelope/sequence/isolation assertions, terminatable compliance). Referenced today only by `…Server.Tests` (conditional local/external). Net10.0, root namespace `Hexalith.EventStore.Testing`.
- **xUnit v3 `3.2.2`, Shouldly `4.3.0`, NSubstitute `5.3.0`** — the test stack; assertions via Shouldly (`ShouldBe`/`ShouldBeOfType`/`ShouldBeTrue`), never raw `Assert.*`.
- Versions via CPM; submodule gitlinks: EventStore `ad2c957`, Commons `30620b9` (and the rest in Task 1). No new package version.

### File Structure Requirements

- Test scaffolding under scope: `src/Hexalith.Conversations.Testing/Fixtures/RepositoryTestContext.cs` (read-only this story — Keep). Test projects under `tests/Hexalith.Conversations.*.Tests/`. Ledger/inventory edits: `tests/Hexalith.Conversations.Conformance.Tests/AtRiskTestRegisterGenerationTest.cs` (regenerates `docs/release-evidence/at-risk-test-register-v1.{json,md}`) and `docs/release-evidence/consume-promote-keep-inventory-v1.json` (append-only `changeLog`). Evidence artifacts written by generation tests; never hand-edit a generated JSON. Any assertion-swap edits touch only the specific test file(s) (and that test project's csproj if it must add the EventStore.Testing ProjectReference).

### Testing Requirements

- xUnit v3 + Shouldly + NSubstitute, run **per-project** (`dotnet test tests/Hexalith.Conversations.<Project>.Tests/`), never solution-wide.
- **Prove behavior, not mirrors / never weaken:** the central test-only invariant — **no test deleted, no assertion weakened** vs the Story 1.1 baseline. Adopt a shared assertion only where it is a strict superset of the existing check; keep the direct assertion otherwise. **No new fake** is introduced (the genuine fake-consume already landed in 2.4).
- Conformance project must stay **green and monotonic vs 356**; the new `EveryStory27StructuralDispositionShouldBeAnchoredAndGreen` fact holds-or-grows it. Public contract-shape diff empty (no `src/` change).

### Previous-Story Intelligence (2.1–2.6 carry-forward)

- **2.1 (host):** two-line shared host; assembly scan; evidence-generation-test idiom; closed the T1 race.
- **2.2 (aggregate base):** deletion-dominant; closed at 352; `storyNNStructuralDispositions` ledger idiom + the first inventory `changeLog` entry (`CL-shared-host-api-challenge-1`, the format to mirror); **CRITICAL submodule drift** broke the Release build; count-drift hazard.
- **2.3 (query/cursor):** closed at 353; `IDomainQueryHandler` adapters via the Server-asm scan.
- **2.4 (read-model store):** closed at 354; **epics-label-vs-reality correction** (`remove-and-replace`→`greenfield-adopt`); **added the `Server.Tests → Hexalith.EventStore.Testing` reference + the `InMemoryReadModelStore` consume** — the genuine FR-9 fake-consume that 2.7 confirms is already in place.
- **2.5 (projection seam):** closed at 355; **`Promote`→`Consume` correction** as `story25StructuralDispositions`; no inventory relabel.
- **2.6 (serialization):** closed at **356**; **verify-record-defer**, no `src/` change; re-scoped an accepted Consume area → **took an inventory `changeLog` entry** (`CL-generic-serialization-converters-challenge-1`, challenge/upheld). Count-drift recurred (Contracts.Tests 587→603, caught in review). **2.7's shape is the same verify-record-correct** — and like 2.6 it takes a changeLog entry.
- **L1 / A1 — coverage ≠ live-path exercise; never weaken an oracle to "consume" a helper.** A blanket `DomainResultAssertions` swap that drops rejection-field checks is a weakening — forbidden.
- **A2 / A3 — ledger entry for any structural disposition; reclassifications go through `classification-change-procedure-v1` append-only changeLog. Append-only — never rewrite accepted rows.**

### Git Intelligence (recent work patterns)

Recent commits: `feat(story-2.6): Adopt shared serialization helpers for generic converters`, `feat(story-2.5): Implement projections against the SDK projection seam`, `feat(story-2.4): Persist read-models via the shared store write-policy`, `feat(story-2.3): …`, `feat(story-2.2): …`. Reuse: the **verify-record-correct-via-Story-1.5-escape-hatch** pattern (2.4/2.5/2.6) + the inventory `changeLog` step (2.6 precedent `CL-generic-serialization-converters-challenge-1`); the evidence-generation-test idiom for `docs/release-evidence/*` (regenerate, never hand-edit); the `storyNNStructuralDispositions` ledger section + `EveryStoryNN…` validation fact; the Server.Tests conditional EventStore.Testing ProjectReference pattern (2.4). Conventional Commits scope `feat(story-2.7): …` if any assertion swap lands, else `test(story-2.7): …` / `docs(story-2.7): …` for a pure verify-record-correct with no test-logic change. This is the **seventh and final** Epic-2 consume story, closing the consume sweep before Epic 3 (the promote→adopt pipeline, incl. ServiceDefaults at 3.4 and the FR-14/3.6 serialization build 2.6 opened the dependency for).

### Project Context Reference

`_bmad-output/project-context.md` is binding. Most-relevant rules for this story:
- "Prefer Hexalith testing helpers where available (`Hexalith.EventStore.Testing`, …) and local in-memory fakes; reuse Parties/Tenants authorization test patterns instead of inventing new authorization fakes." — consume the shared helper where a genuine duplicate exists; keep domain-owned doubles.
- "Keep conformance-style tests explicit and named; tenant isolation, audit pairing, idempotency, and redaction replay are release-gate concerns." — the nine domain fixtures stay (AC-3).
- "Do not mock inside aggregate logic; aggregate tests should be pure command/state/event tests." — preserve the direct `DomainResult` assertions; do not weaken them.
- "PRD/planning artifacts … are binding context until superseded; open questions must not be silently assumed closed." — the FR-9 correction is recorded non-silently (ledger + changeLog).
- "Never initialize nested submodules / no `--init --recursive`." — root-level only; verify gitlinks first.

## Open Questions / Notes for the Dev Agent

1. **The central call (resolve & record).** FR-9's three named duplicate targets (`DomainResultAssertions`, `FakeEventStoreGatewayClient`, `InMemoryStateManager`) have **no** in-module re-implementations. Confirm with the Task 1 greps and record. There is nothing to "remove and replace" for those three.
2. **`duplicate-test-fakes` is a misclassification.** Its single file `RepositoryTestContext.cs` is a git-repo-root locator with **no** EventStore.Testing equivalent → **Keep**. Reclassify via the inventory `changeLog` (Consume→Keep, or challenge/upheld). Do **not** delete the file. Do not mutate frozen `approxLoc` (51 / 1704).
3. **The genuine consume already landed in 2.4.** `Server.Tests` already uses `InMemoryReadModelStore` from EventStore.Testing. Confirm it is preserved; do not revert or re-wrap.
4. **Assertion swaps — strict superset only.** Adopt `DomainResultAssertions.ShouldBeSuccess`/`ShouldContainEvent<T>` only where it asserts a superset of the existing direct check. **Never** swap rejection-field assertions to `ShouldBeRejection` (drops field checks → weakening → forbidden, AC-4). A net of **zero swaps** is an acceptable, honest outcome.
5. **ServiceDefaults boundary.** The epics story-*statement* mentions "shared ServiceDefaults", but ServiceDefaults adoption is **Story 3.4** (greenfield-adopt, Epic 3). 2.7 is EventStore.Testing fakes/assertions only — record the boundary; do not touch ServiceDefaults.
6. **Recording (the 2.6-shaped step).** `story27StructuralDispositions` in the FR-20 ledger (regenerate JSON via the test) **+** an append-only inventory `changeLog` entry per `classification-change-procedure-v1` (mirror `CL-generic-serialization-converters-challenge-1`). Append-only; never rewrite accepted rows.

## Dev Agent Record

### Agent Model Used

claude-opus-4-8[1m] (Claude Opus 4.8, 1M context)

### Debug Log References

- Task 1 read-only verification greps (all empty → zero in-module duplicates of the three named types):
  - `grep -rnE ":\s*IActorStateManager|class \w*StateManager" tests src --include=*.cs` → empty (no `InMemoryStateManager` dup).
  - `grep -rnE ":\s*IEventStoreGatewayClient|class \w*GatewayClient" tests --include=*.cs` → empty (no `FakeEventStoreGatewayClient` dup).
  - `grep -rnE "static class \w*Assert|this DomainResult|DomainResultAssertions" tests src --include=*.cs` → empty (no in-module `DomainResultAssertions`).
- `RepositoryTestContext.cs` confirmed a git-repo-root path locator (`RootDirectory`/`SolutionPath`/`SourceDirectory`/`TestDirectory`/`Locate()`); only consumer is `tests/Hexalith.Conversations.IntegrationTests/Testing/RepositoryTestContextTest.cs` (both kept).
- 2.4 consume preserved: `Server.Tests.csproj` references `Hexalith.EventStore.Testing` (conditional local/external); `using Hexalith.EventStore.Testing.Fakes;` + `InMemoryReadModelStore` only in `ConversationProjectionReadModelPersistenceTest.cs` + `ConversationProjectionReadStoreFailClosedTest.cs`.
- Submodule gitlinks verified at recorded commits at clean `582526e` (EventStore `ad2c957`, Commons `30620b9`, FrontComposer `451830b`, Parties `485616f`, Tenants `5b4424e`, Folders `26ef107`, Projects `b941ba4`, Memories `089c5fd`, AI.Tools `45a8780`, Builds `a749c08`); working trees populated — no `--init --recursive` used.
- `dotnet build Hexalith.Conversations.slnx -c Release` → **0 Warning(s), 0 Error(s)** (warnings-as-errors).
- Ledger regenerated via `AtRiskTestRegisterGenerationTest` (JSON never hand-edited); register content-safety scan green (zero forbidden fragments — `EventStore`/`repository`/etc. carefully avoided in the register text).

### Completion Notes List

This is the **seventh and final Epic-2 consume story (FR-9)**, executed as **verify-record-correct** (mirroring 2.4/2.5/2.6). Test-only — **no `src/` production change**, public-contract-shape baseline byte-unchanged (empty diff), conformance oracle un-weakened.

- **AC-1 — verified-gap finding + misclassification corrected.** All three Task-1 greps empty ⇒ zero in-module duplicates of `DomainResultAssertions`, `FakeEventStoreGatewayClient`, `InMemoryStateManager`. `RepositoryTestContext.cs` confirmed a git-repo-root path locator with **no** `EventStore.Testing` equivalent (EventStore.Testing's `InMemory*` are data-store fakes) → genuinely **Keep**; Story 1.4 conflated git-repo vs data-repository. Recorded non-silently as `story27StructuralDispositions` + inventory `changeLog` `CL-duplicate-test-fakes-challenge-1`.
- **AC-2 — genuine consume preserved + net-zero swaps (negative finding).** The real FR-9 fake-consume (`InMemoryReadModelStore` in `Server.Tests`) landed in Story 2.4 and is preserved. The shared `DomainResultAssertions` were evaluated against the aggregate tests and **no swap qualifies as equal-or-stronger**: `ShouldContainEvent<T>` uses `e is TEvent` (assignable) — strictly weaker than the in-module `result.Events.Single().ShouldBeOfType<TEvent>()` (exact-type-and-exactly-one) — and success tests capture the typed event for field assertions; `ShouldBeRejection` would drop the `ConversationRejectedDomainEvent` field assertions. **Net zero swaps; no test logic changed.** ✅ Resolved AC-2 by recorded decision (no weakening — AC-4).
- **AC-3 — domain fixtures untouched.** Zero change under `src/Hexalith.Conversations.Testing/` (nine `Fixtures/*` + `Factories/ConversationTestIds` + `RepositoryTestContext.cs` + assembly marker). Conversations-owned `Fake*` doubles kept.
- **AC-4 — oracle 100% green & un-weakened.** No test deleted/weakened vs the Story 1.1 baseline. Conformance **360** (monotonic vs the 2.6 close of **356**; **+4** = the new `EveryStory27StructuralDispositionShouldBeAnchoredAndGreen` ledger fact **+** the QA gap-coverage guard `NoInModuleSharedFakeDuplicateConformanceTest` (3 facts) that codifies the AC-1 greps into durable, declaration-anchored source scans). Public contract-shape diff empty.
- **AC-5 — disposition logged; gate holds.** `story27StructuralDispositions` (3 rows) regenerated into `at-risk-test-register-v1.{json,md}` via the generation test; inventory `changeLog` entry `CL-duplicate-test-fakes-challenge-1` appended (challenge/upheld — label stays Consume; a real `Consume→Keep` relabel would drop `plumbingBaselineLoc` by 51 and break the Σ(Consume)+Σ(Promote) reconciliation). No frozen `approxLoc` mutated (51/1704). `Conformance.Tests → Server` reference left untouched (3.3 owns its removal). Append-only — no accepted row rewritten.

**Test results (per-project, Release `--no-build`, final run):**
- `Hexalith.Conversations.Conformance.Tests`: **360 passed**, 0 failed, 0 skipped (357 dev-step baseline **+3** QA gap-coverage guard facts → monotonic; gate floor 356 holds).
- `Hexalith.Conversations.Tests`: **185 passed**, 0 failed, 0 skipped (aggregate `DomainResult` assertions un-weakened).
- `Hexalith.Conversations.Server.Tests`: **561 passed**, 0 failed, 0 skipped (the 2.4 `InMemoryReadModelStore` consume preserved).
- `Hexalith.Conversations.IntegrationTests`: **8 passed**, 0 failed, 0 skipped (`RepositoryTestContext` consumer stays).

**Decision recorded (reclassification vs challenge/upheld):** took the **challenge/upheld** path (label stays Consume), not a reclassification, because `PlumbingBaselineShouldEqualConsumePlusPromoteLoc` + `EveryRealReclassificationEntryShouldBeAppliedToTheLiveClassification` would force live `Consume→Keep`, dropping the frozen `plumbingBaselineLoc` by 51 and breaking reconciliation + `plumbingDerivation` — forbidden by the frozen-LOC immutability rule. Mirrors `CL-shared-host-api-challenge-1` / `CL-generic-serialization-converters-challenge-1`.

**Boundary recorded:** ServiceDefaults adoption is **Story 3.4** (greenfield-adopt, Epic 3); the 2.7 AC body scopes this story to `EventStore.Testing` fakes/assertions only — ServiceDefaults untouched.

### File List

- `tests/Hexalith.Conversations.Conformance.Tests/AtRiskTestRegisterGenerationTest.cs` — added `Story27StructuralDisposition` record, `BuildStory27StructuralDispositions()` (3 rows), the `Story27StructuralDispositions` register property + wiring, and the `EveryStory27StructuralDispositionShouldBeAnchoredAndGreen` validation fact (+1 conformance test).
- `tests/Hexalith.Conversations.Conformance.Tests/NoInModuleSharedFakeDuplicateConformanceTest.cs` — **new file** (QA gap-coverage guard, **+3** conformance facts): codifies the AC-1 "zero in-module duplicates" greps as durable, declaration-anchored source scans over the module's own `src/`+`tests/` trees (`NoInModuleActorStateManagerDuplicateShouldExist`, `NoInModuleEventStoreGatewayClientDuplicateShouldExist`, `NoInModuleDomainResultAssertionsDuplicateShouldExist`). Detectors anchor to real C# declaration syntax (class base-list / `(this DomainResult` receiver) so a prose mention in the register never matches; meta-file self-exempts. No `src/` change.
- `_bmad-output/initiative-conversations/tests/test-summary.md` — QA automation summary for Story 2.7 (records the discovered gap → applied guard, and the 360 conformance count).
- `docs/release-evidence/at-risk-test-register-v1.json` — regenerated by the generation test (adds `story27StructuralDispositions`; never hand-edited).
- `docs/release-evidence/at-risk-test-register-v1.md` — companion updated (Story 2.7 owning-story bullet + Story 2.7 structural-dispositions section).
- `docs/release-evidence/consume-promote-keep-inventory-v1.json` — append-only `changeLog` entry `CL-duplicate-test-fakes-challenge-1` (challenge/upheld; no frozen `approxLoc` mutated).

## Change Log

| Date | Change |
|---|---|
| 2026-06-03 | Story 2.7 (FR-9) implemented as verify-record-correct, test-only. Verified zero in-module duplicates of the three named `EventStore.Testing` types; corrected the `duplicate-test-fakes` misclassification (`RepositoryTestContext` = Keep) via inventory `changeLog` `CL-duplicate-test-fakes-challenge-1`; confirmed the genuine `InMemoryReadModelStore` consume (Story 2.4) preserved; net **zero** assertion swaps (no oracle weakening). Added `story27StructuralDispositions` (3 rows) + `EveryStory27StructuralDispositionShouldBeAnchoredAndGreen` fact. QA gap-coverage step added `NoInModuleSharedFakeDuplicateConformanceTest` (3 facts) codifying the AC-1 greps. Conformance **360** (monotonic vs 356). No `src/` change; contract-shape diff empty. Status → review. |
| 2026-06-03 | **Senior Developer Review (AI) — auto-fix.** Adversarial review: all 5 ACs verified against the tree; build Release 0 warnings; Conformance **360** passed / domain Tests **185** passed / no `src/` change (contract-shape diff empty); inventory `changeLog` + `story27StructuralDispositions` validated by the green generation test; frozen `approxLoc` 51/1704 untouched. Fixed two MEDIUM doc-drift findings (the recurring count/File-List hazard): the Dev Agent Record stated conformance **357** but the working tree was **360** after the QA guard landed — reconciled to **360** and added the missing `NoInModuleSharedFakeDuplicateConformanceTest.cs` + `tests/test-summary.md` to the File List. No CRITICAL issues; status → done. |
