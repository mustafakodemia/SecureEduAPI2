using System.Diagnostics;
using Microsoft.Extensions.Logging;
using SecureEduApi.Common.Constants;

namespace SecureEduApi.Api.Middleware;

/// <summary>
/// Assigns/propagates a correlation id, logs request start/completion with safe metadata,
/// and echoes the correlation id on the response. Sensitive headers are never logged.
/// </summary>
public sealed class LoggingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<LoggingMiddleware> _logger;

    public LoggingMiddleware(RequestDelegate next, ILogger<LoggingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var correlationId = context.EnsureCorrelationId();
        context.Response.Headers[SecureEduConstants.CorrelationIdHeader] = correlationId;

        var stopwatch = Stopwatch.StartNew();
        try
        {
            await _next(context);
        }
        finally
        {
            stopwatch.Stop();
            _logger.LogInformation(
                "Handled {Method} {Path} -> {StatusCode} in {ElapsedMs}ms (correlation {CorrelationId})",
                context.Request.Method,
                context.Request.Path,
                context.Response.StatusCode,
                stopwatch.ElapsedMilliseconds,
                correlationId);
        }
    }
}
