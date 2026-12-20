using Babelsubs.Application.Common;
using Microsoft.AspNetCore.Mvc;

namespace Babelsubs.Api.Extensions;

public static class ErrorExtensions
{
    public static ObjectResult ToProblemDetails(
        this Error error,
        ControllerBase controller)
    {
        var (status, title) = error.Type switch
        {
            ErrorType.Validation => (400, "Bad request"),
            ErrorType.Forbidden => (403, "Forbidden"),
            ErrorType.NotFound => (404, "Not found"),
            ErrorType.Conflict => (409, "Conflict"),
            _ => (500, "Internal server error")
        };

        return controller.Problem(
            statusCode: status,
            title: title,
            detail: status == 500
                ? "An unexpected error occurred."
                : error.Message,
            extensions: new Dictionary<string, object?>
            {
                ["code"] = status == 500
                    ? "InternalServerError"
                    : error.Code
            }
        );
    }
}
