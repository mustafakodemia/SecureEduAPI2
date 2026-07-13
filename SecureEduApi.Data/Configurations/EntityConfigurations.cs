using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SecureEduApi.Domain.Entities;
using SecureEduApi.Domain.Enums;

namespace SecureEduApi.Data.Configurations;

public sealed class SiteConfiguration : IEntityTypeConfiguration<Site>
{
    public void Configure(EntityTypeBuilder<Site> b)
    {
        b.ToTable("Sites");
        b.HasKey(x => x.Id);
        b.Property(x => x.SiteKey).IsRequired().HasMaxLength(128);
        b.Property(x => x.SiteUrlHash).HasMaxLength(256);
        b.Property(x => x.DisplayName).HasMaxLength(256);
        b.Property(x => x.Status).HasConversion<int>();
        b.HasIndex(x => x.Status).HasDatabaseName("IX_Sites_Status");
        b.HasIndex(x => x.LastSeenAt).HasDatabaseName("IX_Sites_LastSeenAt");
        b.HasIndex(x => x.SiteKey).IsUnique().HasDatabaseName("UX_Sites_SiteKey");
    }
}

public sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> b)
    {
        b.ToTable("Users");
        b.HasKey(x => x.Id);
        b.Property(x => x.WordPressUserId).IsRequired().HasMaxLength(128);
        b.Property(x => x.WooCommerceCustomerId).HasMaxLength(128);
        b.Property(x => x.EmailHash).HasMaxLength(256);
        b.Property(x => x.DisplayName).HasMaxLength(256);
        b.Property(x => x.UserType).HasConversion<int>();
        b.Property(x => x.Status).HasConversion<int>();
        b.HasIndex(x => x.SiteId).HasDatabaseName("IX_Users_SiteId");
        b.HasIndex(x => x.WordPressUserId).HasDatabaseName("IX_Users_WordPressUserId");
        b.HasIndex(x => x.WooCommerceCustomerId).HasDatabaseName("IX_Users_WooCommerceCustomerId");
        b.HasIndex(x => x.Status).HasDatabaseName("IX_Users_Status");
        b.HasIndex(x => x.LastSeenAt).HasDatabaseName("IX_Users_LastSeenAt");
        b.HasIndex(x => new { x.SiteId, x.WordPressUserId }).IsUnique().HasDatabaseName("UX_Users_SiteId_WordPressUserId");
    }
}

public sealed class CourseConfiguration : IEntityTypeConfiguration<Course>
{
    public void Configure(EntityTypeBuilder<Course> b)
    {
        b.ToTable("Courses");
        b.HasKey(x => x.Id);
        b.Property(x => x.TutorCourseId).IsRequired().HasMaxLength(128);
        b.Property(x => x.CourseKey).HasMaxLength(128);
        b.Property(x => x.TitleHash).HasMaxLength(256);
        b.Property(x => x.CourseStatus).HasConversion<int>();
        b.HasIndex(x => x.SiteId).HasDatabaseName("IX_Courses_SiteId");
        b.HasIndex(x => x.TutorCourseId).HasDatabaseName("IX_Courses_TutorCourseId");
        b.HasIndex(x => x.CourseStatus).HasDatabaseName("IX_Courses_CourseStatus");
        b.HasIndex(x => new { x.SiteId, x.TutorCourseId }).IsUnique().HasDatabaseName("UX_Courses_SiteId_TutorCourseId");
    }
}

public sealed class LessonConfiguration : IEntityTypeConfiguration<Lesson>
{
    public void Configure(EntityTypeBuilder<Lesson> b)
    {
        b.ToTable("Lessons");
        b.HasKey(x => x.Id);
        b.Property(x => x.TutorLessonId).IsRequired().HasMaxLength(128);
        b.Property(x => x.TutorCourseId).IsRequired().HasMaxLength(128);
        b.Property(x => x.LessonKey).HasMaxLength(128);
        b.Property(x => x.LessonStatus).HasConversion<int>();
        b.HasIndex(x => x.SiteId).HasDatabaseName("IX_Lessons_SiteId");
        b.HasIndex(x => x.CourseId).HasDatabaseName("IX_Lessons_CourseId");
        b.HasIndex(x => x.TutorLessonId).HasDatabaseName("IX_Lessons_TutorLessonId");
        b.HasIndex(x => x.TutorCourseId).HasDatabaseName("IX_Lessons_TutorCourseId");
        b.HasIndex(x => x.LessonStatus).HasDatabaseName("IX_Lessons_LessonStatus");
        b.HasIndex(x => new { x.SiteId, x.TutorLessonId }).IsUnique().HasDatabaseName("UX_Lessons_SiteId_TutorLessonId");
    }
}

public sealed class LessonMappingConfiguration : IEntityTypeConfiguration<LessonMapping>
{
    public void Configure(EntityTypeBuilder<LessonMapping> b)
    {
        b.ToTable("LessonMappings");
        b.HasKey(x => x.Id);
        b.Property(x => x.TutorLessonId).IsRequired().HasMaxLength(128);
        b.Property(x => x.TutorCourseId).IsRequired().HasMaxLength(128);
        b.Property(x => x.SiteKey).IsRequired().HasMaxLength(128);
        b.Property(x => x.MappingStatus).HasConversion<int>();
        b.HasIndex(x => x.SiteId).HasDatabaseName("IX_LessonMappings_SiteId");
        b.HasIndex(x => x.SiteKey).HasDatabaseName("IX_LessonMappings_SiteKey");
        b.HasIndex(x => x.TutorLessonId).HasDatabaseName("IX_LessonMappings_TutorLessonId");
        b.HasIndex(x => x.TutorCourseId).HasDatabaseName("IX_LessonMappings_TutorCourseId");
        b.HasIndex(x => x.CourseId).HasDatabaseName("IX_LessonMappings_CourseId");
        b.HasIndex(x => x.LessonId).HasDatabaseName("IX_LessonMappings_LessonId");
        b.HasIndex(x => x.VideoSourceId).HasDatabaseName("IX_LessonMappings_VideoSourceId");
        b.HasIndex(x => x.MappingStatus).HasDatabaseName("IX_LessonMappings_MappingStatus");
        b.HasIndex(x => new { x.SiteKey, x.TutorLessonId }).IsUnique().HasDatabaseName("UX_LessonMappings_SiteKey_TutorLessonId");
    }
}

public sealed class VideoSourceConfiguration : IEntityTypeConfiguration<VideoSource>
{
    public void Configure(EntityTypeBuilder<VideoSource> b)
    {
        b.ToTable("VideoSources");
        b.HasKey(x => x.Id);
        b.Property(x => x.ProviderKey).IsRequired().HasMaxLength(128);
        b.Property(x => x.SourceReferenceEncrypted).IsRequired().HasColumnType("nvarchar(max)");
        b.Property(x => x.SourceHash).HasMaxLength(256);
        b.Property(x => x.ContentType).HasMaxLength(64);
        b.Property(x => x.EncryptionMode).HasMaxLength(64);
        b.Property(x => x.StorageRegion).HasMaxLength(64);
        b.Property(x => x.SourceStatus).HasConversion<int>();
        b.HasIndex(x => x.ProviderKey).HasDatabaseName("IX_VideoSources_ProviderKey");
        b.HasIndex(x => x.SourceHash).HasDatabaseName("IX_VideoSources_SourceHash");
        b.HasIndex(x => x.SourceStatus).HasDatabaseName("IX_VideoSources_SourceStatus");
        b.HasIndex(x => x.CreatedAt).HasDatabaseName("IX_VideoSources_CreatedAt");
    }
}

public sealed class PlaybackTokenConfiguration : IEntityTypeConfiguration<PlaybackToken>
{
    public void Configure(EntityTypeBuilder<PlaybackToken> b)
    {
        b.ToTable("PlaybackTokens");
        b.HasKey(x => x.Id);
        b.Property(x => x.TokenJtiHash).IsRequired().HasMaxLength(256);
        b.Property(x => x.Issuer).HasMaxLength(128);
        b.Property(x => x.Audience).HasMaxLength(128);
        b.Property(x => x.TokenStatus).HasConversion<int>().IsConcurrencyToken();
        b.Property(x => x.RevocationReason).HasMaxLength(256);
        b.Property(x => x.ClientIpHash).HasMaxLength(256);
        b.Property(x => x.UserAgentHash).HasMaxLength(256);
        b.Property(x => x.CorrelationId).HasMaxLength(64);
        b.HasIndex(x => x.UserId).HasDatabaseName("IX_PlaybackTokens_UserId_IssuedAt");
        b.HasIndex(x => x.DeviceId).HasDatabaseName("IX_PlaybackTokens_DeviceId_IssuedAt");
        b.HasIndex(x => x.SiteId).HasDatabaseName("IX_PlaybackTokens_SiteId_IssuedAt");
        b.HasIndex(x => x.CourseId).HasDatabaseName("IX_PlaybackTokens_CourseId_IssuedAt");
        b.HasIndex(x => x.LessonId).HasDatabaseName("IX_PlaybackTokens_LessonId_IssuedAt");
        b.HasIndex(x => x.LessonMappingId).HasDatabaseName("IX_PlaybackTokens_LessonMappingId_IssuedAt");
        b.HasIndex(x => x.TokenStatus).HasDatabaseName("IX_PlaybackTokens_TokenStatus_ExpiresAt");
        b.HasIndex(x => x.TokenJtiHash).IsUnique().HasDatabaseName("UX_PlaybackTokens_TokenJtiHash");
    }
}

public sealed class PlaybackSessionConfiguration : IEntityTypeConfiguration<PlaybackSession>
{
    public void Configure(EntityTypeBuilder<PlaybackSession> b)
    {
        b.ToTable("PlaybackSessions");
        b.HasKey(x => x.Id);
        b.Property(x => x.SessionStatus).HasConversion<int>();
        b.Property(x => x.SessionAccessTokenHash).HasMaxLength(256);
        b.HasIndex(x => x.PlaybackTokenId).IsUnique().HasDatabaseName("UX_PlaybackSessions_PlaybackTokenId");
        b.HasIndex(x => x.UserId).HasDatabaseName("IX_PlaybackSessions_UserId");
        b.HasIndex(x => x.DeviceId).HasDatabaseName("IX_PlaybackSessions_DeviceId");
        b.HasIndex(x => x.LastHeartbeatAt).HasDatabaseName("IX_PlaybackSessions_LastHeartbeatAt");
    }
}

public sealed class PlaybackHeartbeatConfiguration : IEntityTypeConfiguration<PlaybackHeartbeat>
{
    public void Configure(EntityTypeBuilder<PlaybackHeartbeat> b)
    {
        b.ToTable("PlaybackHeartbeats");
        b.HasKey(x => x.Id);
        b.Property(x => x.PlayerState).HasMaxLength(64);
        b.HasIndex(x => x.PlaybackSessionId).HasDatabaseName("IX_PlaybackHeartbeats_PlaybackSessionId");
    }
}

public sealed class DeviceConfiguration : IEntityTypeConfiguration<Device>
{
    public void Configure(EntityTypeBuilder<Device> b)
    {
        b.ToTable("Devices");
        b.HasKey(x => x.Id);
        b.Property(x => x.ExternalDeviceIdHash).IsRequired().HasMaxLength(256);
        b.Property(x => x.FingerprintHash).HasMaxLength(256);
        b.Property(x => x.Platform).HasMaxLength(64);
        b.Property(x => x.PlayerVersion).HasMaxLength(64);
        b.Property(x => x.TrustStatus).HasConversion<int>();
        b.HasIndex(x => x.PlayerVersionId).HasDatabaseName("IX_Devices_PlayerVersionId");
        b.HasIndex(x => x.ExternalDeviceIdHash).IsUnique().HasDatabaseName("UX_Devices_ExternalDeviceIdHash");
    }
}

public sealed class RefreshTokenConfiguration : IEntityTypeConfiguration<RefreshToken>
{
    public void Configure(EntityTypeBuilder<RefreshToken> b)
    {
        b.ToTable("RefreshTokens");
        b.HasKey(x => x.Id);
        b.Property(x => x.TokenHash).IsRequired().HasMaxLength(256);
        b.Property(x => x.Status).HasConversion<int>();
        b.HasIndex(x => x.TokenHash).IsUnique().HasDatabaseName("UX_RefreshTokens_TokenHash");
        b.HasIndex(x => x.UserId).HasDatabaseName("IX_RefreshTokens_UserId");
    }
}

public sealed class ApiKeyConfiguration : IEntityTypeConfiguration<ApiKey>
{
    public void Configure(EntityTypeBuilder<ApiKey> b)
    {
        b.ToTable("ApiKeys");
        b.HasKey(x => x.Id);
        b.Property(x => x.PublicKeyId).IsRequired().HasMaxLength(128);
        b.Property(x => x.KeyHash).IsRequired().HasMaxLength(256);
        b.Property(x => x.Name).IsRequired().HasMaxLength(256);
        b.Property(x => x.SiteKey).IsRequired().HasMaxLength(128);
        b.Property(x => x.Scopes).HasMaxLength(1024);
        b.Property(x => x.ClientType).HasConversion<int>();
        b.Property(x => x.Status).HasConversion<int>();
        b.HasIndex(x => x.SiteId).HasDatabaseName("IX_ApiKeys_SiteId");
        b.HasIndex(x => x.SiteKey).HasDatabaseName("IX_ApiKeys_SiteKey");
        b.HasIndex(x => x.ClientType).HasDatabaseName("IX_ApiKeys_ClientType");
        b.HasIndex(x => x.Status).HasDatabaseName("IX_ApiKeys_Status");
        b.HasIndex(x => x.LastUsedAt).HasDatabaseName("IX_ApiKeys_LastUsedAt");
        b.HasIndex(x => x.ExpiresAt).HasDatabaseName("IX_ApiKeys_ExpiresAt");
        b.HasIndex(x => x.PublicKeyId).IsUnique().HasDatabaseName("UX_ApiKeys_PublicKeyId");
        b.HasIndex(x => x.KeyHash).IsUnique().HasDatabaseName("UX_ApiKeys_KeyHash");
    }
}

public sealed class ConfigurationConfiguration : IEntityTypeConfiguration<Configuration>
{
    public void Configure(EntityTypeBuilder<Configuration> b)
    {
        b.ToTable("Configurations");
        b.HasKey(x => x.Id);
        b.Property(x => x.ConfigKey).IsRequired().HasMaxLength(256);
        b.Property(x => x.ConfigValueEncrypted).HasColumnType("nvarchar(max)");
        b.Property(x => x.ConfigValuePlain).HasMaxLength(4096);
        b.Property(x => x.ValueType).HasConversion<int>();
        b.Property(x => x.Scope).HasConversion<int>();
        b.Property(x => x.SiteKey).HasMaxLength(128);
        b.HasIndex(x => x.ConfigKey).HasDatabaseName("IX_Configurations_ConfigKey");
        b.HasIndex(x => x.Scope).HasDatabaseName("IX_Configurations_Scope");
        b.HasIndex(x => x.SiteId).HasDatabaseName("IX_Configurations_SiteId");
        b.HasIndex(x => x.SiteKey).HasDatabaseName("IX_Configurations_SiteKey");
        b.HasIndex(x => x.IsActive).HasDatabaseName("IX_Configurations_IsActive");
        b.HasIndex(x => new { x.Scope, x.SiteKey, x.ConfigKey }).IsUnique().HasDatabaseName("UX_Configurations_Scope_SiteKey_ConfigKey");
    }
}

public sealed class ApplicationLogConfiguration : IEntityTypeConfiguration<ApplicationLog>
{
    public void Configure(EntityTypeBuilder<ApplicationLog> b)
    {
        b.ToTable("ApplicationLogs");
        b.HasKey(x => x.Id);
        b.Property(x => x.EventType).IsRequired().HasMaxLength(128);
        b.Property(x => x.Message).IsRequired().HasMaxLength(2048);
        b.Property(x => x.MetadataJson).HasColumnType("nvarchar(max)");
        b.Property(x => x.CorrelationId).HasMaxLength(64);
        b.Property(x => x.Category).HasConversion<int>();
        b.Property(x => x.Severity).HasConversion<int>();
        b.HasIndex(x => new { x.EventType, x.OccurredAt }).HasDatabaseName("IX_ApplicationLogs_EventType_OccurredAt");
        b.HasIndex(x => new { x.Category, x.OccurredAt }).HasDatabaseName("IX_ApplicationLogs_Category_OccurredAt");
        b.HasIndex(x => new { x.Severity, x.OccurredAt }).HasDatabaseName("IX_ApplicationLogs_Severity_OccurredAt");
        b.HasIndex(x => x.UserId).HasDatabaseName("IX_ApplicationLogs_UserId_OccurredAt");
        b.HasIndex(x => x.DeviceId).HasDatabaseName("IX_ApplicationLogs_DeviceId_OccurredAt");
        b.HasIndex(x => x.PlaybackSessionId).HasDatabaseName("IX_ApplicationLogs_PlaybackSessionId");
        b.HasIndex(x => x.CorrelationId).HasDatabaseName("IX_ApplicationLogs_CorrelationId");
    }
}

public sealed class AuditLogConfiguration : IEntityTypeConfiguration<AuditLog>
{
    public void Configure(EntityTypeBuilder<AuditLog> b)
    {
        b.ToTable("AuditLogs");
        b.HasKey(x => x.Id);
        b.Property(x => x.EventType).IsRequired().HasMaxLength(128);
        b.Property(x => x.Message).IsRequired().HasMaxLength(2048);
        b.Property(x => x.MetadataJson).HasColumnType("nvarchar(max)");
        b.Property(x => x.ClientIpHash).HasMaxLength(256);
        b.Property(x => x.CorrelationId).HasMaxLength(64);
        b.Property(x => x.Severity).HasConversion<int>();
        b.HasIndex(x => new { x.EventType, x.OccurredAt }).HasDatabaseName("IX_AuditLogs_EventType_OccurredAt");
        b.HasIndex(x => x.UserId).HasDatabaseName("IX_AuditLogs_UserId_OccurredAt");
        b.HasIndex(x => x.DeviceId).HasDatabaseName("IX_AuditLogs_DeviceId_OccurredAt");
        b.HasIndex(x => x.PlaybackSessionId).HasDatabaseName("IX_AuditLogs_PlaybackSessionId");
        b.HasIndex(x => x.PlaybackTokenId).HasDatabaseName("IX_AuditLogs_PlaybackTokenId");
        b.HasIndex(x => x.ApiKeyId).HasDatabaseName("IX_AuditLogs_ApiKeyId");
        b.HasIndex(x => x.CorrelationId).HasDatabaseName("IX_AuditLogs_CorrelationId");
        b.HasIndex(x => x.Severity).HasDatabaseName("IX_AuditLogs_Severity_OccurredAt");
    }
}

public sealed class FailedRequestConfiguration : IEntityTypeConfiguration<FailedRequest>
{
    public void Configure(EntityTypeBuilder<FailedRequest> b)
    {
        b.ToTable("FailedRequests");
        b.HasKey(x => x.Id);
        b.Property(x => x.Endpoint).IsRequired().HasMaxLength(256);
        b.Property(x => x.HttpMethod).IsRequired().HasMaxLength(16);
        b.Property(x => x.FailureCode).IsRequired().HasMaxLength(128);
        b.Property(x => x.FailureReason).HasMaxLength(1024);
        b.Property(x => x.ClientIpHash).HasMaxLength(256);
        b.Property(x => x.UserAgentHash).HasMaxLength(256);
        b.Property(x => x.CorrelationId).HasMaxLength(64);
        b.HasIndex(x => x.OccurredAt).HasDatabaseName("IX_FailedRequests_OccurredAt");
        b.HasIndex(x => new { x.ClientIpHash, x.OccurredAt }).HasDatabaseName("IX_FailedRequests_ClientIpHash_OccurredAt");
        b.HasIndex(x => x.UserId).HasDatabaseName("IX_FailedRequests_UserId_OccurredAt");
        b.HasIndex(x => x.DeviceId).HasDatabaseName("IX_FailedRequests_DeviceId_OccurredAt");
        b.HasIndex(x => x.ApiKeyId).HasDatabaseName("IX_FailedRequests_ApiKeyId_OccurredAt");
        b.HasIndex(x => x.StatusCode).HasDatabaseName("IX_FailedRequests_StatusCode_OccurredAt");
        b.HasIndex(x => x.FailureCode).HasDatabaseName("IX_FailedRequests_FailureCode_OccurredAt");
        b.HasIndex(x => x.CorrelationId).HasDatabaseName("IX_FailedRequests_CorrelationId");
    }
}

public sealed class SecurityEventConfiguration : IEntityTypeConfiguration<SecurityEvent>
{
    public void Configure(EntityTypeBuilder<SecurityEvent> b)
    {
        b.ToTable("SecurityEvents");
        b.HasKey(x => x.Id);
        b.Property(x => x.Description).IsRequired().HasMaxLength(2048);
        b.Property(x => x.MetadataJson).HasColumnType("nvarchar(max)");
        b.Property(x => x.EventType).HasConversion<int>();
        b.Property(x => x.Severity).HasConversion<int>();
        b.Property(x => x.Status).HasConversion<int>();
        b.HasIndex(x => new { x.EventType, x.DetectedAt }).HasDatabaseName("IX_SecurityEvents_EventType_DetectedAt");
        b.HasIndex(x => new { x.Severity, x.DetectedAt }).HasDatabaseName("IX_SecurityEvents_Severity_DetectedAt");
        b.HasIndex(x => new { x.Status, x.DetectedAt }).HasDatabaseName("IX_SecurityEvents_Status_DetectedAt");
        b.HasIndex(x => x.UserId).HasDatabaseName("IX_SecurityEvents_UserId_DetectedAt");
        b.HasIndex(x => x.DeviceId).HasDatabaseName("IX_SecurityEvents_DeviceId_DetectedAt");
        b.HasIndex(x => x.ApiKeyId).HasDatabaseName("IX_SecurityEvents_ApiKeyId_DetectedAt");
        b.HasIndex(x => x.PlaybackTokenId).HasDatabaseName("IX_SecurityEvents_PlaybackTokenId");
        b.HasIndex(x => x.FailedRequestId).HasDatabaseName("IX_SecurityEvents_FailedRequestId");
    }
}

public sealed class PlayerVersionConfiguration : IEntityTypeConfiguration<PlayerVersion>
{
    public void Configure(EntityTypeBuilder<PlayerVersion> b)
    {
        b.ToTable("PlayerVersions");
        b.HasKey(x => x.Id);
        b.Property(x => x.VersionNumber).IsRequired().HasMaxLength(64);
        b.Property(x => x.MinimumApiVersion).HasMaxLength(32);
        b.Property(x => x.Platform).HasConversion<int>();
        b.Property(x => x.ReleaseChannel).HasConversion<int>();
        b.HasIndex(x => x.Platform).HasDatabaseName("IX_PlayerVersions_Platform");
        b.HasIndex(x => x.ReleaseChannel).HasDatabaseName("IX_PlayerVersions_ReleaseChannel");
        b.HasIndex(x => x.IsSupported).HasDatabaseName("IX_PlayerVersions_IsSupported");
        b.HasIndex(x => x.ForceUpdateRequired).HasDatabaseName("IX_PlayerVersions_ForceUpdateRequired");
        b.HasIndex(x => new { x.Platform, x.VersionNumber }).IsUnique().HasDatabaseName("UX_PlayerVersions_Platform_VersionNumber");
    }
}

public sealed class PluginVersionConfiguration : IEntityTypeConfiguration<PluginVersion>
{
    public void Configure(EntityTypeBuilder<PluginVersion> b)
    {
        b.ToTable("PluginVersions");
        b.HasKey(x => x.Id);
        b.Property(x => x.VersionNumber).IsRequired().HasMaxLength(64);
        b.Property(x => x.WordPressMinimumVersion).HasMaxLength(32);
        b.Property(x => x.PhpMinimumVersion).HasMaxLength(32);
        b.Property(x => x.TutorLmsMinimumVersion).HasMaxLength(32);
        b.Property(x => x.WooCommerceMinimumVersion).HasMaxLength(32);
        b.Property(x => x.ReleaseChannel).HasConversion<int>();
        b.HasIndex(x => x.VersionNumber).HasDatabaseName("IX_PluginVersions_VersionNumber");
        b.HasIndex(x => x.ReleaseChannel).HasDatabaseName("IX_PluginVersions_ReleaseChannel");
        b.HasIndex(x => x.IsSupported).HasDatabaseName("IX_PluginVersions_IsSupported");
        b.HasIndex(x => x.ForceUpdateRequired).HasDatabaseName("IX_PluginVersions_ForceUpdateRequired");
        b.HasIndex(x => x.VersionNumber).IsUnique().HasDatabaseName("UX_PluginVersions_VersionNumber");
    }
}
