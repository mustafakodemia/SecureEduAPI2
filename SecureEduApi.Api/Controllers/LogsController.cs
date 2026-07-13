using Microsoft.AspNetCore.Mvc;
using SecureEduApi.Api.Attributes;
using SecureEduApi.Api.Extensions;
using SecureEduApi.Application.Services;
using SecureEduApi.Common.Constants;
using SecureEduApi.Common.Result;

namespace SecureEduApi.Api.Controllers;

/// <summary>Searchable, sanitized operational logs for authorized admin callers.</summary>
[ApiController]
[Route("api/v1/logs")]
public sealed class LogsController : ControllerBase
{
    private readonly ILogsService _logs;

    public LogsController(ILogsService logs)
    {
        _logs = logs;
    }

    [HttpGet("audit")]
    [RequireScope(Scopes.LogsRead)]
    public async Task<IActionResult> Audit(
        [FromQuery] string? eventType, [FromQuery] Guid? userId, [FromQuery] Guid? deviceId,
        [FromQuery] DateTime? from, [FromQuery] DateTime? to,
        [FromQuery] int page = 1, [FromQuery] int pageSize = 25, CancellationToken cancellationToken = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);
        var result = await _logs.SearchAuditAsync(eventType, userId, deviceId, from, to, page, pageSize, cancellationToken);
        return ApiResponses.From(Result.Success(result), HttpContext);
    }

    [HttpGet("failed-requests")]
    [RequireScope(Scopes.LogsRead)]
    public async Task<IActionResult> FailedRequests(
        [FromQuery] string? failureCode, [FromQuery] int? statusCode,
        [FromQuery] DateTime? from, [FromQuery] DateTime? to,
        [FromQuery] int page = 1, [FromQuery] int pageSize = 25, CancellationToken cancellationToken = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);
        var result = await _logs.SearchFailedRequestsAsync(failureCode, statusCode, from, to, page, pageSize, cancellationToken);
        return ApiResponses.From(Result.Success(result), HttpContext);
    }

    [HttpGet("security-events")]
    [RequireScope(Scopes.SecurityEventsRead)]
    public async Task<IActionResult> SecurityEvents(
        [FromQuery] string? eventType, [FromQuery] string? severity, [FromQuery] string? status,
        [FromQuery] DateTime? from, [FromQuery] DateTime? to,
        [FromQuery] int page = 1, [FromQuery] int pageSize = 25, CancellationToken cancellationToken = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);
        var result = await _logs.SearchSecurityEventsAsync(eventType, severity, status, from, to, page, pageSize, cancellationToken);
        return ApiResponses.From(Result.Success(result), HttpContext);
    }
}
