---
ticket: 4
status: done
type: chore
baseline_revision: "fe303008ca2d548a05f665b3840b5c1724442db7"
title: 'Story 11.4: Restore package qualification and maintainer commands'
v6_key: 11-4-restore-package-qualification-and-maintainer-commands
created: '2026-11-27'
route: dispatch
review_loop_iteration: 0
review: quick
review_source: pinned
lenses_ran:
- quick
context:
- '{project-root}/_bmad-output/initiative-conversations/archive-v6/epic-11-context.md'
- '{project-root}/docs/runbooks/current-change-validation.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

Give release maintainers a clean-checkout path to qualify the fixture and install all five Conversations candidate packages. Ten of the fixture's 17 files differ from checkpoint B, the package smoke installs four packages, the workspace CLI conflicts with the owned producer, and the root tooling command omits maintained tests.

## Boundaries & Constraints

**Always** restore the 17 checkpoint B files, including the original four locks, to byte identity and qualify the current graph through the external overlay and its four successor locks. Keep the catalog drift guard, dependency audits, and Stories 11.1–11.3 evidence. Use the published feed for dependency restores and the candidate feed for the exact five installed packages.

**Scope** covers local build tooling and maintained instructions. Hexalith.CiCd and Builds own shared release workflows and tooling. Release signing, publication, deployment, product dependency upgrades, and submodule changes are outside this story.

| Scenario | Expected behavior |
| --- | --- |
| Overlay and direct catalog disagree | Refuse before restoring, with both selections in the diagnostic. |
| Fixture bytes or file inventory drift | Fail the focused check against the frozen proof. |
| Published and candidate feeds contain the same Conversations ID and version | Restore that ID from the candidate feed. |

</frozen-after-approval>

## Code Map

- `docs/release-evidence/thin-module-fixture-proof-v1.json` identifies checkpoint `aeca17f120aa731d0d47b79b7d1b54fb63144bb8` and gives the 13 authored file and four original lock hashes.
- `tests/compatibility/MinimalModule/` owns the isolated Release adapter, `Framework.props`, `RegisteredCommand.targets`, lock selection, and the seven-case native runner. The pre-`b998a24c` targets show the external project-to-package conversion for the frozen inputs.
- `scripts/validate-built-packages.py` runs packing, payload/symbol validation, and the isolated consumer smoke from `tools/release-packages.json`. The public smoke lacks EventStoreExtensions.
- `pyproject.toml` defines the maintained `tests/tooling` suite. Portable surface checks use actual mapped Release assets.
- `.config/dotnet-tools.json` pins 6.8.5, which fails source and package preparation with `HXW009`. Builds 6.9.1 matches the direct catalog and owned CI producer and prepares both modes. The catalog and overlay select EventStore 5.6.0. The SDK is `11.0.100` in `global.json`.

## Tasks & Acceptance

### Execution

- [x] `tests/fixtures/Hexalith.Conversations.MinimalModule/` — restore the frozen bytes from checkpoint B.
- [x] `tests/compatibility/MinimalModule/{Framework.props,RegisteredCommand.targets,locks/package/,README.md}` — adapt the frozen project references and package metadata externally to net11.0 and the direct catalog. Regenerate the successor locks with NuGet and document reproducible qualification.
- [x] `tests/tooling/test_minimal_module_compatibility_overlay.py` — assert exact fixture inventory/hashes, external lock selection, resolved package references, and drift rejection.
- [x] `scripts/validate-consumer-package-references.py` and `tests/tooling/test_package_contract.py` — include EventStoreExtensions in the package-only smoke. Pin all five candidate IDs to the candidate feed and exact version, and cover that mapping.
- [x] `.config/dotnet-tools.json` — align the local manifest with the published 6.9.1 producer.
- [x] `package.json`, `README.md`, `module/{README.md,platform-handoff.md}`, and `docs/runbooks/current-change-validation.md` — wire `npm test` to locked pytest discovery and document the current mapping and build prerequisites. Retire the stale release-plan alias and legacy release description following the CiCd transfer.
- [x] This spec and `_bmad-output/initiative-conversations/archive-v6/sprint-status.yaml` — record commands, exact inputs, counts, and failures or blockers. Apply the owned lifecycle transition after validation and review.

### Acceptance criteria

- Given a fresh checkout with the direct Builds catalog, when NuGet restores the external fixture graph from nuget.org into one empty package and HTTP cache and then restores in locked mode into a second empty cache, then all four successor locks match byte-for-byte, the Release fixture and AppHost build, the runner passes all seven named assertions, and the 17 fixture files match checkpoint B.
- Given a producer-mapped Release build, when `python3 scripts/validate-built-packages.py` runs, then five candidate packages and their symbol archives validate and the independent, empty-cache consumers restore, compile, and exercise all five candidate packages.
- Given a fresh checkout with only direct submodules, when a maintainer follows the documented mapped restore, build, and focused native test, then the producer selects Debug and `PublicQueryCompatibilityTests` passes on `net11.0`. Given the documented Release prerequisites, when `npm test` runs, then it executes the full maintained tooling suite.

### Review Findings

- [x] [Review][Patch] Strip missing ambient MSBuild/NuGet environment variables (`CustomAfterMicrosoftCommonTargets`, `RestoreSources`, `RestoreAdditionalProjectSources`, `RestoreConfigFile`, `RestoreLockedMode`, `RestorePackagesWithLockFile`, `ManagePackageVersionsCentrally`, `DirectoryPackagesPropsPath`, `NUGET_SCRATCH`, `NUGET_PLUGINS_CACHE_PATH`) in `isolated_consumer_environment()` [scripts/validate-consumer-package-references.py:209]
- [x] [Review][Patch] Add negative unit tests for all four `verify_candidate_packages()` refusal branches (extra `packageFolders`, non-candidate `source`, wrong version/type/path, missing candidate package) [tests/tooling/test_package_contract.py:226]
- [x] [Review][Patch] Align runbook Python prerequisite to 3.12+ (matching mandatory `references/Hexalith.Builds/check.py`) and switch `mapped()` from heredoc `python3 -` to `python3 -c` so child commands preserve caller stdin [docs/runbooks/current-change-validation.md:47]
- [x] [Review][Patch] Resolve `candidate_feed` with `.resolve()` before comparing against `.nupkg.metadata` `source` in `verify_candidate_packages()` [scripts/validate-consumer-package-references.py:249]
- [x] [Review][Patch] Add negative unit test verifying `package_version()` rejects invalid SemVer strings via `validate_semver()` [tests/tooling/test_package_contract.py:184]
- [x] [Review][Patch] Detect symlinked `bin`/`obj` directories before pruning them in `verify_frozen_fixture()` and cover symlink injection in `test_frozen_fixture_rejects_byte_and_inventory_drift()` [tests/tooling/test_minimal_module_frozen_fixture.py:33]
- [x] [Review][Patch] Add `if __name__ == "__main__": unittest.main()` to `test_minimal_module_frozen_fixture.py` so direct `python3` execution runs the suite [tests/tooling/test_minimal_module_frozen_fixture.py:74]
- [x] [Review][Patch] Resolve `root = Path(temporary).resolve()` in `test_consumer_entry_point_restores_from_candidate_feed_into_two_empty_caches` to prevent symlinked `TMPDIR` mismatches [tests/tooling/test_package_contract.py:228]
- [x] [Review][Patch] Resolve `BUILDS_ROOT / "Props/Directory.Packages.props"` when asserting equality against resolved `DirectoryPackagesPropsPath` [tests/tooling/test_minimal_module_compatibility_overlay.py:114]
- [x] [Review][Patch] Remove broken `commitlint` script and dead `semantic-release` override from `package.json` [package.json:9] — already resolved by the root npm manifest removal in `cad112d45ee4c5da1d8da2b3a3c8e4320ed599e4`.
- [x] [Review][Patch] Add a Story 11.4 section heading above its deferral entry in `deferred-work.md` so it is not attributed to Story 12.3 [_bmad-output/implementation-artifacts/deferred-work.md:1625]

#### Rejected

- **Spec frontmatter `status: 'done'` vs `sprint-status.yaml` `review` and `review_loop_iteration: 0` (`acceptance-auditor`, `blind-hunter`):** rejected — fix edits the spec under review (`sprint-status.yaml` accurately remains `review` until review completes).
- **Spec Code Map / Execution checklist omits `test_minimal_module_frozen_fixture.py`, `MinimalModuleAuthoringCostBaselineValidationTest.cs`, and `epic-11-context.md` (`acceptance-auditor`, `blind-hunter`):** rejected — fix edits the spec under review.
- **No CI check guards the four frozen checkpoint-B `packages.lock.json` files (`blind-hunter`):** `false` — `AGENTS.md` (Hexalith.CiCd policy) forbids story-evidence checks in module CI; BH11 intentionally split frozen-proof verification into local `npm test` / focused tooling discovery while keeping `after-unit-tests` on product/compatibility checks.
- **Byte-rehash cached `.nupkg` and assert `.nuget/packages` absent in `validate_consumer()` (`blind-hunter`):** `false` / `low` — `main()` guarantees a brand-new `TemporaryDirectory` or non-existent `--work-directory`, so a pre-populated cache is unreachable via `main()`, and adding byte-rehash checks adds complexity for an undemonstrated defect.
- **`dotnet restore` lacks `-warnaserror` and `NU1901;NU1902` alignment (`blind-hunter`):** `false` — `dotnet build --no-restore -warnaserror` replays NuGet restore warnings from `obj/project.assets.json` as build errors, and standalone consumers intentionally run stricter without `Directory.Packages.props`.
- **`TestingConsumer` lacks `-failSkips` and functional API assertion (`blind-hunter`):** `false` — `PackageSmokeTests` has one unconditional `[Fact]` that cannot skip, and `TestingConsumer` smoke behavior is unchanged from baseline.
- **`RegisteredCommand.targets` global-property overrides, project-name guard, target execution coverage, flat dict overwrite, and minor untested refusal branches (`blind-hunter`):** `false` / `low` — empirically verified `test_static_restore_graph_contains_only_fixture_projects_and_eventstore_packages` runs `MinimalModuleCompatibilitySelectPackages` across the fixture solution; package-mode graph contains only the 4 fixture projects; each EventStore package is directly referenced by only one fixture project; global `-p:` override is standard MSBuild behavior.
- **Unexpected empty directories not tracked in `verify_frozen_fixture()` (`blind-hunter`):** `low` — unlikely in everyday use (Git does not track empty directories) and adding directory-set tracking adds complexity.
- **`tests/compatibility/MinimalModule/README.md` uncleaned env vars and `HEAD` lock comparison (`blind-hunter`):** `false` — lines 21–22 explicitly specify a disposable checkout in a fresh Bash session, and lines 63/67/69 pass `--packages` and `-p:RestorePackagesPath` explicitly.
- **`.nupkg.metadata` missing/null `source` raises `KeyError`/`TypeError` instead of `ValueError` (`edge-case-hunter`):** `false` — NuGet always emits a string `source` for restored packages, and `main()` already catches `Exception` and exits 1 with a concise error.
- **Solution restore with `RestoreUseStaticGraphEvaluation=true` skips `MinimalModuleCompatibilitySelectPackages` (`edge-case-hunter`):** `false` — empirically disproved: running `dotnet msbuild Hexalith.Conversations.MinimalModule.slnx -t:GenerateRestoreGraphFile -p:RestoreUseStaticGraphEvaluation=true` against a drifted catalog still triggers `RegisteredCommand.targets(35,5)` error and exits 1 with no drifted entries written.
- **`assert_catalog_refused` bare `else:` without explicit `elif` or removal assertion (`edge-case-hunter`):** `low` — unlikely in everyday use (only 3 literal callers directly above it, and an unremoved XML entry already fails the expected-diagnostic assertion) and fixing adds extra branches/guards.

## Implementation Notes

- Restored the ten drifted paths to checkpoint B `aeca17f120aa731d0d47b79b7d1b54fb63144bb8`. The focused check verifies the frozen proof's SHA-256 `01e384e6578d57e09d78e686a4cf6420123c0fbc69419f29946e6235d2fef0c3`, the exact fixture inventory, and all 17 hashes listed by that proof. It checks modified, missing, and extra files as refusal cases.
- The isolated overlay uses SDK `11.0.100`, the direct Builds catalog at `91cb7cba990ffdf82930f9bf8cb68aef41baba76`, target `net11.0`, and EventStore `5.6.0`. The frozen AppHost SDK is `13.6.1`. The current catalog selects Aspire hosting `17.0.0`, Toolkit Dapr hosting `17.0.0-preview.1.261120-0454`, Microsoft.NET.Test.Sdk `18.12.0`, and xUnit `4.0.3`.
- NuGet regenerated all four successor locks using the [published-feed commands](../../../../../tests/compatibility/MinimalModule/README.md#regenerate-and-verify-the-successor-locks). The initial `--force-evaluate` and the second `--locked-mode --force` restores used independent empty package and HTTP caches. The regenerated bytes equal the four files already at the baseline. The Release fixture and AppHost built with zero warnings or errors, and `python3 tests/compatibility/MinimalModule/run_compatibility.py` passed 7/7.

| Successor lock | Resolved packages | SHA-256 |
| --- | ---: | --- |
| AppHost | 111 | `662611a82ed422f068775ad6ff951555584ea5ac1bb9af3b153405fc68263fe6` |
| Contracts | 3 | `68c870269d653049106743e270db1bc46146a05d3e4247238cb5aee1ccb46020` |
| Server | 63 | `e026f0658a947fbed2d183bd60cfe8044554a7b4a7a6c5e894414f8f8fc6b33a` |
| Tests | 90 | `75c38dc0eac31b6a5ad891bfcbd5384290bab9960067ee05a09270b2758169cc` |

- The focused tooling run, `run-with-temp uv run --frozen pytest tests/tooling/test_minimal_module_compatibility_overlay.py tests/tooling/test_package_contract.py`, passed 19/19. The duplicate-feed test restored all five candidate IDs from the candidate feed and the dependency under the published feed's wildcard mapping, then verified the selected package bytes. The catalog fault used `dotnet restore --locked-mode` and reported the overlay version and mutated catalog version before writing restore assets.
- The [clean-checkout commands](../../../../../docs/runbooks/current-change-validation.md#mapped-build-and-tests) ran with the published CLI `6.9.1+91cb7cba990ffdf82930f9bf8cb68aef41baba76` and the root-declared submodules at their pinned commits. Source mode selected Debug and passed `PublicQueryCompatibilityTests` 1/1. Package mode selected Release and restored and built `Hexalith.Conversations.slnx` with zero warnings or errors. Each command inherited the complete producer JSON environment.
- The local exploratory command `dotnet restore tests/compatibility/MinimalModule/Hexalith.Conversations.MinimalModule.Compatibility.csproj -m:1` with the plain package mapping returned `HXW006`. The shared CI adapter requires managed authority bound to committed fixture bytes. Both shared managed preparation routes require a clean committed module tree. The documented local fixture build uses the standalone external overlay, and CI retains its managed adapter.
- Under the Release package mapping, `python3 scripts/validate-built-packages.py` validated five `1.0.0` package/symbol pairs. The two independent empty-cache consumers restored and compiled with zero warnings or errors. The public consumer loaded four candidate assemblies and exercised `ConversationsCatalogAdapters.Create()`. The Testing consumer's native assertion passed 1/1.
- Under the same Release mapping, `npm test` ran locked pytest 9.1.1 with Python 3.13.13 and passed 24/24, including the real SDK portable-surface checks.
- The first full Contracts run exposed `SM2_SOURCE_INVENTORY_DRIFT` because the native guard still pinned the intervening `b998a24c36ee409f717a41033e98c47fcbc8d6ce` source. The guard now checks the live fixture against checkpoint B and continues to verify the historical measurement against checkpoint C. Rebuilding and rerunning the entire mapped Release Contracts project passed 639/639.
- `pwsh -File tests/install-playwright.ps1` defaults to Debug and produced `HXW006` under the Release mapping. The documented Release invocation, `pwsh -File tests/install-playwright.ps1 -Configuration Release -SkipBuild`, succeeded and the native Admin Web project passed 14/14.

## Product Owner acceptance — 2026-12-06

Decision: Story 11.4 is done on Conversations v2.4.3 (`e6789b314c6f96cff462ef9a2ada7570b6e22154`), Platform v2.18.4 (`b4a9cda7a760929b3f7bb27e91c775158b35ae10`), and Builds v6.15.2 (`0ac0eaa59ac82b3dc823741419bc22c7f9dc4bf7`). The [v2.4.3 reassessment](../epic-thin-module-authoring-proof-retrospective.md#v243-reassessment--2026-12-06) and [exact-commit CI](https://github.com/Hexalith/Hexalith.Conversations/actions/runs/47633890414/job/146032431971) satisfy the acceptance checks.

- The two audited, isolated fixture restores reproduced all four successor locks and preserved all 17 checkpoint B files. The Release fixture and AppHost built, the seven native assertions passed, and the overlay and frozen-fixture checks passed.
- The managed qualification verified all five package and symbol pairs and both isolated package-only consumers. It also passed all 13 installed-package discovery cases.
- The documented mapped Debug path passed `PublicQueryCompatibilityTests` on `net11.0`. The mapped Release build passed, and the maintained `uv run --frozen pytest -p no:cacheprovider` command passed all 37 tests. It replaces `npm test` as recorded below.

## Spec Change Log

- The original qualification used Builds `6.9.1` and EventStore `5.6.0`.
  The December 5 reviewed candidate aligned the local tool and the owned CI
  producer at Builds `6.13.1` and qualified the EventStore `5.8.0` overlay.
- The root npm manifest and lock were retired in
  `cad112d45ee4c5da1d8da2b3a3c8e4320ed599e4`. Commit
  `c00958dd5e72115c75e57282ef5d7eba22cb55aa` documented the maintained
  successor command, `uv run --frozen pytest`. That command now represents the
  tooling-suite criterion. The historical `npm test` results below record
  the original implementation, not a required npm installation.

## Review Triage Log

| Finding | Verdict and route | Evidence |
| --- | --- | --- |
| BH1: Ambient EventStore version | medium · patch | The catalog probe strips the override while the fixture can still evaluate it. The global override probe passed the guard with an unqualified version. |
| BH2: Static restore graph | medium · patch | Static graph discovery observes the restored source references before the conversion target runs. The probe listed six EventStore projects. |
| BH3: Partial catalog drift | low · patch | The direct catalog probe can find other EventStore entries after removing an ID needed by this fixture. Check the evaluated entries for the fixture's package references. |
| BH4: Ambient fallback cache | medium · patch | A fresh candidate cache stayed empty while NuGet successfully restored from the warmed published fallback. |
| BH5: Repository-contained consumer workspace | medium · defer | A caller-selected descendant inherits the module's build configuration. The same behavior exists at baseline. The default workspace is outside the repository. |
| BH6: Assembly prefix assertion | low · patch | A sibling assembly would satisfy the prefix check. Assert the exact assembly for each of the four public references. |
| BH7: Routine lock qualification | low · patch | The documented checksum captures the state after regeneration. Add a comparison with the committed locks for routine qualification. |
| BH8: Managed CI run pending | false · rejected | The implementation notes already record the precise HXW006 observation and the committed-tree condition. Standalone overlay qualification and mapped solution verification are the agreed acceptance checks. |
| BH9: Release-plan owner disposition | low · patch | The legacy command is gone. Cite the repository's recorded CiCd transfer and deletion in the maintainer instructions. |
| BH10: AppHost opt-in command | low · patch | The standard native command skips the live AppHost assertion. Document the exact opt-in used to complete that lane. |
| BH11: Historical proof check in CI | medium · patch | The existing after-unit-tests action discovers the entire overlay test module. Move the proof digest and its mutation tests to the maintained local tooling discovery. |
| EC1: Ambient restore package path | medium · patch | An inherited `RestorePackagesPath` overrides `NUGET_PACKAGES`. The warmed published cache survived a successful restore without the candidate cache being populated. |
| EC2: Ambient path in fixture commands | low · patch | The two documented restores use environment variables that lose precedence to `RestorePackagesPath`. Pass the cache path explicitly. |
| EC3: Effective fixture version | medium · patch | The direct probe and the actual fixture version disagree when an override is set. Same cause as BH1. |
| EC4: Static graph timing | medium · patch | A real static restore walked an EventStore-shaped project that ordinary restore excluded. Same cause as BH2. |
| VG1: Default catalog discovery | low · patch | Both automated graph checks supply the root explicitly. Removing the fallback left zero catalog items on the documented standalone path. |
| VG2: Per-consumer cache isolation | medium · patch | The existing tests never observe both cache paths through the entry point, so a shared cache would still pass. |
| Quick: Unrelated Builds and CI in cumulative diff | false · rejected as a story change | The baseline comparison includes intervening history and the maintainer's separately staged Builds change. The latter would cause `HXW009` if included. The approved change excludes it and does not edit `.github` or `.gitmodules`. |
| Quick: Ambient Builds root in the fixture procedure | medium · patch | `Framework.props` and `CatalogVersion.proj` both honor a nonempty `HexalithBuildsRoot`. Set the direct checkout explicitly in the local command without changing the managed CI overlay. |
| Quick: Moved Epic 11 context links | low · defer | The migration left relative links in the pre-existing compiled context pointing to absent paths. The original targets still exist, and the story verification uses the current runbook directly. |
| Quick resume: Before-Common MSBuild imports | medium · patch | The pinned SDK imports both caller-supplied paths even with `-noAutoResponse`. A standalone project probe observed both imports. Strip the two environment properties in the isolated consumer. |
| Quick resume: Ambient NuGet audit severity | medium · patch | The same SDK probe kept `NuGetAuditLevel=critical` despite enabling audit of all dependencies. Pin the default low-or-higher threshold in both restore procedures. |
| Quick resume: Dapr prerequisites | low · patch | The live gateway fixture requires placement and scheduler, and a previous integration run failed on unreachable placement. Document the required services and the test harness's port order. |
| Quick resume: Disposable candidate citation | low · rejected as a plan-only finding | The transcript does contain copied files outside the cited temporary commit. It establishes no product defect, and this review verifies the actual published revision separately. |

## Verification

- Use `run-with-temp` for clean-checkout qualification. Pass the producer's JSON environment to each mapped restore, build, and test command.
- Run `python3 tests/compatibility/MinimalModule/run_compatibility.py`, `python3 scripts/validate-built-packages.py`, `uv run --frozen pytest`, and `git diff --check`. Retain fixture and lock hashes with the results.
- Build `Hexalith.Conversations.slnx` and run each maintained native test project individually in the producer-selected configuration, including integration projects, before marking the story done.

The mapped Release solution rebuilt with zero warnings and errors after the
Contracts guard correction. The final `npm test` run passed 24/24 after the
feed-mapping test confirmed that an additional Conversations-named dependency
also uses the published feed. `git diff --check` passed. The disposable jobs
retained transcripts, including the 17 fixture hashes and the four successor
lock hashes, in the workspace's `.artifacts/story-11.4-*.log` files.

Each maintained project ran with the package mapping, `dotnet test --project
<project.csproj> --no-build --no-restore --stop-on-fail off`, on net11.0.
Totals use the successful full Contracts rerun. The standard AppHost run
passed 25 and skipped its locally opt-in live boundary case. A second
direct-submodule checkout restored and built the Release AppHost test project
under the package mapping. With `HEXALITH_RUN_APPHOST_BOUNDARY_TESTS=true`,
the built test assembly passed 1/1 using
`-method Hexalith.Conversations.AppHost.Tests.ConversationsAppHostRuntimeBoundaryTest.RetainedAppHostShouldRefuseCommandsWithoutCatalogAuthority -noLogo -failSkips`.

| Project suffix | Passed | Failed | Skipped |
| --- | ---: | ---: | ---: |
| Admin.Web.Tests | 14 | 0 | 0 |
| AppHost.Tests | 26 | 0 | 0 |
| Client.Tests | 76 | 0 | 0 |
| Conformance.Portable.Tests | 308 | 0 | 0 |
| Conformance.Tests | 91 | 0 | 0 |
| Contracts.Tests | 639 | 0 | 0 |
| DeletionConformance.Tests | 35 | 0 | 0 |
| IntegrationTests | 59 | 0 | 0 |
| Server.Tests | 1816 | 0 | 0 |
| TestSupport.Tests | 44 | 0 | 0 |
| Tests | 189 | 0 | 0 |
| Total | 3297 | 0 | 0 |

### Post-review rerun

Both disposable reruns exited 0. The fixture run repeated the two audited
published-feed restores, matched the four checked-in successor locks and all
17 frozen hashes, built Release with zero warnings or errors, and passed 7/7
native assertions and 9/9 overlay and frozen-fixture checks. The static restore
graph contained exactly the four fixture projects. The effective-version and
missing-catalog-entry tests refused restore before writing assets.

The direct-submodule workspace repeated the mapped Debug focused test (1/1),
the Release solution build (zero warnings or errors), all five package and
symbol checks, and both isolated installed consumers. Package cache and feed
collision coverage ran under `npm test` (27/27). All 11 Release test projects
ran individually with the live AppHost boundary enabled. The final run matched
the table above with 3,297 passes, zero failures, and zero skips.
`python3 scripts/check-root-submodules.py --repository .` and
`git diff --check` passed.

Local transcripts are `.artifacts/story-11.4-fixture-post-review.log` and
`.artifacts/story-11.4-mapped-post-review.log`.

### Remaining review patches

- On checkout `d5b94b6792f929338e872ba10acac604080896af`, with the direct
  Builds commit `f484b4f1f0b0c614ceca920e11a34cc46b4f9a51`, SDK
  `11.0.100`, and EventStore `5.8.0`, the published-feed procedure repeated
  both audited restores in separate empty caches. All four successor locks
  matched their checked-in bytes after the second restore. The fixture and
  AppHost built in Release without warnings or errors, the runner passed 7/7,
  and every frozen fixture hash matched checkpoint B. The four successor
  lock hashes and 17 frozen fixture hashes are in
  `.artifacts/story-11.4-review-patches-fixture.log`.
- `run-with-temp uv run --frozen pytest tests/tooling/test_package_contract.py tests/tooling/test_minimal_module_compatibility_overlay.py tests/tooling/test_minimal_module_frozen_fixture.py`
  passed 26/26, including the negative provenance and SemVer tests. The
  duplicate-feed restore test also passed with a symlinked `TMPDIR`.
  Direct execution of `python3 tests/tooling/test_minimal_module_frozen_fixture.py`
  passed 2/2. A piped command verified that the runbook's `mapped()` wrapper
  applies the producer environment and preserves caller stdin.
- In the direct-submodule checkout, Builds CLI `6.13.1` prepared source
  mode, the Debug Contracts project built with zero warnings and errors,
  and `PublicQueryCompatibilityTests` passed 1/1 on net11.0.
  `dotnet tool run hexalith-module -- prepare-build --manifest module/hexalith.module-manifest.v2.json --mode package --workspace "$TMPDIR/package-mapping" --output json`
  exited 2 with `HXW011` because the pinned Platform commit
  `96254731bb8f13cd984e4347f37822157ae4aa4c` has no exact `v<SemVer>`
  release tag. The mapped Release build, five-package qualification, full
  tooling suite, and all-project native rerun remain blocked. The transcript
  is `.artifacts/story-11.4-resume-mapped.log`.
- The isolated source-mapped AppHost started. Its `security` (Keycloak)
  resource exited 1, leaving `conversations` waiting. The readiness check
  `aspire wait conversations --status up --timeout 45` exited 17. Resource
  inspection and successful AppHost shutdown are recorded in
  `.artifacts/story-11.4-resume-apphost-aligned.log`. This was a source-mode
  baseline check, not the Release AppHost acceptance test.

### Resume verification (2026-12-04)

- The root README links to the maintained validation commands. The
  [fixture procedure](../../../../../tests/compatibility/MinimalModule/README.md#regenerate-and-verify-the-successor-locks)
  explicitly selects nuget.org even when ambient restore sources are set, and
  serializes MSBuild to avoid an observed `MSB3101` cache-write collision.
  The updated commands completed both audited empty-cache restores, matched
  all four checked-in successor locks and 17 frozen fixture files, built
  Release without warnings or errors, and passed all seven native fixture
  assertions and nine overlay and frozen checks. The transcript is
  `.artifacts/story-11.4-dispatch-fixture-final.log`.
- Focused tooling passed 26/26, additional discovery and submodule tooling
  passed 9/9, and the mapped Debug query compatibility check passed 1/1 on
  net11.0. See the `.artifacts/story-11.4-dispatch-*.log` transcripts.
- `dotnet tool run hexalith-module -- prepare-build --manifest module/hexalith.module-manifest.v2.json --mode package --workspace "$TMPDIR/package-mapping" --output json`
  exited 2 with `HXW011` in the disposable checkout at the committed direct
  pins. None of the 193 published Platform tags pointed to
  `96254731bb8f13cd984e4347f37822157ae4aa4c`. The same command in the working
  checkout exited 2 with `HXW009` because the committed and independently
  staged Builds gitlinks differ. The staged gitlink was preserved. The mapped
  Release build, full tooling and native suites, and five-package
  qualification still need to run against an approved, tagged Platform pin.

### Approved Platform-pin follow-up (2026-12-04)

The maintainer approved updating the Conversations Platform reference only.
Platform `v2.18.1` resolves to `aef3f2c9888a7fdce3bc801a4362418abb7cb64c`,
descends from the previous pin, and selects the same committed Builds
`f484b4f1f0b0c614ceca920e11a34cc46b4f9a51` catalog. The independently staged
Builds change was preserved. The Platform update is an unstaged gitlink
change in the maintainer checkout.

Builds CLI `6.13.1` prepared the Release package mapping without diagnostics
using the new Platform pin in disposable candidate
`ebdc0034351f9ad35e3a11c24a84082ca4816eee`. The real checkout is not the
qualification checkout because of the independently staged Builds change.

The mapped Release solution built without warnings or errors. Five package
and symbol pairs at `1.0.0` and both isolated package consumers passed, as did
the full tooling suite (37/37). The first Contracts run detected stale links
to the PRD and architecture after the BMad migration. The two links were
corrected in [Responsibility Boundaries](../../../../../docs/responsibility-boundaries.md),
and the full Contracts rerun passed 695/695 in disposable candidate
`cc7fe26e9445d17b244dd043c5ffdac9a5baae7e`. Transcripts are under
`.artifacts/story-11.4-platform-qualification-kggbZB/` and
`.artifacts/story-11.4-platform-qualification-wTlKbt/`.

The first IntegrationTests run could not reach Dapr placement on
`127.0.0.1:50005`. A temporary Dapr 1.19.1 placement process bound to
loopback restored the prerequisite without touching existing containers.
The unfiltered integration rerun passed 59/59 in disposable candidate
`89c27a87f97cbb82bdce4a678308a92814491c87`, and the temporary process shut
down. Across the 11 native projects, using the full Contracts and
Integration reruns, 3,704 tests passed with no failures or skips. This
includes the live AppHost case. The integration transcript is under
`.artifacts/story-11.4-platform-qualification-i8WunF/`.

The final fixture recipe pins the direct Builds checkout for restore, build,
and the overlay check. With an invalid ambient `HexalithBuildsRoot`, the
documented procedure completed both audited restores, matched all four locks,
built Release without warnings or errors, and passed 7/7 native assertions and
9/9 overlay and frozen checks. See `.artifacts/story-11.4-dispatch-builds-root-final.log`.

The quick review is complete. The moved links in the pre-existing compiled
Epic 11 context were deferred. The independently staged Builds change was
excluded from this story's publication scope.

### Build verification (2026-12-05)

- A clean direct-submodule checkout of
  `52e26bef2d4b8493afde8f126b7bfba129d73514` passed the mapped Debug
  compatibility check (1/1) and the mapped Release solution build with no
  warnings or errors. All 11 Release test projects ran individually with
  `dotnet test --project <project> --no-build --no-restore --stop-on-fail off`.
  The total was 3,704 passed, 0 failed, 0 skipped, including 59 integration
  tests and the opted-in live AppHost check.
- A second disposable checkout of that same revision applied the four-file
  tooling and documentation review patch from
  `.artifacts/story-11.4-build-review-eN3z8N/patched/review.patch`
  (SHA-256 `19bbc042d3cf146137e3d91652c94fa00ac1995187ecb63842e4fbfae5e7ab0a`).
  No product or native test sources changed. The mapped Release solution
  rebuilt cleanly. `python3 scripts/validate-built-packages.py` qualified all
  five package and symbol pairs and both isolated consumers.
  `uv run --frozen pytest` passed 37/37. The patched fixture procedure
  overrode an ambient `NuGetAuditLevel=critical`, matched all four successor
  locks and 17 frozen fixture files, built Release without warnings or
  errors, and passed all seven native fixture assertions and nine overlay and
  frozen-fixture checks.
- Logs and the 21 fixture and lock hashes are under
  `.artifacts/story-11.4-build-review-eN3z8N/`. `git diff --check` passed.

### Post-sync qualification (2026-12-05)

- Conversations `e5e304b9e50b771980c59ad05cde07e21609e34a` supplies the
  EventStore `6.0.0` overlay, Aspire `17.0.1` alignment and four refreshed
  successor locks. The follow-up aligns the local tool to Builds
  `6.15.1+2e144992d41844c50959b2de8ed8eb58ce390c00` and updates the live
  AppHost test's exact 404 detail for EventStore's message-ID-only status
  lookup. The admission refusal and persisted-absence checks are unchanged.
  The approved Platform pin remains
  `aef3f2c9888a7fdce3bc801a4362418abb7cb64c` (v2.18.1).
- The disposable checkout applied the four-file follow-up patch with SHA-256
  `e9f127a12ee2362ad1ad0a4f0c6918ca43a486801959245c1d3e5a596adf73a9`.
  Mapped Debug built and passed the focused query test (1/1). Mapped Release
  built without warnings or errors. Five package and symbol pairs and both
  isolated consumers passed, as did `uv run --frozen pytest` (37/37) and the
  13-case installed-package discovery matrix. All 11 mapped Release native
  projects passed (3,704 passed, zero failed or skipped), including 59
  integration tests and 26 AppHost tests with the opted-in case.
- Two audited published-feed restores in separate empty caches, with the
  second in locked mode, matched all four committed successor locks. The
  fixture and AppHost built in Release without warnings or errors. All
  seven native assertions and nine overlay and frozen checks passed. All
  17 frozen fixture files still match checkpoint B.
- [Managed CI on the published base](https://github.com/Hexalith/Hexalith.Conversations/actions/runs/47560439916/job/145800223856)
  passed Stage 2 restore and Release build, then failed the product-owned
  after-unit-tests hook. The exact focused command
  `run-with-temp env CI=true PYTHONDONTWRITEBYTECODE=1 python3 -m unittest discover -s tests/packaged-client-journey -k test_apphost_template_builds_in_release_with_nuget_audit`
  reproduced `NU1605` (exit 1). The pinned Platform file-based AppHost and
  its Conversations template still select the 17.0.0-era Kubernetes, Redis
  and Keycloak integrations, while Builds 6.15.1 selects their 17.0.1
  counterparts for Platform Composition. The template's directive-parity
  test also requires it to match the pinned Platform AppHost.
- Platform `f84eedc597f0e7d0b688f5bfe0af6eb9d3fb2d06` on `main` aligns the
  file AppHost. No published Platform release tag contained that change at
  verification time. Release/Platform must supply an approved tagged input
  before Conversations can advance the pin, mirror the matching directives
  and rerun the hook. Do not waive directive parity, downgrade checks or
  dependency audits. Local qualification logs are in
  `.artifacts/epic11-published-base/`.
