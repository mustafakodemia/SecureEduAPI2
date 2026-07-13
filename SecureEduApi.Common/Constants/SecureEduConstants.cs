namespace SecureEduApi.Common.Constants;

/// <summary>
/// Canonical constants shared across SecureEdu API layers. These values are part of the
/// fixed communication contract with the SecureEdu Connector WordPress plugin and the
/// external SecureEdu Desktop Player and MUST NOT change.
/// </summary>
public static class SecureEduConstants
{
    public const string ApiVersion = "v1";
    public const string ApiBasePath = "/api/v1";

    /// <summary>Desktop Player launch protocol. Fixed contract.</summary>
    public const string LaunchScheme = "secureedu";
    public const string LaunchAuthority = "play";
    public const string LaunchTokenParameter = "token";

    public const string CorrelationIdHeader = "X-Correlation-Id";
    public const string ClientHeader = "X-SecureEdu-Client";
    public const string ClientVersionHeader = "X-SecureEdu-Client-Version";
    public const string ApiKeyIdHeader = "X-SecureEdu-Key-Id";
    public const string ApiKeySecretHeader = "X-SecureEdu-Key";

    public const string JwtIssuer = "SecureEduApi";
    public const string JwtAudience = "SecureEduClients";
    public const string LaunchTokenPurpose = "playback-launch";
    public const string SessionTokenPurpose = "playback-session";

    public const string PlaybackTokenClaim = "playbackToken";
}

/// <summary>
/// Stable error codes returned in the documented error envelope. These codes are part of
/// the plugin contract and must not change meaning.
/// </summary>
public static class ErrorCodes
{
    public const string ValidationFailed = "VALIDATION_FAILED";
    public const string PluginApiKeyInvalid = "PLUGIN_API_KEY_INVALID";
    public const string PluginVersionUnsupported = "PLUGIN_VERSION_UNSUPPORTED";
    public const string PluginVersionBlocked = "PLUGIN_VERSION_BLOCKED";
    public const string LessonMappingNotFound = "LESSON_MAPPING_NOT_FOUND";
    public const string EntitlementDenied = "ENTITLEMENT_DENIED";
    public const string TokenIssuanceRateLimited = "TOKEN_ISSUANCE_RATE_LIMITED";
    public const string RefreshTokenInvalid = "REFRESH_TOKEN_INVALID";
    public const string RefreshTokenReused = "REFRESH_TOKEN_REUSED";
    public const string DeviceBlocked = "DEVICE_BLOCKED";
    public const string TokenNotFound = "TOKEN_NOT_FOUND";
    public const string TokenAlreadyRevoked = "TOKEN_ALREADY_REVOKED";
    public const string TokenRevokeForbidden = "TOKEN_REVOKE_FORBIDDEN";
    public const string PlaybackTokenInvalid = "PLAYBACK_TOKEN_INVALID";
    public const string PlaybackTokenExpired = "PLAYBACK_TOKEN_EXPIRED";
    public const string PlaybackTokenReplayed = "PLAYBACK_TOKEN_REPLAYED";
    public const string PlayerVersionUnsupported = "PLAYER_VERSION_UNSUPPORTED";
    public const string SessionNotFound = "SESSION_NOT_FOUND";
    public const string SessionExpired = "SESSION_EXPIRED";
    public const string SessionAccessForbidden = "SESSION_ACCESS_FORBIDDEN";
    public const string PlaybackDeliveryForbidden = "PLAYBACK_DELIVERY_FORBIDDEN";
    public const string PlaybackForbidden = "PLAYBACK_FORBIDDEN";
    public const string LessonMappingForbidden = "LESSON_MAPPING_FORBIDDEN";
    public const string LessonMappingDuplicate = "LESSON_MAPPING_DUPLICATE";
    public const string VideoSourceNotFound = "VIDEO_SOURCE_NOT_FOUND";
    public const string LessonMappingInvalid = "LESSON_MAPPING_INVALID";
    public const string LessonMappingAlreadyDisabled = "LESSON_MAPPING_ALREADY_DISABLED";
    public const string VersionPolicyInvalid = "VERSION_POLICY_INVALID";
    public const string ConfigurationScopeInvalid = "CONFIGURATION_SCOPE_INVALID";
    public const string AdminScopeRequired = "ADMIN_SCOPE_REQUIRED";
    public const string SiteAlreadyRegistered = "SITE_ALREADY_REGISTERED";
    public const string RegistrationForbidden = "REGISTRATION_FORBIDDEN";
    public const string LogQueryInvalid = "LOG_QUERY_INVALID";
    public const string LogAccessForbidden = "LOG_ACCESS_FORBIDDEN";
    public const string FailedRequestQueryInvalid = "FAILED_REQUEST_QUERY_INVALID";
    public const string SecurityEventQueryInvalid = "SECURITY_EVENT_QUERY_INVALID";
    public const string SecurityEventAccessForbidden = "SECURITY_EVENT_ACCESS_FORBIDDEN";
    public const string LicenseChallengeInvalid = "LICENSE_CHALLENGE_INVALID";
    public const string InternalError = "INTERNAL_ERROR";
}

/// <summary>
/// API key and bearer token scopes. Scopes are additive and explicit.
/// </summary>
public static class Scopes
{
    public const string PlaybackIssue = "playback:issue";
    public const string TokenRevoke = "token:revoke";
    public const string PluginRead = "plugin:read";
    public const string LessonsRead = "lessons:read";
    public const string LessonsWrite = "lessons:write";
    public const string DevicesRead = "devices:read";
    public const string DevicesWrite = "devices:write";
    public const string VersionsWrite = "versions:write";
    public const string ConfigurationRead = "configuration:read";
    public const string ConfigurationWrite = "configuration:write";
    public const string LogsRead = "logs:read";
    public const string SecurityEventsRead = "security-events:read";
}
