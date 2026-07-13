using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using SecureEduApi.Api.Attributes;
using SecureEduApi.Api.Extensions;
using SecureEduApi.Application.Abstractions;
using SecureEduApi.Application.DTOs;
using SecureEduApi.Application.Services;
using SecureEduApi.Common.Constants;
using SecureEduApi.Domain.Entities;

namespace SecureEduApi.Api.Controllers;

/// <summary>
/// Authentication endpoints for the SecureEdu Connector plugin: short-lived playback token
/// issuance. Refresh and revoke are optional runtime workflows and return a safe status.
/// </summary>
[ApiController]
[Route("api/v1/auth")]
public sealed class AuthController : ControllerBase
{
    private readonly IPlaybackTokenIssuanceService _issuance;
    private readonly IValidator<IssuePlaybackTokenRequest> _validator;
    private readonly ICryptographyService _crypto;

    public AuthController(
        IPlaybackTokenIssuanceService issuance,
        IValidator<IssuePlaybackTokenRequest> validator,
        ICryptographyService crypto)
    {
        _issuance = issuance;
        _validator = validator;
        _crypto = crypto;
    }

    /// <summary>Issues a short-lived playback JWT after WordPress/Tutor LMS/WooCommerce checks.</summary>
    [HttpPost("playback-token")]
    [RequireScope(Scopes.PlaybackIssue)]
    public async Task<IActionResult> IssuePlaybackToken([FromBody] IssuePlaybackTokenRequest request, CancellationToken cancellationToken)
    {
        var validation = await _validator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            return ApiResponses.From(
                SecureEduApi.Common.Result.Result.Failure(ErrorCodes.ValidationFailed, "The request failed validation.", 422),
                HttpContext);
        }

        var apiKey = HttpContext.GetApiKey();
        if (apiKey is null)
        {
            return ApiResponses.From(
                SecureEduApi.Common.Result.Result.Failure(ErrorCodes.PluginApiKeyInvalid, "A valid API key is required.", 401),
                HttpContext);
        }

        var correlationId = HttpContext.GetCorrelationId();
        var clientIpHash = _crypto.Sha256Hash(HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown");
        var userAgentHash = _crypto.Sha256Hash(HttpContext.Request.Headers.UserAgent.ToString());
        var pluginVersion = HttpContext.Request.Headers[SecureEduConstants.ClientVersionHeader].ToString();

        var result = await _issuance.IssueAsync(apiKey, request, correlationId, clientIpHash, userAgentHash, pluginVersion, cancellationToken);
        return ApiResponses.From(result, HttpContext);
    }

    /// <summary>Optional runtime token refresh. Not required for the v1 playback launch contract.</summary>
    [HttpPost("refresh")]
    public IActionResult Refresh([FromBody] RefreshAccessTokenRequest request)
    {
        var correlationId = HttpContext.GetCorrelationId();
        var envelope = new
        {
            error = new
            {
                code = "REFRESH_NOT_ENABLED",
                message = "Token refresh is not enabled for this deployment.",
                correlationId
            }
        };
        return new Microsoft.AspNetCore.Mvc.JsonResult(envelope) { StatusCode = 501 };
    }

    /// <summary>Revokes a token record by safe identifier. Requires the token:revoke scope.</summary>
    [HttpPost("revoke")]
    [RequireScope(Scopes.TokenRevoke)]
    public IActionResult Revoke([FromBody] RevokeTokenRequest request)
    {
        var correlationId = HttpContext.GetCorrelationId();
        var envelope = new
        {
            error = new
            {
                code = "REVOKE_NOT_ENABLED",
                message = "Token revocation is not enabled for this deployment.",
                correlationId
            }
        };
        return new Microsoft.AspNetCore.Mvc.JsonResult(envelope) { StatusCode = 501 };
    }
}
