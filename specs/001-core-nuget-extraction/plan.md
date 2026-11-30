---
title: Mnestix AAS Generator package extraction - implementation plan
date: 2026-11-25
owner: Mnestix AAS Generator maintainers
reviewer: feature owner
status: draft
audience: internal - defines the incremental implementation and commit sequence
reading-time: 5 min
subject: The ordered red-green-delivery process for extracting Mnestix.AasGenerator
---

# Mnestix AAS Generator package extraction - implementation plan

## Executive Summary

The extraction proceeds in committed increments so architecture, tests, package
production, API consumption, and delivery automation can be reviewed
independently. The first commit records the agreed specification and known
findings. The second increment changes tests before production code and retains
evidence that the new package and registration contract initially fail. The
third increment makes the library package and unit-level contract green. The
fourth builds the real API against the generated package, then runs controller,
integration, and BaSyx end-to-end validation. The final increment adds GitHub
artifact and optional publication workflows plus verified consumer
documentation. Each test invocation writes a timestamped log under
`.test-runs/`; generated packages remain ignored. Existing behavior is not
opportunistically cleaned up. When extraction reveals a smell that is not
needed for an acceptance criterion, it is recorded in the findings backlog.
The feature remains locally executable while remote CI is blocked by the
current GitHub credential's missing workflow permission.

## 1. Phase sequence

| ID | Phase | Entry condition | Exit evidence | Commit |
|---|---|---|---|---|
| P0 | Specification baseline | Clean branch from `origin/dev` | Feature documents reviewed mechanically and by diff | `docs: specify core NuGet extraction` |
| P1 | Red package contract | P0 committed | New focused tests fail for missing metadata, DI entry point, or consumer path | `test: define NuGet library contract` |
| P2 | Library green | P1 committed | Library solution, package tests, and existing core tests pass | `feat: package Mnestix AAS Generator core` |
| P3 | API package consumption | P2 committed | API restores exact package; web tests and BaSyx E2E pass | `refactor: consume generator package from API` |
| P4 | Delivery and documentation | P3 committed | Workflows validate; package README examples compile; final docs updated | `ci: validate and publish generator package` |

## 2. Red-green discipline

| ID | Rule | Application |
|---|---|---|
| RG1 | State what must break for a test to fail | Each new test scenario names its protected packaging or boundary defect |
| RG2 | Execute new tests before implementation | P1 retains a failing `.test-runs` log |
| RG3 | Implement only the tested contract | P2 and P3 changes map to TS-N1 through TS-N7 |
| RG4 | Run the real suite after focused green | Core, web, then BaSyx E2E |
| RG5 | Keep red and green phases separate | P1 and P2 are distinct commits |

## 3. Validation ladder

| ID | Validation | Purpose |
|---|---|---|
| V1 | Focused metadata/registration tests | Fast feedback for package contract |
| V2 | `Core.Tests` through library solution | Preserve core behavior without API coupling |
| V3 | `dotnet pack` plus package inspection | Validate actual package assets |
| V4 | Clean package consumer build/test | Detect missing dependencies, docs, resources, or registrations |
| V5 | `Web.Tests` in package mode | Preserve controller and endpoint behavior |
| V6 | Official Compose BaSyx E2E | Prove runtime repository integration |
| V7 | Docker image build in package mode | Prove deployable artifact uses the package |

## 4. Delivery process

| ID | Event | Library result | API result |
|---|---|---|---|
| DP1 | Pull request or branch push | Test and upload `.nupkg` artifact | Download exact artifact, test, and build image |
| DP2 | Manual dispatch | Test, pack, and optionally publish alpha | Consume published or retained exact version |
| DP3 | Prerelease tag | Publish tagged alpha package | Build tagged API/container from same version |

## 5. Risk controls

| ID | Risk | Control |
|---|---|---|
| RK1 | Source tests pass but package is incomplete | V3 and V4 inspect and consume the `.nupkg` |
| RK2 | API silently falls back to project output | Package-mode assets inspection and isolated restore source |
| RK3 | Refactor changes HTTP behavior | Existing web tests plus documented behavior-change entries |
| RK4 | Broad cleanup obscures extraction | Findings backlog and AC-linked production changes only |
| RK5 | Package publication leaks credentials | `GITHUB_TOKEN` in Actions; no token in config or logs |
| RK6 | Remote CI unavailable | Local phases and commits continue; O1 remains explicit |

## 6. Non-goals / out of scope

The plan does not publish to nuget.org, split Git history into two repositories,
add .NET 8 support, refactor deprecated controllers, or address backlog findings
that do not block an acceptance criterion.

## 7. Open points

| ID | Point | Blocks | Owner |
|---|---|---|---|
| O1 | Re-authenticate GitHub with workflow permission | Pushing P0-P4 and executing Actions remotely | Repository owner |

## Verified

| What | How | When |
|---|---|---|
| Current branch starts at current `origin/dev` | `git status -sb`, branch and log inspection | 2026-11-25 |
| Existing tests are separated into core and web projects | solution and project inspection | 2026-11-25 |
| Official Compose stack exists for BaSyx E2E | inspected `docker-compose/compose.dev.go.yml` | 2026-11-25 |
| Exact package consumption | package-mode restore/test, assets inspection, Docker build, and BaSyx creation E2E | 2026-11-26 |
| Delivery definitions | workflow contract test plus local YAML syntax validation | 2026-11-26 |

## Change log

| Date | Change |
|---|---|
| 2026-11-25 | Initial phased plan |
| 2026-11-26 | Completed local P3 validation and added P4 artifact/publication workflows |
