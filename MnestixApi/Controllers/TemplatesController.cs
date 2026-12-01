using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Mnestix.AasGenerator.Interface;
using Newtonsoft.Json.Linq;

namespace MnestixApi.Controllers;

/// <summary>
/// Templates Controller, handling CRUD operations for templates (formerly known as DefaultTemplates).
/// </summary>
[ApiVersion("2.0")]
[Route("api/v{version:apiVersion}/[controller]")]
[ApiController]
[Authorize(AuthenticationSchemes = $"{JwtBearerDefaults.AuthenticationScheme},ApiKey")]
public class TemplatesController : ControllerBase
{
    private readonly ILogger<TemplatesController> _logger;
    private readonly IAasGeneratorClient _aasGeneratorClient;

    /// <inheritdoc />
    public TemplatesController(
        ILogger<TemplatesController> logger,
        IAasGeneratorClient aasGeneratorClient)
    {
        _logger = logger;
        _aasGeneratorClient = aasGeneratorClient;
    }

    /// <summary>
    /// Creates a new template in the templates AAS when the local endpoint is enabled.
    /// </summary>
    /// <remarks>
    /// If a remote Submodel Templates API URL is configured, the endpoint returns
    /// <see cref="StatusCodes.Status403Forbidden"/> instructing clients to use the remote templates API instead.
    /// Otherwise, it logs the payload's <c>id</c> and forwards the body to
    /// the request through <see cref="IAasGeneratorClient.CreateTemplateAsync"/>.
    /// </remarks>
    /// <returns>A <see cref="NoContentResult"/> when the template is added successfully, or the corresponding error response.</returns>
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status204NoContent, Type = typeof(string))]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult> CreateTemplate([FromBody] object template)
    {
        try
        {
            var templateAsString = template.ToString();
            _logger.LogInformation("CreateTemplate : submodelId = {SubmodelId}",
                JToken.FromObject(template)["id"]);
            _logger.LogTrace("template = {DefaultSubmodelString}", templateAsString);

            await _aasGeneratorClient.CreateTemplateAsync(JObject.Parse(templateAsString!));
            return NoContent();
        }
        catch (AasGeneratorClientException exception)
        {
            _logger.LogError(exception, "Could not add template.");
            return exception.ToActionResult(this);
        }
    }

    /// <summary>
    /// Returns all submodel templates from the templates AAS.
    /// 
    /// This endpoint uses the template transformer to ensure the returned submodels are standard conform. 
    /// </summary>
    /// <returns>Json which contains all template submodels.</returns>
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [Produces("application/json")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<ActionResult> GetAllTemplates()
    {
        try
        {
            _logger.LogInformation($"GetAllTemplates...");
            var allDefaultTemplateSubmodels = await _aasGeneratorClient.GetAllTemplatesAsync();

            _logger.LogTrace("... GetAllTemplates return: {AllDefaultTemplateSubmodels}",
                allDefaultTemplateSubmodels);

            return Ok(allDefaultTemplateSubmodels);
        }
        catch (AasGeneratorClientException exception)
        {
            _logger.LogError(exception, "Could not get all templates.");
            return exception.ToActionResult(this);
        }
    }
}