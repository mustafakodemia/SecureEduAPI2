using Microsoft.AspNetCore.Mvc;
using SecureEduApi.Api.Attributes;
using SecureEduApi.Api.Extensions;
using SecureEduApi.Application.DTOs;
using SecureEduApi.Application.Services;
using SecureEduApi.Common.Constants;
using SecureEduApi.Common.Result;

namespace SecureEduApi.Api.Controllers;

/// <summary>Operational admin endpoints: device trust, player version policy, and log search.</summary>
[ApiController]
[Route("api/v1/admin")]
public sealed class AdminController : ControllerBase
{
    private readonly IAdminDeviceService _devices;
    private readonly IAdminPlayerVersionService _playerVersions;

    public AdminController(IAdminDeviceService devices, IAdminPlayerVersionService playerVersions)
    {
        _devices = devices;
        _playerVersions = playerVersions;
    }

    [HttpGet("devices")]
    [RequireScope(Scopes.DevicesRead)]
    public async Task<IActionResult> ListDevices([FromQuery] int page = 1, [FromQuery] int pageSize = 25, CancellationToken cancellationToken = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);
        var result = await _devices.ListAsync(page, pageSize, cancellationToken);
        return ApiResponses.From(Result.Success(result), HttpContext);
    }

    [HttpPost("devices/{deviceId}/trust")]
    [RequireScope(Scopes.DevicesWrite)]
    public async Task<IActionResult> UpdateTrust(Guid deviceId, [FromBody] UpdateDeviceTrustRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.TrustStatus))
        {
            return ApiResponses.From(Result.Failure(ErrorCodes.ValidationFailed, "trustStatus is required.", 422), HttpContext);
        }

        var result = await _devices.UpdateTrustAsync(deviceId, request, HttpContext.GetCorrelationId(), cancellationToken);
        return ApiResponses.From(result, HttpContext);
    }

    [HttpPut("player-versions/{versionNumber}")]
    [RequireScope(Scopes.VersionsWrite)]
    public async Task<IActionResult> ManagePlayerVersion(string versionNumber, [FromBody] ManagePlayerVersionRequest request, CancellationToken cancellationToken)
    {
        var result = await _playerVersions.ManageAsync(versionNumber, request, HttpContext.GetCorrelationId(), cancellationToken);
        return ApiResponses.From(result, HttpContext);
    }
}
