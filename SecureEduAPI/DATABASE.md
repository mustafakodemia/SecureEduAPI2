# SecureEdu API Database Specification

## 1. Database Overview

The SecureEdu API database is the official SQL Server persistence model for playback authorization, device tracking, token lifecycle management, lesson-to-video-source mapping, audit logging, API client access, operational configuration, security monitoring, and version compatibility.

This database belongs to the SecureEdu API only. WordPress, Tutor LMS Pro, WooCommerce, Elementor, and the SecureEdu Connector plugin must not directly access this database. The plugin continues to know only lesson identity and authorization context. Real video source data is resolved only by the SecureEdu API after authentication, authorization, JWT validation, and replay checks.

SQL Server is the required database platform for the SecureEdu API.

Core database responsibilities:

- Store API-known user references mapped from WordPress users.
- Track registered or observed Desktop Player devices.
- Store playback sessions and token lifecycle metadata.
- Support refresh-token based API workflows only when an approved runtime authentication feature explicitly enables them.
- Map external Tutor LMS lesson IDs to API-controlled video source records.
- Store protected video source references used only by the API.
- Record audit, failed request, and security events.
- Manage API keys for trusted system-to-system access.
- Store operational configuration.
- Track supported Desktop Player and WordPress plugin versions.

Database security invariants:

- The WordPress plugin database must never store real video URLs.
- The SecureEdu API database is the only persistence layer allowed to store protected video source references.
- JWT raw values must not be stored.
- Secrets, refresh tokens, and API keys must be stored only as strong hashes or encrypted secret material according to the owning field's sensitivity.
- Audit records must provide traceability without logging JWTs, Authorization headers, full protocol URLs, or real video source URLs.

## 2. Naming Convention

Table names use PascalCase plural nouns.

Column names use PascalCase.

Primary keys use the table singular name plus `Id`, such as `UserId`, `DeviceId`, and `PlaybackSessionId`.

Foreign keys use the referenced table singular name plus `Id`.

Date and time columns use UTC and end with `At`, such as `CreatedAt`, `ExpiresAt`, and `RevokedAt`.

Boolean columns begin with `Is`, `Has`, or `Requires`.

Status columns use clear workflow names such as `Status`, `TokenStatus`, `SessionStatus`, or `Severity`.

External identifiers include the source system in the name:

- `WordPressUserId`
- `TutorLessonId`
- `TutorCourseId`
- `WooCommerceCustomerId`
- `ExternalDeviceId`

Hash columns end with `Hash`.

Encrypted columns end with `Encrypted`.

Indexes should use this naming pattern:

- `IX_TableName_ColumnName`
- `IX_TableName_ColumnA_ColumnB`

Unique constraints should use this naming pattern:

- `UX_TableName_ColumnName`
- `UX_TableName_ColumnA_ColumnB`

Foreign keys should use this naming pattern:

- `FK_SourceTable_TargetTable_TargetId`

## 3. Tables

### Users

**Purpose**

Stores API-side user references for students, administrators, support users, and system actors that interact with playback or operational API workflows. This table does not replace WordPress users. It stores the API's normalized identity reference for authorization, logging, token, and session relationships.

**Why This Table Exists**

Playback sessions, tokens, devices, audit logs, and security events need a stable API-side user key even when the source identity comes from WordPress. This avoids coupling all API records directly to WordPress internals while preserving traceability.

**Columns**

| Column | Purpose |
| --- | --- |
| UserId | Primary API user identifier. |
| WordPressUserId | External WordPress user ID when the user originates from WordPress. |
| WooCommerceCustomerId | Optional WooCommerce customer reference. |
| EmailHash | Hashed email for lookup or correlation without storing plaintext where not required. |
| DisplayName | Optional safe display name for admin support views. |
| UserType | Student, Admin, Support, System, or other approved type. |
| Status | Active, Suspended, Deleted, or Pending. |
| LastSeenAt | Last observed API interaction time. |
| CreatedAt | UTC creation timestamp. |
| UpdatedAt | UTC update timestamp. |
| DeletedAt | Optional soft-delete timestamp. |

**Primary Key**

- `UserId`

**Foreign Keys**

- None required.

**Indexes**

- `IX_Users_WordPressUserId`
- `IX_Users_WooCommerceCustomerId`
- `IX_Users_Status`
- `IX_Users_LastSeenAt`

**Unique Constraints**

- `UX_Users_WordPressUserId` when `WordPressUserId` is present.

**Relationships**

- One `User` may have many `Devices`.
- One `User` may have many `PlaybackSessions`.
- One `User` may have many `PlaybackTokens`.
- One `User` may have many `RefreshTokens`.
- One `User` may be referenced by many `AuditLogs`, `FailedRequests`, and `SecurityEvents`.

### Devices

**Purpose**

Tracks Desktop Player device identity and trust state. Device records support playback policy, suspicious activity detection, session correlation, and optional device limits.

**Why This Table Exists**

Secure playback is not only user-based. The API must understand which Desktop Player installation or machine is requesting playback, whether it is trusted, blocked, outdated, or behaving suspiciously.

**Columns**

| Column | Purpose |
| --- | --- |
| DeviceId | Primary device identifier. |
| UserId | Optional user currently associated with the device. |
| ExternalDeviceIdHash | Hash of the Desktop Player supplied device identifier. |
| DeviceFingerprintHash | Hash of stable device fingerprint attributes. |
| DeviceName | Optional player-reported device label. |
| Platform | Windows, macOS, Linux, or other supported platform. |
| PlayerVersionId | Last known Desktop Player version. |
| TrustStatus | Unknown, Trusted, Limited, Blocked, or Revoked. |
| FirstSeenAt | First observed API request time. |
| LastSeenAt | Last observed API request time. |
| BlockedAt | Optional timestamp when the device was blocked. |
| BlockReason | Optional safe reason for blocking. |
| CreatedAt | UTC creation timestamp. |
| UpdatedAt | UTC update timestamp. |

**Primary Key**

- `DeviceId`

**Foreign Keys**

- `UserId` references `Users.UserId`.
- `PlayerVersionId` references `PlayerVersions.PlayerVersionId`.

**Indexes**

- `IX_Devices_UserId`
- `IX_Devices_ExternalDeviceIdHash`
- `IX_Devices_DeviceFingerprintHash`
- `IX_Devices_TrustStatus`
- `IX_Devices_LastSeenAt`

**Unique Constraints**

- `UX_Devices_ExternalDeviceIdHash`

**Relationships**

- One `User` may have many `Devices`.
- One `PlayerVersion` may be associated with many `Devices`.
- One `Device` may have many `PlaybackSessions`.
- One `Device` may have many `RefreshTokens`.
- One `Device` may be referenced by many `SecurityEvents`.

### PlaybackSessions

**Purpose**

Stores the lifecycle of an authorized Desktop Player playback session.

**Why This Table Exists**

A playback token is a launch authorization. A playback session is the runtime activity that follows. Separating them allows replay detection, session lifecycle tracking, concurrent playback policy, support diagnostics, and audit reporting.

**Columns**

| Column | Purpose |
| --- | --- |
| PlaybackSessionId | Primary playback session identifier. |
| PlaybackTokenId | Token that initialized the session. |
| UserId | User who started playback. |
| DeviceId | Device used for playback. |
| LessonMappingId | Lesson mapping being played. |
| VideoSourceId | Resolved video source. |
| SessionStatus | Initializing, Active, Paused, Completed, Expired, Revoked, or Failed. |
| StartedAt | UTC playback session start time. |
| LastHeartbeatAt | Last Desktop Player heartbeat time. |
| EndedAt | Optional session end time. |
| ClientIpHash | Hashed client IP for correlation. |
| UserAgentHash | Hashed user agent or player agent string. |
| CorrelationId | Request correlation identifier. |
| FailureReason | Safe failure reason when initialization fails. |
| CreatedAt | UTC creation timestamp. |
| UpdatedAt | UTC update timestamp. |

**Primary Key**

- `PlaybackSessionId`

**Foreign Keys**

- `PlaybackTokenId` references `PlaybackTokens.PlaybackTokenId`.
- `UserId` references `Users.UserId`.
- `DeviceId` references `Devices.DeviceId`.
- `LessonMappingId` references `LessonMappings.LessonMappingId`.
- `VideoSourceId` references `VideoSources.VideoSourceId`.

**Indexes**

- `IX_PlaybackSessions_UserId_StartedAt`
- `IX_PlaybackSessions_DeviceId_StartedAt`
- `IX_PlaybackSessions_LessonMappingId_StartedAt`
- `IX_PlaybackSessions_VideoSourceId`
- `IX_PlaybackSessions_SessionStatus`
- `IX_PlaybackSessions_LastHeartbeatAt`
- `IX_PlaybackSessions_CorrelationId`

**Unique Constraints**

- `UX_PlaybackSessions_PlaybackTokenId` to ensure one consumed playback token initializes at most one playback session.

**Relationships**

- One `PlaybackToken` initializes zero or one `PlaybackSession`.
- One `User` may have many `PlaybackSessions`.
- One `Device` may have many `PlaybackSessions`.
- One `LessonMapping` may have many `PlaybackSessions`.
- One `VideoSource` may have many `PlaybackSessions`.

### PlaybackTokens

**Purpose**

Stores metadata for short-lived JWT playback launch tokens without storing the raw JWT.

**Why This Table Exists**

The API needs token lifecycle state for replay protection, revocation, support diagnostics, and audit trails. Storing only metadata and hashes gives traceability without preserving bearer credentials.

**Columns**

| Column | Purpose |
| --- | --- |
| PlaybackTokenId | Primary playback token record identifier. |
| TokenJtiHash | Hash of the JWT `jti` claim. |
| UserId | User the token was issued for. |
| DeviceId | Optional intended device, if known at issue time. |
| LessonMappingId | Lesson mapping the token authorizes. |
| Issuer | JWT issuer. |
| Audience | JWT audience. |
| TokenStatus | Issued, Consumed, Expired, Revoked, Rejected, or Failed. |
| IssuedAt | JWT issued-at timestamp. |
| NotBeforeAt | Optional not-before timestamp. |
| ExpiresAt | JWT expiration timestamp. |
| ConsumedAt | Timestamp when the token was successfully used. |
| RevokedAt | Optional revocation timestamp. |
| RevocationReason | Safe operational revocation reason. |
| IssuedByApiKeyId | Optional API key that requested issuance. |
| ClientIpHash | Hashed issuing request IP. |
| CorrelationId | Request correlation identifier. |
| CreatedAt | UTC creation timestamp. |
| UpdatedAt | UTC update timestamp. |

**Primary Key**

- `PlaybackTokenId`

**Foreign Keys**

- `UserId` references `Users.UserId`.
- `DeviceId` references `Devices.DeviceId`.
- `LessonMappingId` references `LessonMappings.LessonMappingId`.
- `IssuedByApiKeyId` references `ApiKeys.ApiKeyId`.

**Indexes**

- `IX_PlaybackTokens_UserId_IssuedAt`
- `IX_PlaybackTokens_LessonMappingId_IssuedAt`
- `IX_PlaybackTokens_TokenStatus_ExpiresAt`
- `IX_PlaybackTokens_ExpiresAt`
- `IX_PlaybackTokens_CorrelationId`

**Unique Constraints**

- `UX_PlaybackTokens_TokenJtiHash`

**Relationships**

- One `User` may have many `PlaybackTokens`.
- One `Device` may have many `PlaybackTokens`.
- One `LessonMapping` may have many `PlaybackTokens`.
- One `ApiKey` may issue many `PlaybackTokens`.
- One `PlaybackToken` may initialize zero or one `PlaybackSession`.

### RefreshTokens

**Purpose**

Stores hashed refresh-token records for long-lived API authentication flows where the Desktop Player or trusted clients need session renewal. Raw refresh tokens are never stored.

Refresh token workflows are optional and are not part of the required playback launch contract. The required Desktop Player launch contract remains `secureedu://play?token=JWT`, followed by API playback initialization.

**Why This Table Exists**

Playback JWTs must remain short-lived. Refresh tokens, when enabled, provide controlled renewal without extending playback JWT lifetime or storing reusable bearer credentials in plaintext.

**Columns**

| Column | Purpose |
| --- | --- |
| RefreshTokenId | Primary refresh token record identifier. |
| TokenHash | Strong hash of the refresh token. |
| UserId | User associated with the refresh token. |
| DeviceId | Device associated with the refresh token. |
| ApiKeyId | Optional API client associated with the token. |
| TokenStatus | Active, Rotated, Revoked, Expired, or Compromised. |
| IssuedAt | UTC issuance timestamp. |
| ExpiresAt | UTC expiration timestamp. |
| LastUsedAt | Last successful use timestamp. |
| RotatedFromRefreshTokenId | Optional previous refresh token in rotation chain. |
| RevokedAt | Optional revocation timestamp. |
| RevocationReason | Safe reason for revocation. |
| ClientIpHash | Hashed client IP at issuance or last use. |
| CreatedAt | UTC creation timestamp. |
| UpdatedAt | UTC update timestamp. |

**Primary Key**

- `RefreshTokenId`

**Foreign Keys**

- `UserId` references `Users.UserId`.
- `DeviceId` references `Devices.DeviceId`.
- `ApiKeyId` references `ApiKeys.ApiKeyId`.
- `RotatedFromRefreshTokenId` references `RefreshTokens.RefreshTokenId`.

**Indexes**

- `IX_RefreshTokens_UserId_TokenStatus`
- `IX_RefreshTokens_DeviceId_TokenStatus`
- `IX_RefreshTokens_ExpiresAt`
- `IX_RefreshTokens_LastUsedAt`

**Unique Constraints**

- `UX_RefreshTokens_TokenHash`

**Relationships**

- One `User` may have many `RefreshTokens`.
- One `Device` may have many `RefreshTokens`.
- One `ApiKey` may have many `RefreshTokens`.
- One `RefreshToken` may rotate from one prior `RefreshToken`.

### LessonMappings

**Purpose**

Maps external Tutor LMS lesson and course identifiers to API-controlled video source records and playback policy.

**Why This Table Exists**

The plugin only passes lesson identity. The API needs a trusted mapping from that lesson identity to protected source records without requiring WordPress to know the real video source.

**Columns**

| Column | Purpose |
| --- | --- |
| LessonMappingId | Primary lesson mapping identifier. |
| TutorLessonId | External Tutor LMS lesson identifier. |
| TutorCourseId | External Tutor LMS course identifier. |
| SiteKey | WordPress site or tenant key. |
| VideoSourceId | Current video source for the lesson. |
| MappingStatus | Active, Disabled, Archived, or Pending. |
| RequiresDeviceTrust | Whether playback requires a trusted device. |
| MaxConcurrentSessions | Optional concurrency policy for this lesson. |
| AvailableFromAt | Optional start availability timestamp. |
| AvailableUntilAt | Optional end availability timestamp. |
| CreatedAt | UTC creation timestamp. |
| UpdatedAt | UTC update timestamp. |
| ArchivedAt | Optional archive timestamp. |

**Primary Key**

- `LessonMappingId`

**Foreign Keys**

- `VideoSourceId` references `VideoSources.VideoSourceId`.

**Indexes**

- `IX_LessonMappings_TutorLessonId`
- `IX_LessonMappings_TutorCourseId`
- `IX_LessonMappings_SiteKey`
- `IX_LessonMappings_VideoSourceId`
- `IX_LessonMappings_MappingStatus`

**Unique Constraints**

- `UX_LessonMappings_SiteKey_TutorLessonId`

**Relationships**

- One `LessonMapping` references one current `VideoSource`.
- One `VideoSource` may be referenced by many `LessonMappings`.
- One `LessonMapping` may have many `PlaybackTokens`.
- One `LessonMapping` may have many `PlaybackSessions`.

### VideoSources

**Purpose**

Stores API-controlled protected video source references and provider metadata.

**Why This Table Exists**

The API must resolve lesson IDs to protected video source records. This table is the protected source catalog. It is not available to WordPress and must not expose source details to unauthorized clients.

**Columns**

| Column | Purpose |
| --- | --- |
| VideoSourceId | Primary video source identifier. |
| ProviderKey | Video provider or storage provider identifier. |
| SourceReferenceEncrypted | Encrypted provider-specific protected source reference. |
| SourceHash | Hash used for deduplication or integrity checks. |
| ContentType | MP4, HLS, DASH, or other approved source type. |
| DurationSeconds | Optional duration metadata. |
| SizeBytes | Optional file or object size metadata. |
| EncryptionMode | Provider or platform encryption mode. |
| StorageRegion | Optional storage region identifier. |
| SourceStatus | Active, Disabled, Archived, Processing, or Failed. |
| CreatedAt | UTC creation timestamp. |
| UpdatedAt | UTC update timestamp. |
| ArchivedAt | Optional archive timestamp. |

**Primary Key**

- `VideoSourceId`

**Foreign Keys**

- None required.

**Indexes**

- `IX_VideoSources_ProviderKey`
- `IX_VideoSources_SourceHash`
- `IX_VideoSources_SourceStatus`
- `IX_VideoSources_CreatedAt`

**Unique Constraints**

- Optional `UX_VideoSources_ProviderKey_SourceHash` when deduplication is required by provider.

**Relationships**

- One `VideoSource` may be referenced by many `LessonMappings`.
- One `VideoSource` may be referenced by many `PlaybackSessions`.

### AuditLogs

**Purpose**

Stores durable audit records for security-sensitive and business-critical API activity.

**Why This Table Exists**

SecureEdu must provide operational traceability for token issuance, playback validation, authorization decisions, source resolution, administrative changes, and suspicious activity without logging secrets.

**Columns**

| Column | Purpose |
| --- | --- |
| AuditLogId | Primary audit log identifier. |
| EventType | TokenIssued, TokenConsumed, PlaybackStarted, AccessDenied, SourceResolved, ConfigChanged, or other approved event. |
| UserId | Optional related user. |
| DeviceId | Optional related device. |
| PlaybackSessionId | Optional related playback session. |
| PlaybackTokenId | Optional related playback token. |
| ApiKeyId | Optional related API key. |
| Severity | Info, Warning, Error, Critical. |
| Message | Safe human-readable summary. |
| MetadataJson | Sanitized structured metadata without secrets. |
| ClientIpHash | Hashed client IP. |
| CorrelationId | Request correlation identifier. |
| OccurredAt | UTC event timestamp. |
| CreatedAt | UTC persistence timestamp. |

**Primary Key**

- `AuditLogId`

**Foreign Keys**

- `UserId` references `Users.UserId`.
- `DeviceId` references `Devices.DeviceId`.
- `PlaybackSessionId` references `PlaybackSessions.PlaybackSessionId`.
- `PlaybackTokenId` references `PlaybackTokens.PlaybackTokenId`.
- `ApiKeyId` references `ApiKeys.ApiKeyId`.

**Indexes**

- `IX_AuditLogs_EventType_OccurredAt`
- `IX_AuditLogs_UserId_OccurredAt`
- `IX_AuditLogs_DeviceId_OccurredAt`
- `IX_AuditLogs_PlaybackSessionId`
- `IX_AuditLogs_CorrelationId`
- `IX_AuditLogs_Severity_OccurredAt`

**Unique Constraints**

- None required.

**Relationships**

- Many `AuditLogs` may reference the same `User`, `Device`, `PlaybackSession`, `PlaybackToken`, or `ApiKey`.

### ApiKeys

**Purpose**

Stores trusted API client records for plugin-to-API and operational system-to-system access. Raw API keys are never stored.

**Why This Table Exists**

The SecureEdu Connector and trusted services need authenticated access to API endpoints such as token issuance, configuration checks, or health workflows. API keys provide revocable, scoped, auditable access.

**Columns**

| Column | Purpose |
| --- | --- |
| ApiKeyId | Primary API key identifier. |
| KeyHash | Strong hash of the API key secret. |
| PublicKeyId | Public identifier used to locate the key record. |
| Name | Safe display name. |
| ClientType | WordPressPlugin, AdminTool, InternalService, or other approved client type. |
| SiteKey | WordPress site or tenant key associated with this key. |
| Scopes | Approved scopes or permissions. |
| Status | Active, Suspended, Revoked, or Expired. |
| LastUsedAt | Last successful use timestamp. |
| ExpiresAt | Optional expiration timestamp. |
| RevokedAt | Optional revocation timestamp. |
| CreatedAt | UTC creation timestamp. |
| UpdatedAt | UTC update timestamp. |

**Primary Key**

- `ApiKeyId`

**Foreign Keys**

- None required.

**Indexes**

- `IX_ApiKeys_PublicKeyId`
- `IX_ApiKeys_SiteKey`
- `IX_ApiKeys_ClientType`
- `IX_ApiKeys_Status`
- `IX_ApiKeys_LastUsedAt`

**Unique Constraints**

- `UX_ApiKeys_KeyHash`
- `UX_ApiKeys_PublicKeyId`

**Relationships**

- One `ApiKey` may issue many `PlaybackTokens`.
- One `ApiKey` may be referenced by many `AuditLogs`, `FailedRequests`, `SecurityEvents`, and `RefreshTokens`.

### Configurations

**Purpose**

Stores API-controlled operational configuration that must be managed centrally and audited.

**Why This Table Exists**

Configuration such as token TTLs, replay windows, feature flags, compatibility policies, provider settings references, and security thresholds may need controlled runtime management without code changes.

**Columns**

| Column | Purpose |
| --- | --- |
| ConfigurationId | Primary configuration identifier. |
| ConfigKey | Unique configuration key. |
| ConfigValueEncrypted | Encrypted configuration value when sensitive. |
| ConfigValuePlain | Plain value only for non-sensitive configuration. |
| ValueType | String, Number, Boolean, Json, Duration, or SecretReference. |
| Scope | Global, Site, Provider, Security, Playback, or Versioning. |
| SiteKey | Optional tenant or WordPress site key. |
| IsSensitive | Indicates whether the value is sensitive. |
| IsActive | Indicates active configuration. |
| UpdatedByUserId | Optional user who last changed the configuration. |
| CreatedAt | UTC creation timestamp. |
| UpdatedAt | UTC update timestamp. |

**Primary Key**

- `ConfigurationId`

**Foreign Keys**

- `UpdatedByUserId` references `Users.UserId`.

**Indexes**

- `IX_Configurations_ConfigKey`
- `IX_Configurations_Scope`
- `IX_Configurations_SiteKey`
- `IX_Configurations_IsActive`

**Unique Constraints**

- `UX_Configurations_Scope_SiteKey_ConfigKey`

**Relationships**

- One `User` may update many `Configurations`.
- Configuration changes should produce `AuditLogs`.

### FailedRequests

**Purpose**

Stores failed API requests that matter for security, diagnostics, rate limiting, abuse detection, and operational support.

**Why This Table Exists**

Authentication failures, invalid token submissions, malformed playback requests, blocked devices, and policy denials need durable correlation without exposing sensitive request content.

**Columns**

| Column | Purpose |
| --- | --- |
| FailedRequestId | Primary failed request identifier. |
| UserId | Optional related user if known. |
| DeviceId | Optional related device if known. |
| ApiKeyId | Optional related API key if known. |
| Endpoint | API endpoint or route template. |
| HttpMethod | HTTP method. |
| StatusCode | HTTP response status code. |
| FailureCode | Stable internal failure code. |
| FailureReason | Safe failure summary. |
| ClientIpHash | Hashed client IP. |
| UserAgentHash | Hashed user agent or player agent string. |
| CorrelationId | Request correlation identifier. |
| OccurredAt | UTC failure timestamp. |
| CreatedAt | UTC persistence timestamp. |

**Primary Key**

- `FailedRequestId`

**Foreign Keys**

- `UserId` references `Users.UserId`.
- `DeviceId` references `Devices.DeviceId`.
- `ApiKeyId` references `ApiKeys.ApiKeyId`.

**Indexes**

- `IX_FailedRequests_OccurredAt`
- `IX_FailedRequests_ClientIpHash_OccurredAt`
- `IX_FailedRequests_UserId_OccurredAt`
- `IX_FailedRequests_DeviceId_OccurredAt`
- `IX_FailedRequests_StatusCode_OccurredAt`
- `IX_FailedRequests_FailureCode_OccurredAt`
- `IX_FailedRequests_CorrelationId`

**Unique Constraints**

- None required.

**Relationships**

- Many `FailedRequests` may reference the same `User`, `Device`, or `ApiKey`.
- High-risk failed request patterns may create `SecurityEvents`.

### SecurityEvents

**Purpose**

Stores security-significant events and detections that may require alerting, investigation, or automated response.

**Why This Table Exists**

Audit logs record what happened. Security events record that something may be risky, malicious, anomalous, or policy-breaking. This separation supports security operations without overloading normal audit records.

**Columns**

| Column | Purpose |
| --- | --- |
| SecurityEventId | Primary security event identifier. |
| EventType | ReplayDetected, TokenTampered, DeviceBlocked, RateLimitExceeded, ApiKeyAbuse, SuspiciousGeo, or other approved type. |
| Severity | Low, Medium, High, Critical. |
| UserId | Optional related user. |
| DeviceId | Optional related device. |
| ApiKeyId | Optional related API key. |
| PlaybackTokenId | Optional related playback token. |
| FailedRequestId | Optional related failed request. |
| Status | Open, Investigating, Resolved, Dismissed. |
| Description | Safe event description. |
| MetadataJson | Sanitized structured metadata without secrets. |
| DetectedAt | UTC detection timestamp. |
| ResolvedAt | Optional resolution timestamp. |
| CreatedAt | UTC creation timestamp. |
| UpdatedAt | UTC update timestamp. |

**Primary Key**

- `SecurityEventId`

**Foreign Keys**

- `UserId` references `Users.UserId`.
- `DeviceId` references `Devices.DeviceId`.
- `ApiKeyId` references `ApiKeys.ApiKeyId`.
- `PlaybackTokenId` references `PlaybackTokens.PlaybackTokenId`.
- `FailedRequestId` references `FailedRequests.FailedRequestId`.

**Indexes**

- `IX_SecurityEvents_EventType_DetectedAt`
- `IX_SecurityEvents_Severity_DetectedAt`
- `IX_SecurityEvents_Status_DetectedAt`
- `IX_SecurityEvents_UserId_DetectedAt`
- `IX_SecurityEvents_DeviceId_DetectedAt`
- `IX_SecurityEvents_ApiKeyId_DetectedAt`

**Unique Constraints**

- None required.

**Relationships**

- Many `SecurityEvents` may reference the same `User`, `Device`, `ApiKey`, `PlaybackToken`, or `FailedRequest`.

### PlayerVersions

**Purpose**

Stores Desktop Player version compatibility and release policy metadata.

**Why This Table Exists**

The API must be able to reject, warn, allow, or restrict Desktop Player versions without changing the player contract or requiring database-free hardcoding.

**Columns**

| Column | Purpose |
| --- | --- |
| PlayerVersionId | Primary player version identifier. |
| VersionNumber | Semantic or approved version string. |
| Platform | Windows, macOS, Linux, or cross-platform. |
| ReleaseChannel | Stable, Beta, Internal, Deprecated. |
| MinimumApiVersion | Minimum compatible API version. |
| IsSupported | Indicates whether playback is allowed. |
| IsDeprecated | Indicates whether update warnings are required. |
| ForceUpdateRequired | Indicates whether playback should be blocked until update. |
| ReleasedAt | Optional release timestamp. |
| DeprecatedAt | Optional deprecation timestamp. |
| CreatedAt | UTC creation timestamp. |
| UpdatedAt | UTC update timestamp. |

**Primary Key**

- `PlayerVersionId`

**Foreign Keys**

- None required.

**Indexes**

- `IX_PlayerVersions_Platform`
- `IX_PlayerVersions_ReleaseChannel`
- `IX_PlayerVersions_IsSupported`
- `IX_PlayerVersions_ForceUpdateRequired`

**Unique Constraints**

- `UX_PlayerVersions_Platform_VersionNumber`

**Relationships**

- One `PlayerVersion` may be referenced by many `Devices`.

### PluginVersions

**Purpose**

Stores SecureEdu Connector plugin version compatibility and release policy metadata.

**Why This Table Exists**

The API must be able to identify outdated, incompatible, vulnerable, or unsupported plugin versions requesting token issuance or configuration checks.

**Columns**

| Column | Purpose |
| --- | --- |
| PluginVersionId | Primary plugin version identifier. |
| VersionNumber | Semantic or approved version string. |
| WordPressMinimumVersion | Minimum supported WordPress version. |
| PhpMinimumVersion | Minimum supported PHP version. |
| TutorLmsMinimumVersion | Minimum supported Tutor LMS version. |
| WooCommerceMinimumVersion | Minimum supported WooCommerce version. |
| ReleaseChannel | Stable, Beta, Internal, Deprecated. |
| IsSupported | Indicates whether API interaction is allowed. |
| IsDeprecated | Indicates whether admin warnings are required. |
| ForceUpdateRequired | Indicates whether API requests should be blocked until update. |
| ReleasedAt | Optional release timestamp. |
| DeprecatedAt | Optional deprecation timestamp. |
| CreatedAt | UTC creation timestamp. |
| UpdatedAt | UTC update timestamp. |

**Primary Key**

- `PluginVersionId`

**Foreign Keys**

- None required.

**Indexes**

- `IX_PluginVersions_VersionNumber`
- `IX_PluginVersions_ReleaseChannel`
- `IX_PluginVersions_IsSupported`
- `IX_PluginVersions_ForceUpdateRequired`

**Unique Constraints**

- `UX_PluginVersions_VersionNumber`

**Relationships**

- `ApiKeys` may be operationally associated with plugin versions through request metadata and audit records.
- Failed or blocked plugin-version checks should create `FailedRequests`, `AuditLogs`, or `SecurityEvents` as appropriate.

## 4. Entity Relationship Diagram

```mermaid
erDiagram
    Users ||--o{ Devices : owns
    Users ||--o{ PlaybackTokens : receives
    Users ||--o{ PlaybackSessions : starts
    Users ||--o{ RefreshTokens : holds
    Users ||--o{ AuditLogs : referenced_by
    Users ||--o{ FailedRequests : referenced_by
    Users ||--o{ SecurityEvents : referenced_by
    Users ||--o{ Configurations : updates

    PlayerVersions ||--o{ Devices : reported_by

    Devices ||--o{ PlaybackTokens : receives
    Devices ||--o{ PlaybackSessions : plays
    Devices ||--o{ RefreshTokens : holds
    Devices ||--o{ AuditLogs : referenced_by
    Devices ||--o{ FailedRequests : referenced_by
    Devices ||--o{ SecurityEvents : referenced_by

    VideoSources ||--o{ LessonMappings : mapped_from
    VideoSources ||--o{ PlaybackSessions : resolved_for

    LessonMappings ||--o{ PlaybackTokens : authorizes
    LessonMappings ||--o{ PlaybackSessions : played_as

    ApiKeys ||--o{ PlaybackTokens : issues
    ApiKeys ||--o{ RefreshTokens : scopes
    ApiKeys ||--o{ AuditLogs : referenced_by
    ApiKeys ||--o{ FailedRequests : referenced_by
    ApiKeys ||--o{ SecurityEvents : referenced_by

    PlaybackTokens ||--o| PlaybackSessions : initializes
    PlaybackTokens ||--o{ AuditLogs : referenced_by
    PlaybackTokens ||--o{ SecurityEvents : referenced_by

    FailedRequests ||--o{ SecurityEvents : escalates_to

    Users {
        guid UserId PK
        string WordPressUserId UK
        string Status
    }

    Devices {
        guid DeviceId PK
        guid UserId FK
        guid PlayerVersionId FK
        string TrustStatus
    }

    PlaybackSessions {
        guid PlaybackSessionId PK
        guid PlaybackTokenId FK_UK
        guid UserId FK
        guid DeviceId FK
        guid LessonMappingId FK
        guid VideoSourceId FK
        string SessionStatus
    }

    PlaybackTokens {
        guid PlaybackTokenId PK
        string TokenJtiHash UK
        guid UserId FK
        guid DeviceId FK
        guid LessonMappingId FK
        guid IssuedByApiKeyId FK
        string TokenStatus
    }

    RefreshTokens {
        guid RefreshTokenId PK
        string TokenHash UK
        guid UserId FK
        guid DeviceId FK
        guid ApiKeyId FK
        guid RotatedFromRefreshTokenId FK
    }

    LessonMappings {
        guid LessonMappingId PK
        string SiteKey
        string TutorLessonId
        string TutorCourseId
        guid VideoSourceId FK
    }

    VideoSources {
        guid VideoSourceId PK
        string ProviderKey
        string SourceReferenceEncrypted
        string SourceStatus
    }

    AuditLogs {
        guid AuditLogId PK
        string EventType
        guid UserId FK
        guid DeviceId FK
        guid PlaybackSessionId FK
        guid PlaybackTokenId FK
        guid ApiKeyId FK
    }

    ApiKeys {
        guid ApiKeyId PK
        string PublicKeyId UK
        string KeyHash UK
        string Status
    }

    Configurations {
        guid ConfigurationId PK
        string ConfigKey
        string Scope
        string SiteKey
        guid UpdatedByUserId FK
    }

    FailedRequests {
        guid FailedRequestId PK
        guid UserId FK
        guid DeviceId FK
        guid ApiKeyId FK
        string FailureCode
    }

    SecurityEvents {
        guid SecurityEventId PK
        string EventType
        guid UserId FK
        guid DeviceId FK
        guid ApiKeyId FK
        guid PlaybackTokenId FK
        guid FailedRequestId FK
    }

    PlayerVersions {
        guid PlayerVersionId PK
        string VersionNumber
        string Platform
    }

    PluginVersions {
        guid PluginVersionId PK
        string VersionNumber
    }
```

## 5. Replay Protection

Replay protection prevents a captured playback JWT from being reused to start additional playback sessions.

Replay protection works through the `PlaybackTokens.TokenJtiHash`, `PlaybackTokens.TokenStatus`, and `PlaybackSessions.PlaybackTokenId` fields.

Required behavior:

- Every playback JWT must include a unique `jti` claim.
- The raw `jti` is hashed before persistence.
- `PlaybackTokens.TokenJtiHash` must be unique.
- A token starts in `Issued` status.
- When the Desktop Player submits the JWT, the API validates signature, issuer, audience, expiry, not-before, and claims.
- The API looks up the hashed `jti`.
- If the token is already `Consumed`, `Revoked`, `Expired`, `Rejected`, or `Failed`, the request is rejected.
- If the token is valid and unused, the API atomically changes status to `Consumed` and creates one `PlaybackSession`.
- `PlaybackSessions.PlaybackTokenId` is unique, ensuring one token can initialize at most one session.
- Reuse attempts must create `SecurityEvents` with type `ReplayDetected` and an `AuditLogs` record.

For horizontally scaled API nodes, replay checks must be atomic at the database level and may be accelerated by a shared cache. The database remains the source of truth.

## 6. JWT Storage Strategy

Raw JWTs must never be stored.

The database stores only token metadata:

- Hashed `jti` in `PlaybackTokens.TokenJtiHash`.
- Issuer and audience.
- User, device, lesson mapping, and issuing API key references.
- Issued, expiry, consumed, and revoked timestamps.
- Token lifecycle status.
- Safe correlation metadata.

Benefits:

- A database leak does not expose valid bearer tokens.
- Replay detection remains possible.
- Support teams can investigate token lifecycle without seeing secrets.
- Revocation and denylisting are supported through token status.

Refresh tokens follow a stricter strategy:

- Raw refresh tokens are never stored.
- `RefreshTokens.TokenHash` stores a strong hash.
- Refresh token rotation is recorded through `RotatedFromRefreshTokenId`.
- Reuse of a rotated or revoked refresh token must create a `SecurityEvents` record.

API keys follow the same principle:

- Raw API keys are shown only once at creation.
- `ApiKeys.KeyHash` stores the strong hash.
- `ApiKeys.PublicKeyId` identifies the key record without revealing the secret.

## 7. Audit Strategy

Audit logging must be durable, queryable, and safe.

Events that must be audited:

- Playback token issued.
- Playback token denied.
- Playback token consumed.
- Playback token replay attempted.
- Playback session started.
- Playback session ended, expired, revoked, or failed.
- Video source resolved.
- Access denied by authorization policy.
- API key created, suspended, revoked, or used.
- Configuration changed.
- Device trusted, limited, blocked, or revoked.
- Unsupported player or plugin version detected.

Audit safety rules:

- Do not log raw JWTs.
- Do not log refresh tokens.
- Do not log API key secrets.
- Do not log Authorization headers.
- Do not log full `secureedu://play?token=JWT` URLs.
- Do not log real video URLs in audit metadata.
- Use hashes for IPs, user agents, and other sensitive correlation values.
- Use `CorrelationId` across `AuditLogs`, `FailedRequests`, `PlaybackTokens`, and `PlaybackSessions`.

`AuditLogs` records normal security-relevant history. `SecurityEvents` records high-risk or suspicious events that may require investigation or alerting.

## 8. Indexing Strategy

Indexes must support the highest-frequency API paths:

- Token validation and replay checks.
- Playback session lookup and heartbeat updates.
- Lesson mapping lookup by site and Tutor LMS lesson ID.
- Device trust checks.
- API key authentication.
- Audit and security investigation queries.
- Failed request aggregation for rate limiting and abuse detection.

Critical indexes:

- `UX_PlaybackTokens_TokenJtiHash` for replay protection.
- `UX_PlaybackSessions_PlaybackTokenId` for one-session-per-token enforcement.
- `UX_LessonMappings_SiteKey_TutorLessonId` for lesson source resolution.
- `UX_ApiKeys_PublicKeyId` and `UX_ApiKeys_KeyHash` for API key authentication.
- `IX_PlaybackTokens_TokenStatus_ExpiresAt` for cleanup and lifecycle transitions.
- `IX_PlaybackSessions_UserId_StartedAt` for user playback history.
- `IX_PlaybackSessions_DeviceId_StartedAt` for device investigation.
- `IX_FailedRequests_ClientIpHash_OccurredAt` for abuse detection.
- `IX_SecurityEvents_Severity_DetectedAt` for alert queues.
- `IX_AuditLogs_EventType_OccurredAt` for audit review.

Index design rules:

- Prefer narrow indexes for high-write tables.
- Avoid indexing sensitive encrypted value columns directly.
- Use hashes for lookups involving secrets or sensitive identifiers.
- Partition or archive high-volume logs before indexes become operationally expensive.
- Review index usage after production telemetry is available.

## 9. Scaling Strategy

The database must support horizontal API scaling while preserving token correctness.

Scaling principles:

- API nodes are stateless.
- SQL Server is the source of truth for token consumption and session creation.
- Replay protection changes must be atomic.
- Shared cache may speed up revocation, replay, and configuration reads, but must not replace database correctness.
- Audit and security event writes may be queued when appropriate, but security-critical token state transitions must remain strongly consistent.

High-volume table strategy:

- `AuditLogs`, `FailedRequests`, and `SecurityEvents` should support time-based retention, archiving, or partitioning.
- `PlaybackSessions` should support date-based query patterns.
- `PlaybackTokens` should be cleaned or archived after operational retention periods expire.
- `RefreshTokens` should retain revoked and rotated records long enough to detect reuse.

Multi-tenant strategy:

- Use `SiteKey` on `LessonMappings`, `ApiKeys`, and scoped `Configurations`.
- Add tenant-aware indexes where query volume requires it.
- Keep tenant boundaries explicit in application authorization rules.

Read scaling:

- Configuration and version compatibility records may be cached.
- Lesson mapping reads may be cached inside API-controlled infrastructure.
- Audit analytics may use replicas or exported reporting stores.

Write scaling:

- Token consumption must remain conflict-safe.
- Session heartbeat writes should be bounded and throttled.
- Log ingestion should be buffered if volume grows.

## 10. Future Migration Strategy

Database migrations must be versioned, reversible where practical, and compatible with rolling API deployments.

Migration rules:

- Use additive changes before destructive changes.
- Avoid breaking existing API versions.
- Keep old columns during transition windows when deployments are rolling.
- Backfill data through controlled migration jobs.
- Validate migration impact on high-volume tables before production execution.
- Never expose or move real video source data outside API-controlled storage during migrations.
- Secrets and encrypted fields must remain protected during migration and backup operations.

Recommended migration phases:

- Add new tables, columns, indexes, or constraints in a backward-compatible migration.
- Deploy API code that can read old and new shapes.
- Backfill required data.
- Switch writes to the new shape.
- Verify operational metrics and audit results.
- Remove deprecated schema only after all active versions no longer depend on it.

Versioning strategy:

- Track API deployment versions separately from database migration versions.
- Maintain compatibility with supported Desktop Player versions in `PlayerVersions`.
- Maintain compatibility with supported WordPress plugin versions in `PluginVersions`.
- Use `Configurations` for controlled feature activation during migrations.

Backup and recovery:

- SQL Server backups must protect encrypted and sensitive database content.
- Recovery procedures must preserve token replay state where operationally necessary.
- Restores into non-production environments must scrub or re-encrypt sensitive fields.
- Audit and security event retention must satisfy commercial, operational, and compliance requirements.
