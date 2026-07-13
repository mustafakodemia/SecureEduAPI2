namespace SecureEduApi.Domain.Enums;

public enum SiteStatus
{
    Pending = 0,
    Active = 1,
    Suspended = 2,
    Revoked = 3,
    Deleted = 4
}

public enum UserType
{
    Student = 0,
    Admin = 1,
    Support = 2,
    System = 3
}

public enum UserStatus
{
    Pending = 0,
    Active = 1,
    Suspended = 2,
    Deleted = 3
}

public enum CourseStatus
{
    Pending = 0,
    Active = 1,
    Disabled = 2,
    Archived = 3,
    Deleted = 4
}

public enum LessonStatus
{
    Pending = 0,
    Active = 1,
    Disabled = 2,
    Archived = 3,
    Deleted = 4
}

public enum MappingStatus
{
    Pending = 0,
    Active = 1,
    Disabled = 2,
    Archived = 3
}

public enum SourceStatus
{
    Processing = 0,
    Active = 1,
    Disabled = 2,
    Archived = 3,
    Failed = 4
}

public enum TokenStatus
{
    Issued = 0,
    Consumed = 1,
    Expired = 2,
    Revoked = 3,
    Rejected = 4,
    Failed = 5
}

public enum SessionStatus
{
    Initializing = 0,
    Active = 1,
    Paused = 2,
    Completed = 3,
    Expired = 4,
    Revoked = 5,
    Failed = 6
}

public enum DeviceTrustStatus
{
    Unknown = 0,
    Trusted = 1,
    Limited = 2,
    Blocked = 3,
    Revoked = 4
}

public enum ApiKeyStatus
{
    Active = 0,
    Suspended = 1,
    Revoked = 2,
    Expired = 3
}

public enum ClientType
{
    WordPressPlugin = 0,
    AdminTool = 1,
    InternalService = 2
}

public enum ConfigurationScope
{
    Global = 0,
    Site = 1,
    Provider = 2,
    Security = 3,
    Playback = 4,
    RateLimit = 5,
    Versioning = 6
}

public enum ConfigurationValueType
{
    String = 0,
    Number = 1,
    Boolean = 2,
    Json = 3,
    Duration = 4,
    SecretReference = 5
}

public enum AuditSeverity
{
    Info = 0,
    Warning = 1,
    Error = 2,
    Critical = 3
}

public enum ApplicationLogCategory
{
    Api = 0,
    Playback = 1,
    Authentication = 2,
    Authorization = 3,
    Configuration = 4,
    Performance = 5
}

public enum LogSeverity
{
    Debug = 0,
    Information = 1,
    Warning = 2,
    Error = 3,
    Critical = 4
}

public enum SecurityEventType
{
    ReplayDetected = 0,
    TokenTampered = 1,
    DeviceBlocked = 2,
    RateLimitExceeded = 3,
    ApiKeyAbuse = 4,
    SuspiciousGeo = 5
}

public enum SecuritySeverity
{
    Low = 0,
    Medium = 1,
    High = 2,
    Critical = 3
}

public enum SecurityEventStatus
{
    Open = 0,
    Investigating = 1,
    Resolved = 2,
    Dismissed = 3
}

public enum Platform
{
    Windows = 0,
    macOS = 1,
    Linux = 2,
    CrossPlatform = 3
}

public enum ReleaseChannel
{
    Stable = 0,
    Beta = 1,
    Internal = 2,
    Deprecated = 3
}

public enum TokenType
{
    Refresh = 0,
    Access = 1,
    Playback = 2
}

public enum EntitlementSource
{
    Unknown = 0,
    TutorLms = 1,
    WooCommerce = 2,
    TutorLmsAndWooCommerce = 3,
    Manual = 4
}
