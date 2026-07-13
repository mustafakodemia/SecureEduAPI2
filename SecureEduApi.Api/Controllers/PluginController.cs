using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using SecureEduApi.Api.Attributes;
using SecureEduApi.Api.Extensions;
using SecureEduApi.Application.DTOs;
using SecureEduApi.Application.Services;
using SecureEduApi.Common.Constants;
using SecureEduApi.Common.Result;

namespace SecureEduApi.Api.Controllers;

/// <summary>SecureEdu Connector plugin registration and compatibility endpoints.</summary>
[ApiController]
[Route("api/v1/plugin")]
public sealed class PluginController : ControllerBase
{
    private readonly IPluginService _plugin;
    private readonly IValidator<RegisterPluginSiteRequest> _registerValidator;
    private readonly IValidator<PluginCompatibilityRequest> _compatibilityValidator;

    public PluginController(
        IPluginService plugin,
        IValidator<RegisterPluginSiteRequest> registerValidator,
        IValidator<PluginCompatibilityRequest> compatibilityValidator)
    {
        _plugin = plugin;
        _registerValidator = registerValidator;
        _compatibilityValidator = compatibilityValidator;
    }

    [HttpPost("sites/register")]
    [RequireScope]
    public async Task<IActionResult> Register([FromBody] RegisterPluginSiteRequest request, CancellationToken cancellationToken)
    {
        var validation = await _registerValidator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            return ApiResponses.From(Result.Failure(ErrorCodes.ValidationFailed, "The request failed validation.", 422), HttpContext);
        }

        var result = await _plugin.RegisterSiteAsync(request, HttpContext.GetCorrelationId(), cancellationToken);
        return result.ToActionResult(HttpContext, successStatusCode: 201);
    }

    [HttpPost("compatibility")]
    [RequireScope(Scopes.PluginRead)]
    public async Task<IActionResult> Compatibility([FromBody] PluginCompatibilityRequest request, CancellationToken cancellationToken)
    {
        var validation = await _compatibilityValidator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            return ApiResponses.From(Result.Failure(ErrorCodes.ValidationFailed, "The request failed validation.", 422), HttpContext);
        }

        var result = await _plugin.CheckCompatibilityAsync(request, cancellationToken);
        return ApiResponses.From(result, HttpContext);
    }
}
