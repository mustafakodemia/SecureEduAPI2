using Microsoft.Extensions.Logging;
using SecureEduApi.Application.Abstractions;
using SecureEduApi.Application.Abstractions.Persistence;
using SecureEduApi.Application.DTOs;
using SecureEduApi.Common.Constants;
using SecureEduApi.Common.Result;
using SecureEduApi.Domain.Enums;
using SecureEduApi.Domain.Entities;

namespace SecureEduApi.Application.Services;

public interface IPlaybackSessionService
{
    Task<Result<PlaybackSessionResponse>> GetAsync(Guid sessionId, string bearerToken, string correlationId, CancellationToken ct = default);
    Task<Result<HeartbeatResponse>> HeartbeatAsync(Guid sessionId, string bearerToken, HeartbeatRequest request, string correlationId, CancellationToken ct = default);
    Task<Result<EndPlaybackSessionResponse>> EndAsync(Guid sessionId, string bearerToken, string correlationId, CancellationToken ct = default);
}

public sealed class PlaybackSessionService : IPlaybackSessionService
{
    private readonly IJwtValidator _jwtValidator;
    private readonly IPlaybackSessionRepository _sessions;
    private readonly IPlaybackHeartbeatRepository _heartbeats;
    private readonly IAuditService _audit;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IClock _clock;
    private readonly ILogger<PlaybackSessionService> _logger;

    public PlaybackSessionService(
        IJwtValidator jwtValidator,
        IPlaybackSessionRepository sessions,
        IPlaybackHeartbeatRepository heartbeats,
        IAuditService audit,
        IUnitOfWork unitOfWork,
        IClock clock,
        ILogger<PlaybackSessionService> logger)
    {
        _jwtValidator = jwtValidator;
        _sessions = sessions;
        _heartbeats = heartbeats;
        _audit = audit;
        _unitOfWork = unitOfWork;
        _clock = clock;
        _logger = logger;
    }

    public async Task<Result<PlaybackSessionResponse>> GetAsync(Guid sessionId, string bearerToken, string correlationId, CancellationToken ct = default)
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

        return Result.Success(new PlaybackSessionResponse(
            session.Id.ToString("N"),
            session.LessonId.HasValue ? session.LessonId.Value.ToString("N") : string.Empty,
            session.SessionStatus.ToString(),
            session.StartedAt,
            session.LastHeartbeatAt));
    }

    public async Task<Result<HeartbeatResponse>> HeartbeatAsync(Guid sessionId, string bearerToken, HeartbeatRequest request, string correlationId, CancellationToken ct = default)
    {
        var now = _clock.UtcNow;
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

        if (session.SessionStatus == SessionStatus.Expired)
        {
            return Result.Failure(ErrorCodes.SessionExpired, "The playback session has expired.", 410);
        }

        if (session.SessionStatus is SessionStatus.Revoked or SessionStatus.Failed or SessionStatus.Completed)
        {
            return Result.Failure(ErrorCodes.PlaybackDeliveryForbidden, "The playback session is no longer active.", 409);
        }

        session.RecordHeartbeat(now);
        await _heartbeats.AddAsync(new PlaybackHeartbeat(Guid.NewGuid(), session.Id, request.PositionSeconds, request.PlayerState, request.ReportedAt), ct);
        await _unitOfWork.SaveChangesAsync(ct);

        var next = now.AddSeconds(session.HeartbeatIntervalSeconds);
        return Result.Success(new HeartbeatResponse(session.Id.ToString("N"), session.SessionStatus.ToString(), now, next));
    }

    public async Task<Result<EndPlaybackSessionResponse>> EndAsync(Guid sessionId, string bearerToken, string correlationId, CancellationToken ct = default)
    {
        var now = _clock.UtcNow;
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

        if (session.SessionStatus is SessionStatus.Revoked or SessionStatus.Failed)
        {
            return Result.Failure(ErrorCodes.PlaybackDeliveryForbidden, "The playback session cannot be ended.", 409);
        }

        session.TransitionTo(SessionStatus.Completed, now);
        await _unitOfWork.SaveChangesAsync(ct);
        await _audit.RecordAsync("PlaybackSessionEnded", AuditSeverity.Info, "Playback session ended.",
            new AuditContext(playbackSessionId: session.Id, correlationId: correlationId), ct);

        _logger.LogInformation("Ended playback session {SessionId}", session.Id);
        return Result.Success(new EndPlaybackSessionResponse(session.Id.ToString("N"), session.SessionStatus.ToString(), now));
    }
}

