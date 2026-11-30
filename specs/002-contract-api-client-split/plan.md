---
title: Shared contract and API client split - implementation plan
date: 2026-11-30
owner: Mnestix AAS Generator maintainers
reviewer: feature owner
status: draft
audience: internal - defines the test-first increments and commits
reading-time: 5 min
subject: The ordered red-green-delivery process for the three-package split
---

# Shared contract and API client split - implementation plan

## Executive Summary

The split proceeds through small committed increments that keep the current API
working. The planning commit records the contract, architecture, transport
decisions, and deferred findings. The red-contract commit then defines package
metadata, dependency direction, facade shape, DI interchangeability, and
representative HTTP behavior before production projects exist. The first green
increment creates the interface package and moves only the public model graph
required by the facade. The next increment adds the in-process adapter and
changes controllers to delegate through it while existing endpoint tests guard
behavior. A separate increment adds the API-client package and controlled HTTP
tests. The final delivery increment packs all three artifacts with one version,
tests clean consumers and exact-package API restore, updates workflows and
documentation, and reruns the BaSyx end-to-end flow. Every executed test writes
timestamped evidence under `.test-runs`; unrelated refactors remain in the
findings backlog.

## 1. Phase sequence

| ID | Phase | Exit evidence | Commit |
|---|---|---|---|
| P0 | Specification baseline | Document gate and reviewed diff | `docs: specify shared contract and API client split` |
| P1 | Red contract | Focused tests fail only because new projects/types are absent | `test: define shared generator client contract` |
| P2 | Interface package | Contract tests and interface-only consumer pass | `feat: add generator interface package` |
| P3 | Logic facade | In-process tests and existing web tests pass | `refactor: expose generator logic through shared client` |
| P4 | API client | HTTP request/error tests and remote DI tests pass | `feat: add generator API client package` |
| P5 | Delivery | Three packages, clean consumers, API package mode, Docker, and BaSyx pass | `ci: validate coordinated generator packages` |

## 2. Red-green rules

| ID | Rule |
|---|---|
| RG1 | Each test names the boundary defect it prevents. |
| RG2 | New contract tests execute and fail before the production project is added. |
| RG3 | Existing controller tests characterize REST behavior before controller changes. |
| RG4 | The in-process and HTTP adapters are implemented independently against the same contract. |
| RG5 | Package and E2E validation happen only after targeted suites pass. |

## 3. Validation ladder

| ID | Validation | Purpose |
|---|---|---|
| V1 | Contract/package tests | Protect names, dependencies, and facade surface |
| V2 | Interface-only consumer | Prove the model graph is self-contained |
| V3 | Logic unit/integration tests | Prove local normalization and behavior |
| V4 | API-client controlled-handler tests | Prove routes, JSON, headers, and errors |
| V5 | Existing web tests | Preserve HTTP behavior |
| V6 | Pack and clean-consumer tests | Validate real artifacts |
| V7 | API exact-package mode and Docker build | Validate delivery dependency direction |
| V8 | BaSyx E2E | Preserve deployed repository behavior |

## 4. Risk controls

| ID | Risk | Control |
|---|---|---|
| RK1 | Contract package accidentally imports implementation types | Project-reference and assembly dependency tests |
| RK2 | Controller thinning changes status or error bodies | Existing endpoint tests before and after |
| RK3 | HTTP client silently accepts malformed responses | Explicit malformed-body tests |
| RK4 | Local and remote failures differ | Shared category tests for both adapters |
| RK5 | Coordinated packages restore incompatible versions | Exact-version package inspection and clean restore |
| RK6 | Scope expands into internal cleanup | Acceptance traceability and findings backlog |

## 5. Non-goals / out of scope

This plan does not publish publicly, redesign JSON, add deprecated APIs,
propagate cancellation throughout the legacy implementation, or refactor
internal services that do not block the shared facade.

## 6. Open points

No implementation-sequence point currently blocks P1.

## Verified

| What | How | When |
|---|---|---|
| Branch is clean before documentation changes | `git status --short --branch` | 2026-11-30 |
| Existing package and API package-mode validation exist | solution, consumer, Dockerfile, and workflow inspection | 2026-11-30 |

## Change log

| Date | Change |
|---|---|
| 2026-11-30 | Initial incremental plan |
