using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Mnestix.AasGenerator.Interface;
using MnestixCore.AasCreator.Interfaces;
using MnestixCore.AasGenerator.Interfaces;
using MnestixCore.ConfigurationService.Interfaces;
using MnestixCore.DependencyInjection;
using MnestixCore.IdGenerator.Interfaces;
using MnestixCore.TemplateBuilder;
using MnestixCore.TemplateBuilder.Interfaces;

namespace Package.Consumer.Tests;

public class PackageConsumerTests
{
    [Test]
    public void Package_RegistersDocumentedCapabilitiesWithoutWebHost()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["RepositoryOpenIdConnect:EnableRepositoryOpenIdAuth"] = "false"
            })
            .Build();
        var services = new ServiceCollection();

        services.AddMnestixAasGenerator(configuration);

        using var provider = services.BuildServiceProvider(
            new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
        using var scope = provider.CreateScope();

        Type[] capabilities =
        [
            typeof(IAasCreatorService),
            typeof(IAasGenerator),
            typeof(IBlueprintCreator),
            typeof(IBlueprintProvider),
            typeof(IBlueprintValidator),
            typeof(ITemplateCreator),
            typeof(ITemplateProvider),
            typeof(IAasIdGeneratorService),
            typeof(IConfigurationService),
            typeof(IAasGeneratorClient)
        ];

        foreach (var capability in capabilities)
        {
            scope.ServiceProvider.GetRequiredService(capability).Should().NotBeNull();
        }
    }
}
