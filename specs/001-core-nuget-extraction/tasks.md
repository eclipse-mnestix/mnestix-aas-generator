---
title: Mnestix AAS Generator package extraction - task list
date: 2026-11-25
owner: Mnestix AAS Generator maintainers
reviewer: feature owner
status: draft
audience: internal - implementation checklist with acceptance traceability
reading-time: 4 min
subject: The executable tasks and dependencies for the Mnestix.AasGenerator extraction
---

# Mnestix AAS Generator package extraction - task list

## Executive Summary

This task list converts the specification into five reviewable increments.
Tasks are ordered by real dependency rather than by file location. The
specification baseline comes first, followed by failing contract tests, the
minimum library packaging implementation, API package consumption, and
delivery automation. Every implementation task cites the acceptance criteria
and test scenarios it serves. Tasks that would improve style or architecture
without satisfying the package contract are excluded and recorded in the
findings backlog. A phase is complete only when its named evidence exists in a
timestamped `.test-runs` log and the phase is committed. The private GitHub
repository has been created, but pushes containing workflow files remain
blocked until the repository owner's GitHub credential has workflow
permission. That blocker does not prevent local commits, package creation, or
local package-mode validation.

## 1. Planning tasks

| ID | Task | Depends on | Trace | Status |
|---|---|---|---|---|
| T001 | Create private incubation repository and feature branch | - | D8 | partial - push blocked |
| T002 | Create specification, architecture, plan, tasks, quickstart, and findings documents | T001 | US5 | done |
| T003 | Add `.test-runs/` to `.gitignore` | T001 | R15 | done |
| T004 | Commit the planning baseline | T002, T003 | P0 | done |

## 2. Red contract tasks

| ID | Task | Depends on | Trace | Status |
|---|---|---|---|---|
| T101 | Add package metadata/content assertions | T004 | TS-N1 | done |
| T102 | Add DI registration and interface-resolution tests | T004 | TS-N3 | done |
| T103 | Add clean package-consumer project/test | T004 | TS-N2, TS-N9 | done |
| T104 | Remove the unused API reference from `Core.Tests` and define the library solution | T004 | TS-N4 | done |
| T105 | Execute focused tests and retain expected failing evidence | T101-T104 | RG2 | done |
| T106 | Commit the red contract | T105 | P1 | done |

## 3. Library green tasks

| ID | Task | Depends on | Trace | Status |
|---|---|---|---|---|
| T201 | Add `Mnestix.AasGenerator` package metadata and package README | T106 | AC-N1, AC-N9 | done |
| T202 | Add the DI registration entry point | T106 | AC-N2, AC-N3 | done |
| T203 | Complete XML documentation for supported interfaces | T106 | R4 | done |
| T204 | Include license, XML docs, dependencies, and embedded resources | T201 | AC-N1, AC-N10 | done |
| T205 | Run focused tests, library solution tests, pack inspection, and consumer tests | T201-T204 | TS-N1-TS-N4 | done |
| T206 | Commit the green library package | T205 | P2 | done |

## 4. API package-mode tasks

| ID | Task | Depends on | Trace | Status |
|---|---|---|---|---|
| T301 | Add conditional exact-version PackageReference mode to the API and web tests | T206 | AC-N5 | done |
| T302 | Add the API solution/build boundary | T301 | D3 | done |
| T303 | Move only required reusable validation/orchestration behind existing interfaces | T301 | R7, R8 | done |
| T304 | Run controller and endpoint tests in package mode | T301-T303 | TS-N5, TS-N6 | done |
| T305 | Build/start the official BaSyx stack with the package-built API and run creation E2E | T304 | TS-N7 | done |
| T306 | Build the Docker image in package mode | T305 | V7 | done |
| T307 | Commit API package consumption | T304-T306 | P3 | done |

## 5. Delivery tasks

| ID | Task | Depends on | Trace | Status |
|---|---|---|---|---|
| T401 | Add reusable library artifact workflow | T307 | AC-N10 | done |
| T402 | Add manual/tag GitHub Packages publication | T401 | D6 | done |
| T403 | Add API package-consumer and container workflow | T401 | AC-N10 | done |
| T404 | Verify README examples through the consumer project | T403 | AC-N9 | done |
| T405 | Update findings, verification tables, and change logs | T404 | AC-N11 | done |
| T406 | Commit delivery automation and documentation | T401-T405 | P4 | done |
| T407 | Push all commits after GitHub workflow permission is available | T406 | O1 | blocked |

## 6. Non-goals / out of scope

No task in this list may add public nuget.org publication, .NET 8 support,
unrelated refactoring, deprecated endpoint changes, or new observability.

## 7. Open points

| ID | Point | Blocks | Owner |
|---|---|---|---|
| O1 | GitHub workflow permission is missing | T407 and remote workflow execution | Repository owner |

## Verified

| What | How | When |
|---|---|---|
| Task dependencies match the agreed phase sequence | cross-checked against `plan.md` P0-P4 | 2026-11-25 |
| Every production phase maps to acceptance criteria or test scenarios | manual traceability review | 2026-11-25 |

## Change log

| Date | Change |
|---|---|
| 2026-11-25 | Initial task list |
| 2026-11-26 | Completed and executed the red package contract; expected failures are retained under `.test-runs/` |
| 2026-11-26 | Completed package metadata, DI registration, interface documentation, clean consumer validation, and the 470-test library suite |
| 2026-11-26 | Added exact package-mode API restore, moved reusable guards behind library interfaces, and passed 476 core plus 81 web tests in both project and package modes |
| 2026-11-26 | Built the package-consuming Docker image and completed the official BaSyx creation E2E with the expected `referredSemanticId` |
| 2026-11-26 | Added retained package artifacts, exact-artifact API/container validation, and manual or prerelease-tag GitHub Packages publication |
