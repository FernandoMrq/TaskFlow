using Microsoft.AspNetCore.Mvc;
using TaskManager.Application.Common;

namespace TaskManager.Api.Extensions;

/// <summary>Maps <see cref="Result{T}"/> / <see cref="AppError"/> to MVC results with RFC 7807 Problem Details and <c>traceId</c> extensions.</summary>
public static class ResultExtensions
{
    public static IActionResult ToActionResult(this ControllerBase controller, AppError error)
    {
        var status = MapStatus(error.Type);
        var problem = ProblemDetailsHttp.Create(
            controller.HttpContext,
            status,
            TitleFor(error.Type),
            error.Message);
        return new ObjectResult(problem) { StatusCode = status };
    }

    public static IActionResult ToActionResult<T>(
        this ControllerBase controller,
        Result<T> result,
        Func<T, IActionResult> onSuccess)
    {
        if (result.IsSuccess)
        {
            return onSuccess(result.Value!);
        }

        return controller.ToActionResult(result.Error!);
    }

    public static IActionResult ToActionResult(
        this ControllerBase controller,
        Result result,
        Func<IActionResult> onSuccess)
    {
        if (result.IsSuccess)
        {
            return onSuccess();
        }

        return controller.ToActionResult(result.Error!);
    }

    /// <summary>201 Created with <c>Location</c> from a named route (e.g. <c>GetTask</c>).</summary>
    public static IActionResult ToCreatedResult<T>(
        this ControllerBase controller,
        Result<T> result,
        string routeName,
        Func<T, object?> routeValuesFactory)
    {
        if (result.IsSuccess)
        {
            var v = result.Value!;
            return controller.CreatedAtRoute(routeName, routeValuesFactory(v), v);
        }

        return controller.ToActionResult(result.Error!);
    }

    /// <summary>201 Created without a <c>Location</c> header (e.g. register).</summary>
    public static IActionResult ToCreatedResult<T>(this ControllerBase controller, Result<T> result)
    {
        if (result.IsSuccess)
        {
            return new CreatedResult((string?)null, result.Value);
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
        ErrorType.DomainRule => "Domain Rule Violation",
        _ => "Server Error"
    };
}
