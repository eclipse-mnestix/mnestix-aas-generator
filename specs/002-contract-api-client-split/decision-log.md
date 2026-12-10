---
title: Transport-neutral facade extraction - decision log
date: 2026-11-30
owner: Mnestix AAS Generator maintainers
reviewer: feature owner
status: draft
audience: internal - reusable guidance for separating logic and HTTP APIs
reading-time: 10 min
subject: How introducing interchangeable in-process and HTTP adapters changes contracts, errors, and delivery
---

# Transport-neutral facade extraction - decision log

## Executive Summary

Separating reusable logic from its REST API is not only a project-reference
change. The transport previously supplied behavior through status codes,
headers, serialization, cancellation, authentication, and error bodies. A
shared facade must decide which of those concepts belong to the application
contract and which remain adapter concerns. For Mnestix, successful operations
return shared models and failures use one typed, transport-neutral exception.
The in-process adapter normalizes legacy result values and implementation
exceptions into that contract. The HTTP adapter performs the inverse boundary
work by translating HTTP responses into the same exception. REST controllers
translate the shared contract back to the established API without changing
routes or payloads. Authentication, API version selection, and HTTP handlers
remain API-client configuration, not facade parameters. This document records
those decisions and a repeatable extraction sequence for other projects:
inventory transport behavior, define one canonical application contract,
implement two inverse adapters, preserve behavior with characterization tests,
then validate package dependency direction using real artifacts.

## 1. Decision record

| ID | Decision | Reason | Consequence |
|---|---|---|---|
| TD1 | Define one new consumer facade instead of exporting all internal interfaces | Internal seams do not map one-to-one to REST operations | Existing narrow interfaces remain logic implementation details |
| TD2 | Cover non-deprecated v2 capabilities only | Deprecated routes should not become a new long-lived package contract | Legacy endpoints remain hosted but unsupported by the facade |
| TD3 | Use success return models plus one typed shared exception | HTTP status codes cannot be the in-process contract, and mixed legacy failures are not interchangeable | Both adapters require explicit normalization |
| TD4 | Preserve existing namespaces for moved public types | Minimize source breakage and review noise | Package/assembly ownership changes without forced import changes |
| TD5 | Keep Newtonsoft `JObject` and `JArray` where v2 is JSON-shaped | Replacing the JSON abstraction is unrelated and high risk | The interface package depends on Newtonsoft.Json |
| TD6 | Use one exact version for all packages | Prevent incompatible contract and implementation combinations | Delivery packs and tests the artifacts as a coordinated set |
| TD7 | Support API keys directly and bearer tokens through external handlers | The API client should send credentials, not own identity-provider flows | OAuth/OIDC acquisition remains application composition |
| TD8 | Keep HTTP version, route, serialization, and status mapping in the HTTP adapter | These are transport choices | `IAasGeneratorClient` contains no URI or status-code parameters |
| TD9 | Do not add cancellation through the legacy logic stack in this feature | Correct propagation would require broad repository-adapter changes | Cancellation remains a separately scoped compatibility improvement |
| TD10 | Preserve existing logs and diagnostics while moving orchestration | Extraction should not silently remove operational evidence | No new telemetry platform is introduced |

## 2. Error-handling boundary

The shared exception carries a transport-neutral error category, a safe
consumer message, optional structured details, and an inner exception for
in-process diagnostics. An HTTP status may be retained as diagnostic metadata
by the HTTP adapter, but callers must branch on the shared category rather than
on a transport status.

| ID | Shared category | In-process source examples | REST representation | API-client translation |
|---|---|---|---|---|
| E1 | InvalidInput | validation result, argument rejection | 400 | 400 to E1 |
| E2 | Unauthorized | not applicable inside logic | 401 | 401 to E2 |
| E3 | Forbidden | remote Template source policy | 403 | 403 to E3 |
| E4 | NotFound | missing Blueprint or configuration | 404 | 404 to E4 |
| E5 | Conflict | existing AAS without overwrite | 409 | 409 to E5 |
| E6 | ValidationFailed | invalid Blueprint structure | 422 | 422 to E6 |
| E7 | DependencyFailure | repository/proxy rejection | existing mapped 4xx/5xx | preserve safe body and classify |
| E8 | InternalFailure | unhandled generation or mapping fault | 500 | 500 or malformed response to E8 |

### Error translation rules

| ID | Rule |
|---|---|
| ER1 | Never expose implementation exception text as the default user message. |
| ER2 | Preserve structured validation and per-Blueprint generation details when the existing API exposes them. |
| ER3 | Preserve the original exception as `InnerException` only in-process; do not deserialize remote stack traces. |
| ER4 | Treat an undocumented success body or malformed error body as `InternalFailure`, not as an empty successful result. |
| ER5 | Controllers map the shared category to the established HTTP contract; they do not recreate business decisions. |
| ER6 | The HTTP client maps every non-success response to the shared exception before returning control to application code. |
| ER7 | Tests cover translation in both directions, including unknown status codes and invalid JSON. |

## 3. Other transport influences

| ID | Concern | Shared contract | Adapter responsibility |
|---|---|---|---|
| TI1 | Serialization | Own request/response types and documented JSON shape | Configure Newtonsoft consistently and reject malformed bodies |
| TI2 | Authentication | No credential parameters | API client sets API key or uses configured bearer handler |
| TI3 | Authorization | Typed Forbidden/Unauthorized failures | REST host enforces policy; client translates responses |
| TI4 | API versioning | Capability semantics only | HTTP client defaults to `/api/v2` and owns route construction |
| TI5 | Status codes | Error categories, not numeric codes | Controllers and client maintain inverse mappings |
| TI6 | Headers | No transport headers | Client sends auth/content headers; host emits HTTP headers |
| TI7 | Cancellation | No new promise in this increment | HTTP requests use framework cancellation internally where available; logic remains unchanged |
| TI8 | Retries/timeouts | No automatic retry semantics | Consumer configures `HttpClient` policies; non-idempotent writes are not retried by default |
| TI9 | Observability | Operation names and safe error categories | Each adapter logs at its own boundary without duplicate business execution |
| TI10 | Streaming/files | Not present in the selected v2 facade | Future streaming requires a new explicit contract decision |

## 4. Reproducible extraction method

| ID | Step | Required evidence |
|---|---|---|
| RM1 | Inventory every supported endpoint and every existing logic method | Endpoint-to-operation matrix with gaps named |
| RM2 | Characterize current routes, payloads, statuses, auth, and side effects | Existing integration tests or new characterization tests |
| RM3 | Define one transport-neutral consumer contract | Interface and model graph compile without web dependencies |
| RM4 | Select one failure algebra | Error categories and mapping table accepted before implementation |
| RM5 | Create the contract package first | Dependency test proves no implementation/web reference |
| RM6 | Implement the in-process adapter | Tests prove legacy results/exceptions normalize to the contract |
| RM7 | Refactor controllers to call the facade | Existing endpoint tests remain green |
| RM8 | Implement the HTTP adapter | Controlled-handler tests prove request and response mappings |
| RM9 | Test substitutability | The same consumer test suite runs against both registrations where side effects can be controlled |
| RM10 | Pack real artifacts and restore clean consumers | Package graph and exact-version dependencies are inspected |
| RM11 | Run end-to-end validation | Existing deployed behavior succeeds through the packaged API |
| RM12 | Record deferred smells instead of fixing them | Findings backlog separates required boundary work from cleanup |

## 5. Review checklist for other projects

| ID | Question |
|---|---|
| RC1 | Does every facade method describe application intent rather than an HTTP route? |
| RC2 | Can the contract package compile without the web framework and either implementation? |
| RC3 | Are success and failure semantics equivalent for local and remote execution? |
| RC4 | Is each HTTP status mapped deliberately, including unknown and malformed responses? |
| RC5 | Are credentials and token acquisition outside the business interface? |
| RC6 | Are serialization settings identical to the hosted API contract? |
| RC7 | Are retries disabled or constrained for non-idempotent operations? |
| RC8 | Are package versions and dependency directions validated from `.nupkg` files? |
| RC9 | Do existing endpoint tests prove that controller thinning did not change behavior? |
| RC10 | Can application code switch adapters only through DI configuration? |

## 6. Alternatives rejected

| ID | Alternative | Rejection reason |
|---|---|---|
| AR1 | Move all existing narrow interfaces into the shared package | Several methods have no equivalent REST operation |
| AR2 | Put HTTP status codes in facade results | Leaks one transport into the in-process contract |
| AR3 | Preserve the current mixed result/exception behavior | Makes implementations compile-compatible but behaviorally different |
| AR4 | Duplicate DTOs for the API client | Creates mapping drift and two public representations of one operation |
| AR5 | Build OAuth token acquisition into the client | Couples the reusable client to an identity provider and grant flow |

## 7. Non-goals / out of scope

This decision log does not prescribe one universal error taxonomy, mandate
exceptions for every project, or require a broad facade when capability
interfaces already map cleanly across transports. It records the reasoning
pattern: choose one canonical contract and make each transport adapt to it.

## 8. Open points

No decision in this log is currently open. Changes require a new dated row in
the change log and corresponding updates to the specification and tests.

## Verified

| What | How | When |
|---|---|---|
| Existing Mnestix logic uses mixed status results and exceptions | inspected AAS creation, generation, Blueprint, Template, and configuration services | 2026-11-30 |
| Existing API supplies distinct 400, 401, 403, 404, 409, 422, and 500 behavior | controller attributes, branches, authentication handler, and endpoint tests | 2026-11-30 |
| Some existing interfaces cannot be remote implementations without redesign | method-to-endpoint comparison | 2026-11-30 |
| Decisions TD1-TD8 | confirmed by feature owner during refinement | 2026-11-30 |
| In-process normalization and inverse controller mapping | focused facade tests plus the existing 81-test web suite | 2026-11-30 |

## Change log

| Date | Change |
|---|---|
| 2026-11-30 | Initial project decision log and reusable extraction method |
| 2026-11-30 | Verified the in-process and REST sides of the inverse error mapping |
