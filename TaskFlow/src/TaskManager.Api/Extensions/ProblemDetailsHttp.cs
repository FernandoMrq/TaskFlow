using System.Diagnostics;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;

namespace TaskManager.Api.Extensions;

/// <summary>Shared RFC 7807 Problem Details construction, <c>traceId</c> extensions, and <c>application/problem+json</c> writes.</summary>
public static class ProblemDetailsHttp
{
    /// <summary>Serializer options for manual Problem Details bodies (camelCase, aligned with typical API JSON).</summary>
    public static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    /// <summary>Builds <see cref="ProblemDetails"/> with <see cref="ProblemDetails.Type"/> <c>https://httpstatuses.io/{status}</c>, <see cref="ProblemDetails.Instance"/> from the request path, and <c>traceId</c> in <see cref="ProblemDetails.Extensions"/>.</summary>
    public static ProblemDetails Create(HttpContext httpContext, int statusCode, string title, string? detail = null)
    {
        var problem = new ProblemDetails
        {
            Title = title,
            Status = statusCode,
            Detail = detail,
            Type = $"https://httpstatuses.io/{statusCode}",
            Instance = httpContext.Request.Path.Value
        };
        AddTraceId(problem, httpContext);
        return problem;
    }

    public static void AddTraceId(ProblemDetails problem, HttpContext httpContext)
    {
        var traceId = Activity.Current?.Id ?? httpContext.TraceIdentifier;
        problem.Extensions["traceId"] = traceId;
    }

    /// <summary>Writes the Problem Details body with <see cref="SerializerOptions"/>; sets <see cref="HttpResponse.StatusCode"/> from <paramref name="problem"/>.<see cref="ProblemDetails.Status"/>.</summary>
    public static Task WriteProblemDetailsAsync(this HttpContext httpContext, ProblemDetails problem, CancellationToken cancellationToken = default)
    {
        var response = httpContext.Response;
        response.StatusCode = problem.Status ?? StatusCodes.Status500InternalServerError;
        response.ContentType = "application/problem+json";
        return response.WriteAsync(JsonSerializer.Serialize(problem, SerializerOptions), cancellationToken);
    }
}
