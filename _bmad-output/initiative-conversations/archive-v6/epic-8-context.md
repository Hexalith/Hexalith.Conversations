# Epic 8 Context: Preserved UX Governance

<!-- Compiled from planning artifacts. Edit freely. Regenerate with compile-epic-context if planning docs change. -->

## Goal

Give product and release owners a deterministic account of every preserved
Conversations UX obligation, with enough evidence to detect missing coverage,
drift, or unauthorized activation. Contributors can run responsive and
accessibility browser tests concurrently and inspect each run's evidence while
maintainers control updates to the reviewed baselines.

## Stories

- Story 8.1: Generate the versioned UX disposition contract
- Story 8.2: Enforce the 52-decision/28-acceptance zero-gap validator
- Story 8.3: Isolate browser evidence from reviewed baselines

## Requirements & Constraints

- The preservation inventory contains exactly 52 decisions and 28 acceptance
  IDs. The acceptance IDs cover eight safety, fifteen responsive, two
  accessibility, and one each for leakage, mobile, and performance. Each entry
  has an explicit owner and disposition and appears once in canonical order.
- Bind the canonical UX specification and requirement map by path, version, and
  SHA-256. A changed or missing source invalidates the disposition. Historical
  story mappings record provenance, and current ownership requires its own
  valid story binding.
- Record every row and the overall disposition as `preserved-not-activated`.
  Preserve accepted source and evidence bytes. Activating preserved product
  behavior requires a separate release decision.
- Detect missing, duplicated, and unknown IDs, invalid ownership, missing
  hashes, source drift, divergence between JSON and Markdown, ordering changes,
  and unauthorized activation. Preservation fault cases verify their expected
  diagnostics and restore the original fixture bytes.
- Browser evidence has a distinct directory for every run under either the
  default or caller-selected parent. Report the resulting path for CI
  collection. A deliberate baseline update produces a diff for maintainers to
  review.
- Two simultaneous full Admin.Web test runs from a clean checkout must pass,
  produce distinct evidence directories, and leave the tracked tree clean.
  Keep viewport, accessibility, redaction, and failure-artifact assertions in
  the test suite.

## Technical Decisions

- The canonical disposition uses one versioned schema. Authoritative JSON and
  deterministic Markdown come from the same ordered inventory. Each row binds
  its identity, status, owner, rationale, source path and hash, governing
  evidence or control, provenance, compatibility, and disclosure requirements.
- The canonical UX specification and requirement map define the closed
  inventory. The later Design and Experience documents guide interpretation
  of preserved behavior as draft materials.
- Stories 8.1 and 8.2 recorded their accepted candidates and evidence with
  generated final records. The Story 8.2 record consumes the accepted Story 8.1
  disposition and record digests. The historical implementation hold and
  authority recovery describe those earlier records.
- Current browser test work follows the routine validation policy. Use focused
  checks during implementation, then build the root solution and run each
  maintained test project in the mapped configuration before completion.
  Generated final records and historical evidence checks apply when the spec
  requires them. [Current change validation](../../docs/runbooks/current-change-validation.md)

## UX & Interaction Patterns

The preserved operator flow starts with tenant scope and trust posture, then
moves through evidence completeness, the timeline, and independently authorized
evidence details. Desktop supports full investigation, tablet preserves trust
and timeline as primary elements, and mobile prioritizes read-only triage.
Visible output, accessibility output, clipboard content, and responsive
duplicate surfaces all follow the same redaction and disclosure rules. Keyboard
users and screen-reader users receive the same trust state, safe reason, and
next action as pointer users. Retain the distinct denied, stale, and degraded
states in the existing evidence coverage.

## Cross-Story Dependencies

Story 7.4 supplied the hard entry for Story 8.1. Story 8.2 used the accepted,
compatible Story 8.1 disposition and record. Superseded Story 6.4 supplied
historical obligations. Story 8.3 is current test-maintenance work under the
November sprint supplement. Epic 14 consumes the zero-gap evidence for
preservation. Epic 15 requires the Story 8.3 exit alongside the other required
epic exits before release revalidation.
