---
title: Shared contract and API client split - specification
date: 2026-11-30
owner: Mnestix AAS Generator maintainers
reviewer: feature owner
status: draft
audience: internal - suitable for the later Eclipse pull request after review
reading-time: 7 min
subject: The required behavior and boundaries of the three Mnestix AAS Generator packages
---

# Shared contract and API client split - specification

## Executive Summary

The current `Mnestix.AasGenerator` package combines public consumer contracts
with the in-process implementation. This feature introduces
`Mnestix.AasGenerator.Interface` as the transport-neutral contract package and
`Mnestix.AasGenerator.ApiClient` as an HTTP implementation of one broad
`IAasGeneratorClient` facade. The existing `Mnestix.AasGenerator` package
provides an interchangeable in-process implementation of that same facade.
The facade covers every non-deprecated v2 capability: AAS creation, data
ingest, in-place generation, Blueprint CRUD, Template read/create, identifier
generation, and ID configuration. Successful calls return shared contract
models; failures use one typed contract exception in both implementations.
Existing public model namespaces are preserved when types move between
assemblies. The REST controllers become transport adapters over the in-process
facade and retain their current routes, status codes, authorization, and JSON
payloads. All three packages use one prerelease version, are validated as real
NuGet artifacts, and remain private during incubation.

## 1. Goal and users

**Goal G1:** allow a .NET consumer to switch between local generator logic and
the deployed REST API by changing registration, not application code.

| ID | User | Need | Outcome |
|---|---|---|---|
| US1 | .NET application developer | Use one generator abstraction | Inject `IAasGeneratorClient` |
| US2 | Embedded deployment | Execute generator logic in-process | Register `Mnestix.AasGenerator` |
| US3 | Remote deployment | Execute through the REST API | Register `Mnestix.AasGenerator.ApiClient` |
| US4 | API maintainer | Keep the API as a transport-only facade | Controllers delegate to the shared facade |
| US5 | Package maintainer | Release compatible artifacts | Build and test three packages with one version |
| US6 | Other project team | Repeat the separation safely | Apply the decisions in `decision-log.md` |

## 2. Functional requirements

| ID | Requirement |
|---|---|
| R1 | The shared package ID is `Mnestix.AasGenerator.Interface`. |
| R2 | The in-process implementation package remains `Mnestix.AasGenerator`. |
| R3 | The HTTP implementation package is `Mnestix.AasGenerator.ApiClient`. |
| R4 | All three packages target `net10.0` and use the same `1.7.0-alpha.<build>` version. |
| R5 | The shared package exposes one broad `IAasGeneratorClient` interface. |
| R6 | The interface covers all non-deprecated v2 capabilities and no deprecated endpoint. |
| R7 | Both implementation packages register an `IAasGeneratorClient` implementation through documented DI extensions. |
| R8 | A consumer can switch implementations without changing code that calls `IAasGeneratorClient`. |
| R9 | Successful operations return shared DTOs and JSON models from the interface package. |
| R10 | Both implementations represent failures through the same typed contract exception and error classification. |
| R11 | Existing namespaces of extracted public types remain unchanged. |
| R12 | The interface package has no dependency on ASP.NET, the logic package, or the API-client package. |
| R13 | The API-client package uses `IHttpClientFactory`, defaults to API v2, supports an optional `X-API-KEY`, and permits external bearer-token handlers. |
| R14 | OAuth/OIDC token acquisition remains outside the API-client package. |
| R15 | Existing REST routes, success payloads, status codes, authorization, and repository effects remain covered by regression tests. |
| R16 | Every test run retains timestamped evidence under git-ignored `.test-runs`. |

## 3. Facade capabilities

| ID | Capability | Operations |
|---|---|---|
| CAP1 | AAS creation | Create an AAS with optional generated or referenced Submodels |
| CAP2 | Data ingest | Generate and attach Submodels to an existing AAS |
| CAP3 | In-place generation | Generate a Submodel without repository persistence |
| CAP4 | Blueprints | List, read, create, update, and delete Blueprints |
| CAP5 | Templates | List and create Submodel Templates |
| CAP6 | Identifiers | Generate AAS/asset IDs and Submodel IDs |
| CAP7 | Configuration | Read and patch ID-generation configuration |

## 4. Acceptance criteria

| ID | Acceptance criterion |
|---|---|
| AC1 | A clean project referencing only `Mnestix.AasGenerator.Interface` compiles against `IAasGeneratorClient` and its complete model graph. |
| AC2 | A clean in-process consumer resolves `IAasGeneratorClient` from `Mnestix.AasGenerator`. |
| AC3 | A clean remote consumer resolves `IAasGeneratorClient` from `Mnestix.AasGenerator.ApiClient`. |
| AC4 | The API-client tests verify method, v2 route, query, body, JSON response, API-key header, and typed failure translation with a controlled HTTP handler. |
| AC5 | The in-process facade tests verify delegation and the same typed failure categories without invoking HTTP. |
| AC6 | Existing web tests pass after controllers delegate to `IAasGeneratorClient`. |
| AC7 | Package inspection proves that implementation packages depend on the exact shared package version and the shared package does not depend on either implementation. |
| AC8 | The API package-mode solution restores and tests the exact three coordinated artifacts. |
| AC9 | Consumer documentation shows the same application service running with either registration. |
| AC10 | Existing BaSyx end-to-end AAS creation still succeeds through the package-built API. |

## 5. Test scenarios

| ID | Scenario | Verifies |
|---|---|---|
| TS1 | Compile an interface-only consumer | AC1 |
| TS2 | Resolve the in-process implementation through DI | AC2 |
| TS3 | Resolve the HTTP implementation through DI | AC3 |
| TS4 | Execute representative success requests against a fake HTTP handler | AC4 |
| TS5 | Return 400, 401, 403, 404, 409, 422, and 500 responses from the fake handler | AC4 |
| TS6 | Force representative logic failures and inspect shared exceptions | AC5 |
| TS7 | Run existing controller and endpoint suites | AC6 |
| TS8 | Pack and inspect all three NuGet archives | AC7 |
| TS9 | Restore/test the API using only the local package feed | AC8 |
| TS10 | Run the official BaSyx creation flow | AC10 |

## 6. Constraints and decisions

| ID | Decision or constraint | Consequence |
|---|---|---|
| D1 | Use one broad facade, not the existing implementation interfaces | Repository and mapping seams remain implementation details |
| D2 | Cover v2 only | Deprecated controllers are unchanged but not represented |
| D3 | Use typed shared exceptions | Controllers and HTTP client require inverse error mappings |
| D4 | Preserve moved type namespaces | Assembly ownership changes without unnecessary source breakage |
| D5 | Keep Newtonsoft JSON in the contract | No JSON abstraction redesign in this feature |
| D6 | Preserve existing observability | No new telemetry platform or dashboard work |
| D7 | Keep one repository during incubation | Package boundaries are tested before any repository split |

## 7. Non-goals / out of scope

| ID | Non-goal |
|---|---|
| NG1 | Public nuget.org publication |
| NG2 | Deprecated v1 or legacy controller support in the facade |
| NG3 | Replacing Newtonsoft.Json |
| NG4 | Adding cancellation throughout existing repository operations |
| NG5 | Refactoring internal capability interfaces or repository adapters |
| NG6 | Adding OAuth/OIDC token acquisition to the API client |
| NG7 | Unrelated Clean Code, SOLID, logging, or controller cleanup |

## 8. Open points

No design point currently blocks the red contract phase. Stable versioning and
public registry selection remain release decisions outside this feature.

## Verified

| What | How | When |
|---|---|---|
| Current branch is the private `feature/split-contracts-api-client` branch | `git status -sb` and remote inspection | 2026-11-30 |
| Current interfaces do not map one-to-one to REST | inspected `IAasGenerator`, `IAasIdGeneratorService`, `IBlueprintValidator`, and v2 controllers | 2026-11-30 |
| The v2 capability inventory | inspected all non-deprecated controllers | 2026-11-30 |
| Package names, facade shape, v2 scope, exception model, namespace strategy, and authentication boundary | feature-owner decisions recorded during refinement | 2026-11-30 |

## Change log

| Date | Change |
|---|---|
| 2026-11-30 | Initial specification from repository mapping and agreed design decisions |
