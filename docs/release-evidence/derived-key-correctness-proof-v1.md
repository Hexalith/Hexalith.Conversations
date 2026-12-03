# Derived-Key Correctness Proof v1 (Story 12.3)

Deterministic correctness proof within ADR 0005 (`conversations-derived-keys-v2`). No final SM-C2 performance verdict is issued.

- Schema version: `hexalith.conversations.derived-key-correctness-proof.v1`
- Candidate `HEAD`: `be6e87cef84f3c01492cdc426b64fd224a1975cf`
- Payload SHA-256: `d15947d08729f868dface92ea9cb04cdf870acdbbcebce518cbe717704b45a87`
- Waived scenarios: `AC-12.3-08` (`waived`, never `PASS`)

## Correctness Lanes

| Lane | Result Path | Total | Passed | Failed | Skipped | Outcome |
| --- | --- | ---: | ---: | ---: | ---: | --- |
| `unit` | `artifacts/v9/12.3/AC-12.3-02.trx` | 1 | 1 | 0 | 0 | `PASS` |
| `integration` | `artifacts/v9/12.3/integration.trx` | 5 | 5 | 0 | 0 | `PASS` |
| `dapr` | `artifacts/v9/12.3/dapr.trx` | 5 | 5 | 0 | 0 | `PASS` |

## Authoritative Payload

```json
{
  "schemaVersion": "hexalith.conversations.derived-key-correctness-proof.v1",
  "candidate": {
    "storyId": "12.3",
    "contract": {
      "path": "_bmad-output/planning-artifacts/v9/story-contracts/12.3.json",
      "sha256": "b4d30cd3433e7524196814d47dad233f6a88fad2f90e01e46e2b9a53aec0dcb7"
    },
    "headCommit": "be6e87cef84f3c01492cdc426b64fd224a1975cf",
    "rootSubmodules": [
      {
        "path": "references/Hexalith.AI.Tools",
        "gitlink": "99fcfc60d8accf95d005fe4f22443b95442073f3",
        "url": "https://github.com/Hexalith/Hexalith.AI.Tools.git"
      },
      {
        "path": "references/Hexalith.Builds",
        "gitlink": "46ccf74424acb17366f556aec3222ad2b6c8d99f",
        "url": "https://github.com/Hexalith/Hexalith.Builds.git"
      },
      {
        "path": "references/Hexalith.Commons",
        "gitlink": "725a5c921833f555497c887b31f68d88c015350e",
        "url": "https://github.com/Hexalith/Hexalith.Commons.git"
      },
      {
        "path": "references/Hexalith.EventStore",
        "gitlink": "21f66f7916c5a5e436d5ca53ac5461d63079265a",
        "url": "https://github.com/Hexalith/Hexalith.EventStore.git"
      },
      {
        "path": "references/Hexalith.Folders",
        "gitlink": "96d870e3c22214536672bf10ddd638ac1469eef3",
        "url": "https://github.com/Hexalith/Hexalith.Folders.git"
      },
      {
        "path": "references/Hexalith.FrontComposer",
        "gitlink": "5b24140bed54fb7bce54d6e431ce295d0f4f776e",
        "url": "https://github.com/Hexalith/Hexalith.FrontComposer.git"
      },
      {
        "path": "references/Hexalith.McpCli",
        "gitlink": "f542d349478a54daf92782463ce591369a42bcca",
        "url": "https://github.com/Hexalith/Hexalith.McpCli.git"
      },
      {
        "path": "references/Hexalith.Memories",
        "gitlink": "5c44869951c1b395e38ab094f3aefe0d247a4bdf",
        "url": "https://github.com/Hexalith/Hexalith.Memories.git"
      },
      {
        "path": "references/Hexalith.Parties",
        "gitlink": "9a32ee1adab03dae0d31b99c1dc3cd9c2a0b0f9a",
        "url": "https://github.com/Hexalith/Hexalith.Parties.git"
      },
      {
        "path": "references/Hexalith.Platform",
        "gitlink": "3740f9494861f7b085a0f7fac511a7c463b61325",
        "url": "https://github.com/Hexalith/Hexalith.Platform.git"
      },
      {
        "path": "references/Hexalith.Projects",
        "gitlink": "a27d80de5c62afbecbdddac3cda22ce8a78cd73c",
        "url": "https://github.com/Hexalith/Hexalith.Projects.git"
      },
      {
        "path": "references/Hexalith.Tenants",
        "gitlink": "a49508b7c4f26bbeeef9be39f2a82ccc78142c00",
        "url": "https://github.com/Hexalith/Hexalith.Tenants.git"
      }
    ],
    "inventory": {
      "id": "V9-12.3-ENTRY-v1",
      "rows": [
        "V8-6.11-AC2",
        "V8-6.11-AC3",
        "V8-6.11-AC4",
        "V8-6.11-AC8",
        "V8-6.11-PROHIBITION-READS-NEVER-REPAIR-DURABLE-STATE",
        "V8-6.11-ROLLBACK-CORRECTNESS-PRESERVING"
      ],
      "sha256": "90b74a649cd827494f199bb722c3e1708306cc212f5a12df7325218dc4c31546"
    },
    "predecessors": [
      {
        "storyId": "12.1",
        "commit": "455b8dea499fef5b0e5e6f8426badbb047ef3edf",
        "freezeCommit": null,
        "files": [
          {
            "path": "_bmad-output/implementation-artifacts/spec-12-1-approve-derived-key-ownership-lifecycle-and-rollback.md",
            "sha256": "40509329bad98f5c1f8eeff6179ad5144809188d2ef7de1eac7ca781d6cd13e1"
          },
          {
            "path": "docs/release-evidence/derived-key-lifecycle-decision-v1.json",
            "sha256": "cddf2b9bd5ee5869278247800a1c657399d2b4c431029a9741afd59ea98d9721"
          },
          {
            "path": "docs/release-evidence/derived-key-lifecycle-decision-v1.md",
            "sha256": "c3d6ac601769cf040463f040dd9606b69512069f2e231bd0bac0ecfecf3ab181"
          }
        ],
        "sprint": {
          "path": "_bmad-output/implementation-artifacts/sprint-status.yaml",
          "key": "12-1-approve-derived-key-ownership-lifecycle-and-rollback",
          "state": "done",
          "committedSha256": "9fafa79b340bf78ea4c83fa6ff83da00cef09ea1b38934b7aba3a0f1fc54ff0d"
        }
      },
      {
        "storyId": "12.2",
        "commit": "dc661903b063cdf56cdca3299d881e437f095d8c",
        "freezeCommit": "0cb5cf651e24ac69b9c60335cb0b058355b4c76f",
        "files": [
          {
            "path": "_bmad-output/implementation-artifacts/spec-12-2-freeze-the-benchmark-method-and-signal-quality-algorithm.md",
            "sha256": "9d9a63c4379305a71d1a832d2626ee19d63fc08019d5496f020e3bf36a20d28e"
          },
          {
            "path": "docs/release-evidence/sm-c2-measurement-method-v2.json",
            "sha256": "bdb9601a4797cbef81fea9907bbea787290e2f9920001f8d81f0b29f0edcdfef"
          },
          {
            "path": "docs/release-evidence/sm-c2-measurement-method-v2.md",
            "sha256": "e80361fc3ceb74d5e433377d89018ebd2d7260aecd7d51b0839397b4e920d86e"
          }
        ],
        "sprint": {
          "path": "_bmad-output/implementation-artifacts/sprint-status.yaml",
          "key": "12-2-freeze-the-benchmark-method-and-signal-quality-algorithm",
          "state": "done",
          "committedSha256": "9ceffc8619321d59fa552b42fe22d81b7f51d7f7b8b8a08bdae50361aa108b6d"
        }
      }
    ],
    "commandSubstitutions": [
      {
        "scenarioId": "AC-12.3-01",
        "contracted": "Release/net10.0",
        "executed": "Debug/net11.0",
        "reason": "24 November execution rules: producer-selected source-mapping Debug/net11.0 configuration."
      },
      {
        "scenarioId": "AC-12.3-02",
        "contracted": "Release/net10.0",
        "executed": "Debug/net11.0",
        "reason": "24 November execution rules: producer-selected source-mapping Debug/net11.0 configuration."
      },
      {
        "scenarioId": "AC-12.3-03",
        "contracted": "Release/net10.0",
        "executed": "Debug/net11.0",
        "reason": "24 November execution rules: producer-selected source-mapping Debug/net11.0 configuration."
      },
      {
        "scenarioId": "AC-12.3-04",
        "contracted": "Release/net10.0",
        "executed": "Debug/net11.0",
        "reason": "24 November execution rules: producer-selected source-mapping Debug/net11.0 configuration."
      },
      {
        "scenarioId": "AC-12.3-05",
        "contracted": "Release/net10.0",
        "executed": "Debug/net11.0",
        "reason": "24 November execution rules: producer-selected source-mapping Debug/net11.0 configuration."
      }
    ],
    "waivedScenarios": [
      {
        "id": "AC-12.3-08",
        "state": "waived",
        "decision": "Owner decision 2026-11-27 under 24 November execution rules: per-story v2 final record is waived (never PASS). Story 12.4 consumes derived-key-correctness-proof-v1.json alongside Story 12.3's done spec, sprint row, and commit."
      }
    ]
  },
  "adrAndMethod": {
    "adrPath": "docs/adrs/0005-conversation-derived-key-lifecycle.md",
    "adrSha256": "2c946907e438850b643f17db704e702c71ece3b7a2826c113b1251df5a0cf068",
    "decisionPath": "docs/release-evidence/derived-key-lifecycle-decision-v1.json",
    "decisionSha256": "cddf2b9bd5ee5869278247800a1c657399d2b4c431029a9741afd59ea98d9721",
    "decisionSignablePayloadSha256": "13943cc3b30e3183af09ba5549b0984a4d7170db2e2929c1b85658c22514bbbe",
    "methodPath": "docs/release-evidence/sm-c2-measurement-method-v2.json",
    "methodSha256": "bdb9601a4797cbef81fea9907bbea787290e2f9920001f8d81f0b29f0edcdfef",
    "methodSignablePayloadSha256": "7d6b2d7a6049a80eda5a578ddf097fa5a0eb0a910327dc9227791f2080174bff",
    "frozenBenchmarkPath": "tests/Hexalith.Conversations.IntegrationTests/Performance/SmC2HotPathBenchmark.cs",
    "frozenBenchmarkSha256": "f02c4b5d103c591656d4d78181269ef3981e9af6f757200632d13a4038697eff",
    "noSmC2VerdictIssued": true
  },
  "productionPathInventory": [
    {
      "path": "src/Hexalith.Conversations.Server/Hydration/ConversationReadHydrationService.cs",
      "sha256": "5c2a24d6689daf888ca04758882fa097b455dce48d8ffbafa6225dea69d94fc1",
      "role": "response-hydration"
    },
    {
      "path": "src/Hexalith.Conversations.Server/Projections/ConversationDetailValidationHeader.cs",
      "sha256": "7331140f3ca7717131cbc156370f73d654fce7e6f2a284f65dfc4049f219a5ba",
      "role": "page-validation-detail-header-dto"
    },
    {
      "path": "src/Hexalith.Conversations.Server/Projections/ConversationDetailValidationHeaderConverter.cs",
      "sha256": "2e7ef667f9c9d961e86551046fe0891294184da4ae7af849d6bd36d539765fea",
      "role": "page-validation-detail-header-converter"
    },
    {
      "path": "src/Hexalith.Conversations.Server/Projections/ConversationIndexGenerationToken.cs",
      "sha256": "953846524ecf2c267000b4b85e5fd48f003811fdbc94c2f522fd117346dcd6af",
      "role": "streaming-canonical-generation-token"
    },
    {
      "path": "src/Hexalith.Conversations.Server/Projections/ConversationPageValidationFields.cs",
      "sha256": "90df57abf12b5d1658114d00bfa4e06acea41e463d6a8a00bebd096e5e44a38d",
      "role": "page-validation-persisted-fields"
    },
    {
      "path": "src/Hexalith.Conversations.Server/Projections/ConversationPageValidationRecord.cs",
      "sha256": "6aef33287c52da214856805f304f50d6c21ee6c7baf5ba7c5929ac4471ba9c00",
      "role": "page-validation-record-dto"
    },
    {
      "path": "src/Hexalith.Conversations.Server/Projections/ConversationPageValidationRecordConverter.cs",
      "sha256": "bf6c69c6e0b00bf0c5e34b40c1a7bd7843358a27fad3c791860cda5e5e564ffe",
      "role": "page-validation-record-converter"
    },
    {
      "path": "src/Hexalith.Conversations.Server/Projections/ConversationProjectionIndexLookupConverter.cs",
      "sha256": "2b972bfe041bdadb0249b084bb46aaf7a982895c397f77634e77e7f2ea747324",
      "role": "targeted-utf8-index-lookup-converter"
    },
    {
      "path": "src/Hexalith.Conversations.Server/Projections/ConversationProjectionIndexLookupResult.cs",
      "sha256": "0095b33233726248e3f2c71d8f22c0d743ca6e236d9228dde8c6c2269a31e785",
      "role": "targeted-utf8-index-lookup-dto"
    },
    {
      "path": "src/Hexalith.Conversations.Server/Projections/ConversationProjectionIndexLookupScope.cs",
      "sha256": "fc0ff5f20ddd0118341ed30473824ded70bd8f0e3a99c32d230bb9bbbcd6a4e3",
      "role": "targeted-utf8-index-lookup-scope"
    },
    {
      "path": "src/Hexalith.Conversations.Server/Projections/ConversationProjectionIndexLookupTarget.cs",
      "sha256": "90a3aa8c1bde0b03db46eb0ea3db77d1b24bf0867e001bcec2a12f8ec4c39f19",
      "role": "targeted-utf8-index-lookup-target"
    },
    {
      "path": "src/Hexalith.Conversations.Server/Projections/ConversationProjectionIndexReadModel.cs",
      "sha256": "7b9a5efa5d2313b36813a89230c189c1eee8c2f5eab3a3776094b5854084e6bb",
      "role": "v2-tenant-index-model"
    },
    {
      "path": "src/Hexalith.Conversations.Server/Projections/ConversationProjectionIndexSnapshot.cs",
      "sha256": "6c7efaa8c4bd89dc43a446ccb6f9d7c2a72d93d2e2a051da27b46459f009179c",
      "role": "tenant-index-snapshot"
    },
    {
      "path": "src/Hexalith.Conversations.Server/Projections/ConversationProjectionJsonValidation.cs",
      "sha256": "46dbd4d5eae093065f949dffb1f8070b376e3c360862a6f0871c9a135047bf33",
      "role": "streaming-json-validation"
    },
    {
      "path": "src/Hexalith.Conversations.Server/Projections/ConversationProjectionReadModelKeys.cs",
      "sha256": "eeefb74362c920227bc8d3cb7c7319b8a5f2006863c8d371c87b6d7415272dd6",
      "role": "immutable-derived-key-grammar"
    },
    {
      "path": "src/Hexalith.Conversations.Server/Projections/ConversationProjectionReadModelWriter.cs",
      "sha256": "8beae462a98ae17cf0650aaa0527c34bdf5ee6e6d886ed5b175cb81765a46f91",
      "role": "v2-tenant-index-writer"
    },
    {
      "path": "src/Hexalith.Conversations.Server/Projections/ConversationProjectionReadStore.cs",
      "sha256": "5e64ca9132c3ec0af9fcde0987dbc4de85be1390a5821e4c2c4ef0804b0f8b4b",
      "role": "fail-closed-projection-read-store"
    },
    {
      "path": "src/Hexalith.Conversations.Server/Projections/IncrementalHashBufferWriter.cs",
      "sha256": "2a7abdf3671733ac6b94328dddbc4f09e35dbe381da672bb42862763ebed90bb",
      "role": "pooled-incremental-hash-buffer-writer"
    },
    {
      "path": "src/Hexalith.Conversations.Server/Queries/ConversationQueryHandler.cs",
      "sha256": "622a586c347e63b30edede8e3a55f854f96afb4ee90b9592c05f1e7699d21a53",
      "role": "tenant-safe-list-and-open-query-handler"
    }
  ],
  "publicContract": {
    "snapshotPath": "docs/release-evidence/public-contract-shape-bounded-read-v4.json",
    "snapshotSha256": "4de710b386ff63a2316c603e40556bc78b0f61bbf1635a419cf0d436a1353d74",
    "frozenSnapshots": [
      {
        "path": "docs/release-evidence/public-contract-shape-baseline-v1.json",
        "sha256": "ebfc2f67e90ecc8a7734719c6e2673b6e8392ab2cae9956a8e98b7bf769acfca"
      },
      {
        "path": "docs/release-evidence/public-contract-shape-story-9.2-v2.json",
        "sha256": "0160a2be428c681d22c014afa109fc80eb97706fe6f47367ac571b9a9a7595f8"
      },
      {
        "path": "docs/release-evidence/public-contract-shape-story-6.4-v3.json",
        "sha256": "ee61d0e210e5d43b9ae906e0ed422cd791d24722c5074c995bf14fea3c5041ec"
      },
      {
        "path": "docs/release-evidence/public-contract-shape-story-6.4-v3-review.json",
        "sha256": "721eed2082089f61a7b4105bfbca263ff9e3136180ca49c2703ce1f887127c62"
      }
    ],
    "driftDetected": false
  },
  "lanes": {
    "unit": {
      "lane": "unit",
      "path": "artifacts/v9/12.3/AC-12.3-02.trx",
      "sha256": "f1c7cf1bf0337d089ad405454ea9ee7c34699ea78c9a531e6669da065ae9cb89",
      "boundCommit": "be6e87cef84f3c01492cdc426b64fd224a1975cf",
      "serverAssemblySha256": "49ac9610f1dd439ce2d1b91af5b1b27d10d0b86da312bf3178b2d10aa9e2bb7b",
      "testAssemblySha256": "3462b313f61c3f4b0d768ba88b084bd7951ef3b9e6512783e9e7cf1920d73604",
      "total": 1,
      "passed": 1,
      "failed": 0,
      "skipped": 0,
      "notRun": 0,
      "outcome": "PASS"
    },
    "integration": {
      "lane": "integration",
      "path": "artifacts/v9/12.3/integration.trx",
      "sha256": "f71349091127f1c20c3b369b889af22335aca643985b0557af7f85a8010fd83c",
      "boundCommit": "be6e87cef84f3c01492cdc426b64fd224a1975cf",
      "serverAssemblySha256": "49ac9610f1dd439ce2d1b91af5b1b27d10d0b86da312bf3178b2d10aa9e2bb7b",
      "testAssemblySha256": "f429e05ffd6e33580b8f00dc7e85c8035b397499628b574895a5de3f7954279e",
      "total": 5,
      "passed": 5,
      "failed": 0,
      "skipped": 0,
      "notRun": 0,
      "outcome": "PASS"
    },
    "dapr": {
      "lane": "dapr",
      "path": "artifacts/v9/12.3/dapr.trx",
      "sha256": "c2a12ae45d892f3be169fab287bc134290c1ae22f556cc454a490ac6ac62bd8d",
      "boundCommit": "be6e87cef84f3c01492cdc426b64fd224a1975cf",
      "serverAssemblySha256": "49ac9610f1dd439ce2d1b91af5b1b27d10d0b86da312bf3178b2d10aa9e2bb7b",
      "testAssemblySha256": "df1a0ad26a90c40306712d85bf97f36129de7747511f6c90d0d651ee6481c9f9",
      "total": 5,
      "passed": 5,
      "failed": 0,
      "skipped": 0,
      "notRun": 0,
      "outcome": "PASS"
    }
  },
  "mutationLedger": [
    {
      "id": "M01-fanout-unbounded",
      "blockerCode": "DERIVED_KEY_FANOUT_UNBOUNDED",
      "category": "bounded-reads",
      "enforcedBy": "AC-12.3-01 + AC-12.3-07"
    },
    {
      "id": "M02-invalid-state-fail-closed",
      "blockerCode": "DERIVED_STATE_FAIL_CLOSED_VIOLATION",
      "category": "invalid-derived-state",
      "enforcedBy": "AC-12.3-02 + AC-12.3-07"
    },
    {
      "id": "M03-read-side-repair",
      "blockerCode": "READ_SIDE_REPAIR_ATTEMPTED",
      "category": "read-repair-prohibition",
      "enforcedBy": "AC-12.3-02 + AC-12.3-06 + AC-12.3-07"
    },
    {
      "id": "M04-tenant-disclosure",
      "blockerCode": "TENANT_DISCLOSURE",
      "category": "tenant-isolation",
      "enforcedBy": "AC-12.3-03 + AC-12.3-04 + AC-12.3-07"
    },
    {
      "id": "M05-replay-nondeterministic",
      "blockerCode": "REPLAY_NONDETERMINISTIC",
      "category": "replay-determinism",
      "enforcedBy": "AC-12.3-03 + AC-12.3-07"
    },
    {
      "id": "M06-derived-key-transition-unsafe",
      "blockerCode": "DERIVED_KEY_TRANSITION_UNSAFE",
      "category": "key-grammar-and-migration",
      "enforcedBy": "AC-12.3-03 + AC-12.3-06 + AC-12.3-07"
    },
    {
      "id": "M07-dapr-lane-red",
      "blockerCode": "DAPR_CORRECTNESS_LANE_RED",
      "category": "real-dapr-redis-lane",
      "enforcedBy": "AC-12.3-04 + AC-12.3-06 + AC-12.3-07"
    },
    {
      "id": "M08-public-query-contract-drift",
      "blockerCode": "PUBLIC_QUERY_CONTRACT_DRIFT",
      "category": "public-contract-compatibility",
      "enforcedBy": "AC-12.3-05 + AC-12.3-06 + AC-12.3-07"
    },
    {
      "id": "M09-correctness-gate-red",
      "blockerCode": "CORRECTNESS_GATE_RED",
      "category": "proof-and-predecessor-gate",
      "enforcedBy": "AC-12.3-06 + AC-12.3-07"
    }
  ],
  "replayAndRollback": {
    "replayDeterminismVerified": true,
    "rollbackStrategy": "redeploy-then-rebuild",
    "reverseWriteAllowed": false,
    "readRepairAllowed": false,
    "storyRollbackBoundary": "revert the exact Story 12.3 production migration as one unit and remove its tests/proof/record; derived state is rebuilt from EventStore under ADR rollback, never reverse-written. Retain Stories 12.1-12.2."
  }
}
```
