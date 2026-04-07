using Microsoft.AspNetCore.Mvc;
using TaskManager.Application.Common;

namespace TaskManager.Api.Infrastructure;

public static class AppErrorExtensions
{
    /// <summary>
    /// Maps <see cref="AppError"/> to an RFC 7807 <c>ProblemDetails</c> response: HTTP status and title follow
    /// <see cref="ErrorType"/>; <c>detail</c> is <see cref="AppError.Message"/>; <c>type</c> is an absolute URI
    /// (<c>https://httpstatuses.io/{status}</c>) for stable problem identification.
    /// </summary>
    /// <param name="controller">Controller used to build the response via <see cref="ControllerBase.Problem(string?, string?, int?, string?, string?)"/>.</param>
    /// <param name="error">Domain or application error to expose to the client.</param>
    /// <returns>An <see cref="IActionResult"/> containing serialized problem details and the mapped status code.</returns>
    public static IActionResult ToActionResult(this ControllerBase controller, AppError error)
    {
        var status = MapStatus(error.Type);
        return controller.Problem(
            detail: error.Message,
            statusCode: status,
            title: TitleFor(error.Type),
            type: $"https://httpstatuses.io/{status}");
    }

    public static IActionResult ToActionResult<T>(this ControllerBase controller, Result<T> result, Func<T, IActionResult> onSuccess)
    {
        if (result.IsSuccess)
        {
            return onSuccess(result.Value!);
        }

        return controller.ToActionResult(result.Error!);
    }

    public static IActionResult ToActionResult(this ControllerBase controller, Result result, Func<IActionResult> onSuccess)
    {
        if (result.IsSuccess)
        {
            return onSuccess();
        }

        return controller.ToActionResult(result.Error!);
    }

    private static int MapStatus(ErrorType type) => type switch
    {
        ErrorType.NotFound => StatusCodes.Status404NotFound,
        ErrorType.Conflict => StatusCodes.Status409Conflict,
        ErrorType.Unauthorized => StatusCodes.Status401Unauthorized,
        ErrorType.Validation => StatusCodes.Status400BadRequest,
        ErrorType.DomainRule => StatusCodes.Status422UnprocessableEntity,
        _ => StatusCodes.Status500InternalServerError
    };

    private static string TitleFor(ErrorType type) => type switch
    {
        ErrorType.NotFound => "Not Found",
        ErrorType.Conflict => "Conflict",
        ErrorType.Unauthorized => "Unauthorized",
        ErrorType.Validation => "Validation Error",
        ErrorType.DomainRule => "Unprocessable Entity",
        _ => "Server Error"
    };
}
