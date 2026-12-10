---
title: Shared contract and API client split - architecture
date: 2026-11-30
owner: Mnestix AAS Generator maintainers
reviewer: feature owner
status: draft
audience: internal - describes the intended package and source boundaries
reading-time: 6 min
subject: The static component and dependency structure of the three-package generator architecture
---

# Shared contract and API client split - architecture

**Dynamic view:** [plan.md](plan.md) describes the implementation sequence.
This document describes only the target static structure.

## Executive Summary

The target architecture contains one contract package and two interchangeable
adapter packages. `Mnestix.AasGenerator.Interface` owns
`IAasGeneratorClient`, shared request and response models, and the typed error
contract. It depends only on libraries required by those public types.
`Mnestix.AasGenerator` retains the existing generation, repository, mapping,
and configuration implementation and adds an in-process facade adapter over
those services. `Mnestix.AasGenerator.ApiClient` contains a typed HTTP client
that implements the same interface against API v2. `MnestixApi` hosts the
in-process implementation and translates shared exceptions into the existing
HTTP response contract. Application code therefore depends only on the shared
interface while deployment composition selects local or remote execution.
The dependency graph is acyclic: both implementations point inward to the
contract; the contract points to neither. Coordinated package tests validate
the real archives, not only project references.

## 1. System context

| ID | Element | Responsibility |
|---|---|---|
| C1 | Consumer application | Calls `IAasGeneratorClient` |
| C2 | Interface package | Defines the transport-neutral contract |
| C3 | Logic package | Executes generation in-process |
| C4 | API-client package | Executes generation through HTTP API v2 |
| C5 | REST API | Hosts C3 and exposes HTTP/JSON |
| C6 | BaSyx repository | Stores AAS and Submodel data |

## 2. Package containers

| ID | Package/project | Responsibility | Allowed dependencies |
|---|---|---|---|
| P1 | `Mnestix.AasGenerator.Interface` | Facade, DTOs, errors | Contract-level libraries only |
| P2 | `Mnestix.AasGenerator` / `MnestixCore` | Existing logic plus local facade adapter | P1 and existing implementation dependencies |
| P3 | `Mnestix.AasGenerator.ApiClient` | HTTP facade adapter and DI registration | P1, HTTP/DI abstractions |
| P4 | `MnestixApi` | Routing, auth, binding, HTTP error/status translation | P1 and P2 |
| P5 | Contract tests | Interface shape and package dependency tests | P1 |
| P6 | API-client tests | Controlled HTTP interaction tests | P1 and P3 |

## 3. Dependency rules

| ID | Rule |
|---|---|
| DR1 | P1 must not reference P2, P3, P4, ASP.NET MVC, or repository implementation types. |
| DR2 | P2 and P3 must each implement the same P1 interface. |
| DR3 | P3 must not reference P2 or P4. |
| DR4 | P4 must not contain reusable business orchestration that differs from P2. |
| DR5 | Public request, response, and error types crossing P1 must be owned by P1. |
| DR6 | Internal mapping, repository, and pipeline types remain in P2. |
| DR7 | Authentication acquisition remains outside P1 and P3; P3 accepts configured HTTP handlers. |

## 4. Contract components

| ID | Component | Responsibility |
|---|---|---|
| CC1 | `IAasGeneratorClient` | Single consumer-facing asynchronous facade |
| CC2 | Request/response models | Stable operation inputs and successful outputs |
| CC3 | `AasGeneratorClientException` | Shared failure representation |
| CC4 | Error classification | Transport-neutral categories used by both adapters |
| CC5 | Existing JSON models | `JObject`/`JArray` where the current v2 contract is JSON-shaped |

## 5. Implementation components

| ID | Component | Responsibility |
|---|---|---|
| IC1 | In-process facade | Delegates to existing narrow services and normalizes results/errors |
| IC2 | HTTP facade | Builds v2 requests, serializes models, and normalizes HTTP errors |
| IC3 | API exception mapper | Converts CC3 errors to existing HTTP statuses and payloads |
| IC4 | Logic DI extension | Registers IC1 as `IAasGeneratorClient` |
| IC5 | API-client DI extension | Registers typed `HttpClient` and IC2 as `IAasGeneratorClient` |

## 6. Package artifacts

| ID | Artifact | Depends on |
|---|---|---|
| A1 | `Mnestix.AasGenerator.Interface.<version>.nupkg` | No implementation package |
| A2 | `Mnestix.AasGenerator.<version>.nupkg` | A1 at the same exact version |
| A3 | `Mnestix.AasGenerator.ApiClient.<version>.nupkg` | A1 at the same exact version |
| A4 | API container | A1 and A2 through exact package restore |

## 7. Non-goals / out of scope

This architecture does not split repositories, replace the existing internal
service interfaces, redesign JSON models, add deprecated endpoint support, or
define a public registry release process.

## 8. Open points

No static architecture point blocks implementation. Exact source-file moves
will be determined by the contract type dependency graph and protected by
package-boundary tests.

## Verified

| What | How | When |
|---|---|---|
| Existing API already depends on implementation interfaces rather than concrete classes | controller constructor inspection | 2026-11-30 |
| Existing core project has no API project dependency | project-file inspection | 2026-11-30 |
| Existing v2 payloads use Newtonsoft JSON types | DTO and controller inspection | 2026-11-30 |

## Change log

| Date | Change |
|---|---|
| 2026-11-30 | Initial three-package static architecture |
