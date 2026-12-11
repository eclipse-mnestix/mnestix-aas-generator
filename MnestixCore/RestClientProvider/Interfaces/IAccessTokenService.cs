using MnestixCore.Dtos.AppSettingsOptions;

namespace MnestixCore.RestClientProvider.Interfaces;

/// <summary>
/// Service for managing and retrieving OAuth2 access tokens using the client credentials flow.
/// </summary>
/// <remarks>
/// This service is responsible for interacting with an OpenID Connect provider to 
/// obtain OAuth2 access tokens. It uses configuration settings provided via 
/// <see cref="RepositoryOpenIdConfiguration"/> to communicate with the authentication 
/// server. Callers do not need to cache the result: the repository client reuses a token
/// until shortly before <see cref="AccessToken.ExpiresAt"/> and requests a new one on demand.
/// Register your own implementation before <c>AddMnestixAasGenerator</c> to obtain tokens differently.
/// </remarks>
public interface IAccessTokenService
{
    /// <summary>
    /// Asynchronously retrieves a new access token using the client credentials flow.
    /// </summary>
    /// <returns>The token and its expiry.</returns>
    public Task<AccessToken> GetTokenAsync();
}