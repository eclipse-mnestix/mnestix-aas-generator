namespace MnestixCore.TemplateBuilder.Interfaces;

/// <summary>
/// Persists Submodel Templates in the configured Template AAS.
/// </summary>
public interface ITemplateCreator
{
    /// <summary>
    /// Adds a complete Submodel Template to the configured repository.
    /// </summary>
    /// <param name="templateSubmodel">The complete Submodel Template JSON to persist.</param>
    /// <returns>A task that completes after the repository accepts the Template.</returns>
    /// <exception cref="ArgumentException">The Template has no identifier.</exception>
    Task AddNewSubmodelInTemplateAasAsync(string templateSubmodel);
}