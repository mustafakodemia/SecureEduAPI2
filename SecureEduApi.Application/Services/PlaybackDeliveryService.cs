using SecureEduApi.Application.Abstractions;
using SecureEduApi.Application.Abstractions.Persistence;
using SecureEduApi.Application.DTOs;
using SecureEduApi.Application.Options;
using SecureEduApi.Common.Constants;
using SecureEduApi.Common.Result;
using SecureEduApi.Domain.Enums;

namespace SecureEduApi.Application.Services;

public interface IPlaybackDeliveryService
{
    Task<Result<ManifestResponse>> GetManifestAsync(Guid sessionId, string bearerToken, string correlationId, CancellationToken ct = default);
    Task<Result<LicenseResponse>> GetLicenseAsync(Guid sessionId, string bearerToken, LicenseRequest request, string correlationId, CancellationToken ct = default);
}

public sealed class PlaybackDeliveryService : IPlaybackDeliveryService
{
    private readonly IJwtValidator _jwtValidator;
    private readonly IPlaybackSessionRepository _sessions;
    private readonly IVideoSourceResolver _videoSourceResolver;
    private readonly IAuditService _audit;
    private readonly VideoSourcesOptions _videoSourcesOptions;
    private readonly IClock _clock;

    public PlaybackDeliveryService(
        IJwtValidator jwtValidator,
        IPlaybackSessionRepository sessions,
        IVideoSourceResolver videoSourceResolver,
        IAuditService audit,
        Microsoft.Extensions.Options.IOptions<VideoSourcesOptions> videoSourcesOptions,
        IClock clock)
    {
        _jwtValidator = jwtValidator;
        _sessions = sessions;
        _videoSourceResolver = videoSourceResolver;
        _audit = audit;
        _videoSourcesOptions = videoSourcesOptions.Value;
        _clock = clock;
    }

    public async Task<Result<ManifestResponse>> GetManifestAsync(Guid sessionId, string bearerToken, string correlationId, CancellationToken ct = default)
    {
        var auth = await _jwtValidator.ValidateSessionTokenAsync(bearerToken, sessionId, ct);
        if (!auth.IsValid)
        {
            return Result.Failure(auth.ErrorCode ?? ErrorCodes.SessionAccessForbidden, "Session access denied.", 403);
        }

        var session = await _sessions.GetByIdAsync(sessionId, ct);
        if (session is null)
        {
            return Result.Failure(ErrorCodes.SessionNotFound, "The playback session was not found.", 404);
        }

        if (!session.IsActiveAndUnexpired(_clock.UtcNow))
        {
            return Result.Failure(ErrorCodes.SessionExpired, "The playback session is no longer active.", 410);
        }

        // Segment references must point back to API session endpoints; never real video URLs.
        return Result.Success(new ManifestResponse(
            session.Id.ToString("N"),
            _videoSourcesOptions.DefaultContentType,
            "application/vnd.apple.mpegurl",
            $"/api/v1/playback/sessions/{session.Id:N}/manifest",
            "api_authorized"));
    }

    public async Task<Result<LicenseResponse>> GetLicenseAsync(Guid sessionId, string bearerToken, LicenseRequest request, string correlationId, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(request.Challenge) || request.Challenge.Length > 8192)
        {
            return Result.Failure(ErrorCodes.LicenseChallengeInvalid, "The license challenge is invalid.", 422);
        }

        var auth = await _jwtValidator.ValidateSessionTokenAsync(bearerToken, sessionId, ct);
        if (!auth.IsValid)
        {
            return Result.Failure(auth.ErrorCode ?? ErrorCodes.SessionAccessForbidden, "Session access denied.", 403);
        }

        var session = await _sessions.GetByIdAsync(sessionId, ct);
        if (session is null)
        {
            return Result.Failure(ErrorCodes.SessionNotFound, "The playback session was not found.", 404);
        }

        if (!session.IsActiveAndUnexpired(_clock.UtcNow))
        {
            return Result.Failure(ErrorCodes.SessionExpired, "The playback session is no longer active.", 410);
        }

        // Provider-neutral license negotiation. Real provider secrets are never exposed.
        var expiry = _clock.UtcNow.AddMinutes(60);
        await _audit.RecordAsync("LicenseNegotiated", AuditSeverity.Info, "License negotiated for session.",
            new AuditContext(playbackSessionId: session.Id, correlationId: correlationId), ct);

        return Result.Success(new LicenseResponse(
            session.Id.ToString("N"),
            "provider-neutral",
            "{\"status\":\"ok\"}",
            expiry));
    }
}
