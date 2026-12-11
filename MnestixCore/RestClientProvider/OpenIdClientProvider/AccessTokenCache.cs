using MnestixCore.RestClientProvider.Interfaces;

namespace MnestixCore.RestClientProvider.OpenIdClientProvider;

/// <summary>
/// Reuses a repository access token until shortly before it expires.
/// Concurrent callers share one in-flight token request; a failed request is not cached.
/// </summary>
internal sealed class AccessTokenCache(IAccessTokenService accessTokenService, TimeProvider timeProvider)
{
    /// <summary>Tokens are renewed this long before they expire, to cover clock skew and request time.</summary>
    internal static readonly TimeSpan RenewBeforeExpiry = TimeSpan.FromSeconds(60);

    private readonly Lock _gate = new();
    private AccessToken? _token;
    private Task<AccessToken>? _pending;

    /// <summary>Returns a valid token, requesting a new one only when needed.</summary>
    public Task<AccessToken> GetAsync()
    {
        lock (_gate)
        {
            if (_token != null && IsUsable(_token))
            {
                return Task.FromResult(_token);
            }

            if (_pending != null)
            {
                return _pending;
            }

            var fetch = FetchAsync();
            // A fetch that completed synchronously has already run its cleanup; do not keep it.
            _pending = fetch.IsCompleted ? null : fetch;
            return fetch;
        }
    }

    /// <summary>
    /// Discards <paramref name="rejected"/> so the next <see cref="GetAsync"/> requests a new token.
    /// A token that was already replaced by another caller is left alone.
    /// </summary>
    public void Invalidate(AccessToken rejected)
    {
        lock (_gate)
        {
            if (ReferenceEquals(_token, rejected))
            {
                _token = null;
            }
        }
    }

    private async Task<AccessToken> FetchAsync()
    {
        try
        {
            var token = await accessTokenService.GetTokenAsync();
            lock (_gate)
            {
                // Without an expiry we cannot know when to renew, so the token is used once.
                _token = token.ExpiresAt == null ? null : token;
            }

            return token;
        }
        finally
        {
            lock (_gate)
            {
                _pending = null;
            }
        }
    }

    private bool IsUsable(AccessToken token) =>
        token.ExpiresAt - RenewBeforeExpiry > timeProvider.GetUtcNow();
}
