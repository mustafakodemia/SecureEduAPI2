using Microsoft.AspNetCore.Http.HttpResults;
using SecureEduApi.Api.Attributes;
using SecureEduApi.Api.Middleware;
using SecureEduApi.Api.Extensions;
using SecureEduApi.Common.Constants;
using System.Text.Json;

namespace SecureEduApi.Api.Middleware;

/// <summary>
/// Enforces the <see cref="RequireScopeAttribute"/> metadata discovered on the selected
/// endpoint. Returns 401 when no valid API key was presented and 403 when the key lacks a
/// required scope. Bearer (playback) endpoints intentionally carry no API key and are not
/// gated here; they authorize inside the application services.
/// </summary>
public sealed class AuthorizationMiddleware
{
    private readonly RequestDelegate _next;

    public AuthorizationMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var endpoint = context.GetEndpoint();
        var attribute = endpoint?.Metadata.GetMetadata<RequireScopeAttribute>();
        if (attribute is null)
        {
            await _next(context);
            return;
        }

        var apiKey = context.GetApiKey();
        if (apiKey is null)
        {
            if (context.Items.ContainsKey(ApiKeyContext.FailedKey))
            {
                await WriteErrorAsync(context, StatusCodes.Status401Unauthorized, ErrorCodes.PluginApiKeyInvalid,
                    "The API key is missing or invalid.");
            }
            else
            {
                await WriteErrorAsync(context, StatusCodes.Status401Unauthorized, ErrorCodes.PluginApiKeyInvalid,
                    "Authentication is required.");
            }

            return;
        }

        if (attribute.Scopes.Count > 0 && !attribute.Scopes.Any(apiKey.HasScope))
        {
            await WriteErrorAsync(context, StatusCodes.Status403Forbidden, ErrorCodes.AdminScopeRequired,
                "The caller does not have the required scope.");
            return;
        }

        await _next(context);
    }

    private static async Task WriteErrorAsync(HttpContext context, int status, string code, string message)
    {
        var correlationId = context.EnsureCorrelationId();
        var envelope = new
        {
            error = new { code, message, correlationId }
        };
        var json = JsonSerializer.Serialize(envelope, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull
        });
        context.Response.ContentType = "application/json";
        context.Response.StatusCode = status;
        context.Response.Headers[SecureEduConstants.CorrelationIdHeader] = correlationId;
        await context.Response.WriteAsync(json);
    }
}
