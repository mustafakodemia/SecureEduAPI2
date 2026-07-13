using SecureEduApi.Application.Options;
using SecureEduApi.Common.Constants;

namespace SecureEduApi.Api.Middleware;

/// <summary>
/// Applies defensive HTTP security headers and, when enabled, enforces HTTPS. Real video
/// URLs, secrets, and provider internals are never transmitted, so these headers reinforce
/// the non-exposure contract.
/// </summary>
public sealed class SecurityMiddleware
{
    private readonly RequestDelegate _next;
    private readonly SecurityOptions _security;

    public SecurityMiddleware(RequestDelegate next, Microsoft.Extensions.Options.IOptions<SecurityOptions> security)
    {
        _next = next;
        _security = security.Value;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        if (_security.RequireHttps && !context.Request.IsHttps &&
            !context.Request.Host.Host.Equals("localhost", StringComparison.OrdinalIgnoreCase) &&
            !_security.AllowInsecureTlsForLocalDev)
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            await context.Response.WriteAsync("HTTPS is required.");
            return;
        }

        var headers = context.Response.Headers;
        headers["X-Content-Type-Options"] = "nosniff";
        headers["X-Frame-Options"] = "DENY";
        headers["Referrer-Policy"] = "no-referrer";
        headers["Cross-Origin-Opener-Policy"] = "same-origin";
        headers["Cross-Origin-Resource-Policy"] = "same-origin";
        // 'self' is required so Swagger UI / OpenAPI assets and the API's own
        // JSON endpoints remain usable in a browser; no external origins are allowed.
        headers["Content-Security-Policy"] = "default-src 'self'; frame-ancestors 'none'; object-src 'none'; base-uri 'self'";
        headers["Cache-Control"] = "no-store";
        headers["Permissions-Policy"] = "geolocation=(), microphone=(), camera=()";
        if (!context.Response.Headers.ContainsKey("Strict-Transport-Security"))
        {
            headers["Strict-Transport-Security"] = "max-age=31536000; includeSubDomains";
        }

        await _next(context);
    }
}
