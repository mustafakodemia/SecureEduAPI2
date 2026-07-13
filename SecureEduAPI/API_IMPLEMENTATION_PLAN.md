# SecureEdu API Implementation Plan

Version: 1.0.0

Status: Backend API Implementation Roadmap

Reference Documents:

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
- API_DATABASE.md
- API_ENDPOINTS.md
- API_SECURITY.md

---

## 1. Purpose

This document defines the milestone-based implementation roadmap for SecureEdu API.

This document is documentation only. It does not implement code, scaffold projects, generate configuration, create migrations, or change API behavior.

The SecureEdu API must remain fully compatible with the existing production SecureEdu Connector WordPress plugin and the external SecureEdu Desktop Player.

The fixed launch contract is:

```text
secureedu://play?token=JWT
```

The API implementation must preserve these rules:

- The plugin sends lesson identity and entitlement context only.
- The plugin never sends or receives real video URLs.
- The API owns Launch Token issuance, validation, replay protection, Playback Session creation, device validation, heartbeat, logging, audit, security, and protected source resolution.
- The API must not read WordPress, Tutor LMS, WooCommerce, Elementor, or WordPress media databases.
- The API must not rename documented endpoints, change request payloads, replace Launch Tokens with sessions, or introduce an incompatible authentication model.

---

## 2. Development Principles

Milestones must be completed in order.

No milestone may break a previous milestone.

No milestone may implement future milestone behavior early.

Every milestone must preserve Clean Architecture boundaries:

- `SecureEdu.Api` owns HTTP concerns.
- `SecureEdu.Application` owns use cases and orchestration.
- `SecureEdu.Domain` owns entities, value objects, enums, and invariants.
- `SecureEdu.Infrastructure` owns EF Core, SQL Server, repositories, external providers, caching, logging sinks, cryptography, and configuration providers.

Security-sensitive behavior must be tested with negative cases before production use.

Contract tests must protect documented endpoint names, payloads, authentication schemes, and response envelopes.

---

## 3. Milestone Overview

The API project is divided into fifteen milestones:

1. Bootstrap
2. Infrastructure
3. Domain
4. Application
5. Repositories
6. Authentication
7. Launch
8. Playback
9. Devices
10. Heartbeat
11. Logging
12. Security
13. Swagger
14. Testing
15. Packaging

---

## Milestone 1: Bootstrap

### Objectives

Create the API solution foundation without business behavior.

Establish the .NET 9 ASP.NET Core Web API solution structure, Clean Architecture project boundaries, baseline dependency direction, build configuration, and minimal health surface.

This milestone must not implement token issuance, playback initialization, replay protection, source resolution, device validation, or admin workflows.

### Files

Planned areas:

- `/api/SecureEdu.sln`
- `/api/src/SecureEdu.Api`
- `/api/src/SecureEdu.Application`
- `/api/src/SecureEdu.Domain`
- `/api/src/SecureEdu.Infrastructure`
- `/api/tests/SecureEdu.Api.Tests`
- `/api/tests/SecureEdu.Application.Tests`
- `/api/tests/SecureEdu.Domain.Tests`
- `/api/tests/SecureEdu.Infrastructure.Tests`
- `/api/tests/SecureEdu.Contract.Tests`
- `/api/src/SecureEdu.Api/Program.cs`
- `/api/src/SecureEdu.Api/Configuration`
- `/api/src/SecureEdu.Api/Middleware`
- `/api/src/SecureEdu.Api/Controllers/Health`

### Dependencies

None.

### Deliverables

- Buildable .NET 9 solution.
- Clean Architecture project references.
- API host startup path.
- Dependency Injection composition root.
- Baseline environment configuration.
- Liveness and readiness endpoint shell matching documented route names.
- Common error envelope type.
- Correlation ID middleware shell.
- Test project structure.

### Estimated Size

20-30 files.

5-10 foundational classes or records.

### Testing

- Solution builds.
- Project dependency direction is valid.
- API host starts in development configuration.
- Health routes are reachable.
- Common error envelope serialization shape is stable.
- No business workflows are exposed.

### Review Checklist

- No token issuance implemented.
- No playback initialization implemented.
- No source resolution implemented.
- No WordPress database access introduced.
- No real secrets committed.
- Project names and namespaces use `SecureEdu`.
- Controllers remain thin.
- Dependency direction matches architecture.

### Risk Assessment

Low.

Primary risk is incorrect solution structure causing later milestones to fight the architecture.

---

## Milestone 2: Infrastructure

### Objectives

Establish infrastructure foundations required by later milestones.

Define configuration binding, options validation, EF Core setup boundaries, SQL Server provider registration, clock abstraction, cryptography abstraction, caching abstraction, external provider abstraction, and Serilog bootstrap configuration.

This milestone prepares infrastructure. It must not implement business workflows or expose protected source data.

### Files

Planned areas:

- `/api/src/SecureEdu.Infrastructure/Persistence`
- `/api/src/SecureEdu.Infrastructure/Configuration`
- `/api/src/SecureEdu.Infrastructure/Clock`
- `/api/src/SecureEdu.Infrastructure/Cryptography`
- `/api/src/SecureEdu.Infrastructure/Caching`
- `/api/src/SecureEdu.Infrastructure/Logging`
- `/api/src/SecureEdu.Infrastructure/VideoSources`
- `/api/src/SecureEdu.Application/Abstractions/Persistence`
- `/api/src/SecureEdu.Application/Abstractions/Security`
- `/api/src/SecureEdu.Application/Abstractions/Caching`
- `/api/src/SecureEdu.Application/Abstractions/Logging`
- `/api/src/SecureEdu.Application/Abstractions/VideoSources`
- `/api/src/SecureEdu.Application/Abstractions/Time`

### Dependencies

- Milestone 1: Bootstrap

### Deliverables

- Strongly typed option models for `Jwt`, `Playback`, `WordPress`, `VideoSources`, `Security`, `RateLimiting`, `ConnectionStrings`, `Caching`, `Logging`, and `Versioning`.
- Startup validation strategy for required configuration.
- EF Core DbContext registration plan.
- SQL Server persistence boundary.
- Secure secret-provider abstraction.
- Hashing and encryption abstractions.
- Time provider abstraction.
- Safe cache abstraction.
- Video source provider abstraction.
- Serilog bootstrap and redaction policy outline.

### Estimated Size

25-40 files.

15-25 infrastructure and abstraction types.

### Testing

- Options validation rejects missing required production settings.
- Options validation rejects insecure production settings.
- Infrastructure registrations resolve without circular dependencies.
- Secret values are not returned through safe runtime configuration.
- Clock abstraction can be controlled in tests.
- Logging configuration avoids raw token and Authorization header capture.

### Review Checklist

- Infrastructure does not own business authorization.
- Infrastructure does not generate JWTs directly for controllers.
- Sensitive configuration is not exposed.
- No raw video source references are mapped into public contracts.
- No direct WordPress, Tutor LMS, WooCommerce, or Elementor access is introduced.
- Cache rules forbid raw JWTs, API keys, refresh tokens, full launch URLs, and real video URLs.

### Risk Assessment

Medium.

Primary risks are insecure configuration defaults, leaking secrets through options, and coupling infrastructure to application workflows too early.

---

## Milestone 3: Domain

### Objectives

Model API-owned business concepts and invariants.

Define domain entities, value objects, enums, and domain rules for sites, users, courses, lessons, lesson mappings, video sources, API keys, Launch Tokens, Playback Sessions, devices, heartbeats, refresh tokens, configuration, versions, audit logs, failed requests, and security events.

Domain types must express invariants but must not depend on EF Core, ASP.NET Core, controllers, infrastructure providers, or external clients.

### Files

Planned areas:

- `/api/src/SecureEdu.Domain/Common`
- `/api/src/SecureEdu.Domain/Sites`
- `/api/src/SecureEdu.Domain/Users`
- `/api/src/SecureEdu.Domain/Courses`
- `/api/src/SecureEdu.Domain/Lessons`
- `/api/src/SecureEdu.Domain/VideoSources`
- `/api/src/SecureEdu.Domain/Playback`
- `/api/src/SecureEdu.Domain/Devices`
- `/api/src/SecureEdu.Domain/ApiKeys`
- `/api/src/SecureEdu.Domain/Audit`
- `/api/src/SecureEdu.Domain/Configuration`
- `/api/src/SecureEdu.Domain/Versions`
- `/api/src/SecureEdu.Domain/Security`

### Dependencies

- Milestone 1: Bootstrap

### Deliverables

- Domain entities matching the documented database model.
- Value objects for safe identifiers, correlation IDs, hashes, timestamps, statuses, and scopes.
- Enums for token status, session status, mapping status, trust status, severity, event type, client type, platform, release channel, and configuration scope.
- Domain rules for Launch Token lifecycle.
- Domain rules for one Playback Session per Launch Token.
- Domain rules for device trust state.
- Domain rules for active lesson mappings.
- Domain rules forbidding raw video source exposure in public-facing models.

### Estimated Size

40-70 files.

25-45 domain types.

### Testing

- Token status transitions are valid.
- Consumed, revoked, expired, rejected, and failed tokens cannot be consumed again.
- Session terminal states cannot be reopened unexpectedly.
- Device blocked and revoked states prevent playback eligibility.
- Active mapping requires valid lesson and video source relationships.
- Domain does not reference API or Infrastructure assemblies.

### Review Checklist

- Domain has no EF Core attributes unless explicitly approved by architecture.
- Domain does not know HTTP.
- Domain does not know JWT libraries.
- Domain does not expose raw secrets.
- Domain does not expose provider source references as public response data.
- Status names match database and endpoint documentation.

### Risk Assessment

Medium.

Primary risk is over-modeling or leaking persistence and HTTP concerns into domain types.

---

## Milestone 4: Application

### Objectives

Define application use cases, DTOs, validators, mapping boundaries, orchestration interfaces, and result models.

This milestone creates application service contracts and workflow structure without final persistence or full authentication implementation.

Application services must own business workflow orchestration and depend on abstractions for persistence, security, logging, caching, time, and source resolution.

### Files

Planned areas:

- `/api/src/SecureEdu.Application/Auth`
- `/api/src/SecureEdu.Application/Playback`
- `/api/src/SecureEdu.Application/Lessons`
- `/api/src/SecureEdu.Application/Devices`
- `/api/src/SecureEdu.Application/Configuration`
- `/api/src/SecureEdu.Application/Logs`
- `/api/src/SecureEdu.Application/Administration`
- `/api/src/SecureEdu.Application/DTOs`
- `/api/src/SecureEdu.Application/Validation`
- `/api/src/SecureEdu.Application/Mapping`
- `/api/src/SecureEdu.Application/Common`

### Dependencies

- Milestone 1: Bootstrap
- Milestone 3: Domain

### Deliverables

- Request and response DTOs matching REST_API.md and API_ENDPOINTS.md.
- Use-case contracts for token issuance, refresh, revoke, playback initialization, heartbeat, end session, get session, manifest, license, mapping management, device administration, configuration, logs, and version management.
- FluentValidation rules for documented request models.
- Application result model with safe error codes.
- Mapping profiles that do not expose source references, token hashes, API key hashes, or internal entities.
- Use-case orchestration skeletons for later milestones.

### Estimated Size

60-100 files.

35-60 application types.

### Testing

- DTO shapes match documented request and response contracts.
- Validators reject missing required fields.
- Validators reject media source data in token issuance requests.
- Validators enforce safe text, timestamp, pagination, enum, version, and client type rules.
- Mapping does not expose encrypted source references, hashes, or raw secrets.
- Application layer does not depend on Infrastructure or API.

### Review Checklist

- Request payloads are not changed.
- Response payloads are not changed.
- Error envelope remains documented shape.
- Application services do not query EF Core directly.
- Application services do not return domain entities directly to controllers.
- Source resolution remains behind abstractions.

### Risk Assessment

High.

Primary risks are contract drift from uploaded REST documents and accidental exposure of internal fields through DTO mapping.

---

## Milestone 5: Repositories

### Objectives

Implement persistence access for API-owned data using EF Core and SQL Server.

Repositories must hide persistence details and must not own business authorization, generate JWTs, or expose raw secrets.

Token consumption must be atomic and strongly consistent.

### Files

Planned areas:

- `/api/src/SecureEdu.Infrastructure/Persistence/SecureEduDbContext`
- `/api/src/SecureEdu.Infrastructure/Persistence/Configurations`
- `/api/src/SecureEdu.Infrastructure/Persistence/Migrations`
- `/api/src/SecureEdu.Infrastructure/Repositories`
- `/api/src/SecureEdu.Application/Abstractions/Persistence`

### Dependencies

- Milestone 2: Infrastructure
- Milestone 3: Domain
- Milestone 4: Application

### Deliverables

- EF Core entity configuration for documented tables.
- Repository implementations for users, sites, courses, lessons, lesson mappings, video sources, API keys, playback tokens, playback sessions, heartbeats, refresh tokens, configurations, player versions, plugin versions, audit logs, failed requests, security events, and application logs.
- Atomic token consumption operation.
- Query paths for active lesson mapping by `SiteKey` and `TutorLessonId`.
- Query paths for session runtime authorization.
- Query paths for device trust and version policy.
- Query paths for safe log search.
- Migration strategy aligned with documented SQL Server model.

### Estimated Size

60-100 files.

20-35 repository and persistence types.

### Testing

- Repository integration tests run against a SQL Server-compatible test environment or approved provider strategy.
- Unique constraints protect `TokenJtiHash`, `PlaybackTokenId`, API key public IDs, API key hashes, device external ID hashes, and lesson mapping keys.
- Atomic token consumption allows one success and rejects concurrent second use.
- Repositories do not return raw API key secrets, raw JWTs, raw refresh tokens, or Authorization headers.
- Lesson mapping lookup is tenant-aware.
- Log query filters are bounded.

### Review Checklist

- Repositories contain data access only.
- No business authorization lives in repositories.
- No controller accesses DbContext directly.
- Sensitive columns are hashed or encrypted as documented.
- Protected source references are not returned to public response paths.
- Migrations are additive where possible.

### Risk Assessment

High.

Primary risks are replay bypass from non-atomic updates, schema drift, and accidental exposure of sensitive persistence fields.

---

## Milestone 6: Authentication

### Objectives

Implement documented API authentication schemes and shared authentication support.

This includes API key authentication, bearer JWT validation, admin authentication hooks, refresh token workflow support where enabled, token revocation checks, token purpose validation, and version policy checks needed by authenticated flows.

Authentication must not perform protected source resolution.

### Files

Planned areas:

- `/api/src/SecureEdu.Api/Authentication`
- `/api/src/SecureEdu.Api/Authorization`
- `/api/src/SecureEdu.Infrastructure/Jwt`
- `/api/src/SecureEdu.Infrastructure/ApiKeys`
- `/api/src/SecureEdu.Infrastructure/Cryptography`
- `/api/src/SecureEdu.Application/Auth`
- `/api/src/SecureEdu.Application/Abstractions/Security`
- `/api/src/SecureEdu.Api/Controllers/Auth`

### Dependencies

- Milestone 2: Infrastructure
- Milestone 4: Application
- Milestone 5: Repositories
- Milestone 12: Security may later harden this milestone with rate limiting and request signing.

### Deliverables

- API key authentication for `X-SecureEdu-Key-Id` and `X-SecureEdu-Key`.
- Strong hash comparison for API keys.
- JWT validation service for issuer, audience, signature, expiration, not-before, algorithm, token purpose, required claims, revocation, and clock skew.
- JWT issuance service for Launch Tokens and session-scoped tokens.
- Optional refresh token rotation workflow aligned with documented endpoint behavior.
- Token revocation workflow by safe identifier.
- Admin authentication and scope policy structure.
- Authentication failure logging hooks using safe error responses.

### Estimated Size

35-60 files.

20-35 authentication and authorization types.

### Testing

- API key authentication accepts valid keys.
- API key authentication rejects missing, invalid, suspended, revoked, and expired keys.
- JWT validation rejects expired, malformed, unsigned, invalid issuer, invalid audience, invalid signature, wrong purpose, and unexpected algorithm tokens.
- Session-scoped JWTs are rejected for playback initialization.
- Refresh token reuse is detected when refresh tokens are enabled.
- Authentication failures use the documented error envelope.
- Authentication failures do not reveal whether a key, token, user, or device exists.

### Review Checklist

- No raw API keys are stored.
- No raw refresh tokens are stored.
- Raw JWTs are not stored.
- Authentication errors are generic and safe.
- API key scopes are enforced.
- Admin scopes are explicit.
- JWTs do not contain video URLs, provider references, payment data, or unnecessary personal data.

### Risk Assessment

Critical.

Primary risks are token acceptance bugs, weak key handling, scope bypass, enumeration through errors, and refresh-token misuse.

---

## Milestone 7: Launch

### Objectives

Implement the plugin-facing Launch Token issuance workflow.

The API must accept the documented plugin request payload, authenticate the API key, validate entitlement state, validate plugin version where provided, validate active lesson mapping, create or resolve API-side user and lesson references, issue a short-lived Launch Token, persist token metadata with hashed `jti`, audit the result, and return the documented launch response.

The Launch Token is not a Playback Session.

### Files

Planned areas:

- `/api/src/SecureEdu.Api/Controllers/Auth`
- `/api/src/SecureEdu.Api/Contracts/Requests/Auth`
- `/api/src/SecureEdu.Api/Contracts/Responses/Auth`
- `/api/src/SecureEdu.Application/Auth/IssuePlaybackToken`
- `/api/src/SecureEdu.Application/Validation/Auth`
- `/api/src/SecureEdu.Application/Mapping/Auth`
- `/api/src/SecureEdu.Application/Logs`
- `/api/src/SecureEdu.Infrastructure/Jwt`

### Dependencies

- Milestone 4: Application
- Milestone 5: Repositories
- Milestone 6: Authentication
- Milestone 11: Logging for durable audit behavior
- Milestone 12: Security for rate limiting and final hardening

### Deliverables

- `POST /api/v1/auth/playback-token`.
- API key scope check for `playback:issue`.
- Request validation for `siteKey`, `wordpressUserId`, `tutorLessonId`, `tutorCourseId`, and entitlement.
- Rejection of media source fields.
- Plugin version compatibility check when version header is present.
- Active lesson mapping validation.
- Launch Token JWT issuance with required claims.
- `PlaybackTokens` metadata persistence with hashed `jti`.
- Safe audit records for issued and denied tokens.
- Documented response with `playbackToken`, `expiresAt`, `launchUrl`, and `correlationId`.

### Estimated Size

25-45 files.

15-25 launch workflow types.

### Testing

- Valid documented plugin request returns documented response.
- Denied entitlement is rejected.
- Missing required fields are rejected.
- Media source fields are rejected.
- Invalid API key is rejected.
- Unsupported plugin version is rejected.
- Missing active lesson mapping is rejected.
- Raw JWT is not stored.
- Hashed `jti` is stored.
- Full launch URL is not logged.
- Audit records are created without secrets.

### Review Checklist

- Endpoint name and payload match documentation.
- Launch Token is not modeled as a Playback Session.
- Plugin is not required to send video data.
- API does not read WordPress databases.
- Response contains raw token only where documented.
- Token TTL is short and configurable.
- Token claims contain no forbidden data.

### Risk Assessment

Critical.

Primary risks are plugin contract breakage, entitlement bypass, raw token storage, and accidental video source exposure.

---

## Milestone 8: Playback

### Objectives

Implement Desktop Player playback initialization and runtime playback delivery authorization.

Playback begins only when the Desktop Player submits a valid Launch Token to `/api/v1/playback/initialize`.

This milestone must validate the Launch Token, enforce replay protection, validate active lesson mapping, create a Playback Session, issue a session-scoped token, resolve protected source data only after authorization, and return a player-safe Playback Descriptor.

### Files

Planned areas:

- `/api/src/SecureEdu.Api/Controllers/Playback`
- `/api/src/SecureEdu.Api/Contracts/Requests/Playback`
- `/api/src/SecureEdu.Api/Contracts/Responses/Playback`
- `/api/src/SecureEdu.Application/Playback/Initialize`
- `/api/src/SecureEdu.Application/Playback/GetSession`
- `/api/src/SecureEdu.Application/Playback/EndSession`
- `/api/src/SecureEdu.Application/Playback/Manifest`
- `/api/src/SecureEdu.Application/Playback/License`
- `/api/src/SecureEdu.Application/Playback/Authorization`
- `/api/src/SecureEdu.Application/Abstractions/VideoSources`
- `/api/src/SecureEdu.Infrastructure/VideoSources/Providers`

### Dependencies

- Milestone 5: Repositories
- Milestone 6: Authentication
- Milestone 7: Launch
- Milestone 9: Devices for full device validation
- Milestone 11: Logging
- Milestone 12: Security

### Deliverables

- `POST /api/v1/playback/initialize`.
- Launch Token validation for playback initialization.
- Atomic replay protection through token consumption.
- Playback Session creation.
- Session-scoped JWT issuance.
- Player-safe Playback Descriptor.
- `GET /api/v1/playback/sessions/{playbackSessionId}`.
- `POST /api/v1/playback/sessions/{playbackSessionId}/end`.
- `GET /api/v1/playback/sessions/{playbackSessionId}/manifest`.
- `POST /api/v1/playback/sessions/{playbackSessionId}/license`.
- Playback delivery authorization for manifest and license requests.
- Safe source resolution behind application services and provider adapters.

### Estimated Size

45-80 files.

25-45 playback workflow types.

### Testing

- Valid Launch Token initializes playback.
- Expired Launch Token is rejected.
- Invalid signature is rejected.
- Invalid issuer is rejected.
- Invalid audience is rejected.
- Replayed Launch Token is rejected.
- Consumed token creates no second session.
- Source resolution does not occur before authentication, authorization, replay protection, and device policy.
- Playback Descriptor contains no real video URLs, CDN URLs, provider references, storage paths, or filesystem paths.
- Manifest and license endpoints require valid session scope.
- Session end transitions to a terminal state.

### Review Checklist

- Launch Token remains single-use.
- Playback Session does not replace plugin Launch Token workflow.
- Session token is scoped to one session.
- Runtime endpoints reject unrelated session tokens.
- Provider details stay inside Infrastructure.
- Controllers do not resolve video sources directly.
- Playback errors use safe error envelope.

### Risk Assessment

Critical.

Primary risks are replay bypass, premature source resolution, session scope bypass, and protected source leakage.

---

## Milestone 9: Devices

### Objectives

Implement Desktop Player device registration, observation, trust state validation, player version policy, and device administration.

Device validation must supplement token and session authorization. It must not replace Launch Token validation, replay protection, or playback authorization.

### Files

Planned areas:

- `/api/src/SecureEdu.Api/Controllers/Admin`
- `/api/src/SecureEdu.Api/Contracts/Requests/Devices`
- `/api/src/SecureEdu.Api/Contracts/Responses/Devices`
- `/api/src/SecureEdu.Application/Devices`
- `/api/src/SecureEdu.Application/Administration/Devices`
- `/api/src/SecureEdu.Application/Administration/Versions`
- `/api/src/SecureEdu.Infrastructure/Repositories/DeviceRepository`
- `/api/src/SecureEdu.Infrastructure/Repositories/PlayerVersionRepository`

### Dependencies

- Milestone 3: Domain
- Milestone 4: Application
- Milestone 5: Repositories
- Milestone 6: Authentication
- Milestone 8: Playback

### Deliverables

- Device registration or observation during playback initialization.
- Hashing strategy for external device IDs and fingerprints.
- Device trust state checks.
- Player version compatibility checks.
- Blocked and revoked device rejection.
- `GET /api/v1/admin/devices`.
- `POST /api/v1/admin/devices/{deviceId}/trust`.
- `PUT /api/v1/admin/player-versions/{versionNumber}`.
- Audit records for device trust and version policy changes.

### Estimated Size

25-45 files.

15-25 device and version types.

### Testing

- New device can be observed or registered during initialization.
- Device identifiers are hashed.
- Blocked devices cannot initialize playback.
- Revoked devices cannot initialize playback.
- Unsupported player versions are rejected.
- Force-update player versions are rejected.
- Admin device list requires `devices:read`.
- Trust updates require `devices:write`.
- Version updates require `versions:write`.
- Device admin responses contain no sensitive fingerprints or raw identifiers.

### Review Checklist

- Device trust does not replace token authorization.
- Player version checks do not change request payloads.
- Device hashes are not exposed publicly.
- Admin device actions are audited.
- Device state is tenant-aware where applicable.
- Suspicious device changes can create security events.

### Risk Assessment

High.

Primary risks are device spoofing, over-trusting device state, exposing fingerprint data, and blocking legitimate playback through brittle version policy.

---

## Milestone 10: Heartbeat

### Objectives

Implement Playback Session heartbeat processing and runtime session health validation.

Heartbeat must confirm that a session remains active, authenticated, authorized, and within policy. Heartbeat must be rate-limited and bounded.

### Files

Planned areas:

- `/api/src/SecureEdu.Api/Controllers/Playback`
- `/api/src/SecureEdu.Api/Contracts/Requests/Playback/HeartbeatRequest`
- `/api/src/SecureEdu.Api/Contracts/Responses/Playback/HeartbeatResponse`
- `/api/src/SecureEdu.Application/Playback/Heartbeat`
- `/api/src/SecureEdu.Infrastructure/Repositories/PlaybackHeartbeatRepository`
- `/api/src/SecureEdu.Infrastructure/Repositories/PlaybackSessionRepository`

### Dependencies

- Milestone 5: Repositories
- Milestone 6: Authentication
- Milestone 8: Playback
- Milestone 9: Devices
- Milestone 12: Security for rate-limit enforcement

### Deliverables

- `POST /api/v1/playback/sessions/{playbackSessionId}/heartbeat`.
- Session-scoped JWT validation.
- Session ID matching between route and token.
- Active session state validation.
- Device trust validation where required.
- Heartbeat interval policy.
- `LastHeartbeatAt` update.
- Optional heartbeat history or summary persistence.
- Safe heartbeat rejection behavior.

### Estimated Size

15-30 files.

8-15 heartbeat and session policy types.

### Testing

- Valid heartbeat updates active session.
- Heartbeat requires session-scoped token.
- Heartbeat rejects missing, invalid, expired, unrelated, and revoked session tokens.
- Heartbeat rejects terminal sessions.
- Heartbeat rejects blocked devices when policy applies.
- Heartbeat rejects negative position.
- Heartbeat rejects unapproved player state.
- Excessive heartbeat frequency is rate limited.
- Heartbeat failures produce safe error responses.

### Review Checklist

- Heartbeat does not accept Launch Tokens.
- Heartbeat does not create sessions.
- Heartbeat does not expose source data.
- Heartbeat writes are bounded.
- Heartbeat supports operational retention strategy.
- Security-relevant heartbeat anomalies are logged.

### Risk Assessment

Medium.

Primary risks are high write volume, weak session-token checks, and noisy logs from normal player behavior.

---

## Milestone 11: Logging

### Objectives

Implement safe application logging, audit logging, failed request logging, and security event recording.

Logging must support operations and incident response without leaking secrets.

### Files

Planned areas:

- `/api/src/SecureEdu.Api/Middleware/RequestLoggingMiddleware`
- `/api/src/SecureEdu.Api/Middleware/ExceptionHandlingMiddleware`
- `/api/src/SecureEdu.Api/Controllers/Logs`
- `/api/src/SecureEdu.Application/Logs`
- `/api/src/SecureEdu.Application/Abstractions/Logging`
- `/api/src/SecureEdu.Infrastructure/Logging`
- `/api/src/SecureEdu.Infrastructure/Audit`
- `/api/src/SecureEdu.Infrastructure/Repositories/AuditLogRepository`
- `/api/src/SecureEdu.Infrastructure/Repositories/FailedRequestRepository`
- `/api/src/SecureEdu.Infrastructure/Repositories/SecurityEventRepository`
- `/api/src/SecureEdu.Infrastructure/Repositories/ApplicationLogRepository`

### Dependencies

- Milestone 2: Infrastructure
- Milestone 4: Application
- Milestone 5: Repositories
- Milestone 6: Authentication

### Deliverables

- Serilog configuration with redaction policy.
- Correlation ID propagation across logs, tokens, sessions, failed requests, and audit records.
- Audit service.
- Failed request service.
- Security event service.
- Safe application logging.
- `GET /api/v1/logs/audit`.
- `GET /api/v1/logs/failed-requests`.
- `GET /api/v1/logs/security-events`.
- Bounded log query filters.
- Safe log response DTOs.

### Estimated Size

30-55 files.

18-30 logging and audit types.

### Testing

- Token issuance is audited.
- Token denial is audited.
- Token consumption is audited.
- Replay attempt creates failed request, audit log, and security event.
- Device block is audited.
- Configuration change is audited.
- Log endpoints require admin scopes.
- Log query filters are bounded.
- Logs do not contain raw JWTs, refresh tokens, API key secrets, Authorization headers, full launch URLs, real video URLs, or provider references.

### Review Checklist

- Logging does not serialize raw request bodies containing secrets.
- Client-facing responses never contain stack traces.
- Event types are stable.
- Security events are distinct from normal audit history.
- Correlation IDs are consistently propagated.
- Retention and archiving are documented for high-volume logs.

### Risk Assessment

High.

Primary risks are secret leakage, excessive log volume, unbounded admin queries, and missing evidence for incident response.

---

## Milestone 12: Security

### Objectives

Implement cross-cutting security hardening for the API.

This milestone completes HTTPS enforcement, security headers, rate limiting, request validation hardening, request signing where enabled, secrets handling, configuration security, OWASP control review, SSRF controls for provider calls, safe error handling, and incident-response hooks.

### Files

Planned areas:

- `/api/src/SecureEdu.Api/Middleware/SecurityHeadersMiddleware`
- `/api/src/SecureEdu.Api/Middleware/RateLimitingMiddleware`
- `/api/src/SecureEdu.Api/Middleware/CorrelationIdMiddleware`
- `/api/src/SecureEdu.Api/Filters`
- `/api/src/SecureEdu.Api/Authorization`
- `/api/src/SecureEdu.Api/Configuration`
- `/api/src/SecureEdu.Application/Security`
- `/api/src/SecureEdu.Infrastructure/RateLimiting`
- `/api/src/SecureEdu.Infrastructure/Cryptography`
- `/api/src/SecureEdu.Infrastructure/Configuration`

### Dependencies

- Milestone 2: Infrastructure
- Milestone 6: Authentication
- Milestone 7: Launch
- Milestone 8: Playback
- Milestone 9: Devices
- Milestone 10: Heartbeat
- Milestone 11: Logging

### Deliverables

- HTTPS production enforcement.
- Secure headers policy.
- Rate limiting for sensitive endpoints.
- Request size and content-type validation.
- Optional request signing for trusted API key clients.
- Secret redaction and secure secret-provider integration.
- Production configuration validation.
- SSRF defense strategy for outbound provider requests.
- Generic authentication failure behavior.
- Timing-safe comparison policy for secrets and hashes where applicable.
- Security event escalation for replay, brute force, API key abuse, blocked devices, unsupported versions, and suspicious patterns.
- OWASP review checklist for API risks.

### Estimated Size

35-60 files.

20-35 security and policy types.

### Testing

- Production refuses insecure HTTP/TLS settings.
- Production refuses weak JWT configuration.
- Production refuses missing issuer and audience.
- Rate limits trigger on repeated invalid API keys.
- Rate limits trigger on replay attempts.
- Rate limits trigger on excessive heartbeat frequency.
- Request signing rejects invalid signatures when enabled.
- SSRF controls reject unapproved provider targets.
- Security headers are present.
- Error responses are safe and deterministic.
- Secrets are not logged or returned.

### Review Checklist

- Security does not change documented payloads.
- Request signing is additive and does not break v1 plugin contract.
- Rate limits do not leak sensitive thresholds.
- Admin operations require explicit scopes.
- Protected source resolution still occurs only after authorization.
- OWASP risks are reviewed and documented.
- Incident response controls are mapped to operational actions.

### Risk Assessment

Critical.

Primary risks are production misconfiguration, rate-limit false positives, broken plugin compatibility, SSRF exposure, and secret leakage.

---

## Milestone 13: Swagger

### Objectives

Publish accurate Swagger/OpenAPI documentation for the versioned API contract.

Swagger must match REST_API.md and API_ENDPOINTS.md exactly and must not include real secrets, real JWTs, real API keys, real video URLs, provider paths, or production identifiers.

### Files

Planned areas:

- `/api/src/SecureEdu.Api/Swagger`
- `/api/src/SecureEdu.Api/Contracts/Requests`
- `/api/src/SecureEdu.Api/Contracts/Responses`
- `/api/src/SecureEdu.Api/Contracts/Errors`
- `/api/src/SecureEdu.Api/Controllers`

### Dependencies

- Milestone 4: Application
- Milestone 6: Authentication
- Milestone 7: Launch
- Milestone 8: Playback
- Milestone 9: Devices
- Milestone 10: Heartbeat
- Milestone 11: Logging
- Milestone 12: Security

### Deliverables

- `/swagger/v1/swagger.json`.
- `/swagger/v1/index.html`.
- Documented API key authentication scheme.
- Documented bearer JWT authentication scheme.
- Documented admin authentication requirements.
- Documented endpoint status codes.
- Documented error envelope.
- Placeholder examples for tokens, API keys, and IDs.
- Endpoint descriptions matching documented v1 contract.
- Security matrix reflected in OpenAPI metadata.

### Estimated Size

15-30 files.

10-20 Swagger configuration and example types.

### Testing

- Swagger JSON is generated.
- All documented v1 endpoints appear.
- No undocumented replacement endpoints appear.
- Request examples match documented payloads.
- Response examples match documented payloads.
- Swagger examples contain no real secrets, JWTs, API keys, video URLs, provider paths, or production identifiers.
- Authentication schemes are represented correctly.

### Review Checklist

- Swagger does not document alternative launch contracts.
- Swagger does not expose source references.
- Swagger does not imply the plugin sends video URLs.
- Swagger status codes match endpoint documentation.
- Swagger route names match API_ENDPOINTS.md.
- Swagger remains versioned under v1.

### Risk Assessment

Medium.

Primary risks are contract drift, insecure examples, and accidentally documenting unsupported behavior.

---

## Milestone 14: Testing

### Objectives

Create the complete API test suite for unit, integration, contract, persistence, security, and regression coverage.

Testing must prove the API preserves the existing plugin contract and enforces security-critical rules before production packaging.

### Files

Planned areas:

- `/api/tests/SecureEdu.Api.Tests`
- `/api/tests/SecureEdu.Application.Tests`
- `/api/tests/SecureEdu.Domain.Tests`
- `/api/tests/SecureEdu.Infrastructure.Tests`
- `/api/tests/SecureEdu.Contract.Tests`
- `/api/tests/SecureEdu.Security.Tests` if separated by suite
- `/api/tests/TestFixtures`
- `/api/tests/TestData`

### Dependencies

- Milestone 1: Bootstrap
- Milestone 2: Infrastructure
- Milestone 3: Domain
- Milestone 4: Application
- Milestone 5: Repositories
- Milestone 6: Authentication
- Milestone 7: Launch
- Milestone 8: Playback
- Milestone 9: Devices
- Milestone 10: Heartbeat
- Milestone 11: Logging
- Milestone 12: Security
- Milestone 13: Swagger

### Deliverables

- Domain invariant tests.
- Application validation tests.
- Repository integration tests.
- API endpoint tests.
- Contract tests for documented payloads and routes.
- Security negative tests.
- Replay concurrency tests.
- Logging redaction tests.
- Swagger contract tests.
- Regression test checklist for token leakage, unauthorized playback, replay bypass, entitlement bypass, source exposure, and endpoint incompatibility.

### Estimated Size

150-250 tests.

40-80 test fixture and test support files.

### Testing

Required coverage includes:

- Token issuance accepts documented plugin payload.
- Token issuance rejects denied entitlement.
- Token issuance rejects media source fields.
- Playback initialization accepts valid Launch Token.
- Playback initialization consumes Launch Token once.
- Playback initialization rejects replayed token.
- Playback initialization rejects expired token.
- Playback initialization rejects invalid issuer.
- Playback initialization rejects invalid audience.
- Playback initialization rejects invalid signature.
- Playback initialization rejects unsupported player version.
- Playback initialization rejects blocked device.
- Playback initialization does not resolve source before authorization.
- Playback Descriptor does not expose real video locations.
- Heartbeat requires valid session-scoped token.
- Manifest and license endpoints require valid session scope.
- API key authentication works for plugin endpoints.
- Admin scopes are enforced.
- Error responses use documented envelope.
- Secrets are not logged.
- Raw JWTs are not stored.

### Review Checklist

- Tests are deterministic.
- Tests do not rely on production secrets.
- Contract tests protect endpoint names and payload shapes.
- Security tests include negative cases.
- Replay tests include concurrency.
- Persistence tests verify critical uniqueness constraints.
- Logging tests verify redaction.
- Swagger tests verify no secret examples.

### Risk Assessment

High.

Primary risks are under-testing security-critical paths, brittle integration tests, and missing contract coverage for plugin compatibility.

---

## Milestone 15: Packaging

### Objectives

Prepare the API for release, deployment, operations, and production readiness.

This milestone verifies build output, environment configuration expectations, migration readiness, deployment documentation, release notes, operational runbooks, and production validation gates.

Packaging must not change API contracts.

### Files

Planned areas:

- `/api/README.md`
- `/api/CHANGELOG.md`
- `/api/RELEASE_NOTES.md`
- `/api/deployment`
- `/api/scripts`
- `/api/docs`
- `/api/src/SecureEdu.Api/appsettings.example.json`
- `/api/src/SecureEdu.Api/appsettings.Production.example.json`

### Dependencies

- Milestone 14: Testing

### Deliverables

- Production build package definition.
- Environment configuration documentation without secrets.
- Deployment checklist.
- Migration checklist.
- Rollback checklist.
- Health verification checklist.
- Security verification checklist.
- Release notes.
- Versioning policy confirmation.
- Operational runbook references for key rotation, API key revocation, device blocking, site suspension, rate-limit tightening, and incident response.

### Estimated Size

10-25 documentation and release support files.

Build and deployment metadata as required by final hosting model.

### Testing

- Production build succeeds.
- Tests pass before packaging.
- Swagger is generated.
- Configuration examples contain no secrets.
- Deployment package excludes local secrets, build caches, and development artifacts.
- Migration plan is reviewed.
- Health endpoints function after deployment.
- Rollback path is documented.

### Review Checklist

- No secrets in package.
- No production identifiers in examples.
- No API contract changes.
- Documentation reflects implemented behavior.
- Security review passed.
- Performance review passed for high-frequency paths.
- Contract tests passed.
- Release is compatible with existing SecureEdu Connector plugin.

### Risk Assessment

Medium.

Primary risks are leaking configuration secrets, incomplete deployment instructions, migration mistakes, and release artifacts that do not match tested output.

---

## 4. Final Completion Criteria

The SecureEdu API implementation is complete only when:

- All milestones are complete.
- The API builds successfully.
- All automated tests pass.
- Contract tests protect all documented v1 endpoint names and payload shapes.
- Launch Token issuance accepts the existing plugin request without modification.
- Playback initialization validates and consumes Launch Tokens once.
- Session-scoped runtime endpoints protect heartbeat, manifest, license, session status, and end-session workflows.
- Lesson mapping resolves without WordPress database access.
- Protected video sources remain inside API-controlled infrastructure.
- Device validation and player version policy are enforced.
- Logs, audit records, failed requests, and security events are safe and useful.
- Swagger matches the documented v1 contract.
- Production configuration rejects insecure settings.
- No raw JWTs, API keys, refresh tokens, Authorization headers, full launch URLs, or real video URLs are stored or logged.
- The existing production SecureEdu Connector plugin can communicate with the API without modification.

---

## 5. Final Implementation Rule

If any implementation decision conflicts with PROJECT_RULES.md, SYSTEM_ARCHITECTURE.md, DATABASE.md, REST_API.md, PLUGIN_SPEC.md, API_PROJECT_RULES.md, API_ARCHITECTURE.md, API_DATABASE.md, API_ENDPOINTS.md, or API_SECURITY.md, the implementation decision must be rejected.

The SecureEdu API succeeds only when it preserves the fixed plugin workflow:

```text
Plugin validates WordPress/Tutor/WooCommerce access
Plugin requests Launch Token
API issues short-lived JWT
Plugin launches secureedu://play?token=JWT
Desktop Player submits Launch Token
API validates and consumes Launch Token once
API creates Playback Session
API resolves protected source internally
API returns player-safe Playback Descriptor
```
