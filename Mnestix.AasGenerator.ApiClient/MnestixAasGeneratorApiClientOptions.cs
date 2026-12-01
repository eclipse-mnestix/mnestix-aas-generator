namespace Mnestix.AasGenerator.ApiClient;

/// <summary>
/// Configures the HTTP implementation of the generator client.
/// </summary>
public sealed class MnestixAasGeneratorApiClientOptions
{
    /// <summary>
    /// Gets or sets the base address of the Mnestix AAS Generator API.
    /// </summary>
    public Uri BaseAddress { get; set; } = null!;

    /// <summary>
    /// Gets or sets the optional value sent through the <c>X-API-KEY</c> header.
    /// </summary>
    public string? ApiKey { get; set; }
}
