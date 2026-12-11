namespace MnestixCore.RestClientProvider.Interfaces;

/// <summary>
/// An access token for the repository and the moment it stops being valid.
/// </summary>
/// <param name="Value">The bearer token sent in the <c>Authorization</c> header.</param>
/// <param name="ExpiresAt">
/// When the token expires, or <see langword="null"/> when the issuer did not say.
/// Tokens without an expiry are not reused.
/// </param>
public sealed record AccessToken(string Value, DateTimeOffset? ExpiresAt);
