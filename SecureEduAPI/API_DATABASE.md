# SecureEdu API Database Specification

Version: 1.0.0

Status: SQL Server Database Specification

Source Documents:

- PROJECT_RULES.md
- SYSTEM_ARCHITECTURE.md
- DATABASE.md
- REST_API.md
- PLUGIN_SPEC.md
- IMPLEMENTATION_PLAN.md
- CODE_GENERATION_RULES.md
- SECURITY.md
- API_PROJECT_RULES.md
- API_ARCHITECTURE.md

---

## 1. Purpose

This document defines the SQL Server database specification for SecureEdu API.

The database belongs only to SecureEdu API. WordPress, Tutor LMS Pro, WooCommerce, Elementor, the SecureEdu Connector plugin, and the Desktop Player must not directly access this database.

The database supports:

- Launch Token lifecycle.
- Playback Session lifecycle.
- Device registration and validation.
- Lesson and course references.
- Lesson-to-video-source mapping.
- Protected video source storage.
- API key authentication.
- Configuration.
- Audit logs.
- Security events.
- Failed requests.
- Operational logs.
- Plugin and Desktop Player version compatibility.

The database must preserve the existing SecureEdu Connector plugin contract. The plugin sends lesson identity and entitlement context only. It never sends or receives real video URLs.

---

## 2. Database Principles

SQL Server is the required database platform.

Entity Framework Core is the required persistence technology for the API implementation.

The database must support the fixed workflow:

```text
Plugin requests Launch Token
API stores Launch Token metadata
Plugin launches secureedu://play?token=JWT
Desktop Player submits Launch Token
API validates and consumes Launch Token
API creates Playback Session
API resolves Lesson ID to protected source internally
API returns player-safe Playback Descriptor
```

Security invariants:

- Raw JWT values must never be stored.
- Raw API keys must never be stored.
- Raw refresh tokens must never be stored.
- Authorization headers must never be stored.
- Full `secureedu://play?token=JWT` URLs must never be stored.
- Real video URLs must never be stored outside API-controlled protected source fields.
- Protected source references must never be exposed to WordPress or unauthorized clients.
- Token `jti` values must be stored only as hashes.
- Device identifiers and fingerprints must be stored as hashes.
- Client IP and user agent values used for correlation should be stored as hashes.
- Audit and security records must be useful without containing secrets.

---

## 3. Naming Conventions

Table names use PascalCase plural nouns.

Column names use PascalCase.

Primary keys use the table singular name plus `Id`.

Foreign keys use the referenced table singular name plus `Id`.

Date and time columns use UTC and end with `At`.

Boolean columns begin with `Is`, `Has`, or `Requires`.

Hash columns end with `Hash`.

Encrypted columns end with `Encrypted`.

Status columns use explicit workflow names such as `TokenStatus`, `SessionStatus`, `MappingStatus`, `TrustStatus`, or `Severity`.

External identifiers include their source system:

- `WordPressUserId`
- `TutorCourseId`
- `TutorLessonId`
- `WooCommerceCustomerId`
- `ExternalDeviceIdHash`

Index naming pattern:

- `IX_TableName_ColumnName`
- `IX_TableName_ColumnA_ColumnB`

Unique constraint naming pattern:

- `UX_TableName_ColumnName`
- `UX_TableName_ColumnA_ColumnB`

Foreign key naming pattern:

- `FK_SourceTable_TargetTable_TargetId`

---

## 4. Entity Relationship Diagram

```mermaid
erDiagram
    Sites ||--o{ Users : scopes
    Sites ||--o{ Courses : owns
    Sites ||--o{ Lessons : owns
    Sites ||--o{ ApiKeys : authenticates
    Sites ||--o{ Configurations : configures

    Users ||--o{ Devices : owns
    Users ||--o{ PlaybackTokens : receives
    Users ||--o{ PlaybackSessions : starts
    Users ||--o{ RefreshTokens : holds
    Users ||--o{ AuditLogs : referenced_by
    Users ||--o{ FailedRequests : referenced_by
    Users ||--o{ SecurityEvents : referenced_by
    Users ||--o{ ApplicationLogs : referenced_by
    Users ||--o{ Configurations : updates

    Courses ||--o{ Lessons : contains
    Courses ||--o{ LessonMappings : scopes

    Lessons ||--o{ LessonMappings : maps
    Lessons ||--o{ PlaybackTokens : authorizes
    Lessons ||--o{ PlaybackSessions : played

    VideoSources ||--o{ LessonMappings : source_for
    VideoSources ||--o{ PlaybackSessions : resolved_for

    LessonMappings ||--o{ PlaybackTokens : authorizes
    LessonMappings ||--o{ PlaybackSessions : played_as

    ApiKeys ||--o{ PlaybackTokens : issues
    ApiKeys ||--o{ RefreshTokens : scopes
    ApiKeys ||--o{ AuditLogs : referenced_by
    ApiKeys ||--o{ FailedRequests : referenced_by
    ApiKeys ||--o{ SecurityEvents : referenced_by

    PlayerVersions ||--o{ Devices : reported_by
    PluginVersions ||--o{ ApiKeys : compatible_with

    Devices ||--o{ PlaybackTokens : intended_for
    Devices ||--o{ PlaybackSessions : plays
    Devices ||--o{ RefreshTokens : holds
    Devices ||--o{ AuditLogs : referenced_by
    Devices ||--o{ FailedRequests : referenced_by
    Devices ||--o{ SecurityEvents : referenced_by

    PlaybackTokens ||--o| PlaybackSessions : initializes
    PlaybackTokens ||--o{ AuditLogs : referenced_by
    PlaybackTokens ||--o{ SecurityEvents : referenced_by

    PlaybackSessions ||--o{ PlaybackHeartbeats : receives
    PlaybackSessions ||--o{ AuditLogs : referenced_by
    PlaybackSessions ||--o{ ApplicationLogs : referenced_by

    FailedRequests ||--o{ SecurityEvents : escalates_to

    Sites {
        guid SiteId PK
        string SiteKey UK
        string Status
    }

    Users {
        guid UserId PK
        guid SiteId FK
        string WordPressUserId
        string Status
    }

    Courses {
        guid CourseId PK
        guid SiteId FK
        string TutorCourseId
        string CourseStatus
    }

    Lessons {
        guid LessonId PK
        guid SiteId FK
        guid CourseId FK
        string TutorLessonId
        string LessonStatus
    }

    LessonMappings {
        guid LessonMappingId PK
        guid SiteId FK
        guid CourseId FK
        guid LessonId FK
        guid VideoSourceId FK
        string MappingStatus
    }

    VideoSources {
        guid VideoSourceId PK
        string ProviderKey
        string SourceReferenceEncrypted
        string SourceStatus
    }

    PlaybackTokens {
        guid PlaybackTokenId PK
        string TokenJtiHash UK
        guid UserId FK
        guid LessonMappingId FK
        string TokenStatus
    }

    PlaybackSessions {
        guid PlaybackSessionId PK
        guid PlaybackTokenId FK_UK
        guid UserId FK
        guid DeviceId FK
        string SessionStatus
    }

    Devices {
        guid DeviceId PK
        guid UserId FK
        guid PlayerVersionId FK
        string TrustStatus
    }

    ApiKeys {
        guid ApiKeyId PK
        guid SiteId FK
        string PublicKeyId UK
        string KeyHash UK
        string Status
    }

    AuditLogs {
        guid AuditLogId PK
        string EventType
        string Severity
    }

    SecurityEvents {
        guid SecurityEventId PK
        string EventType
        string Severity
        string Status
    }
```

---

## 5. Table Overview

Core identity and tenant tables:

- `Sites`
- `Users`
- `Courses`
- `Lessons`

Playback security tables:

- `PlaybackTokens`
- `PlaybackSessions`
- `PlaybackHeartbeats`
- `Devices`
- `RefreshTokens`

Content source tables:

- `LessonMappings`
- `VideoSources`

Access and configuration tables:

- `ApiKeys`
- `Configurations`
- `PluginVersions`
- `PlayerVersions`

Observability and security tables:

- `ApplicationLogs`
- `AuditLogs`
- `FailedRequests`
- `SecurityEvents`

---

## 6. Sites

### Purpose

Stores registered WordPress site or tenant records.

### Why It Exists

The plugin sends `siteKey` in API requests. The API needs a stable internal site record to scope API keys, users, courses, lessons, configuration, version compatibility, and lesson mappings without reading WordPress databases.

### Columns

| Column | Purpose |
| --- | --- |
| SiteId | Primary site identifier. |
| SiteKey | Public site or tenant key used by the plugin and API. |
| SiteUrlHash | Hash of registered site URL for correlation without exposing unnecessary details. |
| DisplayName | Safe admin display name. |
| Status | Active, Suspended, Revoked, Pending, or Deleted. |
| RegisteredAt | UTC registration timestamp. |
| LastSeenAt | Last observed API interaction timestamp. |
| CreatedAt | UTC creation timestamp. |
| UpdatedAt | UTC update timestamp. |
| DeletedAt | Optional soft-delete timestamp. |

### Primary Key

- `SiteId`

### Indexes

- `IX_Sites_Status`
- `IX_Sites_LastSeenAt`

### Constraints

- `UX_Sites_SiteKey`
- `SiteKey` is required.
- `Status` must be an approved site status.

### Relationships

- One `Site` may have many `Users`.
- One `Site` may have many `Courses`.
- One `Site` may have many `Lessons`.
- One `Site` may have many `LessonMappings`.
- One `Site` may have many `ApiKeys`.
- One `Site` may have many scoped `Configurations`.

---

## 7. Users

### Purpose

Stores API-side user references for students, administrators, support users, and system actors.

### Why It Exists

The API needs stable user relationships for Launch Tokens, Playback Sessions, devices, audit logs, failed requests, and security events. This table does not replace WordPress users. It maps external WordPress identity into API-owned records.

### Columns

| Column | Purpose |
| --- | --- |
| UserId | Primary API user identifier. |
| SiteId | Site associated with the external WordPress user. |
| WordPressUserId | External WordPress user ID. |
| WooCommerceCustomerId | Optional external WooCommerce customer reference. |
| EmailHash | Hashed email for lookup or support correlation where allowed. |
| DisplayName | Optional safe display name for administration. |
| UserType | Student, Admin, Support, System, or other approved type. |
| Status | Active, Suspended, Deleted, or Pending. |
| LastSeenAt | Last observed API interaction. |
| CreatedAt | UTC creation timestamp. |
| UpdatedAt | UTC update timestamp. |
| DeletedAt | Optional soft-delete timestamp. |

### Primary Key

- `UserId`

### Foreign Keys

- `SiteId` references `Sites.SiteId`.

### Indexes

- `IX_Users_SiteId`
- `IX_Users_WordPressUserId`
- `IX_Users_WooCommerceCustomerId`
- `IX_Users_Status`
- `IX_Users_LastSeenAt`

### Constraints

- `UX_Users_SiteId_WordPressUserId` when `WordPressUserId` is present.
- `UserType` must be an approved user type.
- `Status` must be an approved user status.

### Relationships

- One `User` may own many `Devices`.
- One `User` may receive many `PlaybackTokens`.
- One `User` may start many `PlaybackSessions`.
- One `User` may hold many `RefreshTokens`.
- One `User` may be referenced by `ApplicationLogs`, `AuditLogs`, `FailedRequests`, and `SecurityEvents`.

---

## 8. Courses

### Purpose

Stores API-side course references mapped from Tutor LMS course identity.

### Why It Exists

The plugin sends `tutorCourseId` as authorization context. The API needs normalized course records for policy, audit, administration, lesson grouping, future analytics, and multi-tenant isolation without reading Tutor LMS tables.

### Columns

| Column | Purpose |
| --- | --- |
| CourseId | Primary API course identifier. |
| SiteId | Site that owns the course reference. |
| TutorCourseId | External Tutor LMS course ID. |
| CourseKey | Optional API-safe course key for administration. |
| TitleHash | Optional hashed title for correlation without exposing content unnecessarily. |
| CourseStatus | Active, Disabled, Archived, Pending, or Deleted. |
| CreatedAt | UTC creation timestamp. |
| UpdatedAt | UTC update timestamp. |
| ArchivedAt | Optional archive timestamp. |

### Primary Key

- `CourseId`

### Foreign Keys

- `SiteId` references `Sites.SiteId`.

### Indexes

- `IX_Courses_SiteId`
- `IX_Courses_TutorCourseId`
- `IX_Courses_CourseStatus`

### Constraints

- `UX_Courses_SiteId_TutorCourseId`
- `TutorCourseId` is required.
- `CourseStatus` must be an approved status.

### Relationships

- One `Course` may contain many `Lessons`.
- One `Course` may be referenced by many `LessonMappings`.
- One `Course` may appear in many `PlaybackTokens` and `PlaybackSessions` through lesson mappings.

---

## 9. Lessons

### Purpose

Stores API-side lesson references mapped from Tutor LMS lesson identity.

### Why It Exists

Lesson ID is the permanent communication object between WordPress and SecureEdu API. The API needs a normalized lesson record to support mappings, playback policy, administration, audit, and validation without reading Tutor LMS data.

### Columns

| Column | Purpose |
| --- | --- |
| LessonId | Primary API lesson identifier. |
| SiteId | Site that owns the lesson reference. |
| CourseId | Course containing the lesson. |
| TutorLessonId | External Tutor LMS lesson ID. |
| TutorCourseId | External Tutor LMS course ID copied for lookup and diagnostics. |
| LessonKey | Optional API-safe lesson key. |
| LessonStatus | Active, Disabled, Archived, Pending, or Deleted. |
| CreatedAt | UTC creation timestamp. |
| UpdatedAt | UTC update timestamp. |
| ArchivedAt | Optional archive timestamp. |

### Primary Key

- `LessonId`

### Foreign Keys

- `SiteId` references `Sites.SiteId`.
- `CourseId` references `Courses.CourseId`.

### Indexes

- `IX_Lessons_SiteId`
- `IX_Lessons_CourseId`
- `IX_Lessons_TutorLessonId`
- `IX_Lessons_TutorCourseId`
- `IX_Lessons_LessonStatus`

### Constraints

- `UX_Lessons_SiteId_TutorLessonId`
- `TutorLessonId` is required.
- `LessonStatus` must be an approved status.

### Relationships

- One `Lesson` belongs to one `Course`.
- One `Lesson` may have one or more `LessonMappings` over time.
- One `Lesson` may be referenced by many `PlaybackTokens`.
- One `Lesson` may be referenced by many `PlaybackSessions`.

---

## 10. LessonMappings

### Purpose

Maps a site, Tutor LMS lesson, Tutor LMS course, API lesson, and protected video source into an authorized playback mapping.

### Why It Exists

The plugin only passes lesson identity. The API needs a trusted internal mapping from that lesson identity to protected video source records. This table is the primary bridge between the plugin contract and API-controlled media resolution.

### Columns

| Column | Purpose |
| --- | --- |
| LessonMappingId | Primary lesson mapping identifier. |
| SiteId | Site that owns the mapping. |
| CourseId | API course reference. |
| LessonId | API lesson reference. |
| TutorLessonId | External Tutor LMS lesson ID for direct lookup. |
| TutorCourseId | External Tutor LMS course ID for validation context. |
| SiteKey | Site key copied for fast lookup and audit. |
| VideoSourceId | Current protected video source for the lesson. |
| MappingStatus | Active, Disabled, Archived, or Pending. |
| RequiresDeviceTrust | Whether trusted device policy is required. |
| MaxConcurrentSessions | Optional concurrency limit. |
| AvailableFromAt | Optional start availability. |
| AvailableUntilAt | Optional end availability. |
| CreatedAt | UTC creation timestamp. |
| UpdatedAt | UTC update timestamp. |
| ArchivedAt | Optional archive timestamp. |

### Primary Key

- `LessonMappingId`

### Foreign Keys

- `SiteId` references `Sites.SiteId`.
- `CourseId` references `Courses.CourseId`.
- `LessonId` references `Lessons.LessonId`.
- `VideoSourceId` references `VideoSources.VideoSourceId`.

### Indexes

- `IX_LessonMappings_SiteId`
- `IX_LessonMappings_SiteKey`
- `IX_LessonMappings_TutorLessonId`
- `IX_LessonMappings_TutorCourseId`
- `IX_LessonMappings_CourseId`
- `IX_LessonMappings_LessonId`
- `IX_LessonMappings_VideoSourceId`
- `IX_LessonMappings_MappingStatus`
- `IX_LessonMappings_SiteKey_TutorLessonId`

### Constraints

- `UX_LessonMappings_SiteKey_TutorLessonId`
- `TutorLessonId` is required.
- `SiteKey` is required.
- `MappingStatus` must be an approved status.
- Active mappings must reference an active `VideoSource`.

### Relationships

- One `LessonMapping` references one `VideoSource`.
- One `LessonMapping` may authorize many `PlaybackTokens`.
- One `LessonMapping` may be played through many `PlaybackSessions`.

---

## 11. VideoSources

### Purpose

Stores API-controlled protected video source references and provider metadata.

### Why It Exists

The API must resolve lesson IDs to protected video sources without WordPress ever seeing real media locations. This table is the protected media catalog and must remain inaccessible to the plugin and browser.

### Columns

| Column | Purpose |
| --- | --- |
| VideoSourceId | Primary video source identifier. |
| ProviderKey | Video provider or storage provider key. |
| SourceReferenceEncrypted | Encrypted provider-specific protected source reference. |
| SourceHash | Hash for deduplication or integrity correlation. |
| ContentType | MP4, HLS, DASH, or other approved type. |
| DurationSeconds | Optional content duration. |
| SizeBytes | Optional source size. |
| EncryptionMode | Provider or platform encryption mode. |
| StorageRegion | Optional storage region. |
| SourceStatus | Active, Disabled, Archived, Processing, or Failed. |
| CreatedAt | UTC creation timestamp. |
| UpdatedAt | UTC update timestamp. |
| ArchivedAt | Optional archive timestamp. |

### Primary Key

- `VideoSourceId`

### Foreign Keys

- None required.

### Indexes

- `IX_VideoSources_ProviderKey`
- `IX_VideoSources_SourceHash`
- `IX_VideoSources_SourceStatus`
- `IX_VideoSources_CreatedAt`

### Constraints

- Optional `UX_VideoSources_ProviderKey_SourceHash` when provider-level deduplication is required.
- `ProviderKey` is required.
- `SourceReferenceEncrypted` is required for playable sources.
- `SourceStatus` must be an approved status.

### Relationships

- One `VideoSource` may be referenced by many `LessonMappings`.
- One `VideoSource` may be referenced by many `PlaybackSessions`.

---

## 12. PlaybackTokens

### Purpose

Stores metadata for short-lived JWT Launch Tokens without storing raw JWT values.

### Why It Exists

The Launch Token is the plugin-to-player handoff object. The API needs token lifecycle records for replay protection, revocation, support diagnostics, audit, and one-time playback initialization.

### Columns

| Column | Purpose |
| --- | --- |
| PlaybackTokenId | Primary token record identifier. |
| TokenJtiHash | Hash of JWT `jti` claim. |
| UserId | User the token was issued for. |
| DeviceId | Optional intended device if known at issuance. |
| SiteId | Site associated with the token. |
| CourseId | Course context associated with the token. |
| LessonId | Lesson context associated with the token. |
| LessonMappingId | Lesson mapping authorized by the token. |
| Issuer | JWT issuer. |
| Audience | JWT audience. |
| TokenStatus | Issued, Consumed, Expired, Revoked, Rejected, or Failed. |
| IssuedAt | JWT issued-at timestamp. |
| NotBeforeAt | Optional not-before timestamp. |
| ExpiresAt | JWT expiration timestamp. |
| ConsumedAt | Successful first-use timestamp. |
| RevokedAt | Optional revocation timestamp. |
| RevocationReason | Safe revocation reason. |
| IssuedByApiKeyId | API key that requested issuance. |
| ClientIpHash | Hashed issuing request IP. |
| UserAgentHash | Hashed issuing client user agent. |
| CorrelationId | Request correlation identifier. |
| CreatedAt | UTC creation timestamp. |
| UpdatedAt | UTC update timestamp. |

### Primary Key

- `PlaybackTokenId`

### Foreign Keys

- `UserId` references `Users.UserId`.
- `DeviceId` references `Devices.DeviceId`.
- `SiteId` references `Sites.SiteId`.
- `CourseId` references `Courses.CourseId`.
- `LessonId` references `Lessons.LessonId`.
- `LessonMappingId` references `LessonMappings.LessonMappingId`.
- `IssuedByApiKeyId` references `ApiKeys.ApiKeyId`.

### Indexes

- `IX_PlaybackTokens_UserId_IssuedAt`
- `IX_PlaybackTokens_DeviceId_IssuedAt`
- `IX_PlaybackTokens_SiteId_IssuedAt`
- `IX_PlaybackTokens_CourseId_IssuedAt`
- `IX_PlaybackTokens_LessonId_IssuedAt`
- `IX_PlaybackTokens_LessonMappingId_IssuedAt`
- `IX_PlaybackTokens_TokenStatus_ExpiresAt`
- `IX_PlaybackTokens_ExpiresAt`
- `IX_PlaybackTokens_CorrelationId`

### Constraints

- `UX_PlaybackTokens_TokenJtiHash`
- `TokenJtiHash` is required.
- Raw JWT values must not be stored.
- `TokenStatus` must be an approved token status.
- `ExpiresAt` must be after `IssuedAt`.
- A consumed token must have `ConsumedAt`.

### Relationships

- One `PlaybackToken` initializes zero or one `PlaybackSession`.
- One `PlaybackToken` may be referenced by many `AuditLogs`.
- One `PlaybackToken` may be referenced by many `SecurityEvents`.

---

## 13. PlaybackSessions

### Purpose

Stores the lifecycle of an authorized Desktop Player playback session.

### Why It Exists

A Launch Token authorizes startup. A Playback Session tracks runtime playback after the Desktop Player successfully consumes the Launch Token. Separating tokens from sessions enables replay protection, heartbeat tracking, concurrency control, support diagnostics, revocation, and audit.

### Columns

| Column | Purpose |
| --- | --- |
| PlaybackSessionId | Primary playback session identifier. |
| PlaybackTokenId | Consumed Launch Token that initialized the session. |
| UserId | User who started playback. |
| DeviceId | Device used for playback. |
| SiteId | Site associated with playback. |
| CourseId | Course associated with playback. |
| LessonId | Lesson associated with playback. |
| LessonMappingId | Mapping being played. |
| VideoSourceId | Resolved protected source. |
| SessionStatus | Initializing, Active, Paused, Completed, Expired, Revoked, or Failed. |
| StartedAt | UTC session start timestamp. |
| LastHeartbeatAt | Last Desktop Player heartbeat timestamp. |
| EndedAt | Optional session end timestamp. |
| ClientIpHash | Hashed client IP. |
| UserAgentHash | Hashed player user agent. |
| CorrelationId | Request correlation identifier. |
| FailureReason | Safe failure reason. |
| CreatedAt | UTC creation timestamp. |
| UpdatedAt | UTC update timestamp. |

### Primary Key

- `PlaybackSessionId`

### Foreign Keys

- `PlaybackTokenId` references `PlaybackTokens.PlaybackTokenId`.
- `UserId` references `Users.UserId`.
- `DeviceId` references `Devices.DeviceId`.
- `SiteId` references `Sites.SiteId`.
- `CourseId` references `Courses.CourseId`.
- `LessonId` references `Lessons.LessonId`.
- `LessonMappingId` references `LessonMappings.LessonMappingId`.
- `VideoSourceId` references `VideoSources.VideoSourceId`.

### Indexes

- `IX_PlaybackSessions_UserId_StartedAt`
- `IX_PlaybackSessions_DeviceId_StartedAt`
- `IX_PlaybackSessions_SiteId_StartedAt`
- `IX_PlaybackSessions_CourseId_StartedAt`
- `IX_PlaybackSessions_LessonId_StartedAt`
- `IX_PlaybackSessions_LessonMappingId_StartedAt`
- `IX_PlaybackSessions_VideoSourceId`
- `IX_PlaybackSessions_SessionStatus`
- `IX_PlaybackSessions_LastHeartbeatAt`
- `IX_PlaybackSessions_CorrelationId`

### Constraints

- `UX_PlaybackSessions_PlaybackTokenId`
- `SessionStatus` must be an approved status.
- One consumed Launch Token may initialize at most one Playback Session.
- Terminal sessions must have `EndedAt` or a safe failure reason where applicable.

### Relationships

- One `PlaybackSession` belongs to one consumed `PlaybackToken`.
- One `PlaybackSession` may have many `PlaybackHeartbeats`.
- One `PlaybackSession` may be referenced by many `ApplicationLogs` and `AuditLogs`.

---

## 14. PlaybackHeartbeats

### Purpose

Stores bounded heartbeat records or heartbeat snapshots for active Playback Sessions.

### Why It Exists

Heartbeats prove that the Desktop Player session remains alive and allow session expiry, support diagnostics, concurrency control, and suspicious activity detection.

### Columns

| Column | Purpose |
| --- | --- |
| PlaybackHeartbeatId | Primary heartbeat identifier. |
| PlaybackSessionId | Session that produced the heartbeat. |
| DeviceId | Device associated with the heartbeat. |
| PositionSeconds | Reported playback position. |
| PlayerState | Playing, Paused, Buffering, Stopped, or other approved state. |
| ReportedAt | Client-reported UTC timestamp. |
| ReceivedAt | API-received UTC timestamp. |
| ClientIpHash | Hashed client IP. |
| CorrelationId | Request correlation identifier. |

### Primary Key

- `PlaybackHeartbeatId`

### Foreign Keys

- `PlaybackSessionId` references `PlaybackSessions.PlaybackSessionId`.
- `DeviceId` references `Devices.DeviceId`.

### Indexes

- `IX_PlaybackHeartbeats_PlaybackSessionId_ReceivedAt`
- `IX_PlaybackHeartbeats_DeviceId_ReceivedAt`
- `IX_PlaybackHeartbeats_ReceivedAt`

### Constraints

- `PositionSeconds` must be zero or greater.
- `PlayerState` must be an approved player state.
- Heartbeat retention must be bounded to prevent unbounded growth.

### Relationships

- Many `PlaybackHeartbeats` belong to one `PlaybackSession`.

---

## 15. Devices

### Purpose

Tracks Desktop Player device identity, fingerprint, trust state, and version state.

### Why It Exists

Playback authorization is user, token, lesson, and device aware. The API must know whether a Desktop Player installation or machine is trusted, blocked, revoked, outdated, or suspicious.

### Columns

| Column | Purpose |
| --- | --- |
| DeviceId | Primary device identifier. |
| UserId | Optional user currently associated with the device. |
| ExternalDeviceIdHash | Hash of player-supplied device identifier. |
| DeviceFingerprintHash | Hash of stable device fingerprint attributes. |
| DeviceName | Optional safe player-reported label. |
| Platform | Windows, macOS, Linux, or other approved platform. |
| PlayerVersionId | Last known Desktop Player version. |
| TrustStatus | Unknown, Trusted, Limited, Blocked, or Revoked. |
| FirstSeenAt | First observed timestamp. |
| LastSeenAt | Last observed timestamp. |
| BlockedAt | Optional block timestamp. |
| BlockReason | Optional safe block reason. |
| CreatedAt | UTC creation timestamp. |
| UpdatedAt | UTC update timestamp. |

### Primary Key

- `DeviceId`

### Foreign Keys

- `UserId` references `Users.UserId`.
- `PlayerVersionId` references `PlayerVersions.PlayerVersionId`.

### Indexes

- `IX_Devices_UserId`
- `IX_Devices_ExternalDeviceIdHash`
- `IX_Devices_DeviceFingerprintHash`
- `IX_Devices_TrustStatus`
- `IX_Devices_PlayerVersionId`
- `IX_Devices_LastSeenAt`

### Constraints

- `UX_Devices_ExternalDeviceIdHash`
- `ExternalDeviceIdHash` is required when the Desktop Player supplies a device identifier.
- `TrustStatus` must be an approved trust status.
- Blocked or revoked devices must not initialize playback.

### Relationships

- One `Device` may have many `PlaybackSessions`.
- One `Device` may be referenced by many `PlaybackTokens`.
- One `Device` may hold many `RefreshTokens`.
- One `Device` may be referenced by many `AuditLogs`, `FailedRequests`, and `SecurityEvents`.

---

## 16. RefreshTokens

### Purpose

Stores hashed refresh-token records for optional runtime authentication workflows.

### Why It Exists

Refresh tokens are optional and must not replace Launch Tokens. When enabled, they support controlled session renewal without extending Launch Token lifetime or weakening replay protection.

### Columns

| Column | Purpose |
| --- | --- |
| RefreshTokenId | Primary refresh token identifier. |
| TokenHash | Strong hash of refresh token. |
| UserId | Associated user. |
| DeviceId | Associated device. |
| ApiKeyId | Optional API client association. |
| TokenStatus | Active, Rotated, Revoked, Expired, or Compromised. |
| IssuedAt | UTC issuance timestamp. |
| ExpiresAt | UTC expiration timestamp. |
| LastUsedAt | Last successful use. |
| RotatedFromRefreshTokenId | Optional previous refresh token in rotation chain. |
| RevokedAt | Optional revocation timestamp. |
| RevocationReason | Safe revocation reason. |
| ClientIpHash | Hashed issuing or last-use IP. |
| CreatedAt | UTC creation timestamp. |
| UpdatedAt | UTC update timestamp. |

### Primary Key

- `RefreshTokenId`

### Foreign Keys

- `UserId` references `Users.UserId`.
- `DeviceId` references `Devices.DeviceId`.
- `ApiKeyId` references `ApiKeys.ApiKeyId`.
- `RotatedFromRefreshTokenId` references `RefreshTokens.RefreshTokenId`.

### Indexes

- `IX_RefreshTokens_UserId_TokenStatus`
- `IX_RefreshTokens_DeviceId_TokenStatus`
- `IX_RefreshTokens_ApiKeyId_TokenStatus`
- `IX_RefreshTokens_ExpiresAt`
- `IX_RefreshTokens_LastUsedAt`

### Constraints

- `UX_RefreshTokens_TokenHash`
- Raw refresh tokens must not be stored.
- `TokenStatus` must be an approved status.
- `ExpiresAt` must be after `IssuedAt`.

### Relationships

- One `RefreshToken` may rotate from one previous `RefreshToken`.
- Refresh token misuse may produce `SecurityEvents`.

---

## 17. ApiKeys

### Purpose

Stores trusted API client records for plugin-to-API and system-to-system access.

### Why It Exists

The SecureEdu Connector plugin authenticates to the API with API key headers. API keys must be scoped, revocable, auditable, and stored safely.

### Columns

| Column | Purpose |
| --- | --- |
| ApiKeyId | Primary API key identifier. |
| SiteId | Site associated with the key. |
| PluginVersionId | Optional plugin version associated with key usage or registration. |
| PublicKeyId | Public identifier used to locate the key record. |
| KeyHash | Strong hash of API key secret. |
| Name | Safe display name. |
| ClientType | WordPressPlugin, AdminTool, InternalService, or approved type. |
| SiteKey | Site key copied for fast lookup and audit. |
| Scopes | Approved scopes or permissions. |
| Status | Active, Suspended, Revoked, or Expired. |
| LastUsedAt | Last successful use timestamp. |
| ExpiresAt | Optional expiration timestamp. |
| RevokedAt | Optional revocation timestamp. |
| CreatedAt | UTC creation timestamp. |
| UpdatedAt | UTC update timestamp. |

### Primary Key

- `ApiKeyId`

### Foreign Keys

- `SiteId` references `Sites.SiteId`.
- `PluginVersionId` references `PluginVersions.PluginVersionId`.

### Indexes

- `IX_ApiKeys_SiteId`
- `IX_ApiKeys_SiteKey`
- `IX_ApiKeys_ClientType`
- `IX_ApiKeys_Status`
- `IX_ApiKeys_LastUsedAt`
- `IX_ApiKeys_ExpiresAt`

### Constraints

- `UX_ApiKeys_PublicKeyId`
- `UX_ApiKeys_KeyHash`
- Raw API keys must never be stored.
- `Scopes` must include only approved scopes.
- `Status` must be an approved key status.

### Relationships

- One `ApiKey` may issue many `PlaybackTokens`.
- One `ApiKey` may be referenced by `AuditLogs`, `FailedRequests`, and `SecurityEvents`.

---

## 18. Configurations

### Purpose

Stores API-managed runtime configuration and policy values.

### Why It Exists

Security settings, playback TTLs, heartbeat intervals, version policies, provider settings, and tenant-scoped values may need controlled runtime management without code deployment.

### Columns

| Column | Purpose |
| --- | --- |
| ConfigurationId | Primary configuration identifier. |
| SiteId | Optional site-scoped configuration owner. |
| ConfigKey | Unique configuration key within scope. |
| ConfigValueEncrypted | Encrypted sensitive value. |
| ConfigValuePlain | Plain non-sensitive value. |
| ValueType | String, Number, Boolean, Json, Duration, or SecretReference. |
| Scope | Global, Site, Provider, Security, Playback, RateLimit, or Versioning. |
| SiteKey | Optional site key for tenant scope. |
| IsSensitive | Indicates whether value is sensitive. |
| IsActive | Indicates active configuration. |
| UpdatedByUserId | User who last changed the value. |
| CreatedAt | UTC creation timestamp. |
| UpdatedAt | UTC update timestamp. |

### Primary Key

- `ConfigurationId`

### Foreign Keys

- `SiteId` references `Sites.SiteId`.
- `UpdatedByUserId` references `Users.UserId`.

### Indexes

- `IX_Configurations_ConfigKey`
- `IX_Configurations_Scope`
- `IX_Configurations_SiteId`
- `IX_Configurations_SiteKey`
- `IX_Configurations_IsActive`

### Constraints

- `UX_Configurations_Scope_SiteKey_ConfigKey`
- Sensitive values must use `ConfigValueEncrypted` or secret references.
- Non-sensitive values may use `ConfigValuePlain`.
- `Scope` and `ValueType` must be approved values.

### Relationships

- Configuration changes should create `AuditLogs`.
- One `User` may update many `Configurations`.

---

## 19. ApplicationLogs

### Purpose

Stores safe operational log records when database-backed application logging is required.

### Why It Exists

Serilog may write to external sinks, but some deployments need queryable API-side operational logs for diagnostics and support. This table must contain safe metadata only.

### Columns

| Column | Purpose |
| --- | --- |
| ApplicationLogId | Primary log identifier. |
| EventType | Stable application event type. |
| Category | API, Playback, Authentication, Authorization, Configuration, Performance, or other approved category. |
| Severity | Debug, Information, Warning, Error, or Critical. |
| Message | Safe message without secrets. |
| MetadataJson | Sanitized structured metadata. |
| UserId | Optional related user. |
| DeviceId | Optional related device. |
| PlaybackSessionId | Optional related session. |
| CorrelationId | Request correlation identifier. |
| OccurredAt | UTC event timestamp. |
| CreatedAt | UTC persistence timestamp. |

### Primary Key

- `ApplicationLogId`

### Foreign Keys

- `UserId` references `Users.UserId`.
- `DeviceId` references `Devices.DeviceId`.
- `PlaybackSessionId` references `PlaybackSessions.PlaybackSessionId`.

### Indexes

- `IX_ApplicationLogs_EventType_OccurredAt`
- `IX_ApplicationLogs_Category_OccurredAt`
- `IX_ApplicationLogs_Severity_OccurredAt`
- `IX_ApplicationLogs_UserId_OccurredAt`
- `IX_ApplicationLogs_DeviceId_OccurredAt`
- `IX_ApplicationLogs_PlaybackSessionId`
- `IX_ApplicationLogs_CorrelationId`

### Constraints

- No raw JWTs, API keys, refresh tokens, Authorization headers, full launch URLs, or real video URLs.
- `Severity` and `Category` must be approved values.
- Retention must be bounded.

### Relationships

- Logs may reference users, devices, and sessions.
- Security-sensitive records should also be represented in `AuditLogs` or `SecurityEvents`.

---

## 20. AuditLogs

### Purpose

Stores durable audit records for security-sensitive and business-critical API activity.

### Why It Exists

SecureEdu must provide traceability for token issuance, playback validation, authorization decisions, source resolution, device trust changes, configuration changes, and administrative actions without logging secrets.

### Columns

| Column | Purpose |
| --- | --- |
| AuditLogId | Primary audit log identifier. |
| EventType | TokenIssued, TokenConsumed, PlaybackStarted, AccessDenied, SourceResolved, ConfigChanged, or approved type. |
| UserId | Optional related user. |
| DeviceId | Optional related device. |
| PlaybackSessionId | Optional related session. |
| PlaybackTokenId | Optional related Launch Token. |
| ApiKeyId | Optional related API key. |
| Severity | Info, Warning, Error, or Critical. |
| Message | Safe human-readable summary. |
| MetadataJson | Sanitized structured metadata. |
| ClientIpHash | Hashed client IP. |
| CorrelationId | Request correlation identifier. |
| OccurredAt | UTC event timestamp. |
| CreatedAt | UTC persistence timestamp. |

### Primary Key

- `AuditLogId`

### Foreign Keys

- `UserId` references `Users.UserId`.
- `DeviceId` references `Devices.DeviceId`.
- `PlaybackSessionId` references `PlaybackSessions.PlaybackSessionId`.
- `PlaybackTokenId` references `PlaybackTokens.PlaybackTokenId`.
- `ApiKeyId` references `ApiKeys.ApiKeyId`.

### Indexes

- `IX_AuditLogs_EventType_OccurredAt`
- `IX_AuditLogs_UserId_OccurredAt`
- `IX_AuditLogs_DeviceId_OccurredAt`
- `IX_AuditLogs_PlaybackSessionId`
- `IX_AuditLogs_PlaybackTokenId`
- `IX_AuditLogs_ApiKeyId`
- `IX_AuditLogs_CorrelationId`
- `IX_AuditLogs_Severity_OccurredAt`

### Constraints

- Audit records must not contain secrets or real video URLs.
- `EventType` and `Severity` must be approved values.
- Audit retention must satisfy operational and compliance policy.

### Relationships

- Many `AuditLogs` may reference the same user, device, token, session, or API key.

---

## 21. FailedRequests

### Purpose

Stores failed API requests relevant to security, diagnostics, rate limiting, and abuse detection.

### Why It Exists

Authentication failures, invalid Launch Tokens, replay attempts, malformed requests, blocked devices, and policy denials must be traceable without preserving sensitive request content.

### Columns

| Column | Purpose |
| --- | --- |
| FailedRequestId | Primary failed request identifier. |
| UserId | Optional related user if known. |
| DeviceId | Optional related device if known. |
| ApiKeyId | Optional related API key if known. |
| Endpoint | API endpoint or route template. |
| HttpMethod | HTTP method. |
| StatusCode | HTTP response status code. |
| FailureCode | Stable failure code. |
| FailureReason | Safe failure summary. |
| ClientIpHash | Hashed client IP. |
| UserAgentHash | Hashed user agent or player agent. |
| CorrelationId | Request correlation identifier. |
| OccurredAt | UTC failure timestamp. |
| CreatedAt | UTC persistence timestamp. |

### Primary Key

- `FailedRequestId`

### Foreign Keys

- `UserId` references `Users.UserId`.
- `DeviceId` references `Devices.DeviceId`.
- `ApiKeyId` references `ApiKeys.ApiKeyId`.

### Indexes

- `IX_FailedRequests_OccurredAt`
- `IX_FailedRequests_ClientIpHash_OccurredAt`
- `IX_FailedRequests_UserId_OccurredAt`
- `IX_FailedRequests_DeviceId_OccurredAt`
- `IX_FailedRequests_ApiKeyId_OccurredAt`
- `IX_FailedRequests_StatusCode_OccurredAt`
- `IX_FailedRequests_FailureCode_OccurredAt`
- `IX_FailedRequests_CorrelationId`

### Constraints

- Failed request records must not store raw request bodies when they may contain secrets.
- `FailureCode` must be stable and approved.
- Retention must be bounded.

### Relationships

- One `FailedRequest` may escalate to many `SecurityEvents`.

---

## 22. SecurityEvents

### Purpose

Stores security-significant events and detections that may require alerting, investigation, or automated response.

### Why It Exists

Audit logs record important history. Security events identify risk, abuse, replay, tampering, blocked devices, suspicious API keys, or policy-breaking behavior.

### Columns

| Column | Purpose |
| --- | --- |
| SecurityEventId | Primary security event identifier. |
| EventType | ReplayDetected, TokenTampered, DeviceBlocked, RateLimitExceeded, ApiKeyAbuse, SuspiciousGeo, or approved type. |
| Severity | Low, Medium, High, or Critical. |
| UserId | Optional related user. |
| DeviceId | Optional related device. |
| ApiKeyId | Optional related API key. |
| PlaybackTokenId | Optional related Launch Token. |
| FailedRequestId | Optional related failed request. |
| Status | Open, Investigating, Resolved, or Dismissed. |
| Description | Safe event description. |
| MetadataJson | Sanitized metadata without secrets. |
| DetectedAt | UTC detection timestamp. |
| ResolvedAt | Optional resolution timestamp. |
| CreatedAt | UTC creation timestamp. |
| UpdatedAt | UTC update timestamp. |

### Primary Key

- `SecurityEventId`

### Foreign Keys

- `UserId` references `Users.UserId`.
- `DeviceId` references `Devices.DeviceId`.
- `ApiKeyId` references `ApiKeys.ApiKeyId`.
- `PlaybackTokenId` references `PlaybackTokens.PlaybackTokenId`.
- `FailedRequestId` references `FailedRequests.FailedRequestId`.

### Indexes

- `IX_SecurityEvents_EventType_DetectedAt`
- `IX_SecurityEvents_Severity_DetectedAt`
- `IX_SecurityEvents_Status_DetectedAt`
- `IX_SecurityEvents_UserId_DetectedAt`
- `IX_SecurityEvents_DeviceId_DetectedAt`
- `IX_SecurityEvents_ApiKeyId_DetectedAt`
- `IX_SecurityEvents_PlaybackTokenId`
- `IX_SecurityEvents_FailedRequestId`

### Constraints

- `EventType`, `Severity`, and `Status` must be approved values.
- Security event metadata must not contain secrets or real video URLs.
- Critical events should remain queryable for alerting.

### Relationships

- Many `SecurityEvents` may reference the same user, device, API key, token, or failed request.

---

## 23. PlayerVersions

### Purpose

Stores Desktop Player version compatibility and release policy metadata.

### Why It Exists

The API must be able to allow, warn, restrict, or block Desktop Player versions without changing the player contract or hardcoding policy.

### Columns

| Column | Purpose |
| --- | --- |
| PlayerVersionId | Primary player version identifier. |
| VersionNumber | Semantic or approved version string. |
| Platform | Windows, macOS, Linux, or cross-platform. |
| ReleaseChannel | Stable, Beta, Internal, or Deprecated. |
| MinimumApiVersion | Minimum compatible API major version. |
| IsSupported | Whether playback is allowed. |
| IsDeprecated | Whether warning behavior is required. |
| ForceUpdateRequired | Whether playback must be blocked until update. |
| ReleasedAt | Optional release timestamp. |
| DeprecatedAt | Optional deprecation timestamp. |
| CreatedAt | UTC creation timestamp. |
| UpdatedAt | UTC update timestamp. |

### Primary Key

- `PlayerVersionId`

### Indexes

- `IX_PlayerVersions_Platform`
- `IX_PlayerVersions_ReleaseChannel`
- `IX_PlayerVersions_IsSupported`
- `IX_PlayerVersions_ForceUpdateRequired`

### Constraints

- `UX_PlayerVersions_Platform_VersionNumber`
- `VersionNumber`, `Platform`, and `ReleaseChannel` are required.

### Relationships

- One `PlayerVersion` may be referenced by many `Devices`.

---

## 24. PluginVersions

### Purpose

Stores SecureEdu Connector plugin version compatibility and release policy metadata.

### Why It Exists

The API must be able to detect outdated, incompatible, vulnerable, or unsupported plugin versions requesting token issuance or compatibility checks.

### Columns

| Column | Purpose |
| --- | --- |
| PluginVersionId | Primary plugin version identifier. |
| VersionNumber | Semantic or approved version string. |
| WordPressMinimumVersion | Minimum supported WordPress version. |
| PhpMinimumVersion | Minimum supported PHP version. |
| TutorLmsMinimumVersion | Minimum supported Tutor LMS version. |
| WooCommerceMinimumVersion | Minimum supported WooCommerce version. |
| ReleaseChannel | Stable, Beta, Internal, or Deprecated. |
| IsSupported | Whether API interaction is allowed. |
| IsDeprecated | Whether admin warning is required. |
| ForceUpdateRequired | Whether API requests should be blocked until update. |
| ReleasedAt | Optional release timestamp. |
| DeprecatedAt | Optional deprecation timestamp. |
| CreatedAt | UTC creation timestamp. |
| UpdatedAt | UTC update timestamp. |

### Primary Key

- `PluginVersionId`

### Indexes

- `IX_PluginVersions_VersionNumber`
- `IX_PluginVersions_ReleaseChannel`
- `IX_PluginVersions_IsSupported`
- `IX_PluginVersions_ForceUpdateRequired`

### Constraints

- `UX_PluginVersions_VersionNumber`
- `VersionNumber` is required.
- `ReleaseChannel` must be approved.

### Relationships

- `ApiKeys` may reference plugin version policy.
- Unsupported plugin usage should produce `FailedRequests`, `AuditLogs`, or `SecurityEvents` as appropriate.

---

## 25. Launch Token Rules

Launch Tokens are stored as metadata in `PlaybackTokens`.

Rules:

- The raw JWT must never be stored.
- Every Launch Token must include a unique `jti`.
- The `jti` must be hashed into `TokenJtiHash`.
- `TokenJtiHash` must be unique.
- A newly issued token starts with `TokenStatus` of `Issued`.
- On first valid use, the API atomically changes the status to `Consumed`.
- If the token is `Consumed`, `Expired`, `Revoked`, `Rejected`, or `Failed`, playback initialization must be rejected.
- Replay attempts must create `FailedRequests`, `AuditLogs`, and `SecurityEvents`.
- Launch Tokens must remain short-lived.
- Launch Tokens must not contain video URLs or provider references.

---

## 26. Playback Session Rules

Playback Sessions are stored in `PlaybackSessions`.

Rules:

- A Playback Session is created only after a valid Launch Token is submitted by the Desktop Player.
- A Playback Session must not replace the Launch Token in the plugin workflow.
- `PlaybackSessions.PlaybackTokenId` must be unique.
- One consumed Launch Token may initialize at most one Playback Session.
- The session records user, device, lesson, course, mapping, and resolved video source relationships.
- Runtime calls must use a session-scoped token, not the original Launch Token.
- Sessions must support terminal states such as Completed, Expired, Revoked, and Failed.

---

## 27. Indexing Strategy

Indexes must optimize high-frequency paths:

- API key authentication.
- Launch Token issuance.
- Launch Token validation and replay checks.
- Playback Session lookup.
- Heartbeat updates.
- Lesson mapping lookup by site and Tutor LMS lesson ID.
- Device trust checks.
- Log and security event investigation.
- Rate-limit and abuse analysis.

Critical indexes and constraints:

- `UX_PlaybackTokens_TokenJtiHash`
- `UX_PlaybackSessions_PlaybackTokenId`
- `UX_LessonMappings_SiteKey_TutorLessonId`
- `UX_ApiKeys_PublicKeyId`
- `UX_ApiKeys_KeyHash`
- `UX_Devices_ExternalDeviceIdHash`
- `UX_Courses_SiteId_TutorCourseId`
- `UX_Lessons_SiteId_TutorLessonId`
- `UX_Configurations_Scope_SiteKey_ConfigKey`
- `IX_PlaybackTokens_TokenStatus_ExpiresAt`
- `IX_PlaybackSessions_LastHeartbeatAt`
- `IX_FailedRequests_ClientIpHash_OccurredAt`
- `IX_SecurityEvents_Severity_DetectedAt`
- `IX_AuditLogs_EventType_OccurredAt`

Index rules:

- Prefer narrow indexes on high-write tables.
- Avoid indexing encrypted source reference values directly.
- Use hashes for secret or sensitive lookups.
- Add tenant-aware indexes where `SiteKey` or `SiteId` is part of the query.
- Partition or archive high-volume logs before indexes become operationally expensive.

---

## 28. Constraint Strategy

Constraints must protect security and workflow correctness.

Required uniqueness:

- One site per `SiteKey`.
- One user per `SiteId` and `WordPressUserId`.
- One course per `SiteId` and `TutorCourseId`.
- One lesson per `SiteId` and `TutorLessonId`.
- One active lesson mapping per `SiteKey` and `TutorLessonId`.
- One playback token per `TokenJtiHash`.
- One playback session per consumed `PlaybackTokenId`.
- One device per `ExternalDeviceIdHash`.
- One API key per `PublicKeyId`.
- One API key per `KeyHash`.

Required validation:

- Status columns must use approved values.
- Expiration timestamps must be after issued timestamps.
- Heartbeat position must be zero or greater.
- Sensitive values must be encrypted or represented as secret references.
- Raw tokens, raw API keys, full launch URLs, and Authorization headers must not be persisted.

---

## 29. Retention And Archiving

High-volume tables require bounded retention:

- `ApplicationLogs`
- `AuditLogs`
- `FailedRequests`
- `SecurityEvents`
- `PlaybackHeartbeats`
- `PlaybackTokens`
- `PlaybackSessions`

Retention rules:

- Security and audit retention must satisfy operational and compliance requirements.
- Expired Launch Token records may be archived after operational retention.
- Heartbeats may be summarized or pruned after session diagnostics windows expire.
- Failed requests should remain long enough to support abuse detection.
- Security events should remain queryable until resolved and retained according to policy.

---

## 30. Migration Strategy

Database migrations must be versioned, reviewable, and compatible with rolling API deployments.

Migration rules:

- Prefer additive changes before destructive changes.
- Avoid breaking supported API versions.
- Keep old columns during transition windows.
- Backfill through controlled migration jobs.
- Validate impact on high-volume tables before production deployment.
- Never expose protected video source data during migrations.
- Preserve encryption and secret handling during backup, restore, and migration workflows.

---

## 31. Backup And Recovery

SQL Server backups must protect sensitive and encrypted content.

Rules:

- Backups must preserve replay protection state where operationally necessary.
- Restores into non-production must scrub or re-encrypt sensitive fields.
- Protected source references must remain encrypted.
- API key hashes and token hashes must remain protected.
- Recovery procedures must include audit and security event preservation.

---

## 32. Final Database Rule

The SecureEdu API database succeeds only when it supports the existing SecureEdu Connector plugin without modification.

The database must preserve these fixed contracts:

- The plugin sends lesson identity and entitlement context only.
- The API issues a short-lived Launch Token.
- The plugin launches `secureedu://play?token=JWT`.
- The Desktop Player submits the Launch Token to the API.
- The API consumes the Launch Token once.
- The API creates a Playback Session.
- The API resolves protected video sources internally.
- No real video URL is exposed to WordPress, the browser, logs, or unauthorized clients.
