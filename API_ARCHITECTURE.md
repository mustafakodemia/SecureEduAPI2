# SecureEdu API Architecture

Version: 1.0.0

Status: Backend Architecture Specification

Source of Truth:

- PROJECT_RULES.md
- SYSTEM_ARCHITECTURE.md
- DATABASE.md
- REST_API.md
- PLUGIN_SPEC.md
- IMPLEMENTATION_PLAN.md
- CODE_GENERATION_RULES.md
- SECURITY.md
- API_PROJECT_RULES.md

---

## 1. Purpose

This document defines the complete backend architecture for SecureEdu API.

The SecureEdu API must remain 100% compatible with the existing production SecureEdu Connector WordPress plugin. The plugin architecture is final and must not be redesigned by the API.

The API exists to issue Launch Tokens, validate Launch Tokens, create Playback Sessions, validate Playback Sessions, generate Playback Descriptors, validate devices, process heartbeats, resolve lesson IDs to protected video sources, and provide secure administration and observability.

The API must never require WordPress to expose, transmit, cache, log, or store real video URLs.

The only supported Desktop Player launch contract is:

```text
secureedu://play?token=JWT
```

---

## 2. Core Architecture Invariants

The API architecture is governed by these invariants:

- The WordPress plugin owns WordPress, Tutor LMS Pro, WooCommerce, Elementor compatibility, and student entitlement checks.
- The API owns Launch Token issuance, Launch Token validation, Playback Session lifecycle, device validation, video source resolution, audit logging, and administration.
- The Desktop Player is external and communicates with the API only after being launched with `secureedu://play?token=JWT`.
- The plugin sends lesson identity and authorization context only.
- The API resolves lesson identity to protected video source data only after authentication, authorization, replay validation, and session creation rules succeed.
- The API must not read WordPress, Tutor LMS, WooCommerce, or Elementor databases.
- The API must not change documented endpoint names, payloads, authentication schemes, or response contracts.
- Launch Tokens must not be replaced by sessions in the plugin launch workflow.
- Playback Sessions begin after the Desktop Player submits a valid Launch Token to the API.

---

## 3. Overall Architecture

SecureEdu consists of three runtime surfaces:

- SecureEdu Connector plugin inside WordPress.
- SecureEdu API on ASP.NET Core .NET 9.
- Existing external SecureEdu Desktop Player.

```mermaid
flowchart LR
    Student["Student Browser"]
    WordPress["WordPress"]
    Plugin["SecureEdu Connector Plugin"]
    Tutor["Tutor LMS Pro"]
    Woo["WooCommerce"]
    Player["Desktop Player"]
    Api["SecureEdu API<br/>ASP.NET Core .NET 9"]
    Db["SQL Server<br/>SecureEdu API Database"]
    Cache["Shared Cache"]
    Logs["Serilog + Audit Stores"]
    Video["Protected Video Providers<br/>API-Controlled"]

    Student --> WordPress
    WordPress --> Plugin
    Plugin --> Tutor
    Plugin --> Woo
    Plugin -->|"POST /api/v1/auth/playback-token<br/>Lesson ID + entitlement only"| Api
    Plugin -->|"secureedu://play?token=JWT"| Player
    Player -->|"POST /api/v1/playback/initialize"| Api
    Player -->|"Session-scoped playback calls"| Api
    Api --> Db
    Api --> Cache
    Api --> Logs
    Api --> Video

    WordPress -. "No direct DB access from API" .- Api
    Plugin -. "Never sends video URL" .- Video
```

### Boundary Ownership

WordPress plugin responsibilities:

- Detect current lesson.
- Detect current course.
- Detect current logged-in user.
- Validate WordPress session.
- Validate Tutor LMS lesson access.
- Validate WooCommerce entitlement where applicable.
- Request a Launch Token from the API.
- Launch the Desktop Player with `secureedu://play?token=JWT`.

SecureEdu API responsibilities:

- Authenticate plugin API key requests.
- Issue short-lived Launch Tokens.
- Store token metadata without storing raw JWT values.
- Validate Launch Tokens from the Desktop Player.
- Enforce replay protection.
- Validate device and player version state.
- Resolve lesson mappings to protected video sources.
- Create Playback Sessions.
- Return player-safe Playback Descriptors.
- Accept heartbeats and session end events.
- Provide safe manifest and license endpoints.
- Provide administration, logs, configuration, and version policy endpoints.

Desktop Player responsibilities:

- Receive `secureedu://play?token=JWT`.
- Submit the Launch Token to the API.
- Use the returned session-scoped token for playback runtime calls.
- Request media only through API session endpoints.

---

## 4. Solution Structure

The backend solution uses Clean Architecture with explicit project boundaries.

```text
/api
  SecureEdu.sln
  /src
    /SecureEdu.Api
    /SecureEdu.Application
    /SecureEdu.Domain
    /SecureEdu.Infrastructure
  /tests
    /SecureEdu.Api.Tests
    /SecureEdu.Application.Tests
    /SecureEdu.Domain.Tests
    /SecureEdu.Infrastructure.Tests
    /SecureEdu.Contract.Tests
```

Project responsibilities:

- `SecureEdu.Api`: ASP.NET Core host, controllers, middleware, authentication configuration, filters, Swagger, request/response HTTP contracts, exception handling, and API composition root.
- `SecureEdu.Application`: use cases, orchestration services, DTOs, validators, authorization workflows, token workflows, interfaces, and application-level results.
- `SecureEdu.Domain`: entities, value objects, enums, domain rules, token/session invariants, and domain events.
- `SecureEdu.Infrastructure`: EF Core, SQL Server persistence, repositories, caching, Serilog sinks, video source providers, cryptography providers, configuration providers, and external infrastructure adapters.
- `SecureEdu.*.Tests`: unit, integration, contract, persistence, and security regression tests.

Dependency direction:

```mermaid
flowchart TB
    Api["SecureEdu.Api"]
    Application["SecureEdu.Application"]
    Domain["SecureEdu.Domain"]
    Infrastructure["SecureEdu.Infrastructure"]
    Tests["Tests"]

    Api --> Application
    Api --> Infrastructure
    Application --> Domain
    Infrastructure --> Application
    Infrastructure --> Domain
    Tests --> Api
    Tests --> Application
    Tests --> Domain
    Tests --> Infrastructure
```

Rules:

- Domain must not depend on API or Infrastructure.
- Application depends on Domain and abstractions.
- Infrastructure implements Application abstractions.
- API wires dependencies and exposes HTTP endpoints.
- Controllers must not query EF Core directly.
- Repositories must not own business authorization.
- Video source resolution must remain behind application services and provider abstractions.

---

## 5. Project Structure

### SecureEdu.Api

```text
/SecureEdu.Api
  /Controllers
    /Auth
    /Playback
    /Lessons
    /Plugin
    /Admin
    /Configuration
    /Logs
    /Health
  /Contracts
    /Requests
    /Responses
    /Errors
  /Middleware
    CorrelationIdMiddleware
    ExceptionHandlingMiddleware
    RequestLoggingMiddleware
    RateLimitingMiddleware
    SecurityHeadersMiddleware
  /Filters
  /Authentication
  /Authorization
  /Configuration
  /Swagger
  Program.cs
  appsettings.json
```

### SecureEdu.Application

```text
/SecureEdu.Application
  /Abstractions
    /Persistence
    /Security
    /Caching
    /Logging
    /VideoSources
    /Time
  /Auth
    /IssuePlaybackToken
    /RefreshToken
    /RevokeToken
  /Playback
    /Initialize
    /Heartbeat
    /EndSession
    /GetSession
    /Manifest
    /License
  /Lessons
    /Mappings
  /Devices
  /Configuration
  /Logs
  /Administration
  /DTOs
  /Validation
  /Mapping
  /Common
```

### SecureEdu.Domain

```text
/SecureEdu.Domain
  /Users
  /Devices
  /Playback
    PlaybackToken
    PlaybackSession
    PlaybackDescriptor
  /Lessons
    LessonMapping
  /VideoSources
    VideoSource
  /ApiKeys
  /Audit
  /Configuration
  /Versions
  /Security
  /Common
```

### SecureEdu.Infrastructure

```text
/SecureEdu.Infrastructure
  /Persistence
    SecureEduDbContext
    /Configurations
    /Migrations
  /Repositories
  /Identity
  /Jwt
  /ApiKeys
  /Caching
  /VideoSources
    /Providers
  /Logging
  /Audit
  /Cryptography
  /Configuration
  /RateLimiting
  /Clock
```

### Tests

```text
/tests
  /SecureEdu.Api.Tests
  /SecureEdu.Application.Tests
  /SecureEdu.Domain.Tests
  /SecureEdu.Infrastructure.Tests
  /SecureEdu.Contract.Tests
```

Contract tests must protect the documented plugin payloads and endpoint names.

---

## 6. Folder Structure Rules

The API folder structure must preserve responsibilities:

- HTTP request models live in API contracts or application DTOs, not in domain entities.
- Domain entities must not be returned directly from controllers.
- EF Core entity configuration lives in Infrastructure.
- Application use cases expose interfaces and models that do not leak persistence details.
- Provider-specific video source logic lives under Infrastructure and must not leak to controllers.
- Cross-cutting concerns such as correlation, exception handling, logging, and rate limiting are middleware or application services.

---

## 7. Public API Surface

The API must expose the documented v1 endpoints.

Authentication:

- `POST /api/v1/auth/playback-token`
- `POST /api/v1/auth/refresh`
- `POST /api/v1/auth/revoke`

Playback:

- `POST /api/v1/playback/initialize`
- `POST /api/v1/playback/sessions/{playbackSessionId}/heartbeat`
- `POST /api/v1/playback/sessions/{playbackSessionId}/end`
- `GET /api/v1/playback/sessions/{playbackSessionId}`
- `GET /api/v1/playback/sessions/{playbackSessionId}/manifest`
- `POST /api/v1/playback/sessions/{playbackSessionId}/license`

Lessons:

- `GET /api/v1/lessons/{siteKey}/{tutorLessonId}/mapping`
- `POST /api/v1/lessons/mappings`
- `PUT /api/v1/lessons/mappings/{lessonMappingId}`
- `POST /api/v1/lessons/mappings/{lessonMappingId}/disable`

Health:

- `GET /api/v1/health/live`
- `GET /api/v1/health/ready`

Admin:

- `GET /api/v1/admin/devices`
- `POST /api/v1/admin/devices/{deviceId}/trust`
- `PUT /api/v1/admin/player-versions/{versionNumber}`

Plugin:

- `POST /api/v1/plugin/sites/register`
- `POST /api/v1/plugin/compatibility`

Configuration:

- `GET /api/v1/configuration/runtime`
- `PUT /api/v1/configuration/{scope}/{configKey}`

Logs:

- `GET /api/v1/logs/audit`
- `GET /api/v1/logs/failed-requests`
- `GET /api/v1/logs/security-events`

Swagger:

- `/swagger/v1/swagger.json`
- `/swagger/v1/index.html`

Endpoint names, HTTP methods, required authentication, and request payload shapes must remain compatible with REST_API.md.

---

## 8. Communication Flow

```mermaid
sequenceDiagram
    participant Student as Student Browser
    participant Plugin as SecureEdu Connector
    participant Tutor as Tutor LMS Pro
    participant Woo as WooCommerce
    participant API as SecureEdu API
    participant Player as Desktop Player
    participant DB as SQL Server
    participant Provider as Protected Video Provider

    Student->>Plugin: Open Tutor LMS lesson page
    Plugin->>Tutor: Resolve lesson ID and course ID
    Plugin->>Tutor: Validate lesson access
    Plugin->>Woo: Validate entitlement when required
    Plugin->>API: POST /api/v1/auth/playback-token
    API->>DB: Validate API key, plugin version, lesson mapping
    API->>DB: Store playback token metadata and hashed jti
    API-->>Plugin: playbackToken, expiresAt, launchUrl, correlationId
    Plugin-->>Student: Immediate launch response
    Student->>Player: secureedu://play?token=JWT
    Player->>API: POST /api/v1/playback/initialize
    API->>DB: Validate and atomically consume token
    API->>DB: Register or validate device
    API->>DB: Create Playback Session
    API->>Provider: Resolve protected source internally
    API-->>Player: Session token and Playback Descriptor
    Player->>API: Session-scoped manifest, license, heartbeat
```

Communication rules:

- Plugin-to-API calls use HTTPS and API key headers.
- Player-to-API playback initialization uses a bearer Launch Token.
- Runtime playback calls use session-scoped bearer tokens.
- Admin calls use privileged bearer tokens or scoped privileged API keys.
- No flow requires API access to WordPress database tables.

---

## 9. Launch Token Flow

The Launch Token is the short-lived JWT returned to the plugin and passed to the Desktop Player.

It is not a Playback Session.

It is not a video URL.

It is not a storage credential.

```mermaid
stateDiagram-v2
    [*] --> Requested
    Requested --> Denied: Invalid API key, denied entitlement, missing mapping, unsupported plugin
    Requested --> Issued: Valid plugin request
    Issued --> Launched: secureedu://play?token=JWT
    Issued --> Expired: TTL elapsed
    Launched --> Submitted: Desktop Player calls API
    Submitted --> Consumed: Valid and unused
    Submitted --> Rejected: Invalid, expired, revoked, or replayed
    Consumed --> SessionCreated: Playback Session initialized
    Rejected --> [*]
    Expired --> [*]
    Denied --> [*]
    SessionCreated --> [*]
```

Launch Token issuance endpoint:

```text
POST /api/v1/auth/playback-token
```

Required plugin request payload:

```json
{
  "siteKey": "wp-site-001",
  "wordpressUserId": "12345",
  "tutorLessonId": "98765",
  "tutorCourseId": "45678",
  "entitlement": {
    "source": "tutor_lms_and_woocommerce",
    "isAllowed": true,
    "checkedAt": "2026-07-05T12:00:00Z"
  }
}
```

Required response payload:

```json
{
  "playbackToken": "<short-lived-jwt>",
  "expiresAt": "2026-07-05T12:05:00Z",
  "launchUrl": "secureedu://play?token=<short-lived-jwt>",
  "correlationId": "01JABCDEF123456789"
}
```

Launch Token architecture rules:

- API key authentication is required.
- `entitlement.isAllowed` must be true.
- `siteKey`, `wordpressUserId`, and `tutorLessonId` are required.
- `tutorCourseId` is included when available and used for authorization context.
- Plugin version is supplied through `X-SecureEdu-Client-Version` when available.
- The token must include `iss`, `aud`, `sub`, `jti`, `iat`, `exp`, `lessonId`, and site/course context when required.
- The token must not include video URLs, source references, payment data, or unnecessary personal data.
- Raw JWTs must not be stored in SQL Server.
- Token `jti` must be hashed for replay protection.

---

## 10. Playback Flow

Playback begins when the Desktop Player submits the Launch Token.

```mermaid
sequenceDiagram
    participant Player as Desktop Player
    participant PlaybackController as PlaybackController
    participant InitService as PlaybackInitializationService
    participant JwtService as JwtValidationService
    participant Replay as ReplayProtectionService
    participant Device as DeviceValidationService
    participant Mapping as LessonMappingRepository
    participant Source as VideoSourceResolutionService
    participant SessionRepo as PlaybackSessionRepository
    participant Audit as AuditService

    Player->>PlaybackController: POST /api/v1/playback/initialize
    PlaybackController->>InitService: InitializePlayback(request, bearer token)
    InitService->>JwtService: Validate signature, issuer, audience, expiry
    JwtService-->>InitService: Valid token claims
    InitService->>Replay: Atomically consume jti
    Replay-->>InitService: Token consumed
    InitService->>Device: Register or validate device
    Device-->>InitService: Device allowed
    InitService->>Mapping: Load active mapping by site and lesson
    Mapping-->>InitService: Lesson mapping
    InitService->>Source: Resolve source after authorization
    Source-->>InitService: Player-safe descriptor inputs
    InitService->>SessionRepo: Create Playback Session
    SessionRepo-->>InitService: PlaybackSessionId
    InitService->>Audit: Record PlaybackStarted and SourceResolved
    InitService-->>PlaybackController: Playback initialization response
    PlaybackController-->>Player: Session token and Playback Descriptor
```

Playback initialization endpoint:

```text
POST /api/v1/playback/initialize
```

Request payload:

```json
{
  "device": {
    "externalDeviceId": "device_abc123",
    "fingerprintHash": "sha256-placeholder",
    "platform": "Windows",
    "playerVersion": "1.0.0"
  }
}
```

Response payload:

```json
{
  "playbackSessionId": "ps_123456",
  "sessionAccessToken": "<session-scoped-jwt>",
  "lessonId": "98765",
  "sessionStatus": "Active",
  "heartbeatIntervalSeconds": 30,
  "playbackDescriptor": {
    "contentType": "HLS",
    "licenseRequired": true,
    "deliveryMode": "api_proxy",
    "streamPolicy": "api_authorized",
    "manifestEndpoint": "/api/v1/playback/sessions/ps_123456/manifest",
    "licenseEndpoint": "/api/v1/playback/sessions/ps_123456/license"
  },
  "expiresAt": "2026-07-05T13:00:00Z",
  "correlationId": "01JABCDEF123456789"
}
```

Playback rules:

- The bearer token must be a Launch Token.
- The Launch Token must be consumed atomically.
- One Launch Token may create at most one Playback Session.
- The Playback Descriptor must be player-safe.
- Manifest and license endpoints must require the session-scoped token.
- The API must reject expired, replayed, revoked, malformed, or unauthorized Launch Tokens.

---

## 11. Desktop Player Flow

The Desktop Player is external. The API architecture must serve it without redesigning it.

```mermaid
flowchart TD
    A["OS receives secureedu://play?token=JWT"]
    B["Desktop Player starts"]
    C["Player extracts Launch Token"]
    D["Player calls /api/v1/playback/initialize"]
    E["API validates Launch Token"]
    F["API creates Playback Session"]
    G["API returns sessionAccessToken and Playback Descriptor"]
    H["Player requests manifest/license using session token"]
    I["Player sends heartbeat"]
    J["Player ends session"]

    A --> B --> C --> D --> E --> F --> G --> H --> I --> J
```

Desktop Player API rules:

- Player initialization uses `Authorization: Bearer <playback-jwt>`.
- Runtime calls use `Authorization: Bearer <session-scoped-jwt>`.
- The player must use API-provided `manifestEndpoint` and `licenseEndpoint`.
- The player must not receive real video URLs, CDN URLs, provider source references, or storage paths.
- The player version is validated against API-managed version policy.

---

## 12. Database Flow

SQL Server is the source of truth for token lifecycle, playback sessions, device state, lesson mappings, protected source references, audit logs, failed requests, security events, API keys, configuration, and compatibility policy.

```mermaid
flowchart TD
    Request["API Request"]
    App["Application Service"]
    Unit["Unit of Work / DbContext"]
    Users["Users"]
    ApiKeys["ApiKeys"]
    Tokens["PlaybackTokens"]
    Sessions["PlaybackSessions"]
    Devices["Devices"]
    Mappings["LessonMappings"]
    Sources["VideoSources"]
    Audit["AuditLogs"]
    Failed["FailedRequests"]
    Security["SecurityEvents"]
    Config["Configurations"]
    Versions["PlayerVersions / PluginVersions"]

    Request --> App
    App --> Unit
    Unit --> Users
    Unit --> ApiKeys
    Unit --> Tokens
    Unit --> Sessions
    Unit --> Devices
    Unit --> Mappings
    Unit --> Sources
    Unit --> Audit
    Unit --> Failed
    Unit --> Security
    Unit --> Config
    Unit --> Versions
```

Database write flow for token issuance:

1. Validate API key.
2. Validate plugin version if supplied.
3. Validate entitlement result.
4. Resolve active `LessonMappings` record by `SiteKey` and `TutorLessonId`.
5. Create or resolve API-side `Users` record.
6. Generate Launch Token with unique `jti`.
7. Store `PlaybackTokens` metadata with hashed `jti`.
8. Write audit record.
9. Return raw JWT only in the documented response.

Database write flow for playback initialization:

1. Validate JWT cryptographically.
2. Hash `jti`.
3. Atomically transition `PlaybackTokens.TokenStatus` from `Issued` to `Consumed`.
4. Register or update `Devices`.
5. Validate `PlayerVersions`.
6. Load active `LessonMappings`.
7. Load `VideoSources` internally.
8. Create `PlaybackSessions`.
9. Write audit records and security records when needed.

---

## 13. Entity Relationships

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

    PlaybackTokens {
        guid PlaybackTokenId PK
        string TokenJtiHash UK
        guid UserId FK
        guid DeviceId FK
        guid LessonMappingId FK
        guid IssuedByApiKeyId FK
        string TokenStatus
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

    ApiKeys {
        guid ApiKeyId PK
        string PublicKeyId UK
        string KeyHash UK
        string Status
    }
```

Relationship rules:

- `PlaybackTokens.TokenJtiHash` is unique.
- `PlaybackSessions.PlaybackTokenId` is unique.
- `LessonMappings.SiteKey` plus `TutorLessonId` is unique.
- `VideoSources.SourceReferenceEncrypted` is API-only protected data.
- `ApiKeys.KeyHash` stores a strong hash, never the raw key.

---

## 14. Authentication Flow

```mermaid
flowchart TD
    A["Incoming Request"]
    B{"Endpoint Area"}
    C["API Key Authentication"]
    D["Bearer Playback JWT"]
    E["Bearer Session JWT"]
    F["Admin Authentication"]
    G["Reject Unauthorized"]
    H["Proceed to Authorization"]

    A --> B
    B -->|"Plugin token issuance"| C
    B -->|"Playback initialize"| D
    B -->|"Heartbeat, manifest, license, end"| E
    B -->|"Admin/config/logs"| F
    C --> H
    D --> H
    E --> H
    F --> H
    C --> G
    D --> G
    E --> G
    F --> G
```

Authentication schemes:

- API key authentication for SecureEdu Connector plugin and trusted system clients.
- Bearer Launch Token JWT for playback initialization.
- Bearer session-scoped JWT for Playback Session runtime calls.
- Privileged bearer token or privileged API key for admin operations.

Plugin API key headers:

```text
X-SecureEdu-Key-Id
X-SecureEdu-Key
```

Bearer token header:

```text
Authorization: Bearer <JWT>
```

The API must not use WordPress cookies, WordPress nonces, or WordPress sessions as API authentication.

---

## 15. Authorization Flow

Authorization is layered and must occur before protected source resolution.

```mermaid
sequenceDiagram
    participant Controller as Controller
    participant Authn as Authentication Middleware
    participant Authz as Authorization Service
    participant Version as Version Policy Service
    participant Device as Device Policy Service
    participant Mapping as Lesson Mapping Service
    participant Source as Video Source Service

    Controller->>Authn: Authenticate caller
    Authn-->>Controller: Principal or failure
    Controller->>Authz: Check endpoint scope and use-case policy
    Authz->>Version: Validate plugin or player version
    Authz->>Device: Validate device when applicable
    Authz->>Mapping: Validate active lesson mapping
    Authz-->>Controller: Authorized context
    Controller->>Source: Resolve source only after authorization
```

Authorization rules:

- Token issuance requires API key scope `playback:issue`.
- Playback initialization requires a valid, unused Launch Token.
- Heartbeat, manifest, license, end, and session status require a matching session-scoped token.
- Admin operations require explicit admin scopes such as `devices:read`, `devices:write`, `lessons:write`, `logs:read`, `security-events:read`, `configuration:write`, and `versions:write`.
- Device and version policy may block playback even when token validation succeeds.
- Source resolution must never run for failed authorization.

---

## 16. Dependency Injection

ASP.NET Core dependency injection is the composition root.

```mermaid
classDiagram
    class Controller {
      +UseCaseService
    }

    class ApplicationService {
      +RepositoryInterface
      +JwtService
      +AuditService
      +Clock
    }

    class RepositoryInterface
    class EfRepository
    class JwtService
    class AuditService
    class VideoSourceProvider

    Controller --> ApplicationService
    ApplicationService --> RepositoryInterface
    RepositoryInterface <|.. EfRepository
    ApplicationService --> JwtService
    ApplicationService --> AuditService
    ApplicationService --> VideoSourceProvider
```

DI rules:

- Controllers receive application services through constructor injection.
- Application services receive abstractions through constructor injection.
- Infrastructure registers concrete implementations for repositories, cache, JWT, cryptography, clock, logging, and video source providers.
- Options are bound using strongly typed configuration classes and validated at startup.
- No service should instantiate its dependencies manually.
- Lifetimes must match usage:
  - DbContext and repositories are scoped.
  - Stateless validators and mappers may be singleton or scoped according to dependencies.
  - Cache clients and provider factories may be singleton when thread-safe.
  - Token and cryptography services must be registered with secure key access.

---

## 17. Repository Pattern

Repositories isolate persistence concerns from application workflows.

Required repository abstractions:

- `UserRepository`
- `DeviceRepository`
- `PlaybackTokenRepository`
- `PlaybackSessionRepository`
- `LessonMappingRepository`
- `VideoSourceRepository`
- `ApiKeyRepository`
- `RefreshTokenRepository`
- `AuditLogRepository`
- `FailedRequestRepository`
- `SecurityEventRepository`
- `ConfigurationRepository`
- `PlayerVersionRepository`
- `PluginVersionRepository`

Repository rules:

- Repositories access data only.
- Repositories must not generate JWTs.
- Repositories must not own authorization decisions.
- Repositories must not return raw secrets.
- Repositories must not expose raw protected video source values to controllers.
- Token consumption must be implemented as an atomic persistence operation.
- Source mapping lookups must support `SiteKey` and `TutorLessonId`.

```mermaid
flowchart LR
    AppService["Application Service"]
    RepoInterface["Repository Interface"]
    EfRepo["EF Core Repository"]
    DbContext["SecureEduDbContext"]
    Sql["SQL Server"]

    AppService --> RepoInterface
    RepoInterface --> EfRepo
    EfRepo --> DbContext
    DbContext --> Sql
```

---

## 18. Service Layer

The service layer owns business workflows.

Core application services:

- `PlaybackTokenIssuanceService`: validates plugin token requests and issues Launch Tokens.
- `PlaybackInitializationService`: validates Launch Tokens, consumes tokens, validates devices, resolves mappings, creates sessions, and returns descriptors.
- `PlaybackSessionService`: handles heartbeat, session status, and end-session workflows.
- `PlaybackDeliveryService`: coordinates manifest and license requests through session authorization.
- `JwtValidationService`: validates signatures, issuer, audience, expiration, not-before, algorithms, token purpose, and claims.
- `JwtIssuanceService`: creates Launch Tokens and session-scoped tokens.
- `ReplayProtectionService`: performs atomic token consumption and replay detection.
- `ApiKeyAuthenticationService`: validates plugin and system API keys.
- `PlaybackAuthorizationService`: checks playback policies before source resolution.
- `DeviceRegistrationService`: registers or updates observed Desktop Player devices.
- `DeviceValidationService`: enforces device trust state.
- `VideoSourceResolutionService`: resolves protected sources after authorization.
- `AuditService`: writes audit records.
- `SecurityEventService`: writes high-risk security events.
- `FailedRequestService`: records failed requests.
- `ConfigurationService`: reads safe runtime configuration and manages admin updates.
- `VersionCompatibilityService`: checks plugin and player versions.
- `RateLimitPolicyService`: provides use-case-specific rate limit dimensions.

Service orchestration for playback initialization:

```mermaid
flowchart TD
    Init["PlaybackInitializationService"]
    Jwt["JwtValidationService"]
    Replay["ReplayProtectionService"]
    Authz["PlaybackAuthorizationService"]
    Device["DeviceValidationService"]
    Mapping["LessonMappingService"]
    Source["VideoSourceResolutionService"]
    Session["PlaybackSessionService"]
    Audit["AuditService"]

    Init --> Jwt
    Init --> Replay
    Init --> Device
    Init --> Mapping
    Init --> Authz
    Authz --> Source
    Init --> Session
    Init --> Audit
```

---

## 19. Controller Layer

Controllers expose the documented REST API and stay thin.

Controller groups:

- `AuthController`
- `PlaybackController`
- `LessonMappingsController`
- `HealthController`
- `AdminDevicesController`
- `AdminPlayerVersionsController`
- `PluginController`
- `ConfigurationController`
- `LogsController`

Controller responsibilities:

- Bind route, query, header, and body values.
- Trigger validation.
- Call one application use case.
- Return documented response models.
- Use common error handling for failures.

Controllers must not:

- Contain business rules.
- Query EF Core directly.
- Generate or validate JWTs directly.
- Resolve protected video sources directly.
- Return internal entities.
- Return stack traces or source references.

Controller flow:

```mermaid
sequenceDiagram
    participant Client as Client
    participant Middleware as Middleware
    participant Controller as Controller
    participant Validator as FluentValidator
    participant Service as Application Service
    participant Mapper as Mapper

    Client->>Middleware: HTTP request
    Middleware->>Middleware: Correlation, logging, auth, rate limits
    Middleware->>Controller: Authenticated request
    Controller->>Validator: Validate contract model
    Validator-->>Controller: Valid or validation failure
    Controller->>Service: Execute use case
    Service-->>Controller: Application result
    Controller->>Mapper: Map to response contract
    Controller-->>Client: Documented response
```

---

## 20. DTO Structure

DTOs must preserve the REST_API.md contract.

### Request DTO Categories

Authentication requests:

- `IssuePlaybackTokenRequest`
- `RefreshAccessTokenRequest`
- `RevokeTokenRequest`

Playback requests:

- `InitializePlaybackRequest`
- `PlaybackDeviceDto`
- `HeartbeatRequest`
- `EndPlaybackSessionRequest`
- `LicenseRequest`

Lesson mapping requests:

- `CreateLessonMappingRequest`
- `UpdateLessonMappingRequest`
- `DisableLessonMappingRequest`

Plugin requests:

- `RegisterPluginSiteRequest`
- `PluginCompatibilityRequest`

Configuration requests:

- `UpdateConfigurationRequest`

Admin requests:

- `UpdateDeviceTrustRequest`
- `ManagePlayerVersionRequest`

### Response DTO Categories

Authentication responses:

- `IssuePlaybackTokenResponse`
- `RefreshAccessTokenResponse`
- `RevokeTokenResponse`

Playback responses:

- `InitializePlaybackResponse`
- `PlaybackDescriptorDto`
- `HeartbeatResponse`
- `EndPlaybackSessionResponse`
- `PlaybackSessionResponse`

Lesson responses:

- `LessonMappingResponse`
- `CreateLessonMappingResponse`
- `UpdateLessonMappingResponse`
- `DisableLessonMappingResponse`

Configuration responses:

- `RuntimeConfigurationResponse`
- `UpdateConfigurationResponse`

Logs responses:

- `PagedAuditLogsResponse`
- `PagedFailedRequestsResponse`
- `PagedSecurityEventsResponse`

Common responses:

- `ErrorEnvelope`
- `PagedResponse<T>`
- `HealthResponse`

DTO rules:

- DTOs must not expose internal EF Core entities.
- DTOs must not expose encrypted source references.
- DTOs must not expose API key hashes or token hashes.
- DTOs must use UTC ISO 8601 timestamps.
- Error DTOs must use the documented error envelope.
- Response examples in Swagger must use placeholders for tokens and secrets.

---

## 21. Exception Flow

All exceptions must be converted into safe API responses.

```mermaid
flowchart TD
    A["Exception Thrown"]
    B{"Exception Type"}
    C["ValidationException"]
    D["AuthenticationException"]
    E["AuthorizationException"]
    F["NotFoundException"]
    G["ConflictException"]
    H["RateLimitException"]
    I["Unhandled Exception"]
    J["ExceptionHandlingMiddleware"]
    K["Write safe ErrorEnvelope"]
    L["Serilog safe log"]
    M["FailedRequests / SecurityEvents if needed"]

    A --> B
    B --> C
    B --> D
    B --> E
    B --> F
    B --> G
    B --> H
    B --> I
    C --> J
    D --> J
    E --> J
    F --> J
    G --> J
    H --> J
    I --> J
    J --> K
    J --> L
    J --> M
```

Common error envelope:

```json
{
  "error": {
    "code": "SECUREEDU_ERROR_CODE",
    "message": "Safe user-facing message.",
    "correlationId": "01JABCDEF123456789"
  }
}
```

Exception handling rules:

- Never return stack traces.
- Never return internal exception messages.
- Never return source paths or provider details.
- Never return raw token values.
- Authentication failures must be generic.
- Replay attempts should produce `PLAYBACK_TOKEN_REPLAYED` and security audit records.
- Validation failures must remain deterministic and safe.

---

## 22. Logging Flow

Logging must support operations and security review without leaking secrets.

```mermaid
flowchart LR
    Request["Incoming Request"]
    Correlation["Correlation Middleware"]
    Serilog["Serilog Application Logs"]
    Audit["AuditLogs"]
    Failed["FailedRequests"]
    Security["SecurityEvents"]
    Metrics["Metrics / Traces"]
    Alerts["Alerts"]

    Request --> Correlation
    Correlation --> Serilog
    Correlation --> Audit
    Correlation --> Failed
    Correlation --> Security
    Correlation --> Metrics
    Security --> Alerts
    Failed --> Alerts
```

Logged event categories:

- Token issued.
- Token denied.
- Token consumed.
- Token replay detected.
- Playback session started.
- Playback heartbeat accepted or rejected.
- Playback session ended.
- Video source resolved.
- Access denied.
- Device blocked or revoked.
- API key used, suspended, revoked, or failed.
- Configuration changed.
- Unsupported plugin or player version detected.

Never log:

- Raw JWTs.
- Refresh tokens.
- API key secrets.
- Authorization headers.
- Full `secureedu://play?token=JWT` URLs.
- Real video URLs.
- Provider source references.
- Payment data.
- Stack traces in client-facing responses.

Use:

- Correlation IDs.
- Stable event codes.
- Record IDs instead of token values.
- Hashed IP addresses.
- Hashed user agents.
- Sanitized metadata.

---

## 23. Configuration Flow

Configuration comes from strongly typed options, secure secret providers, database-backed runtime configuration, and admin-managed settings.

```mermaid
flowchart TD
    AppSettings["appsettings.json"]
    Env["Environment Variables"]
    Secrets["Secret Manager"]
    DbConfig["Configurations Table"]
    Options["Strongly Typed Options"]
    Validation["Options Validation"]
    App["Application Services"]
    RuntimeEndpoint["/api/v1/configuration/runtime"]

    AppSettings --> Options
    Env --> Options
    Secrets --> Options
    DbConfig --> App
    Options --> Validation
    Validation --> App
    App --> RuntimeEndpoint
```

Configuration sections:

- `Jwt`
- `Playback`
- `WordPress`
- `VideoSources`
- `Security`
- `RateLimiting`
- `ConnectionStrings`
- `Caching`
- `Logging`
- `Versioning`

Configuration rules:

- Required production configuration must fail fast when missing.
- Insecure production settings must be rejected.
- Sensitive values must come from secure providers or encrypted database fields.
- `/api/v1/configuration/runtime` must return safe runtime configuration only.
- Configuration changes must be audited.
- Configuration must not enable real video URL exposure through WordPress.

---

## 24. Caching Strategy

Caching may improve latency but must never weaken authorization.

Allowed API cache entries:

- Plugin version compatibility.
- Player version compatibility.
- Runtime configuration.
- API key lookup metadata without raw secrets.
- Lesson mapping metadata inside API-controlled infrastructure.
- Token revocation hints.
- Replay denial hints.
- Rate limit counters.

Forbidden API cache entries:

- Raw JWTs.
- Raw API keys.
- Raw refresh tokens.
- Full launch URLs.
- Real video URLs exposed outside API-controlled infrastructure.
- Authorization headers.

```mermaid
flowchart TD
    Request["API Request"]
    Cache["Shared Cache"]
    Db["SQL Server"]
    App["Application Service"]

    Request --> App
    App --> Cache
    Cache -->|"Hit for safe metadata"| App
    Cache -->|"Miss"| Db
    Db --> App
    App -->|"Update safe cache entries"| Cache
```

Caching rules:

- SQL Server remains the source of truth for token consumption.
- Replay protection must be atomic at the database layer.
- Cache TTLs must align with JWT TTL, session TTL, version policy, and configuration policy.
- Cache invalidation must occur on configuration changes, version policy changes, key revocation, device trust changes, and mapping changes.
- Cache keys must be tenant/site aware where `SiteKey` applies.

---

## 25. Playback Delivery Architecture

The API may support different delivery modes behind the same player-safe descriptor contract.

```mermaid
flowchart LR
    Player["Desktop Player"]
    Api["SecureEdu API Session Endpoint"]
    Authz["Session Authorization"]
    Resolver["VideoSourceResolutionService"]
    Provider["Provider Adapter"]
    Source["Protected Source"]

    Player -->|"sessionAccessToken"| Api
    Api --> Authz
    Authz --> Resolver
    Resolver --> Provider
    Provider --> Source
    Provider --> Api
    Api -->|"Player-safe response"| Player
```

Delivery rules:

- Manifest and license requests must validate session scope.
- Segment references in manifests must point back to API session endpoints.
- Provider-specific URLs, paths, tokens, or references must not be exposed unless explicitly player-safe and documented.
- Any provider-specific short-lived ticket must be scoped, time-limited, and not equivalent to a reusable real source URL.

---

## 26. Scalability Strategy

The API must support horizontal scaling.

```mermaid
flowchart LR
    Plugin["SecureEdu Connector"]
    Player["Desktop Player"]
    Gateway["Load Balancer / API Gateway"]
    Api1["API Node 1"]
    Api2["API Node 2"]
    ApiN["API Node N"]
    Cache["Shared Cache"]
    Sql["SQL Server"]
    AuditQueue["Audit Queue"]
    Logs["Central Logs"]
    Providers["Video Providers"]

    Plugin --> Gateway
    Player --> Gateway
    Gateway --> Api1
    Gateway --> Api2
    Gateway --> ApiN
    Api1 --> Cache
    Api2 --> Cache
    ApiN --> Cache
    Api1 --> Sql
    Api2 --> Sql
    ApiN --> Sql
    Api1 --> AuditQueue
    Api2 --> AuditQueue
    ApiN --> AuditQueue
    AuditQueue --> Logs
    Api1 --> Providers
    Api2 --> Providers
    ApiN --> Providers
```

Scaling principles:

- API nodes should be stateless.
- SQL Server is the source of truth for token consumption and session creation.
- Shared cache accelerates reads and rate limits but does not replace database correctness.
- Audit writes may be queued where appropriate.
- Security-critical token transitions must remain strongly consistent.
- Heartbeat writes should be bounded and throttled.
- High-volume logs should support retention, archiving, and partitioning.
- Tenant boundaries must be explicit through `SiteKey`.

High-frequency paths:

- `POST /api/v1/auth/playback-token`
- `POST /api/v1/playback/initialize`
- `POST /api/v1/playback/sessions/{playbackSessionId}/heartbeat`
- `GET /api/v1/playback/sessions/{playbackSessionId}/manifest`
- `POST /api/v1/playback/sessions/{playbackSessionId}/license`

---

## 27. Security Architecture

Security is layered from transport through source resolution.

```mermaid
flowchart TD
    L1["HTTPS"]
    L2["Correlation and Request Validation"]
    L3["Authentication"]
    L4["Endpoint Scope Authorization"]
    L5["Version Policy"]
    L6["Device Policy"]
    L7["JWT Validation"]
    L8["Replay Protection"]
    L9["Playback Authorization"]
    L10["API-only Source Resolution"]
    L11["Audit and Security Events"]

    L1 --> L2 --> L3 --> L4 --> L5 --> L6 --> L7 --> L8 --> L9 --> L10 --> L11
```

Security rules:

- HTTPS is mandatory in production.
- JWT signing keys, API keys, refresh tokens, encryption keys, and provider credentials are secrets.
- Protected source references must be encrypted at rest.
- API keys and refresh tokens are stored only as strong hashes.
- Device identifiers and fingerprints are stored as hashes.
- Client IP and user agent values used for correlation should be hashed.
- Unsupported or vulnerable plugin/player versions may be blocked.
- Replay attempts must be audited and escalated.
- Admin operations must be scoped and audited.

---

## 28. Future Expansion

Future expansion must preserve the existing plugin contract.

Supported future expansion areas:

- Additional protected video providers.
- Multi-tenant configuration and policies.
- Advanced device trust and attestation.
- Advanced analytics and reporting.
- Centralized SIEM integration.
- Provider-specific DRM or license adapters.
- Background audit processing.
- Additional LMS or commerce integrations through new plugins or integration layers.
- White label configuration.
- Cloud licensing.
- Remote configuration.
- Enterprise policy controls.

Future expansion rules:

- Do not require the existing plugin to send video URLs.
- Do not change `secureedu://play?token=JWT`.
- Do not rename v1 endpoints.
- Do not change documented request payloads.
- Do not replace Launch Token with a session-first design.
- Add new features through optional fields, new endpoints, or new API versions when necessary.
- Keep video provider logic behind `VideoSourceResolutionService` and provider adapters.

---

## 29. End-To-End Sequence Diagram

```mermaid
sequenceDiagram
    autonumber
    participant Browser as Student Browser
    participant WP as WordPress + SecureEdu Connector
    participant Tutor as Tutor LMS Pro
    participant Woo as WooCommerce
    participant API as SecureEdu API
    participant DB as SQL Server
    participant Player as Desktop Player
    participant Provider as Protected Video Provider

    Browser->>WP: Open lesson
    WP->>Tutor: Resolve lesson and course
    WP->>Tutor: Validate lesson access
    WP->>Woo: Validate entitlement if required
    WP->>API: POST /api/v1/auth/playback-token
    API->>DB: Validate API key and plugin version
    API->>DB: Validate active LessonMapping
    API->>DB: Store PlaybackToken metadata
    API-->>WP: playbackToken, expiresAt, launchUrl, correlationId
    WP-->>Browser: Launch secureedu://play?token=JWT
    Browser->>Player: Open protocol URL
    Player->>API: POST /api/v1/playback/initialize
    API->>DB: Validate and consume token atomically
    API->>DB: Validate device and player version
    API->>DB: Create PlaybackSession
    API->>Provider: Resolve source internally
    API-->>Player: sessionAccessToken and PlaybackDescriptor
    Player->>API: GET manifest with session token
    API->>Provider: Fetch or transform player-safe manifest
    API-->>Player: Player-safe manifest
    Player->>API: POST heartbeat
    API->>DB: Update LastHeartbeatAt
    Player->>API: POST end
    API->>DB: Mark session terminal
```

---

## 30. Architecture Completion Criteria

The backend architecture is complete only when it supports:

- Exact plugin token issuance request payload.
- Exact token issuance response payload.
- Exact Desktop Player protocol launch format.
- Exact playback initialization endpoint and request payload.
- Launch Token validation and single-use consumption.
- Playback Session creation after valid Launch Token submission.
- Session-scoped runtime endpoints.
- Lesson mapping resolution without WordPress database access.
- Protected source resolution only inside API-controlled infrastructure.
- Device validation and heartbeat.
- SQL Server persistence model from DATABASE.md.
- Serilog application logging and durable audit/security records.
- Safe error envelope from REST_API.md.
- Versioned endpoints under `/api/v1`.
- Swagger documentation without real secrets.
- Clean Architecture layering.
- Dependency Injection.
- Repository Pattern.
- Service Layer orchestration.
- Contract tests guarding plugin compatibility.

---

## 31. Final Architecture Rule

If any implementation decision conflicts with the existing SecureEdu Connector plugin workflow, the REST API specification, the database specification, or the security invariants, the implementation decision must be rejected.

The SecureEdu API architecture succeeds only when the existing production SecureEdu Connector plugin can use it without modification.
