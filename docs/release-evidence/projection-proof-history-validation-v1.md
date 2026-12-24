# Historical projection proof validation — Checkpoint A

Historical PASS. Zero current heads. Current readiness remains blocked.
This decision grants no release authority, waiver or hold lift.

Release owner Jérôme Piquot approved the lifecycle on 2026-12-24T16:27:56Z.

- ADR 0004 SHA-256 a88ab0ceb9799a920924adaaea2c9e44e19b846b4dc156fe24b059759f1c6ba6
- Chain schema SHA-256 a97a5576275446cc60d55cad46b9dc6627f09aa8438f39d86c7bf88a02b3bdbe
- Validation schema SHA-256 d6b7b4685ac31164b338c948f0940d964e8376860b73ecf64d9e3f79340e468c
- Reviewed payload SHA-256 51656f05f29485657da1f8bb15001a703a6cc64fe487baf87c821a7b8e6995ef
- Committed HEAD aa7c33f433d776c3c856e2b8e1b4474f59ddd55b
- Committed tree 284cf12c92d69f4ba81e785e174a0e7d9fdc76bb

## Historical verification

Production 856ee997cd35eb1d432fcb288a75a7b5bf3c5b58 supplied 24 production and 16 test files.
Finalization 850228fcbd99ea35005fb329100e930d83b222c1 supplied the amended test.
EventStore e645901928eed9759e28e1086f23dc96875c3ac3 supplied eight files.
Story 6.2 resolved 114 bound blobs, five removed paths, 67 evidence identities and four signed v1 bindings.
The original promotion recorded zero blockers and four undeclared-gitlink warnings.

| Run | Passed | Failed | Skipped |
| --- | ---: | ---: | ---: |
| deterministic-dispatch | 27 | 0 | 0 |
| gateway-boundary | 2 | 0 | 0 |
| population-boundary | 2 | 0 | 0 |

## Immutable predecessors

| Path | SHA-256 |
| --- | --- |
| _bmad-output/implementation-artifacts/6-2-migrate-conversations-to-platform-owned-hosting.md | 1b87966f2b48d18c1f1d642e679febca26bbc591e8f270e6deb96393ea39034e |
| docs/release-evidence/oq-2-target-interpretation-decision-v1.json | 06281924d9760f05f638c4a74661de9cd973f88c773d7ad3263ee25a830a3e06 |
| docs/release-evidence/oq-2-target-interpretation-decision-v1.md | 02e4d10f6ed18850870d7699c31bab633b25208feb75e0f49edd9ba52fcbcde1 |
| docs/release-evidence/projection-read-store-population-proof-v2-binding-resolution.json | dec9b003f0ffb6550a15494c388548cb34adc3c25e4635e21651f50997638a0a |
| docs/release-evidence/projection-read-store-population-proof-v2-deterministic.xunit.xml | c8cbdb09e25548652735535d1b55e86d0f2ccc1c424747c305b339f6068d8f0d |
| docs/release-evidence/projection-read-store-population-proof-v2-gateway.xunit.xml | 1286dfd3a70fc7e813ef691a64c066e2b86c14fbd730f6083253f235370d18cf |
| docs/release-evidence/projection-read-store-population-proof-v2-population.xunit.xml | 755faa6623fad04e0930662f143a9197abc58efd795a8a67e4f1db91b804df7f |
| docs/release-evidence/projection-read-store-population-proof-v2.json | b4bcdb5b181be66780f251ad8a3b563b7554e34e0fb4d255d46a3a17addfaf7c |
| docs/release-evidence/projection-read-store-population-proof-v2.md | 58a26b85d7812ad513e8260a40f012f8de8214364db1e2a2ab78ffa407348c40 |
| docs/release-evidence/story-7.4-final-record-v2.json | 1739a8daf93955fe31050b659151f1d45a8555ff58fe3a130b8a389c049d8290 |
| docs/release-evidence/story-7.4-final-record-v2.md | 9d848d6d5fd62841885f363e244fec86473469658bde2b7a6c96f189c3fc64ac |
| docs/release-evidence/story-9.2-final-record-v2.json | 46d2e2df3ca74e1dad7eafa782ac1e294e1eafcd4e43b14177ddf8a411bf0453 |
| docs/release-evidence/story-9.2-final-record-v2.md | a1eba0ad19441d21a92ee146dda7865768baeda2507ca9d98d5ea4ba20813169 |
| docs/release-evidence/success-metric-report-and-attestation-v1-release-owner-decision.json | 8091f6c26251420242a491cad100472dc1604a7163cc9d8df51bb1c742844856 |
| docs/release-evidence/success-metric-report-and-attestation-v1-release-owner-decision.md | a73077c0b5416c5085796c2e808a45efe09f5eb6a4ddf852214ecc93a9209e0b |
| docs/release-evidence/success-metric-report-and-attestation-v1.json | 062ca0c7bc94279007077bda59eae867d21c12da2ffc0b59a0f389b99067e0fe |
| docs/release-evidence/success-metric-report-and-attestation-v1.md | aa7e52c11ce36fc2c9ea953e275c654e7f312016c990cb20be16666d87f9a2cd |

## Promotion gitlinks

29def441408becfbbbdc5c59b9af14a7717cb21f → 856ee997cd35eb1d432fcb288a75a7b5bf3c5b58

| Path | Old mode and object | New mode and object |
| --- | --- | --- |
| references/Hexalith.AI.Tools | 160000 991e8ea1b39bfb8170aea9a6857c25c7c69176c1 | 160000 859d53b792e1db9562b0ff66dbc335f418a688be |
| references/Hexalith.Builds | 160000 0b8f0c83263b7150c98341ceca8cd3cd8404a375 | 160000 e85a319ecd80f82c3090c49979d4580f07697742 |
| references/Hexalith.Commons | 160000 427530e27eab40b12e85832698da6962fd0c5a48 | 160000 f2b5f1b12b478dce902756876138a60cde4fde65 |
| references/Hexalith.EventStore | 160000 b2d3402552fbadf529c220fcc739da9d06d285fe | 160000 e645901928eed9759e28e1086f23dc96875c3ac3 |
| references/Hexalith.FrontComposer | 160000 7870526090a8596082e3df034ecacf4c07881a04 | 160000 b6efcad5b293017f9805e4fc7dc982b92abff678 |
| references/Hexalith.Memories | 160000 b073aa577ad3006300a5d7192392bb0ca656944b | 160000 a1f64d552f843ed299cb95ef4ffa18b81516a2fb |
| references/Hexalith.Tenants | 160000 4a9124ec174179652d9480ea56e70f97f8a45a37 | 160000 625061bd4858d34263c2deef6a705742ac68ed37 |

## Production to closure

856ee997cd35eb1d432fcb288a75a7b5bf3c5b58 → e480c3f3176cdc3d911baf91eb3e7a8cd38874aa

| Path | Old mode and object | New mode and object |
| --- | --- | --- |
| references/Hexalith.Builds | 160000 e85a319ecd80f82c3090c49979d4580f07697742 | 160000 0e51a2115581028c8d9ab9395a93dd186ee51071 |
| references/Hexalith.EventStore | 160000 e645901928eed9759e28e1086f23dc96875c3ac3 | 160000 4843b492dff7c16a4bc74db67509263f969c78c6 |
| references/Hexalith.FrontComposer | 160000 b6efcad5b293017f9805e4fc7dc982b92abff678 | 160000 c413f12f158356598ce153e295a3b54e21a9d982 |
| references/Hexalith.Memories | 160000 a1f64d552f843ed299cb95ef4ffa18b81516a2fb | 160000 fd78b0211e8dd42127890e34d4268c783e0e7d83 |
| references/Hexalith.Parties | 160000 b316dab5cf27d9f80a662b5b3cd6c5e2569adfd7 | 160000 3f80b002dc1928abed1f1e97c0c50ac2212b73cd |
| references/Hexalith.Projects | 160000 2cbc54d04f3151a63fa5fde6fe04688fc898bab9 | 160000 d15d83e87ea4b46b87a47b9b2e72b7f47a85eb20 |
| references/Hexalith.Tenants | 160000 625061bd4858d34263c2deef6a705742ac68ed37 | 160000 2cd7edf5088c54bbeced37d2f8164c36889b7cac |
| .agents/skills/bmad-code-review/steps/step-04-present.md | 100644 9d5622ac3be6e8cd759f97a5bb2c4475f2002098 | 100644 cd734716f6fca32e3b17693eaf567d8fe896c43a |
| .agents/skills/bmad-dev-story/SKILL.md | 100644 7e09aaf60c8d54e817c0146a1e94031b240f9e69 | 100644 cfcd124b3a594d0c3d98f466814f566833e68ddd |
| .agents/skills/bmad-quick-dev/render.py | 100644 480defbfeb2363652443f419eac262f47167a00d | 100644 d50791fc637acdfbc6c98a1d34ebf7cc28add05e |
| .agents/skills/bmad-quick-dev/step-05-present.md | 100644 b8536b09b3706a89c0b35720dc158ed9111352a1 | 100644 8bd08e2d7b967f8cad6e59e9e980db614511506e |
| .agents/skills/bmad-quick-dev/step-oneshot.md | 100644 8ce0bcf0696e81b885e02f9c3f33e82dd1ec1364 | 100644 c0e1399ad3bbbd7782129d8f7be8f0e508bb6386 |
| .claude/skills/bmad-code-review/steps/step-04-present.md | 100644 9d5622ac3be6e8cd759f97a5bb2c4475f2002098 | 100644 cd734716f6fca32e3b17693eaf567d8fe896c43a |
| .claude/skills/bmad-dev-story/SKILL.md | 100644 7e09aaf60c8d54e817c0146a1e94031b240f9e69 | 100644 cfcd124b3a594d0c3d98f466814f566833e68ddd |
| .claude/skills/bmad-quick-dev/render.py | 100644 480defbfeb2363652443f419eac262f47167a00d | 100644 d50791fc637acdfbc6c98a1d34ebf7cc28add05e |
| .claude/skills/bmad-quick-dev/step-05-present.md | 100644 b8536b09b3706a89c0b35720dc158ed9111352a1 | 100644 8bd08e2d7b967f8cad6e59e9e980db614511506e |
| .claude/skills/bmad-quick-dev/step-oneshot.md | 100644 8ce0bcf0696e81b885e02f9c3f33e82dd1ec1364 | 100644 c0e1399ad3bbbd7782129d8f7be8f0e508bb6386 |
| _bmad-output/implementation-artifacts/6-2-migrate-conversations-to-platform-owned-hosting.md | 100644 d844c8a873a5f10836db37ed8939f3df82f206b2 | 100644 c2ec3f3442d49dd38ba2cb88d605bab989e2f963 |
| _bmad-output/implementation-artifacts/deferred-work.md | 100644 652bfcda1504c302530911e3d9f35e77ce8da41e | 100644 a52eaa5f786afb59886ad5ca660674ba37ee59e6 |
| _bmad-output/implementation-artifacts/sprint-status.yaml | 100644 340421b0ed443740d501206601e7954d82b70b6a | 100644 1642503929a9ff40b2d049e02dbf34d98e66588b |
| _bmad/render/bmad-quick-dev/step-05-present.md | 100644 fcab17ec90e955a7aa165e709deba4c54d20408c | 100644 51cc95ca21b7860857eccad4d0580207b0188e3f |
| _bmad/render/bmad-quick-dev/step-oneshot.md | 100644 ee52441cb523de6f7240bae530df485e7f322399 | 100644 e0e555498bd618c407acde8da00d8e358b599ad0 |
| _bmad/scripts/generate_story_record.py | 100755 1ca1b96f23986243e7e57af58cfbfd1c0d21e363 | 100755 dc7b1ff198a5cafb0884ccb52282fc05a44d010d |
| _bmad/scripts/tests/test_generate_story_record.py | 100644 efc828b6c156a599f3d0b3bfadc319ee62cbaf95 | 100644 923c0e820d8f9832e4caeef59c0018e963fbffd6 |
| docs/release-evidence/projection-read-store-population-proof-v2.json | 100644 d83052128b7e1a0dd6d4070d6c30a6b7def8a316 | 100644 61039ef2afc84f9c9429f4c0c021260b01ad58ef |
| docs/release-evidence/projection-read-store-population-proof-v2.md | 100644 b8c618cc77b9501edfc48e601d948f2446458e22 | 100644 4c2dadf8f1f6bc2244f80b58b5cea7e8b727a5d3 |
| docs/release-evidence/sm-c2-hot-path-post-v1.json | 100644 38312cc0e848a7de77805e8664a19f9d591b236a | 100644 0c172f7e6f10baaa9caae38ed449e40df05d4509 |
| docs/release-evidence/sm-c2-hot-path-post-v1.md | 100644 ebc565ffe2b1d32f8e23a4ec2158692ae2a0e5a8 | 100644 f0d00965e71408376156236fe581db60c4f3c4ea |
| docs/runbooks/story-final-record-generation.md | 100644 2c088d3bc734996504d2c1a90da7d16e17de2802 | 100644 3b49e70dbe568e024eeedf41d6190442ded5ad6b |
| tests/Hexalith.Conversations.AppHost.Tests/ConversationsAppHostRuntimeBoundaryTest.cs | 100644 67ff3c7f4c5e7e12d67980f64ce04969d92eab33 | 100644 f6c4e76666b56f5e7e52fb28935b8d1936b3caef |
| tests/Hexalith.Conversations.Conformance.Tests/StoryFinalRecordGenerationValidationTest.cs | 100644 1aed0de94ab7fb9dde46a6f3fd87cc13b1311b60 | 100644 502aaa6a27863985afb099b307136104aaa0a3ce |

## Story candidate to closure

2971ab79efcf3ef11d4fba7b9139d7cae457a3f9 → e480c3f3176cdc3d911baf91eb3e7a8cd38874aa

| Path | Old mode and object | New mode and object |
| --- | --- | --- |
| references/Hexalith.Builds | 160000 e85a319ecd80f82c3090c49979d4580f07697742 | 160000 0e51a2115581028c8d9ab9395a93dd186ee51071 |
| references/Hexalith.EventStore | 160000 e645901928eed9759e28e1086f23dc96875c3ac3 | 160000 4843b492dff7c16a4bc74db67509263f969c78c6 |
| references/Hexalith.FrontComposer | 160000 b6efcad5b293017f9805e4fc7dc982b92abff678 | 160000 c413f12f158356598ce153e295a3b54e21a9d982 |
| references/Hexalith.Memories | 160000 a1f64d552f843ed299cb95ef4ffa18b81516a2fb | 160000 fd78b0211e8dd42127890e34d4268c783e0e7d83 |
| references/Hexalith.Parties | 160000 b316dab5cf27d9f80a662b5b3cd6c5e2569adfd7 | 160000 3f80b002dc1928abed1f1e97c0c50ac2212b73cd |
| references/Hexalith.Projects | 160000 2cbc54d04f3151a63fa5fde6fe04688fc898bab9 | 160000 d15d83e87ea4b46b87a47b9b2e72b7f47a85eb20 |
| references/Hexalith.Tenants | 160000 625061bd4858d34263c2deef6a705742ac68ed37 | 160000 2cd7edf5088c54bbeced37d2f8164c36889b7cac |
| _bmad-output/implementation-artifacts/6-2-migrate-conversations-to-platform-owned-hosting.md | 100644 247376355413b63c13e5e64cd6b6521e6b1480f4 | 100644 c2ec3f3442d49dd38ba2cb88d605bab989e2f963 |
| _bmad-output/implementation-artifacts/sprint-status.yaml | 100644 835f7a136442032fb11738ba9af8eb79755aa0f6 | 100644 1642503929a9ff40b2d049e02dbf34d98e66588b |

## Closure to committed HEAD within the historical inventory

e480c3f3176cdc3d911baf91eb3e7a8cd38874aa → aa7c33f433d776c3c856e2b8e1b4474f59ddd55b

| Path | Old mode and object | New mode and object |
| --- | --- | --- |
| references/Hexalith.AI.Tools | 160000 859d53b792e1db9562b0ff66dbc335f418a688be | 160000 7a3614d04561da0da044d9b26eff6011333880e7 |
| references/Hexalith.Builds | 160000 0e51a2115581028c8d9ab9395a93dd186ee51071 | 160000 2856ebb36645506e580277fee2cbc6fef3a8c3a4 |
| references/Hexalith.Commons | 160000 f2b5f1b12b478dce902756876138a60cde4fde65 | 160000 43c6a4dbf274f9ac2e7e1a292eeb3e01a3775716 |
| references/Hexalith.EventStore | 160000 4843b492dff7c16a4bc74db67509263f969c78c6 | 160000 a4790079368b969986f846cf5bb7742aa775b676 |
| references/Hexalith.Folders | 160000 6d392d71dad3344b82ec6c1c93dd64a05347e1f5 | 160000 931da9dc81dcc30dfc5eb0e83ce29d01208d3b46 |
| references/Hexalith.FrontComposer | 160000 c413f12f158356598ce153e295a3b54e21a9d982 | 160000 bd07c121e3f8e97a8a600ddbd600132ed340a5a2 |
| references/Hexalith.McpCli | absent | 160000 881daa6fd9e1a5262f64569c3cf18f0b8aa475bd |
| references/Hexalith.Memories | 160000 fd78b0211e8dd42127890e34d4268c783e0e7d83 | 160000 ec5e505b574b55356d3a66bf34e29c38ab5a8ee9 |
| references/Hexalith.Parties | 160000 3f80b002dc1928abed1f1e97c0c50ac2212b73cd | 160000 4bc70be73b57ff629cdcb706697cf618de2bfba5 |
| references/Hexalith.Platform | absent | 160000 a07e8cbd6801ba292c0e06a4460bd7b8218421d7 |
| references/Hexalith.Projects | 160000 d15d83e87ea4b46b87a47b9b2e72b7f47a85eb20 | 160000 fa955a4591973150a86a8727ed65249548a4a2cb |
| references/Hexalith.Tenants | 160000 2cd7edf5088c54bbeced37d2f8164c36889b7cac | 160000 2869dcfea89010304ff77849d8c0820fed9d552e |
| .agents/skills/bmad-code-review/steps/step-04-present.md | 100644 cd734716f6fca32e3b17693eaf567d8fe896c43a | absent |
| .agents/skills/bmad-dev-story/SKILL.md | 100644 cfcd124b3a594d0c3d98f466814f566833e68ddd | absent |
| .agents/skills/bmad-quick-dev/render.py | 100644 d50791fc637acdfbc6c98a1d34ebf7cc28add05e | absent |
| .agents/skills/bmad-quick-dev/step-05-present.md | 100644 8bd08e2d7b967f8cad6e59e9e980db614511506e | absent |
| .agents/skills/bmad-quick-dev/step-oneshot.md | 100644 c0e1399ad3bbbd7782129d8f7be8f0e508bb6386 | absent |
| .claude/skills/bmad-code-review/steps/step-04-present.md | 100644 cd734716f6fca32e3b17693eaf567d8fe896c43a | absent |
| .claude/skills/bmad-dev-story/SKILL.md | 100644 cfcd124b3a594d0c3d98f466814f566833e68ddd | absent |
| .claude/skills/bmad-quick-dev/render.py | 100644 d50791fc637acdfbc6c98a1d34ebf7cc28add05e | absent |
| .claude/skills/bmad-quick-dev/step-05-present.md | 100644 8bd08e2d7b967f8cad6e59e9e980db614511506e | absent |
| .claude/skills/bmad-quick-dev/step-oneshot.md | 100644 c0e1399ad3bbbd7782129d8f7be8f0e508bb6386 | absent |
| Hexalith.Conversations.slnx | 100644 247c9eaef7e0aea7b2dd4da929d8225b28196324 | 100644 8a873695a8ac4dc5b5df573cb8c52d2172ef2283 |
| README.md | 100644 e7cc776f1477b634e8f23aa0f246fb63ca2f80d3 | 100644 ae56a16466bff788427658f7eac923a1cbbc833c |
| _bmad-output/implementation-artifacts/6-2-migrate-conversations-to-platform-owned-hosting.md | 100644 c2ec3f3442d49dd38ba2cb88d605bab989e2f963 | absent |
| _bmad-output/implementation-artifacts/6-8-generate-the-final-story-record-mechanically-from-measured-state.md | 100644 ca9d551851af2e28d086654200baf04815e3c7e1 | absent |
| _bmad-output/implementation-artifacts/deferred-work.md | 100644 a52eaa5f786afb59886ad5ca660674ba37ee59e6 | absent |
| _bmad-output/implementation-artifacts/epic-6-context.md | 100644 5bd653994eaaf9c2054aa78f1995d808c5f234b2 | absent |
| _bmad-output/implementation-artifacts/spec-6-2-migrate-conversations-to-platform-owned-hosting-2.md | 100644 d14412197a15132b18486b8b9fa2a05903dbb0f4 | absent |
| _bmad-output/implementation-artifacts/spec-6-2-migrate-conversations-to-platform-owned-hosting.md | 100644 c7518a9b77bcf4420bc74c00db944c07befc8fe6 | absent |
| _bmad-output/implementation-artifacts/sprint-status.yaml | 100644 1642503929a9ff40b2d049e02dbf34d98e66588b | absent |
| _bmad-output/planning-artifacts/architecture.md | 100644 a4b38dae94accf7e2939e6390cb50fc6689ec2fd | absent |
| _bmad-output/planning-artifacts/prds/prd-Conversations-2026-06-02/epics.md | 100644 c5468650c541877eac29df87014f4888a6a613cd | absent |
| _bmad-output/planning-artifacts/sprint-change-proposal-2026-07-28-conformance-oracle-tiering.md | 100644 783fdde2e1c793b31e9c595c0e5c29a460bc2d28 | absent |
| _bmad-output/planning-artifacts/sprint-change-proposal-2026-07-28-evidence-boundary-validation-pattern.md | 100644 104d739736e28098d08fb1a5c15205aa15e6d2d2 | absent |
| _bmad-output/planning-artifacts/sprint-change-proposal-2026-07-28-release-owner-decision-ledger-closure.md | 100644 50d1818ceaf24525cc6722a4c356de4b05b1f640 | absent |
| _bmad-output/planning-artifacts/sprint-change-proposal-2026-07-28.md | 100644 4b9ea5a4911454a024beae3c9ccfe01a6f238a21 | absent |
| _bmad-output/planning-artifacts/sprint-change-proposal-2026-07-31-sm-c2-threshold-and-v4-restoration.md | 100644 d80849d39f7ea93064170fc99c3d1c1b06fd6e2b | absent |
| _bmad/scripts/generate_story_record.py | 100755 dc7b1ff198a5cafb0884ccb52282fc05a44d010d | absent |
| _bmad/scripts/tests/test_generate_story_record.py | 100644 923c0e820d8f9832e4caeef59c0018e963fbffd6 | absent |
| _bmad/scripts/tests/test_verify_submodule_promotion.py | 100644 a345663d21e1daa17ab30c7f819a8bd2b3c577a1 | absent |
| docs/release-evidence/projection-read-store-population-proof-v2-binding-resolution.json | absent | 100644 6418d7a9a9eedc0bedde229ee8d363446cbfd332 |
| docs/release-evidence/story-7.4-final-record-v2.json | absent | 100644 568205f9374ae587e30643a1d2cbb20c726e2335 |
| docs/release-evidence/story-7.4-final-record-v2.md | absent | 100644 da490df3c1ac22c347860133c0900d2933071f68 |
| docs/release-evidence/story-9.2-final-record-v2.json | absent | 100644 fdf2eee2dec36df9c1c7e398b91caeac79482be5 |
| docs/release-evidence/story-9.2-final-record-v2.md | absent | 100644 cfc98fdadc9fb51860ef1f5de8ff6f2738c997ec |
| docs/runbooks/story-final-record-generation.md | 100644 3b49e70dbe568e024eeedf41d6190442ded5ad6b | 100644 6529d46dabd49419000fdf5871566aeb920d0a31 |
| src/Hexalith.Conversations.AppHost/ConversationsAppHostTopology.cs | 100644 06bc091bb6db265c90854e9d892347f5af3f096e | 100644 de7da7427c566de20a61eadce71ccbeabdeb86f7 |
| src/Hexalith.Conversations.AppHost/Hexalith.Conversations.AppHost.csproj | 100644 d0ed4d73ebdd702833cc095f94addc7ceb6a49f1 | 100644 27e2c03e510488a31c06255eb77294f4c8236203 |
| src/Hexalith.Conversations.Server/Hexalith.Conversations.Server.csproj | 100644 8cb7c07f3231c3a8426b9c9d9233d205f7b373ee | 100644 0082d08b2f2cf77dfeaec5322c2eab5c8a8f3bf6 |
| src/Hexalith.Conversations.Server/Program.cs | 100644 9ce023f5abe49ae4be993fea3cc62e84df153fc4 | 100644 7b2ab11d429a69e54299f411219a7c1899af185b |
| src/Hexalith.Conversations.Server/Projections/ConversationAsyncProjectionHandler.cs | 100644 7cbde36098b4f5317b179f6fe6386810bdea71a1 | 100644 3cb4a4e77335bf17cb118fdba48ae14dc6efa9b2 |
| src/Hexalith.Conversations.Server/Projections/ConversationProjectedReadModels.cs | 100644 ddb1668cb8f4fd9c187a88056bcf694292d75a27 | 100644 8d1413c97eee70a1190a97c7eb77ec51332be495 |
| src/Hexalith.Conversations.Server/Projections/ConversationProjectionDispatchLedger.cs | 100644 034e923baefe891685d69773b0d125cef4978d74 | 100644 3789c494a68208299ab0aff87ccf0c2cf0527c63 |
| src/Hexalith.Conversations.Server/Projections/ConversationProjectionEventDecoder.cs | 100644 5b86744801e2c033ae45ce030d0ee6cf0c851b9c | 100644 a199396ec3819f5fc487287af25b3ece07be568a |
| src/Hexalith.Conversations.Server/Projections/ConversationProjectionHandler.cs | 100644 024772b8eeb50ef595c15d8d31ecf24fb9db21bd | 100644 2bf99d8bd18d55ef9938da3d0fee394e7463ed17 |
| src/Hexalith.Conversations.Server/Projections/ConversationProjectionIndexReadModel.cs | 100644 00a7780fff67392565bcfd8ec7d57d6c6bfa375b | 100644 234889836d6db98134ca14b5e030af07d189feee |
| src/Hexalith.Conversations.Server/Projections/ConversationProjectionIndexSnapshot.cs | 100644 eaa98e9817f6ef3df3ebeed94559700fdeeaacfc | 100644 8286b6b25250bfd60041f381ce1c94de7ac66945 |
| src/Hexalith.Conversations.Server/Projections/ConversationProjectionMaterializer.cs | 100644 6ec9fdb2e1cbcb090f0f820a6fc89f914b9293a8 | 100644 7e4eb60021a8f8f8ca07858d11806cd437d250cf |
| src/Hexalith.Conversations.Server/Projections/ConversationProjectionPositionOnlyEvent.cs | 100644 97a581bec979926e27b1c0edeb4bd6f4d41c0d5e | 100644 d3e0a2f0b469261feaf43714fe5950896fb1ae9e |
| src/Hexalith.Conversations.Server/Projections/ConversationProjectionReadModelKeys.cs | 100644 2c385eb1e52dce9f300334fcba123756e96a3a62 | 100644 cd58b209e7c6fed60fc48c3abeed952e23efc39c |
| src/Hexalith.Conversations.Server/Projections/ConversationProjectionReadModelWriter.cs | 100644 5d937b0e5569164041aa8ec1e8d2163ade8e5656 | 100644 344daa61e62fa56eb1c2bcf880fb20a5b70f5a0a |
| src/Hexalith.Conversations.Server/Projections/ConversationProjectionReadService.cs | 100644 6c974c1c67bbf8c3b5be919629702eb1c8dedbbc | 100644 e4d2f5fb7629a196963ae233cfab3741cb28abc9 |
| src/Hexalith.Conversations.Server/Projections/ConversationProjectionReadStore.cs | 100644 aaad8380c45a95e993800f52cf5fc701c334b681 | 100644 78cff6faa1df2803ae9bf6b64a8e5feffeeeacfd |
| src/Hexalith.Conversations.Server/Projections/IConversationProjectionReadStore.cs | 100644 d170c9122141b6b120adf26ec6f3e7917e890d71 | 100644 1eb6de6818107e5f61361cef3c03e99eb54900ea |
| src/Hexalith.Conversations.Server/Queries/ConversationQueryHandler.cs | 100644 6ae61e17e3ded3506106cfeb7442c5a68a1ab830 | 100644 26063f83dd195063aafebfab4d0b85cd51eb5908 |
| tests/Hexalith.Conversations.AppHost.Tests/ConversationsAppHostRuntimeBoundaryTest.cs | 100644 f6c4e76666b56f5e7e52fb28935b8d1936b3caef | 100644 dc67c19a950ba58370914c78ba4da648ff7bae40 |
| tests/Hexalith.Conversations.AppHost.Tests/ConversationsAppHostTopologyTest.cs | 100644 d6839d2906b976cbfe34422ed26fc11f7d2711bc | 100644 818feb72e72ec130c875d471aa30175c789d9cda |
| tests/Hexalith.Conversations.AppHost.Tests/Hexalith.Conversations.AppHost.Tests.csproj | 100644 0681031386d891c9496745568308a315fd544fc1 | 100644 0cc1f0b2c5cafc2dc1122b8c0f5f49475bb92f5d |
| tests/Hexalith.Conversations.Conformance.Tests/ArchitecturePlanningAuthorityValidationTest.cs | 100644 d9ff665fc7ba2eefc5c894dcd4103869d7c988d3 | absent |
| tests/Hexalith.Conversations.Conformance.Tests/ConsumePromoteKeepInventoryValidationTest.cs | 100644 2a519b461895a38aff51a389e0b73ae6688ab0ef | absent |
| tests/Hexalith.Conversations.Conformance.Tests/ProjectionReadStorePopulationProofValidationTest.cs | 100644 afb8d3c3125a7921529b6e5d64f716f3df3c60db | absent |
| tests/Hexalith.Conversations.Conformance.Tests/SmC2BaselineReconstructionValidationTest.cs | 100644 e10933670a926aa2bdc1a0318a61efdd305cb55f | absent |
| tests/Hexalith.Conversations.Conformance.Tests/StoryFinalRecordGenerationValidationTest.cs | 100644 502aaa6a27863985afb099b307136104aaa0a3ce | absent |
| tests/Hexalith.Conversations.IntegrationTests/Hexalith.Conversations.IntegrationTests.csproj | 100644 d8cd9a675beffc1556b13410b4d0b83fa77fe211 | 100644 2a3e7bd427bfff5391d3e91486a2108ad4813cbe |
| tests/Hexalith.Conversations.IntegrationTests/Performance/SmC2HotPathBenchmark.cs | 100644 662b45f1bc2f929f01f6eedc2e58e763af182f4c | 100644 4fc8c0be3a16a817fcbee5c7d3bafaf600fd7a84 |
| tests/Hexalith.Conversations.IntegrationTests/Projections/ConversationGatewayLiveFixture.cs | 100644 1985dedba73adc5073295ea5f9fd0738786c9aaa | 100644 77379f381133ab788bd3fd95ca65935587e482de |
| tests/Hexalith.Conversations.IntegrationTests/Projections/ConversationProjectionGatewayDispatchLiveTests.cs | 100644 455258a703944f57e859335496a59e798de085b1 | 100644 0483166a1561c99206a8d2390ea5eb934bd38dd6 |
| tests/Hexalith.Conversations.IntegrationTests/Projections/ConversationProjectionReadStorePopulationLiveTests.cs | 100644 637ca0bacde2bbc9bb75e54dcff2341517397440 | 100644 7ba1750f853caaf611bd3b78a257c97d33d92d0a |
| tests/Hexalith.Conversations.IntegrationTests/ScaffoldSmokeTest.cs | 100644 f4a9b736ce06a1953cde8e9df0e58b6b8ed5154f | 100644 5d5aee4aab288446a25573f725f90f398a013791 |
| tests/Hexalith.Conversations.Server.Tests/Api/ConversationReadApiTest.cs | 100644 c575f21fa920dc2a8f9f66ae5dbcda961a9561a1 | 100644 a902811946d1bf4d0407842f5596251fa5022596 |
| tests/Hexalith.Conversations.Server.Tests/HostComposition/ConversationsDomainServiceHostCompositionTest.cs | 100644 1bafee2c572064bc6e6ccc00172c56b961da8e6f | 100644 4fb5437bf687297b2932a4e39ffc00b1e155e295 |
| tests/Hexalith.Conversations.Server.Tests/Projections/ConversationAsyncProjectionHandlerTest.cs | 100644 a3f7bca1b230ea5c7feb26e73a391073db114953 | 100644 b1272686c954c5062a95e8790e6436d57812236f |
| tests/Hexalith.Conversations.Server.Tests/Projections/ConversationProjectionDurableEventCoverageTest.cs | 100644 c61f0e12d780878a4428462e75d5b6b48f212970 | 100644 822d5d2c4fe2beb93c36dd418e71470913029cfc |
| tests/Hexalith.Conversations.Server.Tests/Projections/ConversationProjectionHandlerTest.cs | 100644 ba62fb7dc1a43fed684017b98d94428e52a2e2cf | 100644 458a12b23f19d5eb4dc0e7b4f4f760d7bd1d4743 |
| tests/Hexalith.Conversations.Server.Tests/Projections/ConversationProjectionReadModelPersistenceTest.cs | 100644 cd78063afaf043415843de1b25374d5b8686a0d5 | 100644 c4d33737df9f63eae40e5ee9b9737df952ca6e9c |
| tests/Hexalith.Conversations.Server.Tests/Projections/ConversationProjectionReadStoreFailClosedTest.cs | 100644 df363c87caf83003306f32b7600ce9a13d5eed3b | 100644 f895f13646776ff03fbf0a1c21fd280a649dcaca |
| tests/Hexalith.Conversations.Server.Tests/Queries/ConversationDomainQueryDispatchTest.cs | 100644 a94d5bfb72b549ed6c7ed08e827a371ded490f7a | 100644 e4c4bf3cfef1bb0dec4cac7ce5a9988a85bdba34 |
| tests/Hexalith.Conversations.Server.Tests/Queries/ConversationQueryHandlerTest.cs | 100644 73ef7b2bff5cdf6346fab74c369dcb194c4ee238 | 100644 69d1f5d516387640787dc4528573cd78c3c2fc58 |
| tests/Hexalith.Conversations.Server.Tests/Queries/ConversationQueryRegistrationTest.cs | 100644 09eb39bff9d16e6224686d07af9e309567e3e874 | 100644 1878780ea28108e025f2fdd0050a4e435fea0f86 |
| tests/README.md | 100644 f0aeb48a0cba32dbcd47e4161c5f3bf71765448b | 100644 5f163c2a69b72642e2bced5b2649ef50c13cab81 |
