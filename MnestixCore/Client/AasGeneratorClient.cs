using Mnestix.AasGenerator.Interface;
using MnestixCore.AasCreator;
using MnestixCore.AasCreator.Interfaces;
using MnestixCore.AasGenerator.Interfaces;
using MnestixCore.ConfigurationService.Interfaces;
using MnestixCore.Dtos;
using MnestixCore.Dtos.AddDataToAas;
using MnestixCore.Dtos.InplaceGeneration;
using MnestixCore.Errors;
using MnestixCore.IdGenerator.Interfaces;
using MnestixCore.Shared;
using MnestixCore.TemplateBuilder;
using MnestixCore.TemplateBuilder.Interfaces;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Newtonsoft.Json.Serialization;

namespace MnestixCore.Client;

/// <summary>
/// Exposes the generator's application capabilities through the shared facade.
/// </summary>
public sealed class AasGeneratorClient(
    IAasCreatorService aasCreatorService,
    IAasGenerator aasGenerator,
    IBlueprintProvider blueprintProvider,
    IBlueprintCreator blueprintCreator,
    ITemplateProvider templateProvider,
    ITemplateCreator templateCreator,
    IAasIdGeneratorService idGeneratorService,
    IConfigurationService configurationService) : IAasGeneratorClient
{
    public async Task<CreateAasResponse> CreateAasAsync(
        string assetIdShort,
        CreateAasRequest? request = null,
        bool overwrite = false)
    {
        try
        {
            var result = await aasCreatorService.CreateAasWithSubmodelsAsync(
                assetIdShort,
                CreateAasParameters.FromRequest(request),
                overwrite);

            return result.status switch
            {
                AasCreationStatus.Created or AasCreationStatus.Overwritten => BuildCreateAasResponse(result),
                AasCreationStatus.Conflict => throw new AasGeneratorClientException(
                    AasGeneratorClientErrorCode.Conflict,
                    result.errorMessage ?? "AAS already exists, use overwrite=true to replace.",
                    ToContractJson(new CreateAasConflictResponse
                    {
                        Error = result.errorMessage ?? "AAS already exists, use overwrite=true to replace.",
                        OrphanedSubmodelIds = result.orphanedSubmodelIds ?? []
                    })),
                AasCreationStatus.AlreadyExists => throw new AasGeneratorClientException(
                    AasGeneratorClientErrorCode.InvalidInput,
                    "There is already an AAS with the generated AasId. Please create a AasId yourself and put the AAS to the AasServer directly."),
                AasCreationStatus.GenerationFailed => throw CreateGenerationFailure(result),
                AasCreationStatus.UnknownError => throw new AasGeneratorClientException(
                    AasGeneratorClientErrorCode.InternalFailure,
                    result.errorMessage ?? "An unexpected error occurred while creating the AAS."),
                _ => throw new AasGeneratorClientException(
                    AasGeneratorClientErrorCode.InternalFailure,
                    $"Unhandled AAS creation status: {result.status}.")
            };
        }
        catch (AasGeneratorClientException)
        {
            throw;
        }
        catch (Exception exception)
        {
            throw Unexpected("Could not create the AAS.", exception);
        }
    }

    public async Task<AddDataToAasResponse> AddDataToAasAsync(
        string base64EncodedAasId,
        AddDataToAasRequest request)
    {
        try
        {
            var results = (await aasGenerator.AddDataToAasAsync(
                base64EncodedAasId,
                request.BlueprintsIds,
                request.Data,
                request.Language,
                request.Debug)).ToList();
            var response = new AddDataToAasResponse { Results = results };

            if (results.Count > 0
                && results.All(result =>
                    !result.Success
                    && result.Error?.Code == AasGeneratorErrorCode.InvalidInput
                    && result.Error.Message.StartsWith("Too many blueprint IDs.", StringComparison.Ordinal)))
            {
                var error = results[0].Error!;
                throw new AasGeneratorClientException(
                    AasGeneratorClientErrorCode.InvalidInput,
                    error.Message,
                    ToContractJson(error));
            }

            var validationErrors = results
                .Select(result => result.Error?.Context as ValidationErrorContext)
                .Where(context => context != null)
                .SelectMany(context => context!.Errors)
                .ToList();
            if (validationErrors.Count > 0)
            {
                throw new AasGeneratorClientException(
                    AasGeneratorClientErrorCode.InternalFailure,
                    "A stored Blueprint is invalid and cannot be processed.",
                    ToContractJson(new { errors = validationErrors, results = response.Results }));
            }

            if (results.FirstOrDefault()?.Success == true)
            {
                return response;
            }

            throw new AasGeneratorClientException(
                AasGeneratorClientErrorCode.InvalidInput,
                "Submodel generation failed.",
                ToContractJson(response));
        }
        catch (AasGeneratorClientException)
        {
            throw;
        }
        catch (Exception exception)
        {
            throw Unexpected("Could not add data to the AAS.", exception);
        }
    }

    public async Task<InplaceGenerationResponse> GenerateSubmodelAsync(InplaceGenerationRequest request)
    {
        try
        {
            var built = await aasGenerator.BuildSubmodelAsync(
                request.BlueprintId,
                request.Data,
                request.Language,
                request.Debug);

            if (built.Result.Success)
            {
                return new InplaceGenerationResponse { Submodels = [built.Instance!] };
            }

            if (built.Result.Error?.Context is ValidationErrorContext validationErrorContext)
            {
                throw new AasGeneratorClientException(
                    AasGeneratorClientErrorCode.InternalFailure,
                    "A stored Blueprint is invalid and cannot be processed.",
                    ToContractJson(new
                    {
                        errors = validationErrorContext.Errors,
                        result = built.Result
                    }));
            }

            throw new AasGeneratorClientException(
                AasGeneratorClientErrorCode.InvalidInput,
                built.Result.Error?.Message ?? "Submodel generation failed.",
                ToContractJson(built.Result));
        }
        catch (AasGeneratorClientException)
        {
            throw;
        }
        catch (Exception exception)
        {
            throw Unexpected("Could not generate the Submodel.", exception);
        }
    }

    public async Task<JArray> GetAllBlueprintsAsync()
    {
        try
        {
            return await blueprintProvider.GetAllBlueprintsAsync();
        }
        catch (Exception exception)
        {
            throw InvalidOperation("Could not get all Blueprints.", exception);
        }
    }

    public async Task<JObject> GetBlueprintAsync(string base64EncodedBlueprintId)
    {
        try
        {
            return await blueprintProvider.GetBlueprintAsync(base64EncodedBlueprintId);
        }
        catch (Exception exception)
        {
            throw InvalidOperation("Could not get the Blueprint.", exception);
        }
    }

    public async Task<string> CreateBlueprintAsync(JObject blueprint)
    {
        try
        {
            return await blueprintCreator.CreateNewSubmodelInBlueprintAasAsync(blueprint.ToString());
        }
        catch (BlueprintValidationException exception)
        {
            throw ValidationFailure(exception);
        }
        catch (RepoProxyException exception) when (exception.StatusCode.HasValue)
        {
            throw FromRepository(exception, "The repository rejected the Blueprint.");
        }
        catch (Exception exception)
        {
            throw InvalidOperation("Could not create the Blueprint.", exception);
        }
    }

    public async Task UpdateBlueprintAsync(string submodelId, JObject blueprint)
    {
        try
        {
            await blueprintCreator.UpdateSubmodelInBlueprintAasAsync(blueprint.ToString(), submodelId);
        }
        catch (BlueprintValidationException exception)
        {
            throw ValidationFailure(exception);
        }
        catch (RepoProxyException exception) when (exception.StatusCode.HasValue)
        {
            throw FromRepository(exception, "The repository rejected the Blueprint update.");
        }
        catch (Exception exception)
        {
            throw InvalidOperation("Could not update the Blueprint.", exception);
        }
    }

    public async Task DeleteBlueprintAsync(string base64EncodedBlueprintId)
    {
        try
        {
            await blueprintCreator.DeleteSubmodelInBlueprintAasAsync(base64EncodedBlueprintId);
        }
        catch (RepoProxyException exception) when (exception.ErrorCode == ErrorCodes.CouldNotFind)
        {
            throw new AasGeneratorClientException(
                AasGeneratorClientErrorCode.NotFound,
                exception.InnerException?.Message ?? "The Blueprint was not found.",
                innerException: exception);
        }
        catch (Exception exception)
        {
            throw InvalidOperation("Could not delete the Blueprint.", exception);
        }
    }

    public async Task<JArray> GetAllTemplatesAsync()
    {
        try
        {
            return await templateProvider.GetAllTemplateSubmodelsAsync();
        }
        catch (Exception exception)
        {
            throw new AasGeneratorClientException(
                AasGeneratorClientErrorCode.NotFound,
                "Could not get all Templates.",
                innerException: exception);
        }
    }

    public async Task CreateTemplateAsync(JObject template)
    {
        try
        {
            await templateCreator.AddNewSubmodelInTemplateAasAsync(template.ToString());
        }
        catch (RemoteTemplateSourceConfiguredException exception)
        {
            throw new AasGeneratorClientException(
                AasGeneratorClientErrorCode.Forbidden,
                exception.Message,
                innerException: exception);
        }
        catch (Exception exception)
        {
            throw InvalidOperation("Could not create the Template.", exception);
        }
    }

    public async Task<AasIds> GenerateAasIdsAsync(string? assetIdShort = null)
    {
        try
        {
            return await idGeneratorService.GenerateAasIdsAsync(assetIdShort);
        }
        catch (Exception exception)
        {
            throw Unexpected("Could not generate AAS identifiers.", exception);
        }
    }

    public async Task<IReadOnlyList<string>> GenerateSubmodelIdsAsync(uint count = 1)
    {
        try
        {
            return await idGeneratorService.GenerateSubmodelIdsAsync(count);
        }
        catch (ArgumentOutOfRangeException exception)
        {
            throw new AasGeneratorClientException(
                AasGeneratorClientErrorCode.InvalidInput,
                exception.Message,
                innerException: exception);
        }
        catch (Exception exception)
        {
            throw Unexpected("Could not generate Submodel identifiers.", exception);
        }
    }

    public async Task<JObject> GetIdGenerationSettingsAsync()
    {
        try
        {
            return await configurationService.GetIdGenerationSettings()
                   ?? throw new AasGeneratorClientException(
                       AasGeneratorClientErrorCode.NotFound,
                       "ID-generation settings were not found.");
        }
        catch (AasGeneratorClientException)
        {
            throw;
        }
        catch (Exception exception)
        {
            throw Unexpected("Could not get ID-generation settings.", exception);
        }
    }

    public async Task PatchIdGenerationSettingAsync(string path, string value)
    {
        try
        {
            if (!await configurationService.PatchSingleIdGenerationSetting(path, value))
            {
                throw new AasGeneratorClientException(
                    AasGeneratorClientErrorCode.NotFound,
                    "The ID-generation setting was not found or could not be updated.");
            }
        }
        catch (AasGeneratorClientException)
        {
            throw;
        }
        catch (Exception exception)
        {
            throw Unexpected("Could not update the ID-generation setting.", exception);
        }
    }

    private static CreateAasResponse BuildCreateAasResponse(AasCreationWithSubmodelsResult result) =>
        new()
        {
            Outcome = result.status == AasCreationStatus.Overwritten
                ? AasCreationOutcome.Overwritten
                : AasCreationOutcome.Created,
            AssetId = result.aasIds.assetId,
            Base64EncodedAssetId = Base64StringDeAndEncoder.EncodeTo64(result.aasIds.assetId),
            AasId = result.aasIds.aasId,
            Base64EncodedAasId = Base64StringDeAndEncoder.EncodeTo64(result.aasIds.aasId),
            SubmodelResults = result.submodelResults,
            AasRepoUrl = result.aasRepoUrl ?? string.Empty,
            PreviousAas = result.previousAas
        };

    private static AasGeneratorClientException CreateGenerationFailure(
        AasCreationWithSubmodelsResult result)
    {
        var details = result.submodelResults.Any()
            ? ToContractJson(BuildCreateAasResponse(result))
            : null;
        return new AasGeneratorClientException(
            AasGeneratorClientErrorCode.InvalidInput,
            result.errorMessage ?? "Submodel generation failed. No AAS was created.",
            details);
    }

    private static AasGeneratorClientException ValidationFailure(BlueprintValidationException exception) =>
        new(
            AasGeneratorClientErrorCode.ValidationFailed,
            exception.Message,
            ToContractJson(new { errors = exception.Errors }),
            innerException: exception);

    private static AasGeneratorClientException FromRepository(
        RepoProxyException exception,
        string fallbackMessage)
    {
        var statusCode = (int)exception.StatusCode!.Value;
        return new AasGeneratorClientException(
            ErrorCodeFromStatus(statusCode),
            exception.Message ?? fallbackMessage,
            ParseDetails(exception.ResponseBody),
            statusCode,
            exception);
    }

    private static AasGeneratorClientErrorCode ErrorCodeFromStatus(int statusCode) =>
        statusCode switch
        {
            400 => AasGeneratorClientErrorCode.InvalidInput,
            401 => AasGeneratorClientErrorCode.Unauthorized,
            403 => AasGeneratorClientErrorCode.Forbidden,
            404 => AasGeneratorClientErrorCode.NotFound,
            409 => AasGeneratorClientErrorCode.Conflict,
            422 => AasGeneratorClientErrorCode.ValidationFailed,
            >= 500 => AasGeneratorClientErrorCode.DependencyFailure,
            _ => AasGeneratorClientErrorCode.DependencyFailure
        };

    private static JToken? ParseDetails(string? responseBody)
    {
        if (string.IsNullOrWhiteSpace(responseBody))
        {
            return null;
        }

        try
        {
            return JToken.Parse(responseBody);
        }
        catch (Newtonsoft.Json.JsonReaderException)
        {
            return JValue.CreateString(responseBody);
        }
    }

    private static AasGeneratorClientException InvalidOperation(
        string message,
        Exception exception) =>
        new(AasGeneratorClientErrorCode.InvalidInput, message, innerException: exception);

    private static AasGeneratorClientException Unexpected(
        string message,
        Exception exception) =>
        new(AasGeneratorClientErrorCode.InternalFailure, message, innerException: exception);

    private static JToken ToContractJson(object value) =>
        JToken.FromObject(
            value,
            JsonSerializer.Create(new JsonSerializerSettings
            {
                ContractResolver = new CamelCasePropertyNamesContractResolver(),
                DateParseHandling = DateParseHandling.None
            }));
}
