using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using SecureEduApi.Api.Extensions;
using SecureEduApi.Application.Abstractions;
using SecureEduApi.Application.DTOs;
using SecureEduApi.Application.Services;
using SecureEduApi.Common.Constants;
using SecureEduApi.Common.Result;

namespace SecureEduApi.Api.Controllers;

/// <summary>
/// Desktop Player playback flow. The bearer token is validated inside the application
/// services; this controller only extracts it and translates results to HTTP.
/// </summary>
[ApiController]
[Route("api/v1/playback")]
public sealed class PlaybackController : ControllerBase
{
    private readonly IPlaybackInitializationService _initialization;
    private readonly IPlaybackSessionService _sessions;
    private readonly IPlaybackDeliveryService _delivery;
    private readonly IValidator<InitializePlaybackRequest> _initValidator;
    private readonly IValidator<HeartbeatRequest> _heartbeatValidator;
    private readonly ICryptographyService _crypto;

    public PlaybackController(
        IPlaybackInitializationService initialization,
        IPlaybackSessionService sessions,
        IPlaybackDeliveryService delivery,
        IValidator<InitializePlaybackRequest> initValidator,
        IValidator<HeartbeatRequest> heartbeatValidator,
        ICryptographyService crypto)
    {
        _initialization = initialization;
        _sessions = sessions;
        _delivery = delivery;
        _initValidator = initValidator;
        _heartbeatValidator = heartbeatValidator;
        _crypto = crypto;
    }

    [HttpPost("initialize")]
    public async Task<IActionResult> Initialize([FromBody] InitializePlaybackRequest request, CancellationToken cancellationToken)
    {
        var bearer = HttpContext.GetBearerToken();
        if (bearer is null)
        {
            return ApiResponses.From(Result.Failure(ErrorCodes.PlaybackTokenInvalid, "A bearer token is required.", 401), HttpContext);
        }

        var validation = await _initValidator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            return ApiResponses.From(Result.Failure(ErrorCodes.ValidationFailed, "The request failed validation.", 422), HttpContext);
        }

        var correlationId = HttpContext.GetCorrelationId();
        var clientIpHash = _crypto.Sha256Hash(HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown");
        var userAgentHash = _crypto.Sha256Hash(HttpContext.Request.Headers.UserAgent.ToString());

        var result = await _initialization.InitializeAsync(bearer, request, correlationId, clientIpHash, userAgentHash, cancellationToken);
        return ApiResponses.From(result, HttpContext);
    }

    [HttpGet("sessions/{playbackSessionId}")]
    public async Task<IActionResult> GetSession(Guid playbackSessionId, CancellationToken cancellationToken)
    {
        var bearer = RequireBearer();
        if (bearer is null) return BearerMissing();
        var result = await _sessions.GetAsync(playbackSessionId, bearer, HttpContext.GetCorrelationId(), cancellationToken);
        return ApiResponses.From(result, HttpContext);
    }

    [HttpPost("sessions/{playbackSessionId}/heartbeat")]
    public async Task<IActionResult> Heartbeat(Guid playbackSessionId, [FromBody] HeartbeatRequest request, CancellationToken cancellationToken)
    {
        var bearer = RequireBearer();
        if (bearer is null) return BearerMissing();

        var validation = await _heartbeatValidator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            return ApiResponses.From(Result.Failure(ErrorCodes.ValidationFailed, "The request failed validation.", 422), HttpContext);
        }

        var result = await _sessions.HeartbeatAsync(playbackSessionId, bearer, request, HttpContext.GetCorrelationId(), cancellationToken);
        return ApiResponses.From(result, HttpContext);
    }

    [HttpPost("sessions/{playbackSessionId}/end")]
    public async Task<IActionResult> EndSession(Guid playbackSessionId, CancellationToken cancellationToken)
    {
        var bearer = RequireBearer();
        if (bearer is null) return BearerMissing();
        var result = await _sessions.EndAsync(playbackSessionId, bearer, HttpContext.GetCorrelationId(), cancellationToken);
        return ApiResponses.From(result, HttpContext);
    }

    [HttpGet("sessions/{playbackSessionId}/manifest")]
    public async Task<IActionResult> Manifest(Guid playbackSessionId, CancellationToken cancellationToken)
    {
        var bearer = RequireBearer();
        if (bearer is null) return BearerMissing();
        var result = await _delivery.GetManifestAsync(playbackSessionId, bearer, HttpContext.GetCorrelationId(), cancellationToken);
        return ApiResponses.From(result, HttpContext);
    }

    [HttpPost("sessions/{playbackSessionId}/license")]
    public async Task<IActionResult> License(Guid playbackSessionId, [FromBody] LicenseRequest request, CancellationToken cancellationToken)
    {
        var bearer = RequireBearer();
        if (bearer is null) return BearerMissing();
        var result = await _delivery.GetLicenseAsync(playbackSessionId, bearer, request, HttpContext.GetCorrelationId(), cancellationToken);
        return ApiResponses.From(result, HttpContext);
    }

    private string? RequireBearer() => HttpContext.GetBearerToken();

    private IActionResult BearerMissing() =>
        ApiResponses.From(Result.Failure(ErrorCodes.PlaybackTokenInvalid, "A bearer token is required.", 401), HttpContext);
}
