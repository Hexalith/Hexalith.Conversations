---
title: 'Publish projection freshness through the supported host'
type: feature
ticket: 5
created: '2026-12-07'
status: done
baseline_revision: 'e3fe6bb84b486b6e6a409f8ea22072c04b8fa2b9'
route: full
route_source: auto
risk: high
review: quick
review_source: pinned
lenses_ran:
  - quick
review_loop_iteration: 0
context:
  - docs/runbooks/current-change-validation.md
  - _bmad-output/initiative-conversations/architecture-conversations/architecture-conversations.md
  - docs/projection-read-models.md
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Traces:** R1

**Problem:** `Hexalith.Conversations.Server` defines projection freshness, rebuild, and publication-failure metrics on meter `Hexalith.Conversations`, but `Program.cs` never registers `AddConversationProjectionTelemetry()` or subscribes that meter in the platform OpenTelemetry exporter pipeline, leaving operators blind to projection degradation and publication failures.

**Approach:** Register projection telemetry (including `ConversationPublicationService` and OpenTelemetry meter subscription for `Hexalith.Conversations`) in production composition, wire non-`Forbidden` list reads and async projection failures into the same bounded telemetry interface, verify current/degraded reads, publication failures, and strict identifier/content omission through a host-attached OpenTelemetry collector, and publish an operator observability runbook.

## Boundaries & Constraints

**Always:**
- Preserve meter `Hexalith.Conversations` and existing counters/tags (`conversations.projection.freshness` [`freshness_class`, `lag_class`], `conversations.projection.rebuild` [`rebuild_class`], `conversations.publication.failures` [`failure_class`]).
- Subscribe `"Hexalith.Conversations"` in `Hexalith.EventStore.ServiceDefaults`'s `MeterProvider` via `ConfigureOpenTelemetryMeterProvider`; keep `AddEventStoreDomainService()` as sole telemetry runtime.
- Omit tenant, conversation, actor/principal, and correlation IDs from all metric attributes, and omit message contents from all emitted telemetry (metrics and logs).
- Skip freshness telemetry on `Forbidden` (denied, missing, or poison-rejected) reads.
- Keep `Program.cs` and `ConversationsDomainServiceHostCompositionTest` synchronized in exact statement order.

**Never:**
- Create a module `ServiceDefaults`, custom OTel exporter runtime, or new NuGet package references (`OpenTelemetry.Metrics` is already transitively available).
- Add `Dapr` or `Hexalith.EventStore.Server` references to `Server.csproj`, modify `references/*` submodules, widen public Contracts, or reach into Story `16.4` (missing/legacy tenant-index rebuild).

## I/O & Edge-Case Matrix

| ID | Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----|----------|---------------|----------------------------|----------------|
| R1 | Current read via `/query` | Authorized detail or list with `Current` projection | `conversations.projection.freshness` (`freshness_class=current`, `lag_class=withinthreshold`) | No error expected |
| R1 | Stale read via `/query` | Authorized read with `Stale` / `StaleThresholdExceeded` | `conversations.projection.freshness` (`freshness_class=stale`, `lag_class=thresholdbreached`) | Non-current payload withheld |
| R1 | Rebuilding read via `/query` | Authorized read with `Rebuilding` (`Rebuilding`, `MixedGeneration`, or `GapDetected`) | `conversations.projection.freshness` (`freshness_class=rebuilding`, `lag_class=withinthreshold` or `criticallag`) + `conversations.projection.rebuild` (`rebuild_class=rebuilding`) | Retry guidance preserved |
| R1 | Unavailable read via `/query` | Store exception, missing tenant index, or `MetadataContradictory` | `conversations.projection.freshness` (`freshness_class=unavailable`, `lag_class=unavailable` or `criticallag`) | Fail-closed `Unavailable` preserved |
| R1 | Forbidden read via `/query` | Denied tenant access, missing detail, or cross-tenant poison | Zero freshness or rebuild metric points emitted | Hidden non-disclosing response |
| R1 | Publication failure via host | Rejected `ConversationPublicationService.TryMap` or failed `ConversationAsyncProjectionHandler.ProjectAsync` via `POST /project/v2/conversation-read-model` | `conversations.publication.failures` with bounded `failure_class` (`unsupportedschema`, `tenantviolation`, `replayrequired`, `transientfailure`) | Existing failure response unchanged |
| R1 | Non-disclosure on pipeline | Sentinel tenant, conversation, actor, correlation IDs, and message content in inputs | Metric attributes contain only approved closed-vocabulary keys/values; emitted telemetry logs and metrics omit message content and tenant/conversation/actor IDs | Any forbidden match fails test |

</frozen-after-approval>

## Code Map

- `src/Hexalith.Conversations.Server/Diagnostics/ConversationTelemetryDefinitions.cs:10-56` -- pins `MeterName` and counter/tag definitions; reuse verbatim.
- `src/Hexalith.Conversations.Server/Diagnostics/ConversationProjectionTelemetry.cs:17-95` -- bounded counters and content-safe logs; reuse verbatim.
- `src/Hexalith.Conversations.Server/Diagnostics/ConversationProjectionTelemetryServiceCollectionExtensions.cs:13-26` -- extend with `TryAddSingleton` for `IConversationProjectionTelemetry` and `ConversationPublicationService`, plus `ConfigureOpenTelemetryMeterProvider`.
- `src/Hexalith.Conversations.Server/Program.cs:25-50` -- call `builder.Services.AddConversationProjectionTelemetry();` before `AddConversationQueries`.
- `src/Hexalith.Conversations.Server/Projections/ConversationProjectionReadService.cs:17-164` -- already emits freshness/rebuild on `ReadDetailAsync`; expose `internal void RecordObservedFreshness(ProjectionTrustState, ProjectionFreshnessReasonCode)`.
- `src/Hexalith.Conversations.Server/Queries/ConversationQueryHandler.cs:251-475` -- call `_projectionReadService.RecordObservedFreshness(...)` on non-`Forbidden` `ListAsync` outcomes.
- `src/Hexalith.Conversations.Server/Projections/ConversationAsyncProjectionHandler.cs:57-295` -- add optional `IConversationProjectionTelemetry? telemetry = null`; emit bounded `RecordPublicationFailure` on non-completed `ProjectAsync` outcomes.
- `src/Hexalith.Conversations.Server/Publication/ConversationPublicationService.cs:14-42` -- register in DI so host resolution wires `IConversationProjectionTelemetry`.
- `tests/Hexalith.Conversations.Server.Tests/HostComposition/ConversationsDomainServiceHostCompositionTest.cs:49-77,175-213` -- sync `ComposeHost()` and `expected[]` with `Program.cs`.
- `tests/Hexalith.Conversations.Server.Tests/Agents/ConversationPilotWriteHostTest.cs:47-115` and `Queries/ConversationDomainQueryDispatchTest.cs:125-291` -- reusable `WebApplicationFactory<Program>` and authenticated `/query` patterns.
- `references/Hexalith.EventStore/tests/Hexalith.EventStore.Server.Tests/Telemetry/PayloadProtectionTelemetryTests.cs:44-62` -- read-only `BaseExporter<Metric>` + `PeriodicExportingMetricReader` + `ForceFlush` pattern.
- `docs/projection-read-models.md` and `module/platform-handoff.md` -- cross-link new runbook.

## Tasks & Acceptance

**Execution:**
- [x] `src/Hexalith.Conversations.Server/Diagnostics/ConversationProjectionTelemetryServiceCollectionExtensions.cs` -- register `IConversationProjectionTelemetry` and `ConversationPublicationService` via `TryAddSingleton` and subscribe `ConversationTelemetryDefinitions.MeterName` via `ConfigureOpenTelemetryMeterProvider` -- wires telemetry into DI and the platform OTel pipeline.
- [x] `src/Hexalith.Conversations.Server/Program.cs` -- call `builder.Services.AddConversationProjectionTelemetry();` before `AddConversationQueries` -- enables projection telemetry in production composition.
- [x] `tests/Hexalith.Conversations.Server.Tests/HostComposition/ConversationsDomainServiceHostCompositionTest.cs` -- sync `ComposeHost()` and `expected[]`, and assert `IConversationProjectionTelemetry` and `ConversationPublicationService` resolve -- keeps host sequence guard aligned.
- [x] `src/Hexalith.Conversations.Server/Projections/ConversationProjectionReadService.cs` and `src/Hexalith.Conversations.Server/Queries/ConversationQueryHandler.cs` -- expose `RecordObservedFreshness` and call it on non-`Forbidden` `ListAsync` returns -- emits freshness/rebuild metrics for both detail and list reads.
- [x] `src/Hexalith.Conversations.Server/Projections/ConversationAsyncProjectionHandler.cs` -- accept optional `IConversationProjectionTelemetry? telemetry = null` and emit `RecordPublicationFailure` with synthetic 8-char correlation id on non-completed `ProjectAsync` outcomes -- publishes bounded failure metrics on live projection route failures.
- [x] `tests/Hexalith.Conversations.Server.Tests/Diagnostics/ConversationProjectionTelemetryHostTest.cs` (+ dedicated single-type collector `.cs` files) -- boot `WebApplicationFactory<Program>` with OTel `BaseExporter<Metric>` and `BaseExporter<LogRecord>` collectors and verify all I/O matrix scenarios and identifier/content omission -- proves end-to-end host pipeline emission and redaction.
- [x] `docs/runbooks/projection-freshness-observability.md`, `docs/projection-read-models.md`, and `module/platform-handoff.md` -- document meter `Hexalith.Conversations`, OTLP exporter pipeline (`OTEL_EXPORTER_OTLP_ENDPOINT`), expected bounded counters/classes, privacy guarantees, and PromQL/OTel healthy-vs-degraded queries; add cross-links -- delivers operator guidance.

**Acceptance Criteria:**
- R1: WHEN `Hexalith.Conversations.Server` starts in production composition, the system shall resolve `IConversationProjectionTelemetry` and `ConversationPublicationService` from DI and subscribe meter `Hexalith.Conversations` on the host `MeterProvider`.
- R1: WHEN a current read, degraded read (`Stale`, `Rebuilding`, or `Unavailable`), and publication failure execute through the host, the system shall export `conversations.projection.freshness`, `conversations.projection.rebuild` (when rebuilding), and `conversations.publication.failures` with bounded dimensions to a test collector on the host exporter pipeline.
- R1: WHEN telemetry is emitted for reads or publication failures carrying sentinel tenant, conversation, actor, correlation IDs, and message content, metric attributes shall omit all four identifiers and emitted telemetry shall omit message content.
- R1: WHEN an operator reads `docs/runbooks/projection-freshness-observability.md`, it shall specify the `Hexalith.Conversations` meter, expected classes, supported exporter pipeline, and a query distinguishing healthy operation from degradation.

## Implementation Notes

- Registered `IConversationProjectionTelemetry`, `ConversationPublicationService`, and `Hexalith.Conversations` OpenTelemetry `MeterProvider` subscription in `AddConversationProjectionTelemetry()`, called from `Program.cs` before `AddConversationQueries(...)`, and synchronized `ConversationsDomainServiceHostCompositionTest`.
- Wired non-`Forbidden` list reads and post-authorization detail reads (including authorized `AdvisoryMetadataOnly` reads, while suppressing telemetry on `NativeMembershipOnly` hidden reads, post-read tenant denials, and `AdvisoryMetadataOnly` + `NativeMembershipOnly` / unconfigured short-circuit returns) through `ConversationProjectionReadService.RecordObservedFreshness(...)`, and wired `ConversationAsyncProjectionHandler` (`ProjectAsync`, `ReconcileAsync` final outcome and non-cancellation exceptions, and `PrepareRebuildAsync` rejections, unsupported domain, and non-cancellation exceptions) into `IConversationProjectionTelemetry`.
- Note on SDK route shape: `Hexalith.EventStore.DomainService` maps the named async projection endpoint at `POST /project/v2` with `ProjectionDispatchRequest.ProjectionTypes = ["conversation-read-model"]` (and `POST /project/v2/reconcile` for reconciliation); `ConversationProjectionTelemetryHostTest` exercises those real host routes.
- Updated `FakeMeterFactory.Create` in `TelemetryTestHelpers.cs` (`options.Scope ??= this`) to isolate unit-test meters from concurrent `WebApplicationFactory<Program>` `MeterProvider` instances.
- Full verification ran cleanly in mapped package (`Release`) mode using cached `Hexalith.Builds.Module.Cli` `6.16.2` (note: `.config/dotnet-tools.json` still pins `6.15.3` while `.github/hexalith-ci.json` pins `v6.16.2`, causing `dotnet tool run hexalith-module` to return `HXW009` until that unrelated repo tool pin is reconciled): `Hexalith.Conversations.slnx` built with 0 warnings / 0 errors; all 11 maintained .NET test projects (`3,713` tests including `IntegrationTests` 60/60, `Admin.Web.Tests` 14/14, `AppHost.Tests` 25/25 + 1/1 opt-in live boundary test) and `uv run --frozen pytest` (37/37) passed with 0 failures.

## Plan Change Log

## Review Triage Log

### Pass 1 (`quick`) — verdicts: 1 high, 3 medium, 0 low, 0 false, 0 maybe-false

| # | Location | Verdict | Route | Evidence & Action |
|---|---|---|---|---|
| 1 | `src/Hexalith.Conversations.Server/Projections/ConversationAsyncProjectionHandler.cs:92-146` | `medium` | `patch` | Verified: `ReconcileAsync` invokes `ProjectAsync` instead of `ProjectCoreAsync`, emitting `conversations.publication.failures` even when terminal reconciliation succeeds and returns `Completed`. Patch `ReconcileAsync` to call `ProjectCoreAsync` and record telemetry only on its final non-completed result. |
| 2 | `src/Hexalith.Conversations.Server/Projections/ConversationAsyncProjectionHandler.cs:283-384` & `docs/runbooks/projection-freshness-observability.md:62-68` | `medium` | `patch` | Verified: `ProjectCoreAsync` never returns `DeliveryIdentityConflict` (caught `ArgumentException` maps to `HandlerFailure`), while `PrepareRebuildAsync` throws `DomainProjectionRebuildRejectedException(DeliveryIdentityConflict)` without recording telemetry; runbook attributed `DeliveryIdentityConflict` to `ProjectAsync`. Patch `PrepareRebuildAsync` to record telemetry on `DomainProjectionRebuildRejectedException` before rethrowing and align runbook wording + tests. |
| 3 | `src/Hexalith.Conversations.Server/Queries/ConversationQueryHandler.cs:93-158`, `src/Hexalith.Conversations.Server/Projections/ConversationProjectionReadService.cs:112-118` | `high` | `patch` | Verified: `ReadDetailAsync` emits `current/withinthreshold` before `GetAsync` can return `Forbidden` (on `NativeMembershipOnly` hidden or post-read tenant-access denial), violating the `Forbidden` non-emission invariant, and `AdvisoryMetadataOnly` bypasses freshness telemetry. Patch `GetAsync` via an internal non-emitting read helper on `ConversationProjectionReadService` so telemetry records only after final non-`Forbidden` detail resolution (including `AdvisoryMetadataOnly`), while preserving `Stale`/`Rebuilding`/`Unavailable` emission and existing direct `ReadDetailAsync` behavior. |
| 4 | `docs/runbooks/projection-freshness-observability.md:100-106` | `medium` | `patch` | Verified: counters emit label sets lazily, so on a healthy host `sum(rate(conversations_projection_freshness_total{freshness_class!="current"}[5m]))` is an empty vector and the ratio returns "No data" instead of `0`. Patch the PromQL query to wrap the numerator with `or vector(0)`. |

### Pass 2 (`quick`) — verdicts: 1 high, 1 medium, 0 low, 0 false, 0 maybe-false

| # | Location | Verdict | Route | Evidence & Action |
|---|---|---|---|---|
| 1 | `src/Hexalith.Conversations.Server/Queries/ConversationQueryHandler.cs:93-100` | `high` | `patch` | Verified: when `query.AdvisoryMetadataOnly` is `true` and either `query.NativeMembershipOnly` is `true` or `_advisoryMetadata` is `null`, `GetAsync` returned `Unavailable` without checking `_tenantAccessService` and still called `RecordObservedFreshness(...)`, allowing denied-tenant or conflicting-flag/delegated requests to emit `unavailable/unavailable` freshness metrics. Patch `GetAsync` to return immediately without emitting telemetry on that short-circuit branch, and add host tests for `AdvisoryMetadataOnly` conflict/denied and authorized paths. |
| 2 | `src/Hexalith.Conversations.Server/Projections/ConversationAsyncProjectionHandler.cs:92-145, 353-367` | `medium` | `patch` | Verified: non-cancellation exceptions thrown by store or validation calls inside `ReconcileCoreAsync` (lines 117-141) or `PrepareRebuildCoreAsync` (lines 379, 398-572) escaped `ReconcileAsync` / `PrepareRebuildAsync` before telemetry recorded `conversations.publication.failures`, even though `DomainProjectionDispatcher` catches them and returns `Indeterminate` (`HandlerFailure`). Patch both methods to validate arguments/cancellation before `try`, map unsupported rebuild domain to `UnsupportedRoute` (`unsupportedschema`), and record `HandlerFailure` (`transientfailure`) on non-cancellation exceptions before rethrowing; add host tests covering these exception paths. |

## Design Notes

- **Platform pipeline subscription:** Calling `services.ConfigureOpenTelemetryMeterProvider(static m => m.AddMeter(ConversationTelemetryDefinitions.MeterName))` matches `EventStoreDomainTelemetryExtensions.cs:92`, composes with `AddServiceDefaults()` (`OTEL_EXPORTER_OTLP_ENDPOINT`), and stays safe in unit tests without `AddOpenTelemetry()`.
- **Shared read-side freshness helper:** Reuse `ConversationProjectionReadService` inside `ConversationQueryHandler.ListAsync` rather than widening `ConversationQueryHandler`'s constructor.
- **Async projection failure mapping:** Map `UnsupportedRoute`/`UnsupportedCapability` -> `UnsupportedSchema`, `DeliveryIdentityConflict` -> `ReplayRequired`, and `PartialRetry`/`HandlerFailure`/indeterminate -> `TransientFailure`, always using synthetic `Guid.NewGuid().ToString("N")[..8]` for log correlation.
- **Host collector attachment:**

```csharp
builder.ConfigureServices(services =>
{
    services.ConfigureOpenTelemetryMeterProvider(m =>
        m.AddReader(new PeriodicExportingMetricReader(metricExporter, int.MaxValue, 5000)));
    services.ConfigureOpenTelemetryLoggerProvider(l =>
        l.AddProcessor(new SimpleLogRecordExportProcessor(logExporter)));
});
factory.Services.GetRequiredService<MeterProvider>().ForceFlush(5000).ShouldBeTrue();
```

## Verification

**Commands:**
- Mapped source (`Debug`) build + focused tests (`hexalith-module prepare-build --mode source`):
  - `mapped "$source_result" dotnet build tests/Hexalith.Conversations.Server.Tests/Hexalith.Conversations.Server.Tests.csproj -m:1` -- expected: exit 0, 0 warnings
  - `mapped "$source_result" dotnet tests/Hexalith.Conversations.Server.Tests/bin/Debug/net11.0/Hexalith.Conversations.Server.Tests.dll -class Hexalith.Conversations.Server.Tests.Diagnostics.ConversationProjectionTelemetryHostTest -failSkips` -- expected: all pass
  - `mapped "$source_result" dotnet tests/Hexalith.Conversations.Server.Tests/bin/Debug/net11.0/Hexalith.Conversations.Server.Tests.dll -class Hexalith.Conversations.Server.Tests.Diagnostics.ConversationProjectionTelemetryTest -failSkips` -- expected: all pass
  - `mapped "$source_result" dotnet tests/Hexalith.Conversations.Server.Tests/bin/Debug/net11.0/Hexalith.Conversations.Server.Tests.dll -class Hexalith.Conversations.Server.Tests.HostComposition.ConversationsDomainServiceHostCompositionTest -failSkips` -- expected: all pass
- Full validation (`docs/runbooks/current-change-validation.md`):
  - Build `Hexalith.Conversations.slnx` and run maintained test projects individually (plus `uv run --frozen pytest` and `python3 references/Hexalith.Builds/check.py`) -- expected: exit 0

### Closure evidence

- The accepted Conversations candidate is `edc9eeb9f04af4be4cfd5242f7901df80faaafe0`, with .NET SDK `11.0.100`, Module CLI `6.17.0`, and the released Platform revision `v2.19.6`. This supersedes the earlier tool-pin mismatch.
- On that committed candidate, `python3 references/Hexalith.Builds/check.py` exited 0 after the Release builds and 3,624 unit-test passes, including all 2,047 Server tests.
- [Hosted CI](https://github.com/Hexalith/Hexalith.Conversations/actions/runs/48059484703) passed on the same candidate, including Build and tests and Windows TestSupport.
- The [host regressions](../../../../../tests/Hexalith.Conversations.Server.Tests/Diagnostics/ConversationProjectionTelemetryHostTest.cs) cover metric suppression for denied, conflicting, or unconfirmed advisory reads, bounded reconciliation and rebuild failures, caller cancellation, and telemetry non-disclosure. The operator guidance is in the [projection freshness runbook](../../../../../docs/runbooks/projection-freshness-observability.md).
