# Contract Compatibility and Deprecation Policy

This policy is the FR81 adopter-facing compatibility policy for Conversations contracts. It defines how release owners classify contract changes and how those classifications feed release evidence, versioned manifests, waiver aggregation, and release-gate decisions.

The policy applies to the public contract surfaces adopters consume: commands, projections, published events, typed errors, version discovery, the contracts package, and the .NET client package. Persisted event history remains replay-safe and authoritative for conversation state, but it is not the same surface as published events, command contracts, projection contracts, typed errors, version discovery metadata, or client package compatibility.

## Current Supported Versions

The active compatibility source is `ConversationContractCompatibility.Current`. Documentation and release checks must stay aligned with `ContractVersionInfo`, `ContractCompatibilityResult`, and `ConversationErrorCatalog`.

- Active schema version: `1`
- Minimum supported command schema version: `1`
- Minimum supported projection schema version: `1`
- Minimum supported published-event schema version: `1`
- Compatibility status: `supported`
- Contracts package: `Hexalith.Conversations.Contracts` `2.3.0` (active default; `Current` resolves both package versions from the lockstep `Contracts` assembly's `AssemblyInformationalVersionAttribute` without `+metadata` when stamped with a supported stable `2.x` release)
- .NET client package: `Hexalith.Conversations.Client` `2.3.0` (active default; `Current` reports the lockstep version resolved from the `Contracts` assembly; inspect mixed installed `Contracts` and `Client` versions via `ContractsAssemblyMarker` and `ClientAssemblyMarker` and pass them to `ConversationContractCompatibility.Evaluate(...)`)
- Supported stable package ranges for wire schema `v1` (evaluated independently per artifact using SemVer 2.0.0 ordering): `[2.0.0, 3.0.0)` for `Hexalith.Conversations.Contracts` and `[2.0.0, 3.0.0)` for `Hexalith.Conversations.Client`, explicitly classifying audited `2.1.0 / wire-v1` as `supported`
- Deprecated stable package ranges for wire schema `v1` (the `net10.0` `1.x` line, evaluated independently per artifact): `[1.0.0, 2.0.0)` for `Hexalith.Conversations.Contracts` and `[1.0.0, 2.0.0)` for `Hexalith.Conversations.Client` (returning `deprecated` with remediation `upgrade-to-active-v1`)
- Unsupported package versions for wire schema `v1`: `< 1.0.0` (including `0.9.0`), `>= 3.0.0`, and all pre-release versions (for example `2.0.0-alpha.1`, `2.2.4-story93.1`, `1.5.0-rc.1`). Build metadata (`+sha`) is ignored for SemVer 2.0.0 precedence.

The owner’s 2026-12-02 binary compatibility decision preserves SDK-derived assembly and file versions for both packages. Each release carries its numeric package version in both stamps (for example, 2.1.0.0 for Client 2.1.0). Qualification installs the published NuGet.org Client 2.1.0 alongside newer candidate Contracts and invokes a client operation. Rebuilt packages at historical versions exercise the new range evaluator. Historical Contracts packages retain their original evaluator. A missing informational stamp leaves the installed version unavailable.

The v1 minimum supported schema and package ranges are bound by the owner-approved Story 9.5 FR81 policy update (2026-12-01) and can be tightened or extended only through a subsequent approved policy update or ADR. This policy does not reserve or announce unsupported future versions.

## Policy Summary

| Policy ID | FR81 surface | Classification | Release-owner rule | Metadata and diagnostic alignment |
| --- | --- | --- | --- | --- |
| `POLICY-FR81-COMPAT-ADD` | Commands, projections, published events, typed errors, version discovery, contracts package, .NET client package | `additive` | Older supported consumers must continue to deserialize and use required v1 fields. Unknown optional fields are ignorable where the contract allows it. | Keep `ConversationContractCompatibility.Current` at `supported` and prove additive tolerance in tests. |
| `POLICY-FR81-COMPAT-BREAK` | Commands, projections, published events, typed errors, version discovery, contracts package, .NET client package | `breaking` | Removing or renaming required fields, changing field meanings, changing closed vocabulary semantics, weakening tenant, audit, redaction, freshness, idempotency, diagnostics, or client behavior is breaking. | Requires release evidence and cannot be hidden behind documentation-only changes. |
| `POLICY-FR81-COMPAT-DEPRECATE` | Contracts package and .NET client package | `deprecated` | Deprecated versions remain recognized but must guide adopters to the active v1 package. | `Evaluate(...)` returns `deprecated` with bounded remediation such as `upgrade-to-active-v1`. |
| `POLICY-FR81-COMPAT-UNSUPPORTED` | Schema and package inputs | `unsupported` | Unsupported or invalid inputs fail with typed, content-safe compatibility diagnostics. | `Evaluate(...)` maps to `schema_version_unsupported`, `versioning`, `use-supported-version`, safe field diagnostics, and remediation such as `use-supported-v1-package`. |
| `POLICY-FR81-COMPAT-WAIVER` | Release evidence classification only | `waiver-dependent` | A compatibility break can only proceed under the later named-waiver story; this story records the category but does not approve waivers. | No signed artifact, manifest row, waiver approval, or release-gate pass/fail is created by this policy. |

## Additive Change Rules

Commands are additive only when existing required command fields, schema version handling, idempotency expectations, tenant binding requirements, actor attribution, and validation invariants continue to behave the same for supported v1 consumers. New optional command fields must be safely ignorable by older consumers and cannot weaken existing fail-closed behavior.

Projections and read models are additive only when existing required projection fields, trust states, freshness semantics, and redaction behavior remain stable. Optional fields may be added when old readers can ignore them and still make the same trust-bearing decisions from v1 fields.

Published events are additive only when existing required event metadata and payload meanings remain stable. New optional fields must not change how supported consumers interpret existing event type, schema version, tenant scope, conversation identity, correlation, causation, actor attribution, or deduplication metadata.

Typed errors are additive only when new errors or safe diagnostics do not change the meaning of existing `ConversationErrorCode`, `ConversationErrorCategory`, `ConversationErrorClientAction`, retryability, safe message intent, or documentation pointers. Existing code/category/action combinations cannot be weakened.

Version discovery metadata is additive only when existing `ConversationContractCompatibility.Current`, `ContractVersionInfo`, `ContractCompatibilityResult`, status values, remediations, and HTTPS documentation pointers remain valid for supported v1 consumers. New optional metadata must not require adopters to branch around existing behavior.

The contracts package and .NET client package are additive only when supported consumers can keep using the required v1 contract fields and existing client behavior without code changes. Public client behavior changes that adopters must code around are breaking unless they are introduced through a compatible optional path.

## Breaking Change Rules

A change is breaking when it removes or renames a required field, changes the meaning of an existing field, changes closed vocabulary semantics, makes a previously valid payload invalid without deprecation, weakens tenant isolation, audit pairing, redaction replay, projection freshness, idempotency, safe diagnostics, or compatibility guarantees, leaks infrastructure detail, or changes public client behavior in a way adopters must handle specially.

Breaking changes are release-blocking unless a later named-waiver policy explicitly applies. Story 5.1 does not approve or aggregate waivers.

## Deprecation and Minimum Version Rules

The current active and minimum supported schema version is v1 for commands, projections, and published events. Under the owner-approved 2026-12-01 FR81 policy update, `ConversationContractCompatibility.Evaluate(...)` evaluates `ContractsPackageVersion` and `ClientPackageVersion` independently per wire schema (`v1`) using SemVer 2.0.0 ordering with severity precedence `Invalid > Unsupported > Deprecated > Supported`:

- **Supported (`supported`):** stable releases `[2.0.0, 3.0.0)` for `Hexalith.Conversations.Contracts` and `[2.0.0, 3.0.0)` for `Hexalith.Conversations.Client`, explicitly classifying audited `2.1.0 / wire-v1` as `supported`.
- **Deprecated (`deprecated`):** stable releases `[1.0.0, 2.0.0)` for `Hexalith.Conversations.Contracts` and `[1.0.0, 2.0.0)` for `Hexalith.Conversations.Client` (the `net10.0` `1.x` package line). Deprecated package inputs remain recognized, return `deprecated` with `Error == null`, and guide adopters to upgrade to active v1 via `upgrade-to-active-v1`.
- **Unsupported (`unsupported`):** versions `< 1.0.0` (including `0.9.0`), versions `>= 3.0.0`, and all pre-release versions (such as `2.0.0-alpha.1`, `2.2.4-story93.1`, or `1.5.0-rc.1`). Unsupported versions are never silently accepted.
- **Build metadata (`+sha`):** ignored for SemVer 2.0.0 precedence (`2.3.0+abc` evaluates identically to `2.3.0`; `1.6.0+abc` evaluates identically to `1.6.0`).

`ConversationContractCompatibility.Current` resolves both `ContractsPackage.Version` and `ClientPackage.Version` from the lockstep `Hexalith.Conversations.Contracts` assembly's `AssemblyInformationalVersionAttribute` (stripped of `+metadata`) when stamped with a supported stable `v1` version (`[2.0.0, 3.0.0)`, no pre-release), falling back to `2.3.0` in unversioned (`1.0.0`) or non-supported builds. Consumers evaluating mixed installed `Contracts` and `Client` package versions should read `AssemblyInformationalVersionAttribute` from `ContractsAssemblyMarker` and `ClientAssemblyMarker` independently and pass both to `ConversationContractCompatibility.Evaluate(...)`.

## Unsupported Version Behavior

Unsupported schema or package inputs return typed compatibility results. Invalid schema inputs use safe diagnostics such as `invalid_positive_integer_required`; invalid package inputs use safe diagnostics such as `invalid_semantic_version_required`; unsupported schema or package inputs use bounded diagnostics such as `unsupported_schema_version` and `unsupported_package_version`.

Compatibility failures use `schema_version_unsupported`, category `versioning`, client action `use-supported-version`, safe field diagnostics that do not echo unsafe input values, and remediation guidance such as `send-positive-integer-schema-version`, `send-semantic-package-version`, or `use-supported-v1-package`.

Diagnostics must not echo unsafe input values, tenant data, Party data, conversation existence, provider content, protected conversation text, local paths, or operational failure text.

## Persisted Event and Public Contract Boundary

Persisted conversation event history is the replay-safe authority for conversation state. Public compatibility for adopters is expressed through published events, commands, projections, typed errors, version discovery, the contracts package, and the .NET client package. A release-evidence document or policy summary does not become conversation state, runtime health, tenant authorization proof, governance truth, or projection freshness proof.

This policy intentionally avoids internal persistence mechanics, replay implementation details, cursor internals, and private read-model wiring. Event schema evolution proof remains owned by later release-evidence work.

## Release Evidence Boundary

This policy does not approve waivers or signatures by itself. Epic 5 release evidence records the final behavior-preservation and public-contract-shape facts in `final-conformance-contract-diff-v1.*`, reconciles removed-test survivability in `removed-test-justification-ledger-reconciliation-v1.*`, and assembles the release-owner decision input in `success-metric-report-and-attestation-v1.*`. The attestation is signable but remains unsigned until a real release-owner decision is recorded.
