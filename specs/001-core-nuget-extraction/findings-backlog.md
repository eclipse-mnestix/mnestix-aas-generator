---
title: NuGet extraction - findings and refactor backlog
date: 2026-11-25
owner: Mnestix AAS Generator maintainers
reviewer: feature owner
status: draft
audience: internal - names source components and deferred design concerns
reading-time: 4 min
subject: Code smells observed during package extraction that are not required fixes
---

# NuGet extraction - findings and refactor backlog

## Executive Summary

Initial inspection found six concerns that matter to long-term package quality
but are not all prerequisites for producing a correct NuGet package. The most
relevant boundary issue is that some reusable validation and payload policy
currently lives in ASP.NET controllers, while dependency injection composition
is duplicated as individual registrations in `Program.cs`. The package also
exposes Newtonsoft JSON types and contains embedded startup/demo resources,
which broadens its public and binary surface. `Core.Tests` carries an unused
reference to the API project, obscuring the intended dependency direction.
Several controllers catch broad exceptions and translate them inconsistently;
changing that during extraction would risk REST regressions. Finally, public
interfaces have uneven documentation and do not consistently describe
repository side effects or failure behavior. Only findings that directly block
the accepted package criteria may be addressed in this feature. The remaining
items stay visible here for later prioritization rather than being silently
cleaned up.

## 1. Findings

| ID | Finding | Cause | Evidence | Disposition | Severity |
|---|---|---|---|---|---|
| F1 | Reusable request validation was partly in controllers | API evolved before a package contract existed | thumbnail/extensions, payload limit, and Blueprint validation; the Template source policy stays in the controllers to keep REST status codes | Addressed for package parity | material |
| F2 | DI composition was API-owned and manually enumerated | No package registration entry point existed | former registrations in `MnestixApi/Program.cs` | Addressed by package composition root | material |
| F3 | `Core.Tests` referenced `MnestixApi` without using it | Historical project coupling | former unused project reference | Addressed as boundary fix | minor |
| F4 | Public contracts expose `JObject` directly | Existing JSON-centric implementation | `IAasGenerator`, providers, and DTOs | Keep for compatibility | material |
| F5 | Controller exception mapping is broad and inconsistent | Endpoint-specific historical handling | broad `catch (Exception)` in blueprint/template controllers | Backlog only | material |
| F6 | Public interface documentation was incomplete or vague | Interfaces were internal implementation seams | empty or side-effect-light XML comments | Addressed for supported interfaces | material |
| F7 | The core binary includes required-shell/demo resources | Runtime initialization and generator logic share one project | embedded resources in `MnestixCore.csproj` | Keep in single-package phase; measure package size | minor |

## 2. Suggested follow-up refactors

| ID | Suggestion | Removes | Owner | Effort |
|---|---|---|---|---|
| S1 | Introduce typed transport-independent validation results consistently | F1 | Future feature | medium |
| S2 | Define a stable JSON abstraction strategy before a major package version | F4 | Package maintainers | high |
| S3 | Standardize exception-to-HTTP mapping through one API policy | F5 | API maintainers | medium |
| S4 | Reassess resource/startup capabilities as a second package | F7 | Package maintainers | medium |

## 3. Non-goals / out of scope

This document does not authorize fixes. It records observations so the package
extraction does not become a general cleanup. A finding becomes implementation
scope only when linked to an accepted requirement and test scenario.

## 4. Open points

| ID | Point | Blocks | Owner |
|---|---|---|---|
| O1 | The package is 1,559,236 bytes, but the individual contribution of embedded required-shell resources has not been measured | Prioritizing S4 | Package implementer |

## Verified

| What | How | When |
|---|---|---|
| F1-F7 source locations | direct controller, project, interface, and project-file inspection | 2026-11-25 |
| Packed prerelease size | file length of `Mnestix.AasGenerator.1.7.0-alpha.local.nupkg` | 2026-11-26 |
| Runtime impact of F4, F5, and F7 | Not changed or benchmarked; findings remain diagnostic | - |

## Change log

| Date | Change |
|---|---|
| 2026-11-25 | Initial findings captured before implementation |
| 2026-11-26 | Recorded the first locally produced package size |
| 2026-11-26 | Marked package-boundary findings addressed without expanding the deferred refactor scope |
| 2026-12-10 | F1: Template source policy moved back to the controllers after review found REST regressions |
