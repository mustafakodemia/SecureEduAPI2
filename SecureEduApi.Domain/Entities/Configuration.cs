using SecureEduApi.Common.Base;
using SecureEduApi.Domain.Enums;

namespace SecureEduApi.Domain.Entities;

/// <summary>
/// API-managed runtime configuration and policy values. Sensitive values use the
/// encrypted column or secret references; non-sensitive values may use the plain column.
/// </summary>
public sealed class Configuration : Entity<Guid>, IAggregateRoot
{
    public Guid? SiteId { get; private set; }
    public string ConfigKey { get; private set; } = string.Empty;
    public string? ConfigValueEncrypted { get; private set; }
    public string? ConfigValuePlain { get; private set; }
    public ConfigurationValueType ValueType { get; private set; }
    public ConfigurationScope Scope { get; private set; }
    public string? SiteKey { get; private set; }
    public bool IsSensitive { get; private set; }
    public bool IsActive { get; private set; }
    public Guid? UpdatedByUserId { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    private Configuration()
    {
    }

    public Configuration(Guid id, string configKey, ConfigurationScope scope, ConfigurationValueType valueType, bool isSensitive)
    {
        Id = id;
        ConfigKey = configKey;
        Scope = scope;
        ValueType = valueType;
        IsSensitive = isSensitive;
        IsActive = true;
        var now = DateTime.UtcNow;
        CreatedAt = now;
        UpdatedAt = now;
    }

    public void Update(string? plainValue, string? encryptedValue, bool isActive, Guid? updatedByUserId)
    {
        ConfigValuePlain = plainValue;
        ConfigValueEncrypted = encryptedValue;
        IsActive = isActive;
        UpdatedByUserId = updatedByUserId;
        UpdatedAt = DateTime.UtcNow;
    }

    public void SetSiteContext(Guid? siteId, string? siteKey)
    {
        SiteId = siteId;
        SiteKey = siteKey;
        UpdatedAt = DateTime.UtcNow;
    }
}

/// <summary>
/// Safe operational log record for diagnostics and support. Must not contain secrets.
/// </summary>
public sealed class ApplicationLog : Entity<Guid>, IAggregateRoot
{
    public string EventType { get; private set; } = string.Empty;
    public ApplicationLogCategory Category { get; private set; }
    public LogSeverity Severity { get; private set; }
    public string Message { get; private set; } = string.Empty;
    public string? MetadataJson { get; private set; }
    public Guid? UserId { get; private set; }
    public Guid? DeviceId { get; private set; }
    public Guid? PlaybackSessionId { get; private set; }
    public string? CorrelationId { get; private set; }
    public DateTime OccurredAt { get; private set; }
    public DateTime CreatedAt { get; private set; }

    private ApplicationLog()
    {
    }

    public ApplicationLog(Guid id, string eventType, ApplicationLogCategory category, LogSeverity severity, string message, DateTime occurredAt)
    {
        Id = id;
        EventType = eventType;
        Category = category;
        Severity = severity;
        Message = message;
        OccurredAt = occurredAt;
        CreatedAt = DateTime.UtcNow;
    }
}

/// <summary>
/// Durable audit record for security-sensitive and business-critical API activity.
/// </summary>
public sealed class AuditLog : Entity<Guid>, IAggregateRoot
{
    public string EventType { get; private set; } = string.Empty;
    public Guid? UserId { get; init; }
    public Guid? DeviceId { get; init; }
    public Guid? PlaybackSessionId { get; init; }
    public Guid? PlaybackTokenId { get; init; }
    public Guid? ApiKeyId { get; init; }
    public AuditSeverity Severity { get; private set; }
    public string Message { get; private set; } = string.Empty;
    public string? MetadataJson { get; init; }
    public string? ClientIpHash { get; init; }
    public string? CorrelationId { get; init; }
    public DateTime OccurredAt { get; private set; }
    public DateTime CreatedAt { get; private set; }

    private AuditLog()
    {
    }

    public AuditLog(Guid id, string eventType, AuditSeverity severity, string message, DateTime occurredAt)
    {
        Id = id;
        EventType = eventType;
        Severity = severity;
        Message = message;
        OccurredAt = occurredAt;
        CreatedAt = DateTime.UtcNow;
    }
}

/// <summary>
/// Failed API request record for diagnostics, rate limiting and abuse detection.
/// </summary>
public sealed class FailedRequest : Entity<Guid>, IAggregateRoot
{
    public Guid? UserId { get; init; }
    public Guid? DeviceId { get; init; }
    public Guid? ApiKeyId { get; init; }
    public string Endpoint { get; private set; } = string.Empty;
    public string HttpMethod { get; private set; } = string.Empty;
    public int StatusCode { get; private set; }
    public string FailureCode { get; private set; } = string.Empty;
    public string? FailureReason { get; init; }
    public string? ClientIpHash { get; init; }
    public string? UserAgentHash { get; init; }
    public string? CorrelationId { get; init; }
    public DateTime OccurredAt { get; private set; }
    public DateTime CreatedAt { get; private set; }

    private FailedRequest()
    {
    }

    public FailedRequest(Guid id, string endpoint, string httpMethod, int statusCode, string failureCode, DateTime occurredAt)
    {
        Id = id;
        Endpoint = endpoint;
        HttpMethod = httpMethod;
        StatusCode = statusCode;
        FailureCode = failureCode;
        OccurredAt = occurredAt;
        CreatedAt = DateTime.UtcNow;
    }
}

/// <summary>
/// Security-significant event requiring alerting, investigation or automated response.
/// </summary>
public sealed class SecurityEvent : Entity<Guid>, IAggregateRoot
{
    public SecurityEventType EventType { get; private set; }
    public SecuritySeverity Severity { get; private set; }
    public Guid? UserId { get; init; }
    public Guid? DeviceId { get; init; }
    public Guid? ApiKeyId { get; init; }
    public Guid? PlaybackTokenId { get; init; }
    public Guid? FailedRequestId { get; init; }
    public SecurityEventStatus Status { get; private set; }
    public string Description { get; private set; } = string.Empty;
    public string? MetadataJson { get; init; }
    public DateTime DetectedAt { get; private set; }
    public DateTime? ResolvedAt { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    private SecurityEvent()
    {
    }

    public SecurityEvent(Guid id, SecurityEventType eventType, SecuritySeverity severity, string description, DateTime detectedAt)
    {
        Id = id;
        EventType = eventType;
        Severity = severity;
        Description = description;
        Status = SecurityEventStatus.Open;
        DetectedAt = detectedAt;
        CreatedAt = DateTime.UtcNow;
        UpdatedAt = DateTime.UtcNow;
    }

    public void Resolve(DateTime now)
    {
        Status = SecurityEventStatus.Resolved;
        ResolvedAt = now;
        UpdatedAt = now;
    }
}

/// <summary>
/// Desktop Player version compatibility and release policy metadata.
/// </summary>
public sealed class PlayerVersion : Entity<Guid>, IAggregateRoot
{
    public string VersionNumber { get; private set; } = string.Empty;
    public Platform Platform { get; private set; }
    public ReleaseChannel ReleaseChannel { get; private set; }
    public string? MinimumApiVersion { get; private set; }
    public bool IsSupported { get; private set; }
    public bool IsDeprecated { get; private set; }
    public bool ForceUpdateRequired { get; private set; }
    public DateTime? ReleasedAt { get; private set; }
    public DateTime? DeprecatedAt { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    private PlayerVersion()
    {
    }

    public PlayerVersion(Guid id, string versionNumber, Platform platform, ReleaseChannel releaseChannel)
    {
        Id = id;
        VersionNumber = versionNumber;
        Platform = platform;
        ReleaseChannel = releaseChannel;
        IsSupported = true;
        var now = DateTime.UtcNow;
        CreatedAt = now;
        UpdatedAt = now;
    }

    public void Update(bool isSupported, bool isDeprecated, bool forceUpdateRequired, DateTime now)
    {
        IsSupported = isSupported;
        IsDeprecated = isDeprecated;
        ForceUpdateRequired = forceUpdateRequired;
        if (isDeprecated && DeprecatedAt is null)
        {
            DeprecatedAt = now;
        }

        UpdatedAt = now;
    }
}

/// <summary>
/// SecureEdu Connector plugin version compatibility and release policy metadata.
/// </summary>
public sealed class PluginVersion : Entity<Guid>, IAggregateRoot
{
    public string VersionNumber { get; private set; } = string.Empty;
    public string? WordPressMinimumVersion { get; private set; }
    public string? PhpMinimumVersion { get; private set; }
    public string? TutorLmsMinimumVersion { get; private set; }
    public string? WooCommerceMinimumVersion { get; private set; }
    public ReleaseChannel ReleaseChannel { get; private set; }
    public bool IsSupported { get; private set; }
    public bool IsDeprecated { get; private set; }
    public bool ForceUpdateRequired { get; private set; }
    public DateTime? ReleasedAt { get; private set; }
    public DateTime? DeprecatedAt { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    private PluginVersion()
    {
    }

    public PluginVersion(Guid id, string versionNumber)
    {
        Id = id;
        VersionNumber = versionNumber;
        ReleaseChannel = ReleaseChannel.Stable;
        IsSupported = true;
        var now = DateTime.UtcNow;
        CreatedAt = now;
        UpdatedAt = now;
    }

    public void Update(bool isSupported, bool isDeprecated, bool forceUpdateRequired, DateTime now)
    {
        IsSupported = isSupported;
        IsDeprecated = isDeprecated;
        ForceUpdateRequired = forceUpdateRequired;
        if (isDeprecated && DeprecatedAt is null)
        {
            DeprecatedAt = now;
        }

        UpdatedAt = now;
    }
}
