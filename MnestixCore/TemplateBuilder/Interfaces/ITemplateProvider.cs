using Newtonsoft.Json.Linq;

namespace MnestixCore.TemplateBuilder.Interfaces;

/// <summary>
/// Retrieves Submodel Templates from the configured local or remote Template source.
/// </summary>
public interface ITemplateProvider
{
    /// <summary>
    /// Retrieves all available Submodel Templates.
    /// </summary>
    /// <returns>A JSON array containing complete Submodel Template documents.</returns>
    Task<JArray> GetAllTemplateSubmodelsAsync();
}