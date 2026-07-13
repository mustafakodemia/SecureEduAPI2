using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SecureEduApi.Data.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "dbo");

            migrationBuilder.CreateTable(
                name: "ApiKeys",
                schema: "dbo",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SiteId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PluginVersionId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    PublicKeyId = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    KeyHash = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    ClientType = table.Column<int>(type: "int", nullable: false),
                    SiteKey = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    Scopes = table.Column<string>(type: "nvarchar(1024)", maxLength: 1024, nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    LastUsedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ExpiresAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RevokedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ApiKeys", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ApplicationLogs",
                schema: "dbo",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EventType = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    Category = table.Column<int>(type: "int", nullable: false),
                    Severity = table.Column<int>(type: "int", nullable: false),
                    Message = table.Column<string>(type: "nvarchar(2048)", maxLength: 2048, nullable: false),
                    MetadataJson = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    DeviceId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    PlaybackSessionId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    CorrelationId = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    OccurredAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ApplicationLogs", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AuditLogs",
                schema: "dbo",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EventType = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    DeviceId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    PlaybackSessionId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    PlaybackTokenId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ApiKeyId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Severity = table.Column<int>(type: "int", nullable: false),
                    Message = table.Column<string>(type: "nvarchar(2048)", maxLength: 2048, nullable: false),
                    MetadataJson = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ClientIpHash = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    CorrelationId = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    OccurredAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AuditLogs", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Configurations",
                schema: "dbo",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SiteId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ConfigKey = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    ConfigValueEncrypted = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ConfigValuePlain = table.Column<string>(type: "nvarchar(max)", maxLength: 4096, nullable: true),
                    ValueType = table.Column<int>(type: "int", nullable: false),
                    Scope = table.Column<int>(type: "int", nullable: false),
                    SiteKey = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true),
                    IsSensitive = table.Column<bool>(type: "bit", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    UpdatedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Configurations", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Courses",
                schema: "dbo",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SiteId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TutorCourseId = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    CourseKey = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true),
                    TitleHash = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    CourseStatus = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ArchivedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Courses", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Devices",
                schema: "dbo",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    PlayerVersionId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ExternalDeviceIdHash = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    FingerprintHash = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    Platform = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    PlayerVersion = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    TrustStatus = table.Column<int>(type: "int", nullable: false),
                    FirstSeenAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    LastSeenAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Devices", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "FailedRequests",
                schema: "dbo",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    DeviceId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ApiKeyId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Endpoint = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    HttpMethod = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    StatusCode = table.Column<int>(type: "int", nullable: false),
                    FailureCode = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    FailureReason = table.Column<string>(type: "nvarchar(1024)", maxLength: 1024, nullable: true),
                    ClientIpHash = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    UserAgentHash = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    CorrelationId = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    OccurredAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FailedRequests", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "LessonMappings",
                schema: "dbo",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SiteId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CourseId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LessonId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TutorLessonId = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    TutorCourseId = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    SiteKey = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    VideoSourceId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    MappingStatus = table.Column<int>(type: "int", nullable: false),
                    RequiresDeviceTrust = table.Column<bool>(type: "bit", nullable: false),
                    MaxConcurrentSessions = table.Column<int>(type: "int", nullable: true),
                    AvailableFromAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    AvailableUntilAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ArchivedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LessonMappings", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Lessons",
                schema: "dbo",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SiteId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CourseId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TutorLessonId = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    TutorCourseId = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    LessonKey = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true),
                    LessonStatus = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ArchivedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Lessons", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "PlaybackHeartbeats",
                schema: "dbo",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PlaybackSessionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PositionSeconds = table.Column<long>(type: "bigint", nullable: false),
                    PlayerState = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    ReportedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ReceivedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PlaybackHeartbeats", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "PlaybackSessions",
                schema: "dbo",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PlaybackTokenId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DeviceId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    LessonId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    CourseId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    LessonMappingId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    VideoSourceId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    SessionStatus = table.Column<int>(type: "int", nullable: false),
                    SessionAccessTokenHash = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    StartedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    LastHeartbeatAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    EndedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ExpiresAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    HeartbeatIntervalSeconds = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PlaybackSessions", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "PlaybackTokens",
                schema: "dbo",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TokenJtiHash = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DeviceId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    SiteId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CourseId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    LessonId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    LessonMappingId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Issuer = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    Audience = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    TokenStatus = table.Column<int>(type: "int", nullable: false),
                    IssuedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    NotBeforeAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ExpiresAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ConsumedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RevokedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RevocationReason = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    IssuedByApiKeyId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ClientIpHash = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    UserAgentHash = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    CorrelationId = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PlaybackTokens", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "PlayerVersions",
                schema: "dbo",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    VersionNumber = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    Platform = table.Column<int>(type: "int", nullable: false),
                    ReleaseChannel = table.Column<int>(type: "int", nullable: false),
                    MinimumApiVersion = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: true),
                    IsSupported = table.Column<bool>(type: "bit", nullable: false),
                    IsDeprecated = table.Column<bool>(type: "bit", nullable: false),
                    ForceUpdateRequired = table.Column<bool>(type: "bit", nullable: false),
                    ReleasedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DeprecatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PlayerVersions", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "PluginVersions",
                schema: "dbo",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    VersionNumber = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    WordPressMinimumVersion = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: true),
                    PhpMinimumVersion = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: true),
                    TutorLmsMinimumVersion = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: true),
                    WooCommerceMinimumVersion = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: true),
                    ReleaseChannel = table.Column<int>(type: "int", nullable: false),
                    IsSupported = table.Column<bool>(type: "bit", nullable: false),
                    IsDeprecated = table.Column<bool>(type: "bit", nullable: false),
                    ForceUpdateRequired = table.Column<bool>(type: "bit", nullable: false),
                    ReleasedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DeprecatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PluginVersions", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "RefreshTokens",
                schema: "dbo",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DeviceId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ApiKeyId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    TokenHash = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    IssuedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ExpiresAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    RevokedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ReplacedByTokenHash = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RefreshTokens", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "SecurityEvents",
                schema: "dbo",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EventType = table.Column<int>(type: "int", nullable: false),
                    Severity = table.Column<int>(type: "int", nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    DeviceId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ApiKeyId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    PlaybackTokenId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    FailedRequestId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Status = table.Column<int>(type: "int", nullable: false),
                    Description = table.Column<string>(type: "nvarchar(2048)", maxLength: 2048, nullable: false),
                    MetadataJson = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    DetectedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ResolvedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SecurityEvents", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Sites",
                schema: "dbo",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SiteKey = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    SiteUrlHash = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    DisplayName = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    Status = table.Column<int>(type: "int", nullable: false),
                    RegisteredAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    LastSeenAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    DeletedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Sites", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Users",
                schema: "dbo",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SiteId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    WordPressUserId = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    WooCommerceCustomerId = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true),
                    EmailHash = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    DisplayName = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    UserType = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    LastSeenAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    DeletedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Users", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "VideoSources",
                schema: "dbo",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ProviderKey = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    SourceReferenceEncrypted = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    SourceHash = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    ContentType = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    DurationSeconds = table.Column<long>(type: "bigint", nullable: true),
                    SizeBytes = table.Column<long>(type: "bigint", nullable: true),
                    EncryptionMode = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    StorageRegion = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    SourceStatus = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ArchivedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VideoSources", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ApiKeys_ClientType",
                schema: "dbo",
                table: "ApiKeys",
                column: "ClientType");

            migrationBuilder.CreateIndex(
                name: "IX_ApiKeys_ExpiresAt",
                schema: "dbo",
                table: "ApiKeys",
                column: "ExpiresAt");

            migrationBuilder.CreateIndex(
                name: "IX_ApiKeys_LastUsedAt",
                schema: "dbo",
                table: "ApiKeys",
                column: "LastUsedAt");

            migrationBuilder.CreateIndex(
                name: "IX_ApiKeys_SiteId",
                schema: "dbo",
                table: "ApiKeys",
                column: "SiteId");

            migrationBuilder.CreateIndex(
                name: "IX_ApiKeys_SiteKey",
                schema: "dbo",
                table: "ApiKeys",
                column: "SiteKey");

            migrationBuilder.CreateIndex(
                name: "IX_ApiKeys_Status",
                schema: "dbo",
                table: "ApiKeys",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "UX_ApiKeys_KeyHash",
                schema: "dbo",
                table: "ApiKeys",
                column: "KeyHash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_ApiKeys_PublicKeyId",
                schema: "dbo",
                table: "ApiKeys",
                column: "PublicKeyId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ApplicationLogs_Category_OccurredAt",
                schema: "dbo",
                table: "ApplicationLogs",
                columns: new[] { "Category", "OccurredAt" });

            migrationBuilder.CreateIndex(
                name: "IX_ApplicationLogs_CorrelationId",
                schema: "dbo",
                table: "ApplicationLogs",
                column: "CorrelationId");

            migrationBuilder.CreateIndex(
                name: "IX_ApplicationLogs_DeviceId_OccurredAt",
                schema: "dbo",
                table: "ApplicationLogs",
                column: "DeviceId");

            migrationBuilder.CreateIndex(
                name: "IX_ApplicationLogs_EventType_OccurredAt",
                schema: "dbo",
                table: "ApplicationLogs",
                columns: new[] { "EventType", "OccurredAt" });

            migrationBuilder.CreateIndex(
                name: "IX_ApplicationLogs_PlaybackSessionId",
                schema: "dbo",
                table: "ApplicationLogs",
                column: "PlaybackSessionId");

            migrationBuilder.CreateIndex(
                name: "IX_ApplicationLogs_Severity_OccurredAt",
                schema: "dbo",
                table: "ApplicationLogs",
                columns: new[] { "Severity", "OccurredAt" });

            migrationBuilder.CreateIndex(
                name: "IX_ApplicationLogs_UserId_OccurredAt",
                schema: "dbo",
                table: "ApplicationLogs",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_AuditLogs_ApiKeyId",
                schema: "dbo",
                table: "AuditLogs",
                column: "ApiKeyId");

            migrationBuilder.CreateIndex(
                name: "IX_AuditLogs_CorrelationId",
                schema: "dbo",
                table: "AuditLogs",
                column: "CorrelationId");

            migrationBuilder.CreateIndex(
                name: "IX_AuditLogs_DeviceId_OccurredAt",
                schema: "dbo",
                table: "AuditLogs",
                column: "DeviceId");

            migrationBuilder.CreateIndex(
                name: "IX_AuditLogs_EventType_OccurredAt",
                schema: "dbo",
                table: "AuditLogs",
                columns: new[] { "EventType", "OccurredAt" });

            migrationBuilder.CreateIndex(
                name: "IX_AuditLogs_PlaybackSessionId",
                schema: "dbo",
                table: "AuditLogs",
                column: "PlaybackSessionId");

            migrationBuilder.CreateIndex(
                name: "IX_AuditLogs_PlaybackTokenId",
                schema: "dbo",
                table: "AuditLogs",
                column: "PlaybackTokenId");

            migrationBuilder.CreateIndex(
                name: "IX_AuditLogs_Severity_OccurredAt",
                schema: "dbo",
                table: "AuditLogs",
                column: "Severity");

            migrationBuilder.CreateIndex(
                name: "IX_AuditLogs_UserId_OccurredAt",
                schema: "dbo",
                table: "AuditLogs",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_Configurations_ConfigKey",
                schema: "dbo",
                table: "Configurations",
                column: "ConfigKey");

            migrationBuilder.CreateIndex(
                name: "IX_Configurations_IsActive",
                schema: "dbo",
                table: "Configurations",
                column: "IsActive");

            migrationBuilder.CreateIndex(
                name: "IX_Configurations_Scope",
                schema: "dbo",
                table: "Configurations",
                column: "Scope");

            migrationBuilder.CreateIndex(
                name: "IX_Configurations_SiteId",
                schema: "dbo",
                table: "Configurations",
                column: "SiteId");

            migrationBuilder.CreateIndex(
                name: "IX_Configurations_SiteKey",
                schema: "dbo",
                table: "Configurations",
                column: "SiteKey");

            migrationBuilder.CreateIndex(
                name: "UX_Configurations_Scope_SiteKey_ConfigKey",
                schema: "dbo",
                table: "Configurations",
                columns: new[] { "Scope", "SiteKey", "ConfigKey" },
                unique: true,
                filter: "[SiteKey] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Courses_CourseStatus",
                schema: "dbo",
                table: "Courses",
                column: "CourseStatus");

            migrationBuilder.CreateIndex(
                name: "IX_Courses_SiteId",
                schema: "dbo",
                table: "Courses",
                column: "SiteId");

            migrationBuilder.CreateIndex(
                name: "IX_Courses_TutorCourseId",
                schema: "dbo",
                table: "Courses",
                column: "TutorCourseId");

            migrationBuilder.CreateIndex(
                name: "UX_Courses_SiteId_TutorCourseId",
                schema: "dbo",
                table: "Courses",
                columns: new[] { "SiteId", "TutorCourseId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Devices_PlayerVersionId",
                schema: "dbo",
                table: "Devices",
                column: "PlayerVersionId");

            migrationBuilder.CreateIndex(
                name: "UX_Devices_ExternalDeviceIdHash",
                schema: "dbo",
                table: "Devices",
                column: "ExternalDeviceIdHash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_FailedRequests_ApiKeyId_OccurredAt",
                schema: "dbo",
                table: "FailedRequests",
                column: "ApiKeyId");

            migrationBuilder.CreateIndex(
                name: "IX_FailedRequests_ClientIpHash_OccurredAt",
                schema: "dbo",
                table: "FailedRequests",
                columns: new[] { "ClientIpHash", "OccurredAt" });

            migrationBuilder.CreateIndex(
                name: "IX_FailedRequests_CorrelationId",
                schema: "dbo",
                table: "FailedRequests",
                column: "CorrelationId");

            migrationBuilder.CreateIndex(
                name: "IX_FailedRequests_DeviceId_OccurredAt",
                schema: "dbo",
                table: "FailedRequests",
                column: "DeviceId");

            migrationBuilder.CreateIndex(
                name: "IX_FailedRequests_FailureCode_OccurredAt",
                schema: "dbo",
                table: "FailedRequests",
                column: "FailureCode");

            migrationBuilder.CreateIndex(
                name: "IX_FailedRequests_OccurredAt",
                schema: "dbo",
                table: "FailedRequests",
                column: "OccurredAt");

            migrationBuilder.CreateIndex(
                name: "IX_FailedRequests_StatusCode_OccurredAt",
                schema: "dbo",
                table: "FailedRequests",
                column: "StatusCode");

            migrationBuilder.CreateIndex(
                name: "IX_FailedRequests_UserId_OccurredAt",
                schema: "dbo",
                table: "FailedRequests",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_LessonMappings_CourseId",
                schema: "dbo",
                table: "LessonMappings",
                column: "CourseId");

            migrationBuilder.CreateIndex(
                name: "IX_LessonMappings_LessonId",
                schema: "dbo",
                table: "LessonMappings",
                column: "LessonId");

            migrationBuilder.CreateIndex(
                name: "IX_LessonMappings_MappingStatus",
                schema: "dbo",
                table: "LessonMappings",
                column: "MappingStatus");

            migrationBuilder.CreateIndex(
                name: "IX_LessonMappings_SiteId",
                schema: "dbo",
                table: "LessonMappings",
                column: "SiteId");

            migrationBuilder.CreateIndex(
                name: "IX_LessonMappings_SiteKey",
                schema: "dbo",
                table: "LessonMappings",
                column: "SiteKey");

            migrationBuilder.CreateIndex(
                name: "IX_LessonMappings_TutorCourseId",
                schema: "dbo",
                table: "LessonMappings",
                column: "TutorCourseId");

            migrationBuilder.CreateIndex(
                name: "IX_LessonMappings_TutorLessonId",
                schema: "dbo",
                table: "LessonMappings",
                column: "TutorLessonId");

            migrationBuilder.CreateIndex(
                name: "IX_LessonMappings_VideoSourceId",
                schema: "dbo",
                table: "LessonMappings",
                column: "VideoSourceId");

            migrationBuilder.CreateIndex(
                name: "UX_LessonMappings_SiteKey_TutorLessonId",
                schema: "dbo",
                table: "LessonMappings",
                columns: new[] { "SiteKey", "TutorLessonId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Lessons_CourseId",
                schema: "dbo",
                table: "Lessons",
                column: "CourseId");

            migrationBuilder.CreateIndex(
                name: "IX_Lessons_LessonStatus",
                schema: "dbo",
                table: "Lessons",
                column: "LessonStatus");

            migrationBuilder.CreateIndex(
                name: "IX_Lessons_SiteId",
                schema: "dbo",
                table: "Lessons",
                column: "SiteId");

            migrationBuilder.CreateIndex(
                name: "IX_Lessons_TutorCourseId",
                schema: "dbo",
                table: "Lessons",
                column: "TutorCourseId");

            migrationBuilder.CreateIndex(
                name: "IX_Lessons_TutorLessonId",
                schema: "dbo",
                table: "Lessons",
                column: "TutorLessonId");

            migrationBuilder.CreateIndex(
                name: "UX_Lessons_SiteId_TutorLessonId",
                schema: "dbo",
                table: "Lessons",
                columns: new[] { "SiteId", "TutorLessonId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PlaybackHeartbeats_PlaybackSessionId",
                schema: "dbo",
                table: "PlaybackHeartbeats",
                column: "PlaybackSessionId");

            migrationBuilder.CreateIndex(
                name: "IX_PlaybackSessions_DeviceId",
                schema: "dbo",
                table: "PlaybackSessions",
                column: "DeviceId");

            migrationBuilder.CreateIndex(
                name: "IX_PlaybackSessions_LastHeartbeatAt",
                schema: "dbo",
                table: "PlaybackSessions",
                column: "LastHeartbeatAt");

            migrationBuilder.CreateIndex(
                name: "IX_PlaybackSessions_UserId",
                schema: "dbo",
                table: "PlaybackSessions",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "UX_PlaybackSessions_PlaybackTokenId",
                schema: "dbo",
                table: "PlaybackSessions",
                column: "PlaybackTokenId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PlaybackTokens_CourseId_IssuedAt",
                schema: "dbo",
                table: "PlaybackTokens",
                column: "CourseId");

            migrationBuilder.CreateIndex(
                name: "IX_PlaybackTokens_DeviceId_IssuedAt",
                schema: "dbo",
                table: "PlaybackTokens",
                column: "DeviceId");

            migrationBuilder.CreateIndex(
                name: "IX_PlaybackTokens_LessonId_IssuedAt",
                schema: "dbo",
                table: "PlaybackTokens",
                column: "LessonId");

            migrationBuilder.CreateIndex(
                name: "IX_PlaybackTokens_LessonMappingId_IssuedAt",
                schema: "dbo",
                table: "PlaybackTokens",
                column: "LessonMappingId");

            migrationBuilder.CreateIndex(
                name: "IX_PlaybackTokens_SiteId_IssuedAt",
                schema: "dbo",
                table: "PlaybackTokens",
                column: "SiteId");

            migrationBuilder.CreateIndex(
                name: "IX_PlaybackTokens_TokenStatus_ExpiresAt",
                schema: "dbo",
                table: "PlaybackTokens",
                column: "TokenStatus");

            migrationBuilder.CreateIndex(
                name: "IX_PlaybackTokens_UserId_IssuedAt",
                schema: "dbo",
                table: "PlaybackTokens",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "UX_PlaybackTokens_TokenJtiHash",
                schema: "dbo",
                table: "PlaybackTokens",
                column: "TokenJtiHash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PlayerVersions_ForceUpdateRequired",
                schema: "dbo",
                table: "PlayerVersions",
                column: "ForceUpdateRequired");

            migrationBuilder.CreateIndex(
                name: "IX_PlayerVersions_IsSupported",
                schema: "dbo",
                table: "PlayerVersions",
                column: "IsSupported");

            migrationBuilder.CreateIndex(
                name: "IX_PlayerVersions_Platform",
                schema: "dbo",
                table: "PlayerVersions",
                column: "Platform");

            migrationBuilder.CreateIndex(
                name: "IX_PlayerVersions_ReleaseChannel",
                schema: "dbo",
                table: "PlayerVersions",
                column: "ReleaseChannel");

            migrationBuilder.CreateIndex(
                name: "UX_PlayerVersions_Platform_VersionNumber",
                schema: "dbo",
                table: "PlayerVersions",
                columns: new[] { "Platform", "VersionNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PluginVersions_ForceUpdateRequired",
                schema: "dbo",
                table: "PluginVersions",
                column: "ForceUpdateRequired");

            migrationBuilder.CreateIndex(
                name: "IX_PluginVersions_IsSupported",
                schema: "dbo",
                table: "PluginVersions",
                column: "IsSupported");

            migrationBuilder.CreateIndex(
                name: "IX_PluginVersions_ReleaseChannel",
                schema: "dbo",
                table: "PluginVersions",
                column: "ReleaseChannel");

            migrationBuilder.CreateIndex(
                name: "UX_PluginVersions_VersionNumber",
                schema: "dbo",
                table: "PluginVersions",
                column: "VersionNumber",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RefreshTokens_UserId",
                schema: "dbo",
                table: "RefreshTokens",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "UX_RefreshTokens_TokenHash",
                schema: "dbo",
                table: "RefreshTokens",
                column: "TokenHash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SecurityEvents_ApiKeyId_DetectedAt",
                schema: "dbo",
                table: "SecurityEvents",
                column: "ApiKeyId");

            migrationBuilder.CreateIndex(
                name: "IX_SecurityEvents_DeviceId_DetectedAt",
                schema: "dbo",
                table: "SecurityEvents",
                column: "DeviceId");

            migrationBuilder.CreateIndex(
                name: "IX_SecurityEvents_EventType_DetectedAt",
                schema: "dbo",
                table: "SecurityEvents",
                columns: new[] { "EventType", "DetectedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_SecurityEvents_FailedRequestId",
                schema: "dbo",
                table: "SecurityEvents",
                column: "FailedRequestId");

            migrationBuilder.CreateIndex(
                name: "IX_SecurityEvents_PlaybackTokenId",
                schema: "dbo",
                table: "SecurityEvents",
                column: "PlaybackTokenId");

            migrationBuilder.CreateIndex(
                name: "IX_SecurityEvents_Severity_DetectedAt",
                schema: "dbo",
                table: "SecurityEvents",
                columns: new[] { "Severity", "DetectedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_SecurityEvents_Status_DetectedAt",
                schema: "dbo",
                table: "SecurityEvents",
                columns: new[] { "Status", "DetectedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_SecurityEvents_UserId_DetectedAt",
                schema: "dbo",
                table: "SecurityEvents",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_Sites_LastSeenAt",
                schema: "dbo",
                table: "Sites",
                column: "LastSeenAt");

            migrationBuilder.CreateIndex(
                name: "IX_Sites_Status",
                schema: "dbo",
                table: "Sites",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "UX_Sites_SiteKey",
                schema: "dbo",
                table: "Sites",
                column: "SiteKey",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Users_LastSeenAt",
                schema: "dbo",
                table: "Users",
                column: "LastSeenAt");

            migrationBuilder.CreateIndex(
                name: "IX_Users_SiteId",
                schema: "dbo",
                table: "Users",
                column: "SiteId");

            migrationBuilder.CreateIndex(
                name: "IX_Users_Status",
                schema: "dbo",
                table: "Users",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_Users_WooCommerceCustomerId",
                schema: "dbo",
                table: "Users",
                column: "WooCommerceCustomerId");

            migrationBuilder.CreateIndex(
                name: "IX_Users_WordPressUserId",
                schema: "dbo",
                table: "Users",
                column: "WordPressUserId");

            migrationBuilder.CreateIndex(
                name: "UX_Users_SiteId_WordPressUserId",
                schema: "dbo",
                table: "Users",
                columns: new[] { "SiteId", "WordPressUserId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_VideoSources_CreatedAt",
                schema: "dbo",
                table: "VideoSources",
                column: "CreatedAt");

            migrationBuilder.CreateIndex(
                name: "IX_VideoSources_ProviderKey",
                schema: "dbo",
                table: "VideoSources",
                column: "ProviderKey");

            migrationBuilder.CreateIndex(
                name: "IX_VideoSources_SourceHash",
                schema: "dbo",
                table: "VideoSources",
                column: "SourceHash");

            migrationBuilder.CreateIndex(
                name: "IX_VideoSources_SourceStatus",
                schema: "dbo",
                table: "VideoSources",
                column: "SourceStatus");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ApiKeys",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "ApplicationLogs",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "AuditLogs",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "Configurations",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "Courses",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "Devices",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "FailedRequests",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "LessonMappings",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "Lessons",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "PlaybackHeartbeats",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "PlaybackSessions",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "PlaybackTokens",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "PlayerVersions",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "PluginVersions",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "RefreshTokens",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "SecurityEvents",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "Sites",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "Users",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "VideoSources",
                schema: "dbo");
        }
    }
}
