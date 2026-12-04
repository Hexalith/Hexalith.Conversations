---
ticket: 4
status: done
type: feature
baseline_revision: "9b1f4fc6c25e48008c77ba2d42bd67f21ea39be5"
title: Preserve typed client errors and enforce read scope consistently
v6_key: 9-4-preserve-typed-client-errors-and-enforce-read-scope-consistently
created: '2026-12-01'
route: dispatch
review_loop_iteration: 0
context:
- docs/runbooks/current-change-validation.md
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** `ConversationClient` does not detect mutually ambiguous bodies (matching both a valid operation payload and a structured error), accepts malformed `ConversationError` or partial/cross-shape read and command payloads, and lacks complete forward-only transport coverage across command, detail, and list calls. On the server, four of five `ConversationReadApi` routes (`List`, `Citation`, `Temporal`, `AuditRecord`) bypass `ScopeHeadersMatch`, silently ignoring mismatched or repeated optional scope headers and querying the store.

**Approach:** Parse every `ConversationClient` HTTP body once into a `JsonElement`, validate operation-specific wire fields and `ConversationErrorResult` elements, route ambiguous or invalid bodies to safe status fallbacks, and add full forward-only and packaged-journey assertions. Enforce `ScopeHeadersMatch` inside `ConversationReadApi.TryGetTenantCaller` so every shared-resolver read route fails closed before any store or gateway call.

## Boundaries & Constraints

**Always:**
- Consume each forward-only HTTP body at most once in `ConversationClient`.
- Preserve wire HTTP status, error code/category/retryability/action/safeMessage/correlation on valid structured errors, and wire status/freshness/reason on valid detail/list DTOs (including `503 Unavailable`).
- Preserve existing bounded-detail rejection (`command_validation_failed` on non-ambiguous bounded violations like visible details on `503`) and HTTP `413` unreadable-body fallback.
- Keep authenticated claims (`tid`/`tenant_id`, `NameIdentifier`/`sub`) authoritative; optional `X-Tenant-Id` and `X-Caller-Principal-Id` headers may be absent or contain one exact matching value.

**Never:**
- Widen or alter public CLR signatures or property setters in `Contracts` or `Client` (frozen by `PublicQueryCompatibilityTests` and `PublicClientApiSnapshotTest`).
- Add `.cs` files to `src/Hexalith.Conversations.Client/` (8-file inventory pinned by `ContractPackageInventoryTest`); keep helpers private in `ConversationClient.cs`.
- Weaken, rename, delete, or skip existing assertions, or modify `ConversationRuntimeIdentityEndpoint`, `IDomainQueryHandler` adapters, or `ConversationCommandApi`.
- Disclose tenant data, conversation existence, or storage internals in fallbacks or hidden responses.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output | Error Handling |
|---|---|---|---|
| Forward-only success | `200`/`201`/`202` valid v1 command, detail, or list on non-seekable stream | `IsSuccess == true`, exact `Value` & `StatusCode` | N/A |
| Forward-only `503 Unavailable` read DTO | `503` `ConversationDetailResult.Unavailable` or `ConversationListResult.Unavailable` on non-seekable stream | `IsSuccess == true`, `StatusCode == 503`, `Unavailable`/`unavailable` | Distinct from service error |
| Forward-only structured error | Non-2xx (`400`/`403`/`409`/`503`) valid `ConversationErrorResult` (e.g., `participant_validation_unavailable`, `idempotency_key_missing`, `idempotency_outcome_unknown`) | `IsSuccess == false`, exact wire `StatusCode`, `Code`, `Category`, `IsRetryable`, `ClientAction`, `CorrelationId` | No fallback overwrite |
| Ambiguous body (both shapes) | JSON matching both valid detail/list/command AND valid non-empty `errors` (`503` or `200`) | `IsSuccess == false`, wire `StatusCode` | `503` -> `idempotency_outcome_unknown` + sanitized request correlation; `200` -> `command_validation_failed` |
| Empty, malformed, or cross-shape body | Empty body, bad JSON, `errors: []`, error missing `code`/`category`/`schemaVersion`/`isRetryable`, list missing `conversations` or mismatched `page.returnedCount`, list JSON sent to detail, command missing `visibility`, invalid read HTTP status | `IsSuccess == false`, wire `StatusCode` | Non-2xx -> `FallbackForStatus` + sanitized request correlation; `2xx` -> `command_validation_failed` |
| Omitted or single matching scope headers | Authenticated request with absent or single matching `X-Tenant-Id`/`X-Caller-Principal-Id` on all 5 `ConversationReadApi` and both `PilotQueries` routes | Proceeds normally | Handler/gateway response |
| Mismatched or repeated scope headers | Mismatched, repeated identical (`[v, v]`), or repeated differing (`[v1, v2]`) `X-Tenant-Id` or `X-Caller-Principal-Id` on any of the 7 read routes | Short-circuits with `0` access/store/gateway calls; zero tenant/existence disclosure | Detail/citation/temporal/audit -> `404` hidden DTO; List -> `200` empty hidden DTO |

</frozen-after-approval>

## Code Map

- `src/Hexalith.Conversations.Client/ConversationClient.cs` -- `SendAsync<T>` (`L230-284`), `ReadFullConversationDetail` (`L286-300`), `ReadUniqueProperty` (`L302-326`), `TryReadBodyAsync<T>` (`L328-340`), `FallbackForStatus` (`L360-384`). Reuse `ReadUniqueProperty`, `FallbackForStatus`, `UnknownOutcome`, `FallbackError`, and `BoundedConversationDetailResponse.Accept` (`L19-71`).
- `src/Hexalith.Conversations.Server/Api/ConversationReadApi.cs` -- `TryGetTenantCaller` (`L457-496`), `ScopeHeadersMatch` (`L451-452`), `HeaderMatches` (`L454-455`), and the 5 read routes (`L58-292`). Fold `ScopeHeadersMatch` into `TryGetTenantCaller` before assigning `out` parameters; keep `ScopeHeadersMatch`/`HeaderMatches` internal for `PilotCommands.cs:59-68`.
- `src/Hexalith.Conversations.Api/PilotQueries.cs` -- `DetailAsync` (`L12-47`) and `ListAsync` (`L49-84`); share `TryGetTenantCaller`.
- `tests/Hexalith.Conversations.Client.Tests/ConversationClientTest.cs` -- Reuse `FakeHttpMessageHandler` (`L883-990`) and `NonSeekableMemoryStream` (`L975-989`); preserve `GetConversationShouldRejectAnOwnerResponseOutsideTheRequestedBound` (`L277-316`).
- `tests/Hexalith.Conversations.Server.Tests/Api/ConversationReadApiTest.cs` & `PilotApiTests.cs` -- Extend existing test harnesses (`BuildApp`, access/store counters, gateway mock).
- `tests/packaged-client-journey/Program.cs` -- Adopter journey (`L79-170`); retain `WireErrors` and strengthen typed `result.Error` assertions (Story 9.3 deferral).

## Tasks & Acceptance

**Execution:**
- [x] `src/Hexalith.Conversations.Client/ConversationClient.cs` -- Parse every response body once as `JsonElement`, validate operation-specific wire fields (`ConversationDetailResult`: unique `details` + valid status/freshness; `ConversationListResult`: unique `conversations` array + `page.returnedCount == Count` + `200`/`503 Unavailable`; commands: `2xx` + `Visibility.State`) and `ConversationErrorResult` elements (`errors` unique non-empty array, non-null `SchemaVersion`/`Code`/`Category`, explicit boolean `isRetryable`), reject mutually ambiguous bodies to safe fallbacks, and preserve bounded-detail rejection and `413` handling -- implements AD-11 single-read decoding without altering frozen CLR surfaces.
- [x] `src/Hexalith.Conversations.Server/Api/ConversationReadApi.cs` -- Enforce `ScopeHeadersMatch(context, resolvedTenantId, callerClaim)` inside `TryGetTenantCaller` before setting `out` parameters -- guarantees consistent scope enforcement on all shared-resolver routes.
- [x] `tests/Hexalith.Conversations.Client.Tests/ConversationClientTest.cs` -- Add forward-only (`NonSeekableMemoryStream`) unit tests covering every client I/O matrix case across `Create`, `Append`, `Reassign`, full/bounded `GetConversation`, and `ListConversations` -- proves single-read decoding, both `503` shapes, ambiguity, and fallbacks.
- [x] `tests/Hexalith.Conversations.Server.Tests/Api/ConversationReadApiTest.cs` & `PilotApiTests.cs` -- Add scope-header matrices (omitted, matching, mismatched, repeated identical, repeated differing) across all 5 `ConversationReadApi` and both `PilotQueries` routes asserting exact hidden status/DTO, zero store/access/gateway calls, and no data/existence leakage -- proves AD-11 read-scope enforcement.
- [x] `tests/packaged-client-journey/Program.cs` -- Assert typed `result.Error` (`Code`, `Category`, `CorrelationId`, and `IsRetryable`/`ClientAction` where fixed) on `createConflict`, `denied`, `outcome`, `conflict`, and `readerDenied` alongside `WireErrors` -- closes Story 9.3's deferred client-assertion follow-up.

**Acceptance Criteria:**
- Given any v1 client call over a forward-only transport, when responses are decoded, then public `Contracts`/`Client` API snapshots and the 8-file client inventory remain unchanged and all I/O matrix contracts hold.
- Given a full package-mapped Release build (`Hexalith.Conversations.slnx`), all 11 maintained `.NET` test projects (including `AppHost` boundary), `uv run --frozen pytest`, `tests/packaged-client-journey` unit tests, `validate-built-packages.py`, and `references/Hexalith.Builds/check.py`, when executed per `docs/runbooks/current-change-validation.md`, then every check passes with zero warnings, errors, failures, or skips.

### Review Findings

Code review 2026-12-01 of `9b1f4fc6..49549aad`. Layers: Blind Hunter, Edge Case Hunter, Verification Gap, Acceptance Auditor (none failed).

- [x] [Review][Patch] Bind 2xx command receipts to the request scope (`TenantId`, `IdempotencyKey`, and `ConversationId` on append/reassign; exclude `CorrelationId` to preserve idempotent replay semantics) — resolved from decision [src/Hexalith.Conversations.Client/ConversationClient.cs:301] (blind-hunter+edge-case-hunter, medium)
- [x] [Review][Patch] Pin pilot command scope-header enforcement now that `PilotCommands.Validate` relies only on `TryGetTenantCaller` — add a `PilotApiTests` theory reusing `ApplyScopeHeaders` for `CreateAsync`/`AppendAsync` (omitted, matching, mismatched, repeated identical, repeated differing) asserting 403 `tenant_context_mismatch` and zero gateway calls on rejection [tests/Hexalith.Conversations.Server.Tests/Api/PilotApiTests.cs:435] (blind-hunter+verification-gap, medium)
- [x] [Review][Patch] Pin the `HasDuplicateProperties` guards on command, bounded-detail, list-item and error-item paths — existing duplicate cases duplicate properties already read through `ReadUniqueProperty`, so removing those guards leaves tests green; add case-variant duplicates of non-`ReadUniqueProperty` fields (e.g. command `conversationId`, list item `tenantId`, bounded `readPurpose`, error `clientAction`) [tests/Hexalith.Conversations.Client.Tests/ConversationClientTest.cs:1080] (verification-gap, medium)
- [x] [Review][Patch] Pin the remaining visible full-detail freshness guards — add `visible-unavailable`, `visible-forbidden` and reason-only-mismatch cases; today only the `FreshnessState` equality guard is exercised (lines 378, 379, 383 unpinned) [tests/Hexalith.Conversations.Client.Tests/ConversationClientTest.cs:1080] (verification-gap, medium)
- [x] [Review][Patch] Assert the exact `Value` for detail and list success and 503 `Unavailable` cases (matrix: "exact `Value` & `StatusCode`"); detail/list currently check only selected fields [tests/Hexalith.Conversations.Client.Tests/ConversationClientTest.cs:526] (acceptance-auditor, low)
- [x] [Review][Patch] Label the packaged-journey "repeated header" cases as comma-joined — `HttpClient` folds repeated `Headers.Add` values into one `a, b` field, so the live host sees one mismatched value; true multi-field repeats are proven only in-process [tests/packaged-client-journey/Program.cs:283] (blind-hunter+acceptance-auditor, low)
- [x] [Review][Defer] Trim volatile qualification pins and undefined terms from the epic context [_bmad-output/initiative-conversations/archive-v6/epic-9-context.md] — deferred: epic context is a planning artifact outside this story's code; it embeds Platform `v2.14.0`/`3740f949`, EventStore `37b6df55`, candidate `2.2.4-story93.1` and the undefined "denominator-suite manifest membership" (blind-hunter, low)

#### Rejected

- Blind: spec `status: 'done'` / `review_loop_iteration: 0` disagree with sprint `review` — fix edits the spec under review (status is reset by this workflow's transition).
- Blind: `check.py` / AC2 not proven before push — `false`: CI run 46691153055 (guard, build, unit stages) succeeded on `49549aad`.
- Acceptance: `check.py` evidence missing for an already-pushed commit — `false`: same CI run 46691153055 succeeded.
- Blind: packaged-journey typed-error assertions never ran live — `false`: every `VerifyTypedError` category/retryable/action matches its `ConversationErrorCatalog` descriptor; live two-tenant run is a documented post-review boundary.
- Blind: Code Map says keep `ScopeHeadersMatch` internal; Spec Change Log empty — fix edits the spec under review.
- Blind: `HumanGatewayBearerHandler` now throws on mismatched scope headers — `false`: all four pilot routes call `TryGetTenantCaller` and return 403/hidden before any gateway dispatch, so the throw is unreachable.
- Verification (other): same `HumanGatewayBearerHandler` behaviour change — `false`, same refutation.
- Blind: nested duplicate keys (`details.freshness`, `messages[*]`) not rejected — `low`: validated value is the returned value (no check bypass); recursive guard adds complexity for a shape no Conversations host emits.
- Edge: same nested duplicate-key claim — `low`, same reason.
- Blind: 200 list does not check reason/row freshness consistency or page size — `low`: server-bug-only shapes; fix adds guards.
- Edge: 200 list contradictory `ReasonCode` accepted — `low`, same reason.
- Edge: list rows exceeding requested `PageSize` accepted — `low`, same reason.
- Blind: command success accepts any 2xx — `low`: hosts return only 201/202; fix adds a per-operation status guard.
- Blind: ambiguity tests use an unsafe correlation and only assert `ShouldNotBe` — `low`: the shared `FallbackError` safe-correlation path is pinned by the detail/list non-matching-503 cases.
- Blind: each body decoded several times — `low`: negligible cost on bounded payloads; restructuring adds complexity.
- Edge: valid DTO plus empty/invalid `errors` member returns success — `false`: frozen matrix scopes ambiguity to "valid non-empty `errors`"; behaviour conforms.
- Edge: content-free detail with omitted `details` key now falls back — `false`: hosts serialize with default `Results.Json` options (no `ConfigureHttpJsonOptions`), always emitting `details: null`.
- Acceptance: spec `done` vs sprint `review` mismatch — fix edits the spec under review.
- Acceptance: non-2xx malformed content-free bounded detail now uses `FallbackForStatus` — `false`: the Always constraint names visible-detail violations (still `command_validation_failed`); the matrix routes malformed non-2xx to `FallbackForStatus`.
- Acceptance: `ScopeHeadersMatch` made private against the Code Map — `false`: no behavioural harm; commands still enforce headers through `TryGetTenantCaller`.

## Implementation Notes

- Refactored `ConversationClient.SendAsync<T>` to read every HTTP response body once as `JsonElement` and validate operation-specific wire shapes, `ConversationErrorResult` items, and mutual ambiguity with private helpers only (preserving frozen CLR snapshots and the 8-file client inventory).
- Moved `ScopeHeadersMatch` into `ConversationReadApi.TryGetTenantCaller` prior to assigning `out` parameters so all five Server read routes and both `PilotQueries` routes share identical claim-authoritative header enforcement.
- Full package-mapped Release build (`Hexalith.Conversations.slnx`, 0 warnings/0 errors) and all 11 maintained `.NET` test projects passed individually (3,435/3,435, 0 failed, 0 skipped), alongside `uv run --frozen pytest` (29/29), `tests/packaged-client-journey` unit tests (12/12), `scripts/validate-built-packages.py`, and `tests/packaged-client-journey/run.py --build-only` against packed candidate packages. Live two-tenant host execution and post-commit `references/Hexalith.Builds/check.py` remain post-review / pre-push boundaries.
- Post-review patches (2026-12-01): applied all 9 grouped patch items covering dual-shape matching independent of HTTP status, expected `CommandType` and `SchemaVersion.Current` checks, content-free `ReasonCode`/`Forbidden`-list/`LifecycleState`/query-scope validation, duplicate case-variant JSON property rejection, `ConversationError.SafeCorrelationId` control-character rejection, bounded non-2xx content-free `FallbackForStatus` routing, removal of redundant `ScopeHeadersMatch` calls in `PilotQueries`/`PilotCommands` (making `ScopeHeadersMatch` `private`), expanded client/server/pilot regression tests, and `VerifyTypedError`/read-scope alignment in `tests/packaged-client-journey/Program.cs`.
- Final post-patch package-mapped Release verification (2026-12-01): `Hexalith.Conversations.slnx` built with 0 warnings and 0 errors; all 11 maintained `.NET` test projects passed individually with 0 failed and 0 skipped (**3,552/3,552**: Domain 189, Contracts 639, Client 191, Server 1,956, Portable Conformance 308, Conformance 91, DeletionConformance 35, TestSupport 44, Admin.Web 14, AppHost 26 with `HEXALITH_RUN_APPHOST_BOUNDARY_TESTS=true`, IntegrationTests 59); `uv run --frozen pytest` passed 29/29; `tests/packaged-client-journey` unit tests passed 12/12; `scripts/validate-built-packages.py` passed (5 package/symbol pairs + public & testing package-only consumers); `tests/packaged-client-journey/run.py --build-only` passed against packed candidate packages (0 warnings, 0 errors); `git diff --check` clean. Post-commit `python3 references/Hexalith.Builds/check.py` remains required before push.

## Spec Change Log

## Review Triage Log

| Review finding | Verdict and disposition |
| --- | --- |
| Blind 1, `ConversationClient.cs` dual-shape responses on non-matching HTTP statuses bypass ambiguity rejection in `ReadFullConversationDetail` and `ReadListResult` | `medium`, patch — both readers return `MatchedShape: false` when HTTP status mismatches, so a `503` body with both a visible detail / `Current` list and `errors` skips ambiguity fallback and returns the wire error. |
| Blind 2, `ConversationClient.cs` cross-operation command payload confusion in `ReadCommandResult<T>` | `medium`, patch — `ConversationCreatedResult` and `ConversationCommandAcceptedResult` share identical JSON property names and `ReadCommandResult<T>` does not verify `CommandType` matches the invoked command. |
| Blind 3, `ConversationClient.cs` unsupported `SchemaVersion > 1` accepted by all four new client readers | `medium`, patch — `SchemaVersion` allows any positive integer and none of the four new readers check `SchemaVersion == SchemaVersion.Current` (unlike `BoundedConversationDetailResponse.Accept`). |
| Blind 4, `ConversationClient.cs` missing content-free `ReasonCode` and `Forbidden`-list invariants in `ReadFullConversationDetail` and `ReadListResult` | `medium`, patch — content-free `503`/`404` full detail ignores `ReasonCode`, `503` list ignores `ReasonCode`/`ContinuationCursor`, and `200 Forbidden` list allows non-empty rows or cursor. |
| Blind 5, `ConversationClient.cs` missing `LifecycleState` validation and requested-scope binding in `ReadFullConversationDetail` and `ReadListResult` | `medium`, patch — `ConversationDetailsV1` and `ConversationSummaryV1` do not validate `LifecycleState` (deserializing `null` into a non-nullable `string`), and full detail/list do not check returned `TenantId`/`ConversationId` against the query. |
| Blind 6, `ConversationClient.cs` incomplete duplicate-key protection in client readers | `low`, patch — duplicate case-variant JSON keys (e.g., `"readPurpose": "native-membership", "ReadPurpose": null`) bypass `result.ReadPurpose is not null` and other required-field checks via last-wins deserialization. |
| Blind 7, `ConversationClient.cs` control-character bypass in wire `error.CorrelationId` | `medium`, patch — `TryReadErrorResult` checks only `IsNullOrWhiteSpace` and `ConversationError.EnsureSafeRequiredText` omits `char.IsControl`, letting `\r\n` pass verbatim instead of calling `ConversationError.SafeCorrelationId`. |
| Blind 8, `ConversationClient.cs` malformed non-2xx content-free bounded detail overrides `FallbackForStatus` | `medium`, patch — `ReadBoundedConversationDetail` sets `BoundedRejected: true` for all `Accept` rejections including non-2xx `details: null` payloads, returning non-retryable `command_validation_failed` instead of `FallbackForStatus`. |
| Blind 9, `PilotQueries.cs` & `PilotCommands.cs` redundant `ScopeHeadersMatch` calls after folding into `TryGetTenantCaller` | `low`, patch — three dead duplicate `ScopeHeadersMatch` calls remain; direct cleanup removes them and makes `ScopeHeadersMatch` `private`. |
| Blind 10, `ConversationClientTest.cs` missing safe-correlation preservation on fallback and operation-matrix coverage (`detail-advisory`, `404` detail, `reassign` `503`, multi-error arrays) | `medium`, patch — ambiguity and malformed-error tests pass only `"store-private"` and never verify preservation of a valid caller correlation ID on fallback; several operation/error matrix cases are missing. |
| Blind 11, `ConversationReadApiTest.cs` & `PilotApiTests.cs` missing single-header-only, empty/whitespace, case-mismatched, and comma-joined duplicate scope-header scenarios | `low`, patch — both test matrices always omit or send both headers together; adding the remaining header edge cases directly strengthens scope-header coverage. |
| Blind 12, `tests/packaged-client-journey/Program.cs` inconsistent `missingKeyAppend` check, missing `SchemaVersion`/`SafeMessage` in `VerifyTypedError`, and missing repeated/omitted scope-header checks | `low`, patch — `missingKeyAppend` still uses an ad-hoc `Check(...)` instead of `VerifyTypedError`; direct cleanup aligns all typed-error and read-scope assertions. |
| Blind 13, `sprint-status.yaml` still lists `in-progress` while `spec-9-4` is `in-review` | `false`, rejected — `step-04-review.md` sets spec frontmatter to `in-review` without syncing `sprint-status.yaml`; sprint status transitions to `review` in `step-05-present.md`. |
| Verification 1, `ConversationClient.cs:309-311` non-2xx command response with valid command payload (without `errors`) has no regression test | `medium`, patch — pre-verified gap: removing `IsSuccessStatusCode(statusCode)` lets non-2xx command payloads succeed with zero test failures. |
| Verification 2, `ConversationClient.cs:343-349` full-detail HTTP `404` content-free `Rebuilding` acceptance has no regression test | `medium`, patch — pre-verified gap: removing the `Rebuilding` branch leaves all tests green because existing tests hit only bounded `404` or `200` visible rebuilding. |
| Verification 3, `ConversationClient.cs:335-338` visible full-detail freshness consistency checks have no regression test | `medium`, patch — pre-verified gap: deleting the four visible-detail freshness/reason guards leaves all tests green. |
| Verification 4, `ConversationClient.cs:396-398` HTTP `503 Unavailable` list payload with non-empty `conversations` has no regression test | `medium`, patch — pre-verified gap: removing `result.Conversations.Count == 0` leaves all tests green because `current-on-503` fails earlier on `FreshnessState`. |
| Edge 1, `ConversationClient.cs:343-349` content-free full detail on `503`/`404` carries contradictory `ReasonCode` | `medium`, patch — verified; shared root cause with Blind 4. |
| Edge 2, `ConversationClient.cs:330-350` non-2xx response contains both valid `ConversationDetailResult` and valid `errors` array | `medium`, patch — verified; shared root cause with Blind 1. |
| Edge 3, `ConversationClient.cs:394-395` `200 OK` list with `Forbidden` freshness includes non-empty conversations, cursor, or mismatched `ReasonCode` | `medium`, patch — verified; shared root cause with Blind 4. |
| Edge 4, `ConversationClient.cs:396-399` `503 Unavailable` list carries mismatched `ReasonCode` or non-null `Page.ContinuationCursor` | `medium`, patch — verified; shared root cause with Blind 4. |
| Edge 5, `ConversationClient.cs:394-399` non-2xx response contains both valid non-unavailable `ConversationListResult` and valid `errors` array | `medium`, patch — verified; shared root cause with Blind 1. |
| Edge 6, `ConversationClient.cs:285-312` `2xx` command response carries mismatched `CommandType` | `medium`, patch — verified; shared root cause with Blind 2. |
| Edge 7, `ConversationClient.cs:297-441` response payload or wire error specifies unsupported `SchemaVersion > Current` | `medium`, patch — verified; shared root cause with Blind 3. |
| Edge 8, `ConversationClient.cs:325` full detail JSON has duplicate `readPurpose` properties with final value `null` | `medium`, patch — verified; shared root cause with Blind 6. |
| Edge 9, `ConversationClient.cs:330-340` `200 OK` full detail JSON omits `details.lifecycleState` or sets it `null` | `medium`, patch — verified; shared root cause with Blind 5. |
| Edge 10, `ConversationClient.cs:429-439` wire `ConversationError` `correlationId` contains ASCII control characters | `medium`, patch — verified; shared root cause with Blind 7. |

## Verification

**Commands:**
- Focused (source-mapped Debug via `hexalith-module prepare-build --mode source`): build and run `Client.Tests`, `Server.Tests` (`ConversationReadApiTest`, `PilotApiTests`), and `Contracts.Tests` (`PublicQueryCompatibilityTests`, `ContractPackageInventoryTest`) -- expected: 0 failed, 0 skipped.
- Completion (package-mapped Release via `hexalith-module prepare-build --mode package`): `dotnet restore/build Hexalith.Conversations.slnx -m:1`, run all 11 `.NET` test projects individually (`HEXALITH_RUN_APPHOST_BOUNDARY_TESTS=true` for `AppHost.Tests`), `uv run --frozen pytest`, `python3 -m unittest discover -s tests/packaged-client-journey -v`, `python3 scripts/validate-built-packages.py`, and `python3 references/Hexalith.Builds/check.py` -- expected: exit 0, 0 failures/skips.
