# Deferred Work Ledger

Real findings that are not actionable in the story that surfaced them. Each entry records where it came from so a later sweep can verify it against the codebase before acting.

## Deferred from: code review of spec-7-1-define-the-final-record-schema-and-deterministic-generator-core-3.md (2026-09-22)

- Bind JUnit exits and test inputs to the exact committed candidate. `v2_scenario_from_results` infers exits from testcase children and uses result-file mtime for freshness, so partial runs or another checkout can appear passing. This is already assigned to Story 7.2 below.
- Derive the inventory digest and predecessor facts from their source artifacts. `v2_generate` copies them from the contract; this is already assigned to Story 7.2 below.
- Duplicate `.gitmodules` `submodule.*.path` declarations are collapsed by `sorted(set(paths))` in pre-existing `root_submodule_paths`. The v2 route only compares that collapsed set to raw gitlinks, so a duplicate declaration is invisible. Git last-wins; not actionable in the v2 generator core.
- Contract `resultSemantics.blockedExitCodes` / `notApplicableAllowed` are not used when classifying pytest scenarios. v2 allows no skip and Story 7.1 exits are 0/1/5; leftover contract surface for later stories.

## Deferred from: code review of spec-6-1-rebaseline-architecture-and-planning-authority (2026-07-26)

- **The planning gate has no automated execution path.** Story 6.1's stated approach is to "enforce the resulting planning contract with focused conformance tests", but the repository has no `.github/workflows` directory and no pipeline definition anywhere outside `references/`. The story's Verification section lists hand-run binary invocations. Nothing causes `ArchitecturePlanningAuthorityValidationTest` (or the other 390 conformance facts) to run on any commit, and the artifacts it guards are markdown that later agents edit without triggering a build. Until this is wired into CI or a pre-commit hook, every authority assertion is advisory. Pre-existing repository condition, not caused by Story 6.1.

- **Nested submodule administrative metadata exists under a root submodule.** `.git/modules/references/Hexalith.FrontComposer/modules/Hexalith.AI.Tools` and `.../Hexalith.Builds` exist with mtimes 2026-07-14 22:34 and 2026-07-15 01:22. Both working trees are empty (0 entries), so the nested submodules are registered in git metadata but not checked out. The timestamps predate Story 6.1's implementation window, so this is not attributable to this pass, but it sits against the standing rule never to initialize or traverse nested submodules. A later sweep should confirm whether the metadata can be cleaned up without disturbing the FrontComposer checkout.

## Deferred from: code review of 6-7-mechanically-block-incomplete-submodule-promotions-from-completion (2026-07-27)

- **`bmad-dev-story` cannot detect an undeclared, uncommitted submodule promotion made during its own session.** It captures `baseline_commit` once at `ready-for-dev` and never runs `git commit` in any of its own steps; step 9 resolves "committed `HEAD`" as the gate candidate, so if nothing was committed, `HEAD` can equal `baseline_commit` and an undeclared/uncommitted promotion is invisible to the gate's blocking path. Deferred per Jerome's decision (2026-07-27 code review): requires both undeclared scope and leaving it uncommitted — narrow edge case, not worth changing the frozen four-workflow checker contract right now. Record as a known limitation in Dev Notes/runbook on a future pass.

- **`remote_contains()` has no staleness/shallow-clone signal for local remote-tracking refs.** `_bmad/scripts/verify_submodule_promotion.py` decides `REMOTE_COMMIT_UNAVAILABLE` purely from local `refs/remotes/*` containment, by design (never fetch). A force-pushed/rewritten remote, or a shallow submodule clone, can make a local ref falsely appear to contain (or not contain) a commit. Pre-existing tradeoff of the no-fetch-ever design, not a defect introduced incorrectly by this story.

- **Nested-gitlink dirt compensation in `submodule_dirt()` only covers the staged case.** An unstaged nested-submodule pointer change (checkout without `git add`) is invisible to both the status call and the `diff-index --cached` compensation. Nested submodules are policy-forbidden from ever being initialized in the first place, so this is defense-in-depth, not a live path today.

- **`ArchitecturePlanningAuthorityValidationTest.cs`'s new AppHost-qualification check is per-physical-line.** A future purely-cosmetic line-wrap of a qualifying phrase could produce a false conformance failure. Pre-existing test-authoring pattern in this file (substring/line-based checks), not unique to this story's addition.

- **`inspect_unrelated()` emits no warning at all for a fully-uninitialized unrelated root-declared submodule** (only initialized-but-dirty/drifted unrelated submodules warn). Not contradicted by the frozen warning-code table, but a silent blind spot worth a follow-up decision on whether uninitialized-unrelated should also warn.

- **Case-insensitive filesystem checks vs. case-sensitive git object matching.** A case-mismatched `--submodule` path could pass `own_worktree`'s filesystem check but fail the `git ls-tree`/`diff --raw` lookup with a misleading code. No Windows/macOS caller exists in this workspace today.

## Deferred from: code review pass 2 of 6-7-mechanically-block-incomplete-submodule-promotions-from-completion (2026-07-27)

- **An unstaged nested-gitlink move inside a declared submodule is reported `clean`.** `submodule_dirt()` (`_bmad/scripts/verify_submodule_promotion.py:307-337`) uses `git status --ignore-submodules=all`, which hides the change, and the compensating `git diff-index --cached HEAD` only sees the staged case. Reproduced: `clean: true`, exit 0 pass, while plain `git status` in the submodule shows ` M nested/Child`. This re-affirms the pass-1 defer (nested submodules are policy-forbidden from being initialized at all, so this is defense-in-depth). New information for a future sweep: `--ignore-submodules=dirty` would catch the unstaged case without initializing or traversing anything, so the fix need not weaken the non-traversal guarantee.

- **`own_worktree()` failure makes `inspect_unrelated()` return silently with no warning.** `_bmad/scripts/verify_submodule_promotion.py:494` returns early when `own_worktree()` is false, which covers not only the uninitialized case already deferred in pass 1 but also a submodule whose `.git` gitdir-file points at a deleted or moved gitdir. Reproduced: exit 0 `pass` with `warnings: []` — no `UNRELATED_SUBMODULE_INSPECTION_FAILED`, and `UNRELATED_GITLINK_DRIFT` is never evaluated, contradicting the guarantee stated at `docs/runbooks/submodule-promotion-completion-gate.md:113-115`. Extends the existing uninitialized-unrelated defer rather than introducing a new class.

- **Both `bmad-quick-dev` routes stage only *declared* gitlinks, so `UNDECLARED_GITLINK_CHANGE` is structurally unreachable on that path.** `step-05-present.md:55` and `step-oneshot.md:59` both say "Stage only the scoped implementation files, `{spec_file}`, and exact declared root gitlinks". An undeclared bump is therefore never committed, never appears in `changed_gitlinks`, and never activates the gate. Proven on a throwaway repo: with no `--submodule`, `result: pass`, `changed_gitlinks: []`, exit 0; with `--submodule refsub`, `result: blocked`, `GITLINK_COMMIT_MISMATCH`, exit 1. This is an inherent tension with non-negotiable constraint #5 ("stage only declared files; never `git add -A`"), which is itself a hard rule carried forward from the Stories 2.2 and 3.3 review corrections — resolving it means changing one of the two rules, which is an owner decision, not a defect fix.

- **Nothing executes the promotion gate automatically.** No `.github/workflows` exists outside `references/`, no git hook invokes the checker, and `grep -rn "verify_submodule_promotion\|submodule_promotions" tests/ --include=*.cs` returns nothing. The pytest suite is manual-only and requires `uv` (system `python3` has no pytest). AC3's "mechanically block review/completion workflows" therefore rests entirely on agent compliance with markdown prose. The story acknowledges this at Dev Notes → Git intelligence, and Story 6.1 already logged the same condition for the planning gate — recorded here so a single future sweep can wire both into CI together.

## Deferred from: 6-8-generate-the-final-story-record-mechanically-from-measured-state (2026-07-28)

- **Nothing executes the final-record generation gate automatically.** This is the third instance of the same standing condition already recorded above for the planning gate (Story 6.1) and the promotion gate (Story 6.7 pass 2). `_bmad/scripts/generate_story_record.py` is invoked only by markdown prose in four skill files; no `.github/workflows` exists outside `references/`, and no git hook runs it. `StoryFinalRecordGenerationValidationTest` does run in the conformance lane and proves the invocation prose is still present and still enforcing, which is strictly more than the promotion gate has — but it proves the prose exists, not that anything executed the generator. The pytest suite `_bmad/scripts/tests/test_generate_story_record.py` remains manual-only and requires `uv` (system `python3` has no pytest). A single future sweep should wire all three gates into CI together.

- **`bmad-dev-auto/step-04-review.md` reaches `done` without a generated record.** It is the fifth entry in `WORKFLOW_GATE_CONTRACTS`, has a promotion completion gate, and writes frontmatter `status: done`, but the frozen Epic 6 authority says "the four completion surfaces" and names four — `bmad-dev-story` step 9, `bmad-quick-dev/step-05-present.md`, `bmad-quick-dev/step-oneshot.md`, and `bmad-code-review/steps/step-04-present.md`. Story 6.8 deliberately did not add it (Dev Notes D5): widening frozen acceptance scope is an owner decision, not a dev-agent call. This is therefore a live bypass route to `done` with a hand-authored record. If the owner authorises the expansion it is a fifth entry in the surface list and in both non-deletability guards, not a redesign.

- **Four artifact defects found while preparing Story 6.8, not fixed by it.** All four are authority edits, outside a dev-agent call. (1) `epic-6-context.md:8` `source_overlay_begin` still names the v3 marker `EPIC-6-AUTHORITY-OVERLAY-AMENDMENT:BEGIN` while `overlay_version` is v4, whose real marker is `EPIC-6-AUTHORITY-OVERLAY-AMENDMENT-V4:BEGIN` — the context declares provenance from the block it supersedes. (2) `epic-6-context.md:140` drops three prohibition categories the frozen text carries (package versions, generated output, accepted baselines); Story 6.8 quoted the frozen text verbatim in its own record to neutralise this for itself, but the context stays wrong for the next reader. (3) `architecture.md:1548-1550` `Corrective Implementation Handoff` still states the pre-v4 sequence with no mention of 6.8, contradicting `:193` in the same document. (4) `_bmad/render/bmad-quick-dev/` and `_bmad/render/bmad-dev-auto/` are derived, stale snapshots that Story 6.7 decided not to edit, but commit `5ed5e20` modified five of them, so the "untouched" state 6.7 recorded no longer holds. Story 6.8 did not edit them either; the two skill trees under `.claude/skills/` and `.agents/skills/` are the live surfaces and both were updated.

- **Staleness is an mtime comparison, so a content-preserving mtime rewrite can produce a false positive.** `generate_story_record.py` blocks `TEST_RESULTS_STALE` when an artifact's mtime predates the newest file in the derived list. A checkout, `cp` without `-p`, or an editor that rewrites a file without changing its bytes can therefore trip it. Re-running the tests is always a valid remediation and can never hide a real staleness, so this is a usability cost rather than a correctness hole — but a content-hash-based input fingerprint (the Epic 5 asset's `Get-InputFingerprint` approach) would remove the false positive entirely.

## Deferred from: spec-gh-actions-30291329462-90061623240 (Hexalith.Tenants release version floor, 2026-07-28)

All items are in `references/Hexalith.Tenants`; surfaced by the review layers over the floor change, not caused by it.

- source_spec: `_bmad-output/implementation-artifacts/spec-gh-actions-30291329462-90061623240.md`
  summary: `recover-partial-release.yml` bypasses the publication version floor entirely, and its documented `3.3.0` example would mix package lines.
  evidence: `scripts/validate-partial-release-recovery.sh` and `publish-partial-release.sh` never call `validate-publication-preflight.sh`; their only version check is a SemVer regex. The workflow input description names `3.3.0`, whose Contracts/Server/Aspire packages were published 2026-05-02 from unrelated source — run 30291329462 published nothing. Dispatching recovery for it would ship Client/Testing `3.3.0` from current source alongside three May-2026 packages at the same version. Also, `publish-partial-release.sh` gates on `gh release view`, not tag existence, so `gh release create --target` would silently ignore its target on an existing tag.

- source_spec: `_bmad-output/implementation-artifacts/spec-gh-actions-30291329462-90061623240.md`
  summary: The floor is a static constant, so the same incident recurs silently once the version line is inside 4.x.
  evidence: `minimum_release_version=4.0.0` never rises. After 4.9.0 ships, deleting tags again makes semantic-release resume at a 4.0.x proposal — above the floor, so the guard passes and the collision returns at push time. A floor derived from the highest published NuGet version or highest reachable release tag would track it.

- source_spec: `_bmad-output/implementation-artifacts/spec-gh-actions-30291329462-90061623240.md`
  summary: Nothing fails in CI when the release-config option names or the tag line drift.
  evidence: `PackageGovernanceTests.cs` pins `successCommentCondition`/`releasedLabels`/`labels` as JSON substrings, but `package.json` allows `@semantic-release/github` `^12.0.8`, so a renamed option in a later major keeps the suite green while the write returns. Likewise no test asserts that the highest reachable semver tag is at or above the floor, so a repeat tag deletion is invisible until a release is dispatched.

- source_spec: `_bmad-output/implementation-artifacts/spec-gh-actions-30291329462-90061623240.md`
  summary: `CHANGELOG.md` is frozen at 3.2.18 and will never record 4.x.
  evidence: `@semantic-release/changelog` and `@semantic-release/git` were deliberately removed in 6cc9eb3 (the git plugin pushes to main during prepare and strands the publish-phase source proof), and `PackageGovernanceTests.cs` asserts their absence. Release notes live only in GitHub Releases. Either freeze `CHANGELOG.md` with a pointer or restore generation on a path that cannot advance main mid-release.

- source_spec: `_bmad-output/implementation-artifacts/spec-gh-actions-30291329462-90061623240.md`
  summary: `CONTRIBUTING.md` still tells contributors that merging to `main` releases automatically.
  evidence: Step 7 of the Pull Request Process predates 6cc9eb3, which replaced `workflow_run` with `workflow_dispatch` plus an operator-owned `verify-source` gate. Releases now require an explicit dispatch.

- source_spec: `_bmad-output/implementation-artifacts/spec-gh-actions-30291329462-90061623240.md`
  summary: The preflight's SemVer regex admits leading zeros, which `sort -V` then mis-ranks.
  evidence: `04.0.0` passes `^[0-9]+\.[0-9]+\.[0-9]+...` and is rejected as below the `4.0.0` floor. Unreachable from semantic-release, which never emits such a version, so the regex was left as-is rather than tightened inside a release-gate fix.

## Deferred from: code review of 6-8-generate-the-final-story-record-mechanically-from-measured-state (2026-07-28)

- **Non-declared submodules that move after the candidate never trip `CANDIDATE_NOT_FINAL`.** `generate_story_record.py:1009-1020` computes `moved` for every root gitlink but only blocks for paths in `affected` (changed-in-range ∪ declared). Under `-p:UseHexalithProjectReferences=true` any root submodule re-checkout changes the compile inputs, so an undeclared submodule moving after the candidate invalidates the counts invisibly. The story hit this exact failure during its own implementation (Debug Log: the 15:35 measurement invalidated by a 17:50 re-checkout) and discloses it as a residual limitation. `gitlinks_moved_after_candidate` is already computed and sitting in the document, so extending the check is cheap — the open question is whether blocking on undeclared movement would make the gate unpassable in a workspace where concurrent sessions move gitlinks freely.

- **The C# conformance guard is hard-pinned to Story 6.8's own record path.** `StoryFinalRecordGenerationValidationTest.cs:28-29` hard-codes `StoryPath` to the 6.8 story file, and `:203-224` derives its byte-identity path set from that story's frozen File List. A skill file added or changed by any later story can diverge between `.claude/skills` and `.agents/skills` with no test covering it, and renaming or archiving the 6.8 story file reddens the whole Conformance lane for a filing change. The three mutation tests (`:138`, `:154`, `:176`) also run only against `AgentTree`, so a `.claude/skills` mutation is unproven.

- **The pytest suite hard-binds to live repository history despite T7's hermeticity claim.** `test_generate_story_record.py:682-688` pins three real closed records; `:691-701` asserts classification and result against the live workspace; `:704-718` asserts `len(derived) == 37` against a real commit range. Any future edit adding the literal string `story-final-record-v1` to one of those three records flips its classification, turns its warnings into blockers, and reddens the suite for a documentation change. T7 claims "everything under `tmp_path`".

- **`HEAD` is resolved independently at three points with no snapshot.** `worktree_path_status:505-515` runs `diff-index --cached HEAD`, `evaluate_candidate_binding:982` runs `rev-parse HEAD`, and the embedded promotion checker resolves its own at `:1173`. A commit landing between them yields one document describing two heads. This is the same concurrency hazard the story's Debug Log records twice; reasoned from the code rather than reproduced, and the window is short, but the workspace demonstrably has concurrent sessions committing.

- **`tests/README.md` retires the PowerShell manifest's immutability and contract-shape assertions with no equivalent in the replacement.** The removed block carried "unchanged exact pre-existing file hashes and gitlink/index/worktree identities", "required JSON/Markdown pairs", and "the non-mutating full public-contract-shape comparison and unchanged baseline artifact". The generator implements none of these, and the same hunk states the retained PowerShell asset "is not invoked by any workflow" — so those checks are now unenforced rather than superseded. Needs an owner call: re-establish them, or state in the runbook's Known limitations that they were retired with the hand-authored manifest.

- **File List annotations are not reproducible from `file_list_commit`.** `derive_file_list:898-899` lets worktree status override the committed-range status, so the annotation depends on transient dirtiness at generation time rather than on the bound revision. The shipped block annotates the story file `(modified)` where a re-run yields `(new)`. Paths reproduce exactly; only the parenthetical drifts. Related: a file added in the range and later deleted in the worktree is annotated `(deleted)` in a record binding to a revision where it exists.

- **The generated Gitlink Promotions table presents inherited affected scope as this story's promotions.** All three declared gitlinks render with `Declared: yes` and the embedded gate line lists them as `declared / changed / evaluated`. Nothing inside the verbatim block distinguishes scope this story inherited from concurrent commits (`e74c09a`, `f954202`) from a promotion the story performed — Story 6.8 modified no submodule source and committed nothing inside any submodule. The disclaimer lives only in surrounding prose, which the frozen authority says may not carry record semantics. A future consumer reading generated blocks mechanically (Story 6.6's attestation) would attribute three promotions to Story 6.8.

- **The runbook's absolute non-mutation claim is checked by one hash of one file in one mode.** `docs/runbooks/story-final-record-generation.md:192-194` claims the generator never mutates repository state "in either mode"; the only evidence is `test_generate_story_record.py:696`, which hashes a single closed record around a `--historical` run. No test snapshots `git status` around a live run, and nothing pins the verb allowlist passed to `run_git`. The property holds by construction today; the guard against regression is absent.

- **Story 6.8's own record is excluded from the `CLOSED_RECORDS` re-derivation test it wrote for its siblings.** `test_generate_story_record.py:684-689` contains 6.1, 6.2 and 6.7 only, and 6.7 gets a hard re-derivation assertion (`:707-717`). 6.8 has no analogue, so the record's headline numbers have no enforcing assertion. Cannot be added until the story closes; add it as part of closing.

## Deferred from: code review of 6-2-migrate-conversations-to-platform-owned-hosting (2026-07-29)

- **The tenant index remains a single state-store value and now also carries a per-conversation dispatch map.** `ConversationProjectionIndexReadModel.cs:26-31` holds every `ConversationSummaryProjectionV1` for a tenant plus a `Dispatches` entry per conversation under one key, written through `ReadModelWritePolicy.MergeAsync` (`ConversationProjectionReadModelWriter.cs:96-109`). There is no size guard or overflow strategy. A tenant crossing the state store's per-item ceiling makes the index merge fail permanently, surfacing as `Retryable` on every attempt with no path forward. Deferred as a pre-existing single-key index design that Story 6.2 extends rather than introduces; the dispatch map raises the per-tenant ceiling sooner than before.

- **`SameSummary` defines equality over serialized form.** `ConversationProjectionReadStore.cs:273-276` compares summaries with `JsonElement.DeepEquals(SerializeToElement(first), SerializeToElement(second))`, so any member excluded from serialization (`[JsonIgnore]`, non-public) compares equal and a genuinely divergent summary passes the content-mismatch guard that `ConversationProjectionReadStoreFailClosedTest.SummaryContentMismatchShouldReturnRebuilding` claims to enforce. It also allocates two `JsonElement` trees per summary on the read path, once per row in `ListAsync`. Deferred as a pre-existing comparison approach; the new fail-closed guarantees inherit its blind spot rather than create it.

## Deferred from: code review of 6-2-migrate-conversations-to-platform-owned-hosting.md (2026-07-30)

- **The final-record generator invocation check is not scoped to the bounded completion-gate body.** `StoryFinalRecordGenerationValidationTest.cs:128-139` accepts the generator command anywhere in a workflow file once the gate markers are present. The corresponding Python mutation test in `_bmad/scripts/tests/test_generate_story_record.py:1318-1338` has the same global-presence weakness. A future workflow could move the invocation outside the enforcing gate and keep both guards green. This is a pre-existing Story 6.8 conformance defect, not part of Story 6.2's evidence implementation.

- **The bmad-dev-story completion dependency guard is vacuous because the dependency and follower markers are identical.** `StoryFinalRecordGenerationValidationTest.cs:40-58` configures the same text for both fields, and `:346-352` can therefore satisfy the positive dependency check with the follower itself. The current workflow ordering is correct, but the test cannot prevent a future bypass. Give the contract a distinct predecessor marker and assert its order inside the bounded gate. This belongs to Story 6.8's final-record workflow contract.

- **Dual skill-tree parity coverage trusts a hard-coded contract list.** `StoryFinalRecordGenerationValidationTest.cs:272-284` compares only files named by `Contracts`; a newly added completion surface can diverge between `.claude/skills` and `.agents/skills` without entering the comparison. Derive the relevant surface set from both trees and fail on additions, removals, or byte differences. This is a pre-existing Story 6.8 guard limitation.

- **The explicit review-commit authorization guard checks presence but not ordering.** `StoryFinalRecordGenerationValidationTest.cs:148-158` does not prove that authorization occurs before candidate preparation and both completion gates. A reordered workflow could prepare or validate an unauthorized candidate while retaining all required text. Add bounded ordering assertions in the Story 6.8 workflow conformance guard.

- **The Story 6.8 conformance guard permits an empty generated File List.** `StoryFinalRecordGenerationValidationTest.cs:291-299` proves the heading count and filters parsed references, but never requires at least one entry. A malformed or empty generated list can therefore pass that portion of the guard. Require a non-empty canonical entry set before validating paths. This is pre-existing final-record validation work rather than a Story 6.2 evidence change.

## Deferred from: code review pass 7 of 6-2-migrate-conversations-to-platform-owned-hosting (2026-07-30)

- **The generator invocation surface is proven by substring presence in Python source.** `StoryFinalRecordGenerationValidationTest.cs:111` (`GeneratorMustExistAndExposeTheContractedInvocationSurface`) asserts `generator.ShouldContain("\"--story\"")` and siblings, which pass if the flag string survives in help text, a comment, or dead code after the argparse registration is deleted. Nothing executes the generator or even its `--help`. For a gate whose thesis is "mechanical, not textual", the mechanism's own contract check is textual. Joins the pass-6 Story 6.8 guard set — fix together by executing `--help` (or parsing the argparse table) in the guard.

- **The File List guard's parser and heading counter disagree on line endings and bullet shape.** `StoryFinalRecordGenerationValidationTest.cs:295` counts `"\n### File List\n"` LF-only while the parser normalizes CRLF, so a CRLF checkout fails the exactly-one-heading assertion on a correct record; and the entry parser accepts only lines beginning exactly ``- ` ``, so an indented or differently bulleted `references/...` path evades the submodule-path prohibition. Same Story 6.8 guard family as the pass-6 deferred set. _(Restored to its originating pass-7 section on 2026-07-31: the pass-8 heading had been inserted above this bullet rather than below it, so a pass-7 finding was attributed to pass 8.)_

## Deferred from: code review pass 8 of 6-2-migrate-conversations-to-platform-owned-hosting (2026-07-30)

All entries below are Story 6.8 deliverable defects surfaced while reviewing Story 6.2's workflow/planning
range; they are routed to Story 6.8's in-progress review cycle rather than patched cross-story. Authoritative
detail lives in the 6.2 record's pass-8 Deferred section.

- **Embedded promotion gate ignores `SCOPE_NOT_EVALUATED`** (`generate_story_record.py` maps only `result != "pass"`), so a durable record can embed a vacuous PASS the workflow surfaces would fail — reachable with empty declarations and `--baseline` equal to the candidate.
- **Single-quoted frontmatter scalar with trailing comment fails revision resolution** (`parse_yaml_scalar("'sha' # comment")` keeps the quote), yielding false `BASELINE_NOT_TRUSTWORTHY`/`CANDIDATE_NOT_FINAL` on correct fields.
- **Uncommitted gitlink drift in an undeclared submodule is invisible to every record guard** — `--ignore-submodules=all` porcelain, mtime-only staleness, and committed-range candidate binding all miss a worktree-level pointer move that changes compile inputs under `-p:UseHexalithProjectReferences=true`.
- **Untested generator branches:** `--require-remote` pass-through to the embedded checker and the sprint-status output-target allowance are executed by no pytest; all TRX parsing is pinned by synthetic `write_trx` fixtures only.
- **Parsing/edge batch:** UTF-8 BOM voids frontmatter; a root-level story derives `./sprint-status.yaml` (never matches a git path); YAML block-scalar indicators pass as non-empty skip reasons; `"**Final record** —"` substring anywhere flips historical classification to `malformed-generated`; live/historical modes disagree on a test skipped in two projects; markers quoted in story prose hijack `record_anchor`; `HEAD` is resolved at three unsnapshotted points per run; the legacy 7-column shim fabricates `executed = total − skipped`; `pre_parse_output_format` honors the first `--format` token while argparse honors the last.
- **Textual enforcement gaps:** `completion_surface_violations` accepts required substrings anywhere in a file and the gate-span test walks `.agents/skills` only; `bmad-code-review` step-04 candidate step 5 names no blocker/HALT on violation and contradicts the record gate's TRX-dirt allowance; the "insert between `### File List` and `### Boundary Confirmation`" wording invites a duplicate heading the next run blocks on with remediation text that forbids the escape edit.
- **Story 6.8 record bookkeeping:** the blocker/warning code tables are stale against the shipped generator (constraint #5 requires same-change table updates); three resolved first-pass decision checkboxes were never reconciled; `allowed_skipped_tests` still blesses the now-mandatory AppHost runtime boundary lane.

## Deferred from: code review pass 9 of 6-2-migrate-conversations-to-platform-owned-hosting (2026-07-31)

Surfaced while reviewing Story 6.2's promoted submodule ranges — the chunk passes 5 through 8 each deferred
as "promoted submodule ranges remain a separate review chunk". Authoritative detail lives in the 6.2 record's
pass-9 Deferred section. Entries touching `references/` are defects in promoted sibling code, recorded here
for the owning module rather than patched cross-repository.

- **`RepositoryProjectPaths` downgrades a correctness invariant to a comment, justified against the wrong repository.** The removed doc text asserted the probe order mirrors `$(Hexalith*Root)` precedence, which is what guaranteed the AppHost never compiles one csproj and launches another. The replacement NOTE admits candidate 4 (`<root>/Hexalith.<Module>/`) outranks `references/` and defends it with "No such directory exists in this repository" — but *this repository* is EventStore, while the consumer that drives the code is Conversations (`ConversationsAppHostTopology.cs:79`). Already tracked as EventStore Story 3.3 deferred work; fix by evaluating candidates mechanically or failing when more than one exists.
- **AC5 release evidence is bound to superseded commits on every axis.** `projection-read-store-population-proof-v2.json` pins candidate `b261fe20`, `eventStorePromotion.commit` `defb426f`, Tenants `b0451298`, Memories `4a6f0d33`; none matches the current recorded (`a40ab8a`/`33abe27`) or promoted (`e4618d9`/`625061b`) values. Subsumed by the three red evidence guards already pending regeneration.
- **`require_remote: true` verifies a local remote-tracking cache, not the remote.** `verify_submodule_promotion.py:469` runs `git for-each-ref --contains` over `refs/remotes/` with no fetch, and the conformance guard's supposedly independent re-derivation issues the identical local query. A branch force-pushed backwards or deleted upstream still reports `remote_available: true`, so nothing distinguishes "reachable upstream" from "our cache happens to contain it". Needs an out-of-band reachability check recorded in the evidence, or a warning code marking the answer cache-derived.
- **No CI job or test executes the promotion gate at the live candidate.** Conversations has no `.github/workflows` directory at all, and the only mechanical trace of the gate is a hand-transcribed JSON blob asserted with hardcoded literals from a run at superseded candidate `b261fe2` (`ProjectionReadStorePopulationProofValidationTest.cs:171`). An additional undeclared gitlink moving today changes no assertion. Needs a guard that re-derives `changed_gitlinks` at HEAD and requires the undeclared set to equal a disclosed allowlist.
- **`InMemoryReadModelStore` cannot model expiry, so every TTL-dependent edge is untestable.** `TrySaveWithTimeToLiveAsync` records `LastTimeToLive` and delegates to `TrySaveAsync`; entries never expire, the nested batch accessor does not override the TTL overload at all (so batch-path TTL is silently dropped in every test), and `LastTimeToLive` is a single unsynchronized global slot shared across all store names and keys. This makes the dedupe-window, post-expiry verification, and ledger-resurrection branches unreachable in tests. Needs `TimeProvider`-backed expiry honored on read.
- **`/project/v2/reconcile` is consumed but exercised at no boundary.** Conversations implements `IAsyncDomainProjectionReconciliationHandler` (`ConversationAsyncProjectionHandler.cs:33`), yet the route appears nowhere in `src`, `tests`, or `docs`. The host-composition route theory asserts six endpoints and not this one; all three reconcile tests call the handler method directly; the gateway lane never populates a terminal-route set, so `ReconcileTerminalRoutesAsync` never fires. Leaving the endpoint unmapped, or letting the route-catalog fingerprint diverge, would 400 every reconciliation with no test going red. Needs a live reconcile lane.
- **The dispatcher's new empty-history rejection is shadowed by a handler-level test that bypasses it.** `ValidateRebuildEventHistory` now rejects `events.Count == 0`, but Conversations' only empty-rebuild assertion calls `PrepareRebuildAsync` directly, which the dispatcher never reaches because it rejects before routing to handlers. Reverting the clause fails no Conversations test. Needs a `DomainProjectionDispatcher.RebuildAsync` assertion with an empty event array.

### Routed to Hexalith.EventStore from pass 9 (2026-07-31)

These are defects in promoted EventStore code that Conversations consumes. They are NOT applied in this
repository: editing a declared submodule dirties it (`SUBMODULE_DIRTY_TRACKED`) and blocks the promotion
gate. Each is stated with the evidence gathered during pass 9 so the owning repository can act without
re-deriving it. Conversations consumes the fix by advancing the EventStore gitlink once it lands upstream.

- **[HIGH]** The promoted `AddDataProtection()` registers a per-replica ephemeral key ring with no application name and no key persistence, while Conversations relies on it for list-cursor integrity and registers no Data Protection of its own — the same repository's own helper does `AddDataProtection().SetApplicationName(applicationName)` (`EventStoreDataProtectionServiceCollectionExtensions.cs:72`). Cursors minted by one replica cannot be unprotected by another and every restart invalidates outstanding cursors, against the binding rule "Conversation URLs/permalinks that encode temporal cursors must re-resolve identically" (`project-context.md:136`) (`references/Hexalith.EventStore/src/Hexalith.EventStore.DomainService/EventStoreDomainServiceExtensions.cs:343`)
- **[HIGH]** Reconciled terminal routes settle the retry ledger without advancing the idempotency record or the delivery checkpoint — `ReconcileTerminalRoutesAsync` results feed only `terminalRoutes.ExceptWith(...)` / `settledRoutes.UnionWith(...)`, while the normal success path calls `idempotencyCoordinator.CompleteAsync(...)` (`:557`) and `checkpointStore.SaveDeliveredSequenceAsync(...)` (`:570`). A route that goes `Failed` → reconciled `Completed` leaves EventStore believing the sequence never delivered, so a later at-least-once redelivery is admitted as new work; the only remaining dedupe is Conversations' TTL-bounded ledger, which compounds with the finding below (`references/Hexalith.EventStore/src/Hexalith.EventStore.Server/Projections/NamedProjectionDispatchCoordinator.cs:613`)
- **[HIGH]** Operation TTL entered the frozen-v1 batch fingerprint, so changing `RedeliveryWindow` bricks every in-flight resumable batch — Conversations passes `_ledgerTimeToLive` (`= options.RedeliveryWindow`) as the dispatch-ledger operation's TTL, and that value is now hashed into the fingerprint while `Version` still reads v1. An operator edit, or a rolling deployment briefly running two replicas with different values, makes a resumed batch compute a different fingerprint for the same logical dispatch → durable `IdentityConflict` that never self-heals. TTL is a storage-retention hint, not value identity (`references/Hexalith.EventStore/src/Hexalith.EventStore.Client/Projections/ReadModelBatchFingerprint.cs:55`)
- **[MEDIUM]** The batch marker is written with the no-TTL overload while its ledger operation carries a TTL, so post-expiry staging verification reports `Indeterminate` forever — `VerifyOperationKeysAsync` returns false for any write op whose key no longer exists, and the marker outlives the expiring ledger key. Either exclude TTL-bearing operations from verification or give the marker a TTL at least equal to the maximum operation TTL (`references/Hexalith.EventStore/src/Hexalith.EventStore.Client/Projections/ReadModelBatchProtocol.cs:432`)
- **[MEDIUM]** `GetManyAsync` degenerates to serial 1+N round trips exactly when batches are in flight — every envelope-wrapped key awaits `ResolveVisibleAsync` one at a time inside the loop, ignoring the `parallelism` argument, and each such call itself issues two reads. A 100-key chunk under an active batch costs up to 201 sequential round trips, reintroducing the N+1 the project rules forbid (`project-context.md:139`) (`references/Hexalith.EventStore/src/Hexalith.EventStore.Client/Projections/DaprReadModelStore.cs:113`)
- **[MEDIUM]** A duplicate key in the Dapr bulk response crashes the whole page with an unmapped `InvalidOperationException` from `.Single()`, pre-empting Conversations' own clearer duplicate diagnostic; use `First()` with an explicit conflict check or a typed exception naming the key (`references/Hexalith.EventStore/src/Hexalith.EventStore.Client/Projections/DaprReadModelStore.cs:99`)
- **[MEDIUM]** One corrupt row poisons an entire bulk page — the per-key `Deserialize<TValue>` has no try/catch, so a single schema-evolved or partially written row aborts `GetManyAsync` and takes a whole conversation list page down, where the single-key path would degrade one row. This contradicts the rule that projection reads surface degraded state rather than failing wholesale (`project-context.md:134`) (`references/Hexalith.EventStore/src/Hexalith.EventStore.Client/Projections/DaprReadModelStore.cs:117`)
- **[MEDIUM]** `ReadModelBulkEntry.ETag` is documented as "null when absent" but can be `string.Empty` for envelope-wrapped reads, conflating "absent" with "no stable ETag, batch in flight" — a caller treating non-null as usable performs a CAS with `""` and silently gets create-only semantics. Normalize at the bulk boundary or model the three states explicitly (`references/Hexalith.EventStore/src/Hexalith.EventStore.Client/Projections/IReadModelBulkStore.cs:30`)
- **[MEDIUM]** `IReadModelExpiringStore` and `IReadModelBulkStore` fall back to `DaprReadModelStore` when the registered `IReadModelStore` does not implement them, so a host or test that substitutes only `IReadModelStore` silently splits reads and TTL/bulk writes across two different backing instances. Throw at registration instead of falling back (`references/Hexalith.EventStore/src/Hexalith.EventStore.Client/Registration/ReadModelStoreServiceCollectionExtensions.cs:40`)
- **[MEDIUM]** The new `RedeliveryWindow >= RetryMaxDelay + RetryLeaseDuration` cross-field rule can make a previously valid configuration fatal, and it surfaces as a 500 at request time rather than a startup failure — `options.Validate()` runs inside `ReconcileAsync` and the endpoint catches only `ProjectionDispatchValidationException`, so `ArgumentOutOfRangeException` escapes. The same throw also fires from Conversations' handler constructor at DI resolution. Validate once at startup via `IValidateOptions<T>`, and bound both delays before the addition to avoid `TimeSpan` overflow (`references/Hexalith.EventStore/src/Hexalith.EventStore.Client/Projections/ProjectionDispatchOptions.cs:123`)
- **[MEDIUM]** An empty rebuild history is now rejected as `MalformedOutcome`, a terminal non-retryable code that misattributes a well-formed empty request as malformed — the change is undocumented in the promoted range, and operators debugging a rebuild get a misleading reason. Use a distinct reason code and confirm no Conversations path (redaction, retention purge) legitimately presents a zero-event prefix (`references/Hexalith.EventStore/src/Hexalith.EventStore.DomainService/DomainProjectionDispatcher.cs:647`)
- **[MEDIUM]** `DomainProjectionRebuildRejectedException.ReasonCode` bypasses the reason-code bound applied to every other outcome — the catch constructs `ProjectionDispatchOutcome` directly, skipping `NormalizeOutcome` → `IsValidReasonCode` (length and ASCII), so a long or non-ASCII code escapes into the response envelope where the coordinator rejects the whole outcome, turning a precise terminal rejection into an unexplained indeterminate (`references/Hexalith.EventStore/src/Hexalith.EventStore.DomainService/DomainProjectionDispatcher.cs:472`)
- **[MEDIUM]** Terminal routes are reconciled forever for any domain that has not adopted the seam — a handler that does not implement `IAsyncDomainProjectionReconciliationHandler` returns `UnsupportedCapability`, and routes leave the set only on `Completed`/`AlreadyCompleted`, so every retry scan issues a fresh service invocation for work that can never settle. Conversations implements the seam, so this is a platform defect Conversations promotes onto its siblings; bound it with a reconcile-attempt count (`references/Hexalith.EventStore/src/Hexalith.EventStore.Server/Projections/NamedProjectionDispatchCoordinator.cs:726`)
- **[MEDIUM]** The "host stays authoritative" guards for `AddDaprClient` and `AddDataProtection` are order-dependent and their comments overstate them — both inspect only registrations made before the call, and Dapr's `AddDaprClient` uses `TryAddSingleton`, so a host configuring it *after* `AddEventStoreDomainService` silently loses its serializer/endpoint configuration to the SDK's unconfigured client. The comment claims the opposite for a call order nothing enforces or tests (`references/Hexalith.EventStore/src/Hexalith.EventStore.DomainService/EventStoreDomainServiceExtensions.cs:334`)
- **[LOW]** Consolidate the three divergent TTL-to-seconds conversions — `DaprReadModelBatchStateAccessor.ToTtlSeconds` (string, validates), `DaprReadModelStore.ToTtlSeconds` (long, validates), and the inlined `checked((long)Math.Ceiling(...))` in the fingerprint (no validation). Any future divergence changes the fingerprint relative to the value actually written, and the fingerprint is the frozen contract. Sub-second TTLs also collapse to one second and become fingerprint-identical, so reject TTLs below one second at the boundary rather than rounding (`references/Hexalith.EventStore/src/Hexalith.EventStore.Client/Projections/ReadModelBatchFingerprint.cs:55`)
- **[LOW]** The Aspire domain module now takes an unconditional `References`/`WaitFor` dependency on the EventStore resource with no opt-out and no note in the promotion, so every Conversations local run blocks until EventStore reports healthy; assert no reverse `WaitFor` edge exists in the AppHost compositions that use this extension, or the two deadlock at orchestration time (`references/Hexalith.EventStore/src/Hexalith.EventStore.Aspire/HexalithEventStoreDomainModuleExtensions.cs:73`)

## Deferred from: code review pass 10 of 6-2-migrate-conversations-to-platform-owned-hosting (2026-07-31)

- **[MEDIUM]** The AppHost lane's tenant-seeding step has no positive proof of effect. `SeedTenantAccessProjectionAsync` asserts only HTTP 200, and `MapProcessingResult` returns `Results.Ok()` for `SkippedUnknownEventType`, `SkippedNoHandlers`, `SkippedAggregateMismatch`, and `FailedInvalidPayload` — so a renamed `Hexalith.Tenants.Contracts.Events.TenantCreated`, a drifted payload shape, or the hard-coded `Role = 3` ceasing to mean `TenantReader` all pass, and the regression surfaces minutes later as an unattributed `PollForProjectedReadModelAsync` timeout that blames the projection boundary. Pass 10 attempted a probe twice and removed it both times rather than ship a broken strengthening: the `conversation-detail` query cannot be used because its denial shapes are deliberately indistinguishable (unauthorized, cross-tenant, and nonexistent all return `Forbidden` — see `DetailDenialPathsShouldShareSameShape`), and the `conversation-list` retry returned HTTP 500 because that handler ignores `aggregateId` and deserializes `query.Payload`, which the shared `SubmitQueryAsync` helper sends as empty bytes. A working probe needs the list query's real payload envelope (a serialized `ListConversationsPayload`), after which an admitted tenant reads `Current` with zero rows and an unadmitted caller reads `Forbidden` (`tests/Hexalith.Conversations.AppHost.Tests/ConversationsAppHostRuntimeBoundaryTest.cs:283`)

- **[HIGH]** Projection freshness is not reproducible across a full replay, and the instability leaks into documented domain content. `ConversationProjectionMaterializer.cs:127` computes `builder.LastAppliedTimestamp ?? projectionGeneratedAt`, so when replayed events carry no usable timestamp the rebuilt projection stamps **wall-clock time** instead of an event-derived one. Measured live on 2026-07-31: after derived-state deletion and full replay, `LastAppliedEventTimestamp` differed from the pre-deletion value. It does not stop at the freshness field — `:324` and `:382` resolve participant and file-reference `occurredAt` as `participant.OccurredAt ?? freshness.LastAppliedEventTimestamp`, so every item whose own `OccurredAt` is null inherits the same unstable value into a field the projection contract documents as domain content ("the projected time the participant became part of the record"). Consequence: the AC6 release evidence asserts `queryResultsEquivalentToPreDeletion`, and that claim is true only because the equivalence normalizer stripped these fields at every nesting depth — which is why nine prior passes never observed it. Deferred from Story 6.2 as a production behaviour change outside a hosting migration's scope; Story 6.2 discloses the weakness with its measured cause in the AC6 evidence and keeps `occurredAt` participating in the equivalence assertion. A fix must make replay reproduce event-derived timestamps, or the contract must stop calling these fields domain content (`src/Hexalith.Conversations.Server/Projections/ConversationProjectionMaterializer.cs:127`)

- **[HIGH]** Give Conversations a durable, event-fed tenant access projection with freshness and sequence/gap detection, replacing the platform-default `InMemoryTenantProjectionStore` that `AddHexalithTenants` registers when no other `ITenantProjectionStore` is supplied (`references/Hexalith.Tenants/src/Hexalith.Tenants.Client/Registration/TenantServiceCollectionExtensions.cs:84-88`). Conversations registers no replacement, so the tenant access projection is per-replica and non-durable: after a restart, or on a second replica, DAPR never redelivers acked events and that instance's projection stays empty for every pre-existing tenant. Because tenant admission fails closed, the symptom is denial of legitimate callers rather than an error, and one replica can admit a request its sibling denies. `project-context.md:54` assigns the local event-fed tenant access projection to Conversations and `:57` requires production projections to track freshness and sequence/gap behavior, so this is Conversations-owned work, not a platform default to live with. Deferred from Story 6.2 by decision D2 resolution (c) on 2026-07-31 — a durable projection is a feature, not a hosting migration, and folding it into a story already nine review passes deep would widen it again. Story 6.2 discloses a single-replica-only deployment constraint instead; that disclosure must be withdrawn when this lands (`src/Hexalith.Conversations.Server/TenantAccess/ConversationTenantAccessService.cs:22`)

## Deferred from: code review pass 11 of 6-2-migrate-conversations-to-platform-owned-hosting (2026-07-31)

- The AppHost production-boundary lane is load-sensitive at startup. `WaitForResourceHealthyAsync` returning
  does not guarantee the Aspire-assigned endpoint is accepting connections: running the lane immediately
  after the ~4.5-minute IntegrationTests lane reproduced `HttpRequestException: Connection refused
  (localhost:40397)` on a run that took 368 seconds instead of the usual ~60. Measured once, not reproducible
  on demand, so it is disclosed rather than patched — a connect-retry asserted as a fix without a
  demonstration would be the unverifiable strengthening pass 10 removed. A separate DAPR cold-start mode
  (HTTP 500 from `/api/v1/commands` with `Standard-AttemptTimeout` then `Standard-TotalRequestTimeout` and no
  domain-side error, ~1 run in 4) **is** fixed, by a bounded 5xx-only invocation-readiness window.
  Consequence for anyone reading a red run: check both signatures before concluding the production boundary
  regressed. [tests/Hexalith.Conversations.AppHost.Tests/ConversationsAppHostRuntimeBoundaryTest.cs:99]
- The live lanes cannot run while another Aspire application is up on the same machine, and the failure does
  not say so. Measured during pass 11: `ConversationGatewayLiveFixture` failed with `daprd exited with code 1
  during the health check` on two consecutive runs, and `ss -ltn` showed a concurrent session's Aspire `dcp`
  process holding the DAPR defaults **3500**, **50001**, **50101**, **50201**, and **50301**. Nothing in the
  Conversations tree was at fault. The fixture already randomizes its own app ports; what it cannot do is
  share the fixed DAPR control-plane ports. Either the fixture should detect the collision and say so, or the
  lane needs a documented "no other AppHost running" precondition — silently reporting a bare daprd exit code
  sends the reader looking for a projection defect that is not there.
  [tests/Hexalith.Conversations.IntegrationTests/Projections/ConversationGatewayLiveFixture.cs:561]

## Deferred from: code review pass 12 of 6-2-migrate-conversations-to-platform-owned-hosting (2026-08-01)

- **[HIGH] Historical verification does not enforce candidate finality.** Live generation calls
  `evaluate_candidate_binding` and blocks when any non-record-output path or root gitlink changes after the
  recorded candidate. `verify_historical` re-derives only the baseline-to-`file_list_commit` range and never
  applies that check or cross-checks the rendered `### Candidate Binding` section. The failure is reachable:
  the Story 6.2 record at commit `f62a9d0` still named candidate `dd656eeb`, while
  `dd656eeb..f62a9d0` changed the AppHost runtime-boundary test and release evidence, yet historical mode
  returned `pass`. Reapply the committed candidate-finality invariant in historical mode while allowing only
  declared final-record outputs after the candidate, and add a regression covering a later edit to an
  already-listed non-output path. [_bmad/scripts/generate_story_record.py:1359,1806]

- source_spec: none
  summary: Implement Story 7.2 to derive test, path, candidate, submodule, and gitlink facts mechanically.
  evidence: Split from the requested mechanical final-record outcome because v9 defines fact extraction as an independently shippable story after the Story 7.1 generator core.

- source_spec: none
  summary: Implement Story 7.3 to integrate final-record generation into every blocking completion transition.
  evidence: Split from the requested mechanical final-record outcome because v9 gives workflow integration its own predecessor, rollback boundary, acceptance scenarios, and final record.

- source_spec: none
  summary: Implement Story 7.4 to verify historical mode and the complete required fault-injection matrix.
  evidence: Split from the requested mechanical final-record outcome because v9 makes historical verification and non-vacuity proof a separate successor story after workflow integration.

- source_spec: `_bmad-output/initiative-conversations/archive-v6/spec-7-1-define-the-final-record-schema-and-deterministic-generator-core.md`
  summary: Implement the additive deterministic v2 generator core, contract-mode CLI, paired JSON/Markdown outputs, and Story 7.1 final record.
  evidence: Split from the schema-contract slice after the 1922-token draft exceeded the workflow limit; published v9 currently couples both scopes, so execution requires an approved authority amendment that preserves the existing obligation mapping.

- source_spec: `_bmad-output/initiative-conversations/archive-v6/spec-7-1-schema-checkpoint-authority-publication.md`
  summary: Make managed planning publication crash-atomic for concurrent readers and process termination.
  evidence: Review confirmed the pre-existing multi-file replacement uses in-process rollback but cannot prevent readers from observing mixed generations or recover from process termination; redesigning publication storage exceeds this authority-only correction.

- source_spec: `_bmad-output/implementation-artifacts/spec-v13-additive-current-proof-supersession.md`
  summary: Expand the frozen V13 I/O matrix to cover HEAD-not-descendant, omitted tests, skipped/not-run, and empty-ledger modes already enforced in code.
  evidence: Review found these failure modes implemented and partly tested, but the frozen matrix still lists only four rows; amending frozen intent needs a human renegotiation.

- source_spec: `_bmad-output/implementation-artifacts/spec-v13-additive-current-proof-supersession.md`
  summary: Clarify or remove unused `not-applicable` from V13 current-proof resultSemantics.
  evidence: Authority/resultSemantics advertise `not-applicable`, but the route never emits it and docs do not define a valid production case.

- source_spec: `_bmad-output/implementation-artifacts/spec-v13-additive-current-proof-supersession.md`
  summary: Add schemas for current-proof evidence and decision documents.
  evidence: Contract and authority have schemas; evidence/decision JSON are validated only by publisher/tests convention, not by dedicated schema files.

- source_spec: `_bmad-output/implementation-artifacts/spec-v13-additive-current-proof-supersession.md`
  summary: Enrich current-proof Markdown evidence with assertion ledger, gitlink objectIds, and test diagnostics.
  evidence: JSON carries the audit detail; Markdown is a short boundary summary insufficient for offline PASS audit without opening JSON.

- source_spec: `_bmad-output/implementation-artifacts/spec-v13-additive-current-proof-supersession.md`
  summary: Leave unrelated dirty `epic-7-context.md` out of V13 closure or reconcile it in its owning story.
  evidence: The file remains unstaged beside the V13 work and is outside the additive current-proof scope.

- source_spec: `_bmad-output/implementation-artifacts/spec-fix-root-commitlint-tooling.md`
  summary: Add tracked root commit-message and pre-push hooks plus a blocking CI commitlint regression gate.
  evidence: Review confirmed the new pinned validator fixes manual `/pushall` validation but the pre-existing root still has no normally executed hook or CI lane that installs the lockfile, exercises the policy matrix, and validates commit ranges; those enforcement changes were explicitly outside this minimal blocker fix.

## Deferred from: E6-REMEDIATION A3 (declaring-type guard, 2026-08-18)

- **[MEDIUM] Consumer-callability is proven by parsing, not by the compiler.** A3 replaced the vacuous
  whole-file `AssertDeclaringTypeIsPublic` (which passed whenever *any* type in the file was public) with
  containing-type resolution: each matched member is now bound to its enclosing brace-balanced type span,
  and every enclosing type must be public. That closes the retrospective finding and is covered by
  `ConsumerReachabilityShouldBindEachMemberToItsDeclaringType`. It remains a text oracle: it can still be
  fooled by constructs the span parser does not model (conditional compilation that survives the strip pass,
  exotic generic/constraint layouts, partial types split across files). The stronger oracle is a compiled
  fixture in a separate assembly that references each declared API, so a non-callable member fails at
  compile time rather than at regex time. Deferred rather than executed because it adds a build/restore
  surface referencing submodule assemblies to the conformance lane and the preflight job, which is not
  appropriate under the active implementation hold.
  [tests/Hexalith.Conversations.Conformance.Tests/ArchitecturePlanningAuthorityValidationTest.cs:1209]

- source_spec: sprint-change-proposal-2026-08-18-e6-remediation-a3.md
  summary: Prove platform API consumer-callability with a compiled cross-assembly fixture instead of source parsing.
  evidence: Approved as a separately scheduled successor in §4.7 of the A3 proposal; the retrospective accepts either containing-type parsing or a compiled fixture, and A3 shipped the former.

- source_spec: none
  summary: Make F-10 hermetic and close E6-REMEDIATION actions A2 and A3 through their approved lifecycle gates.
  evidence: Split from the approved Epic 16 planning-authority publication because the F-10 test repair and A2/A3 lifecycle closure are independently shippable and would otherwise mix implementation evidence with a separate planning-candidate publication.

- source_spec: `_bmad-output/implementation-artifacts/spec-restore-lifecycle-evidence-gates-after-bmad-6-12.md`
  summary: Bound the LIFECYCLE_GATE_GUTTED token scan to the gate section instead of scanning to end of file.
  evidence: check_lifecycle_gate_preflight.py:101 uses text[gate:]; verified none of the six required tokens occurs after the gate in any of the five routes today, so it is currently sound, but it mirrors the verifier's pre-existing text[marker:] span and would silently weaken if any of those words later appears downstream.

- source_spec: `_bmad-output/implementation-artifacts/spec-restore-lifecycle-evidence-gates-after-bmad-6-12.md`
  summary: Detect a new or resurrected upstream lifecycle route that ships without a gate.
  evidence: LIFECYCLE_GATE_UNDECLARED_ROUTE only fires on files that already contain the gate marker, and validate_active_routes only checks declared paths, so a BMAD release adding an ungated status-writing route passes both gates. Needs an inverse scan for LIFECYCLE_TOKENS text in undeclared files.

- source_spec: `_bmad-output/implementation-artifacts/spec-restore-lifecycle-evidence-gates-after-bmad-6-12.md`
  summary: Make the pre-commit hook validate staged content rather than the working tree.
  evidence: .githooks/pre-commit:25 passes --repository "$repo_root", so a gate gutted only in the index commits cleanly while the clean worktree passes. Correct fix needs a stash or temp checkout of staged blobs, which is more than a direct correction.

- source_spec: `_bmad-output/implementation-artifacts/spec-restore-lifecycle-evidence-gates-after-bmad-6-12.md`
  summary: Normalize the restored gate prose across the five routes onto baseline_commit and one command contract.
  evidence: bmad-build-auto/step-04-review.md uses {baseline_revision} three times while every other route and the spec frontmatter use baseline_commit; confirmed identical at 63a1a2d, so it is pre-existing prose re-frozen verbatim rather than a regression from this change.

- source_spec: `_bmad-output/implementation-artifacts/spec-restore-lifecycle-evidence-gates-after-bmad-6-12.md`
  summary: Gate bmad-build/sync-sprint-status.md, the helper that performs the development_status write.
  evidence: It is a real lifecycle writer excluded from ACTIVE_ROUTE_PATHS by an explicit spec decision; all four current call sites pass in-progress or review and never done, so the exposure is limited, but the exclusion deserves a tracked entry rather than only a sentence in a closing spec.

- source_spec: `_bmad-output/implementation-artifacts/spec-restore-lifecycle-evidence-gates-after-bmad-6-12.md`
  summary: Move the Epic 6 v8 exception out of the evergreen context-workflow skills into the epic's own authority artifact.
  evidence: A paragraph naming epic-6-authority-2026-08-01-v8, FR-10-FR-16 and SM-C2 is embedded in all four context-workflow files and is now load-bearing in test_context_workflow_token_faults_fail_without_touching_files; every future epic pays the token cost and the guard is pinned to one epic's wording. Restored verbatim from 63a1a2d, so pre-existing.

- source_spec: `_bmad-output/implementation-artifacts/spec-restore-lifecycle-evidence-gates-after-bmad-6-12.md`
  summary: Derive the route-inventory count from one frozen constant and cross-check WORKFLOW_GATE_CONTRACTS against LOGICAL_ROUTE_PATHS.
  evidence: The counts 10 and 5 are restated across verify_evidence_boundary.py, test_verify_evidence_boundary.py, test_check_lifecycle_gate_preflight.py and test_verify_submodule_promotion.py, and no assertion ties WORKFLOW_GATE_CONTRACTS to the verifier inventory, so the next inventory change repeats a multi-file edit and can drift silently.

- source_spec: none
  summary: Implement the Story 7.1 deterministic generator core, remaining acceptance criteria, and candidate-bound final-record outputs.
  evidence: Split from `/bmad-build 7.1` because V17 lifts the hold for `7.1-SCHEMAS` only; the generator, AC-7.1-02 through AC-7.1-06, and Story 7.1 final records must wait until that checkpoint completes.

- source_spec: `_bmad-output/implementation-artifacts/spec-v19-v20-successor-authority-correction.md`
  summary: Reconcile the stale Auto Run Result in the approved Story 7.1 semantic specification with its later human-resolved V19/V20 authority chain.
  evidence: Review confirmed the semantic source's tail still describes the authority questions as unresolved even though its earlier human-resolution section resolves them; this correction must preserve that source byte-identically, so cleanup belongs to a separately authorized change.

- source_spec: `/home/administrator/projects/hexalith/conversations/_bmad-output/implementation-artifacts/spec-implement-agents-ci-cd.md`
  summary: Add an operator-controlled reconciliation workflow for a partially published Hexalith.Agents release.
  evidence: A sequential six-package NuGet push can fail after immutable side effects, while the collision-failing policy intentionally prevents an automatic retry; safe recovery needs a separately specified identity, hash, source, authorization, and already-published-package verification contract rather than a small CI/CD patch.

- source_spec: `/home/administrator/projects/hexalith/conversations/_bmad-output/implementation-artifacts/spec-publish-conversations-nuget-packages.md`
  summary: Add a post-publication NuGet symbol-server consumption probe for every Conversations portable PDB.
  evidence: `dotnet nuget push` uploads the adjacent `.snupkg` and fails on synchronous upload rejection, but NuGet.org validates and indexes symbols asynchronously; proving later availability requires extracting each portable-PDB signature and querying `symbols.nuget.org`, which is broader than a direct release-boundary correction.

- source_spec: `/home/administrator/projects/hexalith/conversations/_bmad-output/implementation-artifacts/spec-v23-story-7-1-entry-authority-successor.md`
  summary: Verify whether same-name candidate and protected planning-authority checks can ambiguously satisfy the repository's external required-check policy.
  evidence: The repository-owned workflow separates unprivileged `pull_request` validation from the `pull_request_target` protected-main job, but authenticated classic branch-protection or ruleset configuration is unavailable; the exact externally configured required-check names and app identities would settle whether the candidate check can mask the protected verdict.

- source_spec: `/home/administrator/projects/hexalith/conversations/_bmad-output/implementation-artifacts/spec-v23-story-7-1-entry-authority-successor.md`
  summary: Verify whether introducing the event-qualified protected authority check name requires an externally coordinated required-check migration.
  evidence: The pre-land request is intentionally fail-closed and no repository-owned branch-rule migration consumer exists, but authenticated branch-protection state is unavailable; the configured required-check names and enforcement transition would settle whether the name change can create a merge deadlock.
- source_spec: `/home/administrator/projects/hexalith/conversations/_bmad-output/implementation-artifacts/spec-v24-story-7-1-entry-authority-tooling-successor.md`
  summary: Define repository-wide canonical filtered-byte handling for generated tooling manifests on line-ending-converting checkouts.
  evidence: The pre-existing worktree binding hashes raw bytes while Git may normalize them under `core.autocrlf`; an approved filtered-byte policy or tracked line-ending rule would settle the canonical staging representation without widening this exact-eight transaction.
- source_spec: `/home/administrator/projects/hexalith/conversations/_bmad-output/implementation-artifacts/spec-v24-story-7-1-entry-authority-tooling-successor.md`
  summary: Define a repository-wide maximum size policy for prospective planning-tool input files.
  evidence: The pre-existing initial worktree reader is unbounded for an already oversized regular file; an approved maximum input size and compatibility audit would settle the safe cap without inventing one inside this story.
- source_spec: `_bmad-output/initiative-conversations/tickets/epic-reliable-mechanical-completion-records/tickets/story-define-the-final-record-schema-and-deterministic-generator-core-plan.md`
  summary: The v2 generator binds JUnit results to the candidate only by mtime, so it misses partial or interrupted runs, results from another checkout, submodule worktree HEADs that differ from the gitlinks, and skip-worktree or ignored test inputs.
  evidence: Story 7.1 review (edge-case and blind hunters). The staleness check is `mtime_ns < %ct`, and the exit code is inferred from the JUnit content. Story 7.2 ("derive test, path, candidate, submodule, and gitlink facts") owns this derivation.
- source_spec: `_bmad-output/initiative-conversations/tickets/epic-reliable-mechanical-completion-records/tickets/story-define-the-final-record-schema-and-deterministic-generator-core-plan.md`
  summary: The v2 generator copies the inventory digest and predecessors from the contract, never compares bundle rows to the candidate blobs, and does not consult the contract's resultSemantics exit-code classes.
  evidence: Story 7.1 review (blind hunter). The `record["inventory"]` and `record["predecessors"]` fields are passed through from the contract, and `v2_authority` checks only that the bundle digest matches the bundle itself. Story 7.2 should derive these.

## Deferred from: code review of spec-7-1-define-the-final-record-schema-and-deterministic-generator-core-3.md (2026-09-23)

- source_spec: `_bmad-output/initiative-conversations/tickets/epic-reliable-mechanical-completion-records/tickets/story-define-the-final-record-schema-and-deterministic-generator-core-plan.md`
  summary: No test exercises the v2 check that a scenario's derived exit code must be in the contract's `resultSemantics.passExitCodes`.
  evidence: Chunk A+B review (verification gap). Removing the condition at `_bmad/scripts/generate_story_record.py:3517` still passes all 76 `v2_` tests, because every fixture uses the 7.1 contract, where `passExitCodes` is `[0]`. Add the test when the first contract with non-default `passExitCodes` lands.

## Deferred from: code review of spec-7-2-derive-test-path-candidate-submodule-and-gitlink-facts.md (2026-09-24)

- source_spec: `_bmad-output/initiative-conversations/tickets/epic-reliable-mechanical-completion-records/tickets/story-derive-test-path-candidate-submodule-and-gitlink-facts-plan.md`
  summary: Story 7.2 TRX freshness is mtime-only, so results from binaries not built from the candidate (for example `--no-build` runs or copied TRX files) are accepted.
  evidence: Story 7.2 review (blind and edge-case hunters). `v2_story_7_2_measurements` compares TRX mtimes with the candidate commit time and bound source mtimes only; the v1 route's `derive_test_build_manifest` binary-revision check is not reused.
- source_spec: `_bmad-output/initiative-conversations/tickets/epic-reliable-mechanical-completion-records/tickets/story-derive-test-path-candidate-submodule-and-gitlink-facts-plan.md`
  summary: Story 7.2 never compares initialized submodule worktree HEADs with the candidate gitlinks, so tests compiled against a different submodule checkout are accepted as candidate measurements.
  evidence: Story 7.2 review (edge-case hunter). With `UseHexalithProjectReferences=true`, submodule worktrees are compile inputs. The story forbids traversing submodules, so an owner decision is needed on whether a read-only HEAD comparison is permitted.

## Deferred from: code review of spec-7-2-derive-test-path-candidate-submodule-and-gitlink-facts.md (2026-09-25)

- source_spec: `_bmad-output/initiative-conversations/tickets/epic-reliable-mechanical-completion-records/tickets/story-derive-test-path-candidate-submodule-and-gitlink-facts-plan.md`
  summary: Story 7.2 test-project selection and approved-skip handling are exercised only on idealized fixtures.
  evidence: Review pass 2 (verification gap). The fixture `.slnx` holds only `tests/` projects, while the real one also has seven `src/` projects and `File` entries. `allowed_skipped_tests` is always `[]`, and approved skips are tested only on the v1 route. Dropping the `startswith("tests/")` filter at `_bmad/scripts/generate_story_record.py:3993`, or mis-keying the skip lookup at `:4051`, would still pass every test. Add the fixtures when a contract first approves a skip.

- source_spec: `/home/administrator/projects/hexalith/conversations/_bmad-output/initiative-conversations/tickets/epic-reliable-mechanical-completion-records/tickets/story-derive-test-path-candidate-submodule-and-gitlink-facts-plan.md`
  summary: Add a duplicate-path declaration regression test for the root submodule checker.
  evidence: The checker rejects duplicate .gitmodules paths, but its three current tests do not exercise that guard; a future removal could let CI accept an ambiguous declaration.

- source_spec: `/home/administrator/projects/hexalith/conversations/_bmad-output/initiative-conversations/tickets/epic-reliable-mechanical-completion-records/tickets/story-derive-test-path-candidate-submodule-and-gitlink-facts-plan.md`
  summary: Restore CI coverage for still-current API and legal-rule assertions in the archived architecture conformance class.
  evidence: CI excludes the whole ArchitecturePlanningAuthorityValidationTest class although it still contains public API and legal-rule tests.

- source_spec: `/home/administrator/projects/hexalith/conversations/_bmad-output/initiative-conversations/tickets/epic-reliable-mechanical-completion-records/tickets/story-derive-test-path-candidate-submodule-and-gitlink-facts-plan.md`
  summary: Add routine CI coverage for the current Story 7.2 generator tests.
  evidence: The default Python selection and CI tooling job select tests/tooling, omitting _bmad/scripts/tests/test_generate_story_record.py even though the suite validates the current generator.

- source_spec: `/home/administrator/projects/hexalith/conversations/_bmad-output/initiative-conversations/tickets/epic-reliable-mechanical-completion-records/tickets/story-derive-test-path-candidate-submodule-and-gitlink-facts-plan.md`
  summary: Add an automated guard for current BMad workflow validation instructions.
  evidence: The pre-commit hook checks whitespace only, and the old conformance guard is excluded from CI, so removing current workflow instructions can escape those checks.

- source_spec: `/home/administrator/projects/hexalith/conversations/_bmad-output/initiative-conversations/tickets/epic-reliable-mechanical-completion-records/tickets/story-derive-test-path-candidate-submodule-and-gitlink-facts-plan.md`
  summary: Validate staged .gitmodules and staged gitlinks from the same tree.
  evidence: The root checker reads .gitmodules from the worktree but gitlinks from the index; the local check can pass a staged tree different from the one it inspected.

- source_spec: `/home/administrator/projects/hexalith/conversations/_bmad-output/initiative-conversations/tickets/epic-reliable-mechanical-completion-records/tickets/story-derive-test-path-candidate-submodule-and-gitlink-facts-plan.md`
  summary: Decide how the root submodule checker should verify gitlink target availability.
  evidence: Its current-tree check accepts any 40-hex mode-160000 index entry without proving that the referenced commit is available from the declared submodule.

- source_spec: `/home/administrator/projects/hexalith/conversations/_bmad-output/initiative-conversations/tickets/epic-reliable-mechanical-completion-records/tickets/story-derive-test-path-candidate-submodule-and-gitlink-facts-plan.md`
  summary: Align generic BMad completion checks with the baseline requirement that all existing and new tests pass.
  evidence: The routine step-05 workflow allows completion after focused tests; it can miss an unrelated failing test even though this Story 7.2 run measured all eight root projects.

- source_spec: `/home/administrator/projects/hexalith/conversations/_bmad-output/initiative-conversations/tickets/epic-reliable-mechanical-completion-records/tickets/story-derive-test-path-candidate-submodule-and-gitlink-facts-plan.md`
  summary: Define a machine-checkable completeness rule for per-project test results.
  evidence: The inherited TRX parser accepts a filtered nonempty run; Story 7.2's frozen contract requires nonempty results but supplies no authoritative full-suite enumeration.

- source_spec: `/home/administrator/projects/hexalith/conversations/_bmad-output/initiative-conversations/tickets/epic-reliable-mechanical-completion-records/tickets/story-derive-test-path-candidate-submodule-and-gitlink-facts-plan.md`
  summary: Align both `bmad-build/step-05-present.md` twins with the 2026-09-29 owner waiver of the Story 7.2 boundary, resolver, and Story 7.1 terminal `ACCEPTED` completion gates.
  evidence: Both twins still HALT before Mark Spec Done when those gates are absent and forbid retracting the committed pair; the runbook now records the waiver. The fix edits agent-context skill files, so the 2026-09-29 completion applied the waiver at step 05 by owner instruction.

## Deferred from: code review of spec-7-3-integrate-generation-into-every-blocking-completion-transition.md (2026-09-30)

- source_spec: `_bmad-output/initiative-conversations/tickets/epic-reliable-mechanical-completion-records/tickets/story-integrate-generation-into-every-blocking-completion-transition-plan.md`
  summary: Harden the pre-existing generator pair and restoration writers against predictable temporary-file symlinks.
  evidence: Resumed Story 7.3 review reproduced an unrelated file overwrite through v2_write_outputs using a pre-created .<name>.<pid>.tmp symlink. The pair writer and restoration writer predate this story; use exclusive no-follow temporary creation and regression coverage in separately scoped work.

## Deferred from: code review of spec-7-3-integrate-generation-into-every-blocking-completion-transition.md (2026-10-01)

- source_spec: `/home/administrator/projects/hexalith/conversations/_bmad-output/initiative-conversations/tickets/epic-reliable-mechanical-completion-records/tickets/story-integrate-generation-into-every-blocking-completion-transition-plan.md`
  summary: Correct the stale V14 header comment in `sprint-status.yaml`, which still says the global implementation hold is active, IR-0 was not run, and all successor stories remain backlog.
  evidence: Stories 7.1 and 7.2 are `done` and 7.3 is in `review` below that comment. The comment predates Story 7.3. Editing an unmasked sprint comment line after a committed pair makes candidate retention report `CANDIDATE_NOT_FINAL`, so correct it in separately scoped work or within a replacement candidate.

## Deferred from: review of spec-epic-7-retro-items-31-32-ci-completion-gate-and-green-scripts-lane.md (2026-10-02)

- source_spec: `_bmad-output/implementation-artifacts/spec-epic-7-retro-items-31-32-ci-completion-gate-and-green-scripts-lane.md`
  summary: Bring the submodule-independent tests of `test_verify_epic_6_completion_supersession.py` back into the `ci / repository` lane with a registered marker and `-m` deselection, instead of ignoring the whole file.
  evidence: In a no-submodule clone, 11 of the suite's 41 tests fail with `E6_GITLINK_OBJECT_UNAVAILABLE`, so CI passes `--ignore` for the file. The other 30, such as the monkeypatched unavailable-object and inventory-equality faults, need no submodule objects but now run only locally.
- source_spec: `_bmad-output/implementation-artifacts/spec-epic-7-retro-items-31-32-ci-completion-gate-and-green-scripts-lane.md`
  summary: As part of Epic 7 retro item 34, document how to reproduce the `ci / repository` lane locally, and mention the routes' post-done-commit `--verify-inserted-record` rerun in `current-change-validation.md`.
  evidence: The runbook still says generated final records run only when a spec requires them, which item 34 (F-8) already owns. It does not give the CI-shaped command (`uv sync --locked`, the `--ignore`d Epic 6 suite, `TMPDIR` on WSL) or its roughly 7-minute duration.

## Deferred from: code review of spec-8-1-generate-the-versioned-ux-disposition-contract.md (2026-10-03)

Transferred after Story 8.1 reached `done`; the Story 8.1 candidate path set excluded this ledger until then.

- source_spec: `_bmad-output/initiative-conversations/tickets/epic-preserved-ux-governance/tickets/story-generate-the-versioned-ux-disposition-contract-plan.md`
  summary: The successor xUnit `-method` selector rejects a `[Theory]` whose TRX `testName` carries an argument suffix (`generate_story_record.py`, successor xUnit route).
  evidence: Review 3, unverified medium. Settle by checking whether any declared `-method` selector in contracts 8–16 targets a `[Theory]` once those tests exist.
- source_spec: `_bmad-output/initiative-conversations/tickets/epic-preserved-ux-governance/tickets/story-generate-the-versioned-ux-disposition-contract-plan.md`
  summary: The successor Python verdict falls back to a domain `status` field and treats non-verdict values as failure.
  evidence: Reviews 3 and 4 (E13/B14, B4-4), unverified medium. Settle by checking whether any successor generator's declared JSON output carries a non-verdict `status` once those generators exist.
- source_spec: `_bmad-output/initiative-conversations/tickets/epic-preserved-ux-governance/tickets/story-generate-the-versioned-ux-disposition-contract-plan.md`
  summary: Solution build output paths assume a forward-slash `Path`, the default `AssemblyName`, and `net10.0`.
  evidence: Review 3 (E15), unverified medium. Settle against Story 11.2's fixture solution once it exists.
- source_spec: `_bmad-output/initiative-conversations/tickets/epic-preserved-ux-governance/tickets/story-generate-the-versioned-ux-disposition-contract-plan.md`
  summary: A partial successor Python summary that omits failure counters defaults them to zero.
  evidence: Review 4 (E4-3), unverified. Inspect concrete successor output shapes before requiring a universal summary shape.
- source_spec: `_bmad-output/initiative-conversations/tickets/epic-preserved-ux-governance/tickets/story-generate-the-versioned-ux-disposition-contract-plan.md`
  summary: Gate-executed successor builds may re-stamp assemblies, invalidating same-record TRX evidence or exceeding the 600 s command timeout (AC-9.2-03 rebuilds Conformance).
  evidence: Review 5 (B8, B3), unverified medium. Settle at Story 9.2's first gate run by confirming the gate's `dotnet build` is an incremental no-op after the documented prebuild. On a memory-starved host, a shared `VBCSCompiler` can stall builds; `-p:UseSharedCompilation=false -nr:false` bypassed it on 2026-10-03.
- source_spec: `_bmad-output/initiative-conversations/tickets/epic-preserved-ux-governance/tickets/story-generate-the-versioned-ux-disposition-contract-plan.md`
  summary: The retained sprint-status mask hard-codes the `8-1-` key and Epic 7 retro items 30–32, so a successor lifecycle commit that closes other retro items is rejected with `CANDIDATE_NOT_FINAL`.
  evidence: Review 5 (E12), unverified medium. Settle when a successor spec requires closing retro items after its record commit.

## Deferred from: code review of spec-8-2-enforce-the-52-decision-28-acceptance-zero-gap-validator.md (2026-10-06)

Recorded after Story 8.2 reached `done` at `5a7c422`; the Story 8.2 candidate path set excluded this ledger until then.

- source_spec: `_bmad-output/initiative-conversations/tickets/epic-preserved-ux-governance/tickets/story-enforce-the-52-decision-28-acceptance-zero-gap-validator-plan.md`
  summary: No current CI check compares the exported `Hexalith.Conversations.Client` types with a reviewed inventory. CI-01 (`28bc212`) excluded all of `PreservationTraceabilityManifestValidationTest.PublicSurfacesAndConformanceAssertionsShouldHaveZeroGap`, which also held the rc.2 public-contract and public-client checks. `PublicContractShapeSnapshotGenerationTest` still covers Contracts.
  evidence: Review 4 (VG-1, AA-1, BH-1, BH-2, EC-4, EC-5), medium. The owner chose a current Client public-surface snapshot test modeled on the Contracts one, deferred until the in-flight Agents Client work is committed so its baseline captures the reviewed surface. `329e019` already pins the conformance exclusion list.

## Deferred from: code review of spec-9-1-freeze-the-conformance-assertion-inventory-tier-decisions-digest-and-approvals.md (2026-10-07)

- source_spec: `_bmad-output/initiative-conversations/tickets/epic-portable-conformance-oracle/tickets/story-freeze-the-conformance-assertion-inventory-tier-decisions-digest-and-approvals-plan.md`
  summary: The retained Story 9.1 evidence (`artifacts/v9/9.1/` pre-split capture, AC TRX files, `faults.xml`, approval proposal) is gitignored, exists only on the authoring machine, and has no defined archive location, although Story 9.2 needs the frozen pre-split TRX.
  evidence: Review 1 (B4), medium. `.gitignore:88` ignores `artifacts/`; without the capture, `--verify` falls back to the facts embedded in the disposition. Settle by archiving the capture under key `conformanceTiering.sourceRevisionId`, as the 9.1 runbook section directs, before any cleanup, and naming that location for Story 9.2.
- source_spec: `_bmad-output/initiative-conversations/tickets/epic-portable-conformance-oracle/tickets/story-freeze-the-conformance-assertion-inventory-tier-decisions-digest-and-approvals-plan.md`
  summary: In the current conformance lane, `GenerateAndSaveContractShapeSnapshotFile` rewrites the protected `public-contract-shape-baseline-v1.json` mid-run, so `SuccessMetricReportAndAttestationValidationTest.SourceArtifactsShouldBindToSignedV1ContentAtItsDeclaredSourceIdentity` passes or fails depending on test order (GitHub CI failed 4 at `611a835`; the isolated serialized capture failed 3).
  evidence: Review 1 (B7), medium, pre-existing at `611a835`. The 9.1 capture records this as `trackedWritesObserved`. Settle by making the generation test write outside the protected path, or excluding it from the lane.
- source_spec: `_bmad-output/initiative-conversations/tickets/epic-portable-conformance-oracle/tickets/story-freeze-the-conformance-assertion-inventory-tier-decisions-digest-and-approvals-plan.md`
  summary: Three conformance tests fail at the Story 9.1 freeze because the Agents work grew the public and command surface past the protected baselines: `GovernanceAuditPairingSafetyNetConformanceTest.AggregateGovernanceCommandSurfaceShouldMatchTheAuditPairedInventory`, `PublicContractShapeSnapshotGenerationTest.CurrentSnapshotShouldMatchCommittedBaselineWithoutWriting`, and `ReleaseBaselineValidationTest.BaselineReportedTypeCountShouldAgreeWithTheCommittedSnapshotAndLiveSurface`.
  evidence: Review 1 (B7), medium, pre-existing at `611a835`. The 9.1 disposition records the surface growth as `preExistingDrift` with `approvalClaimed: false`. Story 9.2 must resolve these before its monotonic tier-execution proof.
- source_spec: `_bmad-output/initiative-conversations/tickets/epic-portable-conformance-oracle/tickets/story-freeze-the-conformance-assertion-inventory-tier-decisions-digest-and-approvals-plan.md`
  summary: Nine Story 8.2 tests in `_bmad/scripts/tests/test_generate_story_record.py` fail at the current HEAD because root gitlinks moved after Story 8.2's scope start, keeping `ci / repository` red.
  evidence: Review 1 (B7), medium, reported by the 9.1 implementation as failing identically on an untouched HEAD copy and not re-run during triage. Settle by running that file at a clean HEAD and re-anchoring or retiring the 8.2 retained-candidate cases.

## Deferred from: resumed package-publication review (2026-10-08)

The review range begins at the original publication-spec baseline and includes later
Agents/API features absent from the released `c98b37958c6ed49bc82badc701b5a3d4f9b76229`
source. These follow-ups preserve those subsequent features rather than changing
public contracts or domain behavior during publication reconciliation.

- source_spec: `_bmad-output/implementation-artifacts/spec-publish-conversations-nuget-packages.md`
  summary: Bind legacy GeneralCommand payload actors to the authenticated Party.
  evidence: BH-R2-01; ConversationAgentAdmissionStage accepts the legacy branch before comparing payload ActorPartyId with the admitted Party; the server path has no later binding check.
- source_spec: `_bmad-output/implementation-artifacts/spec-publish-conversations-nuget-packages.md`
  summary: Reject legacy mutations after approved source deletion.
  evidence: BH-R2-02; ConversationState.Agents sets the deletion signal without closing lifecycle, while legacy participant, project, and governance validators check lifecycle without IsDeleted.
- source_spec: `_bmad-output/implementation-artifacts/spec-publish-conversations-nuget-packages.md`
  summary: Bind restricted membership and posting wrapper timestamps to portable OperationTimestamp.
  evidence: BH-R2-03; ConversationAggregate.Agents validates AddedAt/PostedAt but ignores OperationTimestamp, which the client supplies but direct gateway callers can omit or contradict.
- source_spec: `_bmad-output/implementation-artifacts/spec-publish-conversations-nuget-packages.md`
  summary: Prevent restricted posting from appending a reused or unbound source event identity.
  evidence: BH-R2-04; the aggregate accepts the caller's EventId and admission does not derive it, while ConversationReplayVerifier rejects duplicate message event identities.
- source_spec: `_bmad-output/implementation-artifacts/spec-publish-conversations-nuget-packages.md`
  summary: Authenticate claimed human editing provenance on restricted Agent posting.
  evidence: BH-R2-05; the aggregate validates only HumanEdited/EditedByPartyId shape and admission binds the Agent, allowing an unauthenticated claimed human editor.
- source_spec: `_bmad-output/implementation-artifacts/spec-publish-conversations-nuget-packages.md`
  summary: Validate nonblank retained message edit text during authoritative replay.
  evidence: BH-R2-06; ConversationState.Agents copies MessageEditedDomainEvent.Text without command-side validation and replay/source callers do not add it.
- source_spec: `_bmad-output/implementation-artifacts/spec-publish-conversations-nuget-packages.md`
  summary: Enforce immutable delivery attempt targets during deletion replay.
  evidence: BH-R2-07; ConversationState.Agents ignores a conflicting TryAdd result while ConversationAggregate.Agents quarantines attempt-target conflicts at command time.
- source_spec: `_bmad-output/implementation-artifacts/spec-publish-conversations-nuget-packages.md`
  summary: Bind current edited message evidence to the edit source position.
  evidence: BH-R2-08; ConversationProjectionMaterializer replaces visible text while retaining original.Position, which SourcePositionForMessage exposes to generated message evidence.
- source_spec: `_bmad-output/implementation-artifacts/spec-publish-conversations-nuget-packages.md`
  summary: Reject deletion query responses with contradictory acknowledgement and checkpoint targets.
  evidence: BH-R2-09; ConversationClient checks a nonblank acknowledgement.TargetVersion but does not compare it with result.TargetVersion.
- source_spec: `_bmad-output/implementation-artifacts/spec-publish-conversations-nuget-packages.md`
  summary: Exercise the later participant HTTP endpoint and route/body identity rejection.
  evidence: VG-R2-02; both command API test files exercise only create, messages, and project routes; removing the participant registration leaves those requests and tests intact.

- source_spec: `/home/administrator/projects/hexalith/conversations/_bmad-output/initiative-conversations/tickets/epic-portable-conformance-oracle/tickets/story-make-the-portable-tier-structural-and-prove-complete-monotonic-tier-execution-plan.md`
  summary: Read the managed AssemblyInformationalVersion attribute when binding test binaries to a source revision instead of searching arbitrary DLL bytes.
  evidence: Original-candidate review on 2026-10-08 appended `1.0.0+c44f6b7b116b17453aa213d39cd244a3e0cbe1dd` to Microsoft.TestPlatform.Utilities.dll; the shared matcher then reported that sole revision and the managed metadata validator still passed. The identical helper exists at baseline `51aa06b856bcb0aaf22013153cfe02a51b046156`; this is deferred shared-generator work, not a demonstrated complete final-record bypass. Probe: `artifacts/v9/9.2/resume-2026-10-08/review-guard-probes.json`.

- source_spec: `/home/administrator/projects/hexalith/conversations-story92-guards-8y20scx2/checkout/_bmad-output/initiative-conversations/tickets/epic-portable-conformance-oracle/tickets/story-make-the-portable-tier-structural-and-prove-complete-monotonic-tier-execution-plan.md`
  summary: Debug structural verification compares a source-reference graph with the approved Release migration.
  evidence: The exact Debug --structure-only probe exits 1 with ASSERTION_STRENGTH_WEAKENED; helper/configuration behavior predates c44f6b7. Separate configuration evidence must preserve approved Release migration and Quality bindings.
- source_spec: `/home/administrator/projects/hexalith/conversations-story92-guards-8y20scx2/checkout/_bmad-output/initiative-conversations/tickets/epic-portable-conformance-oracle/tickets/story-make-the-portable-tier-structural-and-prove-complete-monotonic-tier-execution-plan.md`
  summary: Ordinary execution verification accepts deliberately fabricated metadata-only managed binaries and matching synthetic TRX.
  evidence: A disposable unmocked root probe reports completePassingExecution=true for both c44f6b7 and 1275e5c; executable method/body/build provenance is not established by the managed-container and identity checks. Genuine acceptance used real candidate-stamped builds and emitted results.
- source_spec: `/home/administrator/projects/hexalith/conversations-story92-guards-8y20scx2/checkout/_bmad-output/initiative-conversations/tickets/epic-portable-conformance-oracle/tickets/story-make-the-portable-tier-structural-and-prove-complete-monotonic-tier-execution-plan.md`
  summary: TRX theory results can reuse one definition ID across distinct frozen case names.
  evidence: The disposable root probe accepts the reassigned testId at both c44f6b7 and 1275e5c while retaining 415 case names; the definition join is unchanged. Investigate per-case definition association without changing the frozen case floor.
- source_spec: `/home/administrator/projects/hexalith/conversations-story92-guards-8y20scx2/checkout/_bmad-output/initiative-conversations/tickets/epic-portable-conformance-oracle/tickets/story-make-the-portable-tier-structural-and-prove-complete-monotonic-tier-execution-plan.md`
  summary: Static CI declarations do not reject execution-altering BASH_ENV hooks.
  evidence: The disposable root probe accepts a required-step BASH_ENV mapping at both c44f6b7 and 1275e5c; the actual approved workflow has no override. Validate relevant shell environment provenance in a separate correction.
- source_spec: `/home/administrator/projects/hexalith/conversations-story92-guards-8y20scx2/checkout/_bmad-output/initiative-conversations/tickets/epic-portable-conformance-oracle/tickets/story-make-the-portable-tier-structural-and-prove-complete-monotonic-tier-execution-plan.md`
  summary: Retained Story 9.2 generation lacks a regression test for suppressing commands through the real generator-to-scenario-reader boundary.
  evidence: The verification reviewer removed the execute_commands=False argument in a disposable mutant and the existing tests still passed. The generator and those tests predate the guard successor; add a boundary regression that fails on command launch and changed binary/result bytes or timestamps.

- source_spec: `/tmp/story92-candidate-Rbx7zt/_bmad-output/initiative-conversations/tickets/epic-portable-conformance-oracle/tickets/story-make-the-portable-tier-structural-and-prove-complete-monotonic-tier-execution-plan.md`
  summary: Verify an authenticated command reaches a projected result through the production AppHost.
  evidence: Current Blind 4; the runtime boundary test intentionally expects fail-closed 422 without a command authority provider, while a separate gateway fixture tests admission. The integrated production AppHost path remains unverified.
- source_spec: `/tmp/story92-candidate-Rbx7zt/_bmad-output/initiative-conversations/tickets/epic-portable-conformance-oracle/tickets/story-make-the-portable-tier-structural-and-prove-complete-monotonic-tier-execution-plan.md`
  summary: Exercise a Keycloak-issued EventStore workload token against a protected Conversations route.
  evidence: Current Blind 5 and Verification Gap 1; the live AppHost test disables Keycloak and the enabled topology test checks references without a client-credentials exchange, so a realm secret mismatch could escape testing.
- source_spec: `/tmp/story92-candidate-Rbx7zt/_bmad-output/initiative-conversations/tickets/epic-portable-conformance-oracle/tickets/story-make-the-portable-tier-structural-and-prove-complete-monotonic-tier-execution-plan.md`
  summary: Register and test the configured deletion receipt verifier in the production host.
  evidence: Current Blind 6; ConversationAgentServiceCollectionExtensions registers UnavailableConversationDeletionReceiptVerifier, so production deletion receipts cannot be accepted through that composition.
- source_spec: `/tmp/story92-candidate-Rbx7zt/_bmad-output/initiative-conversations/tickets/epic-portable-conformance-oracle/tickets/story-make-the-portable-tier-structural-and-prove-complete-monotonic-tier-execution-plan.md`
  summary: Wire the deletion delivery pump and publication delivery to a production receiver and hosted execution path.
  evidence: Current Blind 7; the source types exist, but repository registration searches show no production host path invoking them.
- source_spec: `/tmp/story92-candidate-Rbx7zt/_bmad-output/initiative-conversations/tickets/epic-portable-conformance-oracle/tickets/story-make-the-portable-tier-structural-and-prove-complete-monotonic-tier-execution-plan.md`
  summary: Recheck the requested semantic release version immediately before publication.
  evidence: Current Blind 8; release.yml runs verify:release-plan in the early job but the release job reruns only verify-release-source, which checks source and destination state, before semantic-release.
- source_spec: `/tmp/story92-candidate-Rbx7zt/_bmad-output/initiative-conversations/tickets/epic-portable-conformance-oracle/tickets/story-make-the-portable-tier-structural-and-prove-complete-monotonic-tier-execution-plan.md`
  summary: Compute each TRX status from failures added while validating that TRX.
  evidence: Current Blind 9; Test-TrxResult reads the caller's shared Failures.Count, so an earlier unrelated failure marks a later green TRX as failed.
- source_spec: `/tmp/story92-candidate-Rbx7zt/_bmad-output/initiative-conversations/tickets/epic-portable-conformance-oracle/tickets/story-make-the-portable-tier-structural-and-prove-complete-monotonic-tier-execution-plan.md`
  summary: Match the TRX contract test by exact identity.
  evidence: Current Blind 10; Test-TrxResult uses a wildcard substring match, allowing a different test with a longer name to satisfy the contract guard.

## Deferred from: code review of spec-9-2-make-the-portable-tier-structural-and-prove-complete-monotonic-tier-execution.md (2026-10-10)

- source_spec: `_bmad-output/initiative-conversations/tickets/epic-portable-conformance-oracle/tickets/story-make-the-portable-tier-structural-and-prove-complete-monotonic-tier-execution-plan.md`
  summary: The AC-09 `approval-missing` fault deletes the v3 approval and calls the current-tree verifier, but the accepted AC-08 command auto-routes to the committed v4 scope and v7 Quality route. That route reports a missing v7 approval as `SUCCESSOR_INPUT_MISSING`, so the final record's `approval-missing` → `TIER_APPROVAL_MISSING` row describes a route acceptance did not use.
  evidence: Chunk A review, Acceptance Auditor finding 3, medium. The owner chose to record and defer it and keep the accepted `af51d8f` record. A missing v7 approval still blocks AC-08 through `pinned()` (`_bmad/scripts/verify_story92_successor_v2_acceptance.py:81`). Settle by adding a v7-approval-missing fault on the v4 route, mapped to `TIER_APPROVAL_MISSING`, the next time Story 9.2 evidence is regenerated or the tier verifier is extended.

## Deferred from: code review of spec-10-1-neutral-testsupport-and-safe-git-facts.md (2026-10-11)

- source_spec: `_bmad-output/initiative-conversations/tickets/epic-unified-evidence-boundary/tickets/story-provide-neutral-testsupport-helpers-and-a-safe-git-facts-runner-plan.md`
  summary: The generic xUnit/TRX evidence route does not capture the executed assembly's digest at test time.
  evidence: Story 10.1 review L4-B10; `v2_successor_scenario_from_results` binds a candidate-stamped assembly by path and modification time, then hashes its current bytes, while TRX has no execution-time assembly digest. A replacement candidate-stamped binary with an earlier timestamp could evade that generic check; an execution-time receipt protocol is needed to close the gap for all successor stories.
- source_spec: `_bmad-output/initiative-conversations/tickets/epic-unified-evidence-boundary/tickets/story-provide-neutral-testsupport-helpers-and-a-safe-git-facts-runner-plan.md`
  summary: Successor-story lifecycle verification still derives the sprint key from the spec filename for every story except 10.1.
  evidence: Blind Hunter, medium. `v2_retention_config` (`_bmad/scripts/generate_story_record.py:5076`) hardcodes the Story 10.1 tracker key and otherwise keeps the pre-existing `candidates[0].stem.removeprefix("spec-")` derivation. Stories 10.2–10.4 have tracker keys that differ from their likely spec slugs, so their retained-candidate verification will fail the same way L4-P01 did. Settle by resolving the tracked `development_status` row by story-number prefix in `sprint-status.yaml`, requiring exactly one match.
- source_spec: `_bmad-output/initiative-conversations/tickets/epic-unified-evidence-boundary/tickets/story-provide-neutral-testsupport-helpers-and-a-safe-git-facts-runner-plan.md`
  summary: The Story 10.1 generator tests, including the committed-pair pin, never run in CI.
  evidence: Second review pass, Acceptance Auditor, medium, pre-existing. The `ci / repository` job fails at "Verify story completion gate surfaces" (`.github/workflows/ci.yml:117`; AC-7.3-01 `WORKFLOW_INTEGRATION_MISSING` on untouched `.agents` and `.claude` skill surfaces) before "Test BMAD repository tooling" runs, both in run 38125974793 and at baseline `2f2621a` (run 38074926653). `test_story101_*` and `test_story101_committed_pair_still_verifies` therefore run only locally. Settle by restoring the completion-gate blocks on those surfaces, or by running the tooling tests independently of the gate step.
- source_spec: `_bmad-output/initiative-conversations/tickets/epic-unified-evidence-boundary/tickets/story-provide-neutral-testsupport-helpers-and-a-safe-git-facts-runner-plan.md`
  summary: The `sprint-status.yaml` header comment still describes the global implementation hold as active and every successor story as backlog.
  evidence: Third review pass, Blind Hunter, low, pre-existing. Line 41 says the hold remains `ACTIVE`, IR-0 was not run, and all successor stories remain backlog, while the body has `epic-10: in-progress` and Story 10.1 in `review`. Story 10.1 did not touch that comment. Settle by refreshing or retiring the header comment in a sprint-tracking change outside any story candidate.

- source_spec: `_bmad-output/initiative-conversations/tickets/epic-unified-evidence-boundary/tickets/story-implement-manifest-hash-ledger-exact-diff-and-gitlink-invariants-plan.md`
  summary: Investigate concurrent symlink replacement between evidence containment checking and file reading (possible high impact, unverified).
  evidence: Review E4 observed separate containment and read operations but supplied no deterministic race probe. A fixture that swaps and restores a symlink during hashing, then proves whether external bytes can establish PASS, would settle the claim. Existing static symlink rejection tests pass.

- source_spec: `_bmad-output/initiative-conversations/tickets/epic-thin-module-authoring-proof/tickets/story-correct-and-validate-platform-hosted-thin-module-authoring-guidance-plan.md`
  summary: Harden Story 11.1 record route and guidance tooling (receipts bound to candidate identity, atomic JSON/MD writes, cross-binding recompute in pair verification, 6.2 disposition content check, duplicated inventories across generator/bundle/template/C#, load-bearing marker notes).
  evidence: Review layers raised these as plausible hardening; none breaks a spec acceptance criterion, and fixes add public surface or schema changes beyond the approved scope.

## Deferred from: code review of spec-11-1 (2026-10-18)

- source_spec: `_bmad-output/initiative-conversations/tickets/epic-thin-module-authoring-proof/tickets/story-correct-and-validate-platform-hosted-thin-module-authoring-guidance-plan.md`
  summary: Story 11.1 receipts are bound to the candidate only by mtime and name (medium, unverified end to end).
  evidence: Receipts such as `AC-11.1-05.json` carry only `{result: PASS}`; TRX identity uses `endswith`; `v2_11_1_pair_errors` does not cross-compare receipt, guidance and scenario digests; the mutation ledger sets `detected` and `restored` to True from `FAULT_EXPECTATIONS`, not from the JUnit. A stale receipt with a newer mtime would be accepted. Settle by embedding the candidate and bundle digests in each receipt and recomputing them in pair verification.

- source_spec: `_bmad-output/initiative-conversations/tickets/epic-thin-module-authoring-proof/tickets/story-correct-and-validate-platform-hosted-thin-module-authoring-guidance-plan.md`
  summary: Prohibition and ownership validation reads only the three marked tables of the authoring template (medium, owner-accepted for Checkpoint A).
  evidence: Prose in the checklist, authoring sequence and description columns can reintroduce module-owned ServiceDefaults or Aspire guidance without failing the generator. The C# test only checks a few strings. Settle with a scoped prose scan only if a real regression appears; reason for deferring: natural-language matching is brittle and the reviewer decision gates the template.

## Deferred from: code review of spec-11-2 (2026-10-19)

- source_spec: `_bmad-output/initiative-conversations/tickets/epic-thin-module-authoring-proof/tickets/story-build-the-reproducible-minimal-module-fixture-against-live-platform-apis-plan.md`
  summary: No CI lane restores, builds and tests the minimal-module fixture, so the committed proof can go stale after a platform change.
  evidence: `ci.yml` has no fixture reference and checks out with `submodules: false`; the record path uses `rederive=False` and the fault matrix uses stub platform projects. Unverified severity medium; a lane with the EventStore submodule and Aspire toolchain would settle it.
- source_spec: `_bmad-output/initiative-conversations/tickets/epic-thin-module-authoring-proof/tickets/story-build-the-reproducible-minimal-module-fixture-against-live-platform-apis-plan.md`
  summary: The fixture pins xunit 4.0.x while the umbrella and sibling submodules share 3.2.2; nothing guards against the fixture leaking into the umbrella restore.
  evidence: Unverified; an umbrella restore with the fixture present would settle it.
- source_spec: `_bmad-output/initiative-conversations/tickets/epic-thin-module-authoring-proof/tickets/story-build-the-reproducible-minimal-module-fixture-against-live-platform-apis-plan.md`
  summary: The proof generator hashes the first matching stale DLL, compares the local dotnet version to the committed one, does not contain output paths, and accepts an empty Include in platform project references.
  evidence: Edge-case review of `generate_minimal_module_fixture_proof.py`; low severity local-lane robustness.
- source_spec: `_bmad-output/initiative-conversations/tickets/epic-thin-module-authoring-proof/tickets/story-build-the-reproducible-minimal-module-fixture-against-live-platform-apis-plan.md`
  summary: The AC-11.2-01 receipt carries neither the candidate commit nor the Story 11.1 predecessor digests, and the route takes the candidate from HEAD.
  evidence: Medium. This extends the owner-accepted Story 11.1 deferral that receipts bind to the candidate only by mtime and name; the route reuses `v2_11_1_read_receipt`. Settle by embedding the candidate and predecessor digests in the receipt and recomputing them in pair verification.
- source_spec: `_bmad-output/initiative-conversations/tickets/epic-thin-module-authoring-proof/tickets/story-build-the-reproducible-minimal-module-fixture-against-live-platform-apis-plan.md`
  summary: Assembly hashes embed the absolute checkout path (no `ContinuousIntegrationBuild` or `PathMap`), so `rederive=True` cannot reproduce the proof at another path.
  evidence: Medium. Platform assemblies take the submodule's own props, which Story 11.2 may not edit; this follows the existing path-bound record convention and is settled with the deferred fixture CI lane.
- source_spec: `_bmad-output/initiative-conversations/tickets/epic-thin-module-authoring-proof/tickets/story-build-the-reproducible-minimal-module-fixture-against-live-platform-apis-plan.md`
  summary: The registration test never shows that the platform host discovered `ConversationAggregate`; command handling calls the aggregate directly.
  evidence: Medium, unverified. Settle by dispatching `CreateConversation` through the platform host's in-process command path in `MinimalModuleFixtureTests.cs`.
- source_spec: `_bmad-output/initiative-conversations/tickets/epic-thin-module-authoring-proof/tickets/story-build-the-reproducible-minimal-module-fixture-against-live-platform-apis-plan.md`
  summary: The planning text says the 13 fixture paths are in "ordinal order", but the frozen digest `4fa26d6f…` matches only the listed order (sorted order gives `49521de4…`).
  evidence: Low. The fix edits planning text in `epics.md`, and the frozen Story 11.2 spec repeats the wording; the code follows the digest.

## Deferred from: build review of spec-11-2 (2026-10-20)

- source_spec: `_bmad-output/initiative-conversations/tickets/epic-thin-module-authoring-proof/tickets/story-build-the-reproducible-minimal-module-fixture-against-live-platform-apis-plan.md`
  summary: Restore the historical October 8 package-refresh validation profile independently of the current SDK/package pins.
  evidence: `python3 _bmad/scripts/check_package_refresh_environment.py --repository . --check` exits 1 with `REFRESH_SDK_DRIFT`; commit `7f67adb8bb67b668dd37d64e9d4795e37dcfb758` applies SDK 10.0.402 and servicing 10.0.13 to the accepted record's candidate using SDK 10.0.401 and servicing 10.0.12. This predates the current Story 11.2 repair; keep the accepted evidence unchanged and select a historical profile in a separate fix.

## Deferred from: code review of spec-11-2 (2026-10-20)

- source_spec: `_bmad-output/initiative-conversations/tickets/epic-thin-module-authoring-proof/tickets/story-build-the-reproducible-minimal-module-fixture-against-live-platform-apis-plan.md`
  summary: The fixture's `ProjectReference` `ItemDefinitionGroup` makes `MinimalModule.Contracts` and `MinimalModule.Server` build twice in one solution build, risking concurrent writes to the same `obj` and `bin` paths.
  evidence: Medium. Moving `AdditionalProperties` to the four platform references (measured at `cb11f93`) misses the SDK's transitive references, which then built `Client`, `ServiceDefaults` and `Contracts` in Debug into the shared EventStore `bin/Debug`. The frozen 13-path inventory admits no build file that sets the policy globally. Settle by listing the platform projects in the fixture `.slnx`, if the thin-module recipe accepts it.

- source_spec: `_bmad-output/initiative-conversations/archive-v6/spec-6-4-conversations-resolution-metadata-prerequisite.md`
  summary: Restore native EventStore default rebuild-plan rediscovery after process loss while preserving content-free query marker reads (high, pre-existing availability dependency).
  evidence: At EventStore source f6b545cd02632f662136d0b4b8e6952baa7afec3 (runtime source unchanged from c9f47dd5ba72918445dfd24a674a5b2c310589bd), legacy-handler coexistence makes BindRebuildBatch return an unretained default batch. A fresh DomainProjectionDispatcher retry after first proof installation, original request/dispatch ID only and clock advanced one hour, returns Failed/projection_handler_failure; envelope reads lack stable ETags and the original plan is not rediscovered. Metadata is withheld. The separate 28-boundary captured-plan tests prove immutable-plan resumption only. Native recovery must retain/recover original identity/ETags without a rich manifest becoming query-visible; no module workaround or production acceptance is claimed.

- source_spec: `_bmad-output/initiative-conversations/tickets/epic-thin-module-authoring-proof/tickets/story-generate-authoritative-sm-2-v2-evidence-and-decide-oq-2-plan.md`
  summary: Validate the final native tenant sample timestamp before publishing resolution metadata.
  evidence: BH-F09 found that GetConversationResolutionMetadataDomainQueryHandler compares final identity/proof but omits the future-time check used by ConversationResolutionMetadataAuthorization; this production code predates the Story 11.3 continuation and belongs to the Story 6.4 native metadata prerequisite.

- source_spec: `_bmad-output/initiative-conversations/tickets/epic-thin-module-authoring-proof/tickets/story-generate-authoritative-sm-2-v2-evidence-and-decide-oq-2-plan.md`
  summary: Repair missing or corrupt native owner-selection rows when a completed metadata dispatch is redelivered.
  evidence: EC-F01 found that GenerationIsDurableAsync omits ResolutionSelectionKey, allowing the completed fast path to leave ReadProjectionAsync unavailable after selection loss; this pre-existing production recovery behavior belongs to the Story 6.4 native metadata prerequisite.

- source_spec: `_bmad-output/initiative-conversations/tickets/epic-thin-module-authoring-proof/tickets/story-generate-authoritative-sm-2-v2-evidence-and-decide-oq-2-plan.md`
  summary: Add a successful metadata query regression using native evidence in both authorization and the query handler.
  evidence: VG-F01 verified that successful fixture tests construct authorization without native evidence while native composition only tests unavailable output, so a null native permission version could escape detection; this pre-existing coverage gap belongs to the Story 6.4 native metadata prerequisite.

## Deferred from: Story 11.3 group-1 review completion (2026-10-21)

- source_spec: `_bmad-output/initiative-conversations/tickets/epic-thin-module-authoring-proof/tickets/story-generate-authoritative-sm-2-v2-evidence-and-decide-oq-2-plan.md`
  summary: Restore compatibility between the Story 6.4 native metadata prerequisite and the root-pinned EventStore SDK so the native CI build lanes compile.
  evidence: Group-1 verification-gap finding, high, pre-existing (BH-F01). CS0246 for TenantReadAuthorityResult and ProjectionCurrentProof was observed in build-and-test and conformance at 75e9ddb and 339b2df. Story 11.3 forbids dependency/submodule changes; keep the Story 6.4 native metadata prerequisite's existing blocker explicit. This completion entry is included in the source candidate before the atomic publication boundary.
- source_spec: `_bmad-output/initiative-conversations/tickets/epic-thin-module-authoring-proof/tickets/story-generate-authoritative-sm-2-v2-evidence-and-decide-oq-2-plan.md`
  summary: Generalize the closed Story 11.3 candidate verifier for the Story 12.1 contract and its PREDECESSOR_CANDIDATE_MISMATCH result.
  evidence: Group-1 verification-gap finding, low. verify_story_candidate.py currently accepts only the 11.3 contract and receipt; backlog AC-12.1-01 invokes it with a different contract and currently returns FAIL. Story 12.1 owns that extension. This completion entry is included in the source candidate before the atomic publication boundary.

## Deferred from: Story 11.3 completion review (2026-10-21)

- source_spec: `_bmad-output/initiative-conversations/tickets/epic-thin-module-authoring-proof/tickets/story-generate-authoritative-sm-2-v2-evidence-and-decide-oq-2-plan.md`
  summary: Prove native rebuild restart rediscovery using original request and dispatch identity after proof installation.
  evidence: BH-R08, pre-existing Story 6.4 native metadata availability dependency. The prerequisite's retained verification records a fresh dispatcher returning Failed/projection_handler_failure after proof installation; captured-plan resumption does not prove restart rediscovery. Keep native delivery acceptance withheld until the upstream recovery path succeeds without a query-visible rich manifest.
- source_spec: `_bmad-output/initiative-conversations/tickets/epic-thin-module-authoring-proof/tickets/story-generate-authoritative-sm-2-v2-evidence-and-decide-oq-2-plan.md`
  summary: Verify explicit null-label reclassification through event replay, persisted metadata completeness and a successful null-safe-label query result.
  evidence: VG-R01, pre-existing native metadata regression gap. The positive metadata-update replay uses a non-null label; null coverage only exercises creation, serialization or mismatch rejection. Parameterize ExplicitNativeMetadataReclassificationAdmitsALegacyLabelWithoutRewritingHistory for null/non-null and assert classification/purpose, persisted completeness and returned metadata. This belongs to the Story 6.4 native metadata prerequisite.

- source_spec: none
  summary: Epic 11 retrospective A-2 — unify A/B output alias protection using the contained atomic writer.
  evidence: The user chose the recommended split, A-1 first; A-2 is independently shippable and remains open as epic-11-retro-item-46-unify-ab-output-alias-protection.
- source_spec: none
  summary: Epic 11 retrospective A-3 — prove registered fixture commands and add current-platform compatibility CI.
  evidence: The user chose the recommended split, A-1 first; A-3 is independently shippable and remains open as epic-11-retro-item-47-prove-registered-fixture-commands-and-current-platform-compatibility.
- source_spec: none
  summary: Epic 11 retrospective A-4 — disclose the frozen fixture file-layout exception and measurement sensitivity.
  evidence: The user chose the recommended split, A-1 first; A-4 is independently shippable and remains open as epic-11-retro-item-48-disclose-fixture-file-layout-exception.

## Resolved by Epic 11 retrospective A-2 (2026-10-21)

- source_spec: `_bmad-output/implementation-artifacts/spec-epic-11-retro-a2-output-alias-protection.md`
  summary: Resolved the consolidated A/B output containment, atomic pair/receipt writing, source/history alias protection, and shared predictable staging/restoration-alias deferrals.
  evidence: Action epic-11-retro-item-46-unify-ab-output-alias-protection is done after 270 passing post-review cases (122 A/B, 72 record/writer, 76 output cases), zero failures/errors/skips. The A/B adapter reuses the contained atomic writer; source/historical byte controls, symlink/hardlink aliases, transaction-path collisions, exclusive temporaries, custom Git administration, measured inputs, FIFO rejection, literal-backslash paths, and rollback are verified. This resolution supersedes the writer-only open scope in the earlier A-2 split entry, Story 11.1 atomic-writing deferral, Story 11.2 output-containment deferral, and Story 7.3 temporary-alias deferral. Existing entries remain historical; unrelated receipt/candidate binding, stale assembly discovery, SDK comparison, empty project references, registered command/CI coverage, and file-layout disclosure remain outside this resolution. Accepted publications were not regenerated.

## Deferred from: Epic 11 A-3 build review (2026-10-21)

- source_spec: `_bmad-output/implementation-artifacts/spec-epic-11-retro-a3-registered-command-and-platform-compatibility.md`
  summary: Add public in-process replay routing and serialized-state rehydration coverage independently of the registered-command compatibility assertion.
  evidence: BH-1, low, pre-existing coverage gap. The frozen six-test suite and new external assertion apply ConversationCreated into typed state; they do not invoke the registered ReplayAsync route or prove a JSON state round trip. A-3 closes keyed command discovery/dispatch and fixture CI only. Investigate those platform seams separately without changing the frozen measured fixture or accepted evidence; no observed replay defect or persistence proof is claimed.

## Resolved by Epic 11 retrospective A-3 (2026-10-21)

- source_spec: `_bmad-output/implementation-artifacts/spec-epic-11-retro-a3-registered-command-and-platform-compatibility.md`
  summary: Resolved the existing registered-command discovery/dispatch gap and selected real-platform fixture CI deferral.
  evidence: Action epic-11-retro-item-47-prove-registered-fixture-commands-and-current-platform-compatibility is done. The opt-in external assertion resolves the domain-keyed public processor and dispatches CreateConversation through the public router, checks the serialized event and typed state, and verifies a no-op in a fresh request scope. The new blocking CI job checks out only the root-pinned Builds/EventStore dependencies, performs locked Release fixture restore/build and requires all six original tests plus the new assertion, with zero failures/skips/errors. Post-review local reproduction passed 7 compatibility tests, 8 result-guard tests and 330 existing fixture/workflow tests; missing-import and removed-registration controls failed as intended. All 17 frozen fixture/lock paths are unchanged. This resolution supersedes only the earlier Story 11.2 no-CI and unproven command-registration deferrals plus the A-3 split entry. Keep historical entries and accepted evidence unchanged; package-profile restoration, duplicate-build risks, path-dependent historical assembly hashes, public replay/serialized-state coverage and A-4 remain outside this resolution. The CI definition is validated locally; no remote CI run is claimed before push.

## Resolved by Epic 11 retrospective A-4 (2026-10-21)

- source_spec: `_bmad-output/implementation-artifacts/spec-epic-11-retro-a4-fixture-file-layout-disclosure.md`
  summary: Disclosed the frozen fixture's scoped multi-type-file exception and the 13-versus-18 file sensitivity, retaining the accepted estimate's low comparison confidence.
  evidence: Action epic-11-retro-item-48-disclose-fixture-file-layout-exception is done. The separate docs/minimal-module-file-layout-disclosure.md reconciles the approved inventory with the normal one-type-per-file rule, names the four co-located module types and one co-located state type, and distinguishes measured 13 files / 77.59% from hypothetical 18 files / 68.97% against 58 estimated files. It explains the four generated lock exclusions, unchanged 451 physical / 396 nonblank LOC for the measured sample, and the unverified layout of the unreconstructed reference. Future comparable measurements use the normal convention unless explicitly excepted. All four independent review findings were patched; three existing threshold tests and the documented independent recount/arithmetic/link checks passed. All 180 protected paths are byte-identical to entry, including the fixture, accepted evidence/receipts, guidance, original specifications, retrospective and SM-1 history. This supersedes only the earlier A-4 split entry and F-4 disclosure scope; it does not revise historical acceptance, upgrade comparison confidence or resolve A-3's separate public replay/rehydration follow-up.

- source_spec: `_bmad-output/implementation-artifacts/spec-5-4-ext-conv-ai-1-owner-qualification.md`
  summary: Install the production Conversations-to-conformance-receiver transport with current owner-qualified authority and independently enrolled identities before EXT-CONV-AI-1 qualification.
  evidence: No production IConversationDeletionReceiver host adapter or installed current bindings were found; the new SDK receipt domain supplies a receiver protocol only. This pre-existing gap remains required delivery work and blocks the in-progress owner qualification; it is not an availability waiver.


## Resolved by five deferred admission and replay safeguards (2026-10-22)

- source_spec: `_bmad-output/implementation-artifacts/spec-five-deferred-admission-and-replay-safeguards.md`
  summary: Resolved BH-R2-01, binding all six implemented legacy command payload actors and scopes to the authenticated human Party and envelope.
  evidence: ConversationAgentAdmissionStage recognizes short, full and assembly-qualified legacy wrappers, validates tenant/conversation identity, compares ActorPartyId with the admitted Party, and refuses malformed or unsupported payloads and aliases. ConversationAdmissionSafeguardTests covers each wrapper and alias with accepted identities and independently altered actor, tenant and conversation fields.
- source_spec: `_bmad-output/implementation-artifacts/spec-five-deferred-admission-and-replay-safeguards.md`
  summary: Resolved BH-R2-02, refusing legacy participant, project and governance mutations after approved source deletion.
  evidence: All five existing legacy mutation validators include IsDeleted in their content-safe conversation_not_open gate. ApprovedDeletionRejectsEveryLegacyMutation proves positive controls before deletion and rejection after serialized deletion replay while preserving the source's deletion checkpoint and domain state.
- source_spec: `_bmad-output/implementation-artifacts/spec-five-deferred-admission-and-replay-safeguards.md`
  summary: Resolved BH-R2-03, binding restricted membership and posting wrapper timestamps to portable OperationTimestamp.
  evidence: Both aggregate handlers require present portable timestamps equal to wrapper timestamps before any retry/no-op branch. Regression cases cover missing and contradictory evidence before initial append and after persistence while preserving equivalent instants expressed with nonzero offsets; an exact original post retry remains valid after an independently admitted later human edit.
- source_spec: `_bmad-output/implementation-artifacts/spec-five-deferred-admission-and-replay-safeguards.md`
  summary: Resolved BH-R2-06, rejecting null, empty or whitespace retained message-edit text before replay-state mutation.
  evidence: ConversationState validates retained edit text before changing revision or content. BlankRetainedEditCannotMutateOrBecomeAuthoritative proves unchanged direct state, malformed_payload from the replay verifier, and unavailable serialized-source/query results; valid retained edits preserve original intent and current provenance.
- source_spec: `_bmad-output/implementation-artifacts/spec-five-deferred-admission-and-replay-safeguards.md`
  summary: Resolved BH-R2-07, preserving immutable delivery attempt targets during deletion replay.
  evidence: Retained Attempt and Acknowledge events cannot rebind any previously recorded attempt target, including older attempts. Direct rejection leaves state unchanged and serialized source reads fail closed. Same-target retries and command-generated target-conflict quarantine remain replayable, preserving the original attempt mapping.

These five resolutions supersede only the named October 8 package-publication deferrals. Original ledger entries and historical evidence remain unchanged; BH-R2-04, BH-R2-05 and the other package-publication follow-ups remain outside this batch.


## Deferred from: five deferred admission and replay safeguards review (2026-10-22)

- source_spec: `_bmad-output/implementation-artifacts/spec-five-deferred-admission-and-replay-safeguards.md`
  summary: Decide whether existing restricted membership no-op retries must reject explicitly supplied default or pre-2000 matching timestamps.
  evidence: Verified low-impact pre-existing behavior: AddAgentParticipant returns NoOp for existing matching membership before IsValidOccurrence checks the wrapper year. Portable/wrapper binding now rejects missing or contradictory values, but matching invalid instants can still reach that old no-op branch. No membership or event is changed; enforcing occurrence shape before retry recognition should preserve legitimate old timestamps after later source events.


## Resolved by five deferred metadata, recovery and replay fixes (2026-10-23)

- source_spec: `_bmad-output/implementation-artifacts/spec-five-deferred-metadata-recovery-and-replay.md`
  summary: Resolved BH-F09 by withholding metadata when a native tenant verification sample claims a future instant, including the final sample after resource I/O.
  evidence: The handler and authorization confirmation reuse the authorization clock. Regressions isolate each native sampling boundary and cover final-only future evidence, past/current samples and an advancing clock while preserving persisted generation time.
- source_spec: `_bmad-output/implementation-artifacts/spec-five-deferred-metadata-recovery-and-replay.md`
  summary: Resolved EC-F01 by requiring a durable matching native owner selection before treating a metadata generation as completed, and repairing missing or semantically corrupt selections on producer redelivery.
  evidence: Durability verifies selection identity, source proof, stable ETag and the existing SDK owner receipt where available. Native endpoint regressions exercise deletion, semantic corruption including batch identity, interrupted repair, restored persisted end state and successful owner proof; legacy and rebuilt completed retries remain mutation-free. Unparseable storage bytes and upstream default rebuild-plan restart rediscovery remain outside this typed-row repair.
- source_spec: `_bmad-output/implementation-artifacts/spec-five-deferred-metadata-recovery-and-replay.md`
  summary: Resolved VG-R01 by proving explicit null-label reclassification through event replay, persisted metadata completeness and an authorized metadata query.
  evidence: The existing reclassification regression now covers null/non-null labels and asserts owner classification/purpose, native proof, original event bytes and complete returned metadata, including JSON-null safeLabel.
- source_spec: `_bmad-output/implementation-artifacts/spec-five-deferred-metadata-recovery-and-replay.md`
  summary: Resolved the deferred invalid membership timestamp no-op by rejecting explicitly supplied matching default/pre-2000 timestamps before retry recognition.
  evidence: Behavioral cases reject both shapes before initial append and after serialized membership replay while preserving state/source and valid retries. Monotonic-time validation remains after exact retry recognition; supported offsets and valid original retries after later source events remain covered.
- source_spec: `_bmad-output/implementation-artifacts/spec-five-deferred-metadata-recovery-and-replay.md`
  summary: Resolved the Epic 11 A-3 public replay and serialized-state rehydration coverage gap in the external compatibility assertion.
  evidence: The registered-command assertion now invokes public ReplayAsync in a fresh scope, verifies the replay outcome, sequence and serialized state, and submits detached JSON state to registered processing in another scope. All seven compatibility tests pass through the exact identity/counter guard; the frozen fixture, locks and accepted historical evidence are unchanged. This is in-process SDK behavior coverage, not persistence evidence.

These additive resolutions supersede only the five named open scopes. The separate native-success coverage gap was already closed at entry and is not counted again.


## Deferred from: five deferred metadata, recovery and replay review (2026-10-23)

- source_spec: `_bmad-output/implementation-artifacts/spec-five-deferred-metadata-recovery-and-replay.md`
  summary: Provide platform-supported recovery for unreadable raw selected-owner storage bytes while preserving unknown interrupted-batch evidence.
  evidence: R1, medium, pre-existing SDK boundary. ReadModelBatchEnvelope.IsEnvelope classifies malformed JSON as envelope-like; pending recovery refuses invalid evidence before Conversations can perform typed-row durability checks, and the writer uses that same store. Missing/semantically corrupt selection rows now converge; raw malformed storage remains fail-closed. A safe SDK recovery seam and malformed-byte/redelivery regression are required before claiming repair of this separate storage fault; bypassing or erasing possible envelope evidence in the module is not safe.

- source_spec: `_bmad-output/implementation-artifacts/spec-epic-16-adoption-preparation.md`
  summary: Make the pre-existing Epic 16 prerequisite test fixture independent of initialized reference submodules in repository-only CI.
  evidence: `.github/workflows/ci.yml` checks out with `submodules: false`, while `_bmad/scripts/tests/test_verify_epic_16_prerequisites.py` copies live `references/` files. In an isolated checkout-shaped copy with no reference contents, `/usr/bin/python3 -m pytest -q -p no:cacheprovider _bmad/scripts/tests/test_verify_epic_16_prerequisites.py` exited 1 with 1 passed and 36 fixture errors; log `/tmp/epic16-prerequisite-without-submodules-0mfmjck7/prerequisite-ci.log`. This limitation predates the new adoption suite; its existing assertions and pinned prerequisite sources remain unchanged.

- source_spec: `_bmad-output/implementation-artifacts/spec-epic-16-adoption-preparation.md`
  summary: Resolve accepted Platform/Builds module-tool schema incompatibility with the EventStore-required APP_API_TOKEN configuration key.
  evidence: EventStore `DaprAppChannelToken.ConfigurationKey` is `APP_API_TOKEN`; accepted Builds schema configurationKey regex permits only alphanumeric colon-separated segments. `dotnet tool run hexalith-module -- validate --manifest module/hexalith.module-manifest.v2.json` exits 1 with HXP002 at the corrected secret key and extension input key. Keep the SDK-correct candidate and exact FAIL observations; adoption requires an owner-approved schema/tool successor or supported transport binding, not a fabricated colon-key alias or unapproved dependency upgrade.

## Resolved by five deferred validation and tracking fixes (2026-10-23)

- source_spec: `_bmad-output/implementation-artifacts/spec-five-deferred-validation-and-tracking-fixes.md`
  summary: Resolved the September 25 Story 7.2 duplicate root-path regression gap.
  evidence: The root checker suite now independently exercises separate submodule names declaring one path and a repeated path setting under one name, with matching gitlinks as positive controls. Both existing duplicate guards must remain effective.
- source_spec: `_bmad-output/implementation-artifacts/spec-five-deferred-validation-and-tracking-fixes.md`
  summary: Resolved the September 25 Story 7.2 mismatch between working-tree declarations and staged gitlinks.
  evidence: check-root-submodules.py reads the resolved regular indexed .gitmodules blob alongside indexed gitlinks. Regressions cover unstaged edits hiding invalid staged declarations, unstaged invalid edits over valid staged declarations, absent worktree files, absent index entries and index conflicts, without opening submodule worktrees.
- source_spec: `_bmad-output/implementation-artifacts/spec-five-deferred-validation-and-tracking-fixes.md`
  summary: Resolved October 8 Current Blind 9 by computing each retained PowerShell TRX invocation's status from its own added failures.
  evidence: Test-TrxResult preserves the caller's failure list and compares its size at entry and return. Direct-function regressions exercise a green receipt with unrelated prior errors, a receipt adding errors, and a later green receipt sharing that same list.
- source_spec: `_bmad-output/implementation-artifacts/spec-five-deferred-validation-and-tracking-fixes.md`
  summary: Resolved October 8 Current Blind 10 by replacing substring contract-test selection with exact case-sensitive identity matching.
  evidence: Qualified selectors match the complete TRX name; historical bare selectors match the final method segment exactly. Positive bare/qualified controls and prefix, suffix, case, wrong-class and wildcard negatives preserve native-name compatibility and reject lookalikes; the existing duplicate-contract regression remains in the disposable suite.
- source_spec: `_bmad-output/implementation-artifacts/spec-five-deferred-validation-and-tracking-fixes.md`
  summary: Resolved the October 1 stale V14 sprint-header entry, also reported October 11.
  evidence: The header identifies August 18 state as historical and directs readers to actual lifecycle rows and the current-change/IR-0 disposition. Non-comment sprint contents are byte-identical to entry; no lifecycle value, accepted authority record or historical result is changed.

These five resolutions supersede only the named validation and tracking scopes. The already implemented final release-plan recheck and non-mutating contract-snapshot output were verified during investigation and are not counted as new fixes. Accepted evidence and original ledger entries remain unchanged.

## Deferred from: five deferred validation and tracking review (2026-10-23)

- source_spec: `_bmad-output/implementation-artifacts/spec-five-deferred-validation-and-tracking-fixes.md`
  summary: Improve the root-submodule checker's diagnostic for a staged .gitmodules file containing no path or URL settings.
  evidence: R5, low, pre-existing. Git config --get-regexp exits 1 for a comment-only configuration, and the helper raises ValueError before its intended no-root-submodules diagnostic. The CLI catches it and fails closed. A separately scoped correction can interpret the no-match result explicitly and verify the diagnostic without accepting malformed config or other Git failures.

- source_spec: `_bmad-output/implementation-artifacts/spec-five-deferred-validation-and-tracking-fixes.md`
  summary: Reconcile the frozen minimal-module fixture's accepted lock graphs with the current root-pinned EventStore dependency graph through the approved fixture successor process.
  evidence: Baseline CI run 39971222910 at b2fa7d93c1a8c0eca6c02fe1c7ecb9418ae5bee4 passed seven external compatibility assertions, then failed locked fixture restore with NU1004 for EventStore ServiceDefaults and Aspire graph drift. The five validation fixes change neither those locks nor dependency pins. Preserve accepted fixture/evidence bytes and the locked-mode gate; do not disable locked restore to conceal the failure.

## Resolved by five deferred repository tooling safeguards (2026-10-23)

- source_spec: `_bmad-output/implementation-artifacts/spec-five-deferred-tooling-safeguards.md`
  summary: Resolved the October 23 root-checker no-declarations diagnostic follow-up.
  evidence: Empty, comment-only and unrelated indexed configuration produces the intended no-root-submodules diagnostic, while undeclared indexed gitlinks remain visible. Only the configuration query's silent, empty exit 1 is treated as no match; malformed configuration retains its Git error and fails closed.
- source_spec: `_bmad-output/implementation-artifacts/spec-five-deferred-tooling-safeguards.md`
  summary: Resolved the July 27 unstaged nested gitlink dirt blind spot recorded in both review passes.
  evidence: Promotion inspection ignores nested working-file dirt while detecting staged and unstaged nested revision movement. Disposable repository regressions retain the nested HEAD, contents and parent index, and preserve initialized/uninitialized nontraversal controls. No real dependency or nested submodule was initialized or changed.
- source_spec: `_bmad-output/implementation-artifacts/spec-five-deferred-tooling-safeguards.md`
  summary: Resolved the October 11 generic successor lifecycle key coupling to spec filenames.
  evidence: Successor retention resolves the unique exact numeric story identity from development_status and rejects missing or ambiguous tracking evidence. Differing spec/tracker slugs and numeric prefix collisions are covered; historical retained-candidate mappings remain authoritative. Current 10.2–10.4 filenames already match their tracker keys, so the original prediction of their immediate failure is not repeated.
- source_spec: `_bmad-output/implementation-artifacts/spec-five-deferred-tooling-safeguards.md`
  summary: Resolved the October 19 fixture-proof empty ProjectReference Include sub-scope.
  evidence: Direct and transitive missing, empty and whitespace-only Includes fail with the existing restore blocker before graph normalization can silently omit them. Hermetic controls preserve valid Windows-style paths, local references, supported property-based references and transitive platform closure. Accepted fixture and evidence bytes remain unchanged; other sub-scopes in that original ledger entry are not claimed as resolved.
- source_spec: `_bmad-output/implementation-artifacts/spec-five-deferred-tooling-safeguards.md`
  summary: Resolved the September 25 Story 7.2 idealized project-selection and approved-skip regression gap.
  evidence: Disposable mixed-solution coverage includes source projects and File entries while preserving the exact root test-project inventory and derived totals. Approved skipped-test fixtures exercise exact test-name acceptance and reject lookalike names, different project-prefixed names and absent approvals without changing accepted story contracts or their skip policy. Assembly-specific approval for identical fully qualified test names remains a separate contract question below.

These five additive resolutions supersede only the named scopes. Historical entries remain intact. The recent intentional application-only CI policy and the separate frozen fixture lock-graph drift are unchanged.

## Deferred from: five deferred repository tooling safeguards review (2026-10-23)

- source_spec: `_bmad-output/implementation-artifacts/spec-five-deferred-tooling-safeguards.md`
  summary: Decide whether skipped-test approvals must distinguish identical fully qualified test names in different assemblies.
  evidence: R5, medium, pre-existing contract limitation. The approved skip shape contains test and reason, and Story 7.2 checks each skipped row's test name against that global map; it has no assembly field. Current negative coverage proves exact name identity, including different project-prefixed names, rather than authorization scoped to an assembly. Two declared assemblies can carry the same fully qualified test name, so per-assembly isolation needs an explicit successor policy and behavior regression; this batch preserves existing approved-skip semantics.

## Resolved by five deferred record verification safeguards (2026-10-23)

- source_spec: `_bmad-output/implementation-artifacts/spec-five-deferred-record-verification-safeguards.md`
  summary: Resolved the September 22 generator root-declaration deduplication defect.
  evidence: root_submodule_paths rejects duplicate committed paths with INVALID_SCOPE rather than collapsing them. Disposable controls cover distinct submodule names and repeated settings under one name, including a worktree edit that hides the committed duplicate. Existing Story 7.2 blocker mapping remains intact.
- source_spec: `_bmad-output/implementation-artifacts/spec-five-deferred-record-verification-safeguards.md`
  summary: Resolved the October 19 fixture-proof first-matching-assembly sub-scope.
  evidence: Assembly discovery compares every present consuming copy for platform and fixture-owned assemblies and fails with MINIMAL_FIXTURE_BUILD_FAILED when a later copy differs, retaining preferred deterministic selection for identical copies and the existing platform Release-output check. Hermetic two/three-copy controls preserve published output bytes when a hidden stale copy is rejected. SDK coupling and other portions of the original compound entry are not claimed as resolved.
- source_spec: `_bmad-output/implementation-artifacts/spec-five-deferred-record-verification-safeguards.md`
  summary: Resolved the July 30 pass-8 repeated-format precedence sub-scope.
  evidence: Early-error format selection honors the last format option before the option terminator, matching argparse for full, abbreviated and inline flags. Regressions inject a pre-parse GateError through main and exercise a real parser error, checking actual JSON, Markdown or bundle error output. Other parsing issues in that compound entry remain separate.
- source_spec: `_bmad-output/implementation-artifacts/spec-five-deferred-record-verification-safeguards.md`
  summary: Resolved the September 23 missing nondefault passExitCodes regression.
  evidence: A fresh passing JUnit ledger is accepted when zero appears in a nondefault passing-exit list and rejected with TEST_RESULTS_FAILED when zero is excluded. The cases verify derived exit, verdict, summary category and blockers without editing any accepted contract.
- source_spec: `_bmad-output/implementation-artifacts/spec-five-deferred-record-verification-safeguards.md`
  summary: Resolved the July 28 read-only verification state-preservation coverage gap and exposed index refresh.
  evidence: Passing and failing live/historical CLI checks in ordinary and linked worktrees snapshot disposable repository file bytes, modes and mtimes, empty directories and directory modes, ignored outputs and resolved Git/common administration directories, plus HEAD, refs, index entries, gitlinks and status. A same-content source timestamp change exposed optional Git index refresh; generator and embedded promotion inspection now disable optional locks and preserve the snapshot exactly.

These additive resolutions supersede only the five named scopes. Accepted evidence, fixture sources and lock graphs, historical entries, CI policy and dependency pins remain unchanged.

## Resolved by five deferred record parsing safeguards (2026-10-23)

- source_spec: `_bmad-output/implementation-artifacts/spec-five-deferred-record-parsing-safeguards.md`
  summary: Resolved the July 30 pass-8 quoted frontmatter scalar with trailing comment defect.
  evidence: Quoted single-line scalars recognize comments after their closing quote, preserve embedded hash characters and escaped quotes, and reject malformed quoted input with INVALID_SCOPE. A disposable CLI regression resolves the actual commented baseline rather than retaining its quote characters.
- source_spec: `_bmad-output/implementation-artifacts/spec-five-deferred-record-parsing-safeguards.md`
  summary: Resolved the July 30 pass-8 UTF-8 BOM frontmatter sub-scope.
  evidence: Frontmatter parsing accepts a single leading BOM without changing source bytes or replacement offsets. Disposable CLI regressions bind the real baseline with BOM alone and combined with a quoted trailing comment.
- source_spec: `_bmad-output/implementation-artifacts/spec-five-deferred-record-parsing-safeguards.md`
  summary: Resolved the July 30 pass-8 root-level sprint output allowance sub-scope.
  evidence: The sibling sprint path is constructed as a normalized POSIX path, avoiding the spurious ./ prefix for a root-level story. Root and nested story regressions allow dirty sprint output while retaining the unrelated-source WORKTREE_NOT_CLEAN guard and normalized File List paths.
- source_spec: `_bmad-output/implementation-artifacts/spec-five-deferred-record-parsing-safeguards.md`
  summary: Resolved the July 30 pass-8 YAML block indicators accepted as nonempty skip reasons sub-scope.
  evidence: The existing narrow scalar policy explicitly rejects unsupported unquoted block indicators with INVALID_SCOPE before a skipped test can receive approval. Chomping, indentation and commented indicators are covered, and quoted literal pipe/greater-than values remain supported.
- source_spec: `_bmad-output/implementation-artifacts/spec-five-deferred-record-parsing-safeguards.md`
  summary: Resolved the July 30 pass-8 prose marker hijacking sub-scope.
  evidence: Record anchors and historical classification share structural-line recognition outside fenced examples. Inline, blockquoted and fenced marker mentions preserve pre-generator classification and remain unchanged during real block insertion; valid generated records remain verifiable, and unmatched, reversed or duplicate structural markers still block.

These five additive resolutions supersede only the named parsing scopes. Other portions of the original compound findings remain separate. Accepted records, fixture sources and locks, historical ledger entries, CI policy and submodule pointers remain unchanged.

## Resolved by five deferred measurement safeguards (2026-10-23)

- source_spec: `_bmad-output/implementation-artifacts/spec-five-deferred-measurement-safeguards.md`
  summary: Resolved the July 30 pass-8 embedded promotion gate's acceptance of SCOPE_NOT_EVALUATED.
  evidence: Live generation retains the checker document verbatim but returns PROMOTION_GATE_NOT_PASS when its warnings say no scope was evaluated. Disposable CLI controls cover baseline equal to candidate with empty scope and successful explicit scope at that same baseline.
- source_spec: `_bmad-output/implementation-artifacts/spec-five-deferred-measurement-safeguards.md`
  summary: Resolved the July 30 pass-8 missing require-remote pass-through regression.
  evidence: A disposable local-origin fixture proves a published submodule revision passes, an unpublished revision passes without the remote requirement, and that same revision fails with embedded REMOTE_COMMIT_UNAVAILABLE and outer PROMOTION_GATE_NOT_PASS when require-remote is supplied. This protects existing forwarding behavior; remote cache freshness remains a separate limitation.
- source_spec: `_bmad-output/implementation-artifacts/spec-five-deferred-measurement-safeguards.md`
  summary: Resolved the July 30 pass-8 live/historical mismatch for the same skipped test identity in multiple projects.
  evidence: The Allowed Skipped Tests table records repeated occurrence counts, retaining legacy yes/no for one/zero, and historical verification sums occurrences. Disposable two-project roundtrips cover one/two occurrences and reject missing, negative, fractional and inconsistent counts. Exact-name global approvals are unchanged; assembly-specific approval remains a separate deferred decision.
- source_spec: `_bmad-output/implementation-artifacts/spec-five-deferred-measurement-safeguards.md`
  summary: Resolved the July 30 pass-8 legacy seven-column shim's fabricated executed counts.
  evidence: Historical parsing exposes absent execution evidence as JSON null and explicitly disclosed Markdown em dashes while retaining the seven-column layout. Modern tables require numeric execution evidence consistent with Passed plus Failed; modern omissions, negative/inconsistent counts and mixed column layouts fail closed. No accepted record bytes are rewritten.
- source_spec: `_bmad-output/implementation-artifacts/spec-five-deferred-measurement-safeguards.md`
  summary: Resolved the July 30 pass-8 native TRX parsing regression gap.
  evidence: Parser and project-result derivation consume retained native one-test passing and 415-test failing receipts, asserting actual counters, assembly identity, distinct cases, failure propagation and artifact hashes. Copied counter-fault variants must produce TEST_COUNT_INCONSISTENT; retained source receipt bytes remain untouched. This closes the native-input coverage sub-scope without claiming new binary provenance or completeness guarantees.

These five additive resolutions supersede only the named measurement scopes. Historical ledger entries, accepted evidence, fixture locks, dependency pins, CI policy and gitlinks are unchanged.

## Deferred from: five deferred measurement safeguards review (2026-10-23)

- source_spec: `_bmad-output/implementation-artifacts/spec-five-deferred-measurement-safeguards.md`
  summary: Bind historically recorded skip identities and reasons to their versioned source policy.
  evidence: R4, medium, pre-existing. A disposable native CLI probe generates a passing skipped-test record, renames its allowance-table identity to Unapproved.Test with a fabricated reason, and historical verification still returns exit 0. Occurrence arithmetic is now checked, but policy-source equality is not. A separately scoped fix must establish the appropriate historical policy source without rewriting accepted records.
- source_spec: `_bmad-output/implementation-artifacts/spec-five-deferred-measurement-safeguards.md`
  summary: Reconcile live output self-accounting with historical File List verification for equal-baseline candidates.
  evidence: R5, medium, pre-existing. A disposable baseline-equals-candidate run with explicit promotion scope passes live generation; after block insertion, historical verification returns FILE_LIST_DRIFT because the live File List includes its story output while the committed range is empty. The new promotion-scope control correctly proves evaluated scope but does not repair this independent file-boundary contract mismatch.

## Resolved by five deferred record portability safeguards (2026-10-23)

- source_spec: `_bmad-output/implementation-artifacts/spec-five-deferred-record-portability-safeguards.md`
  summary: Resolved the October 23 measurement-review R5 live/historical File List self-accounting mismatch.
  evidence: Generated historical v1 verification includes the story output and optional sibling sprint output alongside the exact committed source range, including equal-baseline candidates. Disposable native CLI controls cover absent, committed and uncommitted sprint outputs, later output removal and rejection of a missing story plus an unexpected source. Pre-generator committed-range semantics and accepted record bytes are unchanged.
- source_spec: `_bmad-output/implementation-artifacts/spec-five-deferred-record-portability-safeguards.md`
  summary: Resolved the July 28 and July 30 pass-8 root HEAD observation inconsistency scope.
  evidence: Live staged-delta and candidate-binding checks share one canonical root head; the embedded promotion checker receives the canonical candidate. A final head comparison blocks observed concurrent movement with CANDIDATE_NOT_FINAL. Deterministic disposable commits during staged-delta and promotion inspection both block. This detects observed head changes without claiming a repository lock, atomic file snapshot or detection of movement away and back between observations.
- source_spec: `_bmad-output/implementation-artifacts/spec-five-deferred-record-portability-safeguards.md`
  summary: Resolved the July 28 historical pytest coupling to live workspace commit ranges.
  evidence: Disposable generated and pre-generator records replace the three real-record probes and hard-coded 37-path inventory. Native historical CLI tests compare explicit source inventories across different fixture ranges, preserve complete disposable repository state and retain classification, generated-block and exact-set assertions. Accepted historical files are neither edited nor required as mutable test fixtures.
- source_spec: `_bmad-output/implementation-artifacts/spec-five-deferred-record-portability-safeguards.md`
  summary: Closed the July 27 pass-2 corrupt unrelated gitdir-file warning verification scope.
  evidence: The existing UNRELATED_SUBMODULE_UNINSPECTABLE behavior is now covered for a missing gitdir and malformed gitfile, with clean positive controls. Regressions preserve fixture file bytes, modes and mtimes, index/status and empty nested worktrees, then restore the original gitfile. This adds regression evidence for already-correct nonblocking behavior; no production warning policy changed.
- source_spec: `_bmad-output/implementation-artifacts/spec-five-deferred-record-portability-safeguards.md`
  summary: Closed the July 27 case-mismatched promotion-path verification scope.
  evidence: Native CLI controls reject lower/upper-case variants with PATH_NOT_ROOT_DECLARED and preserve root/submodule revisions and the index. A direct inspection spy proves exact declaration membership is checked before filesystem inspection, covering the case-insensitive-filesystem concern without requiring such a host. This adds regression evidence for the existing rejection; no production path policy changed.

These five resolutions supersede only the named scopes. Existing behavior verified by new tests is distinguished from production fixes. Historical skip-policy binding, accepted evidence, fixture locks, dependencies, lifecycle tracking, CI policy and gitlinks remain unchanged.

Review strengthened these same scopes with incompatible sprint-mode rejection, committed-sprint omission checks, an equal-baseline pre-generator control and independently authored legacy records containing real promotions, deletions and renames. All six review findings were patched and independently rechecked.

## Resolved by five deferred successor validation safeguards (2026-10-24)

- source_spec: `_bmad-output/implementation-artifacts/spec-five-deferred-successor-validation-safeguards.md`
  summary: Resolved the October 3 generic successor method-selector rejection of parameterized xUnit TRX names.
  evidence: Exact method identity can be followed by parenthesized theory arguments; actual case names remain in the assertion ledger. Disposable controls include names from a retained native receipt and reject foreign classes, casing changes and prefix/suffix lookalikes. Existing candidate assembly, counter and no-skip checks remain required; this does not authorize arbitrary custom display names.
- source_spec: `_bmad-output/implementation-artifacts/spec-five-deferred-successor-validation-safeguards.md`
  summary: Resolved the October 3 generic successor confusion between domain status and machine verdicts.
  evidence: Explicit passing result or integer-zero exit evidence can coexist with a domain status. Recognized legacy verdict statuses remain supported; absent verdicts, malformed results, contradictory failures, noninteger exits and nonempty blockers fail. No domain status alone supplies a passing verdict, and accepted UX disposition bytes are unchanged.
- source_spec: `_bmad-output/implementation-artifacts/spec-five-deferred-successor-validation-safeguards.md`
  summary: Resolved the October 3 partial scenario-summary counter omission scope.
  evidence: A summary containing any standard scenario-count key must provide all six nonnegative integer counters, positive equal required/passed counts and zero failure categories. Each missing counter and invalid value has a regression. Domain summaries without scenario counters retain their own meaning and still need explicit passing machine evidence; this does not impose one schema on unrelated domain outputs.
- source_spec: `_bmad-output/implementation-artifacts/spec-five-deferred-successor-validation-safeguards.md`
  summary: Resolved the October 3 generic solution/build output path assumptions.
  evidence: Build and restore normalize Windows solution separators and validate child project bytes before command execution. Build paths use the existing bounded read-only MSBuild TargetPath evaluator, preserving contained paths, raw root-gitlink exclusion, source stamps, freshness and hashes. Disposable cases cover custom naming/framework/output, missing or unsafe metadata, foreign stamps and default controls. Native SDK evaluation confirms imported assembly naming, net9.0 and a custom output directory without restore; the controlled stamp fixture is not claimed as a compiled binary. Ambiguous target metadata fails closed rather than guessing.
- source_spec: `_bmad-output/implementation-artifacts/spec-five-deferred-successor-validation-safeguards.md`
  summary: Resolved the July 28 missing disclosure for retired historical manifest assertions.
  evidence: The runbook now names the immutable file/repository identity, required evidence-pair and non-mutating public-contract comparison assertions that generic record generation does not replace. It identifies the PowerShell asset as historical and keeps separately applicable preservation/product/release checks distinct from generic record success. No new blanket gate or retroactive acceptance claim is introduced.

These five additive resolutions supersede only the named scopes. Original ledger entries, accepted evidence, fixture locks, dependencies, lifecycle tracking, CI policy and gitlinks remain unchanged.

## Deferred from: five deferred successor validation safeguards review (2026-10-24)

- source_spec: `_bmad-output/implementation-artifacts/spec-five-deferred-successor-validation-safeguards.md`
  summary: Derive or explicitly reject project configuration mappings in generic successor solution builds.
  evidence: R5, medium, pre-existing. Native MSBuild honors a project BuildType mapping from solution Release to project Debug, while both the baseline guessed-output reader and current per-project evaluator inspect Release. A candidate-stamped Release output can therefore pass without describing the effective solution build. A separately scoped solution configuration policy and native regression should bind the actual configuration or fail closed before command execution.
- source_spec: `_bmad-output/implementation-artifacts/spec-five-deferred-successor-validation-safeguards.md`
  summary: Derive the effective participating project set for generic successor solution builds.
  evidence: R6, medium, pre-existing. Native MSBuild skips projects with Build Solution="*|*" Project="false", but both baseline and current discovery include every Project entry. An existing candidate-stamped output can supply a passing build assertion for a project not built by that solution command. A separately scoped effective participation rule or explicit unsupported-layout rejection is required.
- source_spec: `_bmad-output/implementation-artifacts/spec-five-deferred-successor-validation-safeguards.md`
  summary: Bind generic successor restore receipts to evaluated ProjectAssetsFile for custom intermediate directories.
  evidence: R7, medium, pre-existing. A native SDK restore with MSBuildProjectExtensionsPath=custom-obj/ writes App/custom-obj/project.assets.json, while generic restore discovery still inspects App/obj/project.assets.json. The current batch fixes solution separators and build TargetPath assumptions; custom restore output metadata remains a separate scope, with a native custom-directory positive control and default/unsafe-path regressions needed.

## Resolved by five deferred execution validation safeguards (2026-10-24)

- source_spec: `_bmad-output/implementation-artifacts/spec-five-deferred-execution-validation-safeguards.md`
  summary: Resolved October 24 review R5 by explicitly rejecting solution configuration directives before generic build or restore execution.
  evidence: BuildType and Platform directives at solution, folder or project scope produce SCENARIO_COMMAND_UNSUPPORTED rather than binding a guessed project configuration. Native MSBuild independently confirms a Debug solution can build a Mapped project configuration; disposable reader controls prove rejection before command launch while ordinary solutions remain supported. This is an explicit unsupported-layout policy, not effective configuration derivation.
- source_spec: `_bmad-output/implementation-artifacts/spec-five-deferred-execution-validation-safeguards.md`
  summary: Resolved October 24 review R6 by rejecting solution Build participation directives before generic build or restore execution.
  evidence: A listed project with a Build exclusion cannot supply a passing assertion from an existing output. Native MSBuild independently confirms the excluded project does not build, and disposable reader controls reject inherited and per-project directives before command launch. Ordinary project inventories remain supported; the generic reader does not claim to derive an effective excluded-project set.
- source_spec: `_bmad-output/implementation-artifacts/spec-five-deferred-execution-validation-safeguards.md`
  summary: Resolved October 24 review R7 by binding generic restore receipts to evaluated ProjectAssetsFile.
  evidence: The existing bounded read-only evaluator supplies restore metadata; default, custom, parent-relative and Windows-style paths retain repository containment, root-gitlink exclusion and distinct output identities. Missing, ambiguous, unavailable or unsafe metadata cannot fall back to default assets. A native offline locked SDK restore writes custom-obj/project.assets.json and the real reader binds its hash, preserving the allowed older timestamp for no-op restore assets.
- source_spec: `_bmad-output/implementation-artifacts/spec-five-deferred-execution-validation-safeguards.md`
  summary: Closed October 8's retained Story 9.2 command-suppression regression gap through the real generator-to-reader boundary.
  evidence: New disposable coverage runs real v2_generate and successor readers for both builds, Python and all five TRX scenarios, rejecting command launches and preserving exact binary/result bytes and nanosecond modification times. An isolated in-memory forwarding-removal mutant fails at its first build launch. Authority/fact/fault adapters and read-only metadata remain synthetic; no native acceptance or binary-provenance claim is made.
- source_spec: `_bmad-output/implementation-artifacts/spec-five-deferred-execution-validation-safeguards.md`
  summary: Resolved October 8's static conformance declaration acceptance of BASH_ENV shell-startup overrides.
  evidence: The narrow declaration reader rejects workflow environment mappings and environment overrides throughout the conformance job, including setup steps and quoted, inline, dynamic and merged forms. Other-job mappings remain supported. All 56 hermetic cases pass; removing both guards in memory makes 52 negative cases fail. The tests join routine directory collection without restoring historical CI or changing live workflow bytes.

These five additive resolutions supersede only the named scopes. Original ledger entries, accepted evidence, fixture locks, dependency pins, lifecycle rows and gitlinks remain unchanged.

Review also closes the same participation scope for custom ProjectType definitions and explicit project Type attributes. The restore/build output identity check now rejects hardlink aliases as well as duplicate resolved paths. The environment scope also rejects job containers and unchecked run steps; the original exact locked-tooling setup remains supported.

## Deferred from: five deferred execution validation safeguards review (2026-10-24)

- source_spec: `_bmad-output/implementation-artifacts/spec-five-deferred-execution-validation-safeguards.md`
  summary: Evaluate generic build and restore output metadata with the effective solution global-property context.
  evidence: R4, medium, pre-existing at both entry 76304120ac0ab0a793b8c0dc2a04acfe931cffc5 and the new reader. A native SDK solution with no explicit configuration directives supplies SolutionDir and restores into solution-obj when project imports condition on that property; standalone MSBuild evaluation and the old guessed-assets reader can instead bind an existing obj/project.assets.json. Reproduction /tmp/blind-native-assets-context-um1zlbhv. This requires a separately scoped solution-context policy and persisted native regression; ordinary custom intermediate directories are fixed by the current batch, while conditional solution-global layouts remain disclosed limitations.
- source_spec: `_bmad-output/implementation-artifacts/spec-five-deferred-execution-validation-safeguards.md`
  summary: Validate the structure and owning-project identity of retained restore assets before treating their bytes as restore evidence.
  evidence: R6, medium, pre-existing. Both the former default-path reader and the evaluated-path reader accept arbitrary nonempty bytes at the selected assets path when command execution is suppressed. The current change binds the evaluated path, containment, file identity and hash, not the semantic NuGet assets graph. A separately scoped assets-shape/project-binding contract and positive native/malformed/foreign-owner controls are needed; successful live command execution still remains independently required.


## Resolved by five deferred record evidence safeguards (2026-10-24)

- source_spec: `_bmad-output/implementation-artifacts/spec-five-deferred-record-evidence-safeguards.md`
  summary: Resolved October 24 execution-review R4 for standard solution-global output context.
  evidence: Generic solution build/restore metadata evaluation supplies the native solution location globals; BuildingSolutionFile is true for build and unset for restore. A persisted offline SDK regression compiles standalone and solution outputs, records the native context difference and binds the actual solution DLL/assets hashes despite misleading standalone outputs. Direct-project behavior and explicit unsupported solution-layout rejection remain unchanged; this does not claim arbitrary solution configuration support.
- source_spec: `_bmad-output/implementation-artifacts/spec-five-deferred-record-evidence-safeguards.md`
  summary: Resolved October 24 execution-review R6 for retained restore-assets shape and owning-project identity.
  evidence: Strict JSON assets versions 3/4 require graph section/value shapes, framework metadata and both absolute restore owner identities matching the selected project. Native package-free graphs pass; malformed, duplicate-key, foreign-owner, relative-owner and unsupported-version controls fail even without command execution. Empty package-free library/target contents remain valid. This binds shape and owner without asserting full NuGet graph correctness.
- source_spec: `_bmad-output/implementation-artifacts/spec-five-deferred-record-evidence-safeguards.md`
  summary: Resolved the July 28 generated promotion-table attribution ambiguity within measured range reporting.
  evidence: Six-column tables distinguish caller-declared evaluation scope from Git-derived Changed in range and explicitly state authorship is not inferred. Disposable roundtrips cover changed/unchanged and declared/undeclared combinations; falsified or malformed range states fail historical verification. Historical five-column tables retain Git-derived state and accepted record bytes are unchanged. The generator does not infer which concurrent session authored a change.
- source_spec: `_bmad-output/implementation-artifacts/spec-five-deferred-record-evidence-safeguards.md`
  summary: Closed the July 28 File List annotation reproducibility regression gap for allowed output dirt.
  evidence: Current derivation already preserves committed status rather than overwriting it with worktree dirt. Disposable regressions now pin added/modified/deleted annotations despite output edits, removal or recreation, while separately self-accounting for an untracked output. This records executable protection of existing correct behavior, not a new production correction.
- source_spec: `_bmad-output/implementation-artifacts/spec-five-deferred-record-evidence-safeguards.md`
  summary: Closed the July 30 pass-7 actual generator CLI invocation verification gap.
  evidence: Native CLI --help and direct argparse execution verify all ten contracted options and their parsed values. Ten isolated registration-removal mutations preserve the source option strings while the executable checks detect every missing capability. Historical C# substring assertions remain supplementary; source text alone no longer supplies the only regression guard for this invocation surface.

These five additive resolutions supersede only the named scopes. Historical entries, accepted records, fixture locks, dependency pins, lifecycle tracking and root gitlinks remain unchanged. Evidence-boundary and governed final-record publication are not-applicable to this routine freeform batch.

Review strengthens the same solution-context scope with native implicit Platform=AnyCPU, exact CurrentSolutionConfigurationContents, lexical directory-alias handling and escaped property arguments. Configuration XML is queried from the native wrapper through a temporary metadata-only target, with custom solution imports rejected rather than replaced. The restore-evidence scope additionally rejects native Error diagnostics, malformed immediate target entries and contradictory framework sections; absent/empty/warning diagnostics and runtime-specific target keys remain supported. All seven review findings are handled within these first two selected scopes.

- source_spec: `_bmad-output/implementation-artifacts/spec-release-corrected-module-cli.md`
  summary: Builds: serialize exact cleanup with selected native child launch to prevent a late process under a cleaned owner.
  evidence: high; review B1 in references/Hexalith.Builds/evidence/g4/module-configuration-key-release-20261025/resumed-20261025T101341Z/review/triage.json at e171c5a788eab183b32683431b084198c9b8d373. Concurrent cleanup can pass the single EnsureIssuedStateAsync check and release its provisioning lease before ExecuteSelectedAsync writes/recreates the workspace and starts a child. The selected gate has no cleanup-marker/provisioning lease. Static interleaving confirmed; no new Platform qualification. Separate incoming runtime owner work; no Platform/runtime-entry credit.

- source_spec: `_bmad-output/implementation-artifacts/spec-release-corrected-module-cli.md`
  summary: Builds: preserve the first execution-timeout cause when owner cancellation arrives during child stopping.
  evidence: medium; review B2 in references/Hexalith.Builds/evidence/g4/module-configuration-key-release-20261025/resumed-20261025T101341Z/review/triage.json at e171c5a788eab183b32683431b084198c9b8d373. RunCoreAsync records a first timestamp, kills/waits, then throws on the current caller cancellation token. NativeTestExecutor samples owner cancellation afterwards, so a later cancellation can replace the earlier timeout cause. Separate incoming runtime owner work; no Platform/runtime-entry credit.

- source_spec: `_bmad-output/implementation-artifacts/spec-release-corrected-module-cli.md`
  summary: Builds: fail closed on inaccessible Windows/macOS process environments rather than report verified absence.
  evidence: high; review B3 in references/Hexalith.Builds/evidence/g4/module-configuration-key-release-20261025/resumed-20261025T101341Z/review/triage.json at e171c5a788eab183b32683431b084198c9b8d373. Windows invalid OpenProcess and macOS errors1/13 return null without setting Verified=false. No independent ownership exclusion protects an owned process that becomes inaccessible. Actual-host behavior remains unqualified. Separate incoming runtime owner work; no Platform/runtime-entry credit.

- source_spec: `_bmad-output/implementation-artifacts/spec-release-corrected-module-cli.md`
  summary: Builds: propagate incomplete Linux /proc discovery so cleanup cannot release claims on unverified absence.
  evidence: high; review B4 in references/Hexalith.Builds/evidence/g4/module-configuration-key-release-20261025/resumed-20261025T101341Z/review/triage.json at e171c5a788eab183b32683431b084198c9b8d373. Linux scanner returns(FindProcesses(runId),true), while absent /proc and read exceptions yield no observed processes. The caller can treat this incomplete scan as verified absence and release claims. Separate incoming runtime owner work; no Platform/runtime-entry credit.

- source_spec: `_bmad-output/implementation-artifacts/spec-release-corrected-module-cli.md`
  summary: Builds: validate or redact persisted remaining-resource identities before list output.
  evidence: medium; review B5 in references/Hexalith.Builds/evidence/g4/module-configuration-key-release-20261025/resumed-20261025T101341Z/review/triage.json at e171c5a788eab183b32683431b084198c9b8d373. ValidResources checks nonnull collections only; ResourceIds and listing serialize containerIds directly. Reviewer reported fake-secret echo on same-source Debug CLI; original stream capture was not retained, so source inspection and reviewer testimony are distinguished. Separate incoming runtime owner work; no Platform/runtime-entry credit.

- source_spec: `_bmad-output/implementation-artifacts/spec-release-corrected-module-cli.md`
  summary: Builds: map list cancellation to the structured cancellation result and documented exit contract.
  evidence: medium; review B6 in references/Hexalith.Builds/evidence/g4/module-configuration-key-release-20261025/resumed-20261025T101341Z/review/triage.json at e171c5a788eab183b32683431b084198c9b8d373. CreateListCommand awaits ReadAsync without the OperationCanceledException mapping present in validation; enumeration checks cancellation per file. Reported SIGINT repro returned exit1 with empty streams. Separate incoming runtime owner work; no Platform/runtime-entry credit.

- source_spec: `_bmad-output/implementation-artifacts/spec-release-corrected-module-cli.md`
  summary: Builds: align claim receipt write/read bounds so successfully acquired claims remain discoverable and cleanable.
  evidence: medium; review B7 in references/Hexalith.Builds/evidence/g4/module-configuration-key-release-20261025/resumed-20261025T101341Z/review/triage.json at e171c5a788eab183b32683431b084198c9b8d373. Acquire has no receipt-length admission bound; ReadReceipt rejects over64KiB. Retained reviewer fixture is67,001 bytes and ReleaseOwned leaves the receipt. Public Acquire has no identity-count guard. Separate incoming runtime owner work; no Platform/runtime-entry credit.

- source_spec: `_bmad-output/implementation-artifacts/spec-release-corrected-module-cli.md`
  summary: Builds: resolve the unverified stable-storage durability expectation for terminal metadata before resource deletion.
  evidence: medium (unverified); review B9 in references/Hexalith.Builds/evidence/g4/module-configuration-key-release-20261025/resumed-20261025T101341Z/review/triage.json at e171c5a788eab183b32683431b084198c9b8d373. Atomic rename and absence of an explicit stable-storage barrier are confirmed; whether the current promise includes machine/power-loss durability and a reachable lost-terminal-record case were not established. If true impact is medium; settle with an explicit crash contract and fault-injected storage test. Separate incoming runtime owner work; no Platform/runtime-entry credit.

- source_spec: `_bmad-output/implementation-artifacts/spec-release-corrected-module-cli.md`
  summary: Builds: qualify native Windows/macOS process discovery and exact-owner cleanup on those actual hosts.
  evidence: medium; review B10,G1 in references/Hexalith.Builds/evidence/g4/module-configuration-key-release-20261025/resumed-20261025T101341Z/review/triage.json at e171c5a788eab183b32683431b084198c9b8d373. Native Windows/macOS discovery is exercised only through injected/synthetic tests in the Ubuntu lanes. Actual-host ownership/cleanup verification is missing; same root coverage gap as G1. Pre-verified gap: source/reference searches and actual CI platforms show no native Windows/macOS reader exercise; override/ContainsEntry tests do not cover discovery or cleanup. Same coverage root cause as B10. Separate incoming runtime owner work; no Platform/runtime-entry credit.

- source_spec: `_bmad-output/implementation-artifacts/spec-release-corrected-module-cli.md`
  summary: Builds: clear/rebind environment execution/catalog metadata when a later batch entry refuses descriptor creation.
  evidence: medium; review E1 in references/Hexalith.Builds/evidence/g4/module-configuration-key-release-20261025/resumed-20261025T101341Z/review/triage.json at e171c5a788eab183b32683431b084198c9b8d373. Batch loop resets ExecutionTiming but not EnvironmentBindings; a descriptor refusal returns before assigning new bindings. TestResultWriter checks owner/attempt/environment only. Retained same-source unit repro contains second selection with first execution/catalog bindings. Separate incoming runtime owner work; no Platform/runtime-entry credit.

- source_spec: `_bmad-output/implementation-artifacts/spec-5-4-ext-conv-ai-1-installed-delivery.md`
  summary: Epic 16 record authority can disagree with a runtime-qualified flag.
  evidence: maybe-false, unverified medium. Settle by reading `epic16_tooling.generate` and showing whether `runtimeQualified` is copied from the scope while `AUTHORITY.executionAllowed` stays false.

- source_spec: `_bmad-output/implementation-artifacts/spec-5-4-ext-conv-ai-1-installed-delivery.md`
  summary: Epic 16 failure receipts can keep a successful measurement payload.
  evidence: maybe-false, unverified medium. Settle by tracing `failed()` after `evaluate()` and showing a write failure leaves PASS counts in the FAIL document.

- source_spec: `_bmad-output/implementation-artifacts/spec-5-4-ext-conv-ai-1-installed-delivery.md`
  summary: Epic 16 scenarios 16.1-05 and 16.2-05 can pass on caller-supplied receipt strings.
  evidence: maybe-false, unverified medium. Settle by comparing those scenarios with the dependency recheck used by AC-16.3-04.

- source_spec: `_bmad-output/implementation-artifacts/spec-5-4-ext-conv-ai-1-installed-delivery.md`
  summary: Epic 16 capture inventory can accept hashes it did not re-read.
  evidence: maybe-false, unverified medium. Settle by running `capture.inventory` against a replaced binary whose stored sha256 still matches the in-memory row.

- source_spec: `_bmad-output/implementation-artifacts/spec-5-4-ext-conv-ai-1-installed-delivery.md`
  summary: Epic 16 TRX counter checks ignore omitted counter attributes.
  evidence: maybe-false, unverified medium. Settle with a TRX fixture whose `Counters` element omits `total` or whose outcome is `Warning`.

- source_spec: `_bmad-output/implementation-artifacts/spec-5-4-ext-conv-ai-1-installed-delivery.md`
  summary: Epic 16 native helper accepts an assembly with no SourceRevisionId attribute.
  evidence: medium. `Program.cs` uses `revisions.Any`, so an empty revision list does not fail when the informational version suffix matches.

- source_spec: `_bmad-output/implementation-artifacts/spec-5-4-ext-conv-ai-1-installed-delivery.md`
  summary: Epic 16 conversation and tenant replay accept an empty attribute clear and a missing removal.
  evidence: medium. `epic16_domain.py` updates attributes only when the map is truthy, and tenant removal uses `dict.pop` with a default.

- source_spec: `_bmad-output/implementation-artifacts/spec-5-4-ext-conv-ai-1-installed-delivery.md`
  summary: Epic 16 native helper reports build failure without stderr or an SDK pin.
  evidence: maybe-false, unverified medium. Settle by running the helper build with a failing `dotnet` and showing whether stderr and `global.json` are ignored.

- source_spec: `_bmad-output/implementation-artifacts/spec-5-4-ext-conv-ai-1-installed-delivery.md`
  summary: Epic 16 successor dispatch drops SystemExit and maps ImportError to SCHEMA_UNAVAILABLE.
  evidence: medium. `generate_story_record.py` returns `epic16_tooling.main` directly and catches only `ImportError` around the import.

- source_spec: `_bmad-output/implementation-artifacts/spec-5-4-ext-conv-ai-1-installed-delivery.md`
  summary: Epic 16 candidate checks reject merge commits.
  evidence: maybe-false, unverified medium. Settle by reading the `rev-list --parents` two-field check against a merge candidate.

- source_spec: `_bmad-output/implementation-artifacts/spec-5-4-ext-conv-ai-1-installed-delivery.md`
  summary: Epic 16 two-replica and port-collision scenarios omit one passing encoding.
  evidence: maybe-false, unverified medium. Settle by reading the two-replicas relation and the port-collision fault names.

- source_spec: `_bmad-output/implementation-artifacts/spec-5-4-ext-conv-ai-1-installed-delivery.md`
  summary: Epic 16 reconciliation can bind checkpoint zero to the last event.
  evidence: maybe-false, unverified medium. Settle by executing `reconciliation()` with checkpoint 0.

- source_spec: `_bmad-output/implementation-artifacts/spec-5-4-ext-conv-ai-1-installed-delivery.md`
  summary: Epic 16 validation transcripts store local paths and name sources that are absent.
  evidence: maybe-false, unverified medium. Settle by listing `module/validation/epic-16-prerequisite-implementation` and the two named evidence sources.

- source_spec: `_bmad-output/implementation-artifacts/spec-5-4-ext-conv-ai-1-installed-delivery.md`
  summary: Epic 16 capture alias check can hash one inode and stat another.
  evidence: medium. `no_alias` calls `os.lstat` after the caller has already read the file.

- source_spec: `spec-epic-16-prerequisite-implementation.md`
  summary: Make the concurrent Story 5.4 installed-delivery packet test portable or select it only in its explicit external-evidence lane.
  evidence: R7B1/R7V2 confirm tests/tooling/test_ext_conv_ai_1_installed_delivery_packet.py reads /home/administrator/hexalith-conversations-evidence/ext-conv-ai-1 in default-discovered setUp; a fresh checkout without that external packet fails before assertions. The file was authored concurrently and committed in 8748a6b6e80b3ecbae2bb0174b43f40e30e6a148, independently of the Epic 16 prerequisite build; it has been preserved untouched.

- source_spec: `_bmad-output/implementation-artifacts/spec-epic-16-prerequisite-implementation.md`
  summary: Reconcile the existing default Python and CI test selection with the tracked current-change validation policy.
  evidence: R9B1: pyproject.toml defaults to tests/tooling and the npm/CI unittest list omits _bmad/scripts/tests, although docs/runbooks/current-change-validation.md says that lane runs. Those three configuration files are byte-identical to original baseline 8039d2abcf41bcd2c01fa3dbe618cbec2f4f6da3; the retained broad-lane REFRESH_UV_DRIFT baseline and this task's explicit 1,750/72 local runs remain separate.

- source_spec: `_bmad-output/implementation-artifacts/spec-epic-16-enrollment-adoption-remediation.md`
  summary: Bound and cancel the pre-existing package/Release Contracts inventory child process and terminate its process tree on cancellation.
  evidence: Both the baseline RunDotNet helper and retained Release branch use unbounded Process.WaitForExit without killing the child; a stalled dotnet pack can block cancellation. The new source/Debug path uses the producer bounded runner, but the Release limitation predates this source slice.

- source_spec: `_bmad-output/implementation-artifacts/spec-epic-16-tooling-qualification-and-binding-refresh.md`
  summary: Fail closed when a mapped AppHost test configuration leaves no gateway provenance build.
  evidence: BH-04 and EC-02: unexpected Configuration empties the loop in ConversationsAppHostRuntimeBoundaryTest.cs. The consumer is unchanged from entry ef01d578a00efd527bae9226dca302f54cd012f0 and remains frozen; resolve its non-vacuity guard in the owning scope.
- source_spec: `_bmad-output/implementation-artifacts/spec-epic-16-tooling-qualification-and-binding-refresh.md`
  summary: Provide a release-compliant CI gate for the Epic 16 pytest family and focused successor tests.
  evidence: BH-05: current tooling CI invokes an explicit unittest list and does not collect these existing/new pytest files. This predates the implementation; the package/Release environment and supported native helper strategy require explicit CI design and validation.
- source_spec: `_bmad-output/implementation-artifacts/spec-epic-16-tooling-qualification-and-binding-refresh.md`
  summary: Publish an additive successor if stronger binary and mapping provenance is required for the existing Story 6.4 v4 proof.
  evidence: BH-06: the committed observation has source/XML hashes and a mapping hash but no retained executed-binary or mapping-manifest identity. It predates this work and claims no current readiness; preserve accepted evidence rather than edit it.
- source_spec: `_bmad-output/implementation-artifacts/spec-epic-16-tooling-qualification-and-binding-refresh.md`
  summary: Qualify an installed declarative tenant subscription for the retained clean AppHost topology.
  evidence: EC-01: discovery is disabled while no tenant subscription is supplied to the sidecar by the current topology. It predates this prerequisite; readiness-only observations do not qualify tenant delivery, which remains an owner/runtime gate.

- source_spec: `_bmad-output/initiative-conversations/tickets/epic-operational-projection-correctness-and-recovery/tickets/story-persist-tenant-access-projection-state-and-prove-convergence-plan.md`
  summary: Prepare published-artifact/Platform qualification and exact adoption-failure dispositions in the separate spec-epic-16-published-artifact-platform-qualification.md prerequisite.
  evidence: The user selected option 1 on 2026-10-28 to split this prerequisite from the long runtime draft; tooling v2 source checks pass, sixteen adoption failures and qualified-entry gates remain, and runtime stays held.

- source_spec: `_bmad-output/implementation-artifacts/spec-5-4-ext-conv-ai-1-host-composition.md`
  summary: An enabled deletion-runtime host requires a platform-admitted complete source for every `conversation` command, so it may deny ordinary commands for aggregates the installed EventStore complete-source authority does not cover.
  evidence: Unverified (would be high). `AddEventStoreCompleteCommandSourceVerification(platform, ["conversation"])` makes the SDK deny any conversation-domain request that has no `CompleteSource`. EventStore attaches one only when `ICompleteCommandSourceAuthority.Requires(identity)` is true. Settle this at installation by confirming the installed authority covers every conversation aggregate (all tenants) routed to this host, or by narrowing enforcement.

- source_spec: `_bmad-output/initiative-conversations/tickets/epic-operational-projection-correctness-and-recovery/tickets/story-persist-tenant-access-projection-state-and-prove-convergence-plan.md`
  summary: Prove that a live published tenant event and the EventStore gateway's range read of the same event produce identical MessageId, event type and payload SHA-256, with payload protection both on and off.
  evidence: Unverified (would be high). Every 16.1 history double copies the delivery envelope, so equality holds by construction. If the bytes differ, every older redelivery and recovery becomes terminal Corrupt. Settle it with an AppHost-lane test that publishes through EventPublisher and reads through StreamsController.
- source_spec: `_bmad-output/initiative-conversations/tickets/epic-operational-projection-correctness-and-recovery/tickets/story-persist-tenant-access-projection-state-and-prove-convergence-plan.md`
  summary: Add an operator repair or rebuild path for tenant projection records that are terminal Corrupt or stuck on a deterministic TransitionFailed or MalformedRecord.
  evidence: The 16.1 frozen intent makes Corrupt terminal and says Conversations never clears it. Today the only signals are a Warning log and denial, with no rebuild API, runbook, metric or alert.
- source_spec: `_bmad-output/initiative-conversations/tickets/epic-operational-projection-correctness-and-recovery/tickets/story-persist-tenant-access-projection-state-and-prove-convergence-plan.md`
  summary: Resolved the two EventStore Client DevelopmentRouteCatalogBuilderTests failures that appeared during Story 16.1 verification.
  evidence: The upstream EventStore checkout fixed these Routing test failures. The final mapped Debug EventStore Client run at the synced Story 16.1 tree passed 2308/2310; the only two not-run cases were the opt-in PendingBatchRecoveryLiveTests. No open Story 16.1 work remains for the DevelopmentRouteCatalogBuilderTests.
- source_spec: `_bmad-output/initiative-conversations/tickets/epic-operational-projection-correctness-and-recovery/tickets/story-persist-tenant-access-projection-state-and-prove-convergence-plan.md`
  summary: Bound the Pending evidence list of a gapped checkpointed record, and renew the recovery lease during multi-page history replay.
  evidence: Unverified (would be medium). MergeEvidence has no cap, and the 30 s lease is never refreshed, so a replay longer than the lease restarts forever with RecoveryLeaseLost. Settle it with a measured long-stream recovery.
- source_spec: `_bmad-output/initiative-conversations/tickets/epic-operational-projection-correctness-and-recovery/tickets/story-persist-tenant-access-projection-state-and-prove-convergence-plan.md`
  summary: Populate durable tenant-access records for tenants that existed before the durable projection was enabled and receive no new event.
  evidence: Pre-existing cold-start gap: the in-memory projection was empty after every start too. Once the gateway is wired, the first new event backfills from sequence 1, but idle pre-existing tenants stay denied until a backfill runs.
- source_spec: `_bmad-output/initiative-conversations/tickets/epic-operational-projection-correctness-and-recovery/tickets/story-persist-tenant-access-projection-state-and-prove-convergence-plan.md`
  summary: Re-bind or retire the Epic 16 tooling-v3 source binding. It pins the pre-16.1 module manifest and tool manifest hashes, so test_held_selected_v3_emits_no_runtime_outputs fails.
  evidence: The test already fails at baseline 0f068ad7 because of the earlier .config/dotnet-tools.json bump. Story 16.1's manifest inputs add a second drift. The tooling final pair was waived on 2026-11-01.
- source_spec: `_bmad-output/initiative-conversations/tickets/epic-operational-projection-correctness-and-recovery/tickets/story-persist-tenant-access-projection-state-and-prove-convergence-plan.md`
  summary: Define and automate rebuilding durable tenant-access records after a state-store restore, as part of the operational envelope.
  evidence: Story 16.1 decision (3) has no time-based staleness. After a restore, an older Healthy record keeps authorizing until it is rebuilt, and today the only coverage is a handoff checkbox.
- source_spec: `_bmad-output/initiative-conversations/tickets/epic-operational-projection-correctness-and-recovery/tickets/story-persist-tenant-access-projection-state-and-prove-convergence-plan.md`
  summary: Prove the local Keycloak conversations-tenant-access client's token passes the EventStore gateway's platform-scope stream read (`X-Hexalith-Scope: platform:tenants`, exactly one `tenants:read` permission) for the retained system/tenants history, in a Keycloak-enabled AppHost lane. Review pass 9 (2026-11-02) replaced the refused `system`/`tenants` StreamRead grant with this platform scope.
  evidence: Unverified (would be medium). Only the realm JSON is parsed. The boundary lane runs with Keycloak off, and the composition test stubs both the token and gateway responses.

## Deferred from: code review of spec-16-1-persist-tenant-access-projection-state-and-prove-convergence.md (2026-11-02)

- source_spec: `_bmad-output/initiative-conversations/tickets/epic-operational-projection-correctness-and-recovery/tickets/story-persist-tenant-access-projection-state-and-prove-convergence-plan.md`
  summary: Write release notes for the Story 16.1 public denial change. Every unsafe tenant-access state (missing, gapped, corrupt, malformed, stale, unavailable) now denies as non-retryable `tenant_isolation_violation`, not retryable `tenant_projection_stale`. The published `Hexalith.Conversations.Testing` conformance fixtures (`stale-projection`, `unavailable-projection`) changed their expected codes.
  evidence: The READMEs and the integration guide were updated, but there is no `docs/release-notes-*.md` entry (precedent: `docs/release-notes-1.3.1.md`). Write the notes when the release train publishes EventStore, then Tenants, then the Conversations package bump; the version is unknown until then.
- source_spec: `_bmad-output/initiative-conversations/tickets/epic-operational-projection-correctness-and-recovery/tickets/story-persist-tenant-access-projection-state-and-prove-convergence-plan.md`
  summary: Run the Story 16.1 release train so package-mode CI can compile. Publish EventStore with the `Checkpointed` projection types, then Tenants with the EventStore bump (inside the Tenants catalog SDK allow-list) and the durable projection, then bump the Conversations package versions in `Directory.Packages.props`.
  evidence: Decision 1 of the 2026-11-02 review. EventStore `4db51a968` and Tenants `0543a34a` were pushed, and root `6fc8c7fe` moved the gitlinks, which fixes CI checkout. CI builds with package references, and the pinned versions predate the new types, so the Story 16.1 C# tests cannot compile or run in CI until these packages publish.
- source_spec: `_bmad-output/initiative-conversations/tickets/epic-operational-projection-correctness-and-recovery/tickets/story-persist-tenant-access-projection-state-and-prove-convergence-plan.md`
  summary: EventStore owner — regenerate the retained Development route catalog `deploy/dapr/eventstore-routing-catalog.json` for EventStore's nested Tenants pin once a Tenants package with the global-administrator audit route ships. This reopens the earlier "resolved" DevelopmentRouteCatalogBuilderTests entry for a new cause.
  evidence: Accepted 2026-11-03 (Jerome) as pre-existing drift outside Story 16.1. The run was at EventStore `5c59b7f55`, built in Debug against its nested Tenants `8506a69b`. Three tests fail: the two `DevelopmentRouteCatalogBuilderTests` file-tool cases and `DevelopmentRouteCatalogParityTests.CompiledOwnersGenerateStableDeclarationsMatchingRetainedCandidate`. The retained file has 29 routes (`c156ce0b…`) and the generated catalog has 30 (`2579a2d9…`). The file was last regenerated in `1d86b49eb` (2026-10-26). Tenants `c51fb03c` then added `GetGlobalAdministratorAuditQuery` and platform-admission declarations, and EventStore `e4a751e21`/`092bbf073` adopted that commit without regenerating. EventStore CI misses the drift for two reasons: its Release job builds with packaged Tenants, and its source-mode job runs only the AppHost launch-settings class. Regenerating now would turn the Release lane red until the Tenants package catches up.
- source_spec: `_bmad-output/initiative-conversations/tickets/epic-operational-projection-correctness-and-recovery/tickets/story-persist-tenant-access-projection-state-and-prove-convergence-plan.md`
  summary: EventStore owner — give the platform-scope `system`/`tenants` stream read its own permission instead of the general `tenants:read`.
  evidence: Story 16.1 decision (8), 2026-11-03, review row 136. `StreamsController.IsAuthorizedTenantsPlatformRead` admits any authenticated holder of one `eventstore:permission=tenants:read` claim and skips the tenant and RBAC validators. Tenants also uses `tenants:read` as the platform permission of its cross-tenant queries (`TenantCatalogDeclarations.cs:112`), so any holder can read the raw history of every tenant: members, configuration and removed entries. Today only the Conversations `conversations-tenant-access` realm client holds it, and the handoff restricts the grant to that identity. The route shipped in the published EventStore 4.0.0.
- source_spec: `_bmad-output/initiative-conversations/tickets/epic-operational-projection-correctness-and-recovery/tickets/story-persist-tenant-access-projection-state-and-prove-convergence-plan.md`
  summary: Support platform-scope history reads on the EventStore gateway client's workload transport.
  evidence: Review row 133, 2026-11-03. When `UseWorkloadTransport` is set, `ReadStreamAsync` delegates to `ReadWorkloadStreamAsync`. That path sends no `X-Hexalith-Scope` header and rejects the `system` page answering `platform:tenants` (`result.Tenant == request.Tenant`). The gap predates the story (EventStore story 2.14), and decision (7) leaves the workload route as later hardening. No current consumer uses the workload transport for tenant history.

## Deferred from: code review of spec-16-1-persist-tenant-access-projection-state-and-prove-convergence.md (2026-11-03)

- source_spec: `_bmad-output/initiative-conversations/tickets/epic-operational-projection-correctness-and-recovery/tickets/story-persist-tenant-access-projection-state-and-prove-convergence-plan.md`
  summary: Give quiet tenants a recovery driver when their durable tenant-access record is evicted, dropped or restored. Extends the existing rebuild-after-restore entry.
  evidence: Review pass 11, row 179 (carried decision (3), rows 18/78/156). Authorization never starts recovery, so a tenant with no new events denies until its next delivery. The pass-10 state-store contract forbids eviction, but no rebuild command or procedure exists.
- source_spec: `_bmad-output/initiative-conversations/tickets/epic-operational-projection-correctness-and-recovery/tickets/story-persist-tenant-access-projection-state-and-prove-convergence-plan.md`
  summary: EventStore owner — make `EventStoreGatewayClient.ReadStreamAsync` fail fast with a clear error when `UseWorkloadTransport` meets a platform-scope tenant, until the workload transport supports platform-scope reads. Extends the existing row-133 entry.
  evidence: Review pass 11, row 180. Today the request goes out without `X-Hexalith-Scope`, and the server answers an opaque 403. No Conversations source or configuration sets `UseWorkloadTransport`, and the refusal fails closed.

- source_spec: `_bmad-output/implementation-artifacts/spec-sync-upgrade-and-release.md`
  summary: Clarify mixed-generation query wording in the pre-existing Epic16 context note.
  evidence: The user-authored note says Rebuilding in technical decisions and Unavailable/metadata_contradictory in the public-state table; preserved during dependency maintenance.

- source_spec: `_bmad-output/implementation-artifacts/spec-sync-upgrade-and-release.md`
  summary: Clarify whether the pre-existing Epic16 context table includes Stale and Redacted states.
  evidence: The existing note says Render only while omitting supported freshness/redaction states; owning-story clarification is needed.

- source_spec: `_bmad-output/implementation-artifacts/spec-sync-upgrade-and-release.md`
  summary: Document healthy nonempty Current rendering in the pre-existing Epic16 context note.
  evidence: The existing table defines only current-empty; source/runtime behavior was not changed by this maintenance task.

- source_spec: `_bmad-output/implementation-artifacts/spec-sync-upgrade-and-release.md`
  summary: Reference complete entry qualifications from the abbreviated Epic16 context note.
  evidence: The pre-existing user edit omits explicit provider/recovery/operator/capacity/SM-2 gate details; its ACTIVE hold and bytes were preserved.

- source_spec: `_bmad-output/initiative-conversations/tickets/epic-operational-projection-correctness-and-recovery/tickets/story-make-replay-time-deterministic-and-missing-index-state-truthful-plan.md`
  summary: Adopt EventStore's tenant shared rebuild (`IAsyncDomainSharedProjectionRebuildHandler`, optionally with its completion handler) so operators can move a v1, missing or `Rebuilding` Conversation index to v2 `Ready` with a complete stream manifest and watermarks.
  evidence: The user deferred it on 2026-11-03 (16.2 decision 2). Conversations would be the protocol's first adopter, which roughly doubles the story and needs live-delivery and commit race handling. Until it lands, tenants created before 16.2 read `Rebuilding`/`Unavailable`.

- source_spec: `_bmad-output/initiative-conversations/tickets/epic-operational-projection-correctness-and-recovery/tickets/story-make-replay-time-deterministic-and-missing-index-state-truthful-plan.md`
  summary: Implement the AD-7 tenant erase lifecycle (`Ready -> Erasing -> Erased` tombstone, generation-scoped quarantine of late deliveries, index/detail/dispatch generation fencing, and an owner-authorized rebuild out of `Erased`).
  evidence: The user deferred it on 2026-11-03 (16.2 decision 3). No tenant-level projection erase trigger exists in Conversations or Platform, so those states would be unreachable in 16.2.

- source_spec: `_bmad-output/implementation-artifacts/spec-sync-upgrade-and-release.md`
  summary: Resolve Story 16.2's representable failure response when the actual generation instant precedes the replay anchor.
  evidence: Its concurrent draft matrix preserves the unclamped generation time and anchor, while ProjectionFreshnessV1.ValidateGeneratedAt rejects generation before last-applied time for every trust state. Choose a compatible failure envelope or reconcile that future story's intent without changing this maintenance release.

- source_spec: `_bmad-output/initiative-conversations/tickets/epic-operational-projection-correctness-and-recovery/tickets/story-make-replay-time-deterministic-and-missing-index-state-truthful-plan.md`
  summary: Close the Story 16.2 race where a tenant becomes healthy before its Conversations index exists because a later tenant event arrived first and gap recovery replayed `TenantCreated` from history without running `ConversationTenantIndexInitializer`.
  evidence: EventStore `CheckpointedProjectionWriter.ApplyAsync` turns an out-of-order delivery into `Pending` and `RecoverAsync` folds `TenantCreated` from gateway history, so the Tenants record turns healthy while the initializer has not run; the list then reads `Unavailable` (missing index) until the `TenantCreated` delivery, or stays `Rebuilding` if a conversation lands first. Reads remain truthful; the natural fix rides with the deferred tenant shared-rebuild adoption (16.2 decision 2), which can rebuild such an index to `Ready`.

## Deferred from: code review of spec-16-2-make-replay-time-deterministic-and-missing-index-state-truthful.md (2026-11-04)

- source_spec: `_bmad-output/initiative-conversations/tickets/epic-operational-projection-correctness-and-recovery/tickets/story-make-replay-time-deterministic-and-missing-index-state-truthful-plan.md`
  summary: Stop a redelivered `TenantCreated` from recreating a lost Conversations index as `Ready(empty)`. Today the list then reads `Current` and empty while the tenant's conversation details remain, which brings back limitation D3.
  evidence: Review pass 2, decision resolved by Jerome on 2026-11-04 (option 3), with the reason quoted from the spec bullet: "The guard belongs to the tenant shared-rebuild follow-up (decision 2). A Tenants-checkpoint guard would break the frozen 'Tenants state deciding emptiness' rule and stop a late `TenantCreated` from creating a missing index after E13 gap recovery. A Dapr marker store would narrow the hole host-wide without closing it." `ConversationTenantIndexInitializer` writes create-only with an empty ETag, and the host keeps EventStore's default `InMemoryEventStoreDomainEventMarkerStore`. A redelivery after a restart therefore runs the initializer again. The handoff owner action was corrected the same day.

## Resolved by Story 16.2 (2026-11-04)

- source_spec: `_bmad-output/initiative-conversations/tickets/epic-operational-projection-correctness-and-recovery/tickets/story-make-replay-time-deterministic-and-missing-index-state-truthful-plan.md`
  summary: Resolved the sync-upgrade entry "Resolve Story 16.2's representable failure response when the actual generation instant precedes the replay anchor."
  evidence: Story 16.2 publishes that case as `Unavailable`/`metadata_contradictory`. The generation time is kept unclamped, `LastAppliedEventTimestamp` is the fixed `NoReplayAnchor` sentinel (Unix epoch), and the lag is null, so `ProjectionFreshnessV1.ValidateGeneratedAt` holds for every trust state. The anchor survives only in the internal `ReplayAnchorAt` (`ConversationProjectionMaterializer.CreateFreshness`). `ConversationReplayDeterminismTest.GenerationEarlierThanTheAnchorShouldBeContradictoryWithoutClamping` pins the envelope.

This resolution supersedes only the named entry. The original ledger entry stays unchanged.

## Closed by Story 12.1 owner waiver (2026-11-16)

- source_spec: `_bmad-output/initiative-conversations/tickets/epic-universal-performance-restoration/tickets/story-approve-derived-key-ownership-lifecycle-and-rollback-plan.md`
  summary: Closed as waived the Story 11.3 group-1 entry "Generalize the closed Story 11.3 candidate verifier for the Story 12.1 contract and its PREDECESSOR_CANDIDATE_MISMATCH result."
  evidence: The owner decision of 2026-11-16 waives AC-12.1-01 (the candidate-verifier route) and AC-12.1-06 (the v2 final pair). Both are recorded as waived, never PASS, in the Story 12.1 spec, the sprint row comment and `candidate.waivedScenarios` of `docs/release-evidence/derived-key-lifecycle-decision-v1.json`. `verify_story_candidate.py` stays untouched as a source of the Story 11.3 record. The decision generator binds the predecessor identities that route would have checked instead: the planning candidate, the Story 6.2 record and its candidate `2971ab79efcf3ef11d4fba7b9139d7cae457a3f9` (an ancestor of the planning candidate) and the three SM-C2 baseline v1 files, each byte-identical to its planning-candidate blob. Drift is `PREDECESSOR_CANDIDATE_MISMATCH`; unresolvable history is BLOCKED.

This closure supersedes only the named entry. The original ledger entry stays unchanged.

## Deferred from: Story 12.1 owner waiver (2026-11-16)

- source_spec: `_bmad-output/initiative-conversations/tickets/epic-universal-performance-restoration/tickets/story-approve-derived-key-ownership-lifecycle-and-rollback-plan.md`
  summary: Story 12.2 must bind Story 12.1 by its done spec, its done sprint row, its commit and the approved decision pair, not by a Story 12.1 final record.
  evidence: The Story 12.2 contract's `candidateBinding` and AC-12.2-05 require the "Story 12.1 record". The owner decision of 2026-11-16 waived that record (AC-12.1-06, the v2 final pair), so it will not exist. Story 12.2 must instead bind the done 12.1 spec, its `sprint-status.yaml` row, the 12.1 commit and the approved `docs/release-evidence/derived-key-lifecycle-decision-v1.{json,md}` pair. The spec frontmatter alone is not enough: bmad-build sets it to `done` at build completion, while the sprint row stays `review` until code review closes (as with Story 16.3). A binder must require the row itself to read `done`.

## Deferred from: Story 12.1 review pass 1 (2026-11-16)

- source_spec: `_bmad-output/initiative-conversations/tickets/epic-universal-performance-restoration/tickets/story-approve-derived-key-ownership-lifecycle-and-rollback-plan.md`
  summary: Run `DerivedKeyLifecycleAdrValidationTest.EventStoreShouldRemainOnlyWriteAuthority` in CI once the `ci / conformance` job builds again.
  evidence: Review finding VG-O1, pre-existing. At baseline `8da7f2bc` the `ci / conformance` job fails at "Prepare package build imports" (run 43831430224), so the internal Conformance assembly is never built in CI and the new derived-key guard runs only locally. The test is not in the job's `-class-` exclusions and reads files only, so it runs once package-mode CI is restored under `epic-16-retro-item-50-restore-package-mode-ci`. Locally it ran from `bin/Debug/net11.0` (source mode allows only Debug, HXW006).

## Deferred from: Story 12.1 code review, group 2 (2026-11-16)

- source_spec: `_bmad-output/initiative-conversations/tickets/epic-universal-performance-restoration/tickets/story-approve-derived-key-ownership-lifecycle-and-rollback-plan.md`
  summary: Correct two prose gaps in ADR 0005 at its next digest-bound revision. The story-rollback list should name all three Story 12.1 `.gitattributes` lines, and the Verification section should list every generator blocker code.
  evidence: ADR 0005 `### Rollback` says "the two Story 12.1 lines in `.gitattributes`", but the story added one comment and two rules, so following it leaves the orphan comment "Story 12.1 hashes ADR 0005 …". `## Verification` lists four generator codes, but the generator also emits `PREDECESSOR_CANDIDATE_MISMATCH`, `ENTRY_INVENTORY_MISMATCH` and `EVIDENCE_FORMAT_DRIFT`. The ADR digest `2c946907…` is bound into the approved signable payload and pinned by `DerivedKeyLifecycleAdrValidationTest`. Editing the prose therefore changes both digests and needs a new owner approval, a regenerated pair and new C# pins. It is deferred rather than reopening the approval for two prose corrections.

## Deferred from: Story 12.2 measurement method (2026-11-16)

- source_spec: `_bmad-output/initiative-conversations/tickets/epic-universal-performance-restoration/tickets/story-freeze-the-benchmark-method-and-signal-quality-algorithm-plan.md`
  summary: The v1 baseline reconstruction test still requires the current fixture to equal `1a43bacc98fb288a81578893679b6422e1088d1398722f89669f80058688d67b`.
  evidence: `SmC2BaselineReconstructionValidationTest.BaselineShouldRecordAnAuditableReconstructionMethod` compares the working fixture with that v1 hash; commit `eea3a88146d5d910be2fa17a5f71cdf7aecef978` changed the fixture to `f02c4b5d103c591656d4d78181269ef3981e9af6f757200632d13a4038697eff`. This pre-existing stale pin is outside 12.2; neither the test nor v1 evidence is repaired.

- source_spec: `_bmad-output/initiative-conversations/tickets/epic-universal-performance-restoration/tickets/story-freeze-the-benchmark-method-and-signal-quality-algorithm-plan.md`
  summary: Story 12.4 must reconstruct the baseline and candidate as a fresh `sm-c2-envelope-v2` pair before any verdict.
  evidence: The old source `29def441408becfbbbdc5c59b9af14a7717cb21f` and EventStore `b2d3402552fbadf529c220fcc739da9d06d285fe` must build for net11.0, with SDK 11.0.100/runtime 11.0.0, Release, the shared `f02c4b5d…` fixture basis, and method repetition constants (APPEND 400, CREATE 1200, LIST/OPEN 200 per side over four B,C sessions). The contracted `--baseline` v1 input is immutable provenance only. Record the host/kernel/CPU/logical processors and controlled process/environment state before observation; prove approval precedes the first observation. The baseline Markdown/JSON fixture-hash disagreement remains open.

- source_spec: `_bmad-output/initiative-conversations/tickets/epic-universal-performance-restoration/tickets/story-freeze-the-benchmark-method-and-signal-quality-algorithm-plan.md`
  summary: AC-12.2-05 is owner-waived, never PASS; no Story 12.2 final-record pair is generated.
  evidence: Owner decision 2026-11-16 in the frozen spec. Story 12.3 must bind Story 12.2 through its done spec, done sprint row, commit and approved method JSON/Markdown pair.

- source_spec: `_bmad-output/initiative-conversations/tickets/epic-universal-performance-restoration/tickets/story-freeze-the-benchmark-method-and-signal-quality-algorithm-plan.md`
  summary: Story 12.4 should bind and compare the runner version and each session's process lifecycle before observation (medium, unverified).
  evidence: Review finding BH-10. The approved method fixes runtime, SDK, configuration, host, concurrency, runner flags and fixture basis but does not separately enumerate the runner binary/version or session process lifecycle. No paired observation exists yet. Record the actual runner identity and exact B/C invocation process lifecycle and prove both sides use the same choices; an actual mismatch would settle the comparability concern. This does not alter the approved 12.2 payload or claim a measured defect.

## Deferred from: code review of spec-12-2-freeze-the-benchmark-method-and-signal-quality-algorithm.md (2026-11-16)

- source_spec: `_bmad-output/initiative-conversations/tickets/epic-universal-performance-restoration/tickets/story-freeze-the-benchmark-method-and-signal-quality-algorithm-plan.md`
  summary: The shared `f02c4b5d…` fixture basis may not mean the same thing on the baseline source (medium, unverified).
  evidence: Commit `eea3a88146d5d910be2fa17a5f71cdf7aecef978` seeds a version 2 tenant index with `SchemaVersion`, `Lifecycle` and a 100-entry `Watermarks` map. `git grep Watermarks 29def441 -- src` finds nothing, so the baseline HP-LIST path would deserialize data its own code never writes. Before observation, Story 12.4 must compile the basis fixture against `29def441`, confirm that the baseline HP-LIST and HP-OPEN paths read the same documents, and either measure the extra watermark deserialization or show it immaterial.

- source_spec: `_bmad-output/initiative-conversations/tickets/epic-universal-performance-restoration/tickets/story-freeze-the-benchmark-method-and-signal-quality-algorithm-plan.md`
  summary: The approved environment rules are literal where Story 12.4 must interpret them (medium, unverified).
  evidence: `DOTNET_ROOT` is set on this host and matches the banned `DOTNET_` override prefix. The process name `dotnet` also covers the runner and build servers, and no process is named `Aspire`. Story 12.4 should run a paired session with `DOTNET_ROOT` unset and build servers shut down, recording the exact process set. If the runner cannot start that way, the owner must interpret the rule before observation.

- source_spec: `_bmad-output/initiative-conversations/tickets/epic-universal-performance-restoration/tickets/story-freeze-the-benchmark-method-and-signal-quality-algorithm-plan.md`
  summary: Story 12.4 must bind the hot-path inventory `sm-c2-hot-path-inventory-v1` explicitly; the approved 12.2 method does not name it.
  evidence: The epic's Story 12.2 schema requires `inventoryVersion` and also names `SC-12.2` and project/result hashes, but the approved payload `7d6b2d7a…` contains none of them. It binds the hot-path inventory only through the immutable v1 baseline digest and the ordinal rows. Its `candidate.inventory` is the separate entry inventory `V9-12.2-ENTRY-v1`, so the pass-1 BH-01 rationale misidentified the inventory. Owner decision 2026-11-16: keep the approved payload rather than reopen its approval.

- source_spec: `_bmad-output/initiative-conversations/tickets/epic-universal-performance-restoration/tickets/story-freeze-the-benchmark-method-and-signal-quality-algorithm-plan.md`
  summary: The baseline build/runner overlay is verified to differ (upgrades the BH-10 runner entry above from unverified). Story 12.4 must declare and bind one identical overlay before observation.
  evidence: The baseline source `29def441` pins SDK 10.0.302 with no `test.runner`, while HEAD pins SDK 11.0.100 and `"test": {"runner": "Microsoft.Testing.Platform"}`. `Directory.Build.props`, `Directory.Packages.props` and the IntegrationTests project also differ. The approved `comparability.fixtureOverlayDifference` ("Only repetition constants differ between the two sides") under-declares this, because the per-side repetition counts are identical. Story 12.4 must record the exact baseline retarget overlay, the runner binary/version and the session process lifecycle, and prove both sides use them, before observing. Owner decision 2026-11-16: the existing ruling already applies the runtime change identically to both sides, so the approved payload stays unchanged.

## Deferred from: Story 12.2 build verification review (2026-11-16)

- source_spec: `_bmad-output/initiative-conversations/tickets/epic-universal-performance-restoration/tickets/story-freeze-the-benchmark-method-and-signal-quality-algorithm-plan.md`
  summary: Validate restricted detail response purpose and bounded shape when talking to older owners.
  evidence: BH-01; separate commit `f1a2b3da468760d4188f604045deb098af8ead52`, outside this story's patches. `ConversationClient.GetConversationAsync` sends restriction flags but accepts a generic deserialized detail response, so an older owner can ignore the flags and return rich detail successfully. Test older-owner responses and enforce the requesting consumer's bounded response contract.

- source_spec: `_bmad-output/initiative-conversations/tickets/epic-universal-performance-restoration/tickets/story-freeze-the-benchmark-method-and-signal-quality-algorithm-plan.md`
  summary: Reject malformed or repeated bounded-detail selectors before they fall through to rich detail.
  evidence: BH-02/EC-03; separate commit `f1a2b3da468760d4188f604045deb098af8ead52`. `ConversationReadApi` treats anything except one exact `true` value as false. Duplicate values or `True` silently select ordinary rich hydration. Settle the parser's valid/invalid vocabulary and prove malformed selectors cannot expand the response.

- source_spec: `_bmad-output/initiative-conversations/tickets/epic-universal-performance-restoration/tickets/story-freeze-the-benchmark-method-and-signal-quality-algorithm-plan.md`
  summary: Resolve the new advisory-detail adapter's dependency on native detail availability.
  evidence: BH-03; separate commit `f1a2b3da468760d4188f604045deb098af8ead52`. `ConversationQueryHandler.GetAsync` performs the native read and missing/rebuilding gates before its advisory branch, even though `ReadAuthorizedAsync` uses an isolated metadata source. Verify the intended availability boundary with healthy advisory metadata and unavailable native detail before adjusting dispatch order.

- source_spec: `_bmad-output/initiative-conversations/tickets/epic-universal-performance-restoration/tickets/story-freeze-the-benchmark-method-and-signal-quality-algorithm-plan.md`
  summary: Preserve advisory freshness instead of attaching unrelated native-detail freshness.
  evidence: BH-04/EC-02; separate commit `f1a2b3da468760d4188f604045deb098af8ead52`. `GetConversationAdvisoryMetadataDomainQueryHandler.ReadAuthorizedAsync` accepts Stale metadata and omits its freshness from the result; the detail mapper constructs advisory details with the independently read native `source.Freshness`. Cover Stale advisory plus Current native data and preserve or validate the advisory generation/trust posture.

- source_spec: `_bmad-output/initiative-conversations/tickets/epic-universal-performance-restoration/tickets/story-freeze-the-benchmark-method-and-signal-quality-algorithm-plan.md`
  summary: Confirm supported legacy authority-free HTTP detail dispatch (medium, unverified).
  evidence: BH-05; separate commit `f1a2b3da468760d4188f604045deb098af8ead52`. The SDK dispatcher allows envelopes without caller authority, but the new detail adapter rejects them whenever HTTP context exists and no `VerifiedQueryCaller` is installed. The bounded-read owner must identify supported legacy callers and execute the real authenticated HTTP dispatch path to establish whether compatibility is required.

- source_spec: `_bmad-output/initiative-conversations/tickets/epic-universal-performance-restoration/tickets/story-freeze-the-benchmark-method-and-signal-quality-algorithm-plan.md`
  summary: Confirm ordinary tenant Read behavior for global administrators (medium, unverified).
  evidence: BH-06; separate commit `f1a2b3da468760d4188f604045deb098af8ead52`. The new detail adapter rejects `IsGlobalAdmin` before normal tenant authorization outside the direct-call bypass. The owner's caller policy and a bound administrator request with ordinary tenant Read permission must determine whether this denies a supported read.

- source_spec: `_bmad-output/initiative-conversations/tickets/epic-universal-performance-restoration/tickets/story-freeze-the-benchmark-method-and-signal-quality-algorithm-plan.md`
  summary: Add runtime coverage for the separately committed bounded-read behavior and admission boundaries.
  evidence: BH-07/VG-01–04; separate commit `f1a2b3da468760d4188f604045deb098af8ead52` adds only catalog shape assertions. `ConversationQueryHandlerTest` and `ConversationDomainQueryDispatchTest` must select native mode with a rich projection and prove purpose plus omitted fields; advisory detail consumers must accept complete metadata and reject incomplete/denied data; real-HTTP SDK dispatch must cover valid Projects authority and missing `projects.read`; `ConversationReadApiTest` must cover conflicting/repeated identity headers, conflicting aliases and matching aliases before any projection access. Existing default-mode and context-free fixtures bypass these branches.

- source_spec: `_bmad-output/initiative-conversations/tickets/epic-universal-performance-restoration/tickets/story-freeze-the-benchmark-method-and-signal-quality-algorithm-plan.md`
  summary: Check the approved pooled bootstrap's independence assumptions before Story 12.4 observations (medium, unverified).
  evidence: BH-11. The method intentionally pools samples and independently resamples individual observations. Synthetic session clustering/ties can produce a zero point-percentile interval, but that does not by itself prove a defect in future paired evidence. Use a representative session/process experiment to assess serial or session dependence before observation; if a changed signal method is needed, obtain a new owner-approved payload rather than changing the frozen 12.2 algorithm.

## Closed by Story 12.2 review pass 3 (2026-11-16)

- source_spec: `_bmad-output/initiative-conversations/tickets/epic-universal-performance-restoration/tickets/story-freeze-the-benchmark-method-and-signal-quality-algorithm-plan.md`
  summary: Superseded the Story 12.1 review pass 1 entry "Run `DerivedKeyLifecycleAdrValidationTest.EventStoreShouldRemainOnlyWriteAuthority` in CI once the `ci / conformance` job builds again."
  evidence: Owner decision 2026-11-16 (Story 12.2 review pass 3): the class stays excluded from CI as BMAD evidence work, as decided in review pass 2. Its runtime key-format guard now runs in the CI unit lane as `tests/Hexalith.Conversations.Server.Tests/Projections/ConversationProjectionReadModelKeysTest.cs`, which pins all seven derived-key families to literal keys and checks tenant isolation without reading ADR or decision files. The ADR and decision digest pins and the undeclared-builder reflection check stay in the BMAD-only conformance lane.

This closure supersedes only the named entry. The original ledger entry stays unchanged.

## Deferred from code review of spec-9-3-prove-the-packaged-conversation-client-against-its-supported-host.md (2026-11-22)

- **Story 9.4 — preserve typed mutation errors in the installed client.** Story 9.3 review observed HTTP 400 `idempotency_key_missing` decode to `command_validation_failed` and HTTP 409 `idempotency_outcome_unknown` decode to `idempotency_conflict`. Assert the wire status, code, correlation and safe action on the object returned to the adopter. See the Story 9.3 review findings and `src/Hexalith.Conversations.Client/ConversationClient.cs:239`.

## Resolved by bounded conversation detail fixes (2026-11-22)

These resolutions cover five findings from the Story 12.2 build verification review.

- source_spec: `spec-five-deferred-bounded-detail-fixes.md`
  summary: BH-01. The client validates the bounded detail response against the requested purpose, resource, HTTP status, freshness and permitted fields.
  evidence: `ConversationClientTest` covers accepted native and advisory details, unexpected owner responses, and typed hidden, rebuilding and unavailable results with client-owned guidance.

- source_spec: `spec-five-deferred-bounded-detail-fixes.md`
  summary: BH-02/EC-03. Both HTTP detail entry points validate the selector combination before dispatch. The SDK receiver rejects duplicate JSON properties.
  evidence: `ConversationReadApiTest` verifies invalid and repeated selector responses with zero reads. `ConversationDomainQueryDispatchTest` verifies duplicate selector denial over the authenticated SDK receiver.

- source_spec: `spec-five-deferred-bounded-detail-fixes.md`
  summary: BH-03. Advisory detail reads isolated committed metadata between two tenant Read decisions.
  evidence: `ConversationQueryHandlerTest` and `ConversationDomainQueryDispatchTest` return classified advisory detail when the native detail is unavailable and verify zero native reads. Direct handler controls withhold incomplete metadata and results after permission changes.

- source_spec: `spec-five-deferred-bounded-detail-fixes.md`
  summary: BH-04/EC-02. Advisory detail reports freshness from the accepted advisory row and checks its generation against any present completed proof.
  evidence: The direct and authenticated SDK tests return the advisory cursor, time, state and reason. A mismatched completed proof makes bounded detail unavailable.

- source_spec: `spec-five-deferred-bounded-detail-fixes.md`
  summary: BH-07/VG-01–04. Runtime tests cover bounded response fields and caller admission.
  evidence: Native and advisory assertions cover purpose, project, label, and omitted rich fields. The authenticated SDK receiver verifies Projects scope, and the HTTP tests verify matching and conflicting claim aliases and repeated or conflicting scope headers.

## Resolved by conversation mutation safeguards (2026-11-22)

- source_spec: `spec-five-deferred-conversation-mutation-safeguards.md`
  summary: BH-R2-04. Bind a new restricted Agent post to its canonical scoped event identity and check that identity against the verified source prefix.
  evidence: Admission tests cover the canonical event, unused unrelated identities, an identity already recorded on the source, and exact historical retries. The client fixture pins the existing command and event wire identities.

- source_spec: `spec-five-deferred-conversation-mutation-safeguards.md`
  summary: BH-R2-05. Attribute a human editor through an authenticated edit.
  evidence: Admission refuses claimed human attribution on a new Agent post. Replay preserves historical posting intent for retries and verifies that a human edit establishes current attribution even when the text matches.

- source_spec: `spec-five-deferred-conversation-mutation-safeguards.md`
  summary: BH-R2-08. Cite the latest visible message edit at its source sequence while retaining append order.
  evidence: The materializer tests cover repeated edits, equal append timestamps, and withholding an edit under redaction.

- source_spec: `spec-five-deferred-conversation-mutation-safeguards.md`
  summary: BH-R2-09. Validate acknowledged deletion checkpoint targets in the client.
  evidence: Client tests cover matching, missing, and differing targets and a later conflicting attempt recorded as a durable quarantine.

- source_spec: `spec-five-deferred-conversation-mutation-safeguards.md`
  summary: VG-R2-02. Exercise participant POST registration and route scope validation.
  evidence: The grouped route forwards matching scope and refuses mismatched scope. The authenticated runtime route verifies that a mismatched request stops before membership authority.

## Deferred from conversation mutation safeguards review (2026-11-22)

- source_spec: `spec-five-deferred-conversation-mutation-safeguards.md`
  summary: Review source event identity allocation and uniqueness for the remaining restricted mutations.
  evidence: Agent removal has a separate wrapper and event allocation path. Its admission and retry semantics need dedicated coverage.

## Resolved by projection freshness and recovery follow-up (2026-11-23)

These five dispositions concern the Epic 16 entries from `spec-sync-upgrade-and-release.md`. Implementation and verification are recorded in [the follow-up spec](../implementation-artifacts/spec-five-deferred-projection-freshness.md).

- Mixed generations. The context distinguishes an unproven conversation on a partially readable page from contradictory tenant index metadata. The query handler tests cover the list and detail responses.
- Stale and redacted responses. The context now describes freshness across accessible matches and redaction on individual previews and citations. The public states can vary independently.
- Healthy nonempty lists. The context describes current summaries, pagination and the meaning of an empty filtered result. The tenant index read matrix exercises ready-empty and ready-nonempty indexes.
- Entry qualifications. The context links the nine formal requirements and the owner decisions used for each of the three native verification runs.
- Pre-anchor failure response. The November 4 closure missed observations before 1970. A regression reproduced the exception at the earliest valid v1 instant and one tick before the Unix epoch. The materializer now returns the actual observation time, a representable missing-anchor marker and null lag. The prior Unix epoch encoding still applies from the epoch onward.

## Resolved by pilot API and client error fixes (2026-11-23)

These five dispositions address the packaged-client review and its typed-error follow-up for Story 9.4. Verification is recorded in [the follow-up spec](../implementation-artifacts/spec-five-deferred-pilot-error-outcomes.md).

- The client preserves the HTTP 400 `idempotency_key_missing` and HTTP 409 `idempotency_outcome_unknown` envelopes. Non-seekable response tests and an isolated package consumer verify the wire status, correlation, code, retryability, and action.
- Pilot validation returns a safe correlation from command metadata, a single request header, or the request trace. Server tests exercise malformed JSON and unsafe values and verify the original gateway submission correlation.
- An expired receipt returns HTTP 409 with `idempotency_outcome_unknown`, false retryability, and guidance to reconcile the original mutation. The wire test covers the absence of a retry action, and the integration guide describes the two uncertainty outcomes.
- A pre-admission size refusal returns HTTP 413 with a nonretryable validation error. Tests cover the server response, a plain or unreadable response body in the client, and a separate failure after submission that still reports uncertainty.
- The pilot returns HTTP 503 for malformed owner list data. Tests cover missing or null rows, missing pagination, null entries, and inconsistent counts, with a valid empty page and an invalid caller page as controls.

## Addressed by packaged-client qualification follow-up (2026-11-23)

These five dispositions address the Story 9.3 qualification review. The [follow-up spec](../implementation-artifacts/spec-five-deferred-packaged-client-qualification.md) records the local checks and the live host limitation.

- The full runner requires an AppHost and fault API and reports success after the outage fixture verifies its observation. The guides distinguish full, partial, and build-only modes.
- The outage relay ties the interrupted EventStore status GET to the message ID from the accepted gateway receipt. A loopback HTTP test exercises the matching and nonmatching requests.
- The installed consumer checks exact HTTP 201 and 202, command type, key, and identity for fresh create and append and their replays. A separate conversation carries the interrupted append and its retry.
- Each denied append uses a fresh message ID. The installed consumer checks durable absence, and server tests verify that missing-key and foreign-tenant requests never reach the gateway.
- Four server cases confirm that a completed status with a different message ID, tenant, domain, or aggregate leaves the command outcome unknown and recoverable with the same key.

## Addressed by pilot admission and replay qualification (2026-11-23)

These five dispositions follow the Story 9.3 review. Local verification and the live qualification limit are recorded in the [follow-up spec](../implementation-artifacts/spec-five-deferred-pilot-admission-qualification.md).

- The pilot returns the same HTTP 403 tenant denial for the gateway's verified pre-processing authority deferral and ordinary tenant denial. Unclassified failures and post-receipt failures preserve the unknown-outcome response.
- The authenticated domain `/process` test observes HTTP 503, an empty body and exactly `before-processing-v1` on the private admission header after evaluating the tenant gate.
- The source qualification host sets the EventStore command-status TTL to 25 hours for the 24-hour mutation receipt window. The full runner checks the running gateway's setting, and the handoff specifies the status-store requirement.
- The qualification AppHost selects the declaration from the verified Conversations source mapping, checks the reviewed EventStore source and requires the composed pilot API.
- The full runner checks the exact reader Party binding in the running domain and ties reads to its sidecar. The installed client verifies the healthy durable tenant-reader membership immediately before submitting the denied create.

## Resolved by admission and read consistency follow-up (2026-11-23)

The [follow-up spec](../implementation-artifacts/spec-five-deferred-admission-and-read-consistency.md) records the implementation and checks for these five dispositions.

- Story 12.2 BH-05. The supported pilot submits detail through the Platform-configured EventStore gateway, which binds the authenticated caller. The SDK HTTP test confirms that a workload-authenticated request without that binding is denied before tenant access or projection reads.
- Story 12.2 BH-06. Ordinary detail uses the current tenant Read decision for a bound global administrator. The SDK HTTP tests cover authorized and denied tenant reads and verify that bounded and delegated requests still enforce their caller restrictions.
- Story 6.2 summary equality. Detail and page validation compare summary values directly. Tests exercise distinct equivalent Party lists and provider extension objects, reordered Parties, and altered extension keys and values.
- Restricted mutation review. New Agent removals require the scoped event ID emitted by the client and an unused identity in the verified source prefix. Tests pin the client wire IDs and cover a fresh removal, unused unrelated and already retained IDs, and a historically accepted no-op retry.
- Story 11.3 VG-F01. A successful resolution metadata query uses the production native adapter for authorization and for the final read checks. The test advances the tenant proof between reads and verifies the full current permission proof, exact resource proof, and absence of writes.

## Resolved by validation reliability follow-up (2026-11-23)

The [follow-up spec](../implementation-artifacts/spec-five-deferred-validation-reliability.md) records these five dispositions.

- Epic 16 receipt failures. A failed or blocked publication clears measured counts, bindings and runtime qualification. Candidate identity and the assertion ledger remain available for diagnosis.
- Epic 16 native counters. A passing TRX explicitly reports total, executed, passed, failed and not-executed counts. Informational warnings remain valid when the run completed and the counters agree.
- Epic 16 reconciliation. The schedule verifies its checkpoint has both a preceding position and a recovery position before indexing. The checks cover the existing rejection of zero and the first out-of-range recovery index.
- Epic 16 tooling-v3. The current-change runbook retires the published source binding from routine validation. The disposable held-runtime fixture verifies that the CLI writes neither a receipt nor a final pair. Historical reproduction continues to enforce the original pins.
- Contracts package inventory. Both Release subprocesses use a three-minute deadline, propagate caller cancellation and stop the active process tree. A local cancellation probe observed the spawned shell and its child stop.

## Addressed by Epic 16 verifier follow-up (2026-11-23)

The [follow-up spec](../implementation-artifacts/spec-five-deferred-epic16-verifier-fixes.md) records the disposition of these five findings from the Story 5.4 installed-delivery review.

- The final pair derives runtime qualification from the five matching scenario results. The implementation hold and authority flags retain their independent meaning.
- The retained TRX, capture manifests and binaries use the same contained descriptor for byte reads and link-count checks. Rechecks at publication also use that reader.
- Placement and scheduler collisions both require matching fault targets, restoration bytes, diagnostics and effective port numbers. The two-replica case still requires the newer denial to win over stale access.
- The replay checks confirm that null or empty attribute maps preserve existing attributes and that removing an absent member leaves membership intact. Nonempty replacement and actual member removal are covered as controls.
- Malformed and repeated Epic 16 CLI arguments return `ARGUMENT_INVALID` with a structured diagnostic. Interactive help and the separate missing-dependency result keep their existing behavior.

## Addressed by deferred verification follow-ups (2026-11-23)

The [follow-up spec](../implementation-artifacts/spec-five-deferred-verification-followups.md) records the disposition of these five validation findings.

- Epic 16 prerequisite results. The dependent scenario recomputes every prerequisite and rejects native bytes that differ from the successful prerequisite result. The tooling-fixture regression exercises all five dependency edges.
- Epic 16 capture inventory. A test now replaces the retained test DLL after scenario admission. The existing inventory guard detects the change and also rejects hardlink and symlink substitutions.
- Epic 16 native helper diagnostics. Build failures identify the selected SDK and retain separate bounded stdout and stderr tails on both nonzero exit and timeout. The regression checks the exact repository SDK policy carried to the helper workspace.
- Epic 16 generator dispatch. A missing successor module produces a structured blocker even for a scope-only invocation. Dispatch preserves interactive help and distinguishes missing declared dependencies from undeclared internal import errors.
- Python validation selection. The current-change runbook describes the default pytest path, npm test selection, the product checks in shared CI, and the explicit local BMad tests.

## Addressed by validation entry-point follow-up (2026-11-23)

The [follow-up spec](../implementation-artifacts/spec-five-deferred-validation-entry-points.md) records verification for these five findings.

- Story 5.4 packet test portability. The external-packet test was retired in `ebf0f5f0ac9e1a61b7fed199ab66065c3596c17a`. The local `npm test` command now selects the two maintained package-mode unittest suites. The runbook documents where the delivery evidence was held.
- Epic 16 candidate history. A disposable repository accepts a single-parent candidate and rejects a two-parent merge with identical source bytes as `CANDIDATE_MERGE`. This confirms the linear-history requirement.
- Epic 16 source stamp. Both native inspectors accept the SDK informational source stamp when optional `SourceRevisionId` metadata is absent or agrees. A conflicting metadata value is rejected. The regression compiles each case.
- Epic 16 transcripts. All 42 distinct repository-relative transcript links in the prerequisite spec resolve. The runbook documents how to use the source inventories, command log and tool-package digests. The original review did not name its two suspected missing inputs, so their availability remains unverified.
- AppHost gateway provenance. The prebuild and provenance probe share a check for the producer-selected configuration and mapping. The test matrix covers both producer modes, reversed configurations, and missing configuration or mapping.

## Deferred-work completion batch (2026-11-24)

- **Done. July 30 Story 6.2 pass 8, uncommitted gitlink drift.** Live story record generation blocks an unrelated inspected dependency checkout whose revision differs from its candidate pin, and blocks a failed dependency inspection. The CLI regression exercises a matching pin, a behind checkout, and a corrupted submodule index. See [the implementation spec](../implementation-artifacts/spec-deferred-live-record-submodule-drift.md).

- source_spec: `spec-deferred-live-record-submodule-drift.md`
  summary: Bind live v1 measurements to dependency revisions at execution time.
  evidence: A checkout can move after promotion inspection, and aligning a checkout can leave older build outputs in place. The current v1 receipts bind only the parent source stamp. This follow-up requires a compatible measurement protocol and a regression that changes a dependency during inspection.

- **Done. September 25 Story 7.2, duplicate root-submodule declarations.** Restored the regression removed in `ebf0f5f0`. The default tooling suite exercises the checker CLI with duplicate sections and repeated path settings in the Git index.

- **Done. September 25 Story 7.2, staged declaration and gitlink consistency.** Restored the index-only regression removed in `ebf0f5f0`. The CLI test verifies that unstaged mismatches leave a valid index passing and unstaged corrections cannot conceal an invalid index.

- **Done. September 25 Story 7.2, gitlink target availability.** The current-change runbook assigns remote reachability verification to dependency publication and leaves the root checker usable with only the staged index. It identifies the exact target commit and the declared remote as the proof boundary.

- **Done. September 25 Story 7.2, BMad completion checks.** The local Build customization and its runbook require a complete product build and test run before marking a product story done. Focused checks still support implementation and review.

- **Done. July 31 Story 6.2 pass 9, dispatcher empty-rebuild coverage.** Both mapped rebuild receivers reject an empty non-erased history with HTTP 400. The erased-source control reaches the Conversations handler, and the test reads persisted metadata back after the refusals. See [the implementation spec](../implementation-artifacts/spec-deferred-rebuild-empty-history.md).

- **Done. October 8 Story 9.2, reused TRX definition IDs.** An executed case must match both the method and display name on its referenced definition. The regression reassigns the ID between two theory cases of one method and verifies that the verifier refuses the result.

- **Done. September 25 Story 7.2, automated BMad validation guard.** The local tooling suite renders both installed Build workflows and checks that their activation includes the current-change runbook, full product completion requirement, and scoped historical evidence instruction.

- **Done. October 23 validation review, external minimal-module compatibility locks.** Qualified the external lock graph for the Builds v6.7.0 catalog's EventStore 5.5.1 packages. Independent empty-cache locked restore preserved all four hashes, the isolated Release projects built, and all seven compatibility assertions passed.

- **Done. October 8 package publication, NuGet symbol retrieval.** The operator probe checks each expected archive's identity, requests its exact portable PDB through NuGet.org, and requires the full response to match the archive bytes. Official v1.0.0 and v2.0.0 releases passed for all four and five packages respectively.

### Skipped or previously resolved during this batch

- The original Story 7.1 JUnit inference, authority bundle copying and result-semantics entries describe the frozen checkpoint. Story 7.2 added its own candidate-bound measurements. Changing the older receipt contract requires a successor. Duplicate generator declarations already fail with `INVALID_SCOPE`.
- The original planning, promotion and final-record CI gates and the retired `bmad-dev-story`, `bmad-quick-dev` and `bmad-dev-auto` routes were superseded by current-change validation. CI installation is owned by Hexalith.CiCd.
- FrontComposer's nested worktrees are uninitialized. Removing the local nested Git administration directories risks deleting saved Git objects. The promotion checker already covers unstaged nested revision changes, uninspectable unrelated checkouts and exact path casing. Offline remote containment intentionally describes the cached refs.
- Earlier Story 6.8 findings on shared HEAD observations, transient File List annotations, read-only verification, promotion attribution, scalar parsing and CLI arguments have additive resolutions recorded above. The old Story 6.8 conformance class was removed and its self-applied record was withdrawn. Historical finality cannot be checked against today's HEAD because later publications and dependency changes are part of the retained history.
- The tenant index uses the single-key layout approved in ADR 0005. A partitioned index requires a storage migration decision. EventStore owns the upstream TTL test fake, dispatcher reason codes, bulk read behavior and retry coordinator. Tenants and Builds own their release and runtime entries.
- The SDK reconcile route, AppHost endpoint readiness, durable tenant access, stable replay times and exact summary equality already have current coverage. The retired AppHost seed path no longer exists. Accepted authority and publication evidence retain their existing source-specific checks.
- Story 7.2's receipt completeness and assembly-specific skip identities need a successor receipt contract. Story 7.3 and the former authority CI and pre-commit checks have accepted resolutions or were retired. The existing product API surface guard compiles and checks the exported assembly.
- Story 9.2's assembly-source signature and authenticated execution provenance need candidate-bound execution evidence. Its alternate Debug reference topology requires a separately approved structural baseline. The releases and runtime tests that require Keycloak credentials, enrolled tenants or an independently run provider topology remain externally dependent.

## Deferred-work batch continuation (2026-11-24)

- **Done. July 31 Story 6.2 pass 11, live-lane port contention.** The test guide gives the local AppHost sequencing precondition and distinguishes the fixture's isolated listener ports from the shared Dapr and Redis infrastructure.

- **Done. October 19 Story 11.2, fixture restore isolation.** The compatibility suite checks the root solution and the evaluated local project-reference graph for accidental inclusion of either the measured fixture or its separate compatibility overlay.

- **Done. October 19 Story 11.2, fixture inventory ordering.** The file-layout disclosure identifies the exact listed-order digest procedure. Both orderings were recomputed against the 13 tracked source paths.

- **Done. October 20 Story 11.2, historical package refresh profile.** The current-change runbook names the October 8 publication, source, and Builds commits and explains the read-only replay. The checker returned `PASS` with five assertions in a disposable checkout of those pins.

- **Done. October 10 Story 9.2, v7 Quality approval diagnostic.** The v4 verifier reports `TIER_APPROVAL_MISSING` when the exact v7 approval is absent. Regression cases distinguish this from a missing proposal and approval digest drift.

- **Done. October 23 record measurement review R4, historical skip policy.** Historical v1 verification binds recorded skip names and reasons to the frontmatter in the candidate Git tree. Tests change each field in both the working frontmatter and record and confirm rejection.

- **Done. August 1 Story 6.2 pass 12, historical candidate finality.** Historical verification checks the source range through the committed publication. Regressions distinguish a source change before publication from later history.

- **Done. October 8 Story 9.2 Blind 6, deletion receipt verifier composition.** The host tests resolve the configured verifier as a scoped service when enabled and the unavailable verifier when disabled. The dedicated admission tests exercise independent receipt lookup and rejection.

- **Done. November 2 Story 16.1, tenant-access denial release notes.** The notes document the change in v1.5.0, verified by comparing the two conformance fixture expectations in the v1.4.0 and v1.5.0 Git tags.

- **Done. November 22 restricted mutation review, remaining source event identities.** Membership, approvals and delivery use submitted identities. Human edits, deletions and delivery quarantine derive their identities in the aggregate. Admission checks the prospective emitted identity against the verified source prefix and verifies canonical allocation for events that consume a submitted identity. Tests cover fresh events, conflicts and an unchanged membership retry.

### Skipped in this continuation

- Story 6.8 mtime sensitivity and the live dependency-revision binding need a candidate-bound execution receipt. The current v1 contract intentionally compares timestamps at nanosecond precision.
- Story 7.2, Story 7.3, and V13–V29 authority and CI findings retain their recorded historical dispositions. Changes to current shared CI policy belong to Hexalith.CiCd.
- The Story 9.1 protected-snapshot write is already isolated to a temporary file. The Story 9.2 pre-split TRX is tracked and matches the retained capture by SHA-256. The full Story 9.1 archive still requires the acceptance-time Release output directory and its exact assembly.
- The Story 9.2 deletion pump and publication worker already have opt-in host composition coverage. Independent deployed receiver, workload identity, and tenant delivery qualification still require the enrolled runtime.
- Story 11.2 path-dependent build hashes and project-build duplication concern the frozen source fixture. Closing them requires a separately versioned fixture and measurement.
- The Epic 16 prerequisite test fixture already substitutes its own source pins. A terminal tenant projection repair, durable backfill, and tenant index recovery still require the corresponding EventStore and Platform operations.
- Story 12.4 measurements and bootstrap qualification depend on the earlier benchmark story and the full observation inputs. The older Story 12.2 reconstruction test was retired.

## Deferred-work validation follow-up (2026-11-24)

- **Done. October 7 Story 9.1 B7, retained Story 8.2 tests.** The Python tests take frozen inputs from the accepted Story 8.2 candidate, including the C# guard retired from current `main`. They exercise the current verifier and preserve the real candidate scope and gitlink checks. The CLI regression replaces only the existing record region and proves that changed receipts and bindings still fail verification. All 93 Story 8.2 cases passed.

- **Done. October 19 Story 11.2 proof tooling, measured SDK version.** The Release build receipt records the SDK evaluated by MSBuild and proof verification derives the SDK from the receipt. The accepted v1 receipt retains its native SDK diagnostic. The earlier assembly-copy, output containment and blank project-reference fixes cover the other parts of that review entry. The tooling tests use the measured fixture from the accepted commit.

### Skipped in this follow-up

- The original planning, promotion and completion workflow findings concern retired routes and frozen authority. Current product coverage runs through the shared Builds pipeline. The committed gitlink drift, AppHost startup readiness, reconcile HTTP boundary and record-generator parsing findings already have fixes or tests.
- The Story 9.1 frozen conformance baseline was superseded, and Story 9.2 command suppression and CI environment declarations already have regressions. Package release version selection belongs to the shared release owner. The current compatibility suite covers the registered command, replay and rehydration. The pinned module tool accepts `APP_API_TOKEN`.
- EventStore and Builds own their routed runtime and tooling findings. Their current pins already cover EventStore workload history transport and the audit catalog route, and Builds covers Windows/macOS observation uncertainty and claim receipt size. Separate Tenants and Agents release entries remain with those repository owners.

### Remaining Conversations follow-ups confirmed in this pass

The 20 groups below combine duplicate reports and related validation steps. They remain open for the prerequisite stated in each row. Historical superseded entries and findings routed to dependency repositories are outside this count.

| Follow-up | Prerequisite |
| --- | --- |
| Partition the tenant index | Storage layout and migration decision under ADR 0005 |
| Bind execution to the candidate, binaries and dependency revisions | A versioned execution receipt compatible with the retained evidence |
| Prove full-suite receipt completeness | An authoritative per-project inventory and skip contract |
| Qualify the alternate Debug reference topology | An approved structural baseline for that topology |
| Reproduce the complete Story 9.1 archive | The acceptance-time Release outputs and matching binary |
| Qualify AppHost command admission and workload tokens | A running authority and the enrolled AppHost boundary |
| Qualify deployed deletion delivery and complete-source coverage | The installed receiver and admitted EventStore source authority |
| Bind the Story 11.1 guidance and receipts | A successor receipt contract for candidate and predecessor digests |
| Bind the Story 11.2 inventory receipt and reproducible assemblies | A versioned fixture and measurement contract for the new inputs |
| Rediscover native rebuild plans after restart | The EventStore restart recovery seam |
| Repair unreadable selected-owner rows | An EventStore recovery seam that preserves interrupted-batch evidence |
| Prove installed declarative tenant delivery | Platform sidecar subscription and enrolled tenant delivery |
| Compare live tenant delivery with gateway history | The installed event and history routes with both protection modes |
| Repair terminal tenant-access records | An operator repair protocol consistent with the terminal-state contract |
| Backfill and restore quiet tenants | A recovery driver and authoritative tenant inventory |
| Qualify the Keycloak tenant-history grant | A Keycloak-enabled AppHost with the enrolled history identity |
| Recover missing and rebuilding conversation indexes | Tenant shared rebuild, including gap recovery and redelivered creation |
| Implement tenant erase | An owner-authorized trigger and the AD-7 lifecycle |
| Correct the two ADR 0005 prose details | A new digest-bound decision revision and approval |
| Qualify the Story 12.4 benchmark | The Story 12.3 implementation and paired observation inputs |

## Deferred from Story 9.3 remaining-patch review (2026-11-25)

- source_spec: `spec-9-3-prove-the-packaged-conversation-client-against-its-supported-host.md`
  summary: Caller-stamped Agent posts and governance commands still reject a time earlier than the conversation's latest event, and the adopter guide gives no recovery path.
  evidence: `IsValidOccurrence` and the ordinary validations reject such stamps, including under ordinary concurrency. Agent posts bind their portable timestamp, so they cannot commit at a later time without a provenance decision. Review: Blind 2, Edge 3 and Blind 6.
- source_spec: `spec-9-3-prove-the-packaged-conversation-client-against-its-supported-host.md`
  summary: Agent and governance occurrences have no forward bound against the domain clock.
  evidence: A far-future caller stamp becomes `LastEventAt`. Later human appends used to fail on it and now commit at that time. Review: Edge 2.
- source_spec: `spec-9-3-prove-the-packaged-conversation-client-against-its-supported-host.md`
  summary: Detail evidence entries break equal-time ties by entry ID, while the timeline keeps append order.
  evidence: `ConversationProjectionMaterializer` orders evidence by `OccurredAt` and then `EntryId`. Appends moved forward to `LastEventAt` now produce equal times routinely. Review: Blind 6.
- source_spec: `spec-9-3-prove-the-packaged-conversation-client-against-its-supported-host.md`
  summary: The packaged-client runner unittests are not part of CI.
  evidence: `tests/packaged-client-journey/test_run.py` and `test_status_outage.py` run only locally. The after-unit-tests action runs two `tests/tooling` suites. Review: Verification 2.
- source_spec: `spec-9-3-prove-the-packaged-conversation-client-against-its-supported-host.md`
  summary: The root tool manifest pins Builds module CLI 6.6.2, but Builds is `v6.8.1`, so `dotnet tool run hexalith-module -- prepare-build` fails with HXW009.
  evidence: Story 9.3 validation on 2026-11-24 prepared the source mapping with a separately installed 6.8.1 CLI.
- source_spec: `spec-9-3-prove-the-packaged-conversation-client-against-its-supported-host.md`
  summary: `PlatformEnrollmentMappingTest.EvaluatedReferencesUseOnlyMappedIdentities(mode: Source)` fails locally with HXW006.
  evidence: The test's temporary workspace leaves the Contracts test project's `Hexalith.Builds.Tooling` reference unmapped. It failed with and without the source-mapping environment, with no project or mapping change in the tree. CI passed it on `f9f8074f`.
  resolution: The Story 9.3 follow-up maps the fixture's Builds dependency at the direct catalog root selected by the pinned producer. The baseline reproduced HXW006 and all 10 enrollment cases passed with the corrected fixture.
- source_spec: `spec-9-3-prove-the-packaged-conversation-client-against-its-supported-host.md`
  summary: Two tests are flaky.
  evidence: CI run 45473981314 timed out in `ConversationDeletionWorkerAdmissionTests.WorkerInvocationCannotOutliveCanceledCaller(delivery: True)`, and the next `main` run passed. A full local IntegrationTests run failed `Story16_3LiveFixture.DisposeAsync` because a listener port stayed reachable. Run alone, the collection passed 5 of 5.

## Deferred from: code review of spec-9-3-prove-the-packaged-conversation-client-against-its-supported-host.md (2026-11-25)

- **Recover a pilot mutation after correcting the API clock.** An over-limit timestamp can produce a terminal validation rejection, which an identical key replays after clock correction. The semantic adapter excludes the API-assigned timestamp from the digest. This behavior predates the enlarged window in `7b832c67`.
- **Qualify a status-retention change on an existing pilot deployment.** The Dapr store applies the TTL at each status write. An existing shorter-lived status remains on its old TTL after reconfiguration. The Story 9.3 qualification profile uses a fresh store.
- **Verify effective gateway retention for custom qualification launches.** The runner reads the AppHost resource environment. Gateway command-line options can override it. The documented qualification template sets both retention values through the resource environment.

- source_spec: `_bmad-output/initiative-conversations/tickets/epic-universal-performance-restoration/tickets/story-implement-correctness-preserving-list-open-optimization-and-migration-behavior-plan.md`
  summary: Fix pre-existing `ConversationTenantIndexInitializerTest.IndexFailureShouldKeepTheTenantUnhealthyUntilTheRedeliveryInitializesIt` failure caused by `FailingIndexStore` not implementing `IReadModelConditionalEraser`.
  evidence: During Story 12.3 verification, `Hexalith.Conversations.Server.Tests` passed 1,805/1,806 with only this pre-existing Story 16.2 test failing (`RetryableInProgress` instead of `Processed`) because its test double lacks `IReadModelConditionalEraser` needed by current EventStore lease cleanup; unrelated to Story 12.3 changes.
- source_spec: `_bmad-output/initiative-conversations/tickets/epic-universal-performance-restoration/tickets/story-implement-correctness-preserving-list-open-optimization-and-migration-behavior-plan.md`
  summary: Regenerate `docs/release-evidence/derived-key-correctness-proof-v1.{json,md}` (`AC-12.3-06`) against the committed Story 12.3 `HEAD` before Story 12.4 consumes it.
  evidence: During Story 12.3 build/review no commit is created, so the working-tree proof binds pre-Story-12.3 `HEAD` (`f8d81ca843c855cd5b87677617600e97bdcdee2f`) while hashing Story 12.3's uncommitted production files; re-running `AC-12.3-06` after committing Story 12.3 binds `headCommit` to the exact Story 12.3 commit.
  resolution: The tracked proof pair was regenerated from committed source `d89ed076f174583100447629d5b3a31fa3f6f44c` with matching double renders and a green fault matrix.

## Deferred from: code review of spec-12-3-implement-correctness-preserving-list-open-optimization-and-migration-behavior.md (2026-11-27)

- The existing tenant initializer redelivery test failure was reproduced in isolation again during review pass 3. The Debug/net11.0 test exited `1` with `RetryableInProgress` instead of `Processed`. See the existing Story 12.3 deferral above for the conditional deletion test-double defect.

- source_spec: `_bmad-output/initiative-conversations/tickets/epic-universal-performance-restoration/tickets/story-implement-correctness-preserving-list-open-optimization-and-migration-behavior-plan.md`
  summary: Prove that package qualification rejects an exact-version package restored from the wrong feed.
  evidence: All four consumer qualification tests passed with the provenance verifier replaced by a no-op. Add a wrong-source restore fixture and require rejection before build. The gap was present in the package-tooling change at aaabc916.

- source_spec: `_bmad-output/initiative-conversations/tickets/epic-universal-performance-restoration/tickets/story-implement-correctness-preserving-list-open-optimization-and-migration-behavior-plan.md`
  summary: Verify dispatch-route ledger acquisition and completion through the live Dapr and Redis adapter.
  evidence: The live List and Open fault tests inject failures at the tenant-index and detail writes. The integration lane exercises the canonical route separately. A combined test would observe acquire and complete through the same live adapter.

## Story 11.4 package qualification follow-up

- source_spec: _bmad-output/initiative-conversations/tickets/epic-thin-module-authoring-proof/tickets/story-restore-package-qualification-and-maintainer-commands-plan.md
  summary: Isolate a retained package consumer workspace from build imports inherited from its ancestors.
  evidence: The existing explicit `--work-directory` accepts a descendant of the module root, where SDK evaluation inherits the root's mapped-build requirement. The default consumer workspace is outside the repository and passes independently.
  resolution: Closed as [DW-14](#dw-14-isolate-package-consumer-workspace-imports).

## Story 9.3 deferred-work batch (2026-11-30)

The Story 9.3 family covers mutation timing and recovery, detail presentation, and packaged-client qualification. These batch IDs index existing review findings in priority order. The first seven item commits passed the mapped Release build and all 11 maintained .NET test projects. The Python tooling, packaged-client runner, package consumers, and isolated minimal-module qualification also passed. [Batch spec](../implementation-artifacts/spec-deferred-story-9-3-follow-ups.md)

The ledger tracks 25 open follow-up groups. The count combines the 20 previously confirmed groups, one open entry in this batch, and four unresolved notes recorded after that inventory outside Story 9.3. The older review sections retain their original reports.

### DW-1: Bound caller-stamped Agent and governance occurrences

status: done 2026-11-30
origin: Story 9.3 remaining-patch review, 2026-11-25
archived: 2026-11-30

### DW-2: Document recovery after a pilot API clock rejection

status: done 2026-11-30
origin: Story 9.3 remaining-patch review, 2026-11-25
archived: 2026-11-30

### DW-3: Document recovery after an earlier caller occurrence is rejected

status: done 2026-11-30
origin: Story 9.3 remaining-patch review, 2026-11-25
archived: 2026-11-30

### DW-4: Order equal-time detail evidence by source position

status: done 2026-11-30
origin: Story 9.3 remaining-patch review, 2026-11-25
archived: 2026-11-30

### DW-5: Verify effective gateway retention in the qualification runner

status: done 2026-11-30
origin: Story 9.3 remaining-patch review, 2026-11-25
archived: 2026-11-30

### DW-6: Align the Builds CLI with the owned producer

status: done 2026-11-30
origin: Story 9.3 remaining-patch review, 2026-11-25
archived: 2026-11-30

### DW-7: Run packaged-client helper tests in CI

status: done 2026-11-30
origin: Story 9.3 remaining-patch review, 2026-11-25
archived: 2026-11-30

### DW-8: Investigate intermittent worker-cancellation and listener teardown failures

status: done 2026-11-30
origin: Story 9.3 remaining-patch review, 2026-11-25
archived: 2026-11-30

### DW-9: Qualify a retention change on an existing pilot deployment

origin: Story 9.3 remaining-patch review, 2026-11-25
location: module/platform-handoff.md
subject: Packaged-client qualification
reason: Already-written status records retain their existing TTL after changing gateway configuration.
status: open
decision: 2026-11-30 keep open. Qualification requires an enrolled pilot deployment with records written before the retention change and authority to inspect their expiry and replay. The continuation had no such deployment or access.

### DW-10: Map the Builds dependency in the source enrollment fixture

status: done 2026-11-30
origin: Story 9.3 remaining-patch review, 2026-11-25
archived: 2026-11-30

## Epic 12 deferred-work batch (2026-11-30)

Live projection dispatch recovery was the highest-priority eligible finding. The batch completed two items and exhausted the eligible findings from Epic 12. [Batch spec](../implementation-artifacts/spec-deferred-epic-12-follow-ups.md)

The ledger now tracks 22 open follow-up groups. Two implementations and one previously resolved finding close three of the 25 groups counted at the Story 9.3 checkpoint.

### Skipped findings

- DW-9 remains open. Retention qualification requires access to an enrolled pilot with records written under the prior settings.
- The Story 12.1 and 12.2 predecessor bindings already use the completed lifecycle artifacts and approved decision pairs. The owner retired the separate ADR check from CI and moved the runtime key assertions into the unit lane. The old Story 12.2 reconstruction test was retired.
- The Story 12.2 bounded-detail and admission findings already have resolutions in the November 22 and 23 follow-ups above.
- The Story 12.3 correctness proof was already regenerated from committed source `d89ed076f174583100447629d5b3a31fa3f6f44c`.
- The ADR 0005 prose corrections require a new digest-bound revision and owner approval. Partitioning the tenant index requires a storage layout and migration decision.
- Story 12.4 remains open. The paired v2 baseline and candidate observations are absent. Fixture compatibility, runner and environment identity, inventory binding and bootstrap checks belong to that qualification.

### DW-11: Verify tenant index redelivery after an ambiguous failure

status: done 2026-11-30
origin: Story 12.3 verification and review, 2026-11-27
archived: 2026-11-30

### DW-12: Verify dispatch ledger recovery through Dapr and Redis

status: done 2026-11-30
origin: Story 12.3 code review, 2026-11-27
archived: 2026-11-30

### DW-13: Reject an exact-version package restored from the wrong feed

status: done 2026-11-30
origin: Story 12.3 code review, 2026-11-27
archived: 2026-11-30

## Epic 11 deferred-work batch (2026-11-30)

The Story 11.4 package workspace issue was the highest-priority eligible finding. Closing it exhausted the eligible Epic 11 work at one of seven requested items. The ledger now tracks 21 open follow-up groups. [Batch spec](../implementation-artifacts/spec-deferred-epic-11-follow-ups.md)

### DW-14: Isolate package consumer workspace imports

origin: Story 11.4 maintainer command follow-up
location: scripts/validate-consumer-package-references.py
subject: Package qualification
status: done 2026-11-30
resolution: Both consumers use workspace-local import files. The command clears inherited import-path overrides and disables automatic MSBuild response files during restore and build. The mapped Release build and full test suite passed. Commit `900ff5b6c39b4d7d3d71bf54d516fda7d8db6aab`.

### Skipped findings

- DW-9 still requires access to an enrolled pilot deployment with status records written under the previous retention settings.
- Story 11.1 receipt binding needs a successor contract for candidate and predecessor digests. The prose-only check remains owner-accepted for Checkpoint A. The contained atomic writer already closes the output protection finding.
- Story 11.2 receipt identity, path-dependent hashes and duplicate builds need a versioned fixture and measurement contract. The current compatibility lane and prior fixes cover fixture isolation, registered command and replay, file order, SDK binding, and the historical package profile.
- Story 11.3 already has fixes for final native timestamps, selected-owner row recovery, null-label replay, and successful native metadata queries. The successor candidate-verifier route was waived. Native rebuild restart rediscovery is tracked under Story 6.4 and requires EventStore support.

## Story 8.3 review follow-up

- source_spec: `_bmad-output/initiative-conversations/tickets/epic-preserved-ux-governance/tickets/story-isolate-browser-evidence-from-reviewed-baselines-plan.md`
  summary: Have the test Admin Web host report an OS-assigned bound port.
  evidence: The existing AdminWebHostFixture releases its chosen port before the child starts, so the health probe can reach a competing process during a bind race.

## Story 5.4 enrollment fixture follow-up

- source_spec: `_bmad-output/implementation-artifacts/spec-5-4-ext-conv-ai-1-owner-qualification.md`
  summary: Update PlatformEnrollmentMappingTest synthetic stubs from net10.0 to net11.0 and cover remaining UseHexalithProjectReferences projects.
  evidence: The Story 5.4 and 9.3 reviews found net10.0 synthetic stubs and missing enrollment coverage for AppHost, AppHost.Tests and DeletionConformance in tests/Hexalith.Conversations.Contracts.Tests/PlatformEnrollmentMappingTest.cs.

## Story 9.3 review follow-up

- source_spec: `_bmad-output/initiative-conversations/tickets/epic-portable-conformance-oracle/tickets/story-prove-the-packaged-conversation-client-against-its-supported-host-plan.md`
  summary: Replace deprecated -xml and -p:NuGetAudit=false in ext-conv-ai-1-deletion-conformance-receiver.md and update stale net10.0 paths in active runbooks.
  evidence: Verified in docs/implementation/ext-conv-ai-1-deletion-conformance-receiver.md:135-143 (retains -xml and -p:NuGetAudit=false) and active docs tests/README.md, docs/runbooks/evidence-boundary-validation.md, docs/runbooks/story-final-record-generation.md referencing net10.0. Pre-existing outside Story 9.3.

- source_spec: `_bmad-output/initiative-conversations/tickets/epic-portable-conformance-oracle/tickets/story-prove-the-packaged-conversation-client-against-its-supported-host-plan.md`
  summary: Extend the MSBuild container check to Server and DeletionConformance.
  status: done
  resolution: Commit a7a9fc99 updated both image pins. The follow-up test now evaluates the base registry, repository, framework tag and user for API, Server and DeletionConformance.

## Deferred from: code review of spec-9-4-preserve-typed-client-errors-and-enforce-read-scope-consistently.md (2026-12-01)

- **Trim volatile qualification pins from `epic-9-context.md`.** The 9.4 rewrite embeds Platform `v2.14.0` `3740f949`, EventStore `37b6df55`, candidate `2.2.4-story93.1` and date `2026-12-01` in an epic-level context, replaces the concrete telemetry/conformance-status suite membership with the undefined term "denominator-suite manifest membership", and refers to an "explicit disposition" for deprecated/unsupported boundaries without naming who records it or where.

- source_spec: `_bmad-output/initiative-conversations/tickets/epic-portable-conformance-oracle/tickets/story-bind-discovery-compatibility-to-shipped-package-versions-plan.md`
  summary: Align contributor build preparation with the delivered Builds producer.
  evidence: The manifest-selected CLI 6.12.1 returns HXW009 on prepare-build. The CI-selected 6.12.4 CLI succeeds with the same module manifest in both package and source mode.

## Deferred from: code review of spec-12-3-implement-correctness-preserving-list-open-optimization-and-migration-behavior.md (2026-12-03)

- Recheck List tenant entitlement before disclosing the page. Both `f8d81ca8` and `b59bd9f9` authorize List before reading but do not repeat the entitlement check before returning. Open has a post-read check. A local probe with the existing access test double returned 25 List rows and a cursor after one check while the next access decision would deny. Confirm the intended List policy and, if it requires a disclosure check, add a revocation case.

- source_spec: `_bmad-output/initiative-conversations/tickets/epic-universal-performance-restoration/tickets/story-implement-correctness-preserving-list-open-optimization-and-migration-behavior-plan.md`
  summary: Preserve the distinction between invalid and unsupported for large semantic-version components.
  evidence: The Story 9.5 compatibility parser uses Int32 for each numeric component, so a well-formed version such as `2147483648.0.0` is rejected before the supported-version comparison.

- source_spec: `_bmad-output/initiative-conversations/tickets/epic-universal-performance-restoration/tickets/story-implement-correctness-preserving-list-open-optimization-and-migration-behavior-plan.md`
  summary: Expose the source revision of a selected Story 8.3 browser baseline run.
  evidence: Baseline preparation verifies both passing lane manifests, their common run ID and file digests. The manifests cannot distinguish an intentional historical selection from applying an older run to the wrong candidate.

- source_spec: `_bmad-output/initiative-conversations/tickets/epic-universal-performance-restoration/tickets/story-implement-correctness-preserving-list-open-optimization-and-migration-behavior-plan.md`
  summary: Enforce domain-clock occurrence bounds on CreateConversation, AddParticipant, and ReassignConversationProject.
  evidence: Verified in ConversationAggregate.OccurrenceBounds.cs:16-118 (introduced in commit bf928f8e outside Story 12.3); those three commands lack clock-bounded Handle overloads and allow future caller timestamps to advance ConversationState.LastEventAt past _clock.GetUtcNow().

- source_spec: `_bmad-output/initiative-conversations/tickets/epic-universal-performance-restoration/tickets/story-implement-correctness-preserving-list-open-optimization-and-migration-behavior-plan.md`
  summary: Align BoundedConversationDetailResponse with the server's tightened NativeMembershipOnly active-project invariant.
  evidence: Verified at BoundedConversationDetailResponse.cs:36-38 vs ConversationQueryHandler.cs:155 (tightened in commit 9e8f7ffd outside Story 12.3); the client validator still accepts NativeMembershipOnly responses with null ProjectId or non-Open LifecycleState.

- source_spec: `_bmad-output/initiative-conversations/tickets/epic-universal-performance-restoration/tickets/story-implement-correctness-preserving-list-open-optimization-and-migration-behavior-plan.md`
  summary: Implement full SemVer 2.0.0 pre-release precedence in SemanticVersion.CompareTo.
  evidence: Verified at ContractCompatibilityMetadata.cs:706-709 (Story 9.5 commits 9d3e0070/276c0ffc outside Story 12.3); CompareTo returns 0 for distinct pre-releases with equal major/minor/patch, breaking IComparable ordering and Equals consistency.

- source_spec: `_bmad-output/initiative-conversations/tickets/epic-universal-performance-restoration/tickets/story-implement-correctness-preserving-list-open-optimization-and-migration-behavior-plan.md`
  summary: Tighten ConversationClient full-detail and list response decoders for lifecycle vocabulary, nested freshness duplicate properties, and page-size bounds.
  evidence: Verified at ConversationClient.cs:408,457-495 (Story 9.4 commits 49549aad/f3d0f6cf outside Story 12.3); decoders check only non-whitespace LifecycleState, skip duplicate-property checks on nested freshness, and omit Conversations.Count <= query.Page.PageSize.

- source_spec: `_bmad-output/initiative-conversations/tickets/epic-universal-performance-restoration/tickets/story-implement-correctness-preserving-list-open-optimization-and-migration-behavior-plan.md`
  summary: Restore repository-root cwd handling in scripts/validate-built-packages.py and tests/compatibility/MinimalModule/run_compatibility.py.
  evidence: Verified at validate-built-packages.py:24-26 and run_compatibility.py:74-75 (commit cad112d4 outside Story 12.3); both compute ROOT-anchored paths yet pass cwd="." with repo-relative paths and fail outside the repository root.

- source_spec: `_bmad-output/initiative-conversations/tickets/epic-universal-performance-restoration/tickets/story-implement-correctness-preserving-list-open-optimization-and-migration-behavior-plan.md`
  summary: Harden package-qualification scripts for +metadata SemVer parsing, candidate_feed.resolve(), and full MSBuild/NuGet environment isolation.
  evidence: Verified at validate-consumer-package-references.py:159,238,267 and validate-package-compatibility-discovery.py:591 (Story 9.5 commits b6123365/276c0ffc outside Story 12.3).

- source_spec: `_bmad-output/initiative-conversations/tickets/epic-universal-performance-restoration/tickets/story-implement-correctness-preserving-list-open-optimization-and-migration-behavior-plan.md`
  summary: Add automated tests for scripts/prepare-browser-baseline-update.py and the BrowserEvidencePaths manifest contract.
  evidence: Pre-verified gap in Story 8.3 commit fb8e2008 outside Story 12.3; zero tests execute prepare_baseline_patch or validate BrowserEvidencePaths.MarkPassed manifests and rejection branches.

- source_spec: `_bmad-output/initiative-conversations/tickets/epic-universal-performance-restoration/tickets/story-implement-correctness-preserving-list-open-optimization-and-migration-behavior-plan.md`
  summary: Fix documentation command and test-name inaccuracies in ext-conv-ai-1 docs and current-change-validation.md.
  evidence: Verified in ext-conv-ai-1-deletion-conformance-receiver.md:135,143 (-p:NuGetAudit=false), ext-conv-ai-1-runtime-qualification.md:331 (wrong PackageContractTests method name), and current-change-validation.md:68 (mapped() heredoc redirects stdin; commits a7a9fc99, fb8e2008, c00958dd outside Story 12.3).

- source_spec: `_bmad-output/initiative-conversations/tickets/epic-universal-performance-restoration/tickets/story-implement-correctness-preserving-list-open-optimization-and-migration-behavior-plan.md`
  summary: Add Development vs non-Development aspire.dev.internal execution tests for AddConversationDeletionRuntimeHost.
  evidence: Pre-verified gap at ConversationDeletionRuntimeHostExtensions.cs:53-114 (commit 1bb8cfe0 outside Story 12.3); existing tests call only the 2-argument overload without IHostEnvironment.

- source_spec: `_bmad-output/initiative-conversations/tickets/epic-universal-performance-restoration/tickets/story-implement-correctness-preserving-list-open-optimization-and-migration-behavior-plan.md`
  summary: Run tests/tooling/test_minimal_module_frozen_fixture.py in .github/actions/after-unit-tests/action.yml.
  evidence: Pre-verified gap (commit aaabc916 outside Story 12.3); the action filters explicit test files and omits test_minimal_module_frozen_fixture.py, leaving the four checkpoint-B packages.lock.json files unchecked in CI.

- source_spec: `_bmad-output/initiative-conversations/tickets/epic-universal-performance-restoration/tickets/story-implement-correctness-preserving-list-open-optimization-and-migration-behavior-plan.md`
  summary: Keep malformed JSON property names inside ConversationClient's safe response fallback.
  evidence: The .NET 11 review probe showed that accessing JsonProperty.Name can throw after successful JSON parsing. ConversationClient.cs:579–584 accesses it outside the decoding catches introduced by Story 9.4 commit 49549aad.

- source_spec: `_bmad-output/initiative-conversations/tickets/epic-universal-performance-restoration/tickets/story-implement-correctness-preserving-list-open-optimization-and-migration-behavior-plan.md`
  summary: Distinguish invalid result lookalikes from ambiguous valid results in Story 9.4 client decoding.
  evidence: ConversationClient.cs:350–364 can report MatchedShape for a deserialized receipt that failed scope or schema validation, causing SendAsync to substitute a generic fallback for an otherwise valid structured error. The affected decoder behavior is outside the List/Open projection optimization.

## Story 11.4 follow-up

- source_plan: `_bmad-output/initiative-conversations/tickets/epic-thin-module-authoring-proof/tickets/story-restore-package-qualification-and-maintainer-commands-plan.md`
  summary: Repair relative links in the compiled Epic 11 context following the BMad migration.
  evidence: `_bmad-output/initiative-conversations/archive-v6/epic-11-context.md` still uses the former layout for the fixture proof, SM-2 decision, validation policy, and planning documents. The files are present at their current paths.
  resolution: Repaired all seven links in the [compiled context](archive-v6/epic-11-context.md) and verified the files and heading targets. The linked historical evidence was not changed.

## AppHost verification follow-up — 2026-12-06

- **Open, separate from Epic 11 closure.** The [v2.4.3 reassessment](tickets/epic-thin-module-authoring-proof/epic-thin-module-authoring-proof-retrospective.md#v243-reassessment--2026-12-06) proves an audited build of the Conversations AppHost template over Platform v2.18.4 sources, not a build of Platform's unmodified entry point or a full live packaged-client journey.
- **Platform integration / Builds.** For the next compatibility change, use the same immutable dependency inputs for directive comparison and the compile audit, or reject mismatched checkouts. Document the Builds catalog overrides. Collect distinct evidence for the unmodified Platform AppHost and the [full live packaged-client journey](../../module/platform-handoff.md), including the running mapped host, provisioned tenant members, and interrupted status confirmation.

Verification on 2026-12-06 used the Conversations v2.4.3 gitlinks at `e6789b31`, Platform `b4a9cda7`, and Builds `0ac0eaa5`.

- **Unmodified Platform AppHost — FAIL.** In disposable archives of the exact pins, `dotnet build apphost.cs -c Release -p:NuGetAudit=true -p:NuGetAuditMode=all -p:TreatWarningsAsErrors=true` exited 1 during restore with `NU1605`. Platform's entry point requests Kubernetes and Redis `17.0.0` and Keycloak `17.0.0-preview.1.26567.5`, below the versions required by Platform Composition against the pinned catalog. The Platform pin verifier also exited 1 because the entry point selects SDK `17.0.0` and the catalog selects `17.0.1`. The entry point matched its Git blob before and after the check. Platform needs a catalog-aligned native entry point on a qualified revision before this lane can pass.
- **Published-package installation and compilation — PASS.** Both released 2.4.3 packages, Client and Contracts, declared the exact Conversations commit in their NuGet metadata. The `--build-only` journey restored them into empty caches and compiled the consumer in Release with zero warnings and errors.
- **Full live packaged-client journey — NOT RUN.** There was no running mapped host or configured operator input for the documented disposable test. The next live run needs the HTTPS workload issuer and trusted CA, the gateway and Tenants client grants, and operator inputs for tenant bootstrap and contributor/reader identities. It must provision both memberships and exercise interrupted status confirmation. The build-only result is not runtime evidence.

The Conversations template comparison sources six values from the pinned Builds catalog: the Aspire AppHost SDK, Aspire Hosting Docker, Kubernetes, Redis, Keycloak, and CommunityToolkit Aspire Hosting Dapr. It still requires matching directive names and order and exact matches for the other compared directives. This policy qualifies the template only. The automated comparison and compile audit still need to share the same immutable inputs or refuse checkout drift.

Recheck after fetching upstream on 2026-12-06:

- **Unmodified Platform AppHost — PASS on newer revisions.** Platform v2.19.0 (`452063263`) and the fetched Platform `main` (`2673f5f02`) each passed the pin verifier and audited Release build using their recorded Builds v6.15.3 (`2a7c8063`). The former `NU1605` errors did not recur. Both builds emitted seven `CS0618` warnings in Platform Composition for the deprecated Aspire `AddProject` API, which Platform explicitly leaves as warnings. Both entries matched their Git blob before and after the checks.
- **Immutable directive comparison — PASS.** Both Platform entry points matched all 13 compared directives in the Conversations v2.4.3 template and the six catalog-sourced versions. The fetched Builds tip (`6fadd43e`) agrees on those six values, but the compile used Platform's recorded Builds pin. This manual check does not change the automated comparison or the Conversations gitlinks.
- **Full live packaged-client journey — still not run.** The newer compile result does not supply the disposable mapped host or operator-configured issuer, grants, and tenant bootstrap inputs. The interrupted status-confirmation scenario remains unverified.

After the Keycloak profiles were reported created, the pinned Conversations v2.4.3 source preparation succeeded and all nine mapped Debug host projects built. The issuer and protected operator profile were not available to the invoking process, and the previously visible local Keycloak endpoint no longer accepted connections. No Conversations host was launched and no tenant or Keycloak state was changed.

A read-only Keycloak lookup verified the [HTTPS discovery document](https://auth.tache.ai/realms/tache/.well-known/openid-configuration) for the cluster's `tache` realm. The existing private administration credential authenticated and could list realm metadata, but `GET /admin/realms/tache/clients` and `GET /admin/realms/tache/client-policies/profiles` each returned HTTP 403. The local Conversations secret store does not contain the journey's workload-client credentials or operator bindings. The shared issuer is reachable, but a disposable test profile and its grants are not verified. No client credentials, tenant state, or Keycloak configuration were changed.

A separate loopback-only Keycloak 26.6.4 issuer and protected local operator profile were then created outside the repository. Verified TLS, 14 signed workload grants, the `tenants:read` token, refusal for an unenrolled tenant, and the three short-lived Development JWT identities and two Party bindings. The shared realm was not modified. The remaining live check includes a gateway authentication mismatch: the external-issuer AppHost's Development writer-protocol startup uses the HS256 human validator, while the history client gets an RS256 token for the gateway's bearer-only stream-read route. Verify and resolve that wiring at the owning boundary without relaxing either credential contract, then run the mapped end-to-end journey and confirm both memberships and the interrupted status-confirmation retry. Token issuance alone does not prove gateway acceptance or durable tenant behavior.

**Live successor — PASS on the local candidate.** The [sanitized runtime record](../../docs/implementation/conversations-apphost-live-2026-12-06.md) records the pinned HTTP 401 reproduction, the gateway authentication change and the full published v2.4.3 journey. Both durable tenant memberships passed. An append committed before its confirmation was interrupted, and retry left one stored message. Owner publication and adoption and the automated pin-binding follow-up remain open. The Epic 11 closure, retrospective verdicts and tool/lockfile work are separate.

## Deferred from: code review of story-decide-conformance-case-dispositions-plan (2026-12-18)

- F16 (medium): auditRevision d00e628f is unreachable from HEAD and all refs after rebase [tests/review/test_conformance_dispositions.py:149, docs/release-evidence/conformance-case-dispositions-v1.json:15] — Pre-existing/upstream provenance break — `d00e628f` is the `reviewed_revision` inside the frozen December 17 audit CSV committed in `7be85985` (rewritten from `d00e628f` to `8c0ac918` during the same `git pull --rebase`). Story 9.6's plan forbids rewriting audit inputs (`plan.md:41`). Record the `d00e628f -> 8c0ac918` mapping when documenting the rebase (or under Story 9.8 / Epic 14 evidence consolidation) without modifying the CSV.

## Deferred from: code review of story-restore-focused-conformance-coverage-plan (2026-12-18)

- F37 (low): BaselineSurvivabilityClassification deduplicates overlapping or duplicate suite entries [tests/review/portable/ReleaseBaselineValidationTest.cs:72-78, tests/review/portable/ReleaseBaselineValidationTest.cs:76-77] — Pre-existing in accepted Story 9.2 method (`af51d8f`) against immutable, SHA-256-pinned `release-baseline-v1.json` (11+3 distinct). Changing it would break exact accepted-body parity without protecting against an active bug.
- F38 (low): CommittedBaselineRecordShouldExist omits positive totals and suiteClasses array length assertions [tests/review/portable/ReleaseBaselineValidationTest.cs:31-48] — Pre-existing in accepted Story 9.2 method (`af51d8f`) against immutable, SHA-256-pinned `release-baseline-v1.json` (248/248/214/14). Changing it would break exact accepted-body parity without protecting against an active bug.
- F60 (low): RequireProjectionRuns hashes live codeBase path instead of archived DLL copy (outside Group A) [tests/review/portable/ProjectionReadStorePopulationProofValidationTest.cs:443-445] — Outside Group A; held for the Group B follow-up review run.
- F61 (low): SuccessMetricReportAndAttestationValidationTest misses some tampering tests (outside Group A) [tests/review/portable/SuccessMetricReportAndAttestationValidationTest.cs:61-743] — Outside Group A; held for the Group B follow-up review run.
- F62 (low): Story 9.6 verifier changes (851 lines) bundled into Story 9.7 patch [tests/review/test_conformance_dispositions.py:1] — Keep bundled since `c9c1799c` is already pushed to `origin/main` with linear history and force-push banned; cross-reference `c9c1799c` in both story plans.

## Deferred from: code review of story-restore-focused-conformance-coverage-plan (2026-12-19)

- F35 (low): RecordedPromotionCandidate ls-tree regex omits single-line and trailing-path check [tests/review/portable/ProjectionReadStorePopulationProofValidationTest.cs:288-291] — Pre-existing in accepted Story 9.2 method (`af51d8f`, `normEq=True`) against immutable, SHA-256-pinned `proof-v2.json`. Editing it breaks exact accepted-body parity without guarding against an active bug (same precedent as Group A F37/F38).
- F41 (low): FinalDiff omits asserting submoduleGitlinksAllowed is false [tests/review/portable/SuccessMetricReportAndAttestationValidationTest.cs:567-611] — Pre-existing in accepted Story 9.2 method (`af51d8f`, `normEq=True`) against immutable, SHA-256-pinned `success-metric-report-and-attestation-v1.json`. Editing breaks exact accepted-body parity without guarding an active bug.
- F42 (low): SmOneFacts hardcodes keepLoc=22480 and omits non-negative, overflow, and rowBaseline > 0 guards [tests/review/portable/SuccessMetricReportAndAttestationValidationTest.cs:357,397-406; tests/review/portable/SuccessMetricReportAndAttestationValidationTest.cs:393-406] — Pre-existing in accepted Story 9.2 method (`af51d8f`, `normEq=True`) against immutable, SHA-256-pinned v1 report and inventory (`35769 - 13289 == 22480`). Editing breaks exact accepted-body parity without guarding an active bug.
- F43 (low): sm1.changeLogEntryIds checks length only against inventory.changeLog [tests/review/portable/SuccessMetricReportAndAttestationValidationTest.cs:358] — Pre-existing in accepted Story 9.2 method (`af51d8f`, `normEq=True`) against immutable, SHA-256-pinned v1 report and inventory (verified both arrays match identically). Editing breaks exact accepted-body parity without guarding an active bug.
- F44 (low): BehaviorPreservationAndRemovedTestFacts omits passed == total assertion [tests/review/portable/SuccessMetricReportAndAttestationValidationTest.cs:483-513] — Pre-existing in accepted Story 9.2 method (`af51d8f`, `normEq=True`) against immutable, SHA-256-pinned v1 report and Story 5.1/5.2 artifacts. Editing breaks exact accepted-body parity without guarding an active bug.
- F45 (low): ResidualRisks allows blank requiredBefore/acceptedBy and duplicate riskIds [tests/review/portable/SuccessMetricReportAndAttestationValidationTest.cs:539] — Pre-existing in accepted Story 9.2 method (`af51d8f`, `normEq=True`) against immutable, SHA-256-pinned v1 report. Editing breaks exact accepted-body parity without guarding an active bug.
- F46 (low): generatedAtUtc null or empty passes ShouldContain('**Generated:** ') vacuously [tests/review/portable/RemovedTestJustificationLedgerReconciliationValidationTest.cs:75; tests/review/portable/SuccessMetricReportAndAttestationValidationTest.cs:148] — Pre-existing in accepted Story 9.2 methods (`af51d8f`, `normEq=True`) against immutable, SHA-256-pinned v1 ledger and report. Editing breaks exact accepted-body parity without guarding an active bug.
- F47 (low): RTL RequiredRootProperties checks existence only and Markdown check omits story, version, and removedTests count [tests/review/portable/RemovedTestJustificationLedgerReconciliationValidationTest.cs:57-78] — Pre-existing in accepted Story 9.2 method (`af51d8f`, `normEq=True`) against immutable, SHA-256-pinned v1 ledger. Editing breaks exact accepted-body parity without guarding an active bug.
- F48 (low): RTL EveryAtRiskRegisterEntry leaves extra removedTests unchecked for duplicates/blanks and omits vocabulary checks [tests/review/portable/RemovedTestJustificationLedgerReconciliationValidationTest.cs:111-151; tests/review/portable/RemovedTestJustificationLedgerReconciliationValidationTest.cs:129-141] — Pre-existing in accepted Story 9.2 method (`af51d8f`, `normEq=True`) against immutable, SHA-256-pinned v1 ledger (14 unique non-blank entries). Editing breaks exact accepted-body parity without guarding an active bug.
- F49 (low): RTL EveryAtRiskRegisterEntry has asymmetric null coalescing between ShouldContain and Single [tests/review/portable/RemovedTestJustificationLedgerReconciliationValidationTest.cs:119-138] — Pre-existing in accepted Story 9.2 method (`af51d8f`, `normEq=True`) against immutable, SHA-256-pinned v1 ledger (zero nulls). Editing breaks exact accepted-body parity without guarding an active bug.
- F50 (low): RTL EveryStructuralDispositionSection compares counts only and allows unexpected sections [tests/review/portable/RemovedTestJustificationLedgerReconciliationValidationTest.cs:155-176; tests/review/portable/RemovedTestJustificationLedgerReconciliationValidationTest.cs:163-175] — Pre-existing in accepted Story 9.2 method (`af51d8f`, `normEq=True`) against immutable, SHA-256-pinned v1 ledger and register (exact 8 expected sections). Editing breaks exact accepted-body parity without guarding an active bug.
- F51 (low): Forbidden-path denylists miss other drives, UNC, /Users/, /var/, /private/, backslashes, and Markdown parity [tests/review/portable/RemovedTestJustificationLedgerReconciliationValidationTest.cs:206-232; tests/review/portable/SuccessMetricReportAndAttestationValidationTest.cs:615-644; tests/review/portable/RemovedTestJustificationLedgerReconciliationValidationTest.cs:214-228; tests/review/portable/SuccessMetricReportAndAttestationValidationTest.cs:623-642] — Pre-existing in accepted Story 9.2 methods (`af51d8f`, `normEq=True`) against immutable, SHA-256-pinned v1 ledger and report. Editing breaks exact accepted-body parity without guarding an active bug.
- F52 (low): CollectStringValues helper is duplicated verbatim between RTL and SM tests [tests/review/portable/RemovedTestJustificationLedgerReconciliationValidationTest.cs:254-278; tests/review/portable/SuccessMetricReportAndAttestationValidationTest.cs:781-805] — Pre-existing verbatim private helper duplication from `af51d8f` between `RTL` and `SM`; low cosmetic cost and avoids an unrelated helper move into Group A's `ReviewEvidence.cs`.
- F54 (low): RequirementAndUxDenominators allows swapping kind between two obligations with same totals [tests/review/portable/PreservationTraceabilityManifestValidationTest.cs:79-90] — Pre-existing in accepted Story 9.2 method (`af51d8f`, `normEq=True`) against immutable `preservation-traceability-manifest-v3-rc2.json` (pinned in `dispositions-v1.json` and pinned in-class by F19). Editing breaks exact accepted-body parity without guarding an active bug.


## Deferred from: code review of story-restore-focused-conformance-coverage-plan (2026-12-19, Group C)

- F16 (low): Story 6.2 disposition supplement is excluded from ClassificationChangeProcedureValidationTest and omits date/raisedBy/resolutionRationale checks [tests/review/portable/ClassificationChangeProcedureValidationTest.cs:162-176,251-265; tests/review/portable/ConsumePromoteKeepInventoryValidationTest.cs:212-224] — Pre-existing in `af51d8f`; `consume-promote-keep-story-6-2-disposition-v1.json` is byte-pinned by exact SHA-256 (`d18d8128...`) and its single entry carries valid `date`/`raisedBy`/`resolutionRationale`. Expanding `ClassificationChangeProcedureValidationTest` breaks `normalizedSpanEqual=True` on rows 19/25 without guarding against an active bug.
- F17 (low): AtRiskTestRegisterGenerationTest omits Classification allowlist validation and PlumbingOnlyRetire OwningStory guard on re-expressions [tests/review/portable/AtRiskTestRegisterGenerationTest.cs:58-100] — Pre-existing in accepted Story 9.2 methods (`af51d8f`, `normEq=True`) against hardcoded `BuildRegister()` verified byte-exact against immutable `at-risk-test-register-v1.json` (all 13 tests + 3 re-expressions carry valid classifications). Editing breaks exact accepted-body parity without guarding against an active bug.
- F18 (low): AtRiskTestRegisterGenerationTest leaves ProjectReferenceDisposition, ClassificationLegend, CarryForward Id/Description, Tests metadata, and .md sibling unvalidated [tests/review/portable/AtRiskTestRegisterGenerationTest.cs:58-100,290-1034] — Pre-existing in accepted Story 9.2 methods (`af51d8f`, `normEq=True`) against hardcoded `BuildRegister()` verified byte-exact against immutable `at-risk-test-register-v1.json`. Editing breaks exact accepted-body parity without guarding against an active bug.
- F19 (low): Content-safety scans omit Unix/macOS host paths and AtRiskTestRegisterGenerationTest omits secret/key fragments [tests/review/portable/AtRiskTestRegisterGenerationTest.cs:242-265; tests/review/portable/ClassificationChangeProcedureValidationTest.cs:45-53; tests/review/portable/ConsumePromoteKeepInventoryValidationTest.cs:42-50] — Pre-existing in `af51d8f` against immutable, SHA-256-pinned v1 artifacts verified clean of `/home/`, `/Users/`, `/tmp/`, and secret/key fragments (same precedent as Group B F51).
- F20 (low): Unused local variable 'type' in EveryWorkedExampleShouldConformToItsTypeSchema [tests/review/portable/ClassificationChangeProcedureValidationTest.cs:151] — Pre-existing unused local in accepted Story 9.2 method (`af51d8f`, `normEq=True`); produces zero compiler warnings, and removing it breaks exact accepted-body parity on row 22 for cosmetic cleanup.
- F21 (low): RecordedPlumbingPercentageShouldMatchTheComputedRatio omits source > 0 guard and plumbingDerivation metadata cross-checks [tests/review/portable/ConsumePromoteKeepInventoryValidationTest.cs:303-315] — Pre-existing in accepted Story 9.2 method (`af51d8f`, `normEq=True`) against immutable, SHA-256-pinned `consume-promote-keep-inventory-v1.json` (`sourceTotalLoc = 35769`). Editing breaks exact accepted-body parity without guarding against an active bug.
- F22 (low): EveryConsumeOrPromoteEntryShouldNameItsCapabilityFrAndOwningStory falls through to else without asserting classification == Keep [tests/review/portable/ConsumePromoteKeepInventoryValidationTest.cs:101-119] — Pre-existing in accepted Story 9.2 method (`af51d8f`, `normEq=True`) against immutable, SHA-256-pinned `consume-promote-keep-inventory-v1.json` whose classifications are already validated by `EveryAreaShouldAppearExactlyOnceWithASingleValidClassification`. Editing breaks exact accepted-body parity without guarding against an active bug.
- F9 (medium): EveryRealReclassificationEntryShouldBeAppliedToTheLiveClassification fails on sequential reclassifications and omits OQ-3/no-silent-change checks [tests/review/portable/ClassificationChangeProcedureValidationTest.cs:388-405] — Pre-existing in accepted Story 9.2 method (`af51d8f`, `normEq=True`) against immutable, SHA-256-pinned signed-v1 `consume-promote-keep-inventory-v1.json` (zero real reclassifications; Story 6.2 uses a separate supplement); patching adds unexercised dead code and breaks exact Story 9.2 body parity on row 20.
- F10 (medium): FoldingEachReclassificationExample and ProcedureRecordedBaseline compare against live inventory rather than frozen Story 1.4 baseline [tests/review/portable/ClassificationChangeProcedureValidationTest.cs:185-246,322-336] — Pre-existing in accepted Story 9.2 methods (`af51d8f`, `normEq=True`) against immutable, SHA-256-pinned signed-v1 `consume-promote-keep-inventory-v1.json` (zero real reclassifications; Story 6.2 uses a separate supplement); patching adds unexercised dead reconstruction code and breaks exact Story 9.2 body parity on rows 23 and 27.



## Deferred from: code review of story-restore-focused-conformance-coverage-plan (2026-12-19, Group D)

- F17 (low): CandidateShouldContainNoProductionUiChange omits cross-checking uxDisposition.outputs.{schema,json,markdown}.sha256 [tests/review/portable/UxPreservationDispositionValidationTest.cs:236-238] — Pre-existing in accepted Story 9.2 method (`af51d8f`, `normEq=True`) against immutable `story-8.1-final-record-v2.json`; `ux-preservation-disposition-v1.*` are already verified by rows 108/109. Editing breaks exact accepted-body parity without guarding against an active bug.
- F19 (low): MarkdownShouldPresentTheReconstructionProvenance checks only five static prose phrases (committed .md has historical Fixture SHA-256 mismatch) [tests/review/portable/SmC2BaselineReconstructionValidationTest.cs:120-130] — Pre-existing in `af51d8f` against immutable `sm-c2-hot-path-baseline-v1.md` (pinned by SHA-256 `c0a94476...` in 6 downstream artifacts); its pre-existing Fixture SHA-256 discrepancy cannot be asserted without altering frozen historical evidence.
- F20 (low): DecisionArtifactsShouldExistAndRecordApprovedResolution checks only four Markdown headers and omits archived approvalReference blob/absence check [tests/review/portable/OqTwoTargetInterpretationDecisionValidationTest.cs:25-49] — Pre-existing in `af51d8f` against immutable `oq-2-target-interpretation-decision-v1.{json,md}`; JSON is SHA-256-pinned elsewhere and Markdown explicitly declares JSON authoritative.
- F22 (low): FinalConformanceContractDiffEvidenceValidationTest allows null/whitespace generatedAtUtc to match **Generated:** vacuously [tests/review/portable/FinalConformanceContractDiffEvidenceValidationTest.cs:44] — Pre-existing in accepted Story 9.2 method (`af51d8f`, `normEq=True`) against immutable SHA-256-pinned `final-conformance-contract-diff-v1.json` (`generatedAtUtc = "2026-06-26T14:49:36Z"`); same precedent as Group B F46.
- F23 (low): ContractShapeDiffShouldBeEmptyOrCarryApprovalReferences admits null/empty/unknown diffStatus and blank approvals in else branch [tests/review/portable/FinalConformanceContractDiffEvidenceValidationTest.cs:102-112] — Pre-existing in accepted Story 9.2 method (`af51d8f`, `normEq=True`) against immutable SHA-256-pinned `final-conformance-contract-diff-v1.json` (`diffStatus == "empty"`). Editing breaks exact accepted-body parity without guarding against an active bug.
- F24 (low): FinalConformanceContractDiffEvidenceValidationTest content-safety scan omits other drives, /Users/, backslash build paths, and Markdown checks [tests/review/portable/FinalConformanceContractDiffEvidenceValidationTest.cs:117-143] — Pre-existing in accepted Story 9.2 method (`af51d8f`, `normEq=True`) against immutable SHA-256-pinned `final-conformance-contract-diff-v1.{json,md}`; same precedent as Group B F51 and Group C F19.
- F26 (low): OracleBlindSpotAnalysisArtifactGenerationTest omits distinct behavior IDs, non-tenant BackfillTests/RED, OracleStatus.Result, header details, and Unix path fragments [tests/review/portable/OracleBlindSpotAnalysisArtifactGenerationTest.cs:30-42,53-88,127-137] — Pre-existing in accepted Story 9.2 method (`af51d8f`, `normEq=True` on row 57) against hardcoded `Build()` literal verified byte-exact against immutable `oracle-blind-spot-analysis-v1.json` (and historical `oracle-blind-spot-analysis-v1.md`); same precedent as Group C F17/F18/F19.

## Deferred from: code review of story-restore-focused-conformance-coverage-plan (2026-12-19, uncommitted changes)

- F1 (high, blind-hunter) Ignored dependency sources escape candidate checks [tests/review/capture_conformance.py:126-132,148-154] — Source-mapped dependencies are checked with Git status. Ignored C# files can enter compilation while the recorded gitlinks and candidate hash stay unchanged. The pre-existing dependency status check is outside the module-only scan. Track ignored source inputs in mapped dependencies separately, including their actual build-output conventions.
- F14 (unverified medium, blind-hunter+edge-case-hunter) First matching JSON graph wins [tests/review/portable/SmC2BaselineReconstructionValidationTest.cs:185-203] — The parser accepts a preceding Items.ProjectReference envelope and ignores a different second graph from the actual evaluation. Unverified medium. Record a supported invocation with two Items.ProjectReference JSON objects on stdout to show that a wrong graph can be selected.

## Deferred from: code review of story-restore-focused-conformance-coverage-plan (2026-12-19, Group E1)

- F1 (low, blind-hunter) Native receipt includes runner metadata [docs/release-evidence/conformance-case-dispositions-v2-row96.trx.xml:1] — Both row 96 receipts identify the workstation, account and temporary checkout. Use a neutral runner identity and workspace for future shared captures. Preserve the approved receipt bytes and their digest bindings.

## Deferred from: code review of story-restore-focused-conformance-coverage-plan (2026-12-20, v2 follow-up delta)

All items below harden `tests/review/` and are deferred together to Story 9.8 before its Release `--collect` so accepted `conformance-case-coverage-v2.json` (`a275264b…`) and `pytest -q tests/review` remain untouched and green on `de3fad2c` without creating a redundant v3 Debug capture.

- F1 (high, blind-hunter): Accepted v2 coverage report (`a275264b…`) lacks a digest guard and is still overwritten in place by `--collect` [tests/review/capture_conformance.py:17-31,139-140, tests/review/test_conformance_coverage.py:831-840] — Pin accepted `v2` alongside `v1` in `check_accepted_report`/`candidate()` and advance `REPORT` to `conformance-case-coverage-v3.json` before Story 9.8's Release `--collect`.
- F2 (medium, blind-hunter+edge-case-hunter+verification-gap): `reconcile()` and `pytest -q tests/review` hash `source.patch` without calling `verify_source_patch()` against `baselineRevision` [tests/review/test_conformance_coverage.py:248-308,299,329-333,815-819, tests/review/capture_conformance.py:212-246] — Verify `source.patch` replayability in `reconcile()` (or `test_reconcile_all_assigned_passes`) so broken patches cannot pass local verification.
- F3 (medium, blind-hunter+edge-case-hunter): Patch generation, verification, and `replay.md` inherit user/system Git config (`diff.context`, `apply.whitespace`, `core.autocrlf`) [tests/review/capture_conformance.py:145-147,174-177, tests/review/test_conformance_coverage.py:791-795] — Add `-U3` to `source_patch()`, `--whitespace=nowarn` and `-c core.autocrlf=false` to `verify_source_patch()` and `replay_instructions()`, and regression tests.
- F4 (medium, blind-hunter): `SHA256SUMS` covers only 3 of 22 capture archive files [tests/review/test_conformance_coverage.py:781-790,805-812] — Recommended (Option 1): include all 14 evidence-bound archive files (`submitted.json`, `source.patch`, `replay.md`, `capture.json`, `support.json`, `mapping.json`, 4 `.trx`, 4 `.dll`) in `SHA256SUMS` without changing `capture.json`'s schema.
- F5 (medium, blind-hunter): Generated verification commands and `replay.md` depend on host-local untracked `run-with-temp` [tests/review/test_conformance_coverage.py:237-238,786-791] — Replace with portable `mktemp -d` + `trap` temp-directory setup matching `docs/runbooks/current-change-validation.md`.
- F6 (medium, blind-hunter): `source_files()` crashes on unstaged deletions and unstaged renames in `SOURCE_PATHS`, diverging from `source_patch()` [tests/review/capture_conformance.py:143-167, tests/review/test_conformance_coverage.py:646-649] — Subtract `git ls-files -z --deleted -- *SOURCE_PATHS` and add an unstaged delete/rename test.
- F7 (medium, blind-hunter): `verify_source_patch()` omits `check_archived_paths()` for forbidden paths outside `SOURCE_PATHS` [tests/review/capture_conformance.py:23-31,58-68,170-178] — Call `check_archived_paths(replay)` inside `verify_source_patch()`.
- F8 (medium, blind-hunter+verification-gap): `candidate()` integration of `check_accepted_report` (and symlinked v1 report rejection) is untested [tests/review/capture_conformance.py:181-186, tests/review/test_conformance_coverage.py:321-326] — Extend `test_accepted_v1_report_is_unchanged` to assert `candidate()` fails on an altered or symlinked accepted report.
- F9 (medium, blind-hunter+verification-gap): `reconcile()` `source.patch` and archive symlink faults lack tests, and `test_reconcile_requires_exact_submitted_bytes_without_writing` creates an unused `source.patch` [tests/review/test_conformance_coverage.py:299,673-721] — Add real `reconcile()` / `verify_submission()` fault tests for missing, tampered, and symlinked `source.patch` and archive files.
- F10 (medium, blind-hunter): `replay.md` clone/checkout/apply command sequence is never executed by automated tests [tests/review/test_conformance_coverage.py:625-715] — Add a test running the generated `replay.md` commands against a commit baseline in `tmp_path`.
- F11 (low, edge-case-hunter): `verify_source_patch()` accepts an unvalidated relative or symlinked `patch` path [tests/review/capture_conformance.py:176-177] — Guard with `assert patch.is_file() and patch.resolve() == patch`.

## Deferred from: code review (2026-12-26) of story-validate-historical-proof-and-approve-predecessor-chain-adr-plan.md

- Add `docs/adrs/0005-shared-epoch-addendum.md text eol=lf` to `.gitattributes` [docs/adrs/index.md:38-43] — `docs/adrs/index.md:38-43` (bundled in commit `4dfbf902` for Epic 16 / Stories 16.2–16.4) pins `docs/adrs/0005-shared-epoch-addendum.md` to LF SHA-256 `77dd46009275a5f6017f2221a55cd927ae840558c23f5e7d4374ae29afd7bb03` (verified by `sha256sum`), while `git check-attr text eol -- docs/adrs/0005-shared-epoch-addendum.md` reports `text: unspecified` and `eol: unspecified` (unlike sibling digest-pinned ADR 0004 at `.gitattributes:174` and ADR 0005 at `.gitattributes:177`), breaking digest verification on Windows `core.autocrlf=true` checkouts. Out of scope for Story 13.1; route to Epic 16 / Stories 16.2–16.4.
