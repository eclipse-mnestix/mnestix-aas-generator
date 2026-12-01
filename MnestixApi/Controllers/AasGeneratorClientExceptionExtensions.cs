using Microsoft.AspNetCore.Mvc;
using Mnestix.AasGenerator.Interface;

namespace MnestixApi.Controllers;

internal static class AasGeneratorClientExceptionExtensions
{
    public static ActionResult ToActionResult(
        this AasGeneratorClientException exception,
        ControllerBase controller)
    {
        var statusCode = exception.TransportStatusCode ?? exception.ErrorCode switch
        {
            AasGeneratorClientErrorCode.InvalidInput => StatusCodes.Status400BadRequest,
            AasGeneratorClientErrorCode.Unauthorized => StatusCodes.Status401Unauthorized,
            AasGeneratorClientErrorCode.Forbidden => StatusCodes.Status403Forbidden,
            AasGeneratorClientErrorCode.NotFound => StatusCodes.Status404NotFound,
            AasGeneratorClientErrorCode.Conflict => StatusCodes.Status409Conflict,
            AasGeneratorClientErrorCode.ValidationFailed => StatusCodes.Status422UnprocessableEntity,
            AasGeneratorClientErrorCode.DependencyFailure => StatusCodes.Status502BadGateway,
            AasGeneratorClientErrorCode.InternalFailure => StatusCodes.Status500InternalServerError,
            _ => StatusCodes.Status500InternalServerError
        };

        if (exception.ErrorCode == AasGeneratorClientErrorCode.Forbidden
            && exception.Details == null
            && !exception.TransportStatusCode.HasValue)
        {
            return controller.Problem(
                title: "Endpoint disabled",
                detail: exception.Message,
                statusCode: statusCode);
        }

        object body = exception.Details ?? (object)exception.Message;
        return statusCode switch
        {
            StatusCodes.Status400BadRequest => controller.BadRequest(body),
            StatusCodes.Status401Unauthorized => controller.Unauthorized(body),
            StatusCodes.Status404NotFound => controller.NotFound(body),
            StatusCodes.Status409Conflict => controller.Conflict(body),
            StatusCodes.Status422UnprocessableEntity => controller.UnprocessableEntity(body),
            _ => controller.StatusCode(statusCode, body)
        };
    }
}
