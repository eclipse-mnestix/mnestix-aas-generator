using MnestixCore.RestClientProvider.Interfaces;

namespace MnestixCore.RestClientProvider.OpenIdClientProvider;

/// <summary>
/// Reuses a repository access token until shortly before it expires.
/// Concurrent callers share one in-flight token request; a failed request is not cached.
/// </summary>
internal sealed class AccessTokenCache(IAccessTokenService accessTokenService, TimeProvider timeProvider)
{
    /// <summary>
    /// Tokens are renewed this long before they expire, to cover clock skew and request time.
    /// Short-lived tokens use half their lifetime instead, so they are still reused.
    /// </summary>
    internal static readonly TimeSpan RenewBeforeExpiry = TimeSpan.FromSeconds(60);

    private readonly Lock _gate = new();
    private AccessToken? _token;
    private DateTimeOffset _renewAt;
    private Task<AccessToken>? _pending;

    /// <summary>Returns a valid token, requesting a new one only when needed.</summary>
    public Task<AccessToken> GetAsync()
    {
        lock (_gate)
        {
            if (_token != null && timeProvider.GetUtcNow() < _renewAt)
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
                if (token.ExpiresAt is { } expiresAt)
                {
                    var lifetime = expiresAt - timeProvider.GetUtcNow();
                    var margin = lifetime < RenewBeforeExpiry * 2 ? lifetime / 2 : RenewBeforeExpiry;
                    _renewAt = expiresAt - margin;
                }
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
}
