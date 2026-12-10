using Newtonsoft.Json.Linq;

namespace MnestixCore.TemplateBuilder.Interfaces;

/// <summary>
/// Retrieves Mnestix Blueprints from the configured local or remote Blueprint source.
/// </summary>
public interface IBlueprintProvider
{
    /// <summary>
    /// Retrieves all available Blueprints.
    /// </summary>
    /// <returns>A JSON array containing complete Blueprint Submodels.</returns>
    Task<JArray> GetAllBlueprintsAsync();

    /// <summary>
    /// Retrieves one Blueprint by identifier.
    /// </summary>
    /// <param name="submodelIdShort">
    /// The identifier accepted by the configured Blueprint source. Existing callers may
    /// supply an idShort or an encoded identifier according to that source's contract.
    /// </param>
    /// <returns>The complete Blueprint JSON.</returns>
    Task<JObject> GetBlueprintAsync(string submodelIdShort);
}