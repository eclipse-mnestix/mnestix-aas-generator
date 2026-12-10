using System.Reflection;
using System.Xml.Linq;
using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Mnestix.AasGenerator.Interface;
using MnestixCore.AasCreator.Interfaces;
using MnestixCore.AasGenerator.Interfaces;
using MnestixCore.ConfigurationService.Interfaces;
using MnestixCore.IdGenerator.Interfaces;
using MnestixCore.TemplateBuilder;
using MnestixCore.TemplateBuilder.Interfaces;

namespace Core.Tests.Packaging;

public class NuGetPackageContractTests
{
    private static readonly string[] SharedFacadeOperations =
    [
        "AddDataToAasAsync",
        "CreateAasAsync",
        "CreateBlueprintAsync",
        "CreateTemplateAsync",
        "DeleteBlueprintAsync",
        "GenerateAasIdsAsync",
        "GenerateSubmodelAsync",
        "GenerateSubmodelIdsAsync",
        "GetAllBlueprintsAsync",
        "GetAllTemplatesAsync",
        "GetBlueprintAsync",
        "GetIdGenerationSettingsAsync",
        "PatchIdGenerationSettingAsync",
        "UpdateBlueprintAsync"
    ];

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
    public void SharedFacade_DeclaresEveryNonDeprecatedV2Operation()
    {
        var operationNames = typeof(IAasGeneratorClient)
            .GetMethods()
            .Select(method => method.Name)
            .Order()
            .ToArray();

        operationNames.Should().Equal(SharedFacadeOperations);
    }

    [Test]
    public void AddMnestixAasGenerator_RegistersSharedFacade()
    {
        var extensionType = typeof(IAasGenerator).Assembly.GetType(
            "MnestixCore.DependencyInjection.MnestixAasGeneratorServiceCollectionExtensions");
        var registrationMethod = extensionType!.GetMethod(
            "AddMnestixAasGenerator",
            BindingFlags.Public | BindingFlags.Static,
            [typeof(IServiceCollection), typeof(IConfiguration)]);
        var services = new ServiceCollection();
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["RepositoryOpenIdConnect:EnableRepositoryOpenIdAuth"] = "false"
            })
            .Build();

        registrationMethod!.Invoke(null, [services, configuration]);

        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();
        scope.ServiceProvider.GetService<IAasGeneratorClient>().Should().NotBeNull();
    }

    [Test]
    public void ThreePackageProjects_DefineCoordinatedPackageBoundaries()
    {
        var repositoryRoot = FindRepositoryRoot();
        var interfaceProject = XDocument.Load(Path.Combine(
            repositoryRoot,
            "Mnestix.AasGenerator.Interface",
            "Mnestix.AasGenerator.Interface.csproj"));
        var implementationProject = XDocument.Load(Path.Combine(
            repositoryRoot,
            "MnestixCore",
            "MnestixCore.csproj"));
        var apiClientPath = Path.Combine(
            repositoryRoot,
            "Mnestix.AasGenerator.ApiClient",
            "Mnestix.AasGenerator.ApiClient.csproj");

        File.Exists(apiClientPath).Should().BeTrue(
            "the remote implementation must be independently packageable");

        string? Property(XDocument project, string name) => project
            .Descendants(name)
            .Select(element => element.Value)
            .FirstOrDefault();

        Property(interfaceProject, "PackageId").Should().Be("Mnestix.AasGenerator.Interface");
        Property(implementationProject, "PackageId").Should().Be("Mnestix.AasGenerator");

        var interfaceReferences = interfaceProject
            .Descendants("ProjectReference")
            .Concat(interfaceProject.Descendants("PackageReference"))
            .Select(element => element.Attribute("Include")?.Value)
            .Where(value => value != null)
            .ToArray();
        interfaceReferences.Should().NotContain("Mnestix.AasGenerator");
        interfaceReferences.Should().NotContain("Mnestix.AasGenerator.ApiClient");
        interfaceReferences.Should().NotContain("Microsoft.AspNetCore.Mvc");

        var apiClientProject = XDocument.Load(apiClientPath);
        Property(apiClientProject, "PackageId").Should().Be("Mnestix.AasGenerator.ApiClient");
        Property(apiClientProject, "VersionPrefix").Should().Be("1.7.0");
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

    [Test]
    public void ApiPackageMode_UsesExactPackageInsteadOfCoreProject()
    {
        var repositoryRoot = FindRepositoryRoot();

        foreach (var projectPath in new[]
                 {
                     Path.Combine(repositoryRoot, "MnestixApi", "MnestixApi.csproj"),
                     Path.Combine(repositoryRoot, "Core.Tests", "Core.Tests.csproj"),
                     Path.Combine(repositoryRoot, "Web.Tests", "Web.Tests.csproj")
                 })
        {
            var project = XDocument.Load(projectPath);
            var packageReference = project
                .Descendants("PackageReference")
                .SingleOrDefault(element => element.Attribute("Include")?.Value == "Mnestix.AasGenerator");
            packageReference.Should().NotBeNull($"{Path.GetFileName(projectPath)} must support package mode");
            packageReference!.Attribute("Version")?.Value.Should()
                .Be("$(MnestixAasGeneratorPackageVersion)");
            packageReference.Parent?.Attribute("Condition")?.Value.Should()
                .Contain("UseMnestixAasGeneratorPackage");

            var projectReference = project
                .Descendants("ProjectReference")
                .SingleOrDefault(element => element.Attribute("Include")?.Value.Contains("MnestixCore") == true);
            projectReference.Should().NotBeNull();
            projectReference!.Parent?.Attribute("Condition")?.Value.Should()
                .Contain("UseMnestixAasGeneratorPackage");
        }

        var packageSolution = Path.Combine(repositoryRoot, "MnestixApi.Package.sln");
        File.Exists(packageSolution).Should().BeTrue();
        File.ReadAllText(packageSolution).Should().NotContain(
            "MnestixCore.csproj",
            "the API package solution must consume the NuGet artifact");
    }

    [Test]
    public void DeliveryWorkflows_ValidateAndPublishTheExactPackageArtifact()
    {
        var repositoryRoot = FindRepositoryRoot();
        var dockerfile = File.ReadAllText(Path.Combine(repositoryRoot, "Dockerfile"));
        dockerfile.Should().Contain("ARG PACK_MNESTIX_AAS_GENERATOR=true");
        dockerfile.Should().Contain(
            "Mnestix.AasGenerator.Interface.$MNESTIX_AAS_GENERATOR_PACKAGE_VERSION.nupkg");
        dockerfile.Should().Contain("Mnestix.AasGenerator.$MNESTIX_AAS_GENERATOR_PACKAGE_VERSION.nupkg");

        var validationWorkflow = File.ReadAllText(Path.Combine(
            repositoryRoot,
            ".github",
            "workflows",
            "package-validation.yml"));
        validationWorkflow.Should().Contain("actions/upload-artifact@v4");
        validationWorkflow.Should().Contain("actions/download-artifact@v4");
        validationWorkflow.Should().Contain("MnestixApi.Package.sln");
        validationWorkflow.Should().Contain("UseMnestixAasGeneratorPackage=true");
        validationWorkflow.Should().Contain("PACK_MNESTIX_AAS_GENERATOR=false");
        validationWorkflow.Should().Contain("Mnestix.AasGenerator.Interface.csproj");
        validationWorkflow.Should().Contain("Mnestix.AasGenerator.ApiClient.csproj");
        validationWorkflow.Should().Contain("Interface.Consumer.Tests.csproj");
        validationWorkflow.Should().Contain("ApiClient.Consumer.Tests.csproj");

        var publicationWorkflow = File.ReadAllText(Path.Combine(
            repositoryRoot,
            ".github",
            "workflows",
            "publish-nuget.yml"));
        publicationWorkflow.Should().Contain("packages: write");
        publicationWorkflow.Should().Contain("nuget.pkg.github.com");
        publicationWorkflow.Should().Contain("dotnet nuget push");
        publicationWorkflow.Should().Contain("Mnestix.AasGenerator.Interface.csproj");
        publicationWorkflow.Should().Contain("Mnestix.AasGenerator.ApiClient.csproj");
        publicationWorkflow.Should().Contain("Interface.Consumer.Tests.csproj");
        publicationWorkflow.Should().Contain("ApiClient.Consumer.Tests.csproj");

        File.Exists(Path.Combine(
            repositoryRoot,
            "ApiClient.Consumer.Tests",
            "ApiClient.Consumer.Tests.csproj")).Should().BeTrue();

        var existingApiWorkflow = File.ReadAllText(Path.Combine(
            repositoryRoot,
            ".github",
            "workflows",
            "docker-build.yml"));
        existingApiWorkflow.Should().Contain("dotnet restore MnestixApi.sln");
        existingApiWorkflow.Should().Contain(
            "dotnet build MnestixApi.sln --no-restore --configuration Release");
        existingApiWorkflow.Should().Contain(
            "dotnet test MnestixApi.sln --no-build --verbosity normal --configuration Release");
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
