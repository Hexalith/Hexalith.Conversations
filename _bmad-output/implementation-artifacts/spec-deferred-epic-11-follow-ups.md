---
title: 'Complete eligible Epic 11 deferred follow-ups'
type: 'bugfix'
created: '2026-11-30'
status: 'done'
route: 'oneshot'
review_loop_iteration: 0
context: ['{project-root}/docs/runbooks/current-change-validation.md']
---

<frozen-after-approval reason="human-owned intent">

## Intent

The Story 11.4 package-only smoke projects inherit MSBuild configuration when a maintainer retains the workspace beneath another checkout. Give both consumer projects a local import boundary. Preserve their exact candidate package references, separate empty caches, source verification and audited restores.

Use the highest-priority eligible item to select the parent and complete up to seven eligible sibling findings in priority order. Give each item its own implementation agent and commit. Run the mapped Release build and full suite before closing items in the deferred-work ledger.

</frozen-after-approval>

## Implementation Notes

- The ledger identifies Story 11.4 workspace isolation as the remaining eligible Epic 11 finding. Assign DW-14 as the next ledger ID.
- The dedicated agent reproduced inheritance of both root props files with native MSBuild. The package-only project picked up central package management, and `CollectPackageReferences` failed with the module's source-mapping requirement.
- Story 11.1 guidance and receipt binding needs a successor contract for candidate and predecessor digests. The template-prose finding remains owner-accepted for Checkpoint A.
- Story 11.2 receipt identity, path-dependent assembly hashes and duplicate source builds need a versioned fixture and measurement contract. The ledger already records the SDK binding, fixture isolation, file-order disclosure, registered-command coverage and current compatibility lane as resolved.
- Story 11.3 native metadata coverage and recovery findings have recorded resolutions. The Story 12.1 owner waiver closed the candidate-verifier extension. Native rebuild restart rediscovery is routed to the Story 6.4 prerequisite and still depends on EventStore.
- Both package consumers now share workspace-local MSBuild and central-package import files. The maintainer command also clears inherited explicit import paths and disables automatic MSBuild response files on restore and build.
- All 14 focused package contract tests passed, including both wrong-feed subtests. The workspace regression runs real NuGet restores and evaluates build imports with the SDK for both consumers.
- Eight fault controls independently confirmed the effect of the three workspace files, three environment properties, and two response-file switches. The default workspace restored both consumers and was cleaned up.
- The mapped Release solution built from `900ff5b6c39b4d7d3d71bf54d516fda7d8db6aab` with zero warnings and errors. All 3,311 tests in the 11 maintained .NET projects passed with zero skips. All 28 Python tooling tests and nine packaged-client runner tests passed. Five package and symbol pairs, both package-only consumers, and seven isolated minimal-module compatibility cases passed.

## Review Triage Log

- Medium. SDK evaluation followed the caller's explicit props path before searching the workspace. The consumer now filters all three directory import path variables case-insensitively.
- Medium. An ancestor `Directory.Build.rsp` supplied a global import path on both CLI verbs. Restore and build now pass `-noAutoResponse`, and the regression provides a disposable ancestor response file.
