using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Mnestix.AasGenerator.Interface;

namespace MnestixApi.Controllers;

/// <summary>
/// API controller for managing ID generation configuration settings.
/// </summary>
/// <remarks>
/// Initializes a new instance of the <see cref="ConfigurationController"/> class.
/// </remarks>
/// <param name="aasGeneratorClient">The shared generator facade.</param>
[ApiVersion("1.0", Deprecated = true)]
[ApiVersion("2.0")]
[Route("api/v{version:apiVersion}/[controller]")]
[ApiController]
[Authorize(AuthenticationSchemes = $"{JwtBearerDefaults.AuthenticationScheme},ApiKey")]
public class ConfigurationController(IAasGeneratorClient aasGeneratorClient) : ControllerBase
{
    /// <summary>
    /// Retrieves the current ID generation configuration settings.
    /// </summary>
    /// <returns>
    /// Returns <see cref="OkObjectResult"/> with the configuration settings if found,
    /// otherwise returns <see cref="NotFoundResult"/>.
    /// </returns>
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [Produces("application/json")]
    public async Task<ActionResult> GetIdConfiguration()
    {
        try
        {
            return Ok(await aasGeneratorClient.GetIdGenerationSettingsAsync());
        }
        catch (AasGeneratorClientException exception)
        {
            return exception.ToActionResult(this);
        }
    }

    /// <summary>
    /// Applies a partial update to a specific ID generation configuration value.
    /// </summary>
    /// <param name="idShortPath">The path to the setting within the submodel elements.</param>
    /// <param name="value">The new value to apply.</param>
    /// <returns>
    /// Returns <see cref="NoContentResult"/> if the patch was successful,
    /// or <see cref="NotFoundResult"/> if the target setting could not be found or updated.
    /// </returns>
    [HttpPatch]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [Produces("application/json")]
    public async Task<ActionResult> PatchIdConfiguration([FromQuery] string idShortPath, string value)
    {
        try
        {
            await aasGeneratorClient.PatchIdGenerationSettingAsync(idShortPath, value);
            return NoContent();
        }
        catch (AasGeneratorClientException exception)
        {
            return exception.ToActionResult(this);
        }
    }
}