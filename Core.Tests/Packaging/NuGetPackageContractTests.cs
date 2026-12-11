using System.Reflection;
using System.Xml.Linq;
using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using MnestixCore.AasCreator.Interfaces;
using MnestixCore.AasGenerator.Interfaces;
using MnestixCore.ConfigurationService.Interfaces;
using MnestixCore.DependencyInjection;
using MnestixCore.IdGenerator.Interfaces;
using MnestixCore.RequiredShellsAssertion.Interfaces;
using MnestixCore.RestClientProvider;
using MnestixCore.RestClientProvider.Interfaces;
using MnestixCore.RestClientProvider.OpenIdClientProvider;
using MnestixCore.Shared;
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

    [TestCase("1")]
    [TestCase("yes")]
    public void AddMnestixAasGenerator_InvalidRepositoryOpenIdFlag_Throws(string value)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["RepositoryOpenIdConnect:EnableRepositoryOpenIdAuth"] = value
            })
            .Build();

        var act = () => new ServiceCollection().AddMnestixAasGenerator(configuration);

        act.Should().Throw<InvalidOperationException>(
            "an unparsable flag must not silently disable repository authentication");
    }

    [TestCase("true", typeof(HttpClientTokenProvider))]
    [TestCase("false", typeof(HttpClientProvider))]
    [TestCase(null, typeof(HttpClientProvider))]
    public void AddMnestixAasGenerator_RepositoryOpenIdFlag_SelectsHttpClientProvider(string? value, Type expected)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["RepositoryOpenIdConnect:EnableRepositoryOpenIdAuth"] = value,
                ["RepositoryOpenIdConnect:Authority"] = "https://keycloak.example/realms/test",
                ["RepositoryOpenIdConnect:ClientId"] = "client"
            })
            .Build();
        var services = new ServiceCollection();

        services.AddMnestixAasGenerator(configuration);

        var descriptor = services.Single(d => d.ServiceType == typeof(IHttpClientProvider));
        descriptor.ImplementationType.Should().Be(expected);
        descriptor.Lifetime.Should().Be(ServiceLifetime.Singleton,
            "one repository client per process keeps tokens and connections across requests");
    }

    [TestCase(null, "https://keycloak.example/realms/test", null, "ClientId")]
    [TestCase("client", null, null, "Authority or TokenEndpoint")]
    [TestCase(null, null, null, "ClientId and Authority or TokenEndpoint")]
    public void AddMnestixAasGenerator_OpenIdEnabledWithIncompleteSettings_Throws(
        string? clientId, string? authority, string? tokenEndpoint, string expectedMissing)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["RepositoryOpenIdConnect:EnableRepositoryOpenIdAuth"] = "true",
                ["RepositoryOpenIdConnect:ClientId"] = clientId,
                ["RepositoryOpenIdConnect:Authority"] = authority,
                ["RepositoryOpenIdConnect:TokenEndpoint"] = tokenEndpoint
            })
            .Build();

        var act = () => new ServiceCollection().AddMnestixAasGenerator(configuration);

        act.Should().Throw<InvalidOperationException>().WithMessage($"*{expectedMissing} is not configured*");
    }

    [Test]
    public void AddMnestixAasGenerator_OpenIdWithTokenEndpointOnly_IsAccepted()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["RepositoryOpenIdConnect:EnableRepositoryOpenIdAuth"] = "true",
                ["RepositoryOpenIdConnect:ClientId"] = "client",
                ["RepositoryOpenIdConnect:TokenEndpoint"] = "https://keycloak.example/token"
            })
            .Build();

        var act = () => new ServiceCollection().AddMnestixAasGenerator(configuration);

        act.Should().NotThrow();
    }

    [TestCase("false")]
    [TestCase("true")]
    public void AddMnestixAasGenerator_ResolvesEveryCapabilityFromRootProviderWithoutScope(string openIdEnabled)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["RepositoryOpenIdConnect:EnableRepositoryOpenIdAuth"] = openIdEnabled,
                ["RepositoryOpenIdConnect:Authority"] = "https://keycloak.example/realms/test",
                ["RepositoryOpenIdConnect:ClientId"] = "client"
            })
            .Build();
        var services = new ServiceCollection();
        services.AddMnestixAasGenerator(configuration);

        using var provider = services.BuildServiceProvider(
            new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });

        foreach (var capability in ControllerFacingCapabilities.Append(typeof(IRequiredShellsAssertion)))
        {
            provider.GetService(capability).Should().NotBeNull(
                $"{capability.Name} must be usable from console apps and background workers without a scope");
        }
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase(" ; ")]
    public void AddMnestixAasGenerator_WithoutServerUrls_ExplainsMissingConfiguration(string? serverUrls)
    {
        var baseUrlProvider = BuildBaseUrlProvider(serverUrls);

        var act = () => baseUrlProvider.GetBaseUrl();

        act.Should().Throw<InvalidOperationException>().WithMessage("*ServerUrls*");
    }

    [TestCase("http://repo:5065/repo", "http://repo:5065/repo/")]
    [TestCase("http://first/;https://secure/", "https://secure/")]
    [TestCase("http://first/;http://second/", "http://first/")]
    public void AddMnestixAasGenerator_WithServerUrls_SelectsRepositoryBaseUrl(string serverUrls, string expected)
    {
        BuildBaseUrlProvider(serverUrls).GetBaseUrl().Should().Be(expected);
    }

    private static BaseUrlProvider BuildBaseUrlProvider(string? serverUrls)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["ServerUrls"] = serverUrls })
            .Build();
        var services = new ServiceCollection().AddMnestixAasGenerator(configuration);
        return services.BuildServiceProvider().GetRequiredService<BaseUrlProvider>();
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

        var publicationWorkflow = File.ReadAllText(Path.Combine(
            repositoryRoot,
            ".github",
            "workflows",
            "publish-nuget.yml"));
        publicationWorkflow.Should().Contain("packages: write");
        publicationWorkflow.Should().Contain("nuget.pkg.github.com");
        publicationWorkflow.Should().Contain("dotnet nuget push");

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
