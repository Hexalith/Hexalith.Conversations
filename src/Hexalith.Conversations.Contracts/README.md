# Hexalith.Conversations.Contracts

`Hexalith.Conversations.Contracts` contains the adopter-safe command, projection, domain event, typed error, schema version, and compatibility metadata contracts for Hexalith Conversations.

## Compatibility Discovery

The active v1 metadata is exposed by `ConversationContractCompatibility.Current`.

- `commandContracts`, `projectionContracts`, and `eventContracts` identify the active and minimum supported schema versions (`1`).
- `contractsPackage` identifies `Hexalith.Conversations.Contracts`, resolved from `AssemblyInformationalVersionAttribute` (stripped of `+metadata`) when stamped with a supported stable `v1` version (`[2.0.0, 3.0.0)`) and falling back to `2.3.0` in unversioned or non-supported builds.
- `clientPackage` identifies `Hexalith.Conversations.Client`. Both entries in `Current` use the Contracts assembly stamp because the packages ship in lockstep. For a mixed installation, pass the informational stamps of both installed assemblies to the range evaluator. If either stamp is missing, the corresponding package version is unavailable. [Two-package discovery example](https://github.com/Hexalith/Hexalith.Conversations/blob/main/docs/integration-guide.md#discover-compatibility)
- `status` uses the closed vocabulary `supported`, `deprecated`, `unsupported`, or `invalid`.
- `remediations` contain bounded guidance codes and HTTPS documentation pointers.

The SDK derives each assembly and file version from its package release. A published Client 2.1.0 can load newer Contracts and use its range evaluator. Historical Contracts packages retain their original evaluator.

Use `ConversationContractCompatibility.Evaluate(...)` to evaluate adopter-supplied wire schema versions and installed package versions independently per artifact under SemVer 2.0.0 ordering (ignoring `+metadata` for precedence and applying severity precedence `Invalid > Unsupported > Deprecated > Supported`):

- **Supported (`supported`):** wire schema `1` with stable `[2.0.0, 3.0.0)` `Contracts` and `Client` packages (including audited `2.1.0 / wire-v1`).
- **Deprecated (`deprecated`):** stable `[1.0.0, 2.0.0)` (`net10.0` `1.x` line), returning `upgrade-to-active-v1`.
- **Unsupported (`unsupported`):** `< 1.0.0` (including `0.9.0`), `>= 3.0.0`, all pre-release versions, and unknown wire schemas (such as `"2"`), returning `use-supported-v1-package`.
- **Invalid (`invalid`):** malformed schema versions (zero, negative, non-integer) or malformed SemVer 2.0.0 package versions (such as leading-zero numeric segments).

```csharp
using System.Globalization;
using System.Reflection;
using Hexalith.Conversations.Contracts;
using Hexalith.Conversations.Contracts.Versioning;

ContractCompatibilityMetadata active = ConversationContractCompatibility.Current;
string installedContractsVersion = typeof(ContractsAssemblyMarker).Assembly
    .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion
    ?? throw new InvalidOperationException("The installed Contracts version is unavailable.");

ContractCompatibilityResult result = ConversationContractCompatibility.Evaluate(
    new ContractCompatibilityRequest(
        CommandSchemaVersion: active.CommandContracts.ActiveSchemaVersion.Value.ToString(CultureInfo.InvariantCulture),
        ProjectionSchemaVersion: active.ProjectionContracts.ActiveSchemaVersion.Value.ToString(CultureInfo.InvariantCulture),
        EventSchemaVersion: active.EventContracts.ActiveSchemaVersion.Value.ToString(CultureInfo.InvariantCulture),
        ContractsPackageVersion: installedContractsVersion));
```

Compatibility failures use the same `ConversationError` shape as runtime command and client failures. Unsupported or invalid schema/package inputs return `schema_version_unsupported` with `versioning`, `use-supported-version`, a safe message, and the package documentation pointer.

For release-owner additive-change, breaking-change, deprecation-window, minimum-version, unsupported-version, and FR81 classification rules, see the [Contract Compatibility and Deprecation Policy](../../docs/release-evidence/contract-compatibility-policy.md).

## Supported v1 Integration Path

The supported v1 integration path is shared contracts plus the .NET client package. This package publishes the public DTOs and compatibility metadata. The client happy path is implemented separately, so this package does not define transport behavior, retries, onboarding diagnostics, or raw HTTP fallback examples.

Direct HTTP examples are intentionally outside normal v1 adopter guidance unless a later buyer-approved diagnostics scope records that exception.

## Conversation Project Assignment

`ReassignConversationProjectCommand` is the additive v1 command for setting, changing, or explicitly clearing the Conversations-owned `ProjectId` after a conversation has been created. The matching public event is `ConversationProjectChanged`, which carries the previous and current `ProjectId` values as stable identifiers only.

The command target is explicit: use `ConversationProjectAssignmentOperation.Assign` with a non-null target `ProjectId`, or `ConversationProjectAssignmentOperation.Clear` with no target `ProjectId`. Missing target fields are validation failures, not implicit clear requests.

Adopters should call the aligned client method `IConversationClient.ReassignConversationProjectAsync(...)` and branch on `ConversationCommandAcceptedResult`, `idempotency_conflict`, `idempotency_outcome_unknown`, and the standard tenant/validation errors. The opt-in HTTP command route used by the client is `POST /api/v1/conversations/{conversationId}/project`; route and body conversation identities must match.

## Resolution Scoring Labels (Source Contracts)

`ResolutionScoringLabel` is an optional init property on `CreateConversationCommand`, `UpdateConversationMetadataCommand`, `ConversationCreated`, and `ConversationMetadataUpdated`. Its value is a `ConversationResolutionScoringLabel` with the exact `Value`, `Purpose = ConversationResolutionScoringLabel.SupportedPurpose` (`projects-internal-equality-scoring`), and `Classification = ConversationResolutionScoringLabel.OwnerClassification` (`conversations-owner-safe-metadata-equality-v1`). Opt-in is explicit: an ordinary `Label` does not acquire classification from its text. The creation aggregate copies accepted classification into the durable creation event; native event replay carries it into state and isolated resolution metadata.

The value must equal the corresponding `Label`, preserve its original spelling and whitespace, and fit within 160 characters. Existing safe-metadata validation rejects blank text, control characters, paths, URLs, secrets and other reserved disclosure terms. Invalid purpose, classification, content or bounds are rejected without trimming or truncation. A classified `Value = null` explicitly records absence; it is valid only when the native label is also null. An omitted classification remains omitted in legacy JSON, and the existing positional constructors retain their signatures.

A metadata event with a non-null `Label` and no classification invalidates prior scoring classification. Updates that change only attributes or the business reference preserve it. An explicitly classified native metadata event may reverify the supplied label; it contributes a later source event rather than rewriting prior history. Classification and purpose participate in command idempotency, so adding, changing or removing opt-in changes command meaning. Replayed duplicate creation and conflicting classification are rejected; observed invalid input blocks disclosure while preserving the prior completed generation.

Older isolated metadata may contain an implicit classification but no persisted purpose. It remains unavailable for scoring. Redelivery of that original dispatch, including rebuild preparation, returns an unsupported-capability refusal before recovery, ledger or proof writes; its stored bytes are retained. Recovery requires a later supported native generation with explicit classification. Query execution does not migrate, repair or classify historical data.

These are source contracts and replay behavior. This change adds no deployed metadata-mutation route or production writer enrollment. Mutation dispatch/adoption, Conversation guard enrollment, rebuild completion, installation coverage and qualification remain separate gates.

The strict `GetConversationResolutionMetadataQuery` retains verified delegation and current native resource/Tenant proof requirements. Its proof and qualification gates do not apply to the explicit `GetConversationAdvisoryMetadataQuery`, which reads isolated committed metadata between two ordinary owner Read authorization checks bound to the verified Tenant, actor and resource. Advisory matching may use lagging metadata; missing classification, unusable metadata or unavailable dependencies produce omitted observations and explicit incomplete coverage. Unclassified labels remain omitted, and query execution performs no migration or repair.

Advisory metadata supports unselected Project suggestions without requiring Projects RTI or the strict parent-resolution prerequisites. It supplies no context, first-response, inspection, resource or confirmation authority. Scoring classification grants no permission; confirmation independently reauthorizes the association and context reads retain their own stronger guarantees.

## Typed Errors

`ConversationError` is the canonical adopter-safe error contract. It exposes structured fields only: `code`, `category`, `isRetryable`, `clientAction`, `safeMessage`, `correlationId`, optional allowed `auditHandle`, `safeFieldDiagnostics`, and an HTTPS `documentation` pointer. `developerGuidance` remains for backward-compatible safe text, but adopter applications should branch on `code`, `category`, and `clientAction`.

| Code | Category | Retryable | Client action | Safe message intent | Documentation |
| --- | --- | --- | --- | --- | --- |
| `tenant_binding_missing` | `authorization` | `false` | `provide-context` | Provide authenticated tenant and caller context. | `https://docs.hexalith.local/conversations/contracts/v1/errors` |
| `tenant_isolation_violation` | `authorization` | `false` | `check-access` | The supplied access context cannot complete the request. | `https://docs.hexalith.local/conversations/contracts/v1/errors` |
| `tenant_projection_stale` | `freshness` | `true` | `retry-later` | Retry after conversation state can be loaded. Denied tenant access returns a hidden onboarding result; every unsafe tenant access state denies as non-retryable `tenant_isolation_violation`. | `https://docs.hexalith.local/conversations/contracts/v1/errors` |
| `audit_sink_unavailable` | `audit` | `true` | `retry-later` | Retry after audit recording is available. | `https://docs.hexalith.local/conversations/contracts/v1/errors` |
| `audit_pairing_required` | `audit` | `false` | `provide-audit-evidence` | Provide required audit evidence before retrying. | `https://docs.hexalith.local/conversations/contracts/v1/errors` |
| `idempotency_conflict` | `conflict` | `false` | `use-new-idempotency-key` | Use a new idempotency key for a changed command payload. | `https://docs.hexalith.local/conversations/contracts/v1/errors` |
| `idempotency_outcome_unknown` | `uncertainty` | `true` | `retry-same-request` | Retry with the same idempotency metadata. | `https://docs.hexalith.local/conversations/contracts/v1/errors` |
| `idempotency_key_missing` | `validation` | `false` | `provide-idempotency-key` | Provide idempotency metadata before sending the command. | `https://docs.hexalith.local/conversations/contracts/v1/errors` |
| `aggregate_not_found` | `hidden` | `false` | `hide-or-refresh` | The requested conversation is not available. | `https://docs.hexalith.local/conversations/contracts/v1/errors` |
| `schema_version_unsupported` | `versioning` | `false` | `use-supported-version` | Use supported Conversations contract and client versions. | `https://docs.hexalith.local/conversations/contracts/v1/errors` |
| `command_validation_failed` | `validation` | `false` | `correct-request` | Correct the request and retry. | `https://docs.hexalith.local/conversations/contracts/v1/errors` |
| `duplicate_participant` | `conflict` | `false` | `correct-request` | Correct participant membership and retry. | `https://docs.hexalith.local/conversations/contracts/v1/errors` |
| `unsupported_participant` | `validation` | `false` | `correct-request` | Use a supported participant type and role. | `https://docs.hexalith.local/conversations/contracts/v1/errors` |
| `participant_validation_unavailable` | `validation` | `true` | `retry-later` | Retry after participant validation is available. | `https://docs.hexalith.local/conversations/contracts/v1/errors` |
| `tenant_context_mismatch` | `authorization` | `false` | `align-context` | Align the request context with the authenticated context. | `https://docs.hexalith.local/conversations/contracts/v1/errors` |
| `provider_only_identity_forbidden` | `validation` | `false` | `use-party-identity` | Use a Conversations Party identity for participant attribution. | `https://docs.hexalith.local/conversations/contracts/v1/errors` |

## CORE Preconditions and Onboarding Diagnostics

CORE preconditions describe the environment state an adopter integration depends on before relying on Conversations behavior. The canonical, contract-owned catalog is `ConversationCorePreconditionCatalog.All`; each entry carries a `preconditionId`, the diagnostic `check` that evaluates it, the required trust state (only `Current` is trust-bearing), the typed `unmetErrorCode` reused from `ConversationErrorCatalog`, and a safe-failure description. When a precondition is unknown, failing, stale, or unsupported, dependent operations return a typed safe failure or a degraded-read result and never silently weaken tenant isolation, audit pairing, freshness, or schema compatibility.

| Precondition | Required state | Safe failure behavior | Unmet error code |
| --- | --- | --- | --- |
| `projection-freshness` | `Current` | Denied tenant access returns a single hidden onboarding result, without revealing projection health. Unsafe tenant access states deny as a non-retryable isolation violation, the same as an unknown tenant; the catalog code describes projection failures after access is allowed. | `tenant_projection_stale` |
| `audit-sink-availability` | `Current` | Governed mutations fail closed when audit recording is unavailable; retry after audit recording is available. | `audit_sink_unavailable` |
| `supported-schema-versions` | `Current` | Unsupported schema versions are rejected with a versioning error rather than processed under an incompatible contract. | `schema_version_unsupported` |
| `contract-compatibility` | `Current` | Unsupported or invalid contract/package versions return a typed versioning error and bounded remediation. | `schema_version_unsupported` |
| `participant-identity-validation` | `Current` | Writes fail closed when validation is unavailable; authorized reads may degrade hydration to a safe unresolved state without disclosing personal data. | `participant_validation_unavailable` |
| `idempotency-key-behavior` | `Current` | Commands missing idempotency metadata are rejected before processing so retries cannot duplicate accepted outcomes. | `idempotency_key_missing` |
| `projection-subscription-health` | `Current` | A stale, rebuilding, or unavailable subscription degrades reads and fails writes closed; retry after the subscription is current. | `tenant_projection_stale` |
| `required-configuration` | `Current` | Missing required configuration yields a bounded configuration-gap status with no provider content or secret values exposed. | `command_validation_failed` |

Onboarding diagnostics evaluate the closed `OnboardingDiagnosticCheck` set (tenant context, contract version, provider configuration, projection subscription, schema compatibility, audit availability, Parties integration) and return an `OnboardingDiagnosticRunResultV1`. Each `OnboardingDiagnosticCheckResultV1` carries a closed `OnboardingDiagnosticStatus` (`ready`, `degraded`, `blocked`, `unknown`) mapped to the shared trust/freshness vocabulary, a safe message, a bounded remediation guidance code, an HTTPS documentation pointer, and the same typed `ConversationError` shape used elsewhere. Diagnostics never disclose tenant data, Party data, conversation existence, provider payloads, or production secrets; a denied, missing, or cross-tenant request collapses to a single `unknown` result.

## Adopter Conformance Tests and CORE Fixture

Adopters can prove their integration respects Conversations contracts before deployment by running the adopter-facing conformance suite against the synthetic CORE fixture. The suite reuses the contracts in this package (compatibility metadata, the typed error catalog, and the CORE precondition catalog) plus the shared trust/freshness vocabulary; it does not introduce a parallel model.

The conformance contracts live under `Hexalith.Conversations.Contracts.Conformance`:

- `ConformanceCheck` is the closed vocabulary covering the CORE integration surface.
- `ConformanceOutcome` reuses the Story 4.4 readiness language (`ready`, `degraded`, `blocked`, `unknown`) aligned to the shared trust/freshness vocabulary; only `ready` is trust-bearing. No conformance-only synonyms are introduced.
- `ConformanceFailureClassification` distinguishes `conformant` from `product-invariant`, `infrastructure`, `configuration`, `unavailable-dependency`, and `execution` failures.
- `ConformanceCheckResultV1` and `ConformanceRunResultV1` carry only structured, content-safe data and serialize to deterministic camelCase web JSON for CI consumption. Typed failures embed the shared `ConversationError`.

Each check maps to the relevant requirement, CORE precondition, and release-gate category so release-gate aggregation can consume the local evidence without rework:

| Conformance check | Requirement | CORE preconditions | Release-gate category |
| --- | --- | --- | --- |
| `create-conversation` | FR73, FR74 | `supported-schema-versions`, `idempotency-key-behavior` | `release-gate-commands-queries-events` |
| `append-message` | FR73, FR74 | `idempotency-key-behavior` | `release-gate-commands-queries-events` |
| `read-timeline` | FR73, FR74 | `projection-subscription-health` | `release-gate-commands-queries-events`, `release-gate-projection-freshness` |
| `tenant-binding` | FR74 | `projection-freshness` | `release-gate-tenant-isolation` |
| `party-identity` | FR74 | `participant-identity-validation` | `release-gate-tenant-isolation` |
| `idempotency` | FR74 | `idempotency-key-behavior` | `release-gate-idempotent-commands` |
| `error-envelope` | FR74 | `required-configuration` | `release-gate-error-envelope` |
| `projection-freshness` | FR74 | `projection-freshness`, `projection-subscription-health` | `release-gate-projection-freshness` |
| `event-publication` | FR74 | `supported-schema-versions` | `release-gate-event-schema-evolution` |
| `governance-precondition` | FR74 | `audit-sink-availability`, `required-configuration` | `release-gate-tenant-isolation` |
| `compatibility-discovery` | FR74 | `contract-compatibility`, `supported-schema-versions` | `release-gate-version-discovery` |

The reusable synthetic CORE fixture ships in `Hexalith.Conversations.Testing` as `ConversationConformanceCoreFixtures`. It is deterministic, content-safe, and clearly marked (`synthetic-conformance-data`); it requires no production tenant data, provider credentials, or nested submodule initialization. It provides one authorized tenant-scoped happy-path conversation (participants, message attribution, business references, and `Current` projection freshness) plus typed failure cases for unsupported schema/version, stale projection, cross-tenant denial (hidden shape), duplicate-command idempotency conflict, and a sanitized error. Unique cross-tenant poison sentinel values are scanned by content-safety tests and must never appear in any authorized-tenant output.

To run the adopter suite in CI, execute the conformance test project and consume the serialized `ConformanceRunResultV1`:

```bash
dotnet test tests/Hexalith.Conversations.Conformance.Tests/Hexalith.Conversations.Conformance.Tests.csproj
```

Conformance assertions and the fixture target Conversations contracts and the supported `Hexalith.Conversations.Client`, not raw HTTP fallback. Release signing, versioned conformance manifests, and waiver aggregation are intentionally out of scope for the local-evidence slice.

## Caller Metadata (Provenance Only)

`CallerMetadata` is an optional, bounded, content-safe provenance bag adopters can attach to `CreateConversationCommand`, `AppendMessageCommand`, `UpdateConversationMetadataCommand`, and `ReassignConversationProjectCommand`. It carries client/composer/origin attribution for audit, downstream projection, and Hexalith front-end composition surfaces. Correlation and causation identifiers are NOT part of caller metadata; they remain first-class on `ConversationCommandMetadata` and propagate onto events through `ConversationEventMetadata`.

Caller metadata is **provenance only**. It is never authorization, tenant truth, governance truth, or UI-inferred trust state. Tenant access stays decided by the claims-derived tenant context and the local Tenants projection; caller-supplied values can never override tenant scope, command availability, or freshness/trust signals. Every displayed trust claim still maps to Conversations-owned projection freshness or command-availability metadata.

| Approved field | Bound / limit | Policy |
| --- | --- | --- |
| `clientName` | optional; <= 256 chars; no control characters; content-safe | reject if invalid |
| `clientVersion` | optional; <= 256 chars; no control characters; content-safe | reject if invalid |
| `composerSource` | optional; <= 256 chars; no control characters; content-safe | reject if invalid |
| `origin` | optional; <= 256 chars; no control characters; content-safe | reject if invalid |
| `integrationContext` | optional; <= 256 chars; no control characters; content-safe | reject if invalid |
| `extensionData` | optional opaque string bag; <= 32 entries; each key/value <= 256 chars; non-empty key; non-null value; content-safe | reject if invalid |

Malformed, oversized, unbounded, sensitive, or unsupported metadata is **rejected** with a typed `command_validation_failed` diagnostic rather than silently truncated, because a truncated content-unsafe value cannot guarantee a safe residual fragment. Forbidden as caller-metadata keys or values: tenant identity, user/Party identity, tokens, claims, provider payloads, raw prompts, message/redacted text, business-reference values, secrets, local paths, and raw exception text. The same free-text content-safety guardrail used by `ConversationError` rejects these by construction, and the command boundary re-bounds caller metadata (and the existing `UpdateConversationMetadataCommand.Attributes` bag) before dispatch.

## Safe Surface

The package is limited to public Conversations contracts. It does not publish runtime topology, local build paths, UI implementation details, provider-specific content fields, Party personal data, or operational failure text. Compatibility metadata is not tenant authorization, governance truth, projection freshness, or runtime health; it only tells adopters which contract and package versions are supported and where to find safe remediation guidance.
