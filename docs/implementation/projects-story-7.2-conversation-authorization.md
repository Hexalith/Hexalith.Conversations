# Conversations authorization for Projects Story 7.2

**Blocked at commit authority.** Conversations `276c0ffc0c883a3f89db0b7c4bf4e2109cee4167` supports a native membership read. It does not expose a Setup-bound owner decision that can participate in the authoritative Project append. No immutable successor or accepted persisted race receipt is identified here.

The governed preflight carried by Projects `78718eb986195774975e1c1badb3377d21abd40b` records the gap at its earlier audited tuple. The Git tree at `78718eb9` still pins Conversations at `276c0ffc` and selects EventStore `b100b81c756c257dd3b58fe21a465890323d1680` and Folders `c26184fcc8625d2e532b16e92ac1b2b144521928`. The restored gitlinks do not add a Setup capability. The EventStore `IReadModelBatchStore` applies to same-component read models, and `FencedCommandEnvelope` carries command-idempotency authority. Neither is a supported multi-owner conditional append. Folders' effective-permissions read and provisioning receipt do not supply a commit participant for `manage_folder_access` on the incumbent Project Folder.

## Supported starting read

Use the EventStore SDK `/query` with domain `conversations`, query type `conversation-detail`, the exact Tenant and Conversation aggregate ID, and payload `{"conversationId":"<id>","nativeMembershipOnly":true}`. `GetConversationDomainQueryHandler` recognizes the verified delegated Projects query and its original actor. The direct .NET read is `IConversationClient.GetConversationAsync(GetConversationQuery, CancellationToken)` with `NativeMembershipOnly = true` and `AdvisoryMetadataOnly = false` under authenticated original-actor access.

A positive read requires purpose `native-project-membership`, `Current` result and detail freshness, matching Tenant, Conversation and Project IDs, and an active native relationship. The pinned Projects `ProjectConversationMembershipDirectory` checks purpose, freshness and IDs, but does not check the returned lifecycle value. The Conversations read hardening in the working tree with this handoff withholds the native response for non-`Open` or unassigned Conversations without changing ordinary detail. It is not part of the pinned revision and does not change the Projects pin. The read still uses a Conversations projection and local Tenants access evidence. Neither projection freshness nor a second read, correlation ID, signed snapshot or short expiry is authority to append. The verified originating HTTP read is also not a restartable task credential.

Focused source-mode verification of that read patch passed 76 `ConversationQueryHandlerTest` cases and 132 `ConversationReadApiTest` cases. The packaged journey source also compiled against the Debug source client. These checks do not exercise a Project append or an owner race.

## Proposed owner contract, not shipped

One internal call per distinct Conversation ID in the normalized Setup policy, including `Include`, `Exclude` and `Required`:

```text
PrepareSetupMembershipAsync(verifiedOriginalActor, binding, cancellationToken)
    -> Prepared(ownerCompare) | Denied | Unavailable

binding = (operation: projects.setup.update.v1, tenantId, projectId,
           conversationId, expectedProjectVersion, setupIntentSha256, phase)
phase   = Admission | Commit(taskId, stepKey)
stepKey = "{taskId}/step/{number}"
```

`setupIntentSha256` is the canonical Projects task-request digest, not a correlation ID. The owner verifies the original actor from authenticated ingress or durable, narrowly scoped task authority, never from a caller-supplied actor hint or workload identity alone. It requires that actor's current access and the exact native Conversations-owned assignment to that Tenant and Project to be active, not moved, unlinked or otherwise inactive. The opaque `ownerCompare` is authentic and bound to the entire binding and actor. It covers the authoritative Conversation assignment/lifecycle revision and the authoritative original-actor access revision, including Tenants where it controls access. A single owner generation may replace both revisions only if every relevant change advances it in the same authoritative mutation boundary. Do not copy membership into Projects or expose Conversation content in the decision.

`Prepared` means eligible to participate, not authorized to write. Admission consumes the complete set of admission compares in the same ordered decision as the expected Project version and protected task-intent write. Commit consumes freshly prepared commit compares for the complete set in the same EventStore decision as the Folder compare, expected Project version, current task/step and live lease, `ProjectSetupUpdated` append and committed-step outcome. An authentic compare from a different phase, actor, scope, intent, version, task or step cannot be reused. Missing, stale, malformed, advisory-only or unavailable evidence fails closed for the whole operation. An outage may leave the task waiting, with no committed outcome and a retry only on fresh authority.

The required ordering is against the **authoritative owner mutation**, not projection delivery. If a Conversation move, unlink or access revocation commits before the Project append linearizes, it must invalidate the compared fact before the append can become visible. The same applies to a competing Folder revocation. A shared transactional compare or an equivalent owner-enforced serializable decision can provide that property. Separate RPC reads followed by a Project-only compare cannot. If the selected provider cannot enforce it, the operation stays unavailable.

## Persisted tests still missing

For each race, start with two valid named Conversations and a valid lease, task/step, Project version and Folder decision. Pause the worker **after the last standalone owner read** and before the append decision. On an independent owner connection, commit the mutation below and verify its event, revision and resulting state by authoritative replay. Hold projection catch-up so the test cannot pass because an advisory snapshot refreshed. Resume the same worker without takeover or an independent Project write. Verify from a separate persisted read that the Project head and event sequence did not advance, there is no new `ProjectSetupUpdated` for the step, and there is no committed step outcome or success checkpoint. Check the owner-participant rejection so a different failing guard cannot hide a missing Conversation compare.

| Missing persisted case | Mutation or control |
| --- | --- |
| `NamedConversationMoveAfterLastOwnerReadRejectsSetupAppend` | Move only the second Conversation from the target Project to another Project with `ReassignConversationProjectCommand` and `Assign`. Verify `ConversationProjectChangedDomainEvent` and the new Project ID. |
| `NamedConversationUnlinkAfterLastOwnerReadRejectsSetupAppend` | Use `ReassignConversationProjectCommand` with `Clear` for only the second Conversation. Verify the event and the null Project ID. |
| `OriginalActorAccessRevocationAfterLastOwnerReadRejectsSetupAppend` | Use Tenants `RemoveUserFromTenant` for the original actor and verify `UserRemovedFromTenant` and the lost access in authoritative state. Prove the Conversation access compare rejects it, even when another participant also depends on Tenant access. |
| `NamedConversationEvidenceFailsClosed` | At admission and commit, cover wrong or missing binding, inactive membership, advisory-only and stale evidence, and unavailable owner or compare support. Denied admission creates no task. At commit no append or committed step outcome is possible. |
| `AllNamedConversationComparesCommitExactlyOnce` | With unchanged current evidence and the same barrier, persist one Setup event and one committed step outcome. After temporary owner unavailability, retry only after fresh evidence is obtained. |

If the eventual append has a separate prepare and publish boundary, repeat the races with the append prepared but not yet committed. Record exact owner, EventStore and fixture revisions or package digests, effective provider/runtime, commands and native test results. Preserve evidence of the barrier, the persisted owner change and the Project stream and task-step reads after resume. Acceptance must be tied to that immutable tuple.

The retained isolated `Story72SetupTwoReplicaTests` result (`final-persisted.xml`, SHA-256 `580bd1c2857ecea6770840c17a8fb67b676a8c1d2de485a72cab15bf15401f92`) is not that evidence. `ConversationMembershipIsCheckedAtFinalAdmissionAndAgainBeforeCommit` flips an injected Boolean before the worker runs. `SupersededWorkerCannotAppendAfterSecondReplicaRejects` measures the task fence after takeover, not a live owner mutation winning against a still-current worker.
