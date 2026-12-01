using MnestixCore.AasGenerator;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace MnestixCore.Dtos;

/// <summary>
/// Response for creating an AAS with optional submodels.
/// Contains AAS creation info and submodel generation results if submodels were requested.
/// </summary>
public class CreateAasResponse
{
    /// <summary>
    /// Indicates whether the operation created a new shell or overwrote an existing shell.
    /// This application-level outcome is not serialized into the REST response body.
    /// </summary>
    [JsonIgnore]
    public AasCreationOutcome Outcome { get; init; }

    /// <summary>
    /// The assetId, e.g.:https://domain.biz/xdtzq0F
    /// </summary>
    public string AssetId { get; init; } = null!;

    /// <summary>
    /// The assetId encoded in base64
    /// </summary>
    public string Base64EncodedAssetId { get; init; } = null!;

    /// <summary>
    /// The aasId, e.g.: aas_xdtzq0F
    /// </summary>
    public string AasId { get; init; } = null!;

    /// <summary>
    /// The aasId encoded in base64
    /// </summary>
    public string Base64EncodedAasId { get; init; } = null!;

    /// <summary>
    /// Repository URL where the AAS gets stored.
    /// </summary>
    public string AasRepoUrl { get; init; } = null!;

    /// <summary>
    /// Results from submodel generation. Empty if no submodels were requested.
    /// </summary>
    public IEnumerable<AasGeneratorResult> SubmodelResults { get; init; } = Enumerable.Empty<AasGeneratorResult>();

    /// <summary>
    /// The full old AAS shell JSON as captured before an overwrite (overwrite=true and a shell already existed).
    /// Absent from the response when nothing was overwritten.
    /// </summary>
    [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
    public JObject? PreviousAas { get; init; }
}

/// <summary>
/// Describes the successful AAS creation outcome.
/// </summary>
public enum AasCreationOutcome
{
    Created,
    Overwritten
}
