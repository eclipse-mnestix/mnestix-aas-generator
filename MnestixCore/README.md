# Mnestix.AasGenerator

`Mnestix.AasGenerator` provides the reusable .NET implementation behind the
Mnestix AAS Generator REST API. It creates Asset Administration Shells and
Submodels from Mnestix Blueprints without requiring an ASP.NET host.

The first package line targets .NET 10 and is published as a prerelease during
incubation.

## Register the library

```csharp
using MnestixCore.DependencyInjection;

var services = new ServiceCollection();
var configuration = new ConfigurationBuilder()
    .AddJsonFile("appsettings.json")
    .Build();

services.AddMnestixAasGenerator(configuration);
```

Application code can depend on the shared facade from
`Mnestix.AasGenerator.Interface`:

```csharp
using Mnestix.AasGenerator.Interface;

public sealed class AssetService(IAasGeneratorClient generator)
{
    public Task<CreateAasResponse> CreateAsync(
        string assetIdShort,
        CreateAasRequest request) =>
        generator.CreateAasAsync(assetIdShort, request);
}
```

The same application code can instead use `Mnestix.AasGenerator.ApiClient`;
only dependency-injection registration changes.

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

`ServerUrls` is the repository or proxy base URL used by the package. Keep
credentials and API keys outside source control.

## Create an AAS from Blueprints

```csharp
using MnestixCore.AasCreator.Interfaces;
using MnestixCore.Dtos;
using Newtonsoft.Json.Linq;

public sealed class AssetService(IAasCreatorService aasCreator)
{
    public Task<AasCreationWithSubmodelsResult> CreateAsync()
    {
        var parameters = new CreateAasParameters
        {
            BlueprintsIds = ["MyBlueprint"],
            Data = JObject.Parse("""{"serialNumber":"SN-001"}"""),
            Language = "en"
        };

        return aasCreator.CreateAasWithSubmodelsAsync(
            "asset-001",
            parameters,
            overwrite: false);
    }
}
```

The operation writes generated Submodels before writing the AAS shell. Consult
`AasCreationWithSubmodelsResult` before treating the operation as successful.

## Generate a Submodel without persisting it

```csharp
using MnestixCore.AasGenerator.Interfaces;
using Newtonsoft.Json.Linq;

var built = await aasGenerator.BuildSubmodelAsync(
    "MyBlueprint",
    JObject.Parse("""{"serialNumber":"SN-001"}"""),
    language: "en");

if (!built.Result.Success)
{
    // Inspect built.Result.Error.
}

var submodel = built.Instance;
```

## Exposed capabilities

| Interface | Capability and repository effects |
|---|---|
| `IAasCreatorService` | Creates or overwrites AAS shells and optionally generates, persists, and references Submodels |
| `IAasGenerator` | Builds Submodels in memory, persists built Submodels, or adds generated Submodels to an existing shell |
| `IBlueprintProvider` | Reads Blueprints from the configured local or remote source |
| `IBlueprintCreator` | Creates, updates, and deletes Blueprints |
| `IBlueprintValidator` | Validates Blueprint structure and mapping constructs without repository writes |
| `ITemplateProvider` | Reads Submodel Templates |
| `ITemplateCreator` | Persists Submodel Templates |
| `IAasIdGeneratorService` | Generates configured AAS, asset, and Submodel identifiers |
| `IConfigurationService` | Reads and patches ID-generation settings in the configured repository |

Repository adapters and lower-level mapping interfaces remain public for
advanced composition, but the interfaces above are the supported application
entry points used by the REST API.

## Package source

During incubation, restore the package from the workflow artifact or the
repository owner's private GitHub Packages feed. The package is not yet
published to nuget.org.
