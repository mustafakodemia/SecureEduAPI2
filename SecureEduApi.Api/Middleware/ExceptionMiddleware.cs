using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using SecureEduApi.Common.Constants;

namespace SecureEduApi.Api.Middleware;

/// <summary>
/// Catches unhandled exceptions and converts them into an RFC 7807 Problem Details response.
/// Never leaks stack traces, filesystem paths, SQL, or internal identifiers to the caller.
/// </summary>
public sealed class ExceptionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionMiddleware> _logger;

    public ExceptionMiddleware(RequestDelegate next, ILogger<ExceptionMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        // Ensure a correlation id is available for the error envelope even if a later stage failed.
        context.EnsureCorrelationId();
        try
        {
            await _next(context);
        }
        catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
        {
            // Client disconnected; nothing safe to return.
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unhandled exception processing {Method} {Path}", context.Request.Method, context.Request.Path);
            await WriteProblemAsync(context, ex);
        }
    }

    private static async Task WriteProblemAsync(HttpContext context, Exception exception)
    {
        if (context.Response.HasStarted)
        {
            return;
        }

        var correlationId = context.GetCorrelationId();
        var problem = new ProblemDetails
        {
            Type = "https://tools.ietf.org/html/rfc7231#section-6.6.1",
            Title = "An unexpected error occurred.",
            Status = (int)HttpStatusCode.InternalServerError,
            Detail = "The request could not be processed. Contact support with the correlation id if the problem persists.",
            Instance = context.Request.Path,
            Extensions = { ["correlationId"] = correlationId }
        };

        var json = JsonSerializer.Serialize(problem, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull
        });

        context.Response.Clear();
        context.Response.ContentType = "application/problem+json";
        context.Response.StatusCode = (int)HttpStatusCode.InternalServerError;
        if (!string.IsNullOrWhiteSpace(correlationId))
        {
            context.Response.Headers[SecureEduConstants.CorrelationIdHeader] = correlationId;
        }

        await context.Response.WriteAsync(json);
    }
}

/// <summary>RFC 7807 Problem Details body. Kept internal to avoid leaking in OpenAPI.</summary>
internal sealed class ProblemDetails
{
    public string? Type { get; set; }
    public string? Title { get; set; }
    public int? Status { get; set; }
    public string? Detail { get; set; }
    public string? Instance { get; set; }
    public Dictionary<string, object?> Extensions { get; } = new();
}
