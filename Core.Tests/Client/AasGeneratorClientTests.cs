using FluentAssertions;
using Mnestix.AasGenerator.Interface;
using MnestixCore.AasCreator;
using MnestixCore.AasCreator.Interfaces;
using MnestixCore.AasGenerator;
using MnestixCore.AasGenerator.Interfaces;
using MnestixCore.Client;
using MnestixCore.ConfigurationService.Interfaces;
using MnestixCore.Dtos;
using MnestixCore.Dtos.AddDataToAas;
using MnestixCore.Dtos.InplaceGeneration;
using MnestixCore.Errors;
using MnestixCore.IdGenerator.Interfaces;
using MnestixCore.TemplateBuilder;
using MnestixCore.TemplateBuilder.Interfaces;
using Moq;
using Newtonsoft.Json.Linq;

namespace Core.Tests.Client;

public class AasGeneratorClientTests
{
    private readonly Mock<IAasCreatorService> _aasCreator = new();
    private readonly Mock<IAasGenerator> _aasGenerator = new();
    private readonly Mock<IBlueprintProvider> _blueprintProvider = new();
    private readonly Mock<IBlueprintCreator> _blueprintCreator = new();
    private readonly Mock<ITemplateProvider> _templateProvider = new();
    private readonly Mock<ITemplateCreator> _templateCreator = new();
    private readonly Mock<IAasIdGeneratorService> _idGenerator = new();
    private readonly Mock<IConfigurationService> _configuration = new();

    [Test]
    public async Task CreateAasAsync_WhenCreationSucceeds_ReturnsSharedResponse()
    {
        var ids = new AasIds("asset-id", "asset-short", "aas-id", "aas-short");
        _aasCreator
            .Setup(service => service.CreateAasWithSubmodelsAsync(
                "asset-short",
                It.IsAny<CreateAasParameters?>(),
                false))
            .ReturnsAsync(new AasCreationWithSubmodelsResult(
                ids,
                AasCreationStatus.Created,
                []));

        var result = await CreateSut().CreateAasAsync("asset-short");

        result.AssetId.Should().Be("asset-id");
        result.AasId.Should().Be("aas-id");
        result.SubmodelResults.Should().BeEmpty();
    }

    [Test]
    public async Task CreateAasAsync_WhenAasExists_ThrowsSharedConflict()
    {
        var ids = new AasIds("asset-id", "asset-short", "aas-id", "aas-short");
        _aasCreator
            .Setup(service => service.CreateAasWithSubmodelsAsync(
                It.IsAny<string>(),
                It.IsAny<CreateAasParameters?>(),
                It.IsAny<bool>()))
            .ReturnsAsync(new AasCreationWithSubmodelsResult(
                ids,
                AasCreationStatus.Conflict,
                [],
                errorMessage: "AAS already exists.",
                orphanedSubmodelIds: ["submodel-id"]));

        var action = () => CreateSut().CreateAasAsync("asset-short");

        var exception = await action.Should().ThrowAsync<AasGeneratorClientException>();
        exception.Which.ErrorCode.Should().Be(AasGeneratorClientErrorCode.Conflict);
        exception.Which.Details!["orphanedSubmodelIds"]!
            .ToObject<string[]>()
            .Should()
            .Contain("submodel-id");
    }

    [Test]
    public async Task AddDataToAasAsync_WhenGenerationSucceeds_ReturnsResults()
    {
        _aasGenerator
            .Setup(generator => generator.AddDataToAasAsync(
                "encoded-aas",
                It.IsAny<IEnumerable<string>>(),
                It.IsAny<JObject>(),
                "en",
                false,
                It.IsAny<string?>()))
            .ReturnsAsync([
                new AasGeneratorResult
                {
                    BlueprintId = "blueprint-id",
                    Success = true,
                    GeneratedSubmodelId = "submodel-id"
                }
            ]);
        var request = new AddDataToAasRequest
        {
            BlueprintsIds = ["blueprint-id"],
            Data = new JObject(),
            Language = "en"
        };

        var result = await CreateSut().AddDataToAasAsync("encoded-aas", request);

        result.Results.Should().ContainSingle(resultItem => resultItem.Success);
    }

    [Test]
    public async Task GenerateSubmodelAsync_WhenBlueprintValidationFails_ThrowsInternalFailureWithDetails()
    {
        var error = new BlueprintValidationError(
            BlueprintValidationRule.EmptyMappingExpression,
            "submodelElements[0]",
            "Mapping expression is empty.");
        var generationResult = new AasGeneratorResult
        {
            BlueprintId = "blueprint-id",
            Success = false,
            Error = new AasGeneratorErrorDto(
                AasGeneratorErrorCode.BlueprintValidationFailed,
                "Blueprint validation failed.",
                new ValidationErrorContext([error]))
        };
        _aasGenerator
            .Setup(generator => generator.BuildSubmodelAsync(
                "blueprint-id",
                It.IsAny<JObject>(),
                null,
                false,
                It.IsAny<string?>()))
            .ReturnsAsync(new BuiltSubmodel { Result = generationResult });

        var action = () => CreateSut().GenerateSubmodelAsync(new InplaceGenerationRequest
        {
            BlueprintId = "blueprint-id",
            Data = new JObject()
        });

        var exception = await action.Should().ThrowAsync<AasGeneratorClientException>();
        exception.Which.ErrorCode.Should().Be(AasGeneratorClientErrorCode.InternalFailure);
        exception.Which.Details!["errors"]!.Should().HaveCount(1);
    }

    [Test]
    public async Task GetIdGenerationSettingsAsync_WhenSettingsAreMissing_ThrowsNotFound()
    {
        _configuration
            .Setup(service => service.GetIdGenerationSettings())
            .ReturnsAsync((JObject?)null);

        var action = () => CreateSut().GetIdGenerationSettingsAsync();

        var exception = await action.Should().ThrowAsync<AasGeneratorClientException>();
        exception.Which.ErrorCode.Should().Be(AasGeneratorClientErrorCode.NotFound);
    }

    private AasGeneratorClient CreateSut() =>
        new(
            _aasCreator.Object,
            _aasGenerator.Object,
            _blueprintProvider.Object,
            _blueprintCreator.Object,
            _templateProvider.Object,
            _templateCreator.Object,
            _idGenerator.Object,
            _configuration.Object);
}
