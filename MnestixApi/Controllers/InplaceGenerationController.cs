using Mnestix.AasGenerator.Interface;
using MnestixCore.Dtos.InplaceGeneration;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MnestixApi.Controllers;

/// <summary>
/// This controller provides an endpoint to generate a submodel from a blueprint without persisting it.
/// </summary>
[ApiVersion("2.0")]
[Route("api/v{version:apiVersion}/[controller]")]
[ApiController]
[Authorize(AuthenticationSchemes = $"{JwtBearerDefaults.AuthenticationScheme},ApiKey")]
public class InplaceGenerationController : ControllerBase
{
    private readonly IAasGeneratorClient _aasGeneratorClient;
    private readonly ILogger<InplaceGenerationController> _logger;

    /// <inheritdoc />
    public InplaceGenerationController(IAasGeneratorClient aasGeneratorClient, ILogger<InplaceGenerationController> logger)
    {
        _aasGeneratorClient = aasGeneratorClient;
        _logger = logger;
    }

    /// <summary>
    /// Takes the blueprint with given blueprintId and maps the data from the given data json into it, the same way
    /// AasCreation/DataIngest do. Unlike those endpoints, nothing is written to the repository - the generated
    /// submodel is returned as an AAS environment (with empty assetAdministrationShells and conceptDescriptions)
    /// and the caller is responsible for persisting it.
    /// </summary>
    /// <param name="requestBody">The language (e.g.: 'de' or 'en'), the blueprint id and a json with the data for the new submodel.</param>
    /// <returns>an AAS environment whose submodels field contains the generated submodel</returns>
    [ProducesResponseType(typeof(InplaceGenerationResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [HttpPost]
    public async Task<ActionResult> Generate([FromBody] InplaceGenerationRequest requestBody)
    {
        var sanitizedBlueprintId = requestBody.BlueprintId?
            .Replace("\r", string.Empty)
            .Replace("\n", string.Empty);
        _logger.LogInformation("invoked InplaceGeneration with blueprintId: {BlueprintId}", sanitizedBlueprintId);

        try
        {
            return Ok(await _aasGeneratorClient.GenerateSubmodelAsync(requestBody));
        }
        catch (AasGeneratorClientException exception)
        {
            return exception.ToActionResult(this);
        }
    }
}
