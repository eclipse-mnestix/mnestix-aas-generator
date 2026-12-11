using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using MnestixCore.AasCreator;
using MnestixCore.AasCreator.Interfaces;
using MnestixCore.AasGenerator;
using MnestixCore.AasGenerator.Interfaces;
using MnestixCore.ConfigurationService.Interfaces;
using MnestixCore.Dtos.AppSettingsOptions;
using MnestixCore.IdGenerator;
using MnestixCore.IdGenerator.Interfaces;
using MnestixCore.RepoProxyClient;
using MnestixCore.RepoProxyClient.Interfaces;
using MnestixCore.RequiredShellsAssertion;
using MnestixCore.RequiredShellsAssertion.Interfaces;
using MnestixCore.RestClientProvider;
using MnestixCore.RestClientProvider.Interfaces;
using MnestixCore.RestClientProvider.OpenIdClientProvider;
using MnestixCore.Shared;
using MnestixCore.Shared.Interfaces;
using MnestixCore.TemplateBuilder;
using MnestixCore.TemplateBuilder.Interfaces;

namespace MnestixCore.DependencyInjection;

/// <summary>
/// Registers the reusable Mnestix AAS Generator capabilities in a dependency injection container.
/// </summary>
public static class MnestixAasGeneratorServiceCollectionExtensions
{
    /// <summary>
    /// Adds the services required to create AAS shells, generate and persist Submodels,
    /// manage Blueprints and Templates, and generate identifiers.
    /// </summary>
    /// <param name="services">The service collection that receives the registrations.</param>
    /// <param name="configuration">
    /// Configuration containing the existing <c>Configuration</c>, <c>RepoProxy</c>,
    /// <c>AasGenerator</c>, <c>CustomerEndpointsSecurity</c>,
    /// <c>RepositoryOpenIdConnect</c>, <c>RequiredShells</c>, and <c>ServerUrls</c> settings.
    /// </param>
    /// <returns>The supplied <paramref name="services"/> instance for chaining.</returns>
    /// <remarks>
    /// Existing registrations are preserved. This allows a host to replace repository access,
    /// time, logging, or other adapters before calling this method.
    /// </remarks>
    public static IServiceCollection AddMnestixAasGenerator(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddLogging();
        services.AddOptions();
        services.Configure<ConfigurationOptions>(
            configuration.GetSection(ConfigurationOptions.Configuration));
        services.Configure<RepoProxyOptions>(
            configuration.GetSection(RepoProxyOptions.RepoProxy));
        services.Configure<AasGeneratorOptions>(
            configuration.GetSection(AasGeneratorOptions.AasGenerator));
        services.Configure<CustomerEndpointsSecurityOptions>(
            configuration.GetSection(CustomerEndpointsSecurityOptions.CustomerEndpointsSecurity));
        services.Configure<RepositoryOpenIdConfiguration>(
            configuration.GetSection(RepositoryOpenIdConfiguration.Options));
        services.Configure<List<RequiredShells>>(
            configuration.GetSection(RequiredShellsOptions.RequiredShellsSectionName));

        RegisterRepositoryClient(services, configuration);

        services.TryAddTransient<IRepoProxyClient, RepoProxyClient.RepoProxyClient>();
        services.TryAddTransient<ISubmodelHandler, SubmodelHandler>();
        services.TryAddTransient<IConfigurationService, ConfigurationService.ConfigurationService>();
        services.TryAddTransient<IAasIdGeneratorService, AasIdGeneratorService>();
        services.TryAddTransient<IMnestixConfigurationProvider, MnestixConfigurationProvider>();
        services.TryAddTransient<IAasCreatorService, AasCreatorService>();
        services.TryAddTransient<IBlueprintCreator, BlueprintCreator>();
        services.TryAddTransient<ITemplateProvider, TemplateProvider>();
        services.TryAddTransient<IBlueprintProvider, BlueprintProvider>();
        services.TryAddTransient<IJsonataConstructInspector, JsonataConstructInspector>();
        services.TryAddTransient<IBlueprintValidator, BlueprintValidator>();
        services.TryAddTransient<ITemplateCreator, TemplateCreator>();
        services.TryAddTransient<IAasGenerator, AasGenerator.AasGenerator>();
        services.TryAddTransient<IDataMapper, DataMapper>();
        services.TryAddTransient<IRequiredShellsAssertion, RequiredShellsAssertion.RequiredShellsAssertion>();
        services.TryAddSingleton(TimeProvider.System);
        services.TryAddSingleton(serviceProvider =>
        {
            var provider = new BaseUrlProvider(
                serviceProvider.GetRequiredService<ILogger<BaseUrlProvider>>());
            var serverUrl = SelectServerUrl(configuration["ServerUrls"]);
            if (serverUrl != null)
            {
                provider.SetBaseUrl(serverUrl);
            }

            return provider;
        });

        return services;
    }

    private static void RegisterRepositoryClient(
        IServiceCollection services,
        IConfiguration configuration)
    {
        // GetValue throws on unparsable values, so a typo cannot silently disable repository auth.
        var repositoryOpenIdEnabled = configuration
            .GetSection(RepositoryOpenIdConfiguration.Options)
            .GetValue<bool>("EnableRepositoryOpenIdAuth", false);

        // Singletons: one repository client per process, so services resolve with or without a scope
        // and the access token is reused and renewed instead of being fetched per scope.
        if (repositoryOpenIdEnabled)
        {
            // A host-provided token source does not need the built-in client-credentials settings.
            if (services.All(descriptor => descriptor.ServiceType != typeof(IAccessTokenService)))
            {
                ValidateRepositoryOpenIdConfiguration(configuration);
            }

            services.TryAddSingleton<IAccessTokenService, AccessTokenService>();
            services.TryAddSingleton<IHttpClientProvider, HttpClientTokenProvider>();
            return;
        }

        services.TryAddSingleton<IHttpClientProvider, HttpClientProvider>();
    }

    private static void ValidateRepositoryOpenIdConfiguration(IConfiguration configuration)
    {
        var section = configuration.GetSection(RepositoryOpenIdConfiguration.Options);
        var missing = new List<string>();
        if (string.IsNullOrWhiteSpace(section["ClientId"]))
        {
            missing.Add("ClientId");
        }

        if (string.IsNullOrWhiteSpace(section["Authority"]) && string.IsNullOrWhiteSpace(section["TokenEndpoint"]))
        {
            missing.Add("Authority or TokenEndpoint");
        }

        if (missing.Count > 0)
        {
            throw new InvalidOperationException(
                $"{RepositoryOpenIdConfiguration.Options}:EnableRepositoryOpenIdAuth is true, but " +
                $"{string.Join(" and ", missing)} is not configured in '{RepositoryOpenIdConfiguration.Options}'.");
        }
    }

    private static string? SelectServerUrl(string? configuredUrls)
    {
        if (string.IsNullOrWhiteSpace(configuredUrls))
        {
            return null;
        }

        var urls = configuredUrls.Split(
            ';',
            StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        return urls.FirstOrDefault(url => url.StartsWith("https:", StringComparison.OrdinalIgnoreCase))
               ?? urls.FirstOrDefault();
    }
}
