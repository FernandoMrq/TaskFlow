using Microsoft.AspNetCore.Mvc;
using TaskManager.Api.Extensions;

namespace TaskManager.Api.Middleware;

/// <summary>
/// Safety net for unhandled exceptions: returns RFC 7807 Problem Details with <c>traceId</c> and avoids raw stack traces outside development/testing.
/// </summary>
public sealed class ExceptionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly IHostEnvironment _environment;

    public ExceptionMiddleware(RequestDelegate next, IHostEnvironment environment)
    {
        _next = next;
        _environment = environment;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            if (context.Response.HasStarted)
            {
                throw;
            }

            var detail = _environment.IsDevelopment() || _environment.IsEnvironment("Testing")
                ? ex.Message
                : "An unexpected error occurred.";

            var problem = ProblemDetailsHttp.Create(
                context,
                StatusCodes.Status500InternalServerError,
                "Server Error",
                detail);

            context.Response.Clear();
            await context.WriteProblemDetailsAsync(problem, context.RequestAborted).ConfigureAwait(false);
        }
    }
}
