using Mnestix.AasGenerator.Interface;
using MnestixCore.Dtos;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MnestixApi.Controllers;

/// <summary>
/// This controller provides endpoints to create AAS.
/// </summary>
[ApiVersion("1.0", Deprecated = true)]
[ApiVersion("2.0")]
[Route("api/v{version:apiVersion}/[controller]")]
[ApiController]
[Authorize(AuthenticationSchemes = $"{JwtBearerDefaults.AuthenticationScheme},ApiKey")]
public class AasCreatorController : ControllerBase
{
    private readonly IAasGeneratorClient _aasGeneratorClient;
    private readonly ILogger<AasCreatorController> _logger;

    /// <inheritdoc />
    public AasCreatorController(ILogger<AasCreatorController> logger, IAasGeneratorClient aasGeneratorClient)
    {
        _logger = logger;
        _aasGeneratorClient = aasGeneratorClient;
    }

    /// <summary>
    ///     Creates a new AAS for a given <paramref name="assetIdShort" /> with optional submodels.
    ///     If submodel parameters are provided in the request body, submodels will be generated and attached to the AAS.
    ///     If submodel generation fails, the entire operation fails and the AAS is not created.
    ///     Response contains id of the newly generated AAS Base64UrlEncoded and results from submodel generation if applicable.
    /// </summary>
    /// <param name="assetIdShort">The assetIdShort to be used for creating the AAS.</param>
    /// <param name="overwrite">When true, overwrite an existing AAS shell with the generated id instead of returning 409.</param>
    /// <param name="requestBody">Optional request body containing BlueprintsIds, Data, and Language for submodel generation.</param>
    /// <returns>
    ///     <see cref="CreateAasResponse"/>
    /// </returns>
    [HttpPost("{assetIdShort}")]
    [ProducesResponseType(typeof(CreateAasResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(CreateAasResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(CreateAasConflictResponse), StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<ActionResult<CreateAasResponse>> CreateAas(
        [FromRoute] string assetIdShort,
        [FromQuery] bool overwrite = false,
        [FromBody] CreateAasRequest? requestBody = null)
    {
        _logger.LogTrace("Invoked AasCreator/{assetIdShort}/ with overwrite={overwrite} and request: {request}",
            assetIdShort,
            overwrite,
            requestBody != null ? $"BlueprintsIds: {string.Join(", ", requestBody.BlueprintsIds ?? Enumerable.Empty<string>())}" : "no request body");

        try
        {
            var response = await _aasGeneratorClient.CreateAasAsync(
                assetIdShort,
                requestBody,
                overwrite);
            return response.Outcome == AasCreationOutcome.Overwritten
                ? Ok(response)
                : StatusCode(StatusCodes.Status201Created, response);
        }
        catch (AasGeneratorClientException exception)
        {
            return exception.ToActionResult(this);
        }
    }
}