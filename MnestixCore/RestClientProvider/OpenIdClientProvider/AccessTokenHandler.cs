using System.Net;
using System.Net.Http.Headers;

namespace MnestixCore.RestClientProvider.OpenIdClientProvider;

/// <summary>
/// Adds the repository access token to every request. When the repository answers 401,
/// the token is discarded, a new one is requested, and the request is sent once more.
/// </summary>
/// <remarks>
/// Retrying is safe: a 401 means the repository rejected the request before acting on it,
/// and RestSharp request bodies are buffered so they can be sent twice.
/// </remarks>
internal sealed class AccessTokenHandler(AccessTokenCache tokenCache) : DelegatingHandler
{
    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        var token = await tokenCache.GetAsync().WaitAsync(cancellationToken);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token.Value);
        var response = await base.SendAsync(request, cancellationToken);

        if (response.StatusCode != HttpStatusCode.Unauthorized)
        {
            return response;
        }

        // Release the rejected response (and its connection) before waiting for a new token.
        response.Dispose();
        tokenCache.Invalidate(token);
        var renewed = await tokenCache.GetAsync().WaitAsync(cancellationToken);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", renewed.Value);
        return await base.SendAsync(request, cancellationToken);
    }
}
