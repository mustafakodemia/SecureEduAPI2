# SecureEdu System Architecture

## Overall Architecture

SecureEdu is composed of two owned systems and one external system:

- **SecureEdu Connector:** WordPress plugin for Tutor LMS Pro, WooCommerce, Elementor compatibility, student access checks, and Desktop Player launch.
- **SecureEdu API:** ASP.NET Core .NET 9 backend for JWT validation, playback authorization, lesson-to-video-source resolution, audit logging, and player-facing services.
- **Desktop Player:** Existing external application launched through `secureedu://play?token=JWT`.

The Desktop Player is not redesigned by this project. The plugin never knows, stores, logs, renders, caches, or transmits the real video URL. The plugin only works with lesson IDs and authorization context.

```mermaid
flowchart LR
    Student["Student Browser"]
    WP["WordPress<br/>SecureEdu Connector"]
    Tutor["Tutor LMS Pro"]
    Woo["WooCommerce"]
    Player["Desktop Player<br/>External App"]
    API["SecureEdu API<br/>ASP.NET Core .NET 9"]
    DB["SecureEdu Database"]
    Storage["Protected Video Source<br/>Internal to API"]

    Student --> WP
    WP --> Tutor
    WP --> Woo
    WP -->|"secureedu://play?token=JWT"| Player
    Player -->|"JWT validation and playback requests"| API
    API --> DB
    API --> Storage

    WP -. "Lesson ID only" .-> API
    WP -. "No video URL" .- Storage
```

## Plugin Architecture

The SecureEdu Connector is a WordPress integration layer. It must remain thin, explicit, and independent from real video storage.

Primary plugin responsibilities:

- Detect current Tutor LMS lesson context.
- Resolve the current WordPress user and course context.
- Check Tutor LMS lesson access.
- Check WooCommerce entitlement where applicable.
- Generate or request a short-lived playback JWT according to the configured trust model.
- Render a secure launch action that opens the Desktop Player protocol.
- Provide admin settings for API endpoint, issuer configuration, public identifiers, and operational options.
- Avoid exposing any real media source.

The plugin must not:

- Read Tutor LMS video source fields for playback.
- Expose attachment URLs.
- Expose upload paths.
- Resolve MP4 paths.
- Cache real video locations.
- Implement Desktop Player behavior.

```mermaid
classDiagram
    class SecureEduConnectorPlugin {
        +bootstrap()
        +registerHooks()
    }

    class LessonContextResolver {
        +getCurrentLessonId()
        +getCourseId()
    }

    class TutorAccessService {
        +canUserAccessLesson()
    }

    class WooCommerceEntitlementService {
        +hasValidEntitlement()
    }

    class PlaybackLaunchService {
        +createLaunchUrl()
    }

    class JwtIssueClient {
        +requestPlaybackToken()
    }

    class PluginSettingsRepository {
        +getApiBaseUrl()
        +getIssuerConfig()
    }

    class AdminSettingsController {
        +renderSettings()
        +saveSettings()
    }

    SecureEduConnectorPlugin --> LessonContextResolver
    SecureEduConnectorPlugin --> TutorAccessService
    SecureEduConnectorPlugin --> WooCommerceEntitlementService
    SecureEduConnectorPlugin --> PlaybackLaunchService
    PlaybackLaunchService --> JwtIssueClient
    JwtIssueClient --> PluginSettingsRepository
    AdminSettingsController --> PluginSettingsRepository
```

## API Architecture

The SecureEdu API owns all playback-sensitive operations. It validates player requests, authorizes playback, resolves lesson IDs to protected video sources, and records security-relevant events.

Primary API responsibilities:

- Validate playback JWTs.
- Enforce issuer, audience, signature, expiration, and replay policy.
- Authorize the student, lesson, course, and entitlement state.
- Resolve lesson IDs to video source records.
- Return only player-safe playback data through API-mediated session endpoints.
- Hide internal storage paths from unauthorized callers.
- Provide audit logs and operational telemetry.

```mermaid
flowchart TB
    Controllers["SecureEdu.Api<br/>Controllers and Middleware"]
    App["SecureEdu.Application<br/>Use Cases and Services"]
    Domain["SecureEdu.Domain<br/>Entities and Rules"]
    Infra["SecureEdu.Infrastructure<br/>Repositories and Providers"]
    Db["Database"]
    Cache["Cache"]
    Logs["Logging and Audit Sink"]
    Video["Protected Video Provider"]

    Controllers --> App
    App --> Domain
    App --> Infra
    Infra --> Db
    Infra --> Cache
    Infra --> Logs
    Infra --> Video
```

## Communication Flow

All communication follows strict trust boundaries.

```mermaid
sequenceDiagram
    participant Student as Student Browser
    participant Plugin as SecureEdu Connector
    participant Tutor as Tutor LMS Pro
    participant Woo as WooCommerce
    participant Player as Desktop Player
    participant API as SecureEdu API

    Student->>Plugin: Open lesson page
    Plugin->>Tutor: Read lesson and course context
    Plugin->>Tutor: Verify lesson availability
    Plugin->>Woo: Verify entitlement if required
    Plugin->>Plugin: Build JWT request using lesson ID only
    Plugin-->>Student: Render launch action
    Student->>Player: Open secureedu://play?token=JWT
    Player->>API: Submit JWT for playback initialization
    API->>API: Validate and authorize token
    API-->>Player: Return player-safe playback response
```

## JWT Lifecycle

JWTs are short-lived playback launch tokens. They are not storage tokens, download tokens, or media URLs.

```mermaid
stateDiagram-v2
    [*] --> Requested
    Requested --> Issued: User, lesson, and entitlement allowed
    Requested --> Denied: Access check failed
    Issued --> Launched: secureedu://play?token=JWT
    Launched --> Validating: Player calls API
    Validating --> Accepted: Signature, issuer, audience, expiry, replay checks pass
    Validating --> Rejected: Any validation check fails
    Accepted --> Consumed: Playback session initialized
    Consumed --> Expired
    Issued --> Expired: TTL elapsed
    Rejected --> [*]
    Expired --> [*]
    Denied --> [*]
```

JWT claims may include only required playback authorization context:

- Student/user identifier.
- Lesson ID.
- Course ID when needed.
- Issuer.
- Audience.
- Issued-at time.
- Expiration time.
- Unique token ID.

JWT claims must never include real video URLs, MP4 paths, upload paths, Tutor LMS storage paths, attachment URLs, CDN URLs, payment data, or unnecessary personal data.

## Lesson Playback Flow

```mermaid
sequenceDiagram
    participant Browser as Student Browser
    participant Plugin as SecureEdu Connector
    participant Tutor as Tutor LMS Pro
    participant Woo as WooCommerce
    participant Player as Desktop Player
    participant API as SecureEdu API
    participant Resolver as VideoSourceResolver
    participant Source as Protected Video Source

    Browser->>Plugin: Request lesson page
    Plugin->>Tutor: Get lesson ID
    Plugin->>Tutor: Confirm course and lesson access
    Plugin->>Woo: Confirm purchase or subscription access
    Plugin->>Plugin: Create launch token with lesson ID
    Plugin-->>Browser: Provide Desktop Player launch link
    Browser->>Player: secureedu://play?token=JWT
    Player->>API: Initialize playback with JWT
    API->>API: Validate token
    API->>Resolver: Resolve lesson ID
    Resolver->>Source: Locate protected source
    Source-->>Resolver: Internal source metadata
    Resolver-->>API: Player-safe playback descriptor
    API-->>Player: Session token and API playback endpoints
    Player->>API: Request manifest, segments, or license by session endpoint
    API->>Source: Resolve protected provider details internally
    API-->>Player: Player-safe playback data
```

## Desktop Protocol Flow

The only supported Desktop Player launch format is:

```text
secureedu://play?token=JWT
```

```mermaid
flowchart TD
    A["Student clicks secure lesson launch"]
    B["Browser invokes secureedu:// protocol"]
    C["Operating system opens Desktop Player"]
    D["Desktop Player extracts JWT"]
    E["Desktop Player calls SecureEdu API"]
    F["API validates JWT"]
    G["API initializes playback session"]

    A --> B --> C --> D --> E --> F --> G
```

Protocol rules:

- The protocol URL must contain a JWT and no real video URL.
- The full protocol URL must not be logged.
- The JWT must be short-lived.
- The player must validate through the API before playback.

## Authentication Flow

Authentication has separate concerns in WordPress and the API.

```mermaid
flowchart LR
    User["Authenticated WordPress User"]
    WP["WordPress Session"]
    Plugin["SecureEdu Connector"]
    Token["Playback JWT"]
    Player["Desktop Player"]
    API["SecureEdu API"]

    User --> WP
    WP --> Plugin
    Plugin --> Token
    Token --> Player
    Player --> API
```

WordPress authentication:

- Uses the standard WordPress logged-in user session.
- Must rely on WordPress capability and nonce checks for admin actions.
- Must not expose sensitive playback secrets to the browser.

API authentication:

- Uses JWT validation for player-facing playback requests.
- Uses configured trust credentials for plugin-to-API token issuance when applicable.
- Must reject unauthenticated or malformed requests before lesson source resolution.

## Authorization Flow

Authorization is layered and must happen before playback token issuance and before source resolution.

```mermaid
flowchart TD
    A["Current User"]
    B["Lesson ID"]
    C["Tutor LMS Access Check"]
    D["WooCommerce Entitlement Check"]
    E["JWT Issuance Allowed"]
    F["Desktop Player API Request"]
    G["JWT Validation"]
    H["API Playback Authorization"]
    I["Lesson Source Resolution"]

    A --> C
    B --> C
    C --> D
    D --> E
    E --> F
    F --> G
    G --> H
    H --> I
```

Authorization rules:

- If Tutor LMS denies access, no JWT is issued.
- If WooCommerce entitlement is required and invalid, no JWT is issued.
- If JWT validation fails, the API must not resolve the video source.
- If API authorization fails, the API must not return playback data.
- After playback initialization, the Desktop Player must retrieve manifests, segments, licenses, or equivalent playback data only through session-scoped SecureEdu API endpoints.

## REST API Flow

The API must expose versioned, explicit, stable endpoints. Endpoint names are architectural contracts and should be finalized during API design, but all flows must remain versioned.

```mermaid
sequenceDiagram
    participant Client as Desktop Player or Plugin
    participant Middleware as API Middleware
    participant Controller as Versioned Controller
    participant Service as Application Service
    participant Repository as Repository
    participant Provider as Video Provider

    Client->>Middleware: HTTPS request
    Middleware->>Middleware: Correlation, rate limit, authentication
    Middleware->>Controller: Valid request context
    Controller->>Controller: Validate request model
    Controller->>Service: Execute use case
    Service->>Repository: Load required records
    Service->>Provider: Resolve protected source when authorized
    Service-->>Controller: Response model
    Controller-->>Client: Safe API response
```

REST API rules:

- Validate inputs at the boundary.
- Authenticate before application use cases.
- Authorize before source resolution.
- Return safe error responses.
- Never leak internal paths, storage details, or stack traces.

## Database Flow

The API database stores operational data required for authorization, source mapping, replay protection, audit, and configuration. WordPress remains the source for WordPress/Tutor/WooCommerce context unless intentionally synchronized through a defined integration.

```mermaid
erDiagram
    STUDENT ||--o{ PLAYBACK_SESSION : starts
    LESSON ||--o{ VIDEO_SOURCE_MAPPING : maps_to
    PLAYBACK_TOKEN ||--o| PLAYBACK_SESSION : initializes
    PLAYBACK_TOKEN ||--o{ AUDIT_EVENT : produces
    LESSON ||--o{ AUDIT_EVENT : referenced_by

    STUDENT {
        string student_id
        string external_user_ref
    }

    LESSON {
        string lesson_id
        string course_id
    }

    VIDEO_SOURCE_MAPPING {
        string lesson_id
        string provider_key
        string protected_source_ref
    }

    PLAYBACK_TOKEN {
        string token_id
        string student_id
        string lesson_id
        datetime issued_at
        datetime expires_at
        string status
    }

    PLAYBACK_SESSION {
        string session_id
        string token_id
        datetime started_at
        string status
    }

    AUDIT_EVENT {
        string event_id
        string event_type
        datetime occurred_at
        string correlation_id
    }
```

Database rules:

- Store protected source references only in API-controlled persistence.
- Do not store real video URLs in WordPress plugin tables or options.
- Index token ID, lesson ID, student ID, and session identifiers.
- Keep audit data sufficient for security review without logging secrets.

## Logging Flow

Logging must support security review while avoiding sensitive data leakage.

```mermaid
flowchart LR
    Plugin["SecureEdu Connector"]
    API["SecureEdu API"]
    Audit["Audit Events"]
    AppLogs["Application Logs"]
    Metrics["Metrics"]
    Alerts["Security Alerts"]

    Plugin -->|"safe operational events"| AppLogs
    API -->|"token issuance and validation outcomes"| Audit
    API -->|"errors without secrets"| AppLogs
    API -->|"latency and status metrics"| Metrics
    Audit --> Alerts
    Metrics --> Alerts
```

Logging rules:

- Do not log JWT values.
- Do not log full protocol URLs.
- Do not log real video sources.
- Do not log Authorization headers.
- Include correlation IDs for support and incident response.
- Record denied access and replay attempts as audit events.

## Caching Flow

Caching is allowed only when it does not weaken authorization or reveal protected media locations.

```mermaid
flowchart TD
    A["Plugin Configuration Cache"]
    B["Lesson Access Decision Cache"]
    C["API Token Replay Cache"]
    D["API Source Mapping Cache"]
    E["Protected Video URL"]

    A --> B
    C --> D
    D -. "API only" .-> E
    B -. "No video data" .- E
```

Caching rules:

- Plugin caches may contain non-sensitive settings and safe derived access decisions.
- Plugin caches must never contain real video URLs.
- API caches may contain protected source mapping only inside trusted API infrastructure.
- Replay protection cache must be shared across horizontally scaled API nodes.
- Cache expiration must align with authorization and JWT TTL rules.

## Security Layers

```mermaid
flowchart TB
    L1["Transport Security<br/>HTTPS"]
    L2["WordPress Session and Nonces"]
    L3["Tutor LMS Access Rules"]
    L4["WooCommerce Entitlement Rules"]
    L5["JWT Signature and Claims"]
    L6["API Rate Limiting"]
    L7["Replay Protection"]
    L8["Playback Authorization"]
    L9["API-only Video Source Resolution"]
    L10["Audit and Alerting"]

    L1 --> L2 --> L3 --> L4 --> L5 --> L6 --> L7 --> L8 --> L9 --> L10
```

Security invariants:

- The plugin never knows the real video URL.
- The browser never receives the real video URL.
- The API resolves video source only after authentication and authorization.
- Secrets are never committed to source control.
- Sensitive values are never logged.

## Folder Structures

Repository structure:

```text
/wordpress-plugin
/api
/docs
/tests
PROJECT_RULES.md
SYSTEM_ARCHITECTURE.md
```

WordPress plugin structure:

```text
/wordpress-plugin
  /assets
    /css
    /js
    /images
  /includes
    /Admin
    /Auth
    /Integration
    /Launch
    /Settings
    /Support
  /languages
  /templates
  /tests
  secureedu-connector.php
```

API structure:

```text
/api
  /src
    /SecureEdu.Api
      /Controllers
      /Middleware
      /Contracts
      /Configuration
    /SecureEdu.Application
      /Playback
      /Authorization
      /Tokens
      /Logging
      /Interfaces
    /SecureEdu.Domain
      /Lessons
      /Students
      /Playback
      /Tokens
      /Audit
    /SecureEdu.Infrastructure
      /Persistence
      /Repositories
      /VideoSources
      /Caching
      /Logging
      /Configuration
  /tests
    /SecureEdu.Api.Tests
    /SecureEdu.Application.Tests
    /SecureEdu.Domain.Tests
```

## Dependency Graph

```mermaid
flowchart TD
    WPPlugin["SecureEdu Connector"]
    WP["WordPress"]
    Tutor["Tutor LMS Pro"]
    Woo["WooCommerce"]
    Elementor["Elementor"]
    API["SecureEdu API"]
    ApiLayer["SecureEdu.Api"]
    AppLayer["SecureEdu.Application"]
    DomainLayer["SecureEdu.Domain"]
    InfraLayer["SecureEdu.Infrastructure"]
    Player["Desktop Player"]

    WPPlugin --> WP
    WPPlugin --> Tutor
    WPPlugin --> Woo
    WPPlugin -. "compatible with" .-> Elementor
    WPPlugin -. "JWT launch only" .-> Player
    Player --> API
    ApiLayer --> AppLayer
    AppLayer --> DomainLayer
    AppLayer --> InfraLayer
    InfraLayer --> DomainLayer
```

Dependency rules:

- Plugin depends on WordPress, Tutor LMS Pro, WooCommerce, and optional Elementor compatibility.
- Plugin does not depend on Desktop Player internals.
- Desktop Player depends on the API contract, not WordPress internals.
- API application layer depends on domain rules and infrastructure interfaces.
- Infrastructure depends on external systems and implements application interfaces.

## Service Layer

Service layer responsibilities are split by system.

Plugin services:

- `LessonContextResolver`: Finds the Tutor LMS lesson and course context.
- `TutorAccessService`: Determines Tutor LMS access.
- `WooCommerceEntitlementService`: Determines commerce-based entitlement.
- `PlaybackLaunchService`: Coordinates token creation and protocol launch URL generation.
- `JwtIssueClient`: Communicates with the API for token issuance when API-issued tokens are used.
- `PluginSettingsService`: Reads validated plugin configuration.

API application services:

- `PlaybackInitializationService`: Orchestrates player startup requests.
- `JwtValidationService`: Validates signatures, claims, expiry, issuer, audience, and replay rules.
- `PlaybackAuthorizationService`: Confirms the authenticated playback request is allowed.
- `VideoSourceResolutionService`: Resolves lesson IDs to protected source references after authorization.
- `AuditService`: Records security-relevant events.
- `TokenRevocationService`: Supports denylist and operational revocation.

```mermaid
classDiagram
    class PlaybackInitializationService {
        +initializePlayback()
    }

    class JwtValidationService {
        +validate()
    }

    class PlaybackAuthorizationService {
        +authorize()
    }

    class VideoSourceResolutionService {
        +resolveByLessonId()
    }

    class AuditService {
        +record()
    }

    class TokenRevocationService {
        +isRevoked()
    }

    PlaybackInitializationService --> JwtValidationService
    PlaybackInitializationService --> PlaybackAuthorizationService
    PlaybackInitializationService --> VideoSourceResolutionService
    PlaybackInitializationService --> AuditService
    JwtValidationService --> TokenRevocationService
```

## Repository Layer

Repositories hide persistence details from application services.

API repositories:

- `LessonRepository`: Loads API-known lesson references and course relationships.
- `VideoSourceMappingRepository`: Loads API-controlled lesson-to-source mappings.
- `PlaybackTokenRepository`: Stores token lifecycle, replay, revocation, and status records when required.
- `PlaybackSessionRepository`: Stores playback session state.
- `AuditEventRepository`: Persists audit events.
- `ConfigurationRepository`: Loads operational configuration where database-backed settings are required.

Plugin repositories:

- `PluginSettingsRepository`: Wraps WordPress options.
- `UserMetaRepository`: Wraps safe WordPress user metadata access when needed.
- `LaunchStateRepository`: Stores non-sensitive, temporary launch state if required.

Repository rules:

- Repositories must not bypass authorization rules.
- WordPress repositories must not store video source data.
- API repositories that load protected source references must only be used after authorization checks.

## Class Responsibilities

```mermaid
classDiagram
    class SecureEduConnectorPlugin {
        +register activation hooks
        +register WordPress hooks
        +wire plugin services
    }

    class LessonContextResolver {
        +read Tutor lesson context
        +return lesson ID and course ID
    }

    class AccessCoordinator {
        +combine Tutor and WooCommerce access decisions
        +return playback eligibility
    }

    class PlaybackLaunchService {
        +build JWT launch workflow
        +return secureedu protocol URL
    }

    class PlaybackController {
        +accept player initialization request
        +return safe playback response
    }

    class PlaybackInitializationService {
        +validate token
        +authorize playback
        +resolve source
        +record audit events
    }

    class VideoSourceResolver {
        +map lesson ID to protected source
        +hide internal storage details
    }

    class AuditEventWriter {
        +write security events
        +exclude secrets
    }

    SecureEduConnectorPlugin --> LessonContextResolver
    SecureEduConnectorPlugin --> AccessCoordinator
    SecureEduConnectorPlugin --> PlaybackLaunchService
    PlaybackController --> PlaybackInitializationService
    PlaybackInitializationService --> VideoSourceResolver
    PlaybackInitializationService --> AuditEventWriter
```

Class responsibility rules:

- Controllers handle HTTP concerns only.
- Services own business workflows.
- Repositories own persistence access.
- Domain objects own invariant rules.
- Templates render safe output only.
- No class outside the API video source layer may expose real video locations.

## Future Scalability

The architecture must support growth without changing the plugin contract.

Scalability goals:

- Support multiple protected video providers.
- Support horizontal API scaling.
- Support shared cache-backed replay protection.
- Support centralized token revocation.
- Support multi-tenant configuration.
- Support versioned API contracts.
- Support background audit processing.
- Support future LMS and commerce integrations without changing Desktop Player protocol.

```mermaid
flowchart LR
    Plugin["SecureEdu Connector"]
    Player["Desktop Player"]
    Gateway["API Gateway or Load Balancer"]
    API1["API Node 1"]
    API2["API Node 2"]
    API3["API Node N"]
    SharedCache["Shared Cache<br/>Replay and Revocation"]
    Database["Primary Database"]
    AuditQueue["Audit Queue"]
    Providers["Video Providers"]

    Plugin --> Player
    Player --> Gateway
    Gateway --> API1
    Gateway --> API2
    Gateway --> API3
    API1 --> SharedCache
    API2 --> SharedCache
    API3 --> SharedCache
    API1 --> Database
    API2 --> Database
    API3 --> Database
    API1 --> AuditQueue
    API2 --> AuditQueue
    API3 --> AuditQueue
    API1 --> Providers
    API2 --> Providers
    API3 --> Providers
```

Future changes must preserve these fixed contracts:

- The plugin passes lesson identity and authorization context, never video source data.
- The Desktop Player launches with `secureedu://play?token=JWT`.
- The API validates and authorizes before resolving sources.
- Versioned API contracts protect compatibility across releases.
