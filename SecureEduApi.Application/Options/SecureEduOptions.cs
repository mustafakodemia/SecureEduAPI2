namespace SecureEduApi.Application.Options;

/// <summary>
/// Strongly-typed configuration bound from appsettings. Missing or insecure production
/// values are rejected at startup by the validation in SecureEduApi.Infrastructure.
/// </summary>
public sealed class JwtOptions
{
    public const string SectionName = "Jwt";
    public string Issuer { get; set; } = "SecureEduApi";
    public string Audience { get; set; } = "SecureEduClients";
    public string SigningKey { get; set; } = string.Empty;
    public string? SecondarySigningKey { get; set; }
    public int LaunchTokenMinutes { get; set; } = 5;
    public int SessionTokenMinutes { get; set; } = 60;
    public string Algorithm { get; set; } = "HS256";
}

public sealed class PlaybackOptions
{
    public const string SectionName = "Playback";
    public int HeartbeatIntervalSeconds { get; set; } = 30;
    public int MaxHeartbeatJitterSeconds { get; set; } = 15;
    public bool EnforceDeviceTrust { get; set; } = true;
    public int DefaultTokenTtlMinutes { get; set; } = 5;
}

public sealed class SecurityOptions
{
    public const string SectionName = "Security";
    public bool RequireHttps { get; set; } = true;
    public bool AllowInsecureTlsForLocalDev { get; set; }
    public int ClockSkewSeconds { get; set; } = 30;
}

public sealed class RateLimitingOptions
{
    public const string SectionName = "RateLimiting";
    public bool Enabled { get; set; } = true;
    public int TokenIssuancePermitLimit { get; set; } = 20;
    public int TokenIssuanceWindowSeconds { get; set; } = 60;
    public int PlaybackInitPermitLimit { get; set; } = 30;
    public int PlaybackInitWindowSeconds { get; set; } = 60;
    public int GeneralPermitLimit { get; set; } = 120;
    public int GeneralWindowSeconds { get; set; } = 60;
}

public sealed class CachingOptions
{
    public const string SectionName = "Caching";
    public bool UseRedis { get; set; }
    public string? RedisConnectionString { get; set; }
    public int VersionPolicySeconds { get; set; } = 300;
    public int RuntimeConfigSeconds { get; set; } = 60;
}

public sealed class VideoSourcesOptions
{
    public const string SectionName = "VideoSources";
    public string DefaultContentType { get; set; } = "HLS";
    public bool DefaultLicenseRequired { get; set; } = true;
    public string DefaultDeliveryMode { get; set; } = "api_proxy";
    public string DefaultStreamPolicy { get; set; } = "api_authorized";
}

public sealed class WordPressOptions
{
    public const string SectionName = "WordPress";
    public string DefaultSiteUrl { get; set; } = "https://learning.example";
}
