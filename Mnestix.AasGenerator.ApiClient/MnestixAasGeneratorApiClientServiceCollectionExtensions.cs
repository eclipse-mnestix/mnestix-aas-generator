using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Mnestix.AasGenerator.Interface;

namespace Mnestix.AasGenerator.ApiClient;

/// <summary>
/// Registers the HTTP implementation of the Mnestix AAS Generator facade.
/// </summary>
public static class MnestixAasGeneratorApiClientServiceCollectionExtensions
{
    /// <summary>
    /// Adds the API client and returns its HTTP builder for additional handlers or policies.
    /// </summary>
    public static IHttpClientBuilder AddMnestixAasGeneratorApiClient(
        this IServiceCollection services,
        Action<MnestixAasGeneratorApiClientOptions> configure)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configure);

        services.Configure(configure);
        return services.AddHttpClient<IAasGeneratorClient, AasGeneratorApiClient>(
            (serviceProvider, httpClient) =>
            {
                var options = serviceProvider
                    .GetRequiredService<IOptions<MnestixAasGeneratorApiClientOptions>>()
                    .Value;
                var baseAddress = options.BaseAddress
                                  ?? throw new InvalidOperationException(
                                      "The Mnestix AAS Generator API base address is required.");
                httpClient.BaseAddress = baseAddress.AbsoluteUri.EndsWith("/", StringComparison.Ordinal)
                    ? baseAddress
                    : new Uri(baseAddress.AbsoluteUri + "/", UriKind.Absolute);
                if (!string.IsNullOrWhiteSpace(options.ApiKey))
                {
                    httpClient.DefaultRequestHeaders.Add("X-API-KEY", options.ApiKey);
                }
            });
    }
}
