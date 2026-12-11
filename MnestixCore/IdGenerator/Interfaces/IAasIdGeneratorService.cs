using MnestixCore.Dtos;

namespace MnestixCore.IdGenerator.Interfaces;

/// <summary>
/// Generates AAS, asset, and Submodel identifiers according to the repository-backed
/// Mnestix ID-generation settings.
/// </summary>
public interface IAasIdGeneratorService
{
    /// <summary>
    /// Generates the identifiers required for one AAS and its asset.
    /// </summary>
    /// <param name="assetIdShortParam">Optional asset idShort used by configured ID patterns.</param>
    /// <param name="globalAssetId">Optional global asset identifier that overrides generation.</param>
    /// <param name="aasId">Optional AAS identifier that overrides generation.</param>
    /// <returns>The generated or caller-supplied identifiers and idShort values.</returns>
    Task<AasIds> GenerateAasIdsAsync(string? assetIdShortParam = null, string? globalAssetId = null, string? aasId = null);

    /// <summary>
    /// Generates one or more Submodel identifiers using the configured Submodel ID pattern.
    /// </summary>
    /// <param name="count">The number of unique identifiers to generate.</param>
    /// <returns>The generated identifiers in request order.</returns>
    /// <exception cref="ArgumentOutOfRangeException">The count exceeds the implementation limit.</exception>
    Task<List<string>> GenerateSubmodelIdsAsync(uint count = 1);
}