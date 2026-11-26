using MnestixCore.Dtos;
namespace MnestixCore.AasCreator.Interfaces;

/// <summary>
/// Creates Asset Administration Shells and coordinates optional Submodel generation.
/// </summary>
/// <remarks>
/// Operations persist data through the configured repository adapter. The returned status
/// must be inspected because repository conflicts and generation failures are represented
/// as result values.
/// </remarks>
public interface IAasCreatorService
{
    /// <summary>
    /// Creates an AAS without generating Submodels.
    /// </summary>
    /// <param name="assetIdShortParam">The asset idShort used by configured identifier patterns.</param>
    /// <param name="globalAssetId">An optional global asset identifier that overrides generation.</param>
    /// <param name="options">Optional AAS metadata such as administration, extensions, and thumbnail.</param>
    /// <param name="aasId">An optional AAS identifier that overrides generation.</param>
    /// <returns>The identifiers, creation status, and any repository error information.</returns>
    Task<AasCreationResult> CreateAasAsync(string assetIdShortParam, string? globalAssetId = null, AasCreationOptions? options = null, string? aasId = null);

    /// <summary>
    /// Creates an AAS and optionally generates and persists Submodels from Blueprints first.
    /// </summary>
    /// <param name="assetIdShortParam">The asset idShort used by configured identifier patterns.</param>
    /// <param name="input">AAS metadata, existing Submodel IDs, Blueprint IDs, and mapping data.</param>
    /// <param name="overwrite">Whether an existing shell may be replaced.</param>
    /// <returns>
    /// The AAS identifiers, aggregate status, per-Blueprint generation results, previous
    /// shell when overwritten, and any orphaned Submodel identifiers.
    /// </returns>
    /// <remarks>
    /// Generated Submodels are posted before the shell. On failure the service attempts
    /// rollback and reports any Submodels it could not remove.
    /// </remarks>
    Task<AasCreationWithSubmodelsResult> CreateAasWithSubmodelsAsync(
        string assetIdShortParam,
        CreateAasParameters? input = null,
        bool overwrite = false);
}