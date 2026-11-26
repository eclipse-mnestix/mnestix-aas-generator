using System.Reflection;
using System.Xml.Linq;
using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using MnestixCore.AasCreator.Interfaces;
using MnestixCore.AasGenerator.Interfaces;
using MnestixCore.ConfigurationService.Interfaces;
using MnestixCore.IdGenerator.Interfaces;
using MnestixCore.TemplateBuilder;
using MnestixCore.TemplateBuilder.Interfaces;

namespace Core.Tests.Packaging;

public class NuGetPackageContractTests
{
    private static readonly Type[] ControllerFacingCapabilities =
    [
        typeof(IAasCreatorService),
        typeof(IAasGenerator),
        typeof(IBlueprintCreator),
        typeof(IBlueprintProvider),
        typeof(IBlueprintValidator),
        typeof(ITemplateCreator),
        typeof(ITemplateProvider),
        typeof(IAasIdGeneratorService),
        typeof(IConfigurationService)
    ];

    [Test]
    public void Project_DefinesSupportedNuGetPackageMetadata()
    {
        var project = XDocument.Load(Path.Combine(FindRepositoryRoot(), "MnestixCore", "MnestixCore.csproj"));

        string? Property(string name) => project
            .Descendants(name)
            .Select(element => element.Value)
            .FirstOrDefault();

        Assert.Multiple(() =>
        {
            Property("PackageId").Should().Be("Mnestix.AasGenerator");
            Property("VersionPrefix").Should().Be("1.7.0");
            Property("IsPackable").Should().Be("true");
            Property("GenerateDocumentationFile").Should().Be("true");
            Property("PackageReadmeFile").Should().Be("README.md");
            Property("PackageLicenseExpression").Should().Be("MIT");
            Property("RepositoryUrl").Should().Be("https://github.com/eclipse-mnestix/mnestix-aas-generator");
        });
    }

    [Test]
    public void AddMnestixAasGenerator_RegistersEveryControllerFacingCapability()
    {
        var extensionType = typeof(IAasGenerator).Assembly.GetType(
            "MnestixCore.DependencyInjection.MnestixAasGeneratorServiceCollectionExtensions");
        extensionType.Should().NotBeNull(
            "the package needs one documented composition entry point");

        var registrationMethod = extensionType!.GetMethod(
            "AddMnestixAasGenerator",
            BindingFlags.Public | BindingFlags.Static,
            [typeof(IServiceCollection), typeof(IConfiguration)]);
        registrationMethod.Should().NotBeNull();

        var services = new ServiceCollection();
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["RepositoryOpenIdConnect:EnableRepositoryOpenIdAuth"] = "false"
            })
            .Build();

        var returnedServices = registrationMethod!.Invoke(null, [services, configuration]);
        returnedServices.Should().BeSameAs(services);

        using var provider = services.BuildServiceProvider(
            new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
        using var scope = provider.CreateScope();

        foreach (var capability in ControllerFacingCapabilities)
        {
            scope.ServiceProvider.GetService(capability).Should().NotBeNull(
                $"{capability.Name} is part of the supported package contract");
        }
    }

    private static string FindRepositoryRoot()
    {
        var directory = new DirectoryInfo(TestContext.CurrentContext.TestDirectory);
        while (directory != null && !File.Exists(Path.Combine(directory.FullName, "MnestixApi.sln")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName
               ?? throw new DirectoryNotFoundException("Could not locate the repository root.");
    }
}
