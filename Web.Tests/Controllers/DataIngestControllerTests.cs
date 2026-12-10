using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using MnestixApi.Controllers;
using MnestixCore.AasCreator.Interfaces;
using MnestixCore.AasGenerator;
using MnestixCore.AasGenerator.Interfaces;
using MnestixCore.Client;
using MnestixCore.ConfigurationService.Interfaces;
using MnestixCore.Dtos.AddDataToAas;
using MnestixCore.Errors;
using MnestixCore.IdGenerator.Interfaces;
using MnestixCore.TemplateBuilder;
using MnestixCore.TemplateBuilder.Interfaces;
using Moq;
using Newtonsoft.Json.Linq;

namespace Web.Tests.Controllers;

public class DataIngestControllerTests
{
    private Mock<IAasGenerator> _aasGeneratorMock = null!;
    private DataIngestController _controller = null!;

    private static readonly AddDataToAasRequest DefaultRequest = new()
    {
        BlueprintsIds = ["urn:smtemplate:Test"],
        Data = new JObject()
    };

    [SetUp]
    public void SetUp()
    {
        _aasGeneratorMock = new Mock<IAasGenerator>();
        _controller = new DataIngestController(
            CreateClient(_aasGeneratorMock.Object),
            Mock.Of<ILogger<DataIngestController>>());
    }

    [Test]
    public async Task AddDataToAas_WithPayloadLimitFailure_Returns400FromGeneratorResult()
    {
        var request = new AddDataToAasRequest
        {
            BlueprintsIds = Enumerable.Range(1, 201).Select(i => $"urn:smtemplate:Test-{i}").ToList(),
            Data = new JObject()
        };
        _aasGeneratorMock
            .Setup(x => x.AddDataToAasAsync(
                It.IsAny<string>(),
                It.IsAny<IEnumerable<string>>(),
                It.IsAny<JObject>(),
                It.IsAny<string?>(),
                It.IsAny<bool>(),
                It.IsAny<string?>()))
            .ReturnsAsync(request.BlueprintsIds.Select(id => new AasGeneratorResult
            {
                BlueprintId = id,
                Success = false,
                Error = new AasGeneratorErrorDto(
                    AasGeneratorErrorCode.InvalidInput,
                    "Too many blueprint IDs. Up to 200 blueprints can be added at once.",
                    null)
            }));

        var actionResult = await _controller.AddDataToAas("dGVzdA==", request);

        actionResult.Should().BeOfType<BadRequestObjectResult>();
        _aasGeneratorMock.Verify(
            x => x.AddDataToAasAsync(
                It.IsAny<string>(),
                It.IsAny<IEnumerable<string>>(),
                It.IsAny<JObject>(),
                It.IsAny<string?>(),
                It.IsAny<bool>(),
                It.IsAny<string?>()),
            Times.Once);
    }

    [Test]
    public async Task AddDataToAas_WithExactlyDefaultLimitBlueprintIds_InvokesGenerator()
    {
        // ARRANGE: 200 IDs == the default limit, so the request must pass through to the generator
        var request = new AddDataToAasRequest
        {
            BlueprintsIds = Enumerable.Range(1, 200).Select(i => $"urn:smtemplate:Test-{i}").ToList(),
            Data = new JObject()
        };
        _aasGeneratorMock
            .Setup(x => x.AddDataToAasAsync(It.IsAny<string>(), It.IsAny<IEnumerable<string>>(), It.IsAny<JObject>(), It.IsAny<string?>(), It.IsAny<bool>(), It.IsAny<string?>()))
            .ReturnsAsync([new AasGeneratorResult { BlueprintId = "urn:smtemplate:Test-1", Success = true }]);

        // ACT
        var actionResult = await _controller.AddDataToAas("dGVzdA==", request);

        // ASSERT: not rejected, and the generator was called once
        actionResult.Should().NotBeOfType<BadRequestObjectResult>();
        _aasGeneratorMock.Verify(
            x => x.AddDataToAasAsync(It.IsAny<string>(), It.IsAny<IEnumerable<string>>(), It.IsAny<JObject>(), It.IsAny<string?>(), It.IsAny<bool>(), It.IsAny<string?>()),
            Times.Once);
    }

    [Test]
    public async Task AddDataToAas_WhenBlueprintValidationFails_Returns500()
    {
        // ARRANGE
        var validationErrors = new List<BlueprintValidationError>
        {
            new(BlueprintValidationRule.EmptyMappingExpression, "submodelElements[0]", "Mapping expression is empty.")
        };
        var result = new AasGeneratorResult
        {
            BlueprintId = "urn:smtemplate:Test",
            Success = false,
            Error = new AasGeneratorErrorDto(
                AasGeneratorErrorCode.BlueprintValidationFailed,
                "Blueprint validation failed.",
                new ValidationErrorContext(validationErrors))
        };

        _aasGeneratorMock
            .Setup(x => x.AddDataToAasAsync(It.IsAny<string>(), It.IsAny<IEnumerable<string>>(), It.IsAny<JObject>(), It.IsAny<string?>(), It.IsAny<bool>(), It.IsAny<string?>()))
            .ReturnsAsync([result]);

        // ACT
        var actionResult = await _controller.AddDataToAas("dGVzdA==", DefaultRequest);

        // ASSERT
        var statusCodeResult = actionResult as ObjectResult;
        statusCodeResult!.StatusCode.Should().Be(StatusCodes.Status500InternalServerError);
    }

    [Test]
    public async Task AddDataToAas_WhenRepositoryOperationFails_Returns400()
    {
        // ARRANGE
        var result = new AasGeneratorResult
        {
            BlueprintId = "urn:smtemplate:Test",
            Success = false,
            Error = new AasGeneratorErrorDto(AasGeneratorErrorCode.RepositoryOperationFailed, "Repository unavailable.", null)
        };

        _aasGeneratorMock
            .Setup(x => x.AddDataToAasAsync(It.IsAny<string>(), It.IsAny<IEnumerable<string>>(), It.IsAny<JObject>(), It.IsAny<string?>(), It.IsAny<bool>(), It.IsAny<string?>()))
            .ReturnsAsync([result]);

        // ACT
        var actionResult = await _controller.AddDataToAas("dGVzdA==", DefaultRequest);

        // ASSERT
        actionResult.Should().BeOfType<BadRequestObjectResult>();
    }

    [Test]
    public async Task AddDataToAas_WhenGenerationSucceeds_Returns200()
    {
        // ARRANGE
        var result = new AasGeneratorResult
        {
            BlueprintId = "urn:smtemplate:Test",
            Success = true,
            GeneratedSubmodelId = "urn:submodel:new"
        };

        _aasGeneratorMock
            .Setup(x => x.AddDataToAasAsync(It.IsAny<string>(), It.IsAny<IEnumerable<string>>(), It.IsAny<JObject>(), It.IsAny<string?>(), It.IsAny<bool>(), It.IsAny<string?>()))
            .ReturnsAsync([result]);

        // ACT
        var actionResult = await _controller.AddDataToAas("dGVzdA==", DefaultRequest);

        // ASSERT
        actionResult.Should().BeOfType<OkObjectResult>();
    }

    private static AasGeneratorClient CreateClient(IAasGenerator aasGenerator) =>
        new(
            Mock.Of<IAasCreatorService>(),
            aasGenerator,
            Mock.Of<IBlueprintProvider>(),
            Mock.Of<IBlueprintCreator>(),
            Mock.Of<ITemplateProvider>(),
            Mock.Of<ITemplateCreator>(),
            Mock.Of<IAasIdGeneratorService>(),
            Mock.Of<IConfigurationService>());
}
