# Projection Freshness and Publication Failure Observability

This runbook defines how operators observe conversation read-model freshness, rebuild activity, and publication failures emitted by `Hexalith.Conversations.Server` through the supported platform OpenTelemetry pipeline.

## Supported Host and Exporter Pipeline

`Hexalith.Conversations.Server` uses the platform-owned OpenTelemetry runtime registered by `builder.AddEventStoreDomainService(...)` (backed by `Hexalith.EventStore.ServiceDefaults`). Do not introduce a module-local `ServiceDefaults` or a separate exporter runtime.

During host startup (`Program.cs`), `builder.Services.AddConversationProjectionTelemetry()` registers:

- `IConversationProjectionTelemetry` (`ConversationProjectionTelemetry`)
- `ConversationPublicationService`
- Meter subscription `"Hexalith.Conversations"` on the host OpenTelemetry `MeterProvider` via `ConfigureOpenTelemetryMeterProvider(...)`

### Enabling Export

Configure the standard OpenTelemetry OTLP environment variable on the `Hexalith.Conversations.Server` host:

```bash
OTEL_EXPORTER_OTLP_ENDPOINT=http://<otel-collector>:4317
```

When `OTEL_EXPORTER_OTLP_ENDPOINT` is non-empty, `Hexalith.EventStore.ServiceDefaults` attaches `UseOtlpExporter()` to both metrics and structured logs and registers `BoundedTelemetryShutdownService` so collector outages cannot block host shutdown.

## Meter and Instruments

All projection freshness, rebuild, and publication-failure metrics are emitted on the meter:

- **Meter name:** `Hexalith.Conversations`

### 1. `conversations.projection.freshness` (Monotonic Counter)

Counts every authorized, non-`Forbidden` conversation detail (`conversation-detail`) and list (`conversation-list`) read observed by the server.

| Attribute | Bounded Values |
| --- | --- |
| `freshness_class` | `current`, `stale`, `rebuilding`, `unavailable` (`partiallyrebuilt` reserved) |
| `lag_class` | `withinthreshold`, `thresholdbreached`, `criticallag`, `unavailable` |

#### Read Outcome Mapping

| Observed Trust State & Reason | `freshness_class` | `lag_class` | Rebuild Counter Emitted? |
| --- | --- | --- | --- |
| `Current` / `current` (or `Redacted` / `redacted`) | `current` | `withinthreshold` | No |
| `Stale` / `stale_threshold_exceeded` | `stale` | `thresholdbreached` | No |
| `Rebuilding` / `rebuilding` | `rebuilding` | `withinthreshold` | Yes (`rebuild_class=rebuilding`) |
| `Rebuilding` / `mixed_generation`, `gap_detected`, or `out_of_order_event` | `rebuilding` | `criticallag` | Yes (`rebuild_class=rebuilding`) |
| `Unavailable` / `unavailable` (store error or missing tenant index) | `unavailable` | `unavailable` | No |
| `Unavailable` / `metadata_contradictory`, `poison_event`, or `metadata_write_failed` | `unavailable` | `criticallag` | No |
| `Forbidden` (denied tenant, missing detail, cross-tenant poison, invalid/stale list cursor) | *Not emitted* | *Not emitted* | No |

### 2. `conversations.projection.rebuild` (Monotonic Counter)

Counts authorized reads that observed an active rebuild, mixed generation, or detected gap.

| Attribute | Bounded Values |
| --- | --- |
| `rebuild_class` | `rebuilding` |

### 3. `conversations.publication.failures` (Monotonic Counter)

Counts rejected publication mappings (`ConversationPublicationService.TryMap`), non-completed async projection dispatches and reconciliations (`ConversationAsyncProjectionHandler.ProjectAsync` via `POST /project/v2` and `ConversationAsyncProjectionHandler.ReconcileAsync` via `POST /project/v2/reconcile`), and rejected rebuild preparations (`ConversationAsyncProjectionHandler.PrepareRebuildAsync` via `POST /project/rebuild/v1`) for `conversation-read-model`.

| Attribute | Bounded Values | Source Mapping |
| --- | --- | --- |
| `failure_class` | `unsupportedschema` | `SchemaVersionUnsupported`, `UnsupportedRoute`, `UnsupportedCapability` |
| `failure_class` | `tenantviolation` | `TenantContextMismatch`, `TenantIsolationViolation`, `TenantBindingMissing` |
| `failure_class` | `replayrequired` | `IdempotencyConflict`, `DeliveryIdentityConflict` (`PrepareRebuildAsync`) |
| `failure_class` | `transientfailure` | `PartialRetry`, `HandlerFailure`, indeterminate outcomes, persistence/validation failures |
| `failure_class` | `deadlettered` | Reserved for dead-lettered publication events |

### Structured Logs

The same telemetry boundary emits content-safe `Information` records under logger category `Hexalith.Conversations.Server.Diagnostics.ConversationProjectionTelemetry`:

- `ConversationProjectionFreshness: freshness={FreshnessClass} lag={LagClass} corr={CorrelationId}`
- `ConversationProjectionRebuild: rebuild={RebuildClass} corr={CorrelationId}`
- `ConversationPublicationFailure: class={FailureClass} corr={CorrelationId}`

## Privacy and Non-Disclosure Guarantees

- **Zero identifier cardinality on metrics:** Tenant IDs, conversation IDs, actor/principal IDs, and correlation IDs are never attached as metric attributes. Only the closed-vocabulary keys `freshness_class`, `lag_class`, `rebuild_class`, and `failure_class` are permitted.
- **Zero message content in telemetry:** Conversation labels, message text, and event payloads are never written to metrics or telemetry logs.
- **Synthetic log correlation:** Read-side freshness observations and async projection failures generate a synthetic 8-character hexadecimal correlation token rather than logging caller identifiers.
- **Non-disclosing `Forbidden` reads:** Denied tenant reads, missing detail reads, cross-tenant poison rejections, and invalid list cursors emit zero freshness or rebuild metric points so telemetry cannot be used as an existence side channel.

## Distinguishing Healthy Operation from Degradation

### Prometheus / PromQL

When exported via OTLP to a Prometheus-compatible backend, OpenTelemetry monotonic counters on meter `Hexalith.Conversations` use underscore separators and a `_total` suffix (`conversations_projection_freshness_total`, `conversations_projection_rebuild_total`, `conversations_publication_failures_total`).

**Healthy operation** shows traffic on `freshness_class="current", lag_class="withinthreshold"` with zero degraded freshness, zero rebuild observations, and zero publication failures:

```promql
# Healthy read rate (reads/sec)
sum(rate(conversations_projection_freshness_total{freshness_class="current",lag_class="withinthreshold"}[5m]))
```

**Degraded-read ratio** (returns `0` when healthy — wrapping the numerator with `or vector(0)` prevents an empty vector before any degraded label series is created; `> 0` indicates active staleness, rebuild, or unavailability):

```promql
(sum(rate(conversations_projection_freshness_total{freshness_class!="current"}[5m])) or vector(0))
/
clamp_min(sum(rate(conversations_projection_freshness_total[5m])), 1e-9)
```

**Degradation breakdown by freshness and lag class** (pinpoints staleness vs. active rebuild vs. critical lag/unavailability):

```promql
sum by (freshness_class, lag_class) (
  rate(conversations_projection_freshness_total{freshness_class!="current"}[5m])
)
```

**Rebuild activity and publication failure rates**:

```promql
# Active rebuild observations
sum by (rebuild_class) (rate(conversations_projection_rebuild_total[5m]))

# Publication failures by bounded failure class
sum by (failure_class) (rate(conversations_publication_failures_total[5m]))
```

### OpenTelemetry / Aspire Dashboard Filters

In an OTLP-native viewer (such as the Aspire dashboard or Grafana OTel metrics explorer):

- Filter by **Meter**: `Hexalith.Conversations`
- **Healthy baseline**: `conversations.projection.freshness` with `freshness_class = current` and `lag_class = withinthreshold` incrementing while all other series remain flat.
- **Degradation signal**: Any increment on `conversations.projection.freshness` where `freshness_class` is `stale`, `rebuilding`, or `unavailable`; any increment on `conversations.projection.rebuild`; or any increment on `conversations.publication.failures`.

## Operator Triage Summary

| Signal | Operational Meaning | Immediate Action |
| --- | --- | --- |
| `freshness_class=stale`, `lag_class=thresholdbreached` | Read model lags beyond freshness threshold; detail reads withhold non-current payloads. | Inspect projection worker throughput and EventStore dispatch backlog. |
| `freshness_class=rebuilding`, `lag_class=withinthreshold` + `rebuild_class=rebuilding` | Planned or active projection rebuild in progress. | Monitor until `conversations.projection.rebuild` flattens and `current` reads resume. |
| `freshness_class=rebuilding`, `lag_class=criticallag` + `rebuild_class=rebuilding` | Mixed summary/detail generation or sequence gap detected. | Verify reconciliation convergence on `POST /project/v2/reconcile`; escalate if sustained. |
| `freshness_class=unavailable`, `lag_class=unavailable` | State-store failure or missing tenant index (`AD-7`). | Check read-model state store health and tenant-index lifecycle recovery runbook. |
| `freshness_class=unavailable`, `lag_class=criticallag` | Contradictory metadata, poison event, or metadata write failure. | Inspect projection consistency diagnostics and initiate full-replay rebuild for affected scope. |
| `conversations.publication.failures` (`transientfailure`) | Retryable or handler failure on async projection dispatch or persistence. | Check state-store availability and retry/reconciliation health. |
| `conversations.publication.failures` (`unsupportedschema`, `tenantviolation`, `replayrequired`) | Schema mismatch, tenant boundary violation, or conflicting dispatch identity. | Halt producer rollout or investigate schema/tenant contract drift before replay. |

## Related Documentation

- [Conversation Projection Read Models](../projection-read-models.md)
- [Conversations Platform Registration Handoff](../../module/platform-handoff.md)
