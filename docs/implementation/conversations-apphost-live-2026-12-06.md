# Conversations AppHost live follow-up — 2026-12-06

This is runtime evidence for a disposable source deployment and the published
v2.4.3 client. It continues `5208c83bccef7de6962e8bb2411817a5c302d279`.
Epic 11 remains closed for v2.4.3. The retrospective verdicts and native
Platform AppHost evidence are unchanged.

## Pinned tuple

| Input | Exact selection |
| --- | --- |
| Conversations source and original runner | `e6789b314c6f96cff462ef9a2ada7570b6e22154` (v2.4.3) |
| Platform | `b4a9cda7a760929b3f7bb27e91c775158b35ae10` (v2.18.4) |
| EventStore | `39f2053ddfbad43c75ff91c4c387600a43632de1`, pristine for the reproduction and with the local gateway patch for the candidate |
| Tenants | `489f0e0b2276ee2d76dbc0e8f286daeefef5c93a` |
| Builds and mapped source preparation | `0ac0eaa59ac82b3dc823741419bc22c7f9dc4bf7`, published CLI `6.15.2+0ac0eaa59ac82b3dc823741419bc22c7f9dc4bf7` |
| Runtime tools | .NET SDK `11.0.100`, Aspire CLI `17.0.0+2d325b13709752ba6d9a943635c5e2940a2530c0`, AppHost SDK `17.0.1`, Dapr CLI `1.19.1` and runtime `1.19.3`, local Keycloak `26.6.4` |

All other mapped source roots matched the direct gitlinks of the Conversations
release commit. Mapped source preparation selected Debug. All nine host
projects built before the baseline. Both the baseline and candidate used an
isolated Aspire launch and prebuilt projects. The candidate kept the same
mapping and substituted only the gateway authentication change and the matching
Conversations AppHost template.

The candidate gateway patch SHA-256 is
`1f6fcfb19a6ca0f95d0f355861729bc3d4772b9489b2b2dcf7804de02f928fc6`.
The candidate template SHA-256 is
`5e7e12ce614883e6d1334cd2f061794f4b8bf7a53d33a11034923fbe4f5c1d32`.

Both NuGet packages came from the published feed, declared the exact v2.4.3
source commit in their NuSpec and were installed into a fresh consumer package
cache. Release consumer build completed with zero warnings and errors.

| Package | SHA-256 |
| --- | --- |
| Hexalith.Conversations.Client 2.4.3 | `1db6946e1025f0c9b2c7823a4d833b7da96ba60c6f6c4cfd82776d264fd2e58e` |
| Hexalith.Conversations.Contracts 2.4.3 | `4c1161c524c53322b6988cb331c26a53824d3c50433ed5556eae136beb2bdb60` |

## Results

- **Reproduced.** The healthy baseline gateway returned HTTP 401 for a verified
  RS256 `tenants:read` token on `POST /api/v1/streams/read` with
  `X-Hexalith-Scope: platform:tenants`. Development human JWT validation used
  HS256. The disposable issuer's TLS chain was verified. Its history client
  enabled service accounts and disabled user authentication flows.
- **Fixed at the gateway.** The gateway selects a separate verifier only for
  an RS256 bearer on the scoped stream-read action. It requires HTTPS discovery,
  exact issuer and audience, signature, lifetime, authorized client and
  `tenants:read`. The existing action still checks the requested scope and
  domain. The template derives the verifier's issuer and client from the same
  history binding. The human verifier and workload assertion policy are
  unchanged. After provisioning, the history and human operator reads each
  returned HTTP 200. Missing scope, corrupted signature and use of the
  workload-only route each returned HTTP 401. Wrong domain returned HTTP 403.
- **Both memberships passed.** The bootstrap completed. The first provision
  attempt failed with HTTP 403 because the local operator helper put a platform
  namespace in its tenant grants and lacked the two exact catalog permissions.
  The local helper now keeps the scope on the request and issues the exact
  `tenants:create` and `tenants:add-user` permissions. The same provisioning
  script then verified both completed mutations and both healthy durable
  checkpoints, one `TenantContributor` and one `TenantReader`, by strong read
  through the domain sidecar.
- **Full packaged-client journey passed.** The installed-package consumer ran
  `run.py --feed <published-package-copy> --version 2.4.3 --apphost <isolated-apphost> --fault-api-dll <prebuilt-api> --require-prebuilt`.
  The relay interrupted status confirmation only after the real gateway
  returned HTTP 202. The client received HTTP 503 `idempotency_outcome_unknown`.
  A strong read observed the committed append before retrying the same request
  through the regular API. The post-retry strong read contained exactly one
  message with the original ID. The full runner also passed its visibility,
  authorization, tenant isolation and idempotency checks.
- **Focused checks passed.** 170 EventStore tests covered history authentication,
  existing JWT setup, stream controllers and HTTP host security. All 12
  packaged-client runner checks passed across the pinned directive comparison,
  audited Release template build and focused Python checks. The comparison used
  the untouched Platform entry point and Builds catalog from the pins. It
  checked 13 SDK, property and package directives, including the six catalog
  overrides, not the native Platform executable.
- **Cleanup passed.** The run-owned AppHost stopped and the Aspire inventory
  returned to its empty baseline. The already-running disposable issuer was
  left intact for the local profile. No shared realm was changed and no
  credentials, identity values, request bodies or raw Aspire diagnostics are
  retained in this record.

## Remaining work

No live journey blocker remains for this local candidate. The owner-side
EventStore patch still needs publication and adoption before a stock gateway
can use the template's new settings. This run does not qualify deployed images,
shared or production identity, or an unmodified v2.18.4 Platform AppHost.
The existing automated directive comparison can still source its inputs from
working copies. The pinned comparison in this run does not fix that automation.
Tool and lockfile requalification remains separate and was not changed or
rerun here.
