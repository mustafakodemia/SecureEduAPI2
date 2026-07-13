using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using SecureEduApi.Api.Attributes;
using SecureEduApi.Api.Extensions;
using SecureEduApi.Application.Abstractions;
using SecureEduApi.Application.DTOs;
using SecureEduApi.Common.Exceptions;
using SecureEduApi.Common.Constants;
using SecureEduApi.Common.Result;

namespace SecureEduApi.Api.Controllers;

/// <summary>Runtime configuration read (safe values only) and admin-managed updates.</summary>
[ApiController]
[Route("api/v1/configuration")]
public sealed class ConfigurationController : ControllerBase
{
    private readonly IConfigurationService _configuration;
    private readonly IValidator<UpdateConfigurationRequest> _validator;
    private readonly IClock _clock;

    public ConfigurationController(
        IConfigurationService configuration,
        IValidator<UpdateConfigurationRequest> validator,
        IClock clock)
    {
        _configuration = configuration;
        _validator = validator;
        _clock = clock;
    }

    [HttpGet("runtime")]
    [RequireScope(Scopes.ConfigurationRead)]
    public async Task<IActionResult> GetRuntime(CancellationToken cancellationToken)
    {
        var entries = await _configuration.GetRuntimeAsync(cancellationToken);
        var response = new RuntimeConfigurationResponse(entries.Select(e =>
            new RuntimeConfigurationEntryDto(e.Scope, e.ConfigKey, e.ValueType, e.Value, e.IsSensitive)).ToList());
        return ApiResponses.From(Result.Success(response), HttpContext);
    }

    [HttpPut("{scope}/{configKey}")]
    [RequireScope(Scopes.ConfigurationWrite)]
    public async Task<IActionResult> Update(string scope, string configKey, [FromBody] UpdateConfigurationRequest request, CancellationToken cancellationToken)
    {
        var validation = await _validator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            return ApiResponses.From(Result.Failure(ErrorCodes.ValidationFailed, "The request failed validation.", 422), HttpContext);
        }

        var apiKey = HttpContext.GetApiKey();
        var updatedBy = apiKey?.Id;
        try
        {
            await _configuration.UpdateAsync(scope, configKey, request, updatedBy, cancellationToken);
        }
        catch (SecureEduException ex)
        {
            return ApiResponses.From(Result.Failure(ex.ErrorCode, ex.Message, ex.StatusCode), HttpContext);
        }

        var response = new UpdateConfigurationResponse(scope, configKey, request.IsActive ?? true, _clock.UtcNow);
        return ApiResponses.From(Result.Success(response), HttpContext);
    }
}
