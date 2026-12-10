---
title: Shared contract and API client split - task list
date: 2026-11-30
owner: Mnestix AAS Generator maintainers
reviewer: feature owner
status: draft
audience: internal - executable checklist with acceptance traceability
reading-time: 4 min
subject: The implementation tasks and dependencies for the three-package split
---

# Shared contract and API client split - task list

## Executive Summary

This task list turns the agreed architecture into six reviewable commits. Work
starts with a documentation baseline and a deliberately failing package
contract. The interface package is then made green before either implementation
is changed. The in-process facade and controller migration form one increment
because existing web tests are the behavior guard for that boundary. The HTTP
client follows as an independent adapter with controlled-handler tests.
Coordinated packaging and delivery are last, after both implementations are
individually green. Each task maps to a specification criterion or transport
decision. Tasks that improve style without enabling interchangeability are
excluded and recorded in `findings-backlog.md`. A phase is complete only when
its tests have retained evidence, its task statuses are updated, and its commit
exists on the private feature branch.

## 1. Planning tasks

| ID | Task | Depends on | Trace | Status |
|---|---|---|---|---|
| T001 | Map existing interfaces to v2 endpoints | - | TD1, R6 | done |
| T002 | Agree facade, failure, namespace, package, and auth decisions | T001 | TD1-TD8 | done |
| T003 | Create the feature document set and decision log | T002 | US5, US6 | done |
| T004 | Run the document gate and commit the baseline | T003 | P0 | done |

## 2. Red contract tasks

| ID | Task | Depends on | Trace | Status |
|---|---|---|---|---|
| T101 | Add package metadata and dependency-direction tests | T004 | AC1, AC7 | done |
| T102 | Add facade shape and type-ownership tests | T004 | R5-R12 | done |
| T103 | Add in-process DI registration test | T004 | AC2 | done |
| T104 | Add the missing API-client project boundary assertion | T004 | AC3, AC7 | done |
| T105 | Execute and retain expected red evidence | T101-T104 | RG2 | done |
| T106 | Commit the red contract | T105 | P1 | done |

## 3. Interface package tasks

| ID | Task | Depends on | Trace | Status |
|---|---|---|---|---|
| T201 | Create `Mnestix.AasGenerator.Interface` | T106 | R1, R4 | done |
| T202 | Add `IAasGeneratorClient`, typed errors, and XML docs | T201 | R5, R10 | done |
| T203 | Move the required public model graph while preserving namespaces | T201 | R9, R11 | done |
| T204 | Add and run an interface-only consumer | T202-T203 | AC1 | done |
| T205 | Commit the shared package | T204 | P2 | done |

## 4. In-process facade tasks

| ID | Task | Depends on | Trace | Status |
|---|---|---|---|---|
| T301 | Add the facade adapter over existing services | T205 | AC2, AC5 | done |
| T302 | Normalize logic failures to shared exceptions | T301 | TD3, ER1-ER7 | done |
| T303 | Register the facade from the logic package | T301 | R7 | done |
| T304 | Make v2 controllers delegate to the facade | T302-T303 | R15 | done |
| T305 | Run logic and existing web tests | T304 | AC5, AC6 | done |
| T306 | Commit the in-process facade | T305 | P3 | done |

## 5. API-client tasks

| ID | Task | Depends on | Trace | Status |
|---|---|---|---|---|
| T401 | Create `Mnestix.AasGenerator.ApiClient` scaffolding | T205 | R3, R4 | done |
| T402 | Add and execute failing route, body, auth, malformed-body, and error tests | T401 | AC4, RG2 | done |
| T403 | Implement all v2 routes and shared JSON models | T402 | CAP1-CAP7 | done |
| T404 | Implement API-key support and external-handler composition | T402 | R13, R14 | done |
| T405 | Translate HTTP failures to shared exceptions and make the focused tests green | T403-T404 | TD3, ER1-ER7 | done |
| T406 | Commit the API client | T405 | P4 | done |

## 6. Delivery tasks

| ID | Task | Depends on | Trace | Status |
|---|---|---|---|---|
| T501 | Pack and inspect all three exact-version packages | T306, T406 | AC7 | done |
| T502 | Add clean consumers for interface, logic, and API client | T501 | AC1-AC3 | done |
| T503 | Update package-mode API restore, Docker, and workflows | T501 | AC8 | done |
| T504 | Update package READMEs and quickstart examples | T502 | AC9 | done |
| T505 | Run full suites and package-mode Docker validation; reuse prior BaSyx behavior evidence | T503-T504 | AC10 | done |
| T506 | Commit delivery changes and push the private branch | T505 | P5 | done |

## 7. Non-goals / out of scope

No task may add public publication, deprecated facade operations, JSON
replacement, broad cancellation propagation, or unrelated refactoring.

## 8. Open points

No task is currently blocked.

## Verified

| What | How | When |
|---|---|---|
| Task dependencies follow the phase plan | cross-checked against `plan.md` P0-P5 | 2026-11-30 |
| Every production task maps to an accepted requirement or decision | manual traceability review | 2026-11-30 |
| API-client routes, JSON, auth, malformed responses, and HTTP error mapping | `dotnet test ApiClient.Tests\ApiClient.Tests.csproj --configuration Release` - 17 passed | 2026-11-30 |
| Complete library solution after adding the API client | `dotnet test MnestixLibrary.sln --configuration Release` - 502 passed | 2026-11-30 |
| Coordinated package dependencies | inspected all three `1.7.0-alpha.local` nuspec files; both implementations depend on the same interface version | 2026-12-01 |
| Clean package consumption | interface, in-process, and API-client consumers - 1 passed each | 2026-12-01 |
| API exact-package mode | `dotnet test MnestixApi.Package.sln` - 485 core and 81 web tests passed | 2026-12-01 |
| Package-consuming Linux image | WSL Docker Compose configuration and image build completed successfully | 2026-12-01 |

## Change log

| Date | Change |
|---|---|
| 2026-11-30 | Initial executable task list |
| 2026-11-30 | Completed the planning baseline and passed the eight-document mechanical gate |
| 2026-11-30 | Added the interface scaffold and retained three expected red package-contract failures |
| 2026-11-30 | Added the 14-operation shared facade, typed errors, extracted model graph, and passing package consumer |
| 2026-11-30 | Added the in-process facade, migrated v2 controllers, and passed 484 core plus 81 web tests |
| 2026-11-30 | Added the HTTP implementation, API-key configuration, and 17 passing controlled-handler tests |
| 2026-12-01 | Packed and consumed all three coordinated packages, updated delivery automation, and built the package-mode Docker image |
