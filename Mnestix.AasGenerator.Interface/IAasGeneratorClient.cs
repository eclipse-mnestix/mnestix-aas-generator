using MnestixCore.Dtos;
using MnestixCore.Dtos.AddDataToAas;
using MnestixCore.Dtos.InplaceGeneration;
using Newtonsoft.Json.Linq;

namespace Mnestix.AasGenerator.Interface;

/// <summary>
/// Provides the non-deprecated Mnestix AAS Generator capabilities independently
/// of whether they execute in-process or through the REST API.
/// </summary>
public interface IAasGeneratorClient
{
    /// <summary>
    /// Creates an Asset Administration Shell with optional generated or referenced Submodels.
    /// </summary>
    Task<CreateAasResponse> CreateAasAsync(
        string assetIdShort,
        CreateAasRequest? request = null,
        bool overwrite = false);

    /// <summary>
    /// Generates Submodels from Blueprints and attaches them to an existing AAS.
    /// </summary>
    Task<AddDataToAasResponse> AddDataToAasAsync(
        string base64EncodedAasId,
        AddDataToAasRequest request);

    /// <summary>
    /// Generates a Submodel from a Blueprint without persisting it.
    /// </summary>
    Task<InplaceGenerationResponse> GenerateSubmodelAsync(InplaceGenerationRequest request);

    /// <summary>
    /// Gets all available Blueprints.
    /// </summary>
    Task<JArray> GetAllBlueprintsAsync();

    /// <summary>
    /// Gets one Blueprint by its Base64 URL-safe encoded identifier.
    /// </summary>
    Task<JObject> GetBlueprintAsync(string base64EncodedBlueprintId);

    /// <summary>
    /// Creates a Blueprint and returns its identifier.
    /// </summary>
    Task<string> CreateBlueprintAsync(JObject blueprint);

    /// <summary>
    /// Replaces an existing Blueprint.
    /// </summary>
    Task UpdateBlueprintAsync(string submodelId, JObject blueprint);

    /// <summary>
    /// Deletes a Blueprint by its Base64 URL-safe encoded identifier.
    /// </summary>
    Task DeleteBlueprintAsync(string base64EncodedBlueprintId);

    /// <summary>
    /// Gets all available Submodel Templates.
    /// </summary>
    Task<JArray> GetAllTemplatesAsync();

    /// <summary>
    /// Creates a Submodel Template.
    /// </summary>
    Task CreateTemplateAsync(JObject template);

    /// <summary>
    /// Generates identifiers for an AAS and its asset.
    /// </summary>
    Task<AasIds> GenerateAasIdsAsync(string? assetIdShort = null);

    /// <summary>
    /// Generates the requested number of Submodel identifiers.
    /// </summary>
    Task<IReadOnlyList<string>> GenerateSubmodelIdsAsync(uint count = 1);

    /// <summary>
    /// Gets the current ID-generation settings.
    /// </summary>
    Task<JObject> GetIdGenerationSettingsAsync();

    /// <summary>
    /// Updates one ID-generation setting.
    /// </summary>
    Task PatchIdGenerationSettingAsync(string path, string value);
}
