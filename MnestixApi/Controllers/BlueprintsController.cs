using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Identity.Web.Resource;
using Mnestix.AasGenerator.Interface;
using Newtonsoft.Json.Linq;

namespace MnestixApi.Controllers;

/// <summary>
/// CRUD Operations for Blueprints (formerly known as CustomTemplates).
/// </summary>
[ApiVersion("2.0")]
[Route("api/v{version:apiVersion}/[controller]")]
[ApiController]
[Authorize(AuthenticationSchemes = $"{JwtBearerDefaults.AuthenticationScheme},ApiKey")]
[RequiredScope("admin.write")]
public class BlueprintsController : ControllerBase
{
    private readonly ILogger<BlueprintsController> _logger;
    private readonly IAasGeneratorClient _aasGeneratorClient;

    /// <inheritdoc />
    public BlueprintsController(ILogger<BlueprintsController> logger,
        IAasGeneratorClient aasGeneratorClient)
    {
        _logger = logger;
        _aasGeneratorClient = aasGeneratorClient;
    }

    /// <summary>
    /// Returns all blueprints.
    /// This endpoint uses the template transformer to ensure the returned submodels are standard conform. 
    /// </summary>
    /// <returns>Json which contains all blueprints.</returns>
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [Produces("application/json")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<ActionResult> GetAllBlueprints()
    {
        try
        {
            _logger.LogInformation("GetAllBlueprints");
            var customSubmodels = await _aasGeneratorClient.GetAllBlueprintsAsync();
            return Ok(customSubmodels);
        }
        catch (AasGeneratorClientException exception)
        {
            _logger.LogError(exception, "Could not get all blueprints.");
            return exception.ToActionResult(this);
        }
    }

    /// <summary>
    /// Returns the blueprint with the specified shortId.
    /// </summary>
    /// <returns>Json which contains the blueprint</returns>
    [HttpGet("{base64EncodedBlueprintId}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [Produces("application/json")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<ActionResult> GetBlueprintById(
        [RegularExpression("^[A-Za-z0-9_=-]+$", ErrorMessage = "Invalid blueprint id.")]
        string base64EncodedBlueprintId)
    {
        try
        {
            _logger.LogInformation("GetBlueprintById");
            var blueprint = await _aasGeneratorClient.GetBlueprintAsync(base64EncodedBlueprintId);
            return Ok(blueprint);
        }
        catch (AasGeneratorClientException exception)
        {
            _logger.LogError(exception, "Could not get blueprint with shortId {ShortId}", base64EncodedBlueprintId);
            return exception.ToActionResult(this);
        }
    }

    /// <summary>
    /// Creates a new blueprint of the given submodel semantic id. 
    /// </summary>
    /// <param name="blueprint">The blueprint as json string</param>
    /// <returns>The identifier of the new created blueprint.</returns>
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(string))]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult> CreateBlueprint([FromBody] object blueprint)
    {
        try
        {
            var defaultSubmodelString = blueprint.ToString();
            _logger.LogInformation("CreateCustomSubmodel : defaultSubmodel= {DefaultSubmodelString}",
                defaultSubmodelString);
            var submodelIdentifier = await _aasGeneratorClient.CreateBlueprintAsync(
                JObject.Parse(defaultSubmodelString!));
            _logger.LogInformation("... Custom submodel created. Return new submodelIdentifier {SubmodelIdentifier}",
                submodelIdentifier);
            return Ok(submodelIdentifier);
        }
        catch (AasGeneratorClientException exception)
        {
            _logger.LogError(exception, "Could not create custom submodel.");
            return exception.ToActionResult(this);
        }
    }

    /// <summary>
    /// Updates a blueprint. 
    /// </summary>
    /// <param name="blueprint">The blueprint to update as json string</param>
    /// <param name="submodelId">The id of the submodel</param>
    [HttpPost("{submodelId}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult> UpdateBlueprint([FromBody] object blueprint,
        [FromRoute] string submodelId)
    {
        try
        {
            var blueprintAsString = blueprint.ToString();
            _logger.LogInformation("UpdateBlueprint (submodelId: {SubmodelId})", submodelId);
            _logger.LogTrace("blueprint= {CustomSubmodelString}", blueprintAsString);
            await _aasGeneratorClient.UpdateBlueprintAsync(
                submodelId,
                JObject.Parse(blueprintAsString!));
            _logger.LogInformation("... blueprint updated");
            return NoContent();
        }
        catch (AasGeneratorClientException exception)
        {
            _logger.LogError(exception, "Could not update blueprint.");
            return exception.ToActionResult(this);
        }
    }

    /// <summary>
    /// Deletes a blueprint identified by the base64-encoded template ID.
    /// </summary>
    /// <param name="base64EncodedBlueprintId">
    /// A base64-encoded string representing the unique identifier of the blueprint to be deleted.
    /// </param>
    /// <returns>
    /// Returns 204 No Content if the deletion was successful, 
    /// 404 Not Found if the specified template does not exist, 
    /// or 400 Bad Request if the input ID is invalid.
    /// </returns>
    [HttpDelete("{base64EncodedBlueprintId}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [Produces("application/json")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<ActionResult> DeleteBlueprint(string base64EncodedBlueprintId)
    {
        try
        {
            _logger.LogInformation($"DeleteBlueprint {base64EncodedBlueprintId}");
            await _aasGeneratorClient.DeleteBlueprintAsync(base64EncodedBlueprintId);

            return NoContent();
        }
        catch (AasGeneratorClientException exception)
        {
            _logger.LogError(exception, "Could not delete blueprint with Id {ShortId}", base64EncodedBlueprintId);
            return exception.ToActionResult(this);
        }
    }
}