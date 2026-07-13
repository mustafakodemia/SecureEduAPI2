using SecureEduApi.Domain.Entities;
using SecureEduApi.Domain.Enums;

namespace SecureEduApi.Application.Abstractions;

/// <summary>Provides the current UTC time. Allows deterministic testing.</summary>
public interface IClock
{
    DateTime UtcNow { get; }
}

/// <summary>Strong hashing for tokens, API keys, device identifiers and IP addresses.</summary>
public interface ICryptographyService
{
    string Sha256Hash(string input);
    string GenerateSecureToken(int byteLength = 32);
}

/// <summary>Distributed/in-memory cache for safe metadata (version policy, config, replay hints).</summary>
public interface ICache
{
    Task<T?> GetAsync<T>(string key, CancellationToken cancellationToken = default) where T : class;
    Task SetAsync<T>(string key, T value, TimeSpan? absoluteExpiration = null, CancellationToken cancellationToken = default) where T : class;
    Task RemoveAsync(string key, CancellationToken cancellationToken = default);
}

/// <summary>Validates plugin/system API key authentication using the documented headers.</summary>
public interface IApiKeyAuthenticator
{
    Task<ApiKey?> AuthenticateAsync(string publicKeyId, string secret, CancellationToken cancellationToken = default);
}

/// <summary>Issues and validates JWTs used for Launch Tokens and session-scoped tokens.</summary>
public interface IJwtIssuer
{
    string IssueLaunchToken(LaunchTokenClaims claims);
    string IssueSessionToken(SessionTokenClaims claims);
}

public interface IJwtValidator
{
    Task<LaunchTokenValidationResult> ValidateLaunchTokenAsync(string token, CancellationToken cancellationToken = default);
    Task<SessionTokenValidationResult> ValidateSessionTokenAsync(string token, Guid expectedSessionId, CancellationToken cancellationToken = default);
}

public sealed record SessionTokenValidationResult(
    bool IsValid, string? ErrorCode, string? ErrorMessage, SessionTokenClaims? Claims);

public sealed record LaunchTokenClaims(
    string Jti, string Sub, string SiteKey, string? LessonId, string? CourseId, DateTime IssuedAt, DateTime ExpiresAt);

public sealed record SessionTokenClaims(
    string Jti, string Sub, Guid SessionId, string? LessonId, DateTime IssuedAt, DateTime ExpiresAt);

public sealed record LaunchTokenValidationResult(
    bool IsValid, string? ErrorCode, string? ErrorMessage, LaunchTokenClaims? Claims, string Jti);

/// <summary>Resolves protected video sources after authorization, returning only player-safe descriptor inputs.</summary>
public interface IVideoSourceResolver
{
    Task<PlaybackDescriptorInput> ResolveAsync(Guid videoSourceId, CancellationToken cancellationToken = default);
}

public sealed record PlaybackDescriptorInput(
    string ContentType, bool LicenseRequired, string DeliveryMode, string StreamPolicy);

/// <summary>Writes durable audit records. Never stores secrets.</summary>
public interface IAuditService
{
    Task RecordAsync(string eventType, AuditSeverity severity, string message, AuditContext? context = null, CancellationToken cancellationToken = default);
}

public sealed record AuditContext(
    Guid? userId = null, Guid? deviceId = null, Guid? playbackSessionId = null, Guid? playbackTokenId = null, Guid? apiKeyId = null,
    string? clientIpHash = null, string? correlationId = null, object? metadata = null);

/// <summary>Writes high-risk security events.</summary>
public interface ISecurityEventService
{
    Task RecordAsync(SecurityEventType eventType, SecuritySeverity severity, string description, SecurityEventContext? context = null, CancellationToken cancellationToken = default);
}

public sealed record SecurityEventContext(
    Guid? userId = null, Guid? deviceId = null, Guid? apiKeyId = null, Guid? playbackTokenId = null, Guid? failedRequestId = null,
    string? correlationId = null, object? metadata = null);

/// <summary>Records failed requests for diagnostics and abuse detection.</summary>
public interface IFailedRequestService
{
    Task RecordAsync(string endpoint, string httpMethod, int statusCode, string failureCode, string? failureReason = null, FailedRequestContext? context = null, CancellationToken cancellationToken = default);
}

public sealed record FailedRequestContext(Guid? userId = null, Guid? deviceId = null, Guid? apiKeyId = null, string? clientIpHash = null, string? userAgentHash = null, string? correlationId = null);

/// <summary>Checks plugin and player version compatibility policy.</summary>
public interface IVersionCompatibilityService
{
    Task<VersionCheckResult> CheckPluginAsync(string version, CancellationToken cancellationToken = default);
    Task<VersionCheckResult> CheckPlayerAsync(string version, Platform platform, CancellationToken cancellationToken = default);
}

public sealed record VersionCheckResult(bool IsSupported, bool IsDeprecated, bool ForceUpdateRequired, string? MinimumSupportedVersion, string? Message);

/// <summary>Reads safe runtime configuration for the documented configuration endpoint.</summary>
public interface IConfigurationService
{
    Task<IReadOnlyList<RuntimeConfigurationEntry>> GetRuntimeAsync(CancellationToken cancellationToken = default);
    Task UpdateAsync(string scope, string configKey, DTOs.UpdateConfigurationRequest request, Guid? updatedByUserId, CancellationToken cancellationToken = default);
}

public sealed record RuntimeConfigurationEntry(string Scope, string ConfigKey, string? ValueType, object? Value, bool IsSensitive);
