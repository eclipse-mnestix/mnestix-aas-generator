using Newtonsoft.Json.Linq;

namespace MnestixCore.ConfigurationService.Interfaces;

/// <summary>
/// Reads and updates the ID-generation configuration stored in the configured repository.
/// </summary>
public interface IConfigurationService
{
    /// <summary>
    /// Retrieves the ID-generation settings Submodel.
    /// </summary>
    /// <returns>
    /// The settings as JSON, or <see langword="null"/> when the configured settings
    /// Submodel cannot be found.
    /// </returns>
    Task<JObject?> GetIdGenerationSettings();

    /// <summary>
    /// Replaces one value in the ID-generation settings Submodel.
    /// </summary>
    /// <param name="path">The idShort path of the setting to update.</param>
    /// <param name="value">The new serialized setting value.</param>
    /// <returns>
    /// <see langword="true"/> when the repository accepted the update;
    /// otherwise <see langword="false"/>.
    /// </returns>
    Task<bool> PatchSingleIdGenerationSetting(string path, string value);
}