---
title: 'Bind discovery compatibility to shipped package versions'
type: 'feature'
created: '2026-12-01'
status: 'done'
route: 'dispatch'
baseline_commit: 'f3d0f6cf5df12ff4b66c00d0a8be0f5b5bbb0177'
review_loop_iteration: 0
context:
  - 'docs/runbooks/current-change-validation.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** `ConversationContractCompatibility` hardcodes `"1.0.0"` for `Contracts` and `Client`, requires exact equality (`requested == activeVersion`), and recognizes only `"0.9.0"` as deprecated. Shipped `2.x` packages that retain wire schema `v1`—including audited `2.1.0 / wire-v1`—therefore evaluate as `unsupported`.

**Approach:** Replace exact-string matching with per-artifact (`Contracts`, `Client`), per-schema (`v1`) semantic-version range evaluation bound to owner-approved ranges, and resolve `ConversationContractCompatibility.Current` from the stamped assembly informational version with `"2.3.0"` fallback. Align the FR81 policy, public discovery examples, and tests, then verify all boundaries, `2.1.0 / wire-v1`, and an unknown wire schema by packing and installing real `.nupkg` artifacts into an isolated consumer.

## Boundaries & Constraints

**Always:**
- Evaluate `ContractsPackageVersion` and `ClientPackageVersion` independently per wire schema (`v1`) using SemVer 2.0.0 ordering and severity precedence (`Invalid > Unsupported > Deprecated > Supported`):
  - **Supported:** stable releases `[2.0.0, 3.0.0)` for both `Contracts` and `Client` (explicitly classifying audited **`2.1.0 / wire-v1` as `supported`**).
  - **Deprecated:** stable releases `[1.0.0, 2.0.0)` for both `Contracts` and `Client` (the `net10.0` `1.x` line, returning `upgrade-to-active-v1`).
  - **Unsupported:** `< 1.0.0` (including `0.9.0`), `>= 3.0.0`, and all pre-release versions (e.g., `2.2.4-story93.1`, `2.0.0-alpha.1`, `1.5.0-rc.1`).
  - **Build metadata (`+sha`):** ignored for precedence per SemVer 2.0.0 (`2.3.0+abc` evaluates identically to `2.3.0`; `1.6.0+abc` to `1.6.0`).
- Resolve `ConversationContractCompatibility.Current` `ContractsPackage.Version` and `ClientPackage.Version` from `AssemblyInformationalVersionAttribute` (stripped of `+metadata`) when stamped with a supported stable `v1` version (`[2.0.0, 3.0.0)`, no pre-release), falling back to `"2.3.0"` in unversioned (`1.0.0`) or non-supported builds.
- Preserve closed statuses (`supported`, `deprecated`, `unsupported`, `invalid`), typed errors (`schema_version_unsupported` / `versioning` / `use-supported-version`), bounded remediations, and content-safe diagnostics (no raw input echoes).
- Record the owner-approved policy update in `docs/release-evidence/contract-compatibility-policy.md` and align `docs/integration-guide.md` and `src/Hexalith.Conversations.Contracts/README.md`.
- Verify supported boundaries, deprecated versions, lower/upper unsupported boundaries, `2.1.0 / wire-v1`, pre-releases, and unknown wire schema `"2"` by packing and installing real `.nupkg` artifacts into a clean isolated consumer.

**Never:**
- Alter frozen public CLR signatures (`public-contract-shape-bounded-read-v4.json`, `client-public-api-baseline-v1.json`), add `.cs` files to `src/Hexalith.Conversations.Client/` (8-file inventory), or change `AssemblyVersion` from `1.0.0.0`.
- Report source builds or sample edits as installed-package compatibility proof, or weaken/skip existing assertions.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output | Error Handling |
|---|---|---|---|
| Supported bounds | Wire `v1` + `2.0.0`, `2.1.0`, `2.3.0`, `2.99.99`, or `2.3.0+abc` (`Contracts`/`Client`) | `Supported`, empty `Remediations`, `Error == null` | N/A |
| Audited `2.1.0 / wire-v1` | Wire `v1` + `2.1.0` `Contracts` and/or `Client` (installed `2.1.0` artifacts + direct evaluation) | `Supported`, empty `Remediations`, `Error == null` | N/A |
| Deprecated bounds | Wire `v1` + `1.0.0`, `1.6.0`, `1.99.99`, or `1.6.0+abc` | `Deprecated`, `Error == null`, `upgrade-to-active-v1` | Safe diagnostics only |
| Unsupported lower/upper | Wire `v1` + `0.9.0`, `0.99.99`, `3.0.0`, or `3.1.0` per artifact | `Unsupported`, `schema_version_unsupported`, `use-supported-v1-package` | `unsupported_package_version`, no echo |
| Pre-release versions | Wire `v1` + `2.0.0-alpha.1`, `2.2.4-story93.1`, `2.3.1-preview.1`, `1.5.0-rc.1`, `2.3.0-rc.1+sha` | `Unsupported`, `schema_version_unsupported`, `use-supported-v1-package` | `unsupported_package_version`, no echo |
| Unknown wire schema | Command/projection/event schema `"2"` + `2.3.0` packages | `Unsupported`, `schema_version_unsupported`, `use-supported-v1-package` | `unsupported_schema_version`, no echo |
| Mixed severities | E.g., `Contracts=2.3.0` + `Client=1.6.0` (`Deprecated`), `Client=3.0.0` (`Unsupported`), `Client="latest"` (`Invalid`) | Highest severity wins (`Invalid > Unsupported > Deprecated > Supported`) | Failing field key(s) only |
| Malformed input | `""`, `"1"`, `"1.0"`, `"latest"`, `"02.0.0"`, schema `"0"`/`"-1"`/`"latest"` | `Invalid`, `schema_version_unsupported`, `send-*` remediation | `invalid_*_required`, no echo |
| `Current` resolution | Stamped `2.x.y+sha` build vs. unversioned `1.0.0` local build | Stamped stable `[2.0.0, 3.0.0)` reports `2.x.y`; unversioned/non-supported falls back to `"2.3.0"` | `AssemblyVersion` stays `1.0.0.0` |
| Isolated consumer | Real packed `.nupkg` artifacts installed in clean local feed/cache (incl. `2.1.0`, `2.3.0`, `1.6.0`, `0.9.0`, `3.0.0`) | Proven via `project.assets.json`; runs full boundary + `2.1.0` + schema `"2"` matrix | Fails on cache leak or mismatch |

</frozen-after-approval>

## Code Map

- `src/Hexalith.Conversations.Contracts/Versioning/ContractCompatibilityMetadata.cs` (`L79-110`, `L352-531`) -- `ContractPackageVersionInfo`, `ConversationContractCompatibility.Current`, `Evaluate`, `EvaluatePackageVersion`; add internal SemVer 2.0.0 parser/range evaluator and assembly-version resolver without changing public CLR signatures.
- `src/Hexalith.Conversations.Client/ConversationClient.cs` (`L249-267`) -- `ValidateCommandSchema`; preserve 8-file client inventory and `client-public-api-baseline-v1.json`.
- `docs/release-evidence/contract-compatibility-policy.md` (`L11-20`, `L52-65`), `docs/integration-guide.md` (`L199-213`), `src/Hexalith.Conversations.Contracts/README.md` (`L5-19`) -- FR81 policy update and public discovery examples reading installed package versions.
- `tests/Hexalith.Conversations.Contracts.Tests/` -- `Versioning/ContractCompatibilityMetadataTest.cs`, `Documentation/ContractCompatibilityPolicyValidationTest.cs`, `Documentation/IntegrationGuideValidationTest.cs`, `Documentation/IntegrationGuideWorkflowExampleTest.cs`, `ContractSamples.cs` (`L269-288`), `ContractPackageInventoryTest.cs` (`L115-172` — update pack check to stamp `-p:Version` matching `Current` while verifying packed version evaluates `Supported`).
- `tests/Hexalith.Conversations.Server.Tests/Diagnostics/ConversationOnboardingDiagnosticsServiceTest.cs` (`L262-281`) -- Update deprecated-version input from `"0.9.0"` to `"1.6.0"` (and verify `"0.9.0"` blocks as `Unsupported`).
- `scripts/validate-consumer-package-references.py` (`L20-140`, `L209-254`), `scripts/pack-release-packages.py`, `scripts/validate-built-packages.py`, `tests/tooling/` -- Reuse isolated feed/cache harness to build/pack real `Contracts`/`Client` `.nupkg` artifacts at concrete versions and run the isolated compatibility boundary matrix.

## Tasks & Acceptance

**Execution:**
- [x] `src/Hexalith.Conversations.Contracts/Versioning/ContractCompatibilityMetadata.cs` -- Implement internal SemVer 2.0.0 parsing (supporting `-prerelease` + `+metadata`, rejecting leading-zero numeric segments), per-artifact/per-schema (`v1`) range evaluation (`[2.0.0, 3.0.0)` supported, `[1.0.0, 2.0.0)` deprecated, pre-releases/`<1.0.0`/`>=3.0.0` unsupported), and `Current` resolution from `AssemblyInformationalVersionAttribute` with `"2.3.0"` fallback -- binds discovery to shipped package versions without widening frozen public CLR APIs.
- [x] `docs/release-evidence/contract-compatibility-policy.md`, `docs/integration-guide.md`, & `src/Hexalith.Conversations.Contracts/README.md` -- Record the owner-approved FR81 policy update, per-artifact ranges, explicit `2.1.0 / wire-v1 = supported` disposition, and updated discovery example inspecting installed package versions -- aligns FR81 policy and adopter docs with the resolver.
- [x] `tests/Hexalith.Conversations.Contracts.Tests/` & `tests/Hexalith.Conversations.Server.Tests/Diagnostics/ConversationOnboardingDiagnosticsServiceTest.cs` -- Update policy/guide/sample/inventory/diagnostics tests and add exhaustive unit tests for every I/O matrix row (`2.0.0`/`2.1.0`/`2.3.0`/`2.99.99`, `1.0.0`/`1.6.0`/`1.99.99`, `0.9.0`/`3.0.0`, pre-releases, `+metadata`, mixed severities, unknown schema `"2"`, `Current` resolution) -- proves resolver, policy, and frozen snapshots.
- [x] `scripts/` & `tests/tooling/` -- Add an isolated pack-and-install discovery verifier (reusing `validate-consumer-package-references.py` cache/feed isolation and `project.assets.json` provenance proof) that packs and installs real `Contracts` and `Client` `.nupkg` artifacts (including `2.1.0`, `2.3.0`, deprecated `1.6.0`, unsupported `0.9.0`/`3.0.0`/pre-release) and verifies every supported, deprecated, unsupported, `2.1.0 / wire-v1`, and unknown wire-schema `"2"` case -- proves real installed-package discovery independent of source builds.

**Acceptance Criteria:**
- Given frozen `Contracts`/`Client` snapshots and 8-file client inventory, when `PublicQueryCompatibilityTests`, `PublicContractShapeSnapshotGenerationTest`, `PublicClientApiSnapshotTest`, and `ContractPackageInventoryTest` run, then all pass with zero public CLR drift or `AssemblyVersion` change.
- Given independently packed `Contracts`/`Client` `.nupkg` artifacts installed in an isolated consumer with clean caches, when it evaluates all supported boundaries (`2.0.0`, `2.1.0`, `2.3.0`), deprecated (`1.0.0`, `1.6.0`), unsupported (`0.9.0`, `3.0.0`, pre-releases), and wire schema `"2"`, then `project.assets.json` proves local-feed provenance and every result matches policy.
- Given a package-mapped Release build (`Hexalith.Conversations.slnx`), all maintained `.NET` test projects run individually (`HEXALITH_RUN_APPHOST_BOUNDARY_TESTS=true` for `AppHost.Tests`), `uv run --frozen pytest`, `python3 -m unittest discover -s tests/packaged-client-journey -v`, `scripts/validate-built-packages.py`, and `python3 references/Hexalith.Builds/check.py`, then all exit 0 with zero failures or skips.

## Implementation Notes

- Implemented strict SemVer 2.0.0 parsing/precedence (`TryParseSemanticVersion`, `SemanticVersion`), per-artifact/per-schema (`v1`) range evaluation (`[2.0.0, 3.0.0)` supported stable including audited `2.1.0 / wire-v1`, `[1.0.0, 2.0.0)` deprecated stable, `< 1.0.0` / `>= 3.0.0` / all pre-releases unsupported, `+metadata` ignored), and `ResolveActivePackageVersion` (`AssemblyInformationalVersionAttribute` stripped of `+metadata` with `"2.3.0"` fallback) in `src/Hexalith.Conversations.Contracts/Versioning/ContractCompatibilityMetadata.cs`, preserving frozen CLR snapshots, 8-file client inventory, and `AssemblyVersion 1.0.0.0`.
- Updated FR81 policy (`docs/release-evidence/contract-compatibility-policy.md`), `docs/integration-guide.md`, and `src/Hexalith.Conversations.Contracts/README.md`, aligned unit/policy/guide/sample/inventory/diagnostics tests, and added isolated pack-and-install discovery verifier `scripts/validate-package-compatibility-discovery.py` + `tests/tooling/test_package_compatibility_discovery.py` covering 9 isolated consumers across 8 packed `.nupkg` versions.
- Note: Source-mapped Debug restore of `Contracts.Tests` hit pre-existing `NU1903` from source-only `Hexalith.Builds.Tooling`; all verification ran in package-mapped Release with `NuGetAudit=true` and `NuGetAuditMode=all`.
- Post-review patches (2026-12-01): pinned `<AssemblyVersion>1.0.0.0</AssemblyVersion>` in `Contracts.csproj`/`Client.csproj` and removed synthetic `-p:AssemblyVersion=1.0.0.0` overrides in `validate-package-compatibility-discovery.py`/`PlatformEnrollmentMappingTest.cs`; wired `test_package_compatibility_discovery.py` and `validate-package-compatibility-discovery.py` into `.github/actions/after-unit-tests/action.yml`; resolved `Path(temporary.name).resolve()`, unified exact-set `verify_installed_packages`, and added mixed-severity installed cases (`2.3.0/1.6.0`, `2.3.0/0.9.0`, `3.0.0/2.3.0`); switched `ContractPackageInventoryTest` Release pack to isolated temp `ArtifactsPath` with packed DLL `AssemblyVersion`/`InformationalVersion` verification; decoupled static doc checks from dynamic `Current` (`DefaultActivePackageVersion`) and made `IntegrationGuideWorkflowExampleTest` pre-release-safe; removed dead pre-release comparison helpers and added a 1000 ms regex timeout in `ContractCompatibilityMetadata.cs`; clarified lockstep `Current` resolution in `contract-compatibility-policy.md`; added `ClientPackageVersion` diagnostics and `Client` `AssemblyVersion` tests.
- Final post-patch package-mapped Release verification (2026-12-02): `Hexalith.Conversations.slnx` built with 0 warnings and 0 errors; all 11 maintained `.NET` test projects passed individually with 0 failed and 0 skipped (**3,665/3,665**: Domain 189, Contracts 686, Client 213, Server 2,000, Portable Conformance 308, Conformance 91, DeletionConformance 35, TestSupport 44, Admin.Web 14, IntegrationTests 59, AppHost 26 with `HEXALITH_RUN_APPHOST_BOUNDARY_TESTS=true`); `uv run --frozen pytest` passed (33 passed, 23 subtests); `tests/packaged-client-journey` unit tests passed (12/12); `scripts/validate-built-packages.py` passed; `scripts/validate-package-compatibility-discovery.py` passed (12 isolated installed-package cases across 8 packed versions); `git diff --check` clean.

## Spec Change Log

## Review Triage Log

| Review finding | Verdict and disposition |
| --- | --- |
| Edge 1, `scripts/validate-package-compatibility-discovery.py:121-124` unresolved `candidate_feed` passed to `verify_candidate_packages` on single-version cases | `medium`, patch — `run_matrix` leaves `Path(temporary.name)` unresolved and `validate-consumer-package-references.py:250` does not `.resolve()` `candidate_feed`, failing on symlinked `TMPDIR`. |
| Edge 2, `scripts/validate-package-compatibility-discovery.py:121-124` single-version delegation ignores `expected_versions` keys | `medium`, patch — delegating `len(distinct_versions) == 1` to `verify_candidate_packages` drops exact-set verification against `expected_versions`; unifying all cases on the exact-set check fixes both Edge 1 and Edge 2. |
| Edge 3, `scripts/validate-package-compatibility-discovery.py:287-290` `case "unsupported"` unconditionally asserts both `contractsPackageVersion` and `clientPackageVersion` failed | `medium`, patch — mixed-severity unsupported installed cases fail because the supported package key is absent from `SafeFieldDiagnostics`. |
| Edge 4, `tests/Hexalith.Conversations.Contracts.Tests/ContractPackageInventoryTest.cs:194-196` Release pack uses `--no-build --no-restore` and packs an unstamped `1.0.0` DLL under a `2.3.0` `.nuspec` | `medium`, patch — build and pack into an isolated temp `ArtifactsPath` without `--no-build` so the packed DLL is genuinely stamped and verify `AssemblyVersion == 1.0.0.0`. |
| Edge 5, `tests/Hexalith.Conversations.Contracts.Tests/Documentation/ContractCompatibilityPolicyValidationTest.cs:106-114` checks static policy text against dynamic `Current` version | `medium`, patch — any stamped supported `2.x` build other than `2.3.0` (e.g., `2.4.0`) fails static-doc assertions unless checked against `DefaultActivePackageVersion`. |
| Edge 6, `tests/Hexalith.Conversations.Contracts.Tests/Documentation/IntegrationGuideWorkflowExampleTest.cs:109-111` asserts `Supported`/`Deprecated` on raw `InformationalVersion` | `medium`, patch — pre-release stamped builds evaluate as `Unsupported` and fail the test. |
| Blind 1, `AssemblyVersion` `1.0.0.0` not pinned in MSBuild project files while `release_build.py:62` passes `-p:Version`/`-p:PackageVersion` without `-p:AssemblyVersion` | `high`, patch — pin `<AssemblyVersion>1.0.0.0</AssemblyVersion>` in `Contracts.csproj` and `Client.csproj` and remove synthetic `-p:AssemblyVersion=1.0.0.0` overrides in verifier/tests. |
| Blind 2, `docs/release-evidence/contract-compatibility-policy.md:17` implies `Current.ClientPackage.Version` reads the `Client` assembly directly | `low`, patch — `Contracts` cannot reference `Client` (layer boundary); clarify policy wording that `Current` resolves from the lockstep `Contracts` assembly while mixed installed versions are passed via `ContractsAssemblyMarker`/`ClientAssemblyMarker`. |
| Blind 3, `src/Hexalith.Conversations.Client/ConversationClient.cs` `ValidateCommandSchema` evaluates `Current` instead of raw installed assembly versions | `false`, rejected — `ValidateCommandSchema` validates outgoing command `SchemaVersion` (`v1`); passing raw `InformationalVersion` would break valid `v1` commands on pre-release candidate builds (`2.2.4-story93.1`), and the spec deliberately leaves `ConversationClient.cs` unchanged. |
| Blind 4, `ContractCompatibilityPolicyValidationTest` and `IntegrationGuideValidationTest` fail on stamped `2.x` builds != `2.3.0` | `medium`, patch — verified; shared root cause with Edge 5 (check static docs against `DefaultActivePackageVersion`). |
| Blind 5, `IntegrationGuideWorkflowExampleTest` breaks on pre-release or suffixed builds | `medium`, patch — verified; shared root cause with Edge 6. |
| Blind 6, `ContractPackageInventoryTest` Release pack uses `--no-build` and never inspects packed DLL metadata | `medium`, patch — verified; shared root cause with Edge 4. |
| Blind 7, `Evaluate` passes `SchemaVersion.Current.Value` to `EvaluatePackageVersion` leaving unknown-policy fallback unreachable | `false`, rejected — wire schema `1` is the sole supported wire schema and `EvaluateSchemaVersion` already classifies any schema `> 1` as `Unsupported` with `unsupported_schema_version`; no bad outcome occurs for any input. |
| Blind 8, `ContractCompatibilityMetadata.cs` dead/untested pre-release identifier comparison (`ComparePreReleaseIdentifier`/`IsAsciiDigits`/`<=`/`>`) and missing regex timeout | `low`, patch — direct deletion of ~60 lines of unreachable pre-release precedence code and adding a 1000 ms timeout to `SemanticVersionRegex()`; `int` component overflow is non-everyday and left as-is. |
| Blind 9, `scripts/validate-package-compatibility-discovery.py` unresolved `Path(temporary.name)` and weaker single-version delegation | `medium`, patch — verified; shared root cause with Edge 1 and Edge 2. |
| Blind 10, `DISCOVERY_MATRIX` omits mixed-severity installed cases and `Program.cs` hardcodes dual-field unsupported checks | `medium`, patch — verified; shared root cause with Edge 3. |
| Blind 11, `scripts/validate-package-compatibility-discovery.py` orphaned from validation pipeline and omits `-noAutoResponse` in `pack_contracts_and_client` | `medium`, patch — wire `test_package_compatibility_discovery.py` and `scripts/validate-package-compatibility-discovery.py` into `.github/actions/after-unit-tests/action.yml` and add `-noAutoResponse` during pack. |
| Blind 12, missing tests for `ClientPackageVersion`-only diagnostics, `Client` `AssemblyVersion`, and `Contracts/README.md` range text | `low`, patch — direct test additions in `ConversationOnboardingDiagnosticsServiceTest.cs`, `ContractCompatibilityMetadataTest.cs`, and `ContractCompatibilityPolicyValidationTest.cs`. |
| Blind 13, `sprint-status.yaml` still `in-progress` during `in-review` and spec `Verification` lacks executed counts | `false`, rejected — `step-04-review.md` sets spec `in-review` while `step-05-present.md` transitions `sprint-status.yaml` to `review`; spec-only edits are rejected per review rules. |
| Verification 1, isolated stamped-package verifier not run in any automated verification path, leaving `CreateCurrentMetadata()` assembly-version resolution unverified in CI | `high`, patch — pre-verified gap; wire `test_package_compatibility_discovery.py` and `scripts/validate-package-compatibility-discovery.py` into `.github/actions/after-unit-tests/action.yml` (shared root cause with Blind 11). |
| Verification 2, synthetic `-p:AssemblyVersion=1.0.0.0` in `validate-package-compatibility-discovery.py:92` and `PlatformEnrollmentMappingTest.cs:221` masks `AssemblyVersion` drift under `release_build.py:62` flags | `high`, patch — pre-verified gap; remove synthetic `-p:AssemblyVersion=1.0.0.0` overrides and match `release_build.py:62` (`-p:Version` + `-p:PackageVersion`) after pinning `<AssemblyVersion>1.0.0.0</AssemblyVersion>` in `Contracts.csproj` and `Client.csproj` (shared root cause with Blind 1). |
| Verification Other 1, `Contracts.csproj`/`Client.csproj` do not pin `<AssemblyVersion>1.0.0.0</AssemblyVersion>` | `high`, patch — verified; shared root cause with Blind 1 and Verification 2. |
| Verification Other 2, `ContractCompatibilityPolicyValidationTest.cs:113-114` and `IntegrationGuideValidationTest.cs:143,145` fail on stamped `2.x` builds != `2.3.0` | `medium`, patch — verified; shared root cause with Edge 5 and Blind 4. |
| Verification Other 3, `scripts/validate-package-compatibility-discovery.py:456` unresolved `Path(temporary.name)` fails on symlinked `TMPDIR` | `medium`, patch — verified; shared root cause with Edge 1 and Blind 9. |

## Verification

**Commands:**
- Focused (source-mapped Debug): build & run `Contracts.Tests` (`ContractCompatibilityMetadataTest`, `ContractCompatibilityPolicyValidationTest`, `IntegrationGuideValidationTest`, `IntegrationGuideWorkflowExampleTest`, `PublicQueryCompatibilityTests`, `ContractPackageInventoryTest`) and `Server.Tests` (`ConversationOnboardingDiagnosticsServiceTest`) -- expected: 0 failed, 0 skipped.
- Isolated consumer matrix (package-mapped Release): run the isolated discovery verifier + `scripts/validate-built-packages.py` -- expected: exit 0 from clean local feed/cache.
- Completion (package-mapped Release): `dotnet restore/build Hexalith.Conversations.slnx -m:1`, all maintained `.NET` test projects individually, `uv run --frozen pytest`, `python3 -m unittest discover -s tests/packaged-client-journey -v`, `python3 scripts/validate-built-packages.py`, and `python3 references/Hexalith.Builds/check.py` -- expected: exit 0, 0 failures/skips.
