---
runScope: epic
runKey: epic-conversations--e9
targetType: epic
targetId: conversations--e9
targetLabel: Epic 9 · Portable Conformance Oracle
workflowStatus: completed
stepsCompleted:
- step-01-load-context
- step-02-discover-tests
- step-03-map-criteria
- step-04-analyze-gaps
- step-05-gate-decision
lastStep: step-05-gate-decision
lastSaved: '2026-12-17'
workflowType: testarch-trace
coverageBasis: acceptance_criteria
oracleResolutionMode: formal_requirements
oracleConfidence: high
oracleSources:
- _bmad-output/initiative-conversations/tickets/epic-portable-conformance-oracle/epic-portable-conformance-oracle.md
- _bmad-output/initiative-conversations/tickets/epic-portable-conformance-oracle/epic-portable-conformance-oracle-retrospective.md
- docs/release-evidence/story-9.2-final-record-v2.json
- .artifacts/epic-9-conformance/current-tree.json
- ebf0f5f0^..ebf0f5f0
externalPointerStatus: not_used
oracleGranularity: requirements
oracleLedger:
- id: conversations--e9--R1
  kind: requirement
  requirement: Behavior and contracts are provably preserved — the full release-gate conformance suite (tenant isolation, idempotency, contract validation, redaction replay, provider
    portability, projection freshness, governance audit-pairing) passes on the refactored module; public/adopter-facing contract shapes are unchanged (or changes explicitly approved
    and recorded); every removed test is justified as plumbing-only in the change record — no conformance test silently dropped.
  parent: parent R20
  source: _bmad-output/initiative-conversations/tickets/epic-portable-conformance-oracle/epic-portable-conformance-oracle.md:31
  priority: P0
  priorityBasis: inferred
  contributors: []
- id: conversations--e9--R2
  kind: requirement
  requirement: Provide a structurally tiered portable conformance oracle and verify published client compatibility, typed errors, and read-scope isolation.
  parent: parent R24
  source: _bmad-output/initiative-conversations/tickets/epic-portable-conformance-oracle/epic-portable-conformance-oracle.md:32
  priority: P0
  priorityBasis: inferred
  contributors: []
- id: conversations--e9-s1--AC-1
  kind: exception
  exception: unlinked
  requirement: Given approved bound inputs, when AC-9.1-01 runs, then the required disposition schema and deterministic pair verify.
  source: _bmad-output/initiative-conversations/tickets/epic-portable-conformance-oracle/tickets/story-freeze-the-conformance-assertion-inventory-tier-decisions-digest-and-approvals-plan.md:68
  priority: P0
  priorityBasis: inferred
- id: conversations--e9-s1--AC-2
  kind: exception
  exception: unlinked
  requirement: Given frozen source/result identities, when AC-9.1-02 through -04 run, then every assertion occurs once with exact justified tier and unchanged strength.
  source: _bmad-output/initiative-conversations/tickets/epic-portable-conformance-oracle/tickets/story-freeze-the-conformance-assertion-inventory-tier-decisions-digest-and-approvals-plan.md:69
  priority: P0
  priorityBasis: inferred
- id: conversations--e9-s1--AC-3
  kind: exception
  exception: unlinked
  requirement: Given denominator, approvals, public baseline, and protected evidence, when AC-9.1-05 through -08 run, then membership, genuine approvals, public shape, and v1 bytes verify.
  source: _bmad-output/initiative-conversations/tickets/epic-portable-conformance-oracle/tickets/story-freeze-the-conformance-assertion-inventory-tier-decisions-digest-and-approvals-plan.md:70
  priority: P0
  priorityBasis: inferred
- id: conversations--e9-s1--AC-4
  kind: exception
  exception: unlinked
  requirement: Given passing current scenario and fault receipts, when AC-9.1-09 runs, then the derived final record binds all required facts and reports `9/9/0/0/0/0`.
  source: _bmad-output/initiative-conversations/tickets/epic-portable-conformance-oracle/tickets/story-freeze-the-conformance-assertion-inventory-tier-decisions-digest-and-approvals-plan.md:71
  priority: P0
  priorityBasis: inferred
- id: conversations--e9-s2--AC-1
  kind: exception
  exception: unlinked
  requirement: Given approved scenarios, when AC01–05 run, then builds/dependencies, exact declarations, and migration proof pass.
  source: _bmad-output/initiative-conversations/tickets/epic-portable-conformance-oracle/tickets/story-make-the-portable-tier-structural-and-prove-complete-monotonic-tier-execution-plan.md:87
  priority: P0
  priorityBasis: inferred
- id: conversations--e9-s2--AC-2
  kind: exception
  exception: unlinked
  requirement: Given tier results, when AC06–09 run, then complete passing execution preserves the floor, distinguishes additions, and detects/restores every fault.
  source: _bmad-output/initiative-conversations/tickets/epic-portable-conformance-oracle/tickets/story-make-the-portable-tier-structural-and-prove-complete-monotonic-tier-execution-plan.md:88
  priority: P0
  priorityBasis: inferred
- id: conversations--e9-s2--AC-3
  kind: exception
  exception: unlinked
  requirement: Given compatible passing evidence, when AC10 runs, then the derived record binds all required facts and reports `10/10/0/0/0/0`.
  source: _bmad-output/initiative-conversations/tickets/epic-portable-conformance-oracle/tickets/story-make-the-portable-tier-structural-and-prove-complete-monotonic-tier-execution-plan.md:89
  priority: P0
  priorityBasis: inferred
- id: conversations--e9-s3--AC-1
  kind: exception
  exception: unlinked
  requirement: Given the composed services and installed package, when the authorized adopter retries create and append and polls the documented HTTP routes, then both reads reach Current
    within the deadline and the persisted conversation contains exactly one message.
  source: _bmad-output/initiative-conversations/tickets/epic-portable-conformance-oracle/tickets/story-prove-the-packaged-conversation-client-against-its-supported-host-plan.md:58
  priority: P0
  priorityBasis: inferred
- id: conversations--e9-s3--AC-2
  kind: exception
  exception: unlinked
  requirement: Given the same host and protected conversation, when a mismatched identity or a different tenant requests it, then the operation returns its hidden contract with no private
    data.
  source: _bmad-output/initiative-conversations/tickets/epic-portable-conformance-oracle/tickets/story-prove-the-packaged-conversation-client-against-its-supported-host-plan.md:59
  priority: P0
  priorityBasis: inferred
- id: conversations--e9-s3--AC-3
  kind: exception
  exception: unlinked
  requirement: Given a missing key, denied identity, unavailable dependency or changed intent on retry, when the API receives the request, then it preserves the appropriate public failure
    and adds no unauthorized or duplicate mutation.
  source: _bmad-output/initiative-conversations/tickets/epic-portable-conformance-oracle/tickets/story-prove-the-packaged-conversation-client-against-its-supported-host-plan.md:60
  priority: P0
  priorityBasis: inferred
- id: conversations--e9-s4--AC-1
  kind: exception
  exception: unlinked
  requirement: Given any v1 client call over a forward-only transport, when responses are decoded, then public `Contracts`/`Client` API snapshots and the 8-file client inventory remain
    unchanged and all I/O matrix contracts hold.
  source: _bmad-output/initiative-conversations/tickets/epic-portable-conformance-oracle/tickets/story-preserve-typed-client-errors-and-enforce-read-scope-consistently-plan.md:70
  priority: P0
  priorityBasis: inferred
- id: conversations--e9-s4--AC-2
  kind: exception
  exception: unlinked
  requirement: Given a full package-mapped Release build (`Hexalith.Conversations.slnx`), all 11 maintained `.NET` test projects (including `AppHost` boundary), `uv run --frozen pytest`,
    `tests/packaged-client-journey` unit tests, `validate-built-packages.py`, and `references/Hexalith.Builds/check.py`, when executed per `docs/runbooks/current-change-validation.md`,
    then every check passes with zero warnings, errors, failures, or skips.
  source: _bmad-output/initiative-conversations/tickets/epic-portable-conformance-oracle/tickets/story-preserve-typed-client-errors-and-enforce-read-scope-consistently-plan.md:71
  priority: P0
  priorityBasis: inferred
- id: conversations--e9-s5--AC-1
  kind: exception
  exception: unlinked
  requirement: Given an isolated consumer restored with NuGet.org Client 2.1.0 and locally packed newer candidate Contracts, when the consumer resolves and invokes a published client
    operation using the Contracts DTOs, then the operation executes, version discovery reports supported, and the verifier checks the source of each installed package.
  source: _bmad-output/initiative-conversations/tickets/epic-portable-conformance-oracle/tickets/story-bind-discovery-compatibility-to-shipped-package-versions-plan.md:82
  priority: P1
  priorityBasis: inferred
- id: conversations--e9-s5--AC-2
  kind: exception
  exception: unlinked
  requirement: Given frozen `Contracts`/`Client` snapshots and 8-file client inventory, when `PublicQueryCompatibilityTests`, `PublicContractShapeSnapshotGenerationTest`, `PublicClientApiSnapshotTest`,
    and `ContractPackageInventoryTest` run, then all pass with zero public CLR signature drift and the expected release-derived assembly and file versions.
  source: _bmad-output/initiative-conversations/tickets/epic-portable-conformance-oracle/tickets/story-bind-discovery-compatibility-to-shipped-package-versions-plan.md:83
  priority: P0
  priorityBasis: inferred
- id: conversations--e9-s5--AC-3
  kind: exception
  exception: unlinked
  requirement: Given independently packed `Contracts`/`Client` `.nupkg` artifacts installed in an isolated consumer with clean caches, when it evaluates all supported boundaries (`2.0.0`,
    `2.1.0`, `2.3.0`), deprecated (`1.0.0`, `1.6.0`), unsupported (`0.9.0`, `3.0.0`, pre-releases), and wire schema `"2"`, then `project.assets.json` proves local-feed provenance and
    every result matches policy.
  source: _bmad-output/initiative-conversations/tickets/epic-portable-conformance-oracle/tickets/story-bind-discovery-compatibility-to-shipped-package-versions-plan.md:84
  priority: P1
  priorityBasis: inferred
- id: conversations--e9-s5--AC-4
  kind: exception
  exception: unlinked
  requirement: Given a package-mapped Release build (`Hexalith.Conversations.slnx`), all maintained `.NET` test projects run individually (`HEXALITH_RUN_APPHOST_BOUNDARY_TESTS=true`
    for `AppHost.Tests`), `uv run --frozen pytest`, `python3 -m unittest discover -s tests/packaged-client-journey -v`, `scripts/validate-built-packages.py`, and `python3 references/Hexalith.Builds/check.py`,
    then all exit 0 with zero failures or skips.
  source: _bmad-output/initiative-conversations/tickets/epic-portable-conformance-oracle/tickets/story-bind-discovery-compatibility-to-shipped-package-versions-plan.md:85
  priority: P1
  priorityBasis: inferred
criterionLedger:
- id: conversations--e9-s1--AC-1
  localId: AC-1
  story: conversations--e9-s1
  name: Given approved bound inputs, when AC-9.1-01 runs, then the required disposition schema and deterministic pair verify.
  text: Given approved bound inputs, when AC-9.1-01 runs, then the required disposition schema and deterministic pair verify.
  source: _bmad-output/initiative-conversations/tickets/epic-portable-conformance-oracle/tickets/story-freeze-the-conformance-assertion-inventory-tier-decisions-digest-and-approvals-plan.md:68
  priority: P0
  priorityBasis: inferred
  declaredLinks: []
  validLinks: []
  invalidLinks: []
  exception: unlinked
- id: conversations--e9-s1--AC-2
  localId: AC-2
  story: conversations--e9-s1
  name: Given frozen source/result identities, when AC-9.1-02 through -04 run, then every assertion occurs once with exact justified tier and unchanged strength.
  text: Given frozen source/result identities, when AC-9.1-02 through -04 run, then every assertion occurs once with exact justified tier and unchanged strength.
  source: _bmad-output/initiative-conversations/tickets/epic-portable-conformance-oracle/tickets/story-freeze-the-conformance-assertion-inventory-tier-decisions-digest-and-approvals-plan.md:69
  priority: P0
  priorityBasis: inferred
  declaredLinks: []
  validLinks: []
  invalidLinks: []
  exception: unlinked
- id: conversations--e9-s1--AC-3
  localId: AC-3
  story: conversations--e9-s1
  name: Given denominator, approvals, public baseline, and protected evidence, when AC-9.1-05 through -08 run, then membership, genuine approvals, public shape, and v1 bytes verify.
  text: Given denominator, approvals, public baseline, and protected evidence, when AC-9.1-05 through -08 run, then membership, genuine approvals, public shape, and v1 bytes verify.
  source: _bmad-output/initiative-conversations/tickets/epic-portable-conformance-oracle/tickets/story-freeze-the-conformance-assertion-inventory-tier-decisions-digest-and-approvals-plan.md:70
  priority: P0
  priorityBasis: inferred
  declaredLinks: []
  validLinks: []
  invalidLinks: []
  exception: unlinked
- id: conversations--e9-s1--AC-4
  localId: AC-4
  story: conversations--e9-s1
  name: Given passing current scenario and fault receipts, when AC-9.1-09 runs, then the derived final record binds all required facts and reports `9/9/0/0/0/0`.
  text: Given passing current scenario and fault receipts, when AC-9.1-09 runs, then the derived final record binds all required facts and reports `9/9/0/0/0/0`.
  source: _bmad-output/initiative-conversations/tickets/epic-portable-conformance-oracle/tickets/story-freeze-the-conformance-assertion-inventory-tier-decisions-digest-and-approvals-plan.md:71
  priority: P0
  priorityBasis: inferred
  declaredLinks: []
  validLinks: []
  invalidLinks: []
  exception: unlinked
- id: conversations--e9-s2--AC-1
  localId: AC-1
  story: conversations--e9-s2
  name: Given approved scenarios, when AC01–05 run, then builds/dependencies, exact declarations, and migration proof pass.
  text: Given approved scenarios, when AC01–05 run, then builds/dependencies, exact declarations, and migration proof pass.
  source: _bmad-output/initiative-conversations/tickets/epic-portable-conformance-oracle/tickets/story-make-the-portable-tier-structural-and-prove-complete-monotonic-tier-execution-plan.md:87
  priority: P0
  priorityBasis: inferred
  declaredLinks: []
  validLinks: []
  invalidLinks: []
  exception: unlinked
- id: conversations--e9-s2--AC-2
  localId: AC-2
  story: conversations--e9-s2
  name: Given tier results, when AC06–09 run, then complete passing execution preserves the floor, distinguishes additions, and detects/restores every fault.
  text: Given tier results, when AC06–09 run, then complete passing execution preserves the floor, distinguishes additions, and detects/restores every fault.
  source: _bmad-output/initiative-conversations/tickets/epic-portable-conformance-oracle/tickets/story-make-the-portable-tier-structural-and-prove-complete-monotonic-tier-execution-plan.md:88
  priority: P0
  priorityBasis: inferred
  declaredLinks: []
  validLinks: []
  invalidLinks: []
  exception: unlinked
- id: conversations--e9-s2--AC-3
  localId: AC-3
  story: conversations--e9-s2
  name: Given compatible passing evidence, when AC10 runs, then the derived record binds all required facts and reports `10/10/0/0/0/0`.
  text: Given compatible passing evidence, when AC10 runs, then the derived record binds all required facts and reports `10/10/0/0/0/0`.
  source: _bmad-output/initiative-conversations/tickets/epic-portable-conformance-oracle/tickets/story-make-the-portable-tier-structural-and-prove-complete-monotonic-tier-execution-plan.md:89
  priority: P0
  priorityBasis: inferred
  declaredLinks: []
  validLinks: []
  invalidLinks: []
  exception: unlinked
- id: conversations--e9-s3--AC-1
  localId: AC-1
  story: conversations--e9-s3
  name: Given the composed services and installed package, when the authorized adopter retries create and append and polls the documented HTTP routes, then both reads reach Current within
    the deadline and the persisted conversation contains exactly one message.
  text: Given the composed services and installed package, when the authorized adopter retries create and append and polls the documented HTTP routes, then both reads reach Current within
    the deadline and the persisted conversation contains exactly one message.
  source: _bmad-output/initiative-conversations/tickets/epic-portable-conformance-oracle/tickets/story-prove-the-packaged-conversation-client-against-its-supported-host-plan.md:58
  priority: P0
  priorityBasis: inferred
  declaredLinks: []
  validLinks: []
  invalidLinks: []
  exception: unlinked
- id: conversations--e9-s3--AC-2
  localId: AC-2
  story: conversations--e9-s3
  name: Given the same host and protected conversation, when a mismatched identity or a different tenant requests it, then the operation returns its hidden contract with no private data.
  text: Given the same host and protected conversation, when a mismatched identity or a different tenant requests it, then the operation returns its hidden contract with no private data.
  source: _bmad-output/initiative-conversations/tickets/epic-portable-conformance-oracle/tickets/story-prove-the-packaged-conversation-client-against-its-supported-host-plan.md:59
  priority: P0
  priorityBasis: inferred
  declaredLinks: []
  validLinks: []
  invalidLinks: []
  exception: unlinked
- id: conversations--e9-s3--AC-3
  localId: AC-3
  story: conversations--e9-s3
  name: Given a missing key, denied identity, unavailable dependency or changed intent on retry, when the API receives the request, then it preserves the appropriate public failure and
    adds no unauthorized or duplicate mutation.
  text: Given a missing key, denied identity, unavailable dependency or changed intent on retry, when the API receives the request, then it preserves the appropriate public failure and
    adds no unauthorized or duplicate mutation.
  source: _bmad-output/initiative-conversations/tickets/epic-portable-conformance-oracle/tickets/story-prove-the-packaged-conversation-client-against-its-supported-host-plan.md:60
  priority: P0
  priorityBasis: inferred
  declaredLinks: []
  validLinks: []
  invalidLinks: []
  exception: unlinked
- id: conversations--e9-s4--AC-1
  localId: AC-1
  story: conversations--e9-s4
  name: Given any v1 client call over a forward-only transport, when responses are decoded, then public `Contracts`/`Client` API snapshots and the 8-file client inventory remain unchanged
    and all I/O matrix contracts hold.
  text: Given any v1 client call over a forward-only transport, when responses are decoded, then public `Contracts`/`Client` API snapshots and the 8-file client inventory remain unchanged
    and all I/O matrix contracts hold.
  source: _bmad-output/initiative-conversations/tickets/epic-portable-conformance-oracle/tickets/story-preserve-typed-client-errors-and-enforce-read-scope-consistently-plan.md:70
  priority: P0
  priorityBasis: inferred
  declaredLinks: []
  validLinks: []
  invalidLinks: []
  exception: unlinked
- id: conversations--e9-s4--AC-2
  localId: AC-2
  story: conversations--e9-s4
  name: Given a full package-mapped Release build (`Hexalith.Conversations.slnx`), all 11 maintained `.NET` test projects (including `AppHost` boundary), `uv run --frozen pytest`, `tests/packaged-client-journey`
    unit tests, `validate-built-packages.py`, and `references/Hexalith.Builds/check.py`, when executed per `docs/runbooks/current-change-validation.md`, then every check passes with
    zero warnings, errors, failures, or skips.
  text: Given a full package-mapped Release build (`Hexalith.Conversations.slnx`), all 11 maintained `.NET` test projects (including `AppHost` boundary), `uv run --frozen pytest`, `tests/packaged-client-journey`
    unit tests, `validate-built-packages.py`, and `references/Hexalith.Builds/check.py`, when executed per `docs/runbooks/current-change-validation.md`, then every check passes with
    zero warnings, errors, failures, or skips.
  source: _bmad-output/initiative-conversations/tickets/epic-portable-conformance-oracle/tickets/story-preserve-typed-client-errors-and-enforce-read-scope-consistently-plan.md:71
  priority: P0
  priorityBasis: inferred
  declaredLinks: []
  validLinks: []
  invalidLinks: []
  exception: unlinked
- id: conversations--e9-s5--AC-1
  localId: AC-1
  story: conversations--e9-s5
  name: Given an isolated consumer restored with NuGet.org Client 2.1.0 and locally packed newer candidate Contracts, when the consumer resolves and invokes a published client operation
    using the Contracts DTOs, then the operation executes, version discovery reports supported, and the verifier checks the source of each installed package.
  text: Given an isolated consumer restored with NuGet.org Client 2.1.0 and locally packed newer candidate Contracts, when the consumer resolves and invokes a published client operation
    using the Contracts DTOs, then the operation executes, version discovery reports supported, and the verifier checks the source of each installed package.
  source: _bmad-output/initiative-conversations/tickets/epic-portable-conformance-oracle/tickets/story-bind-discovery-compatibility-to-shipped-package-versions-plan.md:82
  priority: P1
  priorityBasis: inferred
  declaredLinks: []
  validLinks: []
  invalidLinks: []
  exception: unlinked
- id: conversations--e9-s5--AC-2
  localId: AC-2
  story: conversations--e9-s5
  name: Given frozen `Contracts`/`Client` snapshots and 8-file client inventory, when `PublicQueryCompatibilityTests`, `PublicContractShapeSnapshotGenerationTest`, `PublicClientApiSnapshotTest`,
    and `ContractPackageInventoryTest` run, then all pass with zero public CLR signature drift and the expected release-derived assembly and file versions.
  text: Given frozen `Contracts`/`Client` snapshots and 8-file client inventory, when `PublicQueryCompatibilityTests`, `PublicContractShapeSnapshotGenerationTest`, `PublicClientApiSnapshotTest`,
    and `ContractPackageInventoryTest` run, then all pass with zero public CLR signature drift and the expected release-derived assembly and file versions.
  source: _bmad-output/initiative-conversations/tickets/epic-portable-conformance-oracle/tickets/story-bind-discovery-compatibility-to-shipped-package-versions-plan.md:83
  priority: P0
  priorityBasis: inferred
  declaredLinks: []
  validLinks: []
  invalidLinks: []
  exception: unlinked
- id: conversations--e9-s5--AC-3
  localId: AC-3
  story: conversations--e9-s5
  name: Given independently packed `Contracts`/`Client` `.nupkg` artifacts installed in an isolated consumer with clean caches, when it evaluates all supported boundaries (`2.0.0`, `2.1.0`,
    `2.3.0`), deprecated (`1.0.0`, `1.6.0`), unsupported (`0.9.0`, `3.0.0`, pre-releases), and wire schema `"2"`, then `project.assets.json` proves local-feed provenance and every result
    matches policy.
  text: Given independently packed `Contracts`/`Client` `.nupkg` artifacts installed in an isolated consumer with clean caches, when it evaluates all supported boundaries (`2.0.0`, `2.1.0`,
    `2.3.0`), deprecated (`1.0.0`, `1.6.0`), unsupported (`0.9.0`, `3.0.0`, pre-releases), and wire schema `"2"`, then `project.assets.json` proves local-feed provenance and every result
    matches policy.
  source: _bmad-output/initiative-conversations/tickets/epic-portable-conformance-oracle/tickets/story-bind-discovery-compatibility-to-shipped-package-versions-plan.md:84
  priority: P1
  priorityBasis: inferred
  declaredLinks: []
  validLinks: []
  invalidLinks: []
  exception: unlinked
- id: conversations--e9-s5--AC-4
  localId: AC-4
  story: conversations--e9-s5
  name: Given a package-mapped Release build (`Hexalith.Conversations.slnx`), all maintained `.NET` test projects run individually (`HEXALITH_RUN_APPHOST_BOUNDARY_TESTS=true` for `AppHost.Tests`),
    `uv run --frozen pytest`, `python3 -m unittest discover -s tests/packaged-client-journey -v`, `scripts/validate-built-packages.py`, and `python3 references/Hexalith.Builds/check.py`,
    then all exit 0 with zero failures or skips.
  text: Given a package-mapped Release build (`Hexalith.Conversations.slnx`), all maintained `.NET` test projects run individually (`HEXALITH_RUN_APPHOST_BOUNDARY_TESTS=true` for `AppHost.Tests`),
    `uv run --frozen pytest`, `python3 -m unittest discover -s tests/packaged-client-journey -v`, `scripts/validate-built-packages.py`, and `python3 references/Hexalith.Builds/check.py`,
    then all exit 0 with zero failures or skips.
  source: _bmad-output/initiative-conversations/tickets/epic-portable-conformance-oracle/tickets/story-bind-discovery-compatibility-to-shipped-package-versions-plan.md:85
  priority: P1
  priorityBasis: inferred
  declaredLinks: []
  validLinks: []
  invalidLinks: []
  exception: unlinked
collectionStatus: COLLECTED
sourceSha: d00e628fe47d0b02aa6531e7db7a70c897752cde
---
# Epic 9 · Portable Conformance Oracle

**A-1 audit · 17 December 2026**

**A-1 remains open (FAIL).** All 109 missing cases were portable. Of these, **1** has an equivalent assertion in another test project, **13** have outstanding test obligations across six groups, and **95** are candidates for retiring historical checks from routine execution. **Zero documented retirements** were found for these IDs. All 109 still need a disposition. No accepted record, tests, CI files or approvals were changed.

[Grouped findings](#grouped-traceability-matrix) · [Case index](#case-index) · [Filterable CSV](missing-cases-epic-conversations--e9.csv)

## Review decision

On 17 December 2026 the requester replied “approve” to the review. This records acceptance of the grouped recommendations and remediation plan for the 109 cases. The reply did not specify a Quality / CI role or grant a waiver. The 95 proposed retirements and the cross-project mapping remain pending Quality / CI disposition. The 13 cases with test gaps still require evidence. A-1 remains open.

The reviewed [case index](missing-cases-epic-conversations--e9.csv) has SHA-256 `ef210c08e56f35a4e8918fe3d46b4fac8024a117def5e6ebc7517f7269faefd5`.

## Smallest remediation plan

1. **Quality / CI reviews one explicit list.** Use the case index below as a proposal. For each old ID record the old tier, retained obligation, exact successor or retirement rationale, scope, decision reference and owner. Approve identical groups together while enumerating their IDs. Keep undecided and rejected entries blocking. For E1 require a reviewed move and passing TestSupport result or run the same assertion in portable. For H01–H13 retain the archived evidence. If a checked behavior is still required, preserve it in a focused test. Epic R1 requires plumbing-only justification for removal. Escalate any broader change of scope to the requirement owner.
2. **Implement one comparison of both tiers for G1 and G2.** Derive a reviewed current inventory from the accepted floor and an append-only list of decisions. Compare evaluated compilation and the two fresh, unfiltered Release result sets to that inventory. Require each retained case exactly once, passed in the approved tier. Check reviewed suite membership and internal coupling. Report additions separately and admit reviewed additions without resetting the baseline. Bind receipts to the revision, assembly and test definitions. Use one-to-one case mapping unless a reviewed consolidation demonstrates every obligation. Check for stale, duplicate, malformed and orphaned decisions. Reuse the audit logic, including theory-name handling, with stable identities for ambiguous labels.
3. **Extend existing tests for the remaining gaps.** Reuse the projection integration scenarios for G3, the portable snapshot and round-trip tests for G4/G5 and one signed-source check for G6. Keep historical receipt checks in evidence review. Request routine product membership validation through the Hexalith.CiCd owner. Keep workflow text, story records and agent tooling out of module CI. The old verifier is absent at HEAD. Use a current mode that reads actual project and execution data. Preserve candidate replay at `af51d8f`.
4. **Prove closure.** Before decisions, this tree should fail with 109 unresolved IDs. After approved dispositions and passing successors, require zero unexplained differences on a clean mapped Release restore and run. Removing the CoreFixture link must then flag exactly nine additional IDs. Exercise duplicate, unreviewed move, skip/fail, stale results and a reviewed addition. Verify a missing successor still fails. Never encode the present 109 as an exclusion list.

The count of 13 gaps assumes the 95 proposed retirements are accepted. It counts original cases with residual obligations. Multiple cases can share one test. Each disposition needs Quality / CI review. No release decision is implied.

The formal basis is Epic 9 R1 and R2 (lines 31–32), retrospective F-1/F-2 and A-1 (25–26, 76), and the accepted Story 9.2 execution ledgers. Confidence in the expected membership is high. The historical record defines the floor. The current two-tier results measure survival. This review concerns A-1 only. The legacy assessment in `_bmad-output/test-artifacts/nfr-assessment.md` supplies no case-level credit. No scoped test design was found.

## Reconciliation

| Tier | Accepted cases | Still passing once in tier | Missing | Additional distinct names | Current passed rows |
|---|---:|---:|---:|---:|---:|
| Portable | 325 | 216 | 109 | 92 | 309 |
| Module-internal | 90 | 90 | 0 | 1 | 91 |
| Both | 415 | 306 | 109 | 93 | 400 |

I matched `docs/release-evidence/story-9.2-final-record-v2.json` at `af51d8f3c34dfe5680aef18e1735764980372f0e` to the SHA-256-bound `conformance-oracle-tiering-disposition-v2.json` executed rows and PASS subjects of AC-9.2-06/07. The floor is 415 expanded cases across 401 active methods. The three extra execution controls, 51 historical exclusions and later additions do not offset a missing case. The results in `.artifacts/epic-9-conformance/current-tree.json` match both TRX digests and HEAD `d00e628fe47d0b02aa6531e7db7a70c897752cde`. The current two-tier xUnit results give **306/415 (73.7%)** exact survival. The 306 matches establish identity and outcome only. This audit did not reassess their assertion strength. No approved identity was duplicated, moved or non-passing. All 109 missing entries are distinct facts.

The 94 additional result rows have 93 distinct display names. Two portable `LegacyParameterNormalizationShouldRefuseOtherAssemblyIdentities` inputs share a truncated label (PublicContractShapeSnapshotGenerationTest.cs, lines 447–450). Match full arguments or stable test IDs for new theories. The audit normalizes escaped quotes only for known method/case pairs. Do not deduplicate approved executions.

**Coverage heuristics.** These are unit, component and evidence checks. No independent live manifest, UI journey or endpoint is required to count A-1 membership. The supplied missing-link experiment tests omission. Duplicate and move probes are synthetic. Neither receipt establishes an enforced routine gate.

## Evidence and decision boundaries

- **Scope.** `_bmad-output/initiative-conversations/tickets/epic-portable-conformance-oracle/epic-portable-conformance-oracle-retrospective.md:25–27,76` asks for a monotonic current check. Its companion epic at lines 31–32 requires preservation and explicit removal justification. Architecture lines 122–146 in `_bmad-output/initiative-conversations/architecture-conversations/architecture-conversations.md` distinguish portable and Server-bound tests. A namespace or a source path does not assign a tier.
- **Approval.** All 109 rows carry the original tier approval `QO-9.1-TIERING-2026-10-07-R2` (`conformance-oracle-tiering-approvals-v2.json:2814–2816`). The accepted JSON at lines 3112–3128 and 3210–3221 binds the executed floor and v7 approval. Under `docs/release-evidence/`, `conformance-oracle-tiering-migration-approval-v7.json:3–25` binds a specific proposal. `conformance-oracle-tiering-migration-review-v7.md:20` retains all 415 cases. Commit `28bc212f` retired the fixed rc.2 comparison from routine CI. Commit `5cf5735e` retired the Story 9.2 live freeze controls and verifier steps. Neither identifies these 109 for removal. `public-contract-shape-bounded-read-v4-review.json:14–19` limits approval to five descriptors. `docs/runbooks/current-change-validation.md:35–42,200–234` scopes historical checks. Those decisions supply context only. No case-specific retirement approval was located.
- **Change.** `git diff ebf0f5f0^ ebf0f5f0 -- tests` shows 103 of these cases in 12 deleted source files. It removed five methods from ReleaseBaselineValidationTest and replaced one disk round trip with an in-memory check. All 109 methods existed in the first parent `c658641f`. Portable project lines 45 and 47 still link the two edited files. The commit message and diff do not grant retirement authority. The historical `_bmad/scripts/verify_conformance_tiering.py` left the tree in `4ab90cf6`. The current custom action at `.github/actions/after-unit-tests/action.yml:1–26` handles packages and compatibility. It supplies no joint case comparison.
- **Fault evidence.** `.artifacts/epic-9-conformance/audit-membership.py:20–105` is a local audit. In the portable and internal project files, line 31 links and removes CoreFixtureContentSafetyTest respectively. `missing-link.diff`, `missing-link.json:1–32` and `fault-summary.json` in the same directory show a real 309 → 300 portable result drop with 300 passing, 91 internal passes and 109 → 118 missing. The nine additional cases are outside this review. The duplicate and move checks used synthetic results. No test suite was rerun for this evidence review.

### What the current checks establish

Paths below are relative to the project root. Bare conformance filenames are under `tests/Hexalith.Conversations.Conformance.Tests/`. PortableCompileSurfaceValidationTest is under `tests/Hexalith.Conversations.Conformance.Portable.Tests/`. Tests outside the two supplied TRX files are source evidence only.

| Key | Current evidence and limit |
|---|---|
| B | `ReleaseBaselineValidationTest.cs:30–40,45–56,74–83` validates v1 metadata and count against its payload and the v4 count against live exports and payload. The successor `CurrentSnapshotTypeCountMatchesItsPayloadAndLiveSurface` omits the v1 release-baseline pointer check. |
| S | `PublicContractShapeSnapshotGenerationTest.cs:100–113,117–145,259–282,294–312` compares current shape to v4, restricts additions and pins earlier API files. It does not inspect the Story 5.1 diff artifact. |
| H | `tests/Hexalith.Conversations.Contracts.Tests/Documentation/MinimalModuleAuthoringCostBaselineValidationTest.cs:314–333` pins the Consume/Promote/Keep, SM-2 and OQ-2 files. Those JSON digests matched in this review. A file hash detects byte drift without independently exercising the derivation or its inputs. |
| M | `tests/Hexalith.Conversations.TestSupport.Tests/EvidenceManifestTests.cs:13–44,48–77,81–113` tests path, output and hash faults on fixtures. The method `SignablePayloadShouldBeRecomputed` at line 81 and lines 105–113 use the real attestation. `tests/Hexalith.Conversations.TestSupport/EvidenceManifest.cs:59–65` implements declared order, tab separation, LF and UTF-8 SHA-256. Only the payload assertion earns E1. |
| P | `tests/Hexalith.Conversations.IntegrationTests/Projections/ConversationProjectionGatewayDispatchLiveTests.cs:52–143,149–190` checks immediate delivery, coordinator logs, Dapr Redis, persisted detail/index and duplicate convergence. In that directory `ConversationProjectionReadStorePopulationLiveTests.cs:59–103,107–172` checks seeded in-memory keys and replay. `tests/Hexalith.Conversations.Server.Tests/Projections/ConversationAsyncProjectionHandlerTest.cs:34,62,107,247,262–281` covers append, duplicate, retry, outage and cross-tenant failure. Internal `DerivedProjectionKeyConformanceTest.cs:52–73` checks key formats and isolation. None checks the complete historical evidence bundle. |

### Direct checks on the supplied revision

These measurements distinguish missing enforcement from actual drift.

- **G1/G2.** The 14 suite names in both TRX files together match the v1 baseline and the 14 suite files match the Story 5.2 ledger. All six governance pairing safety-net cases passed. The Server import scan in old case 85 now finds **14 files against 13 recorded** in `removed-test-justification-ledger-reconciliation-v1.json:473`. The extra file is `DerivedProjectionKeyConformanceTest.cs:11`, which imports Server.Projections. Its result is module-internal. Review and record the reason for this added dependency. Its placement agrees with the tier boundary.
- **G3.** Old case 68 recorded zero cross-tenant writes and current detail and list after full replay (parent lines 144–160). The current handler test at lines 273–281 requires a single barrier and no rich read model. The replay test at lines 157–164 expects a current detail and a rebuilding list. Treat those distinctions as review items. A changed assertion alone does not establish a product regression.
- **G4/G6.** All 12 protected artifacts in `story-9.2-final-record-v2.json:3221` match their hashes. The v1 pointer and payload agree at 196, and v4 header and payload at 225. In `success-metric-report-and-attestation-v1.json:32`, all 32 source hashes match Git blobs at signed commit `c6670fac7347ecd7240f7bab7e5e23147c8dfc65`. The declared-order digest matches. At HEAD, 18 original paths are absent and `docs/domain-module-authoring-template.md` differs. Preserve the signed commit as the lookup root. Review relocations separately and avoid expanding a blanket exception. The historical allowlist changed between the accepted candidate and deletion parent.

## Grouped traceability matrix

The numbers refer to the 1-based order of `failures.missing`. Use the [case-level CSV](missing-cases-epic-conversations--e9.csv) for the exact ID, both source revisions, audit and accepted JSON lines, change, disposition and next action. All evidence keys refer to the table above.

### Test gaps · 13 cases

| Group | Cases | Count | Evidence and recommendation |
|---|---|---:|---|
| **G1** Inventory and fault coverage | 60, 73, 79 | 3 | The supplied audit detects some receipt faults. It has no routine enrollment here. Compare baseline suite names to both compiled tiers and results, require the original 14 plus reviewed additions, and test missing, repeated, wrong-tier, stale and altered records. For 60 retain exact fault codes or obtain separate approval for obsolete rc.2 receipt rules. For 79 bind the original Story 5.1 counts separately from current counts. |
| **G2** Removal and dependency accountability | 78, 85 | 2 | GovernanceAuditPairingSafetyNetConformanceTest.cs:62,98 and PortableCompileSurfaceValidationTest.cs:13–19 cover behavior and portable dependencies. The internal project still references Server at line 12. None requires owned removal reasons, protected replacement presence or an exact justified residual Server import set. Compare the change ledger to actual removals, replacement results and internal imports. Refuse an unowned deletion or unexplained coupling change. |
| **G3** Projection proof | 66, 68 | 2 | P covers much of the behavior outside the two tiers. Bind fresh passing results to the actual coordinator, store, keys, bounded failure and replay outcomes. Reject skipped or mismatched scenarios. Explicitly review the changed list and barrier semantics before crediting equivalence. Archive the old receipt format only with separate approval. |
| **G4** Baseline pointer | 74 | 1 | B and S cover the live count and payload. Restore the missing relationship by checking the v1 pointer filename, assembly, existence and 196-type count against the v1 snapshot. Keep the v4 live comparison separate. A wrong pointer with unchanged snapshot bytes must fail. |
| **G5** Fixture on disk | 77 | 1 | ReleaseConformanceArtifactGenerationTest.cs:185–192 now uses `FixtureArtifactRoundTripsInMemory` to validate a serialized string in memory. Add a private temporary file write/read to the existing test and validate the reread bytes. If delivery at the original fixture path remains contractual, also verify the committed fixture read-only. Retiring that path obligation requires Quality / CI approval. |
| **G6** Signed sources | 97, 101–103 | 4 | M proves a digest calculation on listed values. tests/Hexalith.Conversations.TestSupport.Tests/BoundaryAssertionsTests.cs:131–165 protects Story 10.1 with an empty list, a different scope. It cannot detect a substituted signed decision or verify every historical source blob. Use one read-only release-evidence test against the pinned source commit, report and decision hashes. Exercise an altered digest, escaping path, nonregular blob and unauthorized supersession. Keep this check outside routine module CI. |

### Equivalent assertion · 1 case requiring a reviewed mapping

| Group | Cases | Count | Evidence and recommendation |
|---|---|---:|---|
| **E1** Equivalent assertion outside both tiers | 96 | 1 | The existing `EvidenceManifestTests.SignablePayloadShouldBeRecomputed` (M) reads the actual v1 report, rebuilds the exact declared-order payload and asserts equality. The independent digest recomputation also matched. No new hashing test is needed. Require a reviewed cross-project mapping and current passing receipt, or share the assertion with a portable fact. The two TRX files contain no TestSupport execution. |

### Proposed historical retirements · 95 cases awaiting Quality / CI approval

| Group | Cases | Count | Evidence and recommendation |
|---|---|---:|---|
| **H01** At-risk register | 1–13 | 13 | Story 1.3 and the 2.x/3.3 dispositions describe a closed migration. The accepted protectedArtifacts list pins at-risk-test-register-v1.json. GovernanceAuditPairingSafetyNetConformanceTest.cs:62,98 still exercises pairing and failure, without validating register entries or serialization. Archive the generator and its acceptance checks only if Quality accepts the frozen register. Keep live removal accountability in G2. |
| **H02** Classification process | 14–30 | 17 | classification-change-procedure-v1.json and its guide govern a historical inventory. H pins the target inventory alone. No current schema, example-fold, safety or guide verifier was located. Retire only the version-specific procedure checks after confirming the log is closed. Otherwise run the listed checks when the procedure changes. |
| **H03** Inventory and LOC | 31–46 | 16 | H guards identical v1 JSON bytes and the 13,289 LOC total. It does not rerun derivation, resolve globs, check Markdown or validate the Story 6.2 supplement. Archive these calculations against the measured source. For 39 and 46 require explicit acceptance that live path ownership and consumed-path checks can end, or keep those two checks on inventory changes. |
| **H04** Final comparison | 47–50 | 4 | S protects the current Contracts surface. The five-member approval concerns the v4 API. Neither validates final-conformance-contract-diff-v1.json, its path policy or the 365-case Story 5.1 report. Retain the report for historical replay and retire its fixed-count checks only by decision. |
| **H05** OQ-2 decision | 51–54 | 4 | H pins the decision JSON and the SM-2 source. The same test class at lines 153–176 recomputes earlier estimate reductions. Neither rechecks all six bindings, approval text or both decision rules. Archive these point-in-time calculations with the approved decision. |
| **H06** Blind-spot report | 55–59 | 5 | LiveTenantFailClosedOracleCharacterizationTest.cs:98,122,187 tests present denial behavior. It cannot verify oracle-blind-spot-analysis-v1.json, its header or the writer. Archive the Story 1.2 experiment and generator while retaining behavior tests. |
| **H07** Frozen manifest | 61–63 | 3 | ConformanceManifestValidationTest.cs:31,39,110 covers the v1 fixture, not the rc.2 preservation manifest. The detached v3 approval covers manifest bytes. Commit 28bc212f concerns the fixed comparison. Archive the old projections and denominators without authorizing removal of G1 fault protection. |
| **H08** Population receipts | 64–65, 67, 69–70 | 5 | P exercises projection behavior. It does not check the Story 6.2 status, proof JSON/Markdown, XML receipts, provenance or promotion pins. Archive the candidate-specific checks with projection-read-store-population-proof-v2.json subject to G3 and signed evidence verification. |
| **H09** Performance history | 71, 87–89 | 4 | tests/Hexalith.Conversations.IntegrationTests/Performance/SmC2HotPathBenchmark.cs:61,72–87 checks workload semantics and collects samples. It does not compare the historical graph, Git overlay, paired p95 results or disclosure. Archive these v1 comparisons against their original environment. Retain any still-required comparison in the performance review. |
| **H10** Baseline metadata | 72, 75–76 | 3 | B reads snapshots. It never parses release-baseline-v1.json. The accepted digest still matches the frozen file. Archive the fixed metadata and classification checks only with approval. Preserve actual suite continuity and snapshot linkage in G1 and G4. |
| **H11** Removal ledger history | 80–84, 86 | 6 | The accepted digest binds removed-test-justification-ledger-reconciliation-v1.json. M exercises generic file/path rejection on fixtures. Neither checks the historic joins, textual fields or links. Archive the Story 5.2 reconciliation after the live removal and coupling protections in G2 are accounted for. |
| **H12** Attestation history | 90–95, 98–100 | 9 | H and M cover selected inputs and the payload algorithm. They do not reconcile the v1 report to its PRD, diff, original pending state, risk statements or metric rows. Archive those point-in-time assertions with the original report. Keep G6 integrity checks. |
| **H13** UX archive | 104–109 | 6 | The old UxPreservationDispositionValidationTest.cs:27–60 invoked a historical verifier. Current browser checks described in docs/runbooks/current-change-validation.md:135–165 concern the running UI. They cannot validate the frozen disposition. Archive the generator, inputs and no-production-change decision for replay. |

## Case index

Every case below has the exact prefix `Hexalith.Conversations.Conformance.Tests.` followed by the class heading, a dot and the method shown. All were portable PASS entries in AC-9.2-06. Each ledger suffix is unique. The source column gives method lines in `af51d8f` and then `ebf0f5f0^` under `tests/Hexalith.Conversations.Conformance.Tests/<class>.cs`. The latter revision is immediately before removal. H always means **proposed retirement pending Quality / CI**, G requires a test and E requires a reviewed mapping.

### AtRiskTestRegisterGenerationTest

| No. | Ledger | Group | Method | What it proved | Source lines, accepted / parent |
|---:|---|---|---|---|---|
| 1 | `AC-9.2-06#0136` | H01 | `EveryReExpressionShouldBeGreenAndAnchored` | Green re-expressions named a file and public surface, retargets had owners, and carry-forwards had dispositions. | 86-105 / 88-107 |
| 2 | `AC-9.2-06#0144` | H01 | `EveryRetireOrRetargetEntryShouldNameItsOwningStory` | Retire/retarget rows named owners, re-expressions named replacements and all entries claimed baseline green. | 63-83 / 65-85 |
| 3 | `AC-9.2-06#0138` | H01 | `EveryStory21StructuralDispositionShouldBeAnchoredAndGreen` | Story 2.1 had nonempty green dispositions with subject, change, acceptance criterion and owner. | 108-122 / 110-124 |
| 4 | `AC-9.2-06#0141` | H01 | `EveryStory22StructuralDispositionShouldBeAnchoredAndGreen` | Story 2.2 had nonempty green dispositions with subject, change, acceptance criterion and owner. | 125-139 / 127-141 |
| 5 | `AC-9.2-06#0133` | H01 | `EveryStory23StructuralDispositionShouldBeAnchoredAndGreen` | Story 2.3 had nonempty green dispositions with subject, change, acceptance criterion and owner. | 142-156 / 144-158 |
| 6 | `AC-9.2-06#0139` | H01 | `EveryStory24StructuralDispositionShouldBeAnchoredAndGreen` | Story 2.4 had nonempty green dispositions with subject, change, acceptance criterion and owner. | 159-173 / 161-175 |
| 7 | `AC-9.2-06#0142` | H01 | `EveryStory25StructuralDispositionShouldBeAnchoredAndGreen` | Story 2.5 had nonempty green dispositions with subject, change, acceptance criterion and owner. | 176-190 / 178-192 |
| 8 | `AC-9.2-06#0143` | H01 | `EveryStory26StructuralDispositionShouldBeAnchoredAndGreen` | Story 2.6 had nonempty green dispositions with subject, change, acceptance criterion and owner. | 193-207 / 195-209 |
| 9 | `AC-9.2-06#0137` | H01 | `EveryStory27StructuralDispositionShouldBeAnchoredAndGreen` | Story 2.7 had nonempty green dispositions with subject, change, acceptance criterion and owner. | 210-224 / 212-226 |
| 10 | `AC-9.2-06#0135` | H01 | `EveryStory33StructuralDispositionShouldBeAnchoredAndGreen` | Story 3.3 had nonempty green dispositions with subject, change, acceptance criterion and owner. | 227-241 / 229-243 |
| 11 | `AC-9.2-06#0132` | H01 | `GenerateAndSaveAtRiskTestRegisterFile` | Writing and reading the register preserved count, baseline and exact reserialized JSON. | 270-290 / 272-292 |
| 12 | `AC-9.2-06#0134` | H01 | `RegisterShouldBeContentSafe` | Generated register excluded the listed infrastructure, poison and machine-path fragments. | 244-267 / 246-269 |
| 13 | `AC-9.2-06#0140` | H01 | `RegisterShouldEnumerateEveryAtRiskTestDeterministically` | Two serialized builds agreed and tests, re-expressions and carry-forwards were nonempty. | 50-60 / 52-62 |

### ClassificationChangeProcedureValidationTest

| No. | Ledger | Group | Method | What it proved | Source lines, accepted / parent |
|---:|---|---|---|---|---|
| 14 | `AC-9.2-06#0055` | H02 | `BothProcedureArtifactsAndTheGovernedInventoryShouldBeCommitted` | Procedure JSON, nonempty Markdown and the governed inventory existed on disk. | 80-90 / 82-92 |
| 15 | `AC-9.2-06#0065` | H02 | `ChangeLogEntrySchemaShouldDefineBothEntryTypes` | Challenge and reclassification schemas required their respective fields and vocabulary. | 97-119 / 99-121 |
| 16 | `AC-9.2-06#0056` | H02 | `CommittedProcedureShouldBeAcceptedAndDeclareGovernance` | The v1 procedure was accepted, dated and declared the expected governance and target. | 66-77 / 68-79 |
| 17 | `AC-9.2-06#0060` | H02 | `CommittedProcedureShouldPassScopedContentSafetyScan` | Procedure JSON and Markdown omitted the scoped forbidden fragments. | 266-279 / 268-281 |
| 18 | `AC-9.2-06#0058` | H02 | `EntryTemplateShouldProvideCopyPasteableShapesForBothTypes` | Both entry templates included the required schema fields. | 408-423 / 410-425 |
| 19 | `AC-9.2-06#0057` | H02 | `EveryEntryShouldTargetARealInventoryAreaId` | Example and real log area IDs resolved to inventory areas. | 158-173 / 160-175 |
| 20 | `AC-9.2-06#0059` | H02 | `EveryRealReclassificationEntryShouldBeAppliedToTheLiveClassification` | Each real reclassification agreed with the live area classification. | 374-392 / 376-394 |
| 21 | `AC-9.2-06#0063` | H02 | `EveryReclassifiedChallengeShouldHaveAMatchingReclassificationEntry` | Each challenge resolved by reclassification had a corresponding same-area change. | 351-368 / 353-370 |
| 22 | `AC-9.2-06#0061` | H02 | `EveryWorkedExampleShouldConformToItsTypeSchema` | Example flags and fields matched the applicable entry schema. | 138-151 / 140-153 |
| 23 | `AC-9.2-06#0068` | H02 | `FoldingEachReclassificationExampleShouldPreserveFr2InvariantAndRecomputePlumbing` | Folding examples preserved FR-2 classification and LOC math, including deliberate OQ-3 boundary changes. | 180-239 / 182-241 |
| 24 | `AC-9.2-06#0062` | H02 | `GovernedInventoryShouldBackReferenceStoryOneFiveForBidirectionalDiscoverability` | The inventory versioning text pointed back to Story 1.5. | 398-403 / 400-405 |
| 25 | `AC-9.2-06#0054` | H02 | `InventoryChangeLogShouldBeAnArrayAndEveryRealEntryShouldConform` | The real change log was an array of schema-conforming entries. | 246-259 / 248-261 |
| 26 | `AC-9.2-06#0069` | H02 | `ProcedureMarkdownShouldDocumentTheFiveStepProcedureAndCanonicalLog` | The guide described five steps, the canonical log and required procedure terms. | 428-445 / 430-447 |
| 27 | `AC-9.2-06#0053` | H02 | `ProcedureRecordedBaselineShouldMatchTheGovernedInventory` | The procedure matched inventory baseline commit, plumbing LOC and source LOC. | 313-327 / 315-329 |
| 28 | `AC-9.2-06#0067` | H02 | `ReclassificationEntriesShouldNotOverrideApproxLocOrPaths` | Reclassification rows could change neither paths nor approximate LOC. | 333-345 / 335-347 |
| 29 | `AC-9.2-06#0064` | H02 | `WorkedExampleEntriesShouldNotLeakIntoTheRealInventoryChangeLog` | Example IDs were absent from the log and the procedure declared the examples unapplied. | 292-307 / 294-309 |
| 30 | `AC-9.2-06#0066` | H02 | `WorkedExamplesShouldIncludeAnUpheldChallengeAndAReclassification` | Examples covered both an upheld challenge and a reclassification. | 126-135 / 128-137 |

### ConsumePromoteKeepInventoryValidationTest

| No. | Ledger | Group | Method | What it proved | Source lines, accepted / parent |
|---:|---|---|---|---|---|
| 31 | `AC-9.2-06#0122` | H03 | `AddendumFirstPassShouldBeExplicitlyConfirmedOrCorrected` | The addendum verdict was confirmed or corrected with a reason for correction. | 330-345 / 332-347 |
| 32 | `AC-9.2-06#0113` | H03 | `BothJsonAndMarkdownSiblingArtifactsShouldBeCommitted` | Inventory JSON and its Markdown companion existed and the latter was nonempty. | 198-208 / 200-210 |
| 33 | `AC-9.2-06#0124` | H03 | `CommittedInventoryShouldBeAcceptedAndDeclareFr2Governance` | The accepted, versioned inventory declared its baseline and FR-2 governance. | 58-73 / 60-75 |
| 34 | `AC-9.2-06#0110` | H03 | `CommittedInventoryShouldPassScopedContentSafetyScan` | The inventory JSON excluded the scoped forbidden fragments. | 179-189 / 181-191 |
| 35 | `AC-9.2-06#0112` | H03 | `ConsumePromoteCrossReferencesShouldUseWellFormedFrAndStoryIdentifiers` | Consume/Promote references used valid FR and story identifier formats. | 369-388 / 371-390 |
| 36 | `AC-9.2-06#0120` | H03 | `EveryAreaShouldAppearExactlyOnceWithASingleValidClassification` | Each area ID was unique, nonempty and assigned one allowed classification. | 76-93 / 78-95 |
| 37 | `AC-9.2-06#0114` | H03 | `EveryConsumeOrPromoteEntryShouldNameItsCapabilityFrAndOwningStory` | Consume/Promote rows identified target capability, FR and owning story. | 96-122 / 98-124 |
| 38 | `AC-9.2-06#0123` | H03 | `InventoryShouldRecordVersioningConventionAndLeaveOpenQuestionsOpen` | Versioning was recorded and the designated open questions stayed open. | 348-366 / 350-368 |
| 39 | `AC-9.2-06#0118` | H03 | `NoSourceFileShouldBeDoubleCountedAcrossAreas` | Expanding area paths avoided duplicate file attribution and required evidence for consumed paths. | 224-271 / 226-273 |
| 40 | `AC-9.2-06#0111` | H03 | `PerAreaLocShouldReconcileToTheRecordedSourceTotal` | Area LOC added to the recorded source total. | 141-156 / 143-158 |
| 41 | `AC-9.2-06#0116` | H03 | `PlumbingBaselineShouldEqualConsumePlusPromoteLoc` | Consume plus Promote LOC equaled baseline plumbing LOC. | 159-176 / 161-178 |
| 42 | `AC-9.2-06#0115` | H03 | `PlumbingDerivationRowsShouldEnumerateExactlyTheConsumeAndPromoteAreas` | Derivation rows matched precisely the Consume and Promote areas and their values. | 316-327 / 318-329 |
| 43 | `AC-9.2-06#0125` | H03 | `PromoteLaterCandidatesShouldBeKeptNowNotPromoted` | Deferred promotion candidates remained Keep. | 125-138 / 127-140 |
| 44 | `AC-9.2-06#0121` | H03 | `ReconciliationPerClassificationSubtotalsShouldBeConsistent` | Per-class totals reconciled with area sums and the source total. | 274-297 / 276-299 |
| 45 | `AC-9.2-06#0119` | H03 | `RecordedPlumbingPercentageShouldMatchTheComputedRatio` | Plumbing percentage matched 100 × plumbing LOC / source LOC within 0.05. | 300-313 / 302-315 |
| 46 | `AC-9.2-06#0117` | H03 | `Story62DispositionShouldPreserveSignedV1AndReproduceTheConsumedPath` | One upheld ServiceDefaults consumption entry identified the greenfield area and original path. | 211-221 / 213-223 |

### FinalConformanceContractDiffEvidenceValidationTest

| No. | Ledger | Group | Method | What it proved | Source lines, accepted / parent |
|---:|---|---|---|---|---|
| 47 | `AC-9.2-06#0092` | H04 | `ContractShapeDiffShouldBeEmptyOrCarryApprovalReferences` | Story 5.1 recorded the 196-type byte comparison with empty change/approval sets or changes with approvals. | 91-112 / 93-114 |
| 48 | `AC-9.2-06#0093` | H04 | `EvidenceShouldNotUseBuildArtifactsGeneratedOutputOrLocalPathsAsSourceOfTruth` | The final diff cited no forbidden machine-local or generated/build source paths. | 115-140 / 117-142 |
| 49 | `AC-9.2-06#0091` | H04 | `JsonAndMarkdownArtifactsShouldExistAndBeInternallyConsistent` | Story 5.1 JSON and Markdown agreed on passing status, story references and reported facts. | 32-49 / 34-51 |
| 50 | `AC-9.2-06#0094` | H04 | `JsonShouldReferenceStoryOneOneBaselinesAndExactFinalConformanceCounts` | The artifact bound Story 1.1 files and counts to the historical runner, 14 suites and 365 passes with zero failures or skips. | 52-88 / 54-90 |

### OqTwoTargetInterpretationDecisionValidationTest

| No. | Ledger | Group | Method | What it proved | Source lines, accepted / parent |
|---:|---|---|---|---|---|
| 51 | `AC-9.2-06#0255` | H05 | `DecisionArtifactsShouldExistAndRecordApprovedResolution` | OQ-2 JSON and Markdown recorded the approved resolution, approver, reference and JSON authority. | 27-51 / 29-53 |
| 52 | `AC-9.2-06#0256` | H05 | `HistoricalEvidenceBindingsShouldMatchAndRemainPointInTimeEvidence` | Six historical hashes and prior metric/decision states survived the later OQ-2 resolution. | 117-165 / 119-167 |
| 53 | `AC-9.2-06#0254` | H05 | `SmOneTargetShouldRecomputeAndBeMetInclusively` | SM-1 reduction recomputed from the report and met the inclusive 40% target. | 54-74 / 56-76 |
| 54 | `AC-9.2-06#0257` | H05 | `SmTwoTargetShouldRecomputeAndRemainEstimateQualified` | SM-2 recomputed both reductions, with file count decisive at 50% and explicitly low confidence. | 77-114 / 79-116 |

### OracleBlindSpotAnalysisArtifactGenerationTest

| No. | Ledger | Group | Method | What it proved | Source lines, accepted / parent |
|---:|---|---|---|---|---|
| 55 | `AC-9.2-06#0170` | H06 | `ArtifactShouldPassContentSafetyScan` | Generated blind-spot JSON excluded the specified sensitive fragments. | 97-104 / 99-106 |
| 56 | `AC-9.2-06#0167` | H06 | `BuiltArtifactShouldBeDeterministic` | Two builds serialized identically. | 89-94 / 91-96 |
| 57 | `AC-9.2-06#0171` | H06 | `BuiltArtifactShouldBeStructurallyComplete` | Five behaviors had paths, gap, fault and disposition, totals reconciled, tenant backfill caught the fault and accepted gaps had reasons and closing stories. | 53-86 / 55-88 |
| 58 | `AC-9.2-06#0169` | H06 | `CommittedHeaderShouldDescribeTheArtifact` | The header named Story 1.2, the coverage collection command and baseline commit. | 128-138 / 130-140 |
| 59 | `AC-9.2-06#0168` | H06 | `GenerateAndSaveArtifactFile` | The generated file read back with five behaviors and passed a forbidden-fragment scan. | 107-125 / 109-127 |

### PreservationTraceabilityManifestValidationTest

| No. | Ledger | Group | Method | What it proved | Source lines, accepted / parent |
|---:|---|---|---|---|---|
| 60 | `AC-9.2-06#0070` | G1 | `FaultInjectedCandidatesShouldFailWithStableDiagnostics` | Mutating identities, hashes, dispositions, build/run receipts or candidate bindings produced specific rejection codes. | 387-458 / 389-460 |
| 61 | `AC-9.2-06#0071` | H07 | `MarkdownProjectionShouldBeByteExact` | Rendered Markdown matched the JSON-derived projection and digest after newline normalization. | 379-384 / 381-386 |
| 62 | `AC-9.2-06#0073` | H07 | `RequirementAndUxDenominatorsShouldMatchIndependentExtraction` | Independent IDs and source text hashes matched 20 initiative FRs, 104 feature FRs, 77 NFRs, 52 UX decisions and 52 UX acceptance rows. | 146-166 / 148-168 |
| 63 | `AC-9.2-06#0072` | H07 | `V2SchemaShouldBeSeparateClosedAndGoverned` | The separate closed rc.2 schema, overlay, command summary and generator required governed execution receipts. | 117-143 / 119-145 |

### ProjectionReadStorePopulationProofValidationTest

| No. | Ledger | Group | Method | What it proved | Source lines, accepted / parent |
|---:|---|---|---|---|---|
| 64 | `AC-9.2-06#0108` | H08 | `AFailingProofResultMustBlockStoryCompletion` | Story 6.2 completion status required a passing population proof. | 325-348 / 331-354 |
| 65 | `AC-9.2-06#0102` | H08 | `Ac5AndAc6ClaimsShouldBeBoundToPassingMachineReadableRuns` | AC5/6 dispatch and gateway claims resolved to actual passing machine-readable runs. | 405-426 / 411-432 |
| 66 | `AC-9.2-06#0109` | G3 | `GatewayBoundaryEvidenceShouldCrossTheCoordinatorAndTheDaprStateStore` | Gateway proof named immediate orchestrator/coordinator dispatch through Dapr Redis, persisted detail/index, duplicate convergence and two passing scenarios. | 354-402 / 360-408 |
| 67 | `AC-9.2-06#0103` | H08 | `MarkdownShouldPresentTheAuthoritativeJsonBoundary` | The Markdown proof reflected the authoritative result, scope and limitations. | 696-727 / 668-699 |
| 68 | `AC-9.2-06#0104` | G3 | `ProofShouldBindExactProductionRouteKeysAndBoundedOutcomes` | The proof bound route and key templates, append, duplicate, partial retry, outage, cross-tenant isolation, deletion, replay and candidate boundaries. | 65-283 / 71-289 |
| 69 | `AC-9.2-06#0105` | H08 | `ProofSourceAndSignedV1BindingsShouldRemainByteIdentical` | Proof/source identity, binding resolution and signed v1 hashes agreed and altered bindings were rejected. | 495-557 / 467-529 |
| 70 | `AC-9.2-06#0107` | H08 | `RecordedPromotionCandidateShouldStillDescribeTheCurrentGitlinks` | The promotion candidate was an ancestor with the recorded gitlinks and required EventStore pin. | 294-316 / 300-322 |
| 71 | `AC-9.2-06#0106` | H09 | `SmC2PostShouldUseIdenticalEnvelopeAndRecordEveryMechanicalP95Result` | SM-C2 baseline/post workload envelopes agreed and mechanical p95 decisions, gated rows and caveats reconciled. | 560-693 / 532-665 |

### ReleaseBaselineValidationTest

| No. | Ledger | Group | Method | What it proved | Source lines, accepted / parent |
|---:|---|---|---|---|---|
| 72 | `AC-9.2-06#0161` | H10 | `BaselineCommitShouldBeAFullFortyCharacterHexShaOnMain` | The baseline declared main and a lowercase 40-hex commit. | 104-115 / 106-117 |
| 73 | `AC-9.2-06#0159` | G1 | `BaselineEnumeratedSuiteClassesShouldMatchTheActualSuiteClassesInTheAssembly` | Fourteen expected suite names agreed with discovered suites and release-baseline-v1.json. | 120-141 / 122-143 |
| 74 | `AC-9.2-06#0162` | G4 | `BaselineReportedTypeCountShouldAgreeWithTheCommittedSnapshotAndLiveSurface` | The baseline pointed at the existing v1 Contracts snapshot with matching assembly/count, and successor count matched payload and live exports. | 207-231 / 209-233 |
| 75 | `AC-9.2-06#0166` | H10 | `BaselineSurvivabilityClassificationShouldAccountForAllFourteenSuites` | The union of public-only and internally coupled classifications covered the 14 baseline suites. | 144-156 / 146-158 |
| 76 | `AC-9.2-06#0164` | H10 | `CommittedBaselineRecordShouldExistAndDescribeAGreenAllPassOracle` | The v1 record described 14 all-passing suites and a green project with zero failures and skips. | 85-101 / 87-103 |

### ReleaseConformanceArtifactGenerationTest

| No. | Ledger | Group | Method | What it proved | Source lines, accepted / parent |
|---:|---|---|---|---|---|
| 77 | `AC-9.2-06#0178` | G5 | `GenerateAndSaveFixtureArtifactFile` | Building, writing and rereading the fixture at its evidence path yielded a non-null artifact with zero validation errors. | 184-204 / 186-206 |

### RemovedTestJustificationLedgerReconciliationValidationTest

| No. | Ledger | Group | Method | What it proved | Source lines, accepted / parent |
|---:|---|---|---|---|---|
| 78 | `AC-9.2-06#0088` | G2 | `ActualRemovalsShouldBeDeadPlumbingAndNeverDeleteRowsShouldStillExist` | Actual removals reconciled to owned dead/plumbing justifications and protected replacements and the governance safety net remained present. | 180-219 / 182-221 |
| 79 | `AC-9.2-06#0083` | G1 | `ConformanceSuiteContinuityShouldMatchCurrentTreeAndStoryFiveOneEvidence` | Fourteen distinct suite files agreed with the ledger, Story 5.1 results and historical 214/248/196 baseline facts. | 222-254 / 224-256 |
| 80 | `AC-9.2-06#0082` | H11 | `EveryAtRiskRegisterEntryShouldBeAccountedFor` | Each registered at-risk file reconciled to a classified, justified, green disposition with replacement evidence. | 113-153 / 115-155 |
| 81 | `AC-9.2-06#0087` | H11 | `EveryStructuralDispositionSectionShouldBeAccountedFor` | Every structural section and its recorded dispositions reconciled to the register. | 156-177 / 158-179 |
| 82 | `AC-9.2-06#0089` | H11 | `EvidenceShouldNotUseBuildArtifactsGeneratedOutputOrLocalPathsAsSourceOfTruth` | Ledger strings excluded local and generated/build evidence paths. | 339-362 / 341-364 |
| 83 | `AC-9.2-06#0084` | H11 | `InventoryChangeLogAndContractShapeImpactShouldBePreserved` | Change-log IDs matched the inventory, no new change was required and contract impact was empty. | 314-336 / 316-338 |
| 84 | `AC-9.2-06#0090` | H11 | `JsonAndMarkdownArtifactsShouldExistAndExposeStoryFiveThreeFields` | The JSON and Markdown ledger exposed the required Story 5.3 fields and status. | 61-82 / 63-84 |
| 85 | `AC-9.2-06#0086` | G2 | `ProjectReferenceDispositionShouldMatchCurrentProjectAndServerUsingInventory` | The retained Server project reference, importing files and namespaces matched the justified residual coupling inventory. | 257-311 / 259-313 |
| 86 | `AC-9.2-06#0085` | H11 | `SourceArtifactsShouldReferenceDurableRepositoryFiles` | Required source pointers named durable files present in the repository. | 85-110 / 87-112 |

### SmC2BaselineReconstructionValidationTest

| No. | Ledger | Group | Method | What it proved | Source lines, accepted / parent |
|---:|---|---|---|---|---|
| 87 | `AC-9.2-06#0075` | H09 | `EvaluatedProjectGraphShouldMatchTheRecordedWorkloadManifest` | The evaluated reconstruction project references and recorded create/append paths matched the workload manifest. | 84-138 / 86-140 |
| 88 | `AC-9.2-06#0074` | H09 | `GitShouldConfirmTheFixtureIsAbsentAndTheBaselineSubmoduleIsPinned` | Git proved the source commit, absent fixture, present project and pinned EventStore revision. | 141-170 / 143-172 |
| 89 | `AC-9.2-06#0076` | H09 | `MarkdownShouldPresentTheReconstructionProvenance` | The baseline note documented the missing fixture, reconstruction provenance and byte identity. | 173-183 / 175-185 |

### SuccessMetricReportAndAttestationValidationTest

| No. | Ledger | Group | Method | What it proved | Source lines, accepted / parent |
|---:|---|---|---|---|---|
| 90 | `AC-9.2-06#0151` | H12 | `ArchivedLegacyPrdRelocationShouldStayNarrowAndContentIdentical` | Only the approved archive held the unchanged legacy PRD. | 291-302 / 294-305 |
| 91 | `AC-9.2-06#0154` | H12 | `BehaviorPreservationAndRemovedTestFactsShouldMatchSourceArtifacts` | The report reconciled final behavior, shape, removal, suite continuity and coupling facts to Stories 5.1 and 5.2. | 438-468 / 441-471 |
| 92 | `AC-9.2-06#0158` | H12 | `EvidenceShouldNotUseBuildArtifactsGeneratedOutputOrLocalPathsAsSourceOfTruth` | Report strings excluded forbidden generated, build and machine-local evidence references. | 567-595 / 570-598 |
| 93 | `AC-9.2-06#0155` | H12 | `FinalDiffShouldMatchIntendedEvidenceBoundaryAndExcludeSubmoduleGitlinks` | The recorded Git diff matched the exact intended evidence files and excluded gitlinks. | 520-564 / 523-567 |
| 94 | `AC-9.2-06#0148` | H12 | `JsonAndMarkdownArtifactsShouldExistAndExposeRequiredFields` | JSON and Markdown exposed the required v1 report fields and matching status. | 112-133 / 115-136 |
| 95 | `AC-9.2-06#0157` | H12 | `ResidualRisksAndAttestationShouldBeSignableButUnsigned` | Required risks and signable fields remained pending and unsigned without unsupported assurance claims. | 471-517 / 474-520 |
| 96 | `AC-9.2-06#0153` | E1 | `SignablePayloadHashShouldMatchSourceArtifactManifest` | SHA-256 of declared-order path, digest and role rows separated by tabs and LF equaled the attestation payload hash. | 398-416 / 401-419 |
| 97 | `AC-9.2-06#0149` | G6 | `SignedReleaseOwnerDecisionShouldStillBindTheImmutableV1ReportAndSourceIdentity` | Pinned decision and OQ-2 bytes, signed status, report/summary hashes, payload and source identity agreed. | 172-204 / 175-207 |
| 98 | `AC-9.2-06#0152` | H12 | `SmOneFactsShouldMatchAcceptedInventoryAndRowDispositionMath` | SM-1 totals, row dispositions and reduction arithmetic reconciled to the inventory. | 305-367 / 308-370 |
| 99 | `AC-9.2-06#0156` | H12 | `SmOneRowEvidenceShouldBePartOfSignedSourceManifest` | All SM-1 row evidence was in the signed source manifest and the bundle matched it. | 370-395 / 373-398 |
| 100 | `AC-9.2-06#0147` | H12 | `SmTwoFactsShouldMatchStoryFourTwoEvidenceWithoutClosingOqTwo` | SM-2 facts agreed with Story 4.2 and preserved the original unresolved estimate. | 419-435 / 422-438 |
| 101 | `AC-9.2-06#0150` | G6 | `SourceArtifactsShouldBeRepositoryRelativeExistingFilesWithHashes` | At least 18 contained non-output sources matched signed-commit blob hashes, with negative blob-mode checks. | 139-169 / 142-172 |
| 102 | `AC-9.2-06#0146` | G6 | `SourceArtifactsShouldBindToSignedV1ContentAtItsDeclaredSourceIdentity` | Signed v1 source identity was pinned and changed superseded inputs had to match their historical Git blobs. | 207-272 / 210-275 |
| 103 | `AC-9.2-06#0145` | G6 | `SupersessionAllowlistShouldStayNarrowAndExcludeSignedEvidence` | At most four normalized, existing supersessions were allowed and none could target signed evidence. | 275-288 / 278-291 |

### UxPreservationDispositionValidationTest

| No. | Ledger | Group | Method | What it proved | Source lines, accepted / parent |
|---:|---|---|---|---|---|
| 104 | `AC-9.2-06#0003` | H13 | `AcceptanceCriteriaShouldProjectTheFrozenInventory` | The 28 ordered UX acceptance IDs, rationales, evidence anchors and mappings matched the frozen spec and map. | 150-180 / 150-180 |
| 105 | `AC-9.2-06#0004` | H13 | `CandidateShouldContainNoProductionUiChange` | The recorded candidate and output hashes bound a diff limited to allowed paths with no production UI change. | 213-254 / 213-254 |
| 106 | `AC-9.2-06#0006` | H13 | `DecisionsShouldProjectTheFrozenInventory` | UX-DR1 through UX-DR52 matched the frozen map in order, content and mapping. | 128-144 / 128-144 |
| 107 | `AC-9.2-06#0005` | H13 | `DispositionsShouldRemainPreservedAndHistorical` | Preservation banners, ownership and mappings explicitly kept decisions historical and inactive. | 186-207 / 186-207 |
| 108 | `AC-9.2-06#0002` | H13 | `PreservedBundleShouldPassZeroGapVerification` | The verifier reported 52 decisions and 28 criteria with zero gaps and left all three files unchanged. | 27-60 / 27-60 |
| 109 | `AC-9.2-06#0001` | H13 | `SourcesShouldBindCanonicalPathsVersionsAndHashes` | Schema version and both source paths, versions and hashes matched the canonical sources. | 95-122 / 95-122 |

## TEA scope and evidence

This appendix records the skill’s formal inventory. The 16 migrated plan criteria lack individual R links, although all five story entries name both R1 and R2. The two requirement rows consequently have no formal contributors. NONE here means no qualifying evidence in this scoped mapping. It does not undo a historical acceptance. Priorities are inferred from preservation, release, isolation and compatibility risks. This calculation is separate from case survival. The static journey and package entries identify existing checks only. They were not rerun.

The original 9.1 and 9.2 receipts are in `docs/release-evidence/story-9.1-final-record-v2.json:74–347,623` and `docs/release-evidence/story-9.2-final-record-v2.json:74–2489,3006`. The table lists present evidence within this review. A full story or release reassessment is outside A-1.

| Story and criterion | Evidence status | Scope | Test locations |
|---|---|---|---|
| 9.1--AC-1 | NONE | Only the historical schema and rendering receipt was identified. | Historical only |
| 9.1--AC-2 | PARTIAL | The approved ledger join works. Current exact membership and strength are unresolved. | `.artifacts/epic-9-conformance/audit-membership.py:20` `.artifacts/epic-9-conformance/audit-membership.py:92` |
| 9.1--AC-3 | PARTIAL | Protected bytes match. No routine check of the entire denominator and approvals was identified. | `tests/Hexalith.Conversations.Conformance.Tests/PublicContractShapeSnapshotGenerationTest.cs:100` |
| 9.1--AC-4 | NONE | The nine-scenario final record is historical. | Historical only |
| 9.2--AC-1 | PARTIAL | Current portable dependency checks survive. A current joint declaration and migration check is absent. | `tests/Hexalith.Conversations.Conformance.Portable.Tests/PortableCompileSurfaceValidationTest.cs:13` `tests/Hexalith.Conversations.Conformance.Portable.Tests/PortableCompileSurfaceValidationTest.cs:18` |
| 9.2--AC-2 | PARTIAL | The supplied comparison finds 109 omissions. There is no routine passing proof of the floor. | `.artifacts/epic-9-conformance/audit-membership.py:92` |
| 9.2--AC-3 | NONE | Ten scenarios passed on the accepted candidate. No current regeneration was requested. | Historical only |
| 9.3--AC-1 | FULL | Static journey covers retries, bounded convergence and one durable message. | `tests/packaged-client-journey/Program.cs:86` |
| 9.3--AC-2 | FULL | Static journey checks exact hidden bodies and foreign isolation. | `tests/packaged-client-journey/Program.cs:250` |
| 9.3--AC-3 | FULL | Static journey checks typed errors, unavailable dependency, conflicts and persisted state. | `tests/packaged-client-journey/Program.cs:18` |
| 9.4--AC-1 | PARTIAL | Focused structured-error and snapshot tests cover part of the full response matrix. | `tests/Hexalith.Conversations.Client.Tests/PublicClientApiSnapshotTest.cs:25` `tests/Hexalith.Conversations.Conformance.Tests/PublicContractShapeSnapshotGenerationTest.cs:100` `tests/Hexalith.Conversations.Contracts.Tests/ContractPackageInventoryTest.cs:86` `tests/Hexalith.Conversations.Client.Tests/ConversationClientTest.cs:676` |
| 9.4--AC-2 | PARTIAL | Two passing tier reports cover only part of the requested package build and full execution. | `tests/Hexalith.Conversations.Conformance.Portable.Tests/PortableCompileSurfaceValidationTest.cs:13` |
| 9.5--AC-1 | FULL | Installed-package probe checks source, support and published call result. | `scripts/validate-package-compatibility-discovery.py:43` |
| 9.5--AC-2 | PARTIAL | Surface, file inventory and version assertions exist. Complete run results are outside this review. | `tests/Hexalith.Conversations.Contracts.Tests/PublicQueryCompatibilityTests.cs:43` `tests/Hexalith.Conversations.Contracts.Tests/ContractPackageInventoryTest.cs:123` `tests/Hexalith.Conversations.Contracts.Tests/ContractPackageInventoryTest.cs:86` `tests/Hexalith.Conversations.Client.Tests/PublicClientApiSnapshotTest.cs:25` `tests/Hexalith.Conversations.Conformance.Tests/PublicContractShapeSnapshotGenerationTest.cs:100` |
| 9.5--AC-3 | FULL | Isolated matrix checks package provenance, boundaries and schema refusal. | `scripts/validate-package-compatibility-discovery.py:160` |
| 9.5--AC-4 | PARTIAL | Only the two tier results were verified here. | `tests/Hexalith.Conversations.Conformance.Portable.Tests/PortableCompileSurfaceValidationTest.cs:13` |

### Gate interpretation

**FAIL for A-1.** The current evidence leaves the accepted floor unresolved. No waiver register was present. The separate TEA roll-up counts only FULL rows in this limited evidence set. It gives P0 3/15 (20% against 100%), P1 2/3 (66% against an 80% minimum and 90% target) and overall 5/18 (27% against 80%). Percentages use integer truncation. All thresholds come from skill defaults. The 12 below-threshold P0 rows include unlinked plan criteria. This calculation is limited to the evidence reviewed for A-1.

### Requirement Aggregation

```json
{
  "criterionMatrix": [
    {
      "id": "conversations--e9-s1--AC-1",
      "priority": "P0",
      "coverage": "NONE",
      "tests": [],
      "evidence": "Only the historical schema and rendering receipt was identified."
    },
    {
      "id": "conversations--e9-s1--AC-2",
      "priority": "P0",
      "coverage": "PARTIAL",
      "tests": [
        {
          "id": ".artifacts/epic-9-conformance/audit-membership.py:20",
          "title": "def accepted_cases(repository):",
          "file": ".artifacts/epic-9-conformance/audit-membership.py",
          "line": 20,
          "level": "other",
          "status": "active",
          "priority": "unspecified",
          "skipped": false,
          "pending": false,
          "fixme": false,
          "assertions": [
            41,
            48
          ]
        },
        {
          "id": ".artifacts/epic-9-conformance/audit-membership.py:92",
          "title": "def check(expected, observed, repository):",
          "file": ".artifacts/epic-9-conformance/audit-membership.py",
          "line": 92,
          "level": "other",
          "status": "active",
          "priority": "unspecified",
          "skipped": false,
          "pending": false,
          "fixme": false,
          "assertions": [
            97,
            99,
            101,
            103
          ]
        }
      ],
      "evidence": "The approved ledger join works. Current exact membership and strength are unresolved."
    },
    {
      "id": "conversations--e9-s1--AC-3",
      "priority": "P0",
      "coverage": "PARTIAL",
      "tests": [
        {
          "id": "tests/Hexalith.Conversations.Conformance.Tests/PublicContractShapeSnapshotGenerationTest.cs:100",
          "title": "public void CurrentSnapshotShouldMatchCommittedBaselineWithoutWriting()",
          "file": "tests/Hexalith.Conversations.Conformance.Tests/PublicContractShapeSnapshotGenerationTest.cs",
          "line": 100,
          "level": "component",
          "status": "active",
          "priority": "unspecified",
          "skipped": false,
          "pending": false,
          "fixme": false,
          "assertions": [
            106,
            110
          ]
        }
      ],
      "evidence": "Protected bytes match. No routine check of the entire denominator and approvals was identified."
    },
    {
      "id": "conversations--e9-s1--AC-4",
      "priority": "P0",
      "coverage": "NONE",
      "tests": [],
      "evidence": "The nine-scenario final record is historical."
    },
    {
      "id": "conversations--e9-s2--AC-1",
      "priority": "P0",
      "coverage": "PARTIAL",
      "tests": [
        {
          "id": "tests/Hexalith.Conversations.Conformance.Portable.Tests/PortableCompileSurfaceValidationTest.cs:13",
          "title": "public void ResolvedSurfaceShouldContainNoNonPackableModuleReference()",
          "file": "tests/Hexalith.Conversations.Conformance.Portable.Tests/PortableCompileSurfaceValidationTest.cs",
          "line": 13,
          "level": "component",
          "status": "active",
          "priority": "unspecified",
          "skipped": false,
          "pending": false,
          "fixme": false,
          "assertions": [
            14
          ]
        },
        {
          "id": "tests/Hexalith.Conversations.Conformance.Portable.Tests/PortableCompileSurfaceValidationTest.cs:18",
          "title": "public void DependencyBoundaryControlsShouldRejectDrift()",
          "file": "tests/Hexalith.Conversations.Conformance.Portable.Tests/PortableCompileSurfaceValidationTest.cs",
          "line": 18,
          "level": "component",
          "status": "active",
          "priority": "unspecified",
          "skipped": false,
          "pending": false,
          "fixme": false,
          "assertions": [
            19
          ]
        }
      ],
      "evidence": "Current portable dependency checks survive. A current joint declaration and migration check is absent."
    },
    {
      "id": "conversations--e9-s2--AC-2",
      "priority": "P0",
      "coverage": "PARTIAL",
      "tests": [
        {
          "id": ".artifacts/epic-9-conformance/audit-membership.py:92",
          "title": "def check(expected, observed, repository):",
          "file": ".artifacts/epic-9-conformance/audit-membership.py",
          "line": 92,
          "level": "other",
          "status": "active",
          "priority": "unspecified",
          "skipped": false,
          "pending": false,
          "fixme": false,
          "assertions": [
            97,
            99,
            101,
            103
          ]
        }
      ],
      "evidence": "The supplied comparison finds 109 omissions. There is no routine passing proof of the floor."
    },
    {
      "id": "conversations--e9-s2--AC-3",
      "priority": "P0",
      "coverage": "NONE",
      "tests": [],
      "evidence": "Ten scenarios passed on the accepted candidate. No current regeneration was requested."
    },
    {
      "id": "conversations--e9-s3--AC-1",
      "priority": "P0",
      "coverage": "FULL",
      "tests": [
        {
          "id": "tests/packaged-client-journey/Program.cs:86",
          "title": "async Task<ConversationId> VerifyCreate(CreateConversationCommand command, string step)",
          "file": "tests/packaged-client-journey/Program.cs",
          "line": 86,
          "level": "e2e",
          "status": "active",
          "priority": "unspecified",
          "skipped": false,
          "pending": false,
          "fixme": false,
          "assertions": [
            90,
            97,
            118,
            199,
            216,
            223,
            308
          ]
        }
      ],
      "evidence": "Static journey covers retries, bounded convergence and one durable message."
    },
    {
      "id": "conversations--e9-s3--AC-2",
      "priority": "P0",
      "coverage": "FULL",
      "tests": [
        {
          "id": "tests/packaged-client-journey/Program.cs:250",
          "title": "async Task HiddenHeaders(HttpClient transport, IEnumerable<string> tenantHeaders, IEnumerable<string> principalHeaders, string path, HttpStatusCode status, JsonNode? expected)",
          "file": "tests/packaged-client-journey/Program.cs",
          "line": 250,
          "level": "e2e",
          "status": "active",
          "priority": "unspecified",
          "skipped": false,
          "pending": false,
          "fixme": false,
          "assertions": [
            257,
            282,
            283,
            298,
            300
          ]
        }
      ],
      "evidence": "Static journey checks exact hidden bodies and foreign isolation."
    },
    {
      "id": "conversations--e9-s3--AC-3",
      "priority": "P0",
      "coverage": "FULL",
      "tests": [
        {
          "id": "tests/packaged-client-journey/Program.cs:18",
          "title": "static void Check(bool condition, string step)",
          "file": "tests/packaged-client-journey/Program.cs",
          "line": 18,
          "level": "e2e",
          "status": "active",
          "priority": "unspecified",
          "skipped": false,
          "pending": false,
          "fixme": false,
          "assertions": [
            99,
            129,
            138,
            158,
            167,
            173,
            190,
            303,
            306
          ]
        }
      ],
      "evidence": "Static journey checks typed errors, unavailable dependency, conflicts and persisted state."
    },
    {
      "id": "conversations--e9-s4--AC-1",
      "priority": "P0",
      "coverage": "PARTIAL",
      "tests": [
        {
          "id": "tests/Hexalith.Conversations.Client.Tests/PublicClientApiSnapshotTest.cs:25",
          "title": "public void CurrentClientApiShouldMatchReviewedBaselineWithoutWriting()",
          "file": "tests/Hexalith.Conversations.Client.Tests/PublicClientApiSnapshotTest.cs",
          "line": 25,
          "level": "component",
          "status": "active",
          "priority": "unspecified",
          "skipped": false,
          "pending": false,
          "fixme": false,
          "assertions": [
            34
          ]
        },
        {
          "id": "tests/Hexalith.Conversations.Conformance.Tests/PublicContractShapeSnapshotGenerationTest.cs:100",
          "title": "public void CurrentSnapshotShouldMatchCommittedBaselineWithoutWriting()",
          "file": "tests/Hexalith.Conversations.Conformance.Tests/PublicContractShapeSnapshotGenerationTest.cs",
          "line": 100,
          "level": "component",
          "status": "active",
          "priority": "unspecified",
          "skipped": false,
          "pending": false,
          "fixme": false,
          "assertions": [
            106,
            110
          ]
        },
        {
          "id": "tests/Hexalith.Conversations.Contracts.Tests/ContractPackageInventoryTest.cs:86",
          "title": "public void ClientProjectShouldDeclareAlignedAdopterPackageMetadataAndSupportedClientSurface()",
          "file": "tests/Hexalith.Conversations.Contracts.Tests/ContractPackageInventoryTest.cs",
          "line": 86,
          "level": "component",
          "status": "active",
          "priority": "unspecified",
          "skipped": false,
          "pending": false,
          "fixme": false,
          "assertions": [
            104
          ]
        },
        {
          "id": "tests/Hexalith.Conversations.Client.Tests/ConversationClientTest.cs:676",
          "title": "public async Task AllOperationsShouldPreserveStructuredErrorsOverNonSeekableResponses(",
          "file": "tests/Hexalith.Conversations.Client.Tests/ConversationClientTest.cs",
          "line": 676,
          "level": "unit",
          "status": "active",
          "priority": "unspecified",
          "skipped": false,
          "pending": false,
          "fixme": false,
          "assertions": [
            690,
            691,
            692,
            693,
            694,
            695,
            696,
            697,
            698
          ]
        }
      ],
      "evidence": "Focused structured-error and snapshot tests cover part of the full response matrix."
    },
    {
      "id": "conversations--e9-s4--AC-2",
      "priority": "P0",
      "coverage": "PARTIAL",
      "tests": [
        {
          "id": "tests/Hexalith.Conversations.Conformance.Portable.Tests/PortableCompileSurfaceValidationTest.cs:13",
          "title": "public void ResolvedSurfaceShouldContainNoNonPackableModuleReference()",
          "file": "tests/Hexalith.Conversations.Conformance.Portable.Tests/PortableCompileSurfaceValidationTest.cs",
          "line": 13,
          "level": "component",
          "status": "active",
          "priority": "unspecified",
          "skipped": false,
          "pending": false,
          "fixme": false,
          "assertions": [
            14
          ]
        }
      ],
      "evidence": "Two passing tier reports cover only part of the requested package build and full execution."
    },
    {
      "id": "conversations--e9-s5--AC-1",
      "priority": "P1",
      "coverage": "FULL",
      "tests": [
        {
          "id": "scripts/validate-package-compatibility-discovery.py:43",
          "title": "def published_client_case(version: str) -> InstalledDiscoveryCase:",
          "file": "scripts/validate-package-compatibility-discovery.py",
          "line": 43,
          "level": "component",
          "status": "active",
          "priority": "unspecified",
          "skipped": false,
          "pending": false,
          "fixme": false,
          "assertions": [
            197,
            199,
            346,
            469
          ]
        }
      ],
      "evidence": "Installed-package probe checks source, support and published call result."
    },
    {
      "id": "conversations--e9-s5--AC-2",
      "priority": "P0",
      "coverage": "PARTIAL",
      "tests": [
        {
          "id": "tests/Hexalith.Conversations.Contracts.Tests/PublicQueryCompatibilityTests.cs:43",
          "title": "public async Task DerivedKeyOptimizationShouldPreserveQueryContract()",
          "file": "tests/Hexalith.Conversations.Contracts.Tests/PublicQueryCompatibilityTests.cs",
          "line": 43,
          "level": "component",
          "status": "active",
          "priority": "unspecified",
          "skipped": false,
          "pending": false,
          "fixme": false,
          "assertions": [
            61,
            80,
            84
          ]
        },
        {
          "id": "tests/Hexalith.Conversations.Contracts.Tests/ContractPackageInventoryTest.cs:123",
          "title": "public async Task PackedContractsPackageShouldContainOnlyPublicContractsAndSafeMetadata()",
          "file": "tests/Hexalith.Conversations.Contracts.Tests/ContractPackageInventoryTest.cs",
          "line": 123,
          "level": "component",
          "status": "active",
          "priority": "unspecified",
          "skipped": false,
          "pending": false,
          "fixme": false,
          "assertions": [
            155,
            156
          ]
        },
        {
          "id": "tests/Hexalith.Conversations.Contracts.Tests/ContractPackageInventoryTest.cs:86",
          "title": "public void ClientProjectShouldDeclareAlignedAdopterPackageMetadataAndSupportedClientSurface()",
          "file": "tests/Hexalith.Conversations.Contracts.Tests/ContractPackageInventoryTest.cs",
          "line": 86,
          "level": "component",
          "status": "active",
          "priority": "unspecified",
          "skipped": false,
          "pending": false,
          "fixme": false,
          "assertions": [
            104
          ]
        },
        {
          "id": "tests/Hexalith.Conversations.Client.Tests/PublicClientApiSnapshotTest.cs:25",
          "title": "public void CurrentClientApiShouldMatchReviewedBaselineWithoutWriting()",
          "file": "tests/Hexalith.Conversations.Client.Tests/PublicClientApiSnapshotTest.cs",
          "line": 25,
          "level": "component",
          "status": "active",
          "priority": "unspecified",
          "skipped": false,
          "pending": false,
          "fixme": false,
          "assertions": [
            34
          ]
        },
        {
          "id": "tests/Hexalith.Conversations.Conformance.Tests/PublicContractShapeSnapshotGenerationTest.cs:100",
          "title": "public void CurrentSnapshotShouldMatchCommittedBaselineWithoutWriting()",
          "file": "tests/Hexalith.Conversations.Conformance.Tests/PublicContractShapeSnapshotGenerationTest.cs",
          "line": 100,
          "level": "component",
          "status": "active",
          "priority": "unspecified",
          "skipped": false,
          "pending": false,
          "fixme": false,
          "assertions": [
            106,
            110
          ]
        }
      ],
      "evidence": "Surface, file inventory and version assertions exist. Complete run results are outside this review."
    },
    {
      "id": "conversations--e9-s5--AC-3",
      "priority": "P1",
      "coverage": "FULL",
      "tests": [
        {
          "id": "scripts/validate-package-compatibility-discovery.py:160",
          "title": "def verify_installed_packages(",
          "file": "scripts/validate-package-compatibility-discovery.py",
          "line": 160,
          "level": "component",
          "status": "active",
          "priority": "unspecified",
          "skipped": false,
          "pending": false,
          "fixme": false,
          "assertions": [
            169,
            176,
            197,
            199,
            201,
            371,
            378,
            385,
            392
          ]
        }
      ],
      "evidence": "Isolated matrix checks package provenance, boundaries and schema refusal."
    },
    {
      "id": "conversations--e9-s5--AC-4",
      "priority": "P1",
      "coverage": "PARTIAL",
      "tests": [
        {
          "id": "tests/Hexalith.Conversations.Conformance.Portable.Tests/PortableCompileSurfaceValidationTest.cs:13",
          "title": "public void ResolvedSurfaceShouldContainNoNonPackableModuleReference()",
          "file": "tests/Hexalith.Conversations.Conformance.Portable.Tests/PortableCompileSurfaceValidationTest.cs",
          "line": 13,
          "level": "component",
          "status": "active",
          "priority": "unspecified",
          "skipped": false,
          "pending": false,
          "fixme": false,
          "assertions": [
            14
          ]
        }
      ],
      "evidence": "Only the two tier results were verified here."
    }
  ],
  "traceabilityMatrix": [
    {
      "id": "conversations--e9--R1",
      "kind": "requirement",
      "priority": "P0",
      "priorityBasis": "inferred",
      "coverage": "NONE",
      "tests": [],
      "contributors": [],
      "parent": "parent R20",
      "missingBehaviors": [
        "Behavior and contracts are provably preserved — the full release-gate conformance suite (tenant isolation, idempotency, contract validation, redaction replay, provider portability, projection freshness, governance audit-pairing) passes on the refactored module; public/adopter-facing contract shapes are unchanged (or changes explicitly approved and recorded); every removed test is justified as plumbing-only in the change record — no conformance test silently dropped."
      ]
    },
    {
      "id": "conversations--e9--R2",
      "kind": "requirement",
      "priority": "P0",
      "priorityBasis": "inferred",
      "coverage": "NONE",
      "tests": [],
      "contributors": [],
      "parent": "parent R24",
      "missingBehaviors": [
        "Provide a structurally tiered portable conformance oracle and verify published client compatibility, typed errors, and read-scope isolation."
      ]
    },
    {
      "id": "conversations--e9-s1--AC-1",
      "kind": "exception",
      "priority": "P0",
      "priorityBasis": "inferred",
      "coverage": "NONE",
      "exception": "unlinked",
      "tests": []
    },
    {
      "id": "conversations--e9-s1--AC-2",
      "kind": "exception",
      "priority": "P0",
      "priorityBasis": "inferred",
      "coverage": "PARTIAL",
      "exception": "unlinked",
      "tests": [
        {
          "id": ".artifacts/epic-9-conformance/audit-membership.py:20",
          "title": "def accepted_cases(repository):",
          "file": ".artifacts/epic-9-conformance/audit-membership.py",
          "line": 20,
          "level": "other",
          "status": "active",
          "priority": "unspecified",
          "skipped": false,
          "pending": false,
          "fixme": false,
          "assertions": [
            41,
            48
          ]
        },
        {
          "id": ".artifacts/epic-9-conformance/audit-membership.py:92",
          "title": "def check(expected, observed, repository):",
          "file": ".artifacts/epic-9-conformance/audit-membership.py",
          "line": 92,
          "level": "other",
          "status": "active",
          "priority": "unspecified",
          "skipped": false,
          "pending": false,
          "fixme": false,
          "assertions": [
            97,
            99,
            101,
            103
          ]
        }
      ]
    },
    {
      "id": "conversations--e9-s1--AC-3",
      "kind": "exception",
      "priority": "P0",
      "priorityBasis": "inferred",
      "coverage": "PARTIAL",
      "exception": "unlinked",
      "tests": [
        {
          "id": "tests/Hexalith.Conversations.Conformance.Tests/PublicContractShapeSnapshotGenerationTest.cs:100",
          "title": "public void CurrentSnapshotShouldMatchCommittedBaselineWithoutWriting()",
          "file": "tests/Hexalith.Conversations.Conformance.Tests/PublicContractShapeSnapshotGenerationTest.cs",
          "line": 100,
          "level": "component",
          "status": "active",
          "priority": "unspecified",
          "skipped": false,
          "pending": false,
          "fixme": false,
          "assertions": [
            106,
            110
          ]
        }
      ]
    },
    {
      "id": "conversations--e9-s1--AC-4",
      "kind": "exception",
      "priority": "P0",
      "priorityBasis": "inferred",
      "coverage": "NONE",
      "exception": "unlinked",
      "tests": []
    },
    {
      "id": "conversations--e9-s2--AC-1",
      "kind": "exception",
      "priority": "P0",
      "priorityBasis": "inferred",
      "coverage": "PARTIAL",
      "exception": "unlinked",
      "tests": [
        {
          "id": "tests/Hexalith.Conversations.Conformance.Portable.Tests/PortableCompileSurfaceValidationTest.cs:13",
          "title": "public void ResolvedSurfaceShouldContainNoNonPackableModuleReference()",
          "file": "tests/Hexalith.Conversations.Conformance.Portable.Tests/PortableCompileSurfaceValidationTest.cs",
          "line": 13,
          "level": "component",
          "status": "active",
          "priority": "unspecified",
          "skipped": false,
          "pending": false,
          "fixme": false,
          "assertions": [
            14
          ]
        },
        {
          "id": "tests/Hexalith.Conversations.Conformance.Portable.Tests/PortableCompileSurfaceValidationTest.cs:18",
          "title": "public void DependencyBoundaryControlsShouldRejectDrift()",
          "file": "tests/Hexalith.Conversations.Conformance.Portable.Tests/PortableCompileSurfaceValidationTest.cs",
          "line": 18,
          "level": "component",
          "status": "active",
          "priority": "unspecified",
          "skipped": false,
          "pending": false,
          "fixme": false,
          "assertions": [
            19
          ]
        }
      ]
    },
    {
      "id": "conversations--e9-s2--AC-2",
      "kind": "exception",
      "priority": "P0",
      "priorityBasis": "inferred",
      "coverage": "PARTIAL",
      "exception": "unlinked",
      "tests": [
        {
          "id": ".artifacts/epic-9-conformance/audit-membership.py:92",
          "title": "def check(expected, observed, repository):",
          "file": ".artifacts/epic-9-conformance/audit-membership.py",
          "line": 92,
          "level": "other",
          "status": "active",
          "priority": "unspecified",
          "skipped": false,
          "pending": false,
          "fixme": false,
          "assertions": [
            97,
            99,
            101,
            103
          ]
        }
      ]
    },
    {
      "id": "conversations--e9-s2--AC-3",
      "kind": "exception",
      "priority": "P0",
      "priorityBasis": "inferred",
      "coverage": "NONE",
      "exception": "unlinked",
      "tests": []
    },
    {
      "id": "conversations--e9-s3--AC-1",
      "kind": "exception",
      "priority": "P0",
      "priorityBasis": "inferred",
      "coverage": "FULL",
      "exception": "unlinked",
      "tests": [
        {
          "id": "tests/packaged-client-journey/Program.cs:86",
          "title": "async Task<ConversationId> VerifyCreate(CreateConversationCommand command, string step)",
          "file": "tests/packaged-client-journey/Program.cs",
          "line": 86,
          "level": "e2e",
          "status": "active",
          "priority": "unspecified",
          "skipped": false,
          "pending": false,
          "fixme": false,
          "assertions": [
            90,
            97,
            118,
            199,
            216,
            223,
            308
          ]
        }
      ]
    },
    {
      "id": "conversations--e9-s3--AC-2",
      "kind": "exception",
      "priority": "P0",
      "priorityBasis": "inferred",
      "coverage": "FULL",
      "exception": "unlinked",
      "tests": [
        {
          "id": "tests/packaged-client-journey/Program.cs:250",
          "title": "async Task HiddenHeaders(HttpClient transport, IEnumerable<string> tenantHeaders, IEnumerable<string> principalHeaders, string path, HttpStatusCode status, JsonNode? expected)",
          "file": "tests/packaged-client-journey/Program.cs",
          "line": 250,
          "level": "e2e",
          "status": "active",
          "priority": "unspecified",
          "skipped": false,
          "pending": false,
          "fixme": false,
          "assertions": [
            257,
            282,
            283,
            298,
            300
          ]
        }
      ]
    },
    {
      "id": "conversations--e9-s3--AC-3",
      "kind": "exception",
      "priority": "P0",
      "priorityBasis": "inferred",
      "coverage": "FULL",
      "exception": "unlinked",
      "tests": [
        {
          "id": "tests/packaged-client-journey/Program.cs:18",
          "title": "static void Check(bool condition, string step)",
          "file": "tests/packaged-client-journey/Program.cs",
          "line": 18,
          "level": "e2e",
          "status": "active",
          "priority": "unspecified",
          "skipped": false,
          "pending": false,
          "fixme": false,
          "assertions": [
            99,
            129,
            138,
            158,
            167,
            173,
            190,
            303,
            306
          ]
        }
      ]
    },
    {
      "id": "conversations--e9-s4--AC-1",
      "kind": "exception",
      "priority": "P0",
      "priorityBasis": "inferred",
      "coverage": "PARTIAL",
      "exception": "unlinked",
      "tests": [
        {
          "id": "tests/Hexalith.Conversations.Client.Tests/PublicClientApiSnapshotTest.cs:25",
          "title": "public void CurrentClientApiShouldMatchReviewedBaselineWithoutWriting()",
          "file": "tests/Hexalith.Conversations.Client.Tests/PublicClientApiSnapshotTest.cs",
          "line": 25,
          "level": "component",
          "status": "active",
          "priority": "unspecified",
          "skipped": false,
          "pending": false,
          "fixme": false,
          "assertions": [
            34
          ]
        },
        {
          "id": "tests/Hexalith.Conversations.Conformance.Tests/PublicContractShapeSnapshotGenerationTest.cs:100",
          "title": "public void CurrentSnapshotShouldMatchCommittedBaselineWithoutWriting()",
          "file": "tests/Hexalith.Conversations.Conformance.Tests/PublicContractShapeSnapshotGenerationTest.cs",
          "line": 100,
          "level": "component",
          "status": "active",
          "priority": "unspecified",
          "skipped": false,
          "pending": false,
          "fixme": false,
          "assertions": [
            106,
            110
          ]
        },
        {
          "id": "tests/Hexalith.Conversations.Contracts.Tests/ContractPackageInventoryTest.cs:86",
          "title": "public void ClientProjectShouldDeclareAlignedAdopterPackageMetadataAndSupportedClientSurface()",
          "file": "tests/Hexalith.Conversations.Contracts.Tests/ContractPackageInventoryTest.cs",
          "line": 86,
          "level": "component",
          "status": "active",
          "priority": "unspecified",
          "skipped": false,
          "pending": false,
          "fixme": false,
          "assertions": [
            104
          ]
        },
        {
          "id": "tests/Hexalith.Conversations.Client.Tests/ConversationClientTest.cs:676",
          "title": "public async Task AllOperationsShouldPreserveStructuredErrorsOverNonSeekableResponses(",
          "file": "tests/Hexalith.Conversations.Client.Tests/ConversationClientTest.cs",
          "line": 676,
          "level": "unit",
          "status": "active",
          "priority": "unspecified",
          "skipped": false,
          "pending": false,
          "fixme": false,
          "assertions": [
            690,
            691,
            692,
            693,
            694,
            695,
            696,
            697,
            698
          ]
        }
      ]
    },
    {
      "id": "conversations--e9-s4--AC-2",
      "kind": "exception",
      "priority": "P0",
      "priorityBasis": "inferred",
      "coverage": "PARTIAL",
      "exception": "unlinked",
      "tests": [
        {
          "id": "tests/Hexalith.Conversations.Conformance.Portable.Tests/PortableCompileSurfaceValidationTest.cs:13",
          "title": "public void ResolvedSurfaceShouldContainNoNonPackableModuleReference()",
          "file": "tests/Hexalith.Conversations.Conformance.Portable.Tests/PortableCompileSurfaceValidationTest.cs",
          "line": 13,
          "level": "component",
          "status": "active",
          "priority": "unspecified",
          "skipped": false,
          "pending": false,
          "fixme": false,
          "assertions": [
            14
          ]
        }
      ]
    },
    {
      "id": "conversations--e9-s5--AC-1",
      "kind": "exception",
      "priority": "P1",
      "priorityBasis": "inferred",
      "coverage": "FULL",
      "exception": "unlinked",
      "tests": [
        {
          "id": "scripts/validate-package-compatibility-discovery.py:43",
          "title": "def published_client_case(version: str) -> InstalledDiscoveryCase:",
          "file": "scripts/validate-package-compatibility-discovery.py",
          "line": 43,
          "level": "component",
          "status": "active",
          "priority": "unspecified",
          "skipped": false,
          "pending": false,
          "fixme": false,
          "assertions": [
            197,
            199,
            346,
            469
          ]
        }
      ]
    },
    {
      "id": "conversations--e9-s5--AC-2",
      "kind": "exception",
      "priority": "P0",
      "priorityBasis": "inferred",
      "coverage": "PARTIAL",
      "exception": "unlinked",
      "tests": [
        {
          "id": "tests/Hexalith.Conversations.Contracts.Tests/PublicQueryCompatibilityTests.cs:43",
          "title": "public async Task DerivedKeyOptimizationShouldPreserveQueryContract()",
          "file": "tests/Hexalith.Conversations.Contracts.Tests/PublicQueryCompatibilityTests.cs",
          "line": 43,
          "level": "component",
          "status": "active",
          "priority": "unspecified",
          "skipped": false,
          "pending": false,
          "fixme": false,
          "assertions": [
            61,
            80,
            84
          ]
        },
        {
          "id": "tests/Hexalith.Conversations.Contracts.Tests/ContractPackageInventoryTest.cs:123",
          "title": "public async Task PackedContractsPackageShouldContainOnlyPublicContractsAndSafeMetadata()",
          "file": "tests/Hexalith.Conversations.Contracts.Tests/ContractPackageInventoryTest.cs",
          "line": 123,
          "level": "component",
          "status": "active",
          "priority": "unspecified",
          "skipped": false,
          "pending": false,
          "fixme": false,
          "assertions": [
            155,
            156
          ]
        },
        {
          "id": "tests/Hexalith.Conversations.Contracts.Tests/ContractPackageInventoryTest.cs:86",
          "title": "public void ClientProjectShouldDeclareAlignedAdopterPackageMetadataAndSupportedClientSurface()",
          "file": "tests/Hexalith.Conversations.Contracts.Tests/ContractPackageInventoryTest.cs",
          "line": 86,
          "level": "component",
          "status": "active",
          "priority": "unspecified",
          "skipped": false,
          "pending": false,
          "fixme": false,
          "assertions": [
            104
          ]
        },
        {
          "id": "tests/Hexalith.Conversations.Client.Tests/PublicClientApiSnapshotTest.cs:25",
          "title": "public void CurrentClientApiShouldMatchReviewedBaselineWithoutWriting()",
          "file": "tests/Hexalith.Conversations.Client.Tests/PublicClientApiSnapshotTest.cs",
          "line": 25,
          "level": "component",
          "status": "active",
          "priority": "unspecified",
          "skipped": false,
          "pending": false,
          "fixme": false,
          "assertions": [
            34
          ]
        },
        {
          "id": "tests/Hexalith.Conversations.Conformance.Tests/PublicContractShapeSnapshotGenerationTest.cs:100",
          "title": "public void CurrentSnapshotShouldMatchCommittedBaselineWithoutWriting()",
          "file": "tests/Hexalith.Conversations.Conformance.Tests/PublicContractShapeSnapshotGenerationTest.cs",
          "line": 100,
          "level": "component",
          "status": "active",
          "priority": "unspecified",
          "skipped": false,
          "pending": false,
          "fixme": false,
          "assertions": [
            106,
            110
          ]
        }
      ]
    },
    {
      "id": "conversations--e9-s5--AC-3",
      "kind": "exception",
      "priority": "P1",
      "priorityBasis": "inferred",
      "coverage": "FULL",
      "exception": "unlinked",
      "tests": [
        {
          "id": "scripts/validate-package-compatibility-discovery.py:160",
          "title": "def verify_installed_packages(",
          "file": "scripts/validate-package-compatibility-discovery.py",
          "line": 160,
          "level": "component",
          "status": "active",
          "priority": "unspecified",
          "skipped": false,
          "pending": false,
          "fixme": false,
          "assertions": [
            169,
            176,
            197,
            199,
            201,
            371,
            378,
            385,
            392
          ]
        }
      ]
    },
    {
      "id": "conversations--e9-s5--AC-4",
      "kind": "exception",
      "priority": "P1",
      "priorityBasis": "inferred",
      "coverage": "PARTIAL",
      "exception": "unlinked",
      "tests": [
        {
          "id": "tests/Hexalith.Conversations.Conformance.Portable.Tests/PortableCompileSurfaceValidationTest.cs:13",
          "title": "public void ResolvedSurfaceShouldContainNoNonPackableModuleReference()",
          "file": "tests/Hexalith.Conversations.Conformance.Portable.Tests/PortableCompileSurfaceValidationTest.cs",
          "line": 13,
          "level": "component",
          "status": "active",
          "priority": "unspecified",
          "skipped": false,
          "pending": false,
          "fixme": false,
          "assertions": [
            14
          ]
        }
      ]
    }
  ]
}
```
