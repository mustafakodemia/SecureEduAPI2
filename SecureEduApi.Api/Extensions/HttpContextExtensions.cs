using SecureEduApi.Api.Middleware;
using SecureEduApi.Domain.Entities;

namespace SecureEduApi.Api.Extensions;

/// <summary>Convenience accessors for API-key authentication state on the HttpContext.</summary>
public static class HttpContextExtensions
{
    public static ApiKey? GetApiKey(this HttpContext context)
        => context.Items.TryGetValue(ApiKeyContext.ItemsKey, out var value) ? value as ApiKey : null;

    public static string GetCorrelationId(this HttpContext context) => context.EnsureCorrelationId();

    /// <summary>Extracts the raw bearer token (without the "Bearer " prefix) from the Authorization header.</summary>
    public static string? GetBearerToken(this HttpContext context)
    {
        var header = context.Request.Headers.Authorization.ToString();
        if (string.IsNullOrWhiteSpace(header) || !header.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        return header["Bearer ".Length..].Trim();
    }
}
