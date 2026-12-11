using MnestixCore.RestClientProvider.Interfaces;
using RestSharp;

namespace MnestixCore.RestClientProvider.OpenIdClientProvider;

/// <summary>
/// Provides one RestClient that authenticates every repository request with an access token.
/// Tokens are reused until shortly before they expire and renewed automatically; a request
/// rejected with 401 is retried once with a new token. Intended to be registered as singleton.
/// </summary>
public class HttpClientTokenProvider : IHttpClientProvider, IDisposable
{
    private readonly AccessTokenCache _tokenCache;
    private readonly Func<HttpMessageHandler>? _innerHandlerFactory;
    private readonly Lock _gate = new();
    private RestClient? _client;

    /// <summary>Creates the provider using the given token source and clock.</summary>
    public HttpClientTokenProvider(IAccessTokenService accessTokenService, TimeProvider timeProvider)
        : this(accessTokenService, timeProvider, null)
    {
    }

    /// <summary>Test seam: replaces the network handler below the token handler.</summary>
    internal HttpClientTokenProvider(
        IAccessTokenService accessTokenService,
        TimeProvider timeProvider,
        Func<HttpMessageHandler>? innerHandlerFactory)
    {
        _tokenCache = new AccessTokenCache(accessTokenService, timeProvider);
        _innerHandlerFactory = innerHandlerFactory;
    }

    /// <inheritdoc />
    public Task<IRestClient> GetConfiguredClientAsync(string baseUrl)
    {
        lock (_gate)
        {
            // shortcut: the client keeps the first base URL and RestSharp's default connection pool, so a later
            // BaseUrlProvider.SetBaseUrl or a DNS change of the repository is not picked up until restart.
            // Rebuild the client on URL change, or configure PooledConnectionLifetime, if that becomes necessary.
            _client ??= new RestClient(new RestClientOptions(baseUrl)
            {
                ConfigureMessageHandler = inner =>
                    new AccessTokenHandler(_tokenCache) { InnerHandler = _innerHandlerFactory?.Invoke() ?? inner }
            });
            return Task.FromResult<IRestClient>(_client);
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _client?.Dispose();
        GC.SuppressFinalize(this);
    }
}
