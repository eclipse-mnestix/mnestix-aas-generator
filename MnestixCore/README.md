# Mnestix.AasGenerator

`Mnestix.AasGenerator` provides the reusable .NET implementation behind the
Mnestix AAS Generator REST API. It creates Asset Administration Shells and
Submodels from Mnestix Blueprints without requiring an ASP.NET host.

The first package line targets .NET 10 and is published as a prerelease during
incubation.

## Package or container?

The package and the REST container run the same code, but they are called
differently. Switching between them means changing your calls, not only your
configuration.

| | Package | Container |
|---|---|---|
| How you call it | Inject the interfaces below, in your own process | HTTP endpoints, see the API documentation |
| Repository access | Your process calls the repository or proxy directly | The container calls it |
| Authentication of callers | Your application's responsibility | API key or OpenID, configured in the container |
| Startup seeding of required shells | Only if you call `IRequiredShellsAssertion` | Automatic when `Features:RequiredShells` is `true` |

Use the package when a .NET application needs generation as a library. Use the
container when other systems, the Mnestix Browser, or non-.NET clients need it.

## Install

During incubation the package is not on nuget.org. Use one of these sources:

- **GitHub Packages:** `https://nuget.pkg.github.com/<owner>/index.json`, where
  `<owner>` is the owner of the repository that published it. You need a GitHub
  token with the `read:packages` scope.
- **Workflow artifact:** the `NuGet package validation` workflow uploads the
  `.nupkg` as an artifact (kept 14 days). Download it into a local folder and
  use that folder as a package source.

Add the source to a `nuget.config` next to your solution. Keep the token out of
source control, for example by reading it from an environment variable:

```xml
<configuration>
  <packageSources>
    <add key="mnestix" value="https://nuget.pkg.github.com/<owner>/index.json" />
  </packageSources>
  <packageSourceCredentials>
    <mnestix>
      <add key="Username" value="<github-user>" />
      <add key="ClearTextPassword" value="%GITHUB_PACKAGES_TOKEN%" />
    </mnestix>
  </packageSourceCredentials>
</configuration>
```

Then reference a published prerelease version:

```xml
<PackageReference Include="Mnestix.AasGenerator" Version="1.7.0-alpha.1" />
```

## Register the library

```csharp
using MnestixCore.DependencyInjection;

var services = new ServiceCollection();
var configuration = new ConfigurationBuilder()
    .AddJsonFile("appsettings.json")
    .Build();

services.AddMnestixAasGenerator(configuration);
```

Services you register before calling `AddMnestixAasGenerator` are kept. This
lets you replace, for example, the repository HTTP client or `TimeProvider`.

The registration reads the same configuration sections as the REST API:

```json
{
  "ServerUrls": "http://localhost:5065/repo/",
  "RepoProxy": {
    "AasPath": "shells",
    "SubmodelPath": "submodels"
  },
  "AasGenerator": {
    "MaxPayloadLimit": 200,
    "JsonataEvaluationTimeoutSeconds": 2
  },
  "Configuration": {
    "ConfigurationSubmodelId": "",
    "TemplatesAasId": "",
    "BlueprintsAasId": "",
    "SubmodelTemplatesApiUrl": "",
    "SubmodelBlueprintsApiUrl": ""
  },
  "CustomerEndpointsSecurity": {
    "ApiKey": ""
  },
  "RepositoryOpenIdConnect": {
    "EnableRepositoryOpenIdAuth": false
  }
}
```

| Setting | Meaning |
|---|---|
| `ServerUrls` | Base URL of the AAS and Submodel repository, or of the Mnestix proxy. Both repositories must be reachable under this one URL. Required: without it, the first repository operation fails with an error that names this setting. With several `;`-separated URLs, the first `https` URL wins, otherwise the first one. |
| `RepoProxy` | Paths of the shell and Submodel endpoints below `ServerUrls`. |
| `AasGenerator:MaxPayloadLimit` | Maximum Blueprint IDs per `AddDataToAasAsync` call, and maximum elements a collection may expand to during mapping. |
| `AasGenerator:JsonataEvaluationTimeoutSeconds` | Time limit for one JSONata mapping expression. |
| `Configuration:ConfigurationSubmodelId` | ID of the Submodel holding the ID-generation settings. |
| `Configuration:BlueprintsAasId` / `TemplatesAasId` | IDs of the shells whose Submodel references list the Blueprints and Templates. |
| `Configuration:SubmodelBlueprintsApiUrl` / `SubmodelTemplatesApiUrl` | Optional. When set, Blueprints or Templates are read from and written to that external API instead of the repository. |
| `CustomerEndpointsSecurity:ApiKey` | Sent as `X-API-KEY` on every repository request. Needed when `ServerUrls` points to a Mnestix proxy that requires it. |
| `RepositoryOpenIdConnect` | Client-credentials authentication against the repository, see below. `EnableRepositoryOpenIdAuth` must be `true` or `false`; any other value fails at registration. |

Keep credentials and API keys outside source control.

### Repository authentication

With `EnableRepositoryOpenIdAuth: true`, the package requests its own access
token with the OAuth2 client-credentials flow and sends it as
`Authorization: Bearer` on every repository request. The token of whoever
calls your application is never forwarded; the repository sees this client.

```json
"RepositoryOpenIdConnect": {
  "EnableRepositoryOpenIdAuth": true,
  "Authority": "https://keycloak.example.com/realms/basyx",
  "DiscoveryEndpoint": ".well-known/openid-configuration",
  "ClientId": "mnestix-repo-client",
  "ClientSecret": "<from a secret store>",
  "TokenEndpoint": "",
  "ValidateIssuer": true
}
```

`ClientId` and either `Authority` or `TokenEndpoint` are required; registration
fails without them. When `TokenEndpoint` is empty, it is read from
`{Authority}/{DiscoveryEndpoint}`, which must be served over HTTPS. For a
provider reachable only over plain HTTP, such as a local development Keycloak,
set `TokenEndpoint` directly.

Token handling is automatic:

- A token is reused until shortly before it expires (60 seconds before, or
  half its lifetime for tokens shorter than two minutes), then renewed.
- Concurrent requests share one token request.
- If the token request fails, that repository call fails, and the next call
  tries again.
- If the repository answers `401`, the token is discarded, a new one is
  requested, and the request is sent once more. A second `401` is returned
  to the caller.

All services can be resolved from the root service provider; no scope is
needed. To obtain tokens differently, register your own `IAccessTokenService`
before calling `AddMnestixAasGenerator`. It returns the token and its expiry
(`AccessToken`); caching, renewal and the `401` retry still apply, and the
`ClientId`/`Authority` settings are then not required.

Things to know:

- A repository that answers `401` for reasons unrelated to the token (for
  example a wrong audience) costs one extra token request per call.
- The repository client is created on the first call and keeps that
  `ServerUrls` value until the process restarts.
- A failed token request appears as the inner exception of the
  `RepoProxyException` thrown by the repository call.

## What must exist in the repository

The package does not create its own working data. Before the first call, the
repository at `ServerUrls` must contain:

| Data | Needed by | Created by |
|---|---|---|
| ID-generation settings Submodel (`ConfigurationSubmodelId`) | Every generation and AAS creation, including `BuildSubmodelAsync` | `IRequiredShellsAssertion` ("Configuration" shell) |
| Blueprints shell (`BlueprintsAasId`) and the Blueprints it references | Reading Blueprints and every generation | `IRequiredShellsAssertion` ("CustomTemplate" shell); Blueprints via `IBlueprintCreator` |
| Templates shell (`TemplatesAasId`) | Only Template operations | `IRequiredShellsAssertion` ("DefaultTemplate" shell) |

Shells backed by an external `Submodel*ApiUrl` are not needed in the repository.

The REST container seeds this data at startup. A package consumer must do it
once itself, or create the data some other way:

```csharp
await requiredShellsAssertion.AssertRequiredShellsAsync(addExampleAas: false);
```

This reads the shell list from the `RequiredShells` configuration section, in
the format of the REST API's `appsettings.json`. With `addExampleAas: false`
the demo shells are skipped.

## Which method to use

All methods are asynchronous. "Reads" and "Writes" refer to the repository at
`ServerUrls`, or to the external API when one is configured.

### Creating an AAS: `IAasCreatorService`

| Method | Use it when | Reads | Writes | Failure behaviour |
|---|---|---|---|---|
| `CreateAasWithSubmodelsAsync(assetIdShort, input, overwrite)` | You want a complete AAS: a shell, optionally with Submodels generated from Blueprints and links to existing Submodels. This is what the REST `AasCreator` endpoint uses. | ID settings, Blueprints, existing shell on conflict | Generated Submodels first, then the shell with all references | Never throws for expected failures. Check `status`: `Created`, `Overwritten`, `Conflict` (exists and `overwrite` is false), `GenerationFailed` (invalid metadata or a Blueprint failed; nothing written), `UnknownError` (repository failure). Already written Submodels are deleted on failure; any that could not be deleted are listed in `orphanedSubmodelIds`. |
| `CreateAasAsync(assetIdShort, globalAssetId, options, aasId)` | You only need an empty shell, without Submodels. | ID settings, existing shell | The shell | `AlreadyExists` if the shell exists (it is never overwritten). `GenerationFailed` for invalid metadata. `UnknownError` if the write fails. |

In `CreateAasParameters`, `Data` and `Language` are required as soon as
`BlueprintsIds` is not empty. `GlobalAssetId` and `AasId` replace the generated
values. `Metadata` carries the asset kind, extensions, specific asset IDs,
administration, default thumbnail and derived-from reference.

```csharp
var result = await aasCreator.CreateAasWithSubmodelsAsync(
    "asset-001",
    new CreateAasParameters
    {
        BlueprintsIds = ["MyBlueprint"],
        Data = JObject.Parse("""{"serialNumber":"SN-001"}"""),
        Language = "en"
    },
    overwrite: false);

if (result.status is not (AasCreationStatus.Created or AasCreationStatus.Overwritten))
{
    // Inspect result.errorMessage and result.submodelResults.
}
```

### Generating Submodels: `IAasGenerator`

| Method | Use it when | Reads | Writes | Failure behaviour |
|---|---|---|---|---|
| `BuildSubmodelAsync(blueprintId, data, language)` | You want the generated Submodel JSON without saving it, for a preview or to store it elsewhere. This is what the REST `InplaceGeneration` endpoint uses. | The Blueprint and the ID settings (a new Submodel ID is generated) | Nothing | Never throws for expected failures. Check `Result.Success`; on failure `Instance` is `null` and `Result.Error` has a code and message. |
| `PostSubmodelAsync(submodel)` | You built a Submodel with `BuildSubmodelAsync` and now want to save it, without linking it to a shell. | Nothing | The Submodel | Throws `ArgumentException` if the JSON has no `id`, and `RepoProxyException` if the repository rejects it. |
| `AddDataToAasAsync(base64AasId, blueprintIds, data, language)` | The shell already exists and you want to generate Submodels and attach them to it. This is what the REST `DataIngest` endpoint uses. | Blueprints, ID settings | Each Submodel and its reference on the shell | Throws `PayloadLimitExceededException` before any repository call when there are more IDs than `MaxPayloadLimit`. Otherwise returns one result per Blueprint; each succeeds or fails on its own, with nothing rolled back. An AAS ID that is not Base64 URL-safe fails every result. |

`blueprintId` is the unencoded Blueprint ID; `base64AasId` is the Base64
URL-safe encoded shell ID. Set `debug: true` to get the mapping log in
`Result.Logs` on success as well. Failed results include it, except when the
AAS ID is rejected before generation starts.

```csharp
var built = await aasGenerator.BuildSubmodelAsync(
    "MyBlueprint",
    JObject.Parse("""{"serialNumber":"SN-001"}"""),
    language: "en");

if (built.Result.Success)
{
    await aasGenerator.PostSubmodelAsync(built.Instance!);
}
```

There is no method that builds a complete AAS (shell plus Submodels) in memory.
For that, call `BuildSubmodelAsync` for each Blueprint and assemble the shell
yourself.

### Managing Blueprints

| Interface and method | Use it when | Reads | Writes | Failure behaviour |
|---|---|---|---|---|
| `IBlueprintValidator.Validate(blueprint)` | You want to check a Blueprint before saving it. | Nothing | Nothing | Returns the list of problems; empty means valid. Does not throw. |
| `IBlueprintProvider.GetAllBlueprintsAsync()` | Listing all Blueprints. | Blueprints shell references, each Blueprint | Nothing | Repository errors are thrown. |
| `IBlueprintProvider.GetBlueprintAsync(id)` | Reading one Blueprint. The ID format is the one the configured source expects; the generator passes the Base64 URL-safe encoded ID. | The Blueprint | Nothing | `RepositoryOperationFailedException` if it cannot be fetched, `InvalidBlueprintException` if it is not valid JSON. |
| `IBlueprintCreator.CreateNewSubmodelInBlueprintAasAsync(json)` | Saving a Submodel Template as a new Blueprint. A new ID (`<idShort>_Template_<guid>`) is assigned and returned. | Nothing | The Blueprint and its reference on the Blueprints shell | `BlueprintValidationException` before any write if validation fails. |
| `IBlueprintCreator.UpdateSubmodelInBlueprintAasAsync(json, id)` | Replacing an existing Blueprint. `id` is unencoded. | Nothing | The Blueprint | `BlueprintValidationException` before any write if validation fails. |
| `IBlueprintCreator.DeleteSubmodelInBlueprintAasAsync(base64Id)` | Removing a Blueprint. | Nothing | Deletes the reference, then the Blueprint | Repository errors are thrown. |

### Managing Templates

| Interface and method | Use it when | Reads | Writes | Failure behaviour |
|---|---|---|---|---|
| `ITemplateProvider.GetAllTemplateSubmodelsAsync()` | Listing all Submodel Templates. | Templates shell references, each Template | Nothing | Repository errors are thrown. |
| `ITemplateCreator.AddNewSubmodelInTemplateAasAsync(json)` | Saving a Submodel Template. Its own `id` is kept; a `semanticId` is added if missing. | Nothing | The Template and its reference on the Templates shell | `ArgumentException` if `id` is missing. Writes to the repository even when `SubmodelTemplatesApiUrl` is set; check that setting yourself if writes must go to the external API. |

### Identifiers and settings

| Interface and method | Use it when | Reads | Writes | Failure behaviour |
|---|---|---|---|---|
| `IAasIdGeneratorService.GenerateAasIdsAsync(assetIdShort, globalAssetId, aasId)` | You need asset and AAS IDs following the configured patterns, without creating anything. | ID settings | Nothing | Repository errors are thrown. |
| `IAasIdGeneratorService.GenerateSubmodelIdsAsync(count)` | You need Submodel IDs following the configured pattern. | ID settings | Nothing | Repository errors are thrown. The REST API limits `count` to 1000; the package does not. |
| `IConfigurationService.GetIdGenerationSettings()` | Showing the current ID-generation settings. | ID settings | Nothing | Returns `null` if the Submodel is empty or not valid JSON. |
| `IConfigurationService.PatchSingleIdGenerationSetting(path, value)` | Changing one ID-generation setting. `path` is the idShort path inside the settings Submodel. | Nothing | One value of the settings Submodel | Returns `false` if the repository rejects it. |
| `IRequiredShellsAssertion.AssertRequiredShellsAsync(addExampleAas)` | Seeding the repository, see above. | Configured shells | Missing shells and Submodels; existing Submodels are overwritten unless `SkipIfAlreadyExists` is set | Failures are logged per shell. |

Repository adapters and lower-level mapping interfaces remain public for
advanced composition, but the interfaces above are the supported application
entry points used by the REST API.
