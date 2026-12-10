---
title: Interchangeable Mnestix generator clients - consumer quickstart
date: 2026-11-30
owner: Mnestix AAS Generator maintainers
reviewer: feature owner
status: draft
audience: mixed - prerelease package usage without credentials
reading-time: 3 min
subject: How a .NET 10 application selects the in-process or HTTP generator implementation
---

# Interchangeable Mnestix generator clients - consumer quickstart

## Executive Summary

Application code will reference `Mnestix.AasGenerator.Interface` and depend on
one `IAasGeneratorClient`. Deployment composition selects either the existing
in-process `Mnestix.AasGenerator` package or the new
`Mnestix.AasGenerator.ApiClient` package. The calling service does not change.
The local implementation needs repository and generator configuration. The
remote implementation needs the API base address and may set an API key; bearer
authentication is supplied through a standard `HttpClient` handler. All three
packages use the same prerelease version and are restored from the workflow
artifact or private GitHub Packages feed during incubation. The examples below are verified by clean package-consumer tests. No API key,
bearer token, package token, or production URL belongs in source control.

## 1. Reference the contract

```xml
<PackageReference Include="Mnestix.AasGenerator.Interface"
                  Version="1.7.0-alpha.local" />
```

Add exactly one implementation package with the same version.

## 2. Select the in-process implementation

```xml
<PackageReference Include="Mnestix.AasGenerator"
                  Version="1.7.0-alpha.local" />
```

```csharp
services.AddMnestixAasGenerator(configuration);
```

## 3. Select the HTTP implementation

```xml
<PackageReference Include="Mnestix.AasGenerator.ApiClient"
                  Version="1.7.0-alpha.local" />
```

```csharp
services.AddMnestixAasGeneratorApiClient(options =>
{
    options.BaseAddress = new Uri("https://generator.example.test");
    options.ApiKey = configuration["MnestixGenerator:ApiKey"];
});
```

Bearer authentication will be configured through the returned
`IHttpClientBuilder` rather than through the facade interface.

## 4. Use the same application code

```csharp
public sealed class AssetService(IAasGeneratorClient generator)
{
    public Task<CreateAasResponse> CreateAsync(
        string assetIdShort,
        CreateAasRequest request)
    {
        return generator.CreateAasAsync(assetIdShort, request);
    }
}
```

## 5. Handle failures

```csharp
try
{
    await assetService.CreateAsync("motor-4711", request);
}
catch (AasGeneratorClientException exception)
    when (exception.ErrorCode == AasGeneratorClientErrorCode.Conflict)
{
    // Tell the caller that the AAS exists and offer overwrite explicitly.
}
```

## 6. Non-goals / out of scope

This quickstart does not document production identity-provider integration,
deprecated endpoints, public nuget.org installation, or repository setup.

## 7. Open points

Stable public release and registry details remain undecided.

## Verified

| What | How | When |
|---|---|---|
| Package names and implementation selection | confirmed by feature owner | 2026-11-30 |
| Interface package creation | `dotnet pack` produced `Mnestix.AasGenerator.Interface.1.7.0-alpha.local.nupkg` | 2026-11-30 |
| Interface-only consumption | clean local-package restore and one passing consumer test | 2026-11-30 |
| In-process package consumption | clean local-package restore and shared facade resolution | 2026-12-01 |
| API-client package consumption | clean local-package restore and shared facade resolution | 2026-12-01 |

## Change log

| Date | Change |
|---|---|
| 2026-11-30 | Initial intended consumer workflow |
| 2026-11-30 | Verified the shared package and interface-only consumer |
| 2026-12-01 | Verified interchangeable in-process and API-client package consumers |
