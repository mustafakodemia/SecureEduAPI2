using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SecureEduApi.Application.Abstractions;
using SecureEduApi.Application.Abstractions.Persistence;
using SecureEduApi.Application.DTOs;
using SecureEduApi.Application.Options;
using SecureEduApi.Common.Constants;
using SecureEduApi.Common.Exceptions;
using SecureEduApi.Common.Result;
using SecureEduApi.Domain.Entities;
using SecureEduApi.Domain.Enums;

namespace SecureEduApi.Application.Services;

public interface IPlaybackTokenIssuanceService
{
    Task<Result<IssuePlaybackTokenResponse>> IssueAsync(
        ApiKey apiKey,
        IssuePlaybackTokenRequest request,
        string correlationId,
        string? clientIpHash,
        string? userAgentHash,
        string? pluginVersion,
        CancellationToken cancellationToken = default);
}

public sealed class PlaybackTokenIssuanceService : IPlaybackTokenIssuanceService
{
    private readonly IApiKeyAuthenticator _apiKeyAuthenticator;
    private readonly ISiteRepository _sites;
    private readonly IUserRepository _users;
    private readonly ILessonMappingRepository _mappings;
    private readonly IPlaybackTokenRepository _tokens;
    private readonly ICryptographyService _crypto;
    private readonly IJwtIssuer _jwtIssuer;
    private readonly IAuditService _audit;
    private readonly IVersionCompatibilityService _versions;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IClock _clock;
    private readonly PlaybackOptions _playbackOptions;
    private readonly ILogger<PlaybackTokenIssuanceService> _logger;

    public PlaybackTokenIssuanceService(
        IApiKeyAuthenticator apiKeyAuthenticator,
        ISiteRepository sites,
        IUserRepository users,
        ILessonMappingRepository mappings,
        IPlaybackTokenRepository tokens,
        ICryptographyService crypto,
        IJwtIssuer jwtIssuer,
        IAuditService audit,
        IVersionCompatibilityService versions,
        IUnitOfWork unitOfWork,
        IClock clock,
        IOptions<PlaybackOptions> playbackOptions,
        ILogger<PlaybackTokenIssuanceService> logger)
    {
        _apiKeyAuthenticator = apiKeyAuthenticator;
        _sites = sites;
        _users = users;
        _mappings = mappings;
        _tokens = tokens;
        _crypto = crypto;
        _jwtIssuer = jwtIssuer;
        _audit = audit;
        _versions = versions;
        _unitOfWork = unitOfWork;
        _clock = clock;
        _playbackOptions = playbackOptions.Value;
        _logger = logger;
    }

    public async Task<Result<IssuePlaybackTokenResponse>> IssueAsync(
        ApiKey apiKey,
        IssuePlaybackTokenRequest request,
        string correlationId,
        string? clientIpHash,
        string? userAgentHash,
        string? pluginVersion,
        CancellationToken cancellationToken = default)
    {
        var now = _clock.UtcNow;

        if (!request.Entitlement.IsAllowed)
        {
            await _audit.RecordAsync(
                "EntitlementDenied", AuditSeverity.Warning,
                "Playback token request denied due to entitlement result.",
                new AuditContext(apiKeyId: apiKey.Id, clientIpHash: clientIpHash, correlationId: correlationId),
                cancellationToken);
            return Result.Failure(ErrorCodes.EntitlementDenied, "The requested entitlement was not allowed.", 422);
        }

        if (!string.IsNullOrWhiteSpace(pluginVersion))
        {
            var versionCheck = await _versions.CheckPluginAsync(pluginVersion, cancellationToken);
            if (!versionCheck.IsSupported || versionCheck.ForceUpdateRequired)
            {
                await _audit.RecordAsync(
                    "PluginVersionRejected", AuditSeverity.Warning,
                    "Unsupported or blocked plugin version.",
                    new AuditContext(apiKeyId: apiKey.Id, clientIpHash: clientIpHash, correlationId: correlationId),
                    cancellationToken);
                return Result.Failure(
                    versionCheck.ForceUpdateRequired ? ErrorCodes.PluginVersionBlocked : ErrorCodes.PluginVersionUnsupported,
                    "The SecureEdu Connector version is not supported.", 403);
            }
        }

        var site = await _sites.GetBySiteKeyAsync(request.SiteKey, cancellationToken);
        if (site is null)
        {
            return Result.Failure(ErrorCodes.PluginApiKeyInvalid, "The site is not registered.", 404);
        }

        var user = await _users.GetOrCreateAsync(site.Id, request.WordPressUserId, cancellationToken);
        user.MarkSeen();
        await _users.UpdateAsync(user, cancellationToken);

        var mapping = await _mappings.GetActiveBySiteAndTutorLessonAsync(request.SiteKey, request.TutorLessonId, cancellationToken);
        if (mapping is null)
        {
            await _audit.RecordAsync(
                "LessonMappingNotFound", AuditSeverity.Warning,
                "No active lesson mapping for token issuance.",
                new AuditContext(userId: user.Id, apiKeyId: apiKey.Id, correlationId: correlationId,
                    metadata: new { request.TutorLessonId, request.SiteKey }),
                cancellationToken);
            return Result.Failure(ErrorCodes.LessonMappingNotFound, "No active lesson mapping exists for this lesson.", 404);
        }

        var jti = Guid.NewGuid().ToString("N");
        var jtiHash = _crypto.Sha256Hash(jti);
        var attempts = 0;
        while (await _tokens.JtiHashExistsAsync(jtiHash, cancellationToken) && attempts < 3)
        {
            jti = Guid.NewGuid().ToString("N");
            jtiHash = _crypto.Sha256Hash(jti);
            attempts++;
        }

        var expiresAt = now.AddMinutes(_playbackOptions.DefaultTokenTtlMinutes);
        var token = new PlaybackToken(
            Guid.NewGuid(), jtiHash, user.Id, site.Id, mapping.CourseId, mapping.LessonId, mapping.Id,
            SecureEduConstants.JwtIssuer, SecureEduConstants.JwtAudience,
            now, null, expiresAt, apiKey.Id, clientIpHash, userAgentHash, correlationId);

        await _tokens.AddAsync(token, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var claims = new LaunchTokenClaims(
            jti, user.Id.ToString("N"), request.SiteKey, request.TutorLessonId, request.TutorCourseId, now, expiresAt);
        var rawJwt = _jwtIssuer.IssueLaunchToken(claims);

        await _audit.RecordAsync(
            "TokenIssued", AuditSeverity.Info,
            "Playback token issued.",
            new AuditContext(userId: user.Id, apiKeyId: apiKey.Id, playbackTokenId: token.Id, correlationId: correlationId),
            cancellationToken);

        _logger.LogInformation("Issued playback token for user {UserId} lesson {Lesson}", user.Id, request.TutorLessonId);

        return Result.Success(new IssuePlaybackTokenResponse(
            rawJwt,
            expiresAt,
            $"{SecureEduConstants.LaunchScheme}://{SecureEduConstants.LaunchAuthority}?{SecureEduConstants.LaunchTokenParameter}={rawJwt}",
            correlationId));
    }
}
