---
epic: epic-thin-module-authoring-proof
date: 2026-12-06
verdict: rejected
criteria: declared
headless: false
title: 'Epic 11 Retrospective: Thin-Module Authoring Proof'
---

# Epic 11 retrospective — Thin-Module Authoring Proof

## HEAD verification against v2.4.3 — 2026-12-06

**The packaged-client AppHost template audit passes on both revisions. The managed qualification gate passes on v2.4.3 and fails on HEAD.** The Product Owner's v2.4.3 closure remains valid for that release tuple.

### Epic summary

| Target | Conversations | Platform | Builds |
| --- | --- | --- | --- |
| Released tuple | `v2.4.3` · `e6789b314c6f96cff462ef9a2ada7570b6e22154` | `v2.18.4` · `b4a9cda7a760929b3f7bb27e91c775158b35ae10` | `v6.15.2` · `0ac0eaa59ac82b3dc823741419bc22c7f9dc4bf7` |
| Checkout HEAD | `9c6465ca0c166f04bb82e62b5aa79279b0433239` | Same `v2.18.4` | `v6.15.3` · `2a7c80630e4fe2a13b322fd4c1d9410adf64fa9a` |

`tickets.py status` and `find` confirmed all four stories are `done`, with no unfinished tickets. `trace` maps R1–R3 to the four ticket entries and finds every plan. Each plan lacks the mechanical annotations for R1–R3. No formal INV or OKR IDs are declared. The epic's two [Done when](epic-thin-module-authoring-proof.md#done-when) conditions require both completed stories and green gates. The [closure decision](epic-thin-module-authoring-proof.md#product-owner-closure-decision--2026-12-06) explicitly applies only to the release tuple.

The retained inventory below identifies the four plans, original story ranges and missing separate story files, run folders and session logs. The Git pre-pass reproduced **13, 22, 26 and 89** non-merge commits in the original ranges, **11** in `901b5da2..e6789b31`, and **one** in `e6789b31..9c6465ca`, with no merges in any range. The last range changes four owned CI/CD paths, including the Builds gitlink, but not the Platform pin, AppHost source, fixture, successor locks or accepted evidence pairs. The follow-up review reused the historical aggregate work and concentrated on changed qualification inputs. The largest follow-up churn was generated lock data. No product dependency edge or duplicated runtime implementation was added by the HEAD delta. Independent adversarial, edge-case and verification-gap reviews examined the packaging and AppHost boundaries. No new repository-wide clone analysis or team discussion was run.

### Findings

| Finding and evidence | Disposition |
| --- | --- |
| **The managed gate stops on stale external successor locks.** Builds `2a7c8063` raises `HexalithCommonsVersion` from `3.0.6` to `3.0.7`. All four [successor locks](../../../../tests/compatibility/MinimalModule/locks/package/) still request `Hexalith.Commons.UniqueIds` at `[3.0.6, )` as a central transitive dependency. The [isolated adapter](../../../../tests/compatibility/MinimalModule/Hexalith.Conversations.MinimalModule.Compatibility.csproj) correctly requires locked restore. CI fails at Stage 2 with `NU1004` and skips the hook. An independent audited locked restore reproduces all four mismatches. The six compared Aspire catalog values did not change. This is separate from the previous Aspire `NU1605`. | **Fix now.** Requalify the four external locks on the exact new catalog. Use the real locked restore on future pin changes, rather than relying on static overlay checks that cover only a subset of lock rows. |
| **The documented maintainer command uses the old producer.** The [tool manifest](../../../../.config/dotnet-tools.json) still selects `6.15.2` while the [owned producer](../../../../.github/hexalith-ci.json) selects `v6.15.3`. In clean HEAD, `dotnet tool run hexalith-module -- prepare-build --manifest module/hexalith.module-manifest.v2.json --mode package --workspace <temporary> --output json` exits **2** with `HXW009`, “The executing Builds Tooling version/source differs from the owned producer.” The focused AppHost command can pass with the manifest fallback but does not exercise this preparation. | **Fix now.** Align and verify the maintainer CLI with the owned producer when requalifying the locks. |
| **The template audit is narrower than native or live qualification.** The [runner test](../../../../tests/packaged-client-journey/test_run.py) compares SDK, property and package directives, with six catalog overrides. It does not compare the `#:project` directive. It compiles the replacement Conversations template over Platform sources. The parity reads use live checkout files while the compile archives the committed gitlinks, and an ambient Builds root or supplied tooling path can select different inputs. The raw XML comparison does not evaluate conditional MSBuild values. The [managed hook](../../../../.github/actions/after-unit-tests/action.yml) does not call the full live journey. | **Accept as-is** for the focused result on matched inputs. **Defer** input binding and scope clarification to the existing AppHost follow-up. Do not equate this audit with native Platform or live journey evidence. |

### Behavior verification

All fresh probes ran in disposable checkouts of the named commits and direct pins, with SDK `11.0.100`. The AppHost audit runs a Release compile with `NuGetAudit=true`, `NuGetAuditMode=all` and warnings as errors. No source, dependency pins or lock files were changed to produce a pass.

| Check | `v2.4.3` · Builds `6.15.2` | HEAD · Builds `6.15.3` |
| --- | --- | --- |
| `CI=true python3 -m unittest discover -v -s tests/packaged-client-journey` | **PASS, 12/12**, including directive comparison and audited compile. [Log](../../../../.artifacts/epic11-head-retro-sgn7XG/release-apphost.log) | **PASS, 12/12**, including directive comparison and audited compile with published Tooling `6.15.3+2a7c80630e4fe2a13b322fd4c1d9410adf64fa9a` supplied through `HexalithBuildsPublishedToolRoot`. The standalone manifest fallback also passed 12/12 with `6.15.2`. [Exact-tool log](../../../../.artifacts/epic11-head-retro-sgn7XG/head-apphost-with-builds-6.15.3-retry.log) · [Fallback log](../../../../.artifacts/epic11-head-retro-sgn7XG/head-apphost.log) |
| [Published-feed fixture locked restore](../../../../tests/compatibility/MinimalModule/README.md#regenerate-and-verify-the-successor-locks), empty caches, with all audits enabled | **PASS, exit 0**, four projects restored. [Log](../../../../.artifacts/epic11-head-retro-sgn7XG/release-locked-fixture.log) | **FAIL, exit 1**, four `NU1004` errors. [Log](../../../../.artifacts/epic11-head-retro-sgn7XG/head-locked-fixture.log) |
| Exact-commit managed qualification | **PASS.** Stage 2, native suites and the hook passed. The hook verified 12 runner tests, seven fixture assertions, all five package/symbol pairs, both isolated consumers and 13 discovery cases. [CI job](https://github.com/Hexalith/Hexalith.Conversations/actions/runs/47633890414/job/146032431971) · [Hook excerpts](../../../../.artifacts/epic11-head-retro-sgn7XG/release-ci-qualification.log) | **FAIL at Stage 2.** The compatibility adapter's restore exits 1 with `NU1004`, and the hook and subsequent native suites do not run. [CI job](https://github.com/Hexalith/Hexalith.Conversations/actions/runs/47646700503/job/146073200454) · [Stage 2 excerpts](../../../../.artifacts/epic11-head-retro-sgn7XG/head-ci-stage2.log) |

The frozen fixture verification passes **2/2** on HEAD and rechecks the exact inventory and hashes of the 17 checkpoint B files. The successor locks are outside that inventory. The release-side fixture build and native evidence are retained in the [v2.4.3 reassessment](#v243-reassessment--2026-12-06). [Frozen fixture log](../../../../.artifacts/epic11-head-retro-sgn7XG/head-frozen-fixture.log) · [Maintainer preparation log](../../../../.artifacts/epic11-head-retro-sgn7XG/head-maintainer-prepare.log)

The first exact-tool attempt exited 1 before compiling because the local probe supplied the wrong assembly directory. The corrected probe supplied the installed package's `tools/net11.0/any` directory and exited 0 without changing the test or its inputs. [First-attempt log](../../../../.artifacts/epic11-head-retro-sgn7XG/head-apphost-with-builds-6.15.3.log)

### Previous-retro follow-through

- The Product Owner accepted Story 11.4 and closed Epic 11 for the tagged tuple. Both earlier follow-ups about exact release qualification and closure landed for `e6789b31`, not the later Builds delivery. [Story acceptance](tickets/story-restore-package-qualification-and-maintainer-commands-plan.md#product-owner-acceptance--2026-12-06)
- The compiled-context repair and all four original Epic 11 actions remain closed. Epic 10 A-1 through A-4 remain closed. No new closure evidence was found for its older cross-epic items. [Prior follow-through](#after-applying-the-follow-up--2026-12-05) · [Epic 10 reassessment](../epic-unified-evidence-boundary/epic-unified-evidence-boundary-retrospective.md#a-3a-4-integrated-reassessment--2026-10-18)
- The immutable comparison and native/live AppHost evidence follow-up remains open outside Epic 11 closure. [Deferred work](../../deferred-work.md#apphost-verification-follow-up--2026-12-06)

### Action items

1. **Release / Builds:** Align the maintainer tool and regenerate only the four external successor locks against the new owned catalog. Verify published-tool identity, rerun the documented audited locked restore and require the complete managed gate on the exact successor SHA. Preserve the 17 frozen fixture files and existing gates.
2. **Platform integration / Builds:** Continue the existing AppHost follow-up. Bind the directive comparison, compile and published tool to the same immutable inputs or refuse drift. Describe the checked directive subset and keep native Platform and full live journey evidence separate.

### Decision records

No new ADR was proposed or written. [AD-12](../../architecture-conversations/architecture-conversations.md#ad-12--package-compatibility-and-qualification-adopted) already defines the package qualification and frozen evidence boundary.

### Acceptance verdict

**Machine verdict for HEAD `9c6465ca`: `rejected` against declared criteria.** All four tickets are done, and the R1 guidance and R2 estimate-qualified authoring cost evidence remain intact. R2 remains **13 files, 451 physical LOC and 396 nonblank LOC**. HEAD fails the R3 managed qualification and maintainer preparation. The Product Owner accepted the distinct v2.4.3 tuple, where both the template audit and qualification gate passed. No human decision accepted HEAD. No epic or ticket status was changed.

### Open questions

Which successor SHA will Release and Builds requalify? This run did not launch a mapped host or exercise the full packaged-client journey. It did not retest Platform's unmodified v2.18.4 AppHost. That separate lane's recorded downgrade failure and the later Platform revisions that passed are documented in the [AppHost follow-up](../../deferred-work.md#apphost-verification-follow-up--2026-12-06).

## v2.4.3 reassessment — 2026-12-06

### Epic summary

This reassessment uses Conversations `e6789b314c6f96cff462ef9a2ada7570b6e22154` (`v2.4.3`, HEAD at entry), Platform `b4a9cda7a760929b3f7bb27e91c775158b35ae10` (`v2.18.4`), Builds `0ac0eaa59ac82b3dc823741419bc22c7f9dc4bf7` (`v6.15.2`), and the .NET `11.0.100` SDK. The workspace advanced to `9c6465ca` during review, changing the Builds gitlink. That successor is outside the requested release tuple. The report uses immutable commit identities, not the moving branch.

The [epic spec](epic-thin-module-authoring-proof.md#done-when) and [ticket entries](tickets/tickets.toml) still show guidance, fixture and measurement (`11.1`–`11.3`) as `done`, and qualification (`11.4`) as `built` / `review`. There are no unfinished build tickets under the retrospective rule that counts `built`. The epic's stricter closure condition requires every ticket to be `done`. The trace still maps all three requirements to all four tickets and plans. All four plans lack the mechanical R1–R3 annotations. No formal INV or OKR IDs are declared.

The prior inventory and plan ranges below remain applicable. The Git pre-pass rechecked 13, 22, 26 and 89 non-merge commits in those ranges. The follow-up range `901b5da2..e6789b31` adds 11 non-merge commits. The new review concentrated on the package, fixture overlay and AppHost boundaries in that range. The documentary and Git check found no endpoint changes to the frozen fixture or to the three accepted guidance, fixture and SM-2 evidence pairs. There are no separate migrated story files, run folders or session transcripts in the supplied evidence.

### Findings

| Finding | Evidence and consequence | Disposition |
| --- | --- | --- |
| The build regression is repaired for the audited Conversations template. | `e6789b31` aligns its Aspire SDK, Docker, Kubernetes and Redis directives to `17.0.1`, and Keycloak to `17.0.1-preview.1.26602.2`. The [managed job](https://github.com/Hexalith/Hexalith.Conversations/actions/runs/47633890414/job/146032431971) passed the same hook that previously failed with `NU1605`. The test still runs a Release build with transitive NuGet audits and warnings as errors. | **Accept as-is** for this tuple. Preserve the audited build on future pin changes. |
| The new parity policy is structural, with catalog overrides. | The pinned [Platform entry point](https://github.com/Hexalith/Hexalith.Platform/blob/b4a9cda7a760929b3f7bb27e91c775158b35ae10/apphost.cs) still declares older Aspire versions. Platform's earlier `f84eedc59` header alignment is not an ancestor of the pinned tag. The [comparison and audit](../../../../tests/packaged-client-journey/test_run.py) require matching recognized directive names and order, exact matches for unoverridden directives, and Builds catalog values for six selected SDK/package directives. The audit replaces the Platform entry point with the Conversations template before compiling. This is not exact version parity or a claim that the original Platform file passed. | **Accept as-is** for current Conversations qualification. Record the override policy explicitly before the next pin change, and require separate evidence for native Platform compatibility. |
| Local parity can consult a different dependency tuple than the audit. | The [comparison](../../../../tests/packaged-client-journey/test_run.py) reads working copies of the direct dependencies. The build archives the root's recorded gitlinks. The workspace advanced during this run while the Builds checkout stayed at its previous pin. Both catalogs agree on the six checked values, so green parity alone would not reveal that drift. A clean commit-pinned check avoids this ambiguity for this report. | **Defer** a guard improvement to the next compatibility change. Read all inputs from the same commit, or reject mismatched dependency checkouts before reporting a local pass. |
| The qualification changes stay outside the measured fixture. | The follow-up diff changes the maintainer CLI pin, external overlay and successor locks, and the AppHost test and template. It does not change the fixture or evidence pairs. The visible high churn is mostly generated lock data. No new deployed component or ownership cycle was introduced in the scoped graph. | **Accept as-is.** Keep current dependency evidence separate from the historical authoring measurement. |

The independent adversarial, edge-case and verification-gap lenses were scoped to the follow-up compatibility changes. The earlier assessment retains the review evidence for the original story ranges. The local identity concern and Platform parity distinction are consolidated above. The review did not rerun repository-wide duplication or class-size analysis for unchanged implementation. No team discussion was requested.

### Behavior verification

The [exact-SHA managed CI job](https://github.com/Hexalith/Hexalith.Conversations/actions/runs/47633890414/job/146032431971) reports success for Stage 2 restore and Release build, Stage 3 unit tests, the after-unit-tests hook and Stage 4 integration tests. The [hook log](../../../../.artifacts/epic11-v2.4.3-retro/ci-qualification.log) confirms all **12** packaged-client runner tests, **7** fixture assertions, **5** candidate package and symbol pairs, both isolated public and testing consumers, and **13** installed-package discovery cases passed. The [release build and publish run](https://github.com/Hexalith/Hexalith.Conversations/actions/runs/47636065229) separately reports success for the audited payload and publish jobs on the same SHA.

| Independent verification in a disposable checkout of `e6789b31` | Result |
| --- | --- |
| `CI=true python3 -m unittest discover -v -s tests/packaged-client-journey` | **12/12**, including directive comparison and real audited Release compilation of the template against the pinned Platform sources. [AppHost log](../../../../.artifacts/epic11-v2.4.3-retro/apphost-pinned.log) |
| [Published-feed fixture procedure](../../../../tests/compatibility/MinimalModule/README.md#regenerate-and-verify-the-successor-locks) | Two separate empty NuGet package and HTTP caches passed audited restore, the second in locked mode. All **4** successor locks match the committed bytes. Release build and AppHost compile passed with zero warnings and errors. **7** native tests, **7** overlay tests and **2** frozen fixture tests passed. All **17** frozen files match checkpoint B. [Fixture log](../../../../.artifacts/epic11-v2.4.3-retro/fixture-pinned.log) |
| [Mapped maintainer source command](../../../../docs/runbooks/current-change-validation.md#mapped-build-and-tests) | The manifest restored Builds CLI `6.15.2+0ac0eaa59ac82b3dc823741419bc22c7f9dc4bf7`. Mapped Debug restore and build completed. The focused `PublicQueryCompatibilityTests` passed **1/1** on `net11.0`. [Debug log](../../../../.artifacts/epic11-v2.4.3-retro/mapped-debug.log) |
| [Mapped maintainer Release commands](../../../../docs/runbooks/current-change-validation.md#mapped-build-and-tests) | Package preparation and restore passed. The solution built with zero warnings and errors. The maintained `uv run --frozen pytest -p no:cacheprovider` suite passed **37/37**. An initial `npm test` probe exited 1 with `Missing script: "test"`. The [plan's change log](tickets/story-restore-package-qualification-and-maintainer-commands-plan.md#spec-change-log) explicitly retires npm in favor of the pytest command. [Release log](../../../../.artifacts/epic11-v2.4.3-retro/mapped-release-successor.log) |

The after-unit-tests hook does not run the [full live packaged-client journey](../../../../module/platform-handoff.md). That would require a running mapped host, provisioned tenant members and an interrupted status confirmation. Neither the AppHost compile audit nor the pass below claims that separate journey was exercised.

### Previous-retro follow-through

- **Requalify the current revision (Release / Builds).** The tagged tuple resolves the previously reproduced `NU1605` in the Conversations audit and passes the exact-SHA managed qualification hook. The fixture overlay and successor locks pass independently without changing the historical fixture.
- **Close review and epic after verification (Sofia / Product Owner).** Still pending. Qualifying the release does not change `11.4` from `built` / `review` to `done`.
- **Repair compiled-context links (Documentation / Architecture).** The prior follow-up records these as repaired in `cfbc5823`. The [compiled context](../../archive-v6/epic-11-context.md) and accepted A–C evidence remain intact. The four original Epic 11 actions and Epic 10 A-1 through A-4 retain their recorded closures. The previously deferred evidence successors were not reopened.

### Action items

1. **Sofia / Product Owner:** Review the exact-SHA evidence for `11.4` (package qualification and maintainer commands). If accepted, move it to `done` and confirm Epic 11 closure. No ticket status is changed by this retrospective.
2. **Platform integration / Builds:** In the next compatibility change, make local parity and audit use the same immutable dependency inputs and document the catalog override policy. Keep native Platform and full live journey evidence distinct. This is a proposed follow-up, not a blocker for the audited v2.4.3 tuple.

### Decision records

No new ADR is proposed or written. [Architecture decision AD-12](../../architecture-conversations/architecture-conversations.md#ad-12--package-compatibility-and-qualification-adopted) already owns the package qualification boundary. The scoped header overrides are visible in the test and recorded here.

### Acceptance verdict

**Machine verdict `rejected` for Epic 11 closure against the declared criteria, with no human override. The packaged-client AppHost audit and the managed qualification gate pass.** R1 guidance and R2 measured authoring cost retain their existing evidence, including the estimate-qualified **13 files / 451 physical LOC / 396 nonblank LOC** SM-2 result. The current R3 qualification is now green on the requested revision. The remaining closure condition is the epic's explicit requirement for all tickets to be `done`. Story 11.4 is still `built` / `review`.

### Open questions

Will the Product Owner accept the Story 11.4 review and close the epic on this exact release evidence? This retrospective does not qualify the later CiCd revision, Platform's unmodified AppHost, or the full live packaged-client journey.

## After applying the follow-up — 2026-12-05

**Keep Epic 11 open.** The original CLI and fixture catalog refusals are resolved on the new candidate. The published Conversations base `e5e304b9e50b771980c59ad05cde07e21609e34a` supplies the EventStore 6.0.0 external overlay, refreshed locks and Aspire 17.0.1 alignment. The local follow-up aligns the module CLI to Builds 6.15.1, matches the live AppHost 404 assertion to EventStore's scoped message-ID contract, and repairs all seven links in the [compiled context](../../archive-v6/epic-11-context.md). The frozen fixture and accepted evidence bytes did not change.

The [post-sync verification](tickets/story-restore-package-qualification-and-maintainer-commands-plan.md#post-sync-qualification-2026-12-05) records the exact base and patch. The mapped Debug check and Release build passed, along with all **3,704 native tests** across 11 projects with zero failures or skips, five package/symbol pairs, both isolated consumers, 37 tooling tests, and 13 installed-package discovery cases. Both audited fixture restores matched the four current successor locks and all 17 frozen fixture files. The Release fixture passed seven native assertions and nine overlay and frozen checks.

The [published-base CI](https://github.com/Hexalith/Hexalith.Conversations/actions/runs/47560439916/job/145800223856) passed the managed restore and Release build, then failed the packaged-client AppHost audit in the after-unit-tests hook. The focused command reproduced `NU1605` locally. The pinned Platform v2.18.1 header selects the older Aspire packages, and the mirrored Conversations template must match it. Platform's Aspire 17.0.1 fix is on `main` at `f84eedc597f0e7d0b688f5bfe0af6eb9d3fb2d06`, but no published tag contained it at review time. An untagged pin would fail the package producer's release-tag check.

Release and Platform need a compatible tagged revision. Then Conversations can qualify that pin, update the template's matching directives, and rerun the hook without weakening its audits or parity test. Sofia's closure remains pending. Story 11.4 stays `built` / `review`. The old documentation item is resolved and previously deferred evidence successors remain separate. No commit, push or ticket status change was made.

## Assessment before applying the follow-up — 2026-12-05

**Current closure verdict: `rejected` (not accepted for closure).** The October three-story verdict remains `accepted-with-open-items` for its original scope. Story 11.4's December package qualification passed on its tested inputs. The later Builds delivery broke two current qualification paths, and no passing gate on the subsequent root-submodule sync was found. Sofia should leave Epic 11 open.

### Epic summary and evidence inventory

| Story | Ticket state | Evidence range |
| --- | --- | --- |
| 11.1 — platform-hosted authoring guidance | `done` | `ed81a80e..cc7647d0` |
| 11.2 — reproducible minimal-module fixture | `done` | `cc7647d0..984daa89` |
| 11.3 — SM-2 v2 and the OQ-2 decision | `done` | `984daa89..2fec61f8`, ending at the October retrospective's recorded evidence cut |
| 11.4 — package qualification and maintainer commands | `built` / `review` | `fe303008..901b5da2`, ending at the last story build commit before the later dependency updates |

The [epic spec](epic-thin-module-authoring-proof.md) and [ticket entries](tickets/tickets.toml) govern current closure. `tickets.py status` reports no unfinished build tickets under the retrospective rule that counts `built` as finished. The epic's stricter **Done when** requires every ticket to be `done` and every required gate to pass. The [archived sprint row](../../archive-v6/sprint-status.yaml) is not the current story-state authority. `tickets.py trace` links all four plans and covers R1–R3 at the ticket level, but flags the three IDs as missing from each plan's mechanical trace. No formal INV or OKR IDs are declared. This is a trace-annotation gap, not missing measurement evidence for SM-2.

Evidence reviewed includes the four plans ([guidance](tickets/story-correct-and-validate-platform-hosted-thin-module-authoring-guidance-plan.md), [fixture](tickets/story-build-the-reproducible-minimal-module-fixture-against-live-platform-apis-plan.md), [measurement](tickets/story-generate-authoritative-sm-2-v2-evidence-and-decide-oq-2-plan.md), [qualification](tickets/story-restore-package-qualification-and-maintainer-commands-plan.md)), the [compiled context](../../archive-v6/epic-11-context.md), [architecture decision AD-12](../../architecture-conversations/architecture-conversations.md#ad-12--package-compatibility-and-qualification-adopted), retained logs, the [predecessor retrospective](../epic-unified-evidence-boundary/epic-unified-evidence-boundary-retrospective.md), and Git deltas. There are no separate story files or run folders in the migrated epic. No story-session transcripts were used. The four baseline ranges are ancestral and contain 13, 22, 26, and 89 commits respectively, with no merges. The 11.4 range also contains the BMad migration and unrelated story and CI/CD work. Attribution was narrowed to the qualification and review changes (`aaabc916`, `8513c314`, `52e26bef`, `901b5da2` and relevant intervening fixes). Later pins were inspected separately.

### Findings and dispositions

| Finding | Evidence and consequence | Disposition |
| --- | --- | --- |
| Maintainer CLI no longer matches the owned producer | `ad9c0418` advanced the CiCd-owned Builds gitlink from `f484b4f1` to `aca07ff3` and the producer from v6.13.1 to v6.14.0. The [tool manifest](../../../../.config/dotnet-tools.json) still selects 6.13.1. On `f048086f`, the documented package-mode preparation exited 2 with `HXW009`, “The executing Builds Tooling version/source differs from the owned producer.” This is not the old untagged-Platform `HXW011` or the previously staged-gitlink `HXW009`. | **Fix now.** Align the local tool through the owning teams and record the producer version and source in the rerun. |
| Fixture qualification refuses the new catalog | [The external overlay](../../../../tests/compatibility/MinimalModule/RegisteredCommand.targets) selects EventStore 5.8.0. The exact Builds `aca07ff3` catalog selects 6.0.0. In a disposable copy, `dotnet msbuild <fixture.slnx> -t:GenerateRestoreGraphFile -p:RestoreUseStaticGraphEvaluation=true` with the documented Release overlay exited 1, reporting 5.8.0 versus `Hexalith.EventStore.Admin.Abstractions` 6.0.0. The same probe on the `901b5da2` fixture and its pinned Builds catalog exited 0 with four projects. No NuGet restore was run by this probe. | **Fix now.** Requalify the external overlay and its four successor locks against the approved catalog. Keep the guard and the frozen fixture. |
| Later submodule sync is separate from the qualified candidate | `f048086f` moved nine other root gitlinks (Commons, EventStore, Folders, FrontComposer, McpCli, Memories, Parties, Projects, Tenants). It retained Builds `aca07ff3` and Platform v2.18.1 at `aef3f2c9`. It changed no module source or fixture bytes. [CI on the preceding Builds delivery](https://github.com/Hexalith/Hexalith.Conversations/actions/runs/47539572214/job/145734550640) failed at “Stage 2 restore and Release build.” No Actions run for `f048086f` was found at review time. Do not infer the remote failure's root cause from the local probes. | **Fix now.** Record a fresh pass on the exact intended integration tuple before signing off current qualification. |
| Compiled Epic 11 context retains stale paths | The [compiled context](../../archive-v6/epic-11-context.md) still points at pre-migration locations for the fixture proof, SM-2 decision, validation runbook and planning documents. The [ledger](../../deferred-work.md#story-114-follow-up) already tracks this. The broken links do not invalidate the retained test evidence. | **Defer.** Repair the compiled links independently of package qualification. |

The review focused on the package/source mapping, the external overlay and the cross-ticket proof boundary. Git confirms the later commits did not edit the fixture, its locks or the A–C evidence pairs. The candidate consumers share feed and cache isolation. No new domain dependency cycle or duplicated product implementation was identified in the scoped qualification changes. Size and structural review were confined to the changed tooling, not the unrelated churn in the November–December range.

### Behavior verification

| Revision or candidate | What was actually exercised |
| --- | --- |
| October checkpoints A–C | The [guidance](../../../../docs/release-evidence/thin-authoring-guidance-v2.md), [fixture proof](../../../../docs/release-evidence/thin-module-fixture-proof-v1.md), and [SM-2 decision](../../../../docs/release-evidence/minimal-module-authoring-cost-sm2-v2.md) remain the original acceptance evidence. The decision remains 13 hand-authored files, 451 physical and 396 nonblank LOC, a 77.59% file reduction against an estimated 58 files. Measurement confidence is high and comparison confidence low. OQ-2 remains accepted on that basis. |
| Clean `52e26bef` — Story 11.4 native baseline | Direct submodules, Platform v2.18.1 (`aef3f2c9`), Builds 6.13.1 (`f484b4f1`), SDK 11.0.100, and a 5.8.0 fixture overlay. The mapped Debug query check passed 1/1 and the mapped Release solution built with zero warnings or errors. The 11 native projects passed **3,704 / 0 failed / 0 skipped**, including 59 integration tests and the opted-in live AppHost check. The retained per-project logs sum to that total. |
| `52e26bef` plus the exact four-file review patch — Story 11.4 hardened build | The retained patch SHA-256 is `19bbc042d3cf146137e3d91652c94fa00ac1995187ecb63842e4fbfae5e7ab0a`. Its stable patch ID matches the four non-plan changes in `901b5da2`. That commit adds a verification note as its fifth changed file. This candidate rebuilt mapped Release cleanly, qualified all **five** 1.0.0 package/symbol pairs (Conversations, Contracts, Client, Testing and EventStoreExtensions), and passed **both** independent empty-cache consumers. `uv run --frozen pytest` passed **37/37**. Two audited published-feed restores in separate empty caches reproduced all **four** external successor locks, and all **17** frozen checkpoint-B files matched. The Release fixture and AppHost built cleanly, with **7/7** native fixture assertions and **9/9** overlay and frozen checks. The full native suite was not rerun on this patch-equivalent tree. |
| `f048086f` — current checkout | Focused producer and static graph probes hit the blockers above. The standalone frozen fixture tests passed 2/2. All 21 recorded SHA-256 values match Git blobs at both `901b5da2` and `f048086f`. This confirms preserved fixture and lock bytes, not compatibility with the new catalog. No full current Release/package/native run or deployment is claimed. |

The [11.4 plan](tickets/story-restore-package-qualification-and-maintainer-commands-plan.md#build-verification-2026-12-05) records the qualification commands and results. The [retained patched package log](../../../../.artifacts/story-11.4-build-review-eN3z8N/patched/packages.log), [tooling log](../../../../.artifacts/story-11.4-build-review-eN3z8N/patched/tooling.log), [fixture log](../../../../.artifacts/story-11.4-build-review-eN3z8N/patched/fixture.log) and [hash inventory](../../../../.artifacts/story-11.4-build-review-eN3z8N/patched/hashes.log) are workspace-local supporting evidence, not release or publication receipts.

### Previous-retro follow-through

- The four October Epic 11 actions are **done** in the [archived tracker](../../archive-v6/sprint-status.yaml): inventory and solution equality (`4fc9bbff`), A/B writer protection (`993e7235`), registered-command and compatibility coverage (`649367e4`), and the [file-layout disclosure](../../../../docs/minimal-module-file-layout-disclosure.md) (`16b6f3e2`). The ledger also records public replay and rehydration coverage (`76304120`). This does not certify the later Builds catalog.
- The [deferred-work ledger](../../deferred-work.md#epic-11-deferred-work-batch-2026-11-30) closes DW-14, consumer-workspace import isolation, at `900ff5b6`. The open successor work remains the 11.1 receipt binding and 11.2 receipt identity, path-dependent hashes and duplicate builds. The 11.3 successor verifier was waived, and native rebuild restart rediscovery remains routed to Story 6.4. The compiled-context links remain deferred.
- The predecessor Epic 10's A-1/A-2 and A-3/A-4 are evidenced as done in its [integrated reassessment](../epic-unified-evidence-boundary/epic-unified-evidence-boundary-retrospective.md#a-3a-4-integrated-reassessment--2026-10-18) and the [archived tracker](../../archive-v6/sprint-status.yaml). No new closure evidence from 11.4 was identified for the older cross-epic items that Epic 10 carried forward.

### Action items

| Action | Proposed owner |
| --- | --- |
| Requalify the intended current revision. Align the local tool with the owned producer, reconcile the external fixture overlay and successor locks, and repeat the documented clean-checkout build, native projects, fixture and five-package consumer checks on one recorded input set. Keep frozen evidence, dependency audits and the drift guard intact. | Release / Builds, with CiCd for owned changes |
| Once that gate is green, confirm Story 11.4's review and move it to `done`, then record Epic 11 closure with the user's confirmation. Carry the nonblocking deferrals separately. | Sofia / Product Owner |
| Repair the already deferred compiled-context links without altering the accepted A–C evidence. | Documentation / Architecture |

### Decision records

No new ADR is proposed. The approved tagged Platform pin and the separation between immutable fixture evidence and external locks are already recorded in the plan and governing architecture.

### Acceptance verdict

**`rejected` for the current epic, against declared criteria, with no human override.** R1 guidance and R2 measured authoring cost retain their historical proof. R3 package and fixture qualification was demonstrated for the December candidate, but it does not pass on the later integration inputs. The epic's `done` requirement is also unmet because 11.4 is still `built` / `review`. Sofia cannot close the current epic yet. The earlier three-story decision stays intact, and no story or epic status was changed by this retrospective.

### Open questions

Which exact post-sync tuple will Release and Builds approve and qualify? The earlier candidate is usable as historical proof. It is not approval for publication or deployment, and it does not resolve the broader AppHost baseline interpretation or improve confidence in the estimated SM-2 reference.

---

## Historical three-story retrospective — 2026-10-21

The following is retained as the October record. Its verdict, then-open actions and tracker statements refer to that run, not the four-story epic today.

## Epic summary

**Outcome: `accepted-with-open-items`.** All three declared, owner-amended checkpoints verify. Four owned remediation/disclosure proposals remain open. The complete focused regression selection passes; sprint tracking marks the retrospective `done` and records four proposed actions as `open`.

Jerome selected Epic 11. `detect-epic --epic 11` reports three story keys, all done, `pending_stories: []`, and retrospective status `optional`.

Evidence range: `ed81a80ea0a8cb0c6e31f4755f082b8913389e6c..2fec61f840b0e62b539d7225a5a0471e3bb7b349` (parent of first implementation `122a63d` through entry HEAD). The Git pre-pass reports 61 commits, 165 measured paths, zero merges and five unmeasured binary revisions (receipt archives); subject attribution names 11.1 in ten commits, 11.2 in eleven, 11.3 in thirteen. Unattributed commits and intervening Story 6.4 runtime work are included in the diff but distinguished from Epic 11 delivery.

Available evidence: effective Epic 11 context and governing epic/story contracts; three completed implementation specs and committed review logs; A/B/C generated evidence, final-record pairs and retained native/fault receipts; full Git diff and per-story attribution; current architecture, sprint status, previous Epic 10 retrospective. No session transcript was found under the output artifacts; process conclusions are limited to committed logs and history. Binary receipt archives and submodule internals are not expanded as Epic 11 implementation evidence.

Temporary analysis artifacts: `/tmp/epic11-retro-x92n5v7u/epic.diff`, `claims.txt`, `git-evidence.json`. These are supporting session files, not durable acceptance receipts.

| Evidence | Primary source |
| --- | --- |
| Epic exit and story acceptance | `_bmad-output/planning-artifacts/prds/prd-Conversations-2026-06-02/epics.md:2984`; immutable `v9/story-contracts/11.{1,2,3}.json` |
| Effective ownership and scope | `_bmad-output/initiative-conversations/archive-v6/epic-11-context.md`; architecture `:333`, `:365`; three `spec-11-{1,2,3}-*.md` owner-decision blocks |
| Checkpoint A | `thin-authoring-guidance-v2.{json,md}`, `story-11.1-final-record-v2.{json,md}`, `artifacts/v9/11.1/` |
| Checkpoint B | `thin-module-fixture-proof-v1.{json,md}`, `story-11.2-final-record-v2.{json,md}`, frozen fixture, `artifacts/v9/11.2/` |
| Checkpoint C | `minimal-module-authoring-cost-sm2-v2.{json,md}`, `story-11.3-final-record-v2.{json,md}`, `artifacts/v9/11.3/` |
| Tracking and predecessor lessons | `sprint-status.yaml`, `epic-10-retro-2026-10-18.md`, `deferred-work.md:578` onward |

Evidence filenames above without directories resolve under `docs/release-evidence/`; implementation/tracker filenames resolve under `_bmad-output/implementation-artifacts/`. Fixture source labels below resolve under `tests/fixtures/Hexalith.Conversations.MinimalModule/`.

## Findings

### F-1 — Malformed fixture inventories can pass individual validators

**Sources:** `_bmad/scripts/verify_minimal_module_fixture.py:250`, `:279`, `:296`, `:435`; edge-case-hunter lens, independently reproduced.

`check_inventory` counts a symlink in the discovered path set but skips its row without a blocker. Replacing the fixture README with a symlink to identical bytes outside the repository made the actual `--inventory-only` CLI return **PASS/0**, the frozen inventory digest and `fixtureFileCount: 12`. The valid control returns 13. Separately, removing the AppHost project from the solution leaves all four project files present; `check_graph` reports no blockers with only three solution projects. That second observation is a direct graph-check probe, not a claim that full proof regeneration would accept the changed source.

All mutations ran in disposable copies and source bytes were restored. The committed fixture has all 13 regular files and all four solution projects; C's independent measurement and predecessor digests still pass. **Instance: fix now, proposed A-1. Prevention:** assert exact evaluated row and solution-project sets, and retain both negative cases alongside the valid controls. Probe results: `/tmp/epic11-retro-x92n5v7u/{symlink-cli-probe,malformed-input-probes}.json`.

### F-2 — A/B output writers retain the alias boundary already closed at C

**Sources:** fixture verifier `:672-681`, guidance verifier `:110`, guidance generator `:432`, fixture-proof generator `:380`; safe replacement helpers in `_bmad/scripts/generate_story_record.py:4841`, `:4893`; earlier deferrals in `deferred-work.md:578`, `:601`.

A/B open the requested output directly. A disposable hardlink between `alias.json` and a protected source made `write_report` overwrite the source with the report. This is an actual file-write observation, not a race claim. C uses the existing contained/replacement writer. No accepted evidence or workspace source was changed by the probe.

**Instance: defer to an approved A/B maintenance candidate, consolidated A-2. Prevention:** use the established contained, atomic replacement seam and prove source and historical-evidence bytes survive symlink/hardlink output aliases. Existing A/B output-path robustness deferrals are consolidated, not rediscovered as a new accepted-record failure.

### F-3 — Checkpoint B proves today's fixture but lacks continuous compatibility and command-registration proof

**Sources:** `MinimalModuleFixtureTests.cs:48`, `:60`; platform `DomainServiceRequestRouter.cs:157`; `.github/workflows/ci.yml:24`, `:136`; fixture stand-ins at `_bmad/scripts/tests/test_minimal_module_fixture.py:112`; existing ledger entries `deferred-work.md:595`, `:610`. These file labels refer to the fixture test file and the root-declared EventStore source, respectively.

The six tests pass now, but command handling constructs `ConversationAggregate` directly; registration assertions cover projection/query/subscriber services, not the keyed command processor. A broken domain-key registration could escape that suite. Routine CI also excludes the fixture solution and uses stub platform files in the Python fault fixtures. That suite proves verifier behavior, not ongoing compilation against the real public API.

**Instance: defer, consolidated A-3. Prevention:** add a public in-process registered-command resolution assertion and an explicit platform-backed fixture validation lane. Preserve the approved no-live-Dapr scope. These are existing tracked gaps; the current successful fixture build/run is useful positive evidence, not closure of either gap.

### F-4 — File-count comparability needs an explicit convention exception

**Sources:** shared baseline `references/Hexalith.AI.Tools/hexalith-llm-instructions.md:25`; fixture `ConversationModule.cs:19`, `:49`, `:72`, `:89`, `:103`; `ConversationAggregate.cs:9`, `:22`; frozen Story 11.2 spec `:24`, `:79`; SM-2 v2 JSON `:406`, `:469`. Adversarial lens; the parent re-read every declaration and the frozen inventory.

The frozen inventory puts five top-level types in `ConversationModule.cs` and two in `ConversationAggregate.cs`. Normal Hexalith authoring guidance requires one type per file. The explicitly approved 13-path inventory authorizes this fixture shape; this retrospective preserves it. Separating those five additional types would give **18 files**, or **68.97%** reduction against 58 estimated files, still above the inclusive 50% target. That is a hypothetical comparability calculation, not a replacement measurement.

**Instance: accept the frozen fixture as-is; propose the disclosure/spec reconciliation in A-4. Prevention:** describe the scoped convention exception and file-layout sensitivity in future authoring-cost claims. Do not rewrite accepted evidence or split the fixture during a retrospective.

### F-5 — Protocol cost and tooling coupling remain visible across stories

**Sources:** deterministic Git report and independently repeated AST import analysis (`/tmp/epic11-retro-x92n5v7u/import-aggregate.json`) for the declared range; `_bmad/scripts/generate_story_record.py`; its test file; import seams at generator `:9881`, `:10151`, `:10412`, fixture verifier `:536`, `:579`, candidate verifier `:15`; committed review/withdrawal history.

The record generator grows **9,900 → 10,801 lines**, **205 → 225** top-level definitions; its test file grows **12,538 → 13,738** lines. AST import analysis of eight new tools plus the existing record/current helpers finds **2 → 28** local directed edges and a seven-module strongly connected component, including deferred imports. These metrics establish maintenance coupling, not an import-time or runtime failure. Five withdrawal subjects and one refreshed-evidence subject occur in the range; the 11.2 JSON record alone records 3,216 added/2,675 deleted lines over eleven revisions.

**Instance: defer under existing Epic 7 items 36–37; no duplicate action. Prevention:** finish source review before publication, batch dependency refreshes at story boundaries, and preserve independent failing mutation probes. Process conclusions use committed records only; no session transcript was found.

### Aggregate coverage and positive findings

Architecture review finds four fixture projects with seven project references: three fixture-local and four direct platform references. The proof binds five resolved platform projects/assemblies. Registration, projection/query dispatch and event processing remain on public EventStore seams; Epic 11 adds no deployed Conversations runtime component. The 37 production `src/` changes in the same range belong to the separately recorded Story 6.4 prerequisite and are not attributed to this epic.

Exact AST duplication analysis of the eight new tools finds four small duplicate-body pairs (hash, canonical JSON, JSON rendering, exception initialization); repeated eight-line windows collapse to output-writing and exit-reporting regions. This is a scoped exact comparison, not repository-wide fuzzy clone analysis. F-2 routes the repeated output-writing defect. No duplicated platform runtime ownership was established.

Spec reconciliation uses the explicit approved amendments: A substitutes committed-candidate/predecessor checks for the then-absent generic verifier; B proves public platform behavior in-process; C retains the accepted 58-file/1,460-LOC estimate with low comparison confidence. The v1 SM-2 JSON/Markdown and historical guidance validation file have zero endpoint diff. The independently verified SM-1 value remains exactly **13,289**. Sources: the three frozen owner-decision blocks, `verify_sm2_evidence.py`, and unchanged historical blobs.

The three independent `bmad-review` lenses returned six observations, retained as `/tmp/epic11-retro-x92n5v7u/review-findings.json` and attributed above. The parent rechecked every surviving claim against primary sources, reproduced F-1/F-2, merged related instances and consolidated existing deferrals. No team discussion was requested.

## Behavior verification

Current guidance verification is PASS/0. The independently executed SM-2 CLI returns PASS/0 with 138 passing assertions, recomputing 13 files / 451 physical LOC / 396 nonblank LOC and 77.59% file reduction; comparison confidence remains low. The A–C candidate CLI at inspected HEAD returns PASS/0 with 88 assertions and no blockers. Sources: `/tmp/epic11-retro-x92n5v7u/{guidance,sm2,candidate}.json`.

A fresh locked fixture restore and Debug build pass; build reports zero warnings/errors. All six in-process platform fixture tests pass with zero failures/skips/not-run (`/tmp/epic11-retro-x92n5v7u/fixture-current.trx`). The native run covers registration, command/event replay, projection/query dispatch, platform endpoint ownership and event consumption. It does not establish live HTTP/Dapr operation; that scope is explicitly excluded by the approved Story 11.2 owner decision at line 42.

Initial insertion probes at current HEAD returned `RECORD_CONTENT_DRIFT` for 11.1/11.2 (later sources/gitlinks exceed their historical descendant boundary), and `WORKTREE_NOT_CLEAN` for 11.3 because this working retrospective is a new file. These are retained as distinct observations, not converted to passes. Clean disposable-checkout verification subsequently passes at each compatible completion checkpoint: 11.1 at `cc7647d` with **7/7/0/0/0/0**, 11.2 at `984daa8` with **8/8/0/0/0/0**, and 11.3 at entry HEAD `2fec61f` with **7/7/0/0/0/0**. The full insertion CLI re-derives and checks the committed pair and verbatim spec region. No submodule was initialized in that checkout. Results: `/tmp/epic11-retro-x92n5v7u/accepted-insertion-11.{1,2,3}.log`. Initial attempts with absolute spec paths were rejected as invalid designated-spec arguments; corrected invocations use the exact repository-relative paths.

The initial unfiltered four-file Python run was deliberately narrowed after **530 passing cases** and no reported failures; it ended with `KeyboardInterrupt`/exit **2**, so it is **not** recorded as a completed full-suite pass. Much of the remaining selection covers older epics' historical generator routes. The complete relevant selection below includes every test in the three new validator suites and all Story 11.1/11.2/11.3 record-route tests. **Focused result: 245 passed, 1,317 deselected, zero failures/errors/skips, exit 0.** The run includes all named A/B/C fault matrices and relevant generator routes. Its 28 warnings concern the existing `record_property` / JUnit-family compatibility warning. Raw result: `/tmp/epic11-retro-x92n5v7u/epic11-focused.xml`.

Reproduction commands (run from the repository root; temporary receipts preserve accepted files):

```bash
python3 _bmad/scripts/verify_thin_authoring_guidance.py --repository . --evidence docs/release-evidence/thin-authoring-guidance-v2.json --markdown docs/release-evidence/thin-authoring-guidance-v2.md --require-review-decision
python3 _bmad/scripts/verify_sm2_evidence.py --repository . --evidence docs/release-evidence/minimal-module-authoring-cost-sm2-v2.json --markdown docs/release-evidence/minimal-module-authoring-cost-sm2-v2.md --require-oq2-decision
python3 _bmad/scripts/verify_story_candidate.py --repository . --authority-bundle _bmad-output/initiative-conversations/v9-authority-bundle-v1.json --contract _bmad-output/initiative-conversations/v9/story-contracts/11.3.json --candidate 2fec61f840b0e62b539d7225a5a0471e3bb7b349
dotnet restore tests/fixtures/Hexalith.Conversations.MinimalModule/Hexalith.Conversations.MinimalModule.slnx --locked-mode -p:NuGetAudit=false
dotnet build tests/fixtures/Hexalith.Conversations.MinimalModule/Hexalith.Conversations.MinimalModule.slnx --configuration Debug --no-restore --nologo -m:1 -p:NuGetAudit=false -p:MinVerVersionOverride=1.0.0
dotnet tests/fixtures/Hexalith.Conversations.MinimalModule/tests/Hexalith.Conversations.MinimalModule.Tests/bin/Debug/net10.0/Hexalith.Conversations.MinimalModule.Tests.dll -automated sync -failSkips -parallel none -trx /tmp/epic11-retro-x92n5v7u/fixture-current.trx
python3 -m pytest -q -p no:cacheprovider _bmad/scripts/tests/test_thin_authoring_guidance.py _bmad/scripts/tests/test_minimal_module_fixture.py _bmad/scripts/tests/test_sm2_evidence.py _bmad/scripts/tests/test_generate_story_record.py -k 'test_thin_authoring_guidance or test_minimal_module_fixture or test_sm2_evidence or story_11' --junitxml=/tmp/epic11-retro-x92n5v7u/epic11-focused.xml
```

The clean-checkout insertion command uses the exact story-specific contract/spec at each revision listed above:

```bash
python3 _bmad/scripts/generate_story_record.py --repository . --contract _bmad-output/initiative-conversations/v9/story-contracts/11.3.json --verify-inserted-record _bmad-output/initiative-conversations/tickets/epic-thin-module-authoring-proof/tickets/story-generate-authoritative-sm-2-v2-evidence-and-decide-oq-2-plan.md
```

## Previous-retro follow-through

The immediately previous Epic 10 retrospective records A-1 through A-4 closed after its repair; sprint status agrees (`epic-10-retro-item-41` through `-44`, all `done`). Those completed items were not reopened. Every earlier action whose current tracker status is not `done` is listed below. “No closure evidence” is limited to the Epic 11 diff, current tracker and cited artifacts. It is not a claim that no work exists elsewhere.

| Exact selector | Observed follow-through / proposed status |
| --- | --- |
| Epic `4` + action `Add a mechanical final-record check for Epic 5 story completion that verifies test counts, file lists, changed docs/evidence, and public-contract-shape diff state from the final working tree.` | Tracker retains the dated October 8 successor check reference. Epic 11 provides no new Epic 5 final-state closure; retain `in-progress`, no transition proposed. |
| Epic `5` + action `Keep release-facing documentation aligned with Epic 5 attestation state without claiming approval.` | Continuing release-owner obligation; v1 history remains unchanged and the new SM-2 claim is estimate-qualified. No finite closure evidence; retain `open`. |
| `epic-6-retro-item-27-create-approved-successor-work-for-a-dur` | Story 16.1 remains backlog (`sprint-status.yaml:134`); this authoring-proof epic supplies no durable tenant-access convergence closure. No transition proposed. |
| `epic-6-retro-item-28-create-approved-successor-work-for-deter` | Story 16.2 remains backlog (`:135`); no deterministic replay/index closure in this scope. No transition proposed. |
| `epic-6-retro-item-29-add-explicit-preflight-diagnostics-for-a` | Story 16.3 remains backlog (`:136`); live AppHost preflight/terminal reconciliation is outside the approved fixture proof. No transition proposed. |
| `epic-7-retro-item-33-make-historical-mode-flag-post-candidate` | C checks its own original A/B chain and raw gitlinks; no additive 6.2/6.7 historical fixture or complete 7.1–7.4 historical verification closure appears in this diff. Retain `open`. |
| `epic-7-retro-item-34-reconcile-gate-documentation-and-routes` | CI commentary now describes the frozen reader scope (`ci.yml:269`, `docs/runbooks/epic-10-fault-regressions.md`), but the complete route/waiver/header reconciliation is not established. Retain `open`. |
| `epic-7-retro-item-35-reconcile-epic-7-planning-authority-and` | No Epic 7 authority/context reconciliation appears in the 165 changed paths. No closure evidence; retain `open`. |
| `epic-7-retro-item-36-reduce-the-completion-protocol-s-commit` | F-5 measures continuing publication/review churn and coupling. Retain `open`; this already owns the process lesson. |
| `epic-7-retro-item-37-keep-an-independent-mutation-style-revie` | Three story review logs and C's observed fault/restoration receipts show positive follow-through; a standing workflow obligation has no finite closure established by this epic. Retain `open`. |
| `epic-8-retro-item-39-successor-gate-compatibility` | B resolves real build/discovery/configuration issues and this run repeats a clean restore/build/test, but the six-question cross-gate closure and allowed retro-status transitions are not collectively evidenced. Retain `open`. |
| `epic-9-retro-item-40-add-a-routine-current-tree-conformance-c` | Routine CI still excludes `ConformanceOracleTieringValidationTest` (`ci.yml:260`, `:273`); no complete approved-assertion continuity/missing-linked-file closure appears. Retain `open`. |

No previous-item status transition is proposed, so no `--set-action-status` authorization is needed or used.

## Action items

All four items below are **proposed**. This retrospective applies no source fix, fixture change, spec reconciliation or evidence republication. Owner names identify accountable roles, not a claim that they have accepted the assignment.

| ID | Action / completion evidence | Proposed owner | Sources |
| --- | --- | --- | --- |
| `epic-11-retro-item-45-enforce-fixture-inventory-and-solution-equality` | Reject symlinked/missing evaluated rows with `MINIMAL_FIXTURE_INVENTORY_DRIFT`; require the solution's project set to equal all four frozen projects. Preserve a passing control, a real inventory-only CLI symlink failure, and a missing-AppHost graph failure with byte restoration. | Fixture verifier owner / Quality | F-1 |
| `epic-11-retro-item-46-unify-ab-output-alias-protection` | In an approved A/B maintenance candidate, reuse the established contained atomic writer for generated pairs and receipts. Exercise symlink/hardlink output aliases and require unchanged source/historical bytes. Consolidate the existing A/B writer deferrals; retain accepted publications. | Evidence tooling owner | F-2 |
| `epic-11-retro-item-47-prove-registered-fixture-commands-and-current-platform-compatibility` | Consolidate the two existing B verification gaps: exercise `CreateConversation` through the registered public in-process command processor, and add a selected platform-backed fixture restore/build/six-test lane with zero failures/skips. Explicitly retain the no-live-Dapr scope and dependency/toolchain requirements. | Platform integration / CI owner | F-3; `deferred-work.md:595`, `:610` |
| `epic-11-retro-item-48-disclose-fixture-file-layout-exception` | Publish a scoped disclosure/spec reconciliation that explains the frozen multi-type files and 13-versus-18 file sensitivity. Preserve the measured 13-file artifact and the accepted estimate's low comparison confidence; use the normal one-type convention for future comparable measurements unless explicitly excepted. | Architecture / Product owner | F-4 |

Existing Epic 7 actions 36–37 retain ownership of the protocol/coupling lesson (F-5).

## Acceptance verdict

**Machine verdict: `accepted-with-open-items`. Criteria: declared, with the explicit owner amendments recorded in each implementation spec. No human override was supplied.**

| Declared criterion | Decision evidence |
| --- | --- |
| A: platform-owned thin guidance, one non-shipping counted test AppHost, named reviewer approval and deterministic evidence | Current guidance verifier passes with required review decision. Original A insertion re-verifies at `cc7647d`, summary **7/7/0/0/0/0**. The approved substitute candidate/predecessor binding is retained. |
| B: frozen minimal fixture restores/builds, public API use, non-vacuous in-process platform behavior and generated proof | Original B insertion re-verifies at `984daa8`, summary **8/8/0/0/0/0**. Current locked restore and Debug build pass with zero warnings/errors; all **6** fixture tests pass with zero failures/skips/not-run. Original Release measurements remain bound in the accepted receipts; this Debug rerun does not replace them. |
| C: independently counted complete authoring inventory, qualified OQ-2 decision, compatible A–C chain and immutable history | Independent CLI recomputes **13 files, 451 physical LOC, 396 nonblank LOC**, **77.59%** file reduction against the accepted 58-file estimate, `measurementConfidence: high`, `comparisonConfidence: low`, `oq2Decision: accepted`. Its **138** assertion rows pass; the head candidate chain's **88** rows pass. |
| Exact final record and mandatory measured faults | Current-head C insertion independently re-derives summary **7/7/0/0/0/0**, original A/B bindings and **28** observed/restored C faults. Required historical baselines remain byte-identical and SM-1 remains **13,289**. |
| Epic completeness | Script-backed `story_count: 3`, `pending_stories: []`; every selected story is `done`. |

F-1/F-2 identify reproducible malformed-input/output handling defects; they do not show an incorrect count or false receipt in the intact committed artifacts. F-3 carries existing future-regression coverage gaps. F-4 preserves an explicitly approved inventory while proposing disclosure of its convention difference. All remain named, owned and open. The acceptance decision covers Epic 11's scoped deliverables and its estimate-qualified target attainment; production release and live Dapr acceptance require their own evidence.

## Open questions

- The machine verdict covers the declared, owner-amended Epic 11 criteria; no human acceptance override has been supplied.
- The remaining estimated-reference uncertainty is intentional: the owner retained the 58-file/1,460-LOC reference and forbade adding a reference fixture in 11.3. A fully empirical before/after benchmark requires separately authorized scope.
- The architecture assigns the existing AppHost baseline interpretation to the baseline and runtime owners before Epic 12 / Story 16.3 (`architecture.md:3190`). This retrospective establishes the approved repository-fixture proof and does not settle that wider interpretation.
- No story-session transcript was located. Runtime HTTP/Dapr topology and unrelated Story 6.4 product behavior were not exercised as Epic 11 acceptance.

Finalization used the bundled comment-preserving `sprint_status.py update` command with `--epic 11 --set-retro-done`, the four explicit action IDs above, the retrospective reference and `--verdict accepted-with-open-items`. It returned `ok: true`, `action_items_added: 4`, `action_items_updated: 0`; the story rows and earlier action statuses were preserved. The epic row remains `in-progress`; the retro key means the retrospective ran, and the machine acceptance verdict lives in this document.

The initial tracker serialization introduced wrapped scalars and trailing spaces (`git diff --check`, exit 2). A formatting-only rerun through the same bundled writer used a wide emitter, appended zero further actions and changed zero action statuses. Parsed before/after equality confirms only the timestamp, retrospective key and four appended items differ; final `git diff --check` passes. No skill source was edited.
