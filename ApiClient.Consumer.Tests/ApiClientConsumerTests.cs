using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Mnestix.AasGenerator.ApiClient;
using Mnestix.AasGenerator.Interface;

namespace ApiClient.Consumer.Tests;

public class ApiClientConsumerTests
{
    [Test]
    public void Package_RegistersSharedFacadeWithoutLogicOrWebDependencies()
    {
        var services = new ServiceCollection();

        services.AddMnestixAasGeneratorApiClient(options =>
            options.BaseAddress = new Uri("https://generator.example.test"));

        using var provider = services.BuildServiceProvider();
        provider.GetRequiredService<IAasGeneratorClient>()
            .Should()
            .BeOfType<AasGeneratorApiClient>();

        var referencedAssemblies = typeof(AasGeneratorApiClient).Assembly
            .GetReferencedAssemblies()
            .Select(assembly => assembly.Name)
            .ToArray();
        referencedAssemblies.Should().NotContain("MnestixCore");
        referencedAssemblies.Should().NotContain(name =>
            name != null && name.StartsWith("Microsoft.AspNetCore", StringComparison.Ordinal));
    }
}
