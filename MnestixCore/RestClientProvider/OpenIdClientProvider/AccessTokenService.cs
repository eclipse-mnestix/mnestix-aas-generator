using IdentityModel.Client;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MnestixCore.Dtos.AppSettingsOptions;
using MnestixCore.RestClientProvider.Interfaces;

namespace MnestixCore.RestClientProvider.OpenIdClientProvider;

/// <inheritdoc />
public class AccessTokenService(
    IOptions<RepositoryOpenIdConfiguration> options,
    ILogger<AccessTokenService> logger,
    TimeProvider timeProvider,
    HttpClient? httpClient = null
    ) : IAccessTokenService
{
    // One client for the service lifetime; a new HttpClient per call leaks sockets.
    private readonly HttpClient _httpClient = httpClient ?? new HttpClient();
    private readonly string _serverUrl = options.Value.Authority;
    private readonly string _discoveryUrl = options.Value.DiscoveryEndpoint;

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
