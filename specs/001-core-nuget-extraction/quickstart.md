---
title: Mnestix.AasGenerator package - consumer quickstart
date: 2026-11-25
owner: Mnestix AAS Generator maintainers
reviewer: feature owner
status: draft
audience: mixed - contains prerelease package usage without credentials
reading-time: 3 min
subject: How a .NET 10 application will install, register, and use Mnestix.AasGenerator
---

# Mnestix.AasGenerator package - consumer quickstart

## Executive Summary

`Mnestix.AasGenerator` will expose the same application capabilities used by
the non-deprecated REST API through injectable .NET interfaces. A consumer
targets .NET 10, restores the package from a local or GitHub Packages source,
registers the library once, configures repository and generator options, and
injects only the narrow capability interface it needs. The first package is a
prerelease and is not published to nuget.org. Normal continuous integration
retains it as an artifact; a maintainer may publish it manually or with a
prerelease tag. The examples in this document are the intended contract and
are not yet verified until the package-consumer test is implemented. No API
key, GitHub token, repository credential, or production URL belongs in source
control. The final implementation will replace the placeholders below with
the exact option names and commands exercised by automated tests.

## 1. Build the local package

Build a local prerelease package:

```powershell
dotnet pack MnestixCore\MnestixCore.csproj `
  --configuration Release `
  -p:PackageVersion=1.7.0-alpha.local `
  --output artifacts\packages
```

This command was verified with `1.7.0-alpha.local`.

## 2. Install and register

Reference the package:

```xml
<PackageReference Include="Mnestix.AasGenerator"
                  Version="1.7.0-alpha.local" />
```

Register the package:

```csharp
services.AddMnestixAasGenerator(configuration);
```

The package-consumer test restores this reference from a clean local feed and
resolves every capability listed below.

## 3. Use a capability

The package keeps narrow interfaces. Representative intended usage:

```csharp
public sealed class AssetService(IAasCreatorService aasCreator)
{
    public Task<AasCreationWithSubmodelsResult> CreateAsync(
        string assetIdShort,
        CreateAasParameters parameters,
        CancellationToken cancellationToken = default)
    {
        return aasCreator.CreateAasWithSubmodelsAsync(
            assetIdShort,
            parameters,
            overwrite: false);
    }
}
```

The existing interface currently has no cancellation-token parameter; the
example preserves that behavior until a separately approved API change.

## 4. Exposed capabilities

| ID | Interface | Capability |
|---|---|---|
| CAP1 | `IAasCreatorService` | Create shells, optionally generate and attach submodels |
| CAP2 | `IAasGenerator` | Build submodels, ingest data, and persist built submodels |
| CAP3 | `IBlueprintProvider` / `IBlueprintCreator` | Read and mutate blueprints |
| CAP4 | `ITemplateProvider` / `ITemplateCreator` | Read and mutate templates |
| CAP5 | `IAasIdGeneratorService` | Generate AAS, asset, and submodel identifiers |
| CAP6 | `IConfigurationService` | Read and patch ID-generation configuration |

## 5. Non-goals / out of scope

This quickstart does not document REST endpoints, production authentication,
nuget.org installation, .NET 8, or deprecated template APIs.

## 6. Open points

| ID | Point | Blocks | Owner |
|---|---|---|---|
| O1 | Stable registry and package version are undecided | Stable installation instructions | Eclipse maintainers |

## Verified

| What | How | When |
|---|---|---|
| Capability inventory matches non-deprecated controller dependencies | controller/interface inspection | 2026-11-25 |
| Package creation | `dotnet pack` produced `Mnestix.AasGenerator.1.7.0-alpha.local.nupkg` | 2026-11-26 |
| Registration and capability resolution | clean `Package.Consumer.Tests` restore and test from the local `.nupkg` feed | 2026-11-26 |

## Change log

| Date | Change |
|---|---|
| 2026-11-25 | Initial intended consumer contract |
| 2026-11-26 | Replaced planned commands with the verified package and registration contract |
