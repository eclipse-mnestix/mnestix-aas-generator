---
title: Shared contract split - findings and refactor backlog
date: 2026-11-30
owner: Mnestix AAS Generator maintainers
reviewer: feature owner
status: draft
audience: internal - records deferred concerns discovered during the split
reading-time: 3 min
subject: Code and contract concerns observed during the three-package split that are not required fixes
---

# Shared contract split - findings and refactor backlog

## Executive Summary

The initial transport mapping found several concerns that should remain visible
without expanding this feature. Existing logic contracts expose Newtonsoft JSON
objects directly and omit cancellation tokens. Controller error translation is
historically inconsistent: similar dependency failures can produce different
status codes or body shapes across Blueprint, Template, generation, and
configuration endpoints. Some controller tests are direct unit tests while
others are host-level integration tests, so the same behavior is not always
protected at the same layer. Identifier generation exposes more optional
arguments in-process than the current REST API exposes. These findings explain
why the new facade is deliberately separate from existing narrow interfaces.
Only changes necessary to provide one interchangeable v2 facade are in scope.
General error-policy cleanup, JSON abstraction changes, cancellation
propagation, and API expansion remain separate work.

## 1. Findings

| ID | Finding | Disposition | Severity |
|---|---|---|---|
| F1 | Existing public services use `JObject`/`JArray` | Preserve in shared contract for compatibility | material |
| F2 | Existing async services omit cancellation tokens | Defer end-to-end propagation | material |
| F3 | Controller error payloads and broad catches are inconsistent | Normalize only at the new facade boundary; preserve REST regression behavior | material |
| F4 | In-process ID generation has options not exposed by v2 HTTP | New facade represents only the common v2 capability | minor |
| F5 | `IAasGenerator.PostSubmodelAsync` has no generator API endpoint | Keep it out of the shared facade | minor |
| F6 | `IBlueprintValidator` has no standalone API endpoint | Validation remains part of Blueprint write behavior | minor |
| F7 | Endpoint tests use mixed testing styles | Extend the closest existing style; do not rewrite test architecture | minor |

## 2. Suggested follow-up work

| ID | Suggestion | Removes |
|---|---|---|
| S1 | Design a versioned JSON abstraction for a future major package | F1 |
| S2 | Propagate cancellation through repositories and mapping pipelines | F2 |
| S3 | Standardize Problem Details and exception mapping across controllers | F3 |
| S4 | Decide whether v2 should expose advanced ID overrides and raw Submodel persistence | F4, F5 |
| S5 | Consolidate web tests only when changing the host-test strategy | F7 |

## 3. Non-goals / out of scope

This backlog does not authorize implementation. A finding enters scope only
through a separately accepted requirement and failing test.

## 4. Open points

No backlog item blocks the three-package split.

## Verified

| What | How | When |
|---|---|---|
| F1-F7 | interface, controller, DTO, and test-project inspection | 2026-11-30 |
| Runtime impact | not changed or benchmarked; findings remain diagnostic | - |

## Change log

| Date | Change |
|---|---|
| 2026-11-30 | Initial findings captured before implementation |
