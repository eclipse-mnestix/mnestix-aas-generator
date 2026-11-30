using Newtonsoft.Json.Linq;

namespace MnestixCore.TemplateBuilder;

/// <summary>
/// Validates whether a Blueprint can be processed by the Mnestix generation pipeline.
/// </summary>
public interface IBlueprintValidator
{
    /// <summary>
    /// Validates structural rules and supported mapping expressions without modifying
    /// the Blueprint or contacting a repository.
    /// </summary>
    /// <param name="blueprint">The complete Blueprint JSON to validate.</param>
    /// <returns>All detected validation errors; an empty collection means valid.</returns>
    IReadOnlyList<BlueprintValidationError> Validate(JObject blueprint);
}
