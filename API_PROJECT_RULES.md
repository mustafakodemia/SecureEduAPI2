# SecureEdu API Project Rules

Version: 1.0.0

Status: Mandatory API Rules

Source Documents:

- PROJECT_RULES.md
- SYSTEM_ARCHITECTURE.md
- DATABASE.md
- REST_API.md
- PLUGIN_SPEC.md
- IMPLEMENTATION_PLAN.md
- CODE_GENERATION_RULES.md

---

## 1. Purpose

This document defines the mandatory project rules for building the SecureEdu API.

The SecureEdu API must be 100% compatible with the existing production SecureEdu Connector WordPress plugin.

The plugin architecture is final.

The API must follow the uploaded documentation exactly.

This document does not replace the source documents. It summarizes and enforces API-specific rules derived from them.

---

## 2. Non-Negotiable Compatibility Rules

The API must not redesign the existing SecureEdu Connector communication contract.

The API must not change any documented request payload.

The API must not rename documented endpoints.

The API must not replace Launch Token with Sessions.

The API must not introduce a different authentication model.

The API must not require the plugin to send video data.

The API must not require the plugin to read WordPress database tables, Tutor LMS tables, WooCommerce tables, video files, or media metadata.

The API must accept the plugin workflow exactly as documented.

Any API implementation that conflicts with the uploaded documentation is invalid.

---

## 3. Required Technology Stack

The SecureEdu API must be implemented using:

- .NET 9
- ASP.NET Core Web API
- Entity Framework Core
- SQL Server
- Dependency Injection
- JWT
- Serilog
- Swagger/OpenAPI
- FluentValidation
- AutoMapper
- Clean Architecture
- SOLID
- Repository Pattern

All implementation decisions must preserve the documented API contract before considering internal convenience.

---

## 4. System Boundary Rules

SecureEdu is composed of:

- SecureEdu Connector WordPress plugin.
- SecureEdu API.
- External SecureEdu Desktop Player.

The API must treat the WordPress plugin and Desktop Player as existing clients with fixed contracts.

The API owns playback-sensitive operations.

The plugin owns WordPress, Tutor LMS Pro, WooCommerce, and Elementor integration.

The Desktop Player is external and must not be redesigned by the API project.

The API must not assume direct access to WordPress internals.

The API must not read:

- WordPress database tables.
- Tutor LMS tables.
- WooCommerce tables.
- Elementor data.
- WordPress upload folders.
- Tutor LMS video fields.
- WooCommerce order tables.
- Video files directly from WordPress.

The API may store and resolve its own API-controlled lesson mappings and protected video source references.

---

## 5. Required Playback Workflow

The API must support this workflow exactly:

```text
Student opens lesson
Plugin detects Lesson ID, Course ID, User ID
Plugin validates WordPress access
Plugin requests Launch Token from SecureEdu API
API validates request
API generates Launch Token
Plugin launches secureedu://play?token=LaunchToken
Desktop Player starts
Desktop Player calls API
API validates Launch Token
API resolves Lesson ID
API creates Playback Session
API returns Playback Descriptor
```

This flow must not be replaced by a session-first, browser-first, media-url-first, or WordPress-database-first design.

---

## 6. API Responsibilities

The API is responsible for:

- Launch Token generation.
- Launch Token validation.
- Lesson validation.
- Course validation.
- Playback Session creation.
- Playback Session validation.
- Playback Descriptor generation.
- Device registration.
- Device validation.
- Heartbeat handling.
- Logging.
- Security.
- Administration.
- Token lifecycle tracking.
- Replay protection.
- Lesson-to-video-source mapping.
- Protected video source resolution.
- Audit logging.
- Failed request logging.
- Security event tracking.
- Player and plugin version compatibility.
- Runtime configuration.

The API must enforce authentication, authorization, replay protection, and source resolution ordering.

Protected source resolution may occur only after authentication and authorization succeed.

---

## 7. API Must Never Do These Things

The API must never:

- Read the WordPress database.
- Read Tutor LMS tables.
- Read WooCommerce tables.
- Communicate directly with the WordPress database.
- Require the plugin to send a video URL.
- Require the plugin to send an attachment URL.
- Require the plugin to send an upload path.
- Require the plugin to send a provider source reference.
- Return real video URLs to unauthorized callers.
- Return MP4 paths.
- Return upload paths.
- Return Tutor LMS storage paths.
- Return attachment URLs.
- Return CDN URLs.
- Return provider source references.
- Log raw JWTs.
- Log Authorization headers.
- Log API key secrets.
- Log full `secureedu://play?token=JWT` URLs.
- Store raw JWTs.
- Store raw API keys.
- Store raw refresh tokens.

The only place protected source references may exist is inside API-controlled infrastructure.

---

## 8. Launch Token Rules

The documented Launch Token is a short-lived JWT playback launch token.

The Launch Token must not be renamed to a Session.

The Launch Token must initialize at most one Playback Session.

The Launch Token must be issued only through the documented token issuance endpoint.

The Launch Token must be validated by the API before any playback source resolution.

The Desktop Player launch format is fixed:

```text
secureedu://play?token=JWT
```

No other launch format is supported.

The protocol URL must contain only the token required by the documented player launch contract.

---

## 9. JWT Claim Rules

Playback JWTs must include the required documented claims:

- `iss`
- `aud`
- `sub`
- `jti`
- `iat`
- `exp`
- `lessonId`
- `siteKey` when required by tenant/site context
- `courseId` when required by authorization context

Playback JWTs must not include:

- Real video URLs.
- MP4 paths.
- Upload paths.
- Tutor LMS storage paths.
- Attachment URLs.
- CDN URLs.
- Provider source references.
- Payment data.
- Raw device secrets.
- Passwords.
- Email addresses unless explicitly approved by future documentation.
- Phone numbers.
- Unnecessary personal data.

JWT validation must enforce:

- Signature.
- Issuer.
- Audience.
- Expiration.
- Not-before when present.
- Algorithm policy.
- Tight clock skew.
- Unique `jti`.
- Replay protection.
- Revocation state.
- Token purpose.

Session-scoped JWTs must not be accepted as playback initialization tokens.

---

## 10. Authentication Rules

The API must support the documented authentication schemes only.

Plugin-to-API authentication uses API key headers:

```text
X-SecureEdu-Key-Id
X-SecureEdu-Key
```

Desktop Player playback initialization uses:

```text
Authorization: Bearer <playback-jwt>
```

Playback session runtime calls use:

```text
Authorization: Bearer <session-scoped-jwt>
```

Admin endpoints require privileged bearer token or privileged API key authentication with explicit scopes.

The API must not require WordPress cookies, WordPress nonces, WordPress sessions, or direct WordPress database access.

---

## 11. Required Endpoint Contract

All public endpoints must be versioned under:

```text
/api/v1
```

The following documented endpoints must keep their names, methods, and request contracts.

Authentication endpoints:

- `POST /api/v1/auth/playback-token`
- `POST /api/v1/auth/refresh`
- `POST /api/v1/auth/revoke`

Playback endpoints:

- `POST /api/v1/playback/initialize`
- `POST /api/v1/playback/sessions/{playbackSessionId}/heartbeat`
- `POST /api/v1/playback/sessions/{playbackSessionId}/end`
- `GET /api/v1/playback/sessions/{playbackSessionId}`
- `GET /api/v1/playback/sessions/{playbackSessionId}/manifest`
- `POST /api/v1/playback/sessions/{playbackSessionId}/license`

Lesson endpoints:

- `GET /api/v1/lessons/{siteKey}/{tutorLessonId}/mapping`
- `POST /api/v1/lessons/mappings`
- `PUT /api/v1/lessons/mappings/{lessonMappingId}`
- `POST /api/v1/lessons/mappings/{lessonMappingId}/disable`

Health endpoints:

- `GET /api/v1/health/live`
- `GET /api/v1/health/ready`

Admin endpoints:

- `GET /api/v1/admin/devices`
- `POST /api/v1/admin/devices/{deviceId}/trust`
- `PUT /api/v1/admin/player-versions/{versionNumber}`

Plugin endpoints:

- `POST /api/v1/plugin/sites/register`
- `POST /api/v1/plugin/compatibility`

Configuration endpoints:

- `GET /api/v1/configuration/runtime`
- `PUT /api/v1/configuration/{scope}/{configKey}`

Logs endpoints:

- `GET /api/v1/logs/audit`
- `GET /api/v1/logs/failed-requests`
- `GET /api/v1/logs/security-events`

Swagger endpoints:

- `/swagger/v1/swagger.json`
- `/swagger/v1/index.html`

Breaking endpoint changes require a new major API version and must not break the existing plugin.

---

## 12. Launch Token Issuance Contract

The plugin requests a playback token using:

```text
POST /api/v1/auth/playback-token
```

Required authentication:

- API key with `playback:issue` permission.

The documented request payload is:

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

The API must not require additional plugin payload fields to satisfy the core launch workflow.

The API must reject requests where `entitlement.isAllowed` is not true.

The API must reject requests that include video URL, attachment URL, storage path, provider reference, or equivalent media source data.

The documented response payload is:

```json
{
  "playbackToken": "<short-lived-jwt>",
  "expiresAt": "2026-07-05T12:05:00Z",
  "launchUrl": "secureedu://play?token=<short-lived-jwt>",
  "correlationId": "01JABCDEF123456789"
}
```

The response may return the raw playback token only at issuance because that is the documented contract.

The API must not log the returned token or launch URL.

---

## 13. Playback Initialization Contract

The Desktop Player initializes playback using:

```text
POST /api/v1/playback/initialize
```

Required authentication:

- `Authorization: Bearer <playback-jwt>`

The documented request payload is:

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

The API must validate:

- Playback token signature.
- Playback token issuer.
- Playback token audience.
- Playback token expiration.
- Playback token `jti`.
- Replay state.
- Lesson mapping.
- Device state when device validation is enabled.
- Player version support.
- Playback authorization.

Successful initialization must:

- Atomically consume the Launch Token.
- Create exactly one Playback Session for the consumed Launch Token.
- Resolve the lesson ID to an API-controlled source mapping.
- Return a player-safe Playback Descriptor.

The documented response payload is:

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

The Playback Descriptor must not expose real video URLs, CDN URLs, storage paths, provider references, or filesystem paths.

---

## 14. Playback Session Rules

A Playback Session is created by the API after a valid Launch Token is submitted by the Desktop Player.

A Playback Session must not replace the Launch Token in the plugin launch contract.

A Playback Session must be tied to:

- Consumed playback token.
- User.
- Device when available.
- Lesson mapping.
- Resolved video source.
- Correlation ID.

The session-scoped access token must be accepted only for the session it represents.

Heartbeat, end-session, manifest, and license endpoints must validate the session-scoped token.

The API must support session status transitions such as:

- Initializing.
- Active.
- Paused.
- Completed.
- Expired.
- Revoked.
- Failed.

The API must never allow an expired, revoked, failed, or unrelated session token to access playback delivery endpoints.

---

## 15. Playback Delivery Rules

After playback initialization, the Desktop Player must retrieve media only through API session endpoints returned in the Playback Descriptor.

The API may internally:

- Proxy media.
- Issue provider-specific short-lived tickets.
- Perform license negotiation.
- Resolve provider-specific references.

External API responses must not expose:

- Real video URLs.
- MP4 paths.
- Upload paths.
- Tutor LMS storage paths.
- Attachment URLs.
- CDN URLs.
- Provider source references.
- Filesystem paths.

If a manifest contains segment references, those references must point back to SecureEdu API session endpoints.

---

## 16. Device Rules

The API must support Desktop Player device registration or observation during playback initialization.

Device validation must support:

- External device identifier hash.
- Device fingerprint hash.
- Platform.
- Player version.
- Trust status.
- Blocking.
- Revocation.
- Suspicious activity detection.

Device state must be considered before playback when device validation is enabled.

Blocked or revoked devices must not be allowed to initialize or continue playback.

Device administration must use documented admin endpoints and scopes.

---

## 17. Database Rules

SQL Server is the required database platform.

Entity Framework Core must be used for API persistence.

The API database belongs only to the SecureEdu API.

The plugin, WordPress, Tutor LMS Pro, WooCommerce, Elementor, and Desktop Player must not directly access the API database.

The API database must support the documented tables:

- Users.
- Devices.
- PlaybackSessions.
- PlaybackTokens.
- RefreshTokens.
- LessonMappings.
- VideoSources.
- AuditLogs.
- ApiKeys.
- Configurations.
- FailedRequests.
- SecurityEvents.
- PlayerVersions.
- PluginVersions.

Raw JWTs must never be stored.

Raw API keys must never be stored.

Raw refresh tokens must never be stored.

Sensitive source references must be encrypted or otherwise protected according to the database specification.

Token `jti` values must be hashed before persistence.

IP addresses and user agents used for correlation must be hashed where required by the database specification.

Critical uniqueness constraints must preserve replay protection:

- Unique token `jti` hash.
- Unique playback session per playback token.
- Unique lesson mapping per `SiteKey` and `TutorLessonId`.

---

## 18. Replay Protection Rules

Every playback JWT must include a unique `jti`.

The API must hash the `jti` before persistence.

Token consumption must be atomic.

A playback token may initialize at most one playback session.

If a token is already consumed, revoked, expired, rejected, or failed, playback initialization must be rejected.

Replay attempts must create:

- A failed request record.
- An audit log record.
- A security event with replay semantics.

In horizontally scaled deployments, the database remains the source of truth for replay protection.

Shared cache may improve performance but must not replace database correctness.

---

## 19. Lesson And Course Validation Rules

The plugin validates WordPress, Tutor LMS, and WooCommerce access before requesting a Launch Token.

The API must still validate the API-controlled lesson mapping before issuing or consuming tokens.

The API must use:

- `siteKey`
- `wordpressUserId`
- `tutorLessonId`
- `tutorCourseId`
- Entitlement result

as documented, without requiring WordPress database access.

The API must map external lesson identity using `LessonMappings`.

The API must not infer lesson video sources from WordPress, Tutor LMS, or WooCommerce tables.

Disabled, archived, pending, or missing lesson mappings must not allow playback.

---

## 20. Logging And Audit Rules

The API must use Serilog for application logging.

The API must create durable audit and security records for security-sensitive events.

Events that must be logged or audited include:

- Playback token issued.
- Playback token denied.
- Playback token consumed.
- Playback token replay attempted.
- Playback session started.
- Playback session ended.
- Playback session expired.
- Playback session revoked.
- Playback session failed.
- Video source resolved.
- Access denied.
- API key created, used, suspended, revoked, or expired.
- Configuration changed.
- Device trusted, limited, blocked, or revoked.
- Unsupported plugin version detected.
- Unsupported player version detected.

Logs and audit records must never contain:

- Raw JWTs.
- Refresh tokens.
- API key secrets.
- Authorization headers.
- Full launch URLs.
- Real video URLs.
- Provider source references.
- Stack traces in client-facing responses.
- Sensitive personal data.

Correlation IDs must be propagated across requests, logs, tokens, sessions, failed requests, and audit records.

---

## 21. Error Response Rules

All API errors must use the documented shared error envelope:

```json
{
  "error": {
    "code": "SECUREEDU_ERROR_CODE",
    "message": "Safe user-facing message.",
    "correlationId": "01JABCDEF123456789"
  }
}
```

Error messages must be safe for clients.

Errors must not expose:

- Stack traces.
- Internal exceptions.
- Database details.
- Filesystem paths.
- Provider internals.
- Raw tokens.
- Secrets.
- Real video source details.

Validation errors must be deterministic and compatible with documented status codes.

---

## 22. HTTP And Header Rules

Production API traffic must use HTTPS.

All request and response bodies must use JSON unless the REST API specification explicitly allows another playback-safe format.

All timestamps must be UTC ISO 8601.

Common request headers must be supported:

- `Accept: application/json`
- `Content-Type: application/json` for request bodies
- `X-Correlation-Id`
- `X-SecureEdu-Client`
- `X-SecureEdu-Client-Version`

The API must not require undocumented headers from the existing plugin for the core token issuance workflow.

---

## 23. Rate Limiting Rules

The API must rate-limit sensitive endpoints.

Rate limits must consider the documented dimensions:

- API key.
- User.
- Lesson.
- Site.
- Device.
- Playback token.
- Client IP hash.
- Admin principal.

Replay attempts, denied token requests, invalid API keys, invalid JWTs, and blocked devices should trigger stricter controls.

Rate limiting must not leak sensitive details in responses.

---

## 24. Version Compatibility Rules

The API must track supported Desktop Player versions.

The API must track supported SecureEdu Connector plugin versions.

Unsupported or blocked versions must be rejected according to the documented endpoint behavior.

Version checks must not change request payloads.

Version compatibility must be administratively configurable through documented version and configuration workflows.

---

## 25. Clean Architecture Rules

The API project must use the documented layered structure:

```text
/api
  /src
    /SecureEdu.Api
    /SecureEdu.Application
    /SecureEdu.Domain
    /SecureEdu.Infrastructure
  /tests
    /SecureEdu.Api.Tests
    /SecureEdu.Application.Tests
    /SecureEdu.Domain.Tests
```

Layer responsibilities:

- `SecureEdu.Api` contains controllers, middleware, contracts, filters, validation entry points, authentication configuration, Swagger configuration, and HTTP concerns.
- `SecureEdu.Application` contains use cases, orchestration services, authorization workflows, token workflows, interfaces, and DTO mapping.
- `SecureEdu.Domain` contains entities, value objects, domain rules, invariants, and domain events.
- `SecureEdu.Infrastructure` contains EF Core persistence, repositories, SQL Server implementation, video source providers, caching, logging sinks, configuration providers, and external infrastructure.

Dependency direction must preserve Clean Architecture.

Controllers must remain thin.

Business workflows must live in application services.

Domain invariants must live in domain types.

Persistence details must stay in infrastructure.

Repositories must not bypass authorization.

Video source repositories/providers must only be used after authorization succeeds.

---

## 26. Controller Rules

Controllers may:

- Accept HTTP requests.
- Validate request models.
- Enforce authentication metadata.
- Call application services.
- Return documented response contracts.

Controllers must not:

- Contain business workflows.
- Resolve video sources directly.
- Query EF Core directly.
- Generate JWTs directly.
- Consume tokens directly.
- Write audit logic directly except through application services.
- Return undocumented payload shapes.

---

## 27. Application Service Rules

Application services must own use-case orchestration.

Required service capabilities include:

- Playback token issuance.
- Playback token validation.
- Playback initialization.
- Playback session lifecycle.
- Playback authorization.
- Lesson mapping validation.
- Video source resolution orchestration.
- Device registration and validation.
- Heartbeat handling.
- Replay protection.
- Audit logging.
- Security event creation.
- API key authentication support.
- Configuration and version compatibility.

Services must depend on interfaces for infrastructure concerns.

Services must not expose provider secrets or raw source references in response DTOs.

---

## 28. Repository Rules

Repositories must hide persistence details.

Repositories must only access data.

Repositories must not own business authorization decisions.

Repositories must not generate JWTs.

Repositories must not call controllers.

Repositories must not expose raw secrets.

Repositories that return protected source references must only be called from authorized application workflows.

---

## 29. Validation Rules

FluentValidation must be used for request validation where appropriate.

Validation must occur at system boundaries.

The API must validate:

- Required fields.
- Field formats.
- Approved enum values.
- Semantic validity.
- Safe text fields.
- Pagination bounds.
- Timestamp ranges.
- Version values.
- Token purpose.
- Client type values.

Validation must reject media source data in plugin token issuance requests.

Validation must not silently accept undocumented replacement payloads for existing plugin workflows.

---

## 30. Mapping Rules

AutoMapper may be used for explicit DTO mapping.

Mapping must not hide security-sensitive transformations.

Mapping profiles must not map protected source references into public response models.

Response models must match REST_API.md.

Entity models must not be returned directly from controllers.

---

## 31. Security Rules

Security-sensitive API behavior must be implemented before production use.

The API must enforce:

- HTTPS in production.
- API key authentication for plugin endpoints requiring API keys.
- Bearer JWT authentication for playback endpoints.
- Admin scopes for administrative endpoints.
- Replay protection.
- Token revocation.
- Device blocking.
- Player version blocking.
- Plugin version blocking.
- Rate limiting.
- Safe error handling.
- Audit logging.
- Secret redaction.

Secrets must be stored securely outside source control.

Configuration binding and options validation must reject unsafe production settings.

---

## 32. Swagger Rules

Swagger/OpenAPI must document the versioned API contract.

Swagger must not show real secrets.

Swagger examples must not include:

- Real JWTs.
- Real API keys.
- Real video URLs.
- Provider paths.
- Production identifiers.

Swagger route names, request bodies, response bodies, and status codes must match REST_API.md.

Swagger must not document alternative launch contracts.

---

## 33. Configuration Rules

Configuration must use strongly typed options and validation.

Configuration sections should use clear names such as:

- `Jwt`
- `Playback`
- `WordPress`
- `VideoSources`
- `Security`
- `RateLimiting`
- `ConnectionStrings`

Sensitive configuration values must come from secure configuration providers.

Sensitive values must not be returned by `/api/v1/configuration/runtime`.

Production-insecure configuration must fail startup or be rejected.

---

## 34. Testing Rules

API tests must include unit, integration, contract, and security-sensitive negative tests.

Tests must prove:

- Token issuance accepts the documented plugin payload.
- Token issuance rejects denied entitlement.
- Token issuance rejects media source fields.
- Playback initialization accepts a valid Launch Token.
- Playback initialization consumes a Launch Token once.
- Playback initialization rejects replayed tokens.
- Playback initialization rejects expired tokens.
- Playback initialization rejects invalid issuer.
- Playback initialization rejects invalid audience.
- Playback initialization rejects invalid signature.
- Playback initialization rejects unsupported player versions.
- Playback initialization rejects blocked devices.
- Playback initialization does not resolve source before authorization.
- Playback Descriptor does not expose real video locations.
- Heartbeat requires a valid session-scoped token.
- Manifest and license endpoints require valid session scope.
- API key authentication works for plugin endpoints.
- Admin scopes are enforced.
- Error responses use the documented envelope.
- Secrets are not logged.
- Raw JWTs are not stored.

Contract tests must protect all documented endpoint names and payload shapes.

Regression tests are required for any bug involving:

- Token leakage.
- Unauthorized playback.
- Replay bypass.
- Entitlement bypass.
- Video source exposure.
- Endpoint incompatibility with the plugin.

---

## 35. Migration Rules

EF Core migrations must be versioned and production-safe.

Database changes must preserve compatibility with supported API versions.

Migration strategy must prefer additive changes before destructive changes.

Rolling deployments must be supported where practical.

Migrations must not expose, print, or move protected source data outside API-controlled storage.

Secrets and encrypted fields must remain protected during migration and backup workflows.

---

## 36. Performance And Scaling Rules

The API must be optimized for low-latency player startup.

High-frequency paths include:

- Playback token issuance.
- Playback initialization.
- Replay checks.
- Session heartbeat.
- Manifest retrieval.
- License retrieval.

Database queries must be bounded and indexed.

Token consumption must remain strongly consistent.

API nodes should be stateless.

Shared cache may be used for:

- Replay acceleration.
- Revocation lookups.
- Configuration reads.
- Version compatibility reads.
- Lesson mapping reads inside API-controlled infrastructure.

Shared cache must not replace database correctness for token consumption.

Audit and security event writes may be queued when appropriate, but security-critical token state transitions must remain strongly consistent.

---

## 37. Administration Rules

Administration APIs must require privileged authentication and explicit scopes.

Admin operations must be audited.

Admin responses must be safe and must not expose secrets or protected media source details.

Admin endpoints must support:

- Device listing.
- Device trust updates.
- Player version management.
- Lesson mapping management.
- Configuration management.
- Audit log search.
- Failed request search.
- Security event search.

Admin tooling must not become a backdoor that bypasses playback authorization.

---

## 38. Documentation Rules

API documentation must stay aligned with:

- REST_API.md.
- DATABASE.md.
- SYSTEM_ARCHITECTURE.md.
- PLUGIN_SPEC.md.

Documentation must include:

- Public endpoint contracts.
- Authentication schemes.
- JWT claims.
- Token lifetimes.
- Replay behavior.
- Error envelope.
- Rate limiting behavior.
- Version compatibility behavior.
- Deployment configuration.
- Key rotation.
- Revocation.
- Incident response.

Documentation must not expose real video storage paths, provider secrets, production API keys, or real JWT values.

---

## 39. Future Change Rules

Future features must preserve the existing plugin contract.

The API may add backward-compatible fields or endpoints only when they do not require plugin redesign.

Breaking changes require a new major API version.

The v1 contract must remain available for the existing SecureEdu Connector plugin.

New authentication models may be added only as optional future workflows and must not replace:

- API key authentication for plugin token issuance.
- Launch Token playback initialization.
- `secureedu://play?token=JWT`.

New storage providers must be hidden behind API-controlled video source resolution and must not change plugin payloads.

---

## 40. Final Rule

When generating or reviewing SecureEdu API code, the documentation is the source of truth.

If an implementation idea conflicts with the plugin workflow, REST API specification, database specification, or architecture documents, the implementation idea must be rejected.

The SecureEdu API succeeds only when the existing production SecureEdu Connector plugin can communicate with it without modification.
