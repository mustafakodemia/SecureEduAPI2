namespace SecureEduApi.Application.DTOs;

// ---- Authentication ----

public sealed record EntitlementDto(string Source, bool IsAllowed, DateTime CheckedAt);

public sealed record IssuePlaybackTokenRequest(
    string SiteKey,
    string WordPressUserId,
    string TutorLessonId,
    string? TutorCourseId,
    EntitlementDto Entitlement);

public sealed record IssuePlaybackTokenResponse(
    string PlaybackToken,
    DateTime ExpiresAt,
    string LaunchUrl,
    string CorrelationId);

public sealed record RefreshAccessTokenRequest(string RefreshToken, string? DeviceId);

public sealed record RefreshAccessTokenResponse(string AccessToken, string RefreshToken, DateTime ExpiresAt);

public sealed record RevokeTokenRequest(string TokenType, string TokenId, string Reason);

public sealed record RevokeTokenResponse(bool Revoked, DateTime RevokedAt);

// ---- Playback ----

public sealed record PlaybackDeviceDto(
    string ExternalDeviceId,
    string FingerprintHash,
    string Platform,
    string PlayerVersion);

public sealed record InitializePlaybackRequest(PlaybackDeviceDto Device);

public sealed record PlaybackDescriptorDto(
    string ContentType,
    bool LicenseRequired,
    string DeliveryMode,
    string StreamPolicy,
    string ManifestEndpoint,
    string LicenseEndpoint);

public sealed record InitializePlaybackResponse(
    string PlaybackSessionId,
    string SessionAccessToken,
    string LessonId,
    string SessionStatus,
    int HeartbeatIntervalSeconds,
    PlaybackDescriptorDto PlaybackDescriptor,
    DateTime ExpiresAt,
    string CorrelationId);

public sealed record HeartbeatRequest(long PositionSeconds, string? PlayerState, DateTime ReportedAt);

public sealed record HeartbeatResponse(string PlaybackSessionId, string SessionStatus, DateTime LastHeartbeatAt, DateTime NextHeartbeatAt);

public sealed record EndPlaybackSessionRequest();

public sealed record EndPlaybackSessionResponse(string PlaybackSessionId, string SessionStatus, DateTime EndedAt);

public sealed record PlaybackSessionResponse(
    string PlaybackSessionId, string LessonId, string SessionStatus, DateTime StartedAt, DateTime? LastHeartbeatAt);

public sealed record LicenseRequest(string ChallengeType, string Challenge, DateTime ReportedAt);

public sealed record LicenseResponse(string PlaybackSessionId, string LicenseType, string License, DateTime ExpiresAt);

public sealed record ManifestResponse(
    string PlaybackSessionId, string ContentType, string ManifestType, string ManifestEndpoint, string SegmentPolicy);

// ---- Lessons ----

public sealed record CreateLessonMappingRequest(
    string SiteKey, string TutorLessonId, string? TutorCourseId, string VideoSourceId,
    bool RequiresDeviceTrust, int? MaxConcurrentSessions);

public sealed record UpdateLessonMappingRequest(
    string? VideoSourceId, string? MappingStatus, bool? RequiresDeviceTrust, int? MaxConcurrentSessions);

public sealed record DisableLessonMappingRequest(string Reason);

public sealed record LessonMappingResponse(
    string LessonMappingId, string SiteKey, string TutorLessonId, string? TutorCourseId,
    string MappingStatus, bool RequiresDeviceTrust, int? MaxConcurrentSessions);

public sealed record CreateLessonMappingResponse(string LessonMappingId, string MappingStatus, DateTime CreatedAt);

public sealed record UpdateLessonMappingResponse(string LessonMappingId, string MappingStatus, DateTime UpdatedAt);

public sealed record DisableLessonMappingResponse(string LessonMappingId, string MappingStatus, DateTime UpdatedAt);

// ---- Plugin ----

public sealed record RegisterPluginSiteRequest(
    string SiteKey, string SiteUrl, string PluginVersion, string? WordPressVersion,
    string? PhpVersion, string? TutorLmsVersion, string? WooCommerceVersion);

public sealed record RegisterPluginSiteResponse(string SiteKey, string RegistrationStatus, string ApiKeyPublicId, string ApiKeySecret);

public sealed record PluginCompatibilityRequest(
    string SiteKey, string PluginVersion, string? WordPressVersion, string? PhpVersion,
    string? TutorLmsVersion, string? WooCommerceVersion);

public sealed record PluginCompatibilityResponse(
    bool IsSupported, bool IsDeprecated, bool ForceUpdateRequired, string? MinimumSupportedVersion, string Message);

// ---- Configuration ----

public sealed record RuntimeConfigurationResponse(IReadOnlyList<RuntimeConfigurationEntryDto> Items);

public sealed record RuntimeConfigurationEntryDto(string Scope, string ConfigKey, string? ValueType, object? Value, bool IsSensitive);

public sealed record UpdateConfigurationRequest(string? Value, bool? IsActive, string? ChangeReason);

public sealed record UpdateConfigurationResponse(string Scope, string ConfigKey, bool IsActive, DateTime UpdatedAt);

// ---- Admin / Devices ----

public sealed record DeviceSummaryDto(
    string DeviceId, string TrustStatus, string? Platform, string? PlayerVersion, DateTime LastSeenAt);

public sealed record UpdateDeviceTrustRequest(string TrustStatus, string? Reason);

public sealed record ManagePlayerVersionRequest(
    string Platform, string ReleaseChannel, string? MinimumApiVersion,
    bool IsSupported, bool IsDeprecated, bool ForceUpdateRequired);

public sealed record ManagePlayerVersionResponse(string VersionNumber, string Platform, bool IsSupported, DateTime UpdatedAt);

// ---- Logs ----

public sealed record AuditLogEntryDto(
    string AuditLogId, string EventType, string Severity, string Message, string? CorrelationId, DateTime OccurredAt);

public sealed record FailedRequestEntryDto(
    string FailedRequestId, string Endpoint, int StatusCode, string FailureCode, string? CorrelationId, DateTime OccurredAt);

public sealed record SecurityEventEntryDto(
    string SecurityEventId, string EventType, string Severity, string Status, string Description, DateTime DetectedAt);

public sealed record PagedResponse<T>(
    IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount)
{
    public int TotalPages => PageSize <= 0 ? 0 : (int)Math.Ceiling(TotalCount / (double)PageSize);
}

// ---- Health ----

public sealed record HealthResponse(string Status, string? Details = null);

// ---- Error Envelope ----

public sealed record ErrorEnvelope(ErrorEnvelopeBody Error);

public sealed record ErrorEnvelopeBody(string Code, string Message, string? CorrelationId = null);
