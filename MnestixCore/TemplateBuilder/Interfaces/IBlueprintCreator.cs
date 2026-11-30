namespace MnestixCore.TemplateBuilder.Interfaces;

/// <summary>
/// Persists and removes Mnestix Blueprints in the configured Blueprint source.
/// </summary>
/// <remarks>
/// Implementations use the configured remote Blueprint API when present;
/// otherwise they write to the Blueprint AAS through the repository adapter.
/// </remarks>
public interface IBlueprintCreator
{
    /// <summary>
    /// Converts the supplied Submodel Template JSON into a Blueprint and persists it.
    /// </summary>
    /// <param name="submodel">A complete Submodel JSON document used as the Blueprint source.</param>
    /// <returns>The identifier assigned to the persisted Blueprint.</returns>
    /// <exception cref="ArgumentException">The source does not contain required identification data.</exception>
    Task<string> CreateNewSubmodelInBlueprintAasAsync(string submodel);

    /// <summary>
    /// Replaces an existing Blueprint in the configured Blueprint source.
    /// </summary>
    /// <param name="submodel">The complete replacement Blueprint JSON.</param>
    /// <param name="submodelId">The unencoded identifier of the Blueprint to replace.</param>
    Task UpdateSubmodelInBlueprintAasAsync(string submodel, string submodelId);

    /// <summary>
    /// Deletes an existing Blueprint from the configured Blueprint source.
    /// </summary>
    /// <param name="submodelIdBase64Encoded">The Base64 URL-safe encoded Blueprint identifier.</param>
    Task DeleteSubmodelInBlueprintAasAsync(string submodelIdBase64Encoded);
}