using SecureEduApi.Application.Abstractions;
using SecureEduApi.Common.Constants;
using SecureEduApi.Domain.Entities;
using System.Security.Claims;

namespace SecureEduApi.Api.Middleware;

/// <summary>
/// Authenticates SecureEdu Connector / admin callers using the documented API key headers.
/// The raw secret is never stored or echoed. On success the resolved <see cref="ApiKey"/>
/// and a principal carrying its scopes are attached to the context for authorization.
/// </summary>
public sealed class ApiKeyAuthenticationMiddleware
{
    private readonly RequestDelegate _next;

    public ApiKeyAuthenticationMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var keyId = context.Request.Headers[SecureEduConstants.ApiKeyIdHeader].ToString();
        var secret = context.Request.Headers[SecureEduConstants.ApiKeySecretHeader].ToString();

        if (!string.IsNullOrWhiteSpace(keyId) && !string.IsNullOrWhiteSpace(secret))
        {
            var authenticator = context.RequestServices.GetRequiredService<IApiKeyAuthenticator>();
            var apiKey = await authenticator.AuthenticateAsync(keyId, secret, context.RequestAborted);

            if (apiKey is not null)
            {
                context.Items[ApiKeyContext.ItemsKey] = apiKey;
                var identity = new ClaimsIdentity(
                    new[]
                    {
                        new Claim(ClaimTypes.NameIdentifier, apiKey.Id.ToString("N")),
                        new Claim("scope", apiKey.Scopes),
                        new Claim(SecureEduConstants.ClientHeader, "wordpress-plugin")
                    },
                    "SecureEduApiKey");
                context.User = new ClaimsPrincipal(identity);
            }
            else
            {
                // Distinguished failure marker so authorization can return 401 rather than 403.
                context.Items[ApiKeyContext.FailedKey] = true;
            }
        }

        await _next(context);
    }
}

/// <summary>Holds API-key authentication artifacts on the HttpContext for downstream use.</summary>
internal static class ApiKeyContext
{
    public const string ItemsKey = "SecureEdu.ApiKey";
    public const string FailedKey = "SecureEdu.ApiKeyFailed";
}
