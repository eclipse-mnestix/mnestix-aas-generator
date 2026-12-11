using IdentityModel.Client;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MnestixCore.Dtos.AppSettingsOptions;
using MnestixCore.RestClientProvider.Interfaces;

namespace MnestixCore.RestClientProvider.OpenIdClientProvider;

/// <inheritdoc />
public class AccessTokenService : IAccessTokenService
{
    private static readonly TimeSpan TokenRequestTimeout = TimeSpan.FromSeconds(30);

    private readonly IOptions<RepositoryOpenIdConfiguration> options;
    private readonly ILogger<AccessTokenService> logger;
    private readonly TimeProvider timeProvider;
    private readonly HttpClient _httpClient;
    private readonly string _serverUrl;
    private readonly string _discoveryUrl;

    /// <summary>Creates the service with its own HTTP client for the token endpoint.</summary>
    public AccessTokenService(
        IOptions<RepositoryOpenIdConfiguration> options,
        ILogger<AccessTokenService> logger,
        TimeProvider timeProvider)
        : this(options, logger, timeProvider, null)
    {
    }

    // Not a public constructor parameter: DI would otherwise inject the host's HttpClient registration,
    // which may be scoped (captive dependency) or configured for a different service.
    internal AccessTokenService(
        IOptions<RepositoryOpenIdConfiguration> options,
        ILogger<AccessTokenService> logger,
        TimeProvider timeProvider,
        HttpClient? httpClient)
    {
        this.options = options;
        this.logger = logger;
        this.timeProvider = timeProvider;
        // One client for the service lifetime; recycled connections pick up DNS changes.
        _httpClient = httpClient ?? new HttpClient(
            new SocketsHttpHandler { PooledConnectionLifetime = TimeSpan.FromMinutes(5) })
        {
            Timeout = TokenRequestTimeout
        };
        _serverUrl = options.Value.Authority;
        _discoveryUrl = options.Value.DiscoveryEndpoint;
    }

    /// <inheritdoc />
    public async Task<AccessToken> GetTokenAsync()
    {
        var tokenEndpoint = await GetTokenEndpoint();

        var tokenResponse = await _httpClient.RequestClientCredentialsTokenAsync(new ClientCredentialsTokenRequest
        {
            Address = tokenEndpoint,
            ClientId = options.Value.ClientId,
            ClientSecret = options.Value.ClientSecret,
        });

        if (tokenResponse.AccessToken is null)
        {
            throw new ApplicationException(
                $"Failed to retrieve the access token from the token response: {tokenResponse.Error}");
        }

        DateTimeOffset? expiresAt = tokenResponse.ExpiresIn > 0
            ? timeProvider.GetUtcNow().AddSeconds(tokenResponse.ExpiresIn)
            : null;
        logger.LogDebug("Retrieved repository access token, expires at {ExpiresAt}", expiresAt);

        return new AccessToken(tokenResponse.AccessToken, expiresAt);
    }

    private async Task<string?> GetTokenEndpoint()
    {
        var tokenEndpoint = options.Value.TokenEndpoint;

        if (!string.IsNullOrWhiteSpace(tokenEndpoint)) return tokenEndpoint;

        var discoveryDoc = await _httpClient.GetDiscoveryDocumentAsync(new DiscoveryDocumentRequest
        {
            Address = $"{_serverUrl}/{_discoveryUrl}",
            Policy =
            {
                ValidateIssuerName = options.Value.ValidateIssuer,
            }
        });

        if (discoveryDoc.IsError)
        {
            throw new HttpRequestException(discoveryDoc.Error);
        }

        tokenEndpoint = discoveryDoc.TokenEndpoint;

        return tokenEndpoint;
    }
}
