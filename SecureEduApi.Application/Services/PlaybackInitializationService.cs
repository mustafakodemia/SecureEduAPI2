using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SecureEduApi.Application.Abstractions;
using SecureEduApi.Application.Abstractions.Persistence;
using SecureEduApi.Application.DTOs;
using SecureEduApi.Application.Options;
using SecureEduApi.Common.Constants;
using SecureEduApi.Common.Result;
using SecureEduApi.Domain.Entities;
using SecureEduApi.Domain.Enums;

namespace SecureEduApi.Application.Services;

public interface IPlaybackInitializationService
{
    Task<Result<InitializePlaybackResponse>> InitializeAsync(
        string bearerToken,
        InitializePlaybackRequest request,
        string correlationId,
        string? clientIpHash,
        string? userAgentHash,
        CancellationToken cancellationToken = default);
}

public sealed class PlaybackInitializationService : IPlaybackInitializationService
{
    private readonly IJwtValidator _jwtValidator;
    private readonly IPlaybackTokenRepository _tokens;
    private readonly IDeviceRepository _devices;
    private readonly ILessonMappingRepository _mappings;
    private readonly IVideoSourceResolver _videoSourceResolver;
    private readonly IVersionCompatibilityService _versions;
    private readonly IPlaybackSessionRepository _sessions;
    private readonly ICryptographyService _crypto;
    private readonly IJwtIssuer _jwtIssuer;
    private readonly IAuditService _audit;
    private readonly ISecurityEventService _security;
    private readonly IFailedRequestService _failed;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IClock _clock;
    private readonly PlaybackOptions _playbackOptions;
    private readonly ILogger<PlaybackInitializationService> _logger;

    public PlaybackInitializationService(
        IJwtValidator jwtValidator,
        IPlaybackTokenRepository tokens,
        IDeviceRepository devices,
        ILessonMappingRepository mappings,
        IVideoSourceResolver videoSourceResolver,
        IPlaybackSessionRepository sessions,
        ICryptographyService crypto,
        IJwtIssuer jwtIssuer,
        IVersionCompatibilityService versions,
        IAuditService audit,
        ISecurityEventService security,
        IFailedRequestService failed,
        IUnitOfWork unitOfWork,
        IClock clock,
        IOptions<PlaybackOptions> playbackOptions,
        ILogger<PlaybackInitializationService> logger)
    {
        _jwtValidator = jwtValidator;
        _tokens = tokens;
        _devices = devices;
        _mappings = mappings;
        _videoSourceResolver = videoSourceResolver;
        _versions = versions;
        _sessions = sessions;
        _crypto = crypto;
        _jwtIssuer = jwtIssuer;
        _audit = audit;
        _security = security;
        _failed = failed;
        _unitOfWork = unitOfWork;
        _clock = clock;
        _playbackOptions = playbackOptions.Value;
        _logger = logger;
    }

    public async Task<Result<InitializePlaybackResponse>> InitializeAsync(
        string bearerToken,
        InitializePlaybackRequest request,
        string correlationId,
        string? clientIpHash,
        string? userAgentHash,
        CancellationToken cancellationToken = default)
    {
        var now = _clock.UtcNow;
        var validation = await _jwtValidator.ValidateLaunchTokenAsync(bearerToken, cancellationToken);
        if (!validation.IsValid || validation.Claims is null)
        {
            await _failed.RecordAsync(
                "/api/v1/playback/initialize", "POST", 401,
                validation.ErrorCode ?? ErrorCodes.PlaybackTokenInvalid,
                validation.ErrorMessage,
                new FailedRequestContext(clientIpHash: clientIpHash, userAgentHash: userAgentHash, correlationId: correlationId),
                cancellationToken);
            return Result.Failure(validation.ErrorCode ?? ErrorCodes.PlaybackTokenInvalid, "The playback token is invalid.", 401);
        }

        var claims = validation.Claims;
        var jtiHash = _crypto.Sha256Hash(validation.Jti);

        var deviceHash = _crypto.Sha256Hash(request.Device.ExternalDeviceId);
        var platform = ParsePlatform(request.Device.Platform);
        var device = await _devices.GetOrCreateAsync(deviceHash, request.Device.FingerprintHash, request.Device.Platform, request.Device.PlayerVersion, cancellationToken);
        device.MarkSeen(request.Device.PlayerVersion);
        await _devices.UpdateAsync(device, cancellationToken);

        if (device.TrustStatus is DeviceTrustStatus.Blocked or DeviceTrustStatus.Revoked)
        {
            await _security.RecordAsync(
                SecurityEventType.DeviceBlocked, SecuritySeverity.High,
                "Blocked or revoked device attempted playback initialization.",
                new SecurityEventContext(deviceId: device.Id, correlationId: correlationId),
                cancellationToken);
            return Result.Failure(ErrorCodes.DeviceBlocked, "The device is not allowed to play.", 403);
        }

        var playerCheck = await CheckPlayerVersionAsync(request.Device.PlayerVersion, platform, correlationId, cancellationToken);
        if (playerCheck is not null)
        {
            return playerCheck;
        }

        var mapping = await _mappings.GetActiveBySiteAndTutorLessonAsync(claims.SiteKey, claims.LessonId ?? string.Empty, cancellationToken);
        if (mapping is null)
        {
            await _failed.RecordAsync(
                "/api/v1/playback/initialize", "POST", 404, ErrorCodes.LessonMappingNotFound,
                "No active lesson mapping.",
                new FailedRequestContext(deviceId: device.Id, clientIpHash: clientIpHash, userAgentHash: userAgentHash, correlationId: correlationId),
                cancellationToken);
            return Result.Failure(ErrorCodes.LessonMappingNotFound, "No active lesson mapping exists for this lesson.", 404);
        }

        if (mapping.RequiresDeviceTrust && _playbackOptions.EnforceDeviceTrust
            && device.TrustStatus is DeviceTrustStatus.Blocked or DeviceTrustStatus.Revoked)
        {
            return Result.Failure(ErrorCodes.DeviceBlocked, "Device trust is required for this lesson.", 403);
        }

        var consume = await _tokens.TryConsumeAsync(jtiHash, device.Id, now, cancellationToken);
        if (!consume.Consumed)
        {
            await _security.RecordAsync(
                SecurityEventType.ReplayDetected, SecuritySeverity.High,
                "Playback token replay or invalid consumption attempt.",
                new SecurityEventContext(deviceId: device.Id, correlationId: correlationId),
                cancellationToken);
            await _failed.RecordAsync(
                "/api/v1/playback/initialize", "POST", 409, ErrorCodes.PlaybackTokenReplayed,
                "Token already consumed or invalid.",
                new FailedRequestContext(deviceId: device.Id, clientIpHash: clientIpHash, userAgentHash: userAgentHash, correlationId: correlationId),
                cancellationToken);
            var code = consume.CurrentStatus == TokenStatus.Expired ? ErrorCodes.PlaybackTokenExpired : ErrorCodes.PlaybackTokenReplayed;
            return Result.Failure(code, "The playback token could not be used.", 409);
        }

        var descriptorInput = await _videoSourceResolver.ResolveAsync(mapping.VideoSourceId, cancellationToken);

        // Load the consumed token to obtain its stable id for the session foreign key.
        var token = await _tokens.GetByJtiHashAsync(jtiHash, cancellationToken)
                    ?? throw new SecureEduApi.Common.Exceptions.DomainException(ErrorCodes.PlaybackTokenInvalid, "The playback token record was not found.");

        var sessionExpiry = now.AddMinutes(60);
        var session = new PlaybackSession(
            Guid.NewGuid(),
            token.Id,
            Guid.Parse(claims.Sub),
            device.Id,
            mapping.LessonId,
            mapping.CourseId,
            mapping.Id,
            mapping.VideoSourceId,
            sessionExpiry,
            _playbackOptions.HeartbeatIntervalSeconds);
        var sessionJti = Guid.NewGuid().ToString("N");
        var sessionToken = _jwtIssuer.IssueSessionToken(new SessionTokenClaims(
            sessionJti, claims.Sub, session.Id, claims.LessonId, now, sessionExpiry));
        session.SetSessionAccessTokenHash(_crypto.Sha256Hash(sessionJti));

        await _sessions.AddAsync(session, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await _audit.RecordAsync(
            "PlaybackStarted", AuditSeverity.Info,
            "Playback session initialized.",
            new AuditContext(userId: Guid.Parse(claims.Sub), deviceId: device.Id, playbackSessionId: session.Id, correlationId: correlationId),
            cancellationToken);
        await _audit.RecordAsync(
            "SourceResolved", AuditSeverity.Info,
            "Protected video source resolved after authorization.",
            new AuditContext(userId: Guid.Parse(claims.Sub), deviceId: device.Id, playbackSessionId: session.Id, correlationId: correlationId),
            cancellationToken);

        _logger.LogInformation("Initialized playback session {SessionId} for user {User}", session.Id, claims.Sub);

        var descriptor = new PlaybackDescriptorDto(
            descriptorInput.ContentType,
            descriptorInput.LicenseRequired,
            descriptorInput.DeliveryMode,
            descriptorInput.StreamPolicy,
            $"/api/v1/playback/sessions/{session.Id:N}/manifest",
            $"/api/v1/playback/sessions/{session.Id:N}/license");

        return Result.Success(new InitializePlaybackResponse(
            session.Id.ToString("N"),
            sessionToken,
            claims.LessonId ?? string.Empty,
            session.SessionStatus.ToString(),
            _playbackOptions.HeartbeatIntervalSeconds,
            descriptor,
            sessionExpiry,
            correlationId));
    }

    private async Task<Result<InitializePlaybackResponse>?> CheckPlayerVersionAsync(
        string playerVersion, Platform platform, string correlationId, CancellationToken cancellationToken)
    {
        var check = await _versions.CheckPlayerAsync(playerVersion, platform, cancellationToken);
        if (!check.IsSupported)
        {
            await _security.RecordAsync(
                SecurityEventType.ApiKeyAbuse, SecuritySeverity.Medium,
                "Unsupported player version blocked.",
                new SecurityEventContext(correlationId: correlationId),
                cancellationToken);
            return Result.Failure(ErrorCodes.PlayerVersionUnsupported, "The player version is not supported.", 403);
        }

        if (check.ForceUpdateRequired)
        {
            return Result.Failure(ErrorCodes.PlayerVersionUnsupported, "A player update is required.", 403);
        }

        return null;
    }

    private static Platform ParsePlatform(string value) =>
        Enum.TryParse<Platform>(value, ignoreCase: true, out var p) ? p : Platform.CrossPlatform;
}




