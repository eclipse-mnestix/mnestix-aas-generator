---
title: Mnestix AAS Generator library extraction - specification
date: 2026-11-25
owner: Mnestix AAS Generator maintainers
reviewer: feature owner
status: draft
audience: internal - suitable for the later Eclipse pull request after review
reading-time: 8 min
subject: The required behavior and boundaries of the Mnestix.AasGenerator NuGet extraction
---

# Mnestix AAS Generator library extraction - specification

## Executive Summary

The existing `MnestixCore` project already contains the implementation and
capability-specific interfaces used by the non-deprecated REST controllers.
This feature turns that project into the supported `Mnestix.AasGenerator`
NuGet package without redesigning working generation behavior. The package
targets .NET 10, documents its public interfaces, provides one dependency
injection registration entry point, and remains usable without ASP.NET
controllers. The REST API stays in the same repository during incubation but
is built and tested in a package-consumption mode that restores the exact
package produced by the library build. Two solution boundaries and staged
GitHub Actions workflows make that dependency direction explicit. Normal CI
retains the package as an artifact; publishing a prerelease to GitHub Packages
is manual or tag-triggered. Existing unit, web integration, and BaSyx end-to-end
behavior remain the regression baseline. Necessary external behavior changes
may be made at team discretion, but each must be documented. Unrelated code
smells are recorded in a backlog rather than fixed during extraction.

## 1. Goal and users

**Goal G1:** provide the same non-deprecated application capabilities through
documented .NET interfaces and through the existing REST API, with the REST API
depending on the produced package in the package-validation path.

| ID | User | Need | Outcome |
|---|---|---|---|
| US1 | .NET application developer | Call generator capabilities without hosting the REST API | The application references `Mnestix.AasGenerator`, registers it, and injects narrow interfaces |
| US2 | REST API client | Keep using existing non-deprecated endpoints | Routes, authentication, payloads, and repository effects remain covered by regression tests |
| US3 | Package maintainer | Prove the package is complete | A clean consumer restores the `.nupkg`, resolves services, and executes representative functionality |
| US4 | Release maintainer | Build the API from an exact package | The API package-mode build consumes the library artifact before tests and container creation |
| US5 | Reviewer | Understand each structural change | Specification, architecture, tasks, findings, and package examples remain traceable |

## 2. Functional requirements

| ID | Requirement |
|---|---|
| R1 | The package ID is `Mnestix.AasGenerator`. |
| R2 | Incubation versions use `1.7.0-alpha.<build>` and target `net10.0`. |
| R3 | The supported contract consists of the existing narrow capability interfaces, not one aggregate interface. |
| R4 | Every supported public interface and member has accurate XML documentation describing inputs, outputs, side effects, failure behavior, and repository interaction. |
| R5 | One DI entry point registers the package's services and required options without requiring ASP.NET MVC. |
| R6 | The package exposes all capabilities used by non-deprecated controllers: AAS creation, data ingest, in-place generation, blueprint CRUD, template CRUD, ID generation, and ID configuration. |
| R7 | HTTP routing, authorization, request binding, and HTTP result mapping remain in `MnestixApi`. |
| R8 | Transport-independent validation and orchestration required for equivalent library use live behind package interfaces. |
| R9 | A package README documents installation, configuration, registration, each exposed capability, and representative examples. |
| R10 | The package contains required embedded resources and declares all runtime dependencies needed by a clean consumer. |
| R11 | A library-only solution builds and tests without referencing `MnestixApi`. |
| R12 | An API solution can restore and build `MnestixApi` against the produced `.nupkg`, not the library project output. |
| R13 | Normal CI creates a package artifact; manual or prerelease-tag execution may publish it to GitHub Packages. |
| R14 | The API validation stage consumes the exact package version produced by the library stage before running tests and building the container image. |
| R15 | Every test run retains timestamped command, timing, output, exit code, and outcome evidence under git-ignored `.test-runs`. |

## 3. Acceptance criteria

| ID | Acceptance criterion |
|---|---|
| AC-N1 | `dotnet pack` produces one `Mnestix.AasGenerator` package with version `1.7.0-alpha.<build>`, `net10.0` assets, license metadata, repository metadata, XML documentation, and package README. |
| AC-N2 | A clean consumer project referencing only the local package source compiles and can register the library through the documented DI extension. |
| AC-N3 | The consumer can resolve every interface directly used by a non-deprecated controller. |
| AC-N4 | The library-only solution has no project reference to `MnestixApi` and its tests pass. |
| AC-N5 | The API package-mode build has no effective project reference to `MnestixCore`; restore resolves the exact package version built in the preceding stage. |
| AC-N6 | Existing controller and endpoint tests pass in package mode. |
| AC-N7 | The official BaSyx development stack accepts a blueprint and creates an AAS through the package-built API. |
| AC-N8 | Existing REST behavior is preserved unless a changed behavior is explicitly recorded in this feature's change log and tests. |
| AC-N9 | Package usage documentation contains copyable registration and capability examples whose buildability is verified by the package consumer test. |
| AC-N10 | GitHub Actions can retain the package as an artifact, manually publish it to GitHub Packages, and build the API/container from that exact package. |
| AC-N11 | Code smells discovered during extraction that are not necessary to satisfy AC-N1 through AC-N10 are recorded in `findings-backlog.md` and remain unchanged. |

## 4. Test scenarios

| ID | Scenario | Verifies |
|---|---|---|
| TS-N1 | Pack with an explicit alpha version and inspect package metadata/content | AC-N1 |
| TS-N2 | Restore a clean package-consumer project from the generated local feed | AC-N2, AC-N9 |
| TS-N3 | Build a service provider and resolve each controller-facing capability interface | AC-N3 |
| TS-N4 | Build/test the library solution with the API project unavailable to it | AC-N4 |
| TS-N5 | Restore the API in package mode and inspect resolved assets for the exact package version | AC-N5 |
| TS-N6 | Run existing web controller and endpoint suites in package mode | AC-N6, AC-N8 |
| TS-N7 | Start the official Compose stack, upload a blueprint, create an AAS, and retrieve it from BaSyx | AC-N7 |
| TS-N8 | Run the artifact and manual/tag workflow paths with package and container outputs retained | AC-N10 |
| TS-N9 | Compare documented public capability inventory with interfaces resolved in TS-N3 | AC-N3, AC-N9 |

## 5. Constraints and decisions

| ID | Decision or constraint | Consequence |
|---|---|---|
| D1 | Use one package based on `MnestixCore` | No feature-level package split in this increment |
| D2 | Keep narrow capability interfaces | No aggregate god interface is introduced |
| D3 | Keep one repository with two solution/workflow boundaries | A later repository split remains possible without blocking this extraction |
| D4 | Preserve existing observability behavior | No OpenTelemetry or dashboard work is added |
| D5 | Use `net10.0` only | .NET 8 compatibility is not claimed |
| D6 | Use CI artifacts by default and publish manually or by tag | Normal feature iteration does not flood GitHub Packages |
| D7 | Permit documented behavior changes at team discretion | Each external change requires a test and change-log entry |
| D8 | Use a private standalone GitHub repository for incubation | The public fork remains reserved for the later Eclipse PR |

## 6. Non-goals / out of scope

| ID | Non-goal | Destination |
|---|---|---|
| NG1 | Publishing to nuget.org | Later release decision |
| NG2 | Splitting library and API into separate repositories | Follow-up after the package contract stabilizes |
| NG3 | Multi-targeting .NET 8 | Follow-up compatibility assessment |
| NG4 | Refactoring unrelated SOLID, Clean Code, logging, or error-handling smells | `findings-backlog.md` |
| NG5 | Changing deprecated endpoint implementations | Existing deprecation/removal process |
| NG6 | Introducing new telemetry or operational dashboards | Separate observability feature |

## 7. Open points

| ID | Point | Blocks | Owner |
|---|---|---|---|
| O1 | The current GitHub OAuth credential lacks `workflow` scope | Pushing existing or new workflow files to the private repository | Repository owner |
| O2 | The stable package version and public registry are not selected | Public release only | Eclipse maintainers |

## Verified

| What | How | When |
|---|---|---|
| `MnestixCore` is already a `net10.0` class library | inspected `MnestixCore/MnestixCore.csproj` | 2026-11-25 |
| Non-deprecated controllers already depend on narrow core interfaces | inspected all non-deprecated controllers and `MnestixApi/Program.cs` registrations | 2026-11-25 |
| Candidate package IDs were absent from nuget.org | NuGet flat-container API returned HTTP 404 for both checked IDs | 2026-11-25 |
| The private incubation repository exists | GitHub API created `sebastian-schoeberl/mnestix-aas-generator-incubator` with private visibility | 2026-11-25 |
| Workflow-bearing push is blocked by current credential scope | GitHub rejected the push with the named `workflow`-scope error | 2026-11-25 |
| Library package contract | focused metadata and DI tests passed | 2026-11-26 |
| Library behavior | `MnestixLibrary.sln` passed 470 tests | 2026-11-26 |
| Clean consumer behavior | local-package restore and capability-resolution test passed | 2026-11-26 |
| Package contents | archive inspection found README, DLL, XML documentation, and nuspec | 2026-11-26 |

## Change log

| Date | Change |
|---|---|
| 2026-11-25 | Initial specification based on the agreed grilling decisions and repository inspection |
| 2026-11-26 | Added verified library-package and clean-consumer evidence |
| 2026-12-10 | Review fixes restoring upstream REST behaviour (AC-N8), each pinned by a test: AAS metadata is validated before ID generation (400 without repository calls); the remote template source check is back in the controllers (v2 Templates returns 403 for any body, deprecated `addDefaultSubmodel` writes locally); an unparsable `EnableRepositoryOpenIdAuth` fails at registration. A missing `ServerUrls` still fails on first repository use, now with a message naming the setting. |
| 2026-12-11 | Repository client registered as singleton; access tokens are reused until shortly before expiry, renewed automatically, and a 401 is retried once with a new token. Changes for REST: one token per expiry period instead of one per request; registration fails when repository OpenID is enabled without `ClientId` and `Authority`/`TokenEndpoint`. Breaking for custom `IAccessTokenService` implementations: `GetTokenAsync` returns `AccessToken` with expiry. |
