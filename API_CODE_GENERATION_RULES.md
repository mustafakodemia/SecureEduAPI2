# SecureEdu API Code Generation Rules

Version: 1.0.0

Status: Mandatory API Coding Rules

Source Documents:

- PROJECT_RULES.md
- SYSTEM_ARCHITECTURE.md
- DATABASE.md
- REST_API.md
- PLUGIN_SPEC.md
- SECURITY.md
- API_PROJECT_RULES.md
- API_ARCHITECTURE.md
- API_DATABASE.md
- API_ENDPOINTS.md
- API_SECURITY.md
- API_IMPLEMENTATION_PLAN.md

---

## 1. Purpose

This document defines mandatory coding rules for every future SecureEdu API implementation.

This document is documentation only. It does not implement code, scaffold projects, create files, create migrations, or change behavior.

Every future implementation must preserve the existing SecureEdu Connector plugin contract.

The only supported Desktop Player launch contract is:

```text
secureedu://play?token=JWT
```

The API must never require WordPress, Tutor LMS Pro, WooCommerce, Elementor, the browser, or the plugin to know, send, receive, store, cache, log, render, or infer real video URLs.

---

## 2. Mandatory Reading Order

Before generating or modifying any API implementation, read:

1. PROJECT_RULES.md
2. SYSTEM_ARCHITECTURE.md
3. DATABASE.md
4. REST_API.md
5. PLUGIN_SPEC.md
6. SECURITY.md
7. API_PROJECT_RULES.md
8. API_ARCHITECTURE.md
9. API_DATABASE.md
10. API_ENDPOINTS.md
11. API_SECURITY.md
12. API_IMPLEMENTATION_PLAN.md
13. API_CODE_GENERATION_RULES.md

If any implementation idea conflicts with these documents, reject the implementation idea.

---

## 3. Architecture Rules

The API architecture is fixed.

The API must:

- Use .NET 9.
- Use ASP.NET Core Web API.
- Use Entity Framework Core.
- Use SQL Server.
- Use Dependency Injection.
- Use JWT.
- Use Serilog.
- Use Swagger/OpenAPI.
- Use FluentValidation where appropriate.
- Use AutoMapper only for explicit safe DTO mapping.
- Use Clean Architecture.
- Use SOLID.
- Use Repository Pattern.

The API must not:

- Redesign the existing plugin communication contract.
- Rename documented endpoints.
- Change documented request payloads.
- Replace Launch Tokens with sessions.
- Introduce an incompatible authentication model.
- Require the plugin to send video source data.
- Read WordPress, Tutor LMS, WooCommerce, Elementor, or WordPress media databases.
- Resolve protected video sources before authentication, authorization, replay validation, and required device policy.

All public endpoints must remain versioned under:

```text
/api/v1
```

---

## 4. Clean Architecture

The API solution must preserve these layers:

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
    /SecureEdu.Infrastructure.Tests
    /SecureEdu.Contract.Tests
```

Layer responsibilities:

- `SecureEdu.Api` contains controllers, middleware, filters, authentication setup, authorization setup, Swagger setup, HTTP contracts, API configuration, and host composition.
- `SecureEdu.Application` contains use cases, DTOs, validators, mapping profiles, orchestration services, authorization workflows, token workflows, and interfaces.
- `SecureEdu.Domain` contains entities, value objects, enums, domain rules, domain invariants, and domain events.
- `SecureEdu.Infrastructure` contains EF Core, SQL Server, repositories, cryptography providers, JWT providers, API key providers, cache providers, logging sinks, video source providers, configuration providers, rate limiting, and external infrastructure adapters.

Dependency rules:

- Domain depends on no API, Application, or Infrastructure implementation detail.
- Application may depend on Domain and abstractions.
- Infrastructure implements Application abstractions.
- API composes Application and Infrastructure.
- Controllers must not query EF Core directly.
- Infrastructure must not call controllers.
- Domain must not reference ASP.NET Core, EF Core, Serilog, HTTP, JWT libraries, or SQL Server provider types.

---

## 5. SOLID

Every implementation must follow SOLID principles.

Single Responsibility:

- Each class has one clear reason to change.
- Controllers handle HTTP only.
- Services orchestrate use cases.
- Repositories access persistence only.
- Validators validate request models.
- Providers integrate infrastructure concerns.

Open/Closed:

- New video providers, cache providers, and logging sinks should be added behind abstractions.
- Existing plugin and player contracts must not be modified to add providers.

Liskov Substitution:

- Interface implementations must preserve expected behavior and security guarantees.
- Test doubles must not change production semantics.

Interface Segregation:

- Prefer narrow interfaces by capability.
- Do not create broad service interfaces that expose unrelated methods.

Dependency Inversion:

- Application services depend on abstractions.
- Infrastructure details are injected.
- No service should instantiate infrastructure dependencies manually.

---

## 6. Dependency Injection

Dependency Injection is mandatory.

Rules:

- Register all services through explicit composition.
- Use constructor injection for required dependencies.
- Use options binding for configuration.
- Validate options at startup.
- Keep service lifetimes correct.
- Keep DbContext and repositories scoped.
- Keep stateless validators and mappers scoped or singleton only when safe.
- Keep cache clients and provider factories singleton only when thread-safe.
- Keep cryptography and token services registered through secure key access.

Forbidden:

- Manual service construction inside controllers or services.
- Service locator patterns in domain or application logic.
- Static mutable global state for runtime dependencies.
- Hidden dependencies through ambient context.
- Hardcoded secrets or environment-specific values.

---

## 7. Repository Pattern

Repositories isolate persistence concerns.

Required repository families include:

- User repositories.
- Site repositories.
- Course repositories.
- Lesson repositories.
- Lesson mapping repositories.
- Video source repositories.
- Playback token repositories.
- Playback session repositories.
- Playback heartbeat repositories.
- Device repositories.
- API key repositories.
- Refresh token repositories.
- Configuration repositories.
- Player version repositories.
- Plugin version repositories.
- Audit log repositories.
- Failed request repositories.
- Security event repositories.
- Application log repositories.

Repository rules:

- Repositories access data only.
- Repositories must not own business authorization.
- Repositories must not generate JWTs.
- Repositories must not validate API keys beyond data lookup support.
- Repositories must not issue tokens.
- Repositories must not call controllers.
- Repositories must not expose raw secrets.
- Repositories must not return raw protected source references to controllers.
- Repositories must not return EF entities directly from API endpoints.
- Token consumption must be atomic.
- Replay protection must rely on strongly consistent SQL Server state.

---

## 8. Entity Rules

Domain entities model business state and invariants.

Persistence entities or EF mappings must preserve the documented SQL Server database model.

Required entity areas:

- Sites.
- Users.
- Courses.
- Lessons.
- LessonMappings.
- VideoSources.
- PlaybackTokens.
- PlaybackSessions.
- PlaybackHeartbeats.
- Devices.
- RefreshTokens.
- ApiKeys.
- Configurations.
- PlayerVersions.
- PluginVersions.
- ApplicationLogs.
- AuditLogs.
- FailedRequests.
- SecurityEvents.

Entity rules:

- Raw JWTs must never be stored.
- Raw API keys must never be stored.
- Raw refresh tokens must never be stored.
- Authorization headers must never be stored.
- Full `secureedu://play?token=JWT` URLs must never be stored.
- Token `jti` values must be stored only as hashes.
- Device identifiers and fingerprints must be stored only as hashes.
- Protected source references must be encrypted or otherwise protected at rest.
- Status columns must use approved enum values.
- Date and time values must use UTC.
- High-volume records must support bounded retention.

Domain entities must not:

- Depend on EF Core.
- Depend on ASP.NET Core.
- Depend on JWT libraries.
- Depend on Serilog.
- Expose provider credentials.
- Expose public response DTOs.

---

## 9. DTO Rules

DTOs preserve the REST API contract.

DTOs must:

- Match documented request payloads.
- Match documented response payloads.
- Use UTC ISO 8601 timestamps.
- Use the documented error envelope.
- Use placeholders for token and secret examples.
- Separate request models from response models.
- Separate API contracts from domain entities.

DTOs must not expose:

- Internal EF Core entities.
- Raw JWTs except the documented Launch Token issuance response.
- Refresh token hashes.
- API key hashes.
- Authorization headers.
- Encrypted source references.
- Provider source references.
- Real video URLs.
- MP4 paths.
- Upload paths.
- Tutor LMS storage paths.
- Attachment URLs.
- CDN URLs.
- Filesystem paths.
- Stack traces.

Mapping rules:

- AutoMapper may be used only for explicit safe mappings.
- Mapping profiles must not hide security-sensitive transformations.
- Mapping profiles must not map protected source references into public response models.
- Response DTOs must be reviewed against REST_API.md and API_ENDPOINTS.md.

---

## 10. Controller Rules

Controllers expose the documented REST API and stay thin.

Controllers may:

- Bind route values.
- Bind query values.
- Bind headers.
- Bind request bodies.
- Trigger validation.
- Enforce authentication and authorization metadata.
- Call one application use case.
- Return documented response models.

Controllers must not:

- Contain business workflows.
- Query EF Core directly.
- Generate JWTs directly.
- Validate JWT internals directly.
- Consume Launch Tokens directly.
- Resolve protected video sources directly.
- Write audit records directly except through application services.
- Return domain entities directly.
- Return EF Core entities directly.
- Return undocumented payload shapes.
- Return stack traces.
- Return provider internals.

Controller names should be resource or workflow based:

- `AuthController`
- `PlaybackController`
- `LessonMappingsController`
- `HealthController`
- `AdminDevicesController`
- `AdminPlayerVersionsController`
- `PluginController`
- `ConfigurationController`
- `LogsController`

---

## 11. Service Rules

Application services own use-case orchestration.

Core service capabilities include:

- Playback token issuance.
- Playback token validation.
- JWT issuance.
- JWT validation.
- API key authentication support.
- Replay protection.
- Playback initialization.
- Playback Session lifecycle.
- Playback authorization.
- Playback delivery authorization.
- Lesson mapping validation.
- Protected video source resolution orchestration.
- Device registration.
- Device validation.
- Heartbeat handling.
- Audit logging.
- Failed request logging.
- Security event creation.
- Configuration management.
- Version compatibility.
- Rate limit policy.

Service rules:

- Services must depend on interfaces for infrastructure concerns.
- Services must enforce authentication, authorization, replay, device, and source-resolution ordering.
- Services must return application results or DTOs, not EF entities.
- Services must not expose provider secrets.
- Services must not expose raw source references.
- Services must not duplicate authorization logic across layers.
- Services must not silently accept undocumented replacement payloads.

Protected source resolution may occur only after required authentication, authorization, replay protection, mapping validation, version policy, and device policy succeed.

---

## 12. Validation Rules

FluentValidation must be used for request validation where appropriate.

Validation must occur at system boundaries.

Validation must cover:

- Required fields.
- Field formats.
- Approved enum values.
- Safe text fields.
- Pagination bounds.
- Date range bounds.
- Timestamp ranges.
- Version values.
- Client type values.
- Token purpose.
- Route ID formats.
- Request body size.
- Content type.
- Semantic validity.

Launch Token issuance validation must reject:

- Missing `siteKey`.
- Missing `wordpressUserId`.
- Missing `tutorLessonId`.
- Invalid entitlement.
- `entitlement.isAllowed` not true.
- Invalid `entitlement.checkedAt`.
- Media source fields.
- Video URLs.
- Attachment URLs.
- Upload paths.
- CDN URLs.
- Provider references.

Playback initialization validation must reject:

- Missing bearer token.
- Non-Launch Token bearer token.
- Missing device data when device validation is enabled.
- Unsupported player version.
- Invalid platform.

Validation errors must:

- Use the documented error envelope.
- Be deterministic.
- Avoid exposing internals.
- Avoid revealing whether guessed tokens, users, keys, devices, or lessons exist.

---

## 13. Logging Rules

Serilog is required for application logging.

Logging must be useful for operations and safe for security review.

Always prefer:

- Correlation IDs.
- Stable event codes.
- Route templates instead of full URLs.
- Record IDs instead of token values.
- API key IDs instead of API key secrets.
- Hashed IP addresses.
- Hashed user agents.
- Sanitized metadata.
- Safe failure codes.

Never log:

- Raw JWTs.
- Session access tokens.
- Refresh tokens.
- API key secrets.
- Authorization headers.
- Full `secureedu://play?token=JWT` URLs.
- Real video URLs.
- Provider source references.
- Storage paths.
- Payment data.
- Passwords.
- Stack traces in client-facing responses.

Required durable record types:

- `AuditLogs`
- `FailedRequests`
- `SecurityEvents`
- `ApplicationLogs` when database-backed operational logging is required

Replay attempts must create failed request, audit, and security event records.

---

## 14. Performance Rules

The API must be optimized for low-latency player startup without weakening security.

High-frequency paths:

- `POST /api/v1/auth/playback-token`
- `POST /api/v1/playback/initialize`
- `POST /api/v1/playback/sessions/{playbackSessionId}/heartbeat`
- `GET /api/v1/playback/sessions/{playbackSessionId}/manifest`
- `POST /api/v1/playback/sessions/{playbackSessionId}/license`

Performance rules:

- Use async I/O for database, cache, provider, and network operations.
- Keep database queries bounded.
- Use documented indexes.
- Avoid N+1 database query patterns.
- Keep heartbeat writes bounded and throttled.
- Cache safe metadata only.
- Keep API nodes stateless where practical.
- Use shared cache for safe configuration, version policy, revocation hints, replay denial hints, and rate-limit counters.
- Do not use cache as the source of truth for token consumption.
- Do not optimize by weakening authentication, authorization, replay protection, or source resolution rules.

Forbidden cache entries:

- Raw JWTs.
- Raw API keys.
- Raw refresh tokens.
- Full launch URLs.
- Authorization headers.
- Real video URLs outside API-controlled infrastructure.

---

## 15. Security Rules

Security-sensitive behavior must be implemented before production use.

The API must enforce:

- HTTPS in production.
- API key authentication for plugin endpoints.
- Bearer JWT authentication for playback endpoints.
- Session-scoped JWT validation for runtime playback endpoints.
- Admin authentication and explicit scopes for admin endpoints.
- JWT issuer, audience, signature, expiration, not-before, algorithm, purpose, and `jti` validation.
- Replay protection.
- Token revocation.
- Refresh token rotation where refresh tokens are enabled.
- Device blocking.
- Player version blocking.
- Plugin version blocking.
- Rate limiting.
- Safe error handling.
- Audit logging.
- Secret redaction.
- Secure configuration validation.

Secrets include:

- JWT signing keys.
- JWT validation keys.
- API keys.
- Refresh tokens.
- Encryption keys.
- Provider credentials.
- Database credentials.
- Cache credentials.
- Deployment credentials.

Security rules:

- Never commit secrets.
- Never place production secrets in documentation.
- Never expose secrets to browser JavaScript.
- Never log secrets.
- Store production secrets in approved secret providers.
- Use least privilege.
- Separate development, staging, and production secrets.
- Rotate secrets after suspected compromise.

Protected source rules:

- Protected source references live only inside API-controlled infrastructure.
- Protected source references must be encrypted or otherwise protected at rest.
- Public responses must use player-safe descriptors only.
- Manifest segment references must point back to API session endpoints when exposed.

---

## 16. Testing Rules

API tests must include:

- Unit tests.
- Integration tests.
- Contract tests.
- Persistence tests.
- Security negative tests.
- Replay concurrency tests.
- Logging redaction tests.
- Swagger contract tests.
- Regression tests.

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

Contract tests must protect:

- Endpoint names.
- HTTP methods.
- Route templates.
- Authentication schemes.
- Required headers.
- Request payloads.
- Response payloads.
- Error envelope.
- Status codes.

Regression tests are required for any bug involving:

- Token leakage.
- Unauthorized playback.
- Replay bypass.
- Entitlement bypass.
- Device bypass.
- Source exposure.
- Endpoint incompatibility with the plugin.

---

## 17. Naming Rules

General naming:

- Use names that describe business intent.
- Avoid unclear abbreviations.
- Distinguish WordPress plugin concepts from API/domain concepts.
- Use `SecureEdu` as the root namespace.

Project names:

- `SecureEdu.Api`
- `SecureEdu.Application`
- `SecureEdu.Domain`
- `SecureEdu.Infrastructure`
- `SecureEdu.Api.Tests`
- `SecureEdu.Application.Tests`
- `SecureEdu.Domain.Tests`
- `SecureEdu.Infrastructure.Tests`
- `SecureEdu.Contract.Tests`

Type suffixes:

- Controllers end with `Controller`.
- Application services end with `Service`.
- Repositories end with `Repository`.
- Validators end with `Validator`.
- Providers end with `Provider`.
- Factories end with `Factory`.
- Options classes end with `Options`.
- Request DTOs end with `Request`.
- Response DTOs end with `Response`.
- Event records end with `Event` where appropriate.

Interface naming:

- Interface names should describe capabilities.
- Use the repository and service naming style already established by the codebase once implementation exists.
- Avoid vague names such as `IManager`, `IHelper`, or `IProcessor`.

Database naming:

- Table names use PascalCase plural nouns.
- Column names use PascalCase.
- Primary keys use singular table name plus `Id`.
- Foreign keys use referenced singular table name plus `Id`.
- UTC time columns end with `At`.
- Hash columns end with `Hash`.
- Encrypted columns end with `Encrypted`.

---

## 18. Folder Rules

Folder structure must follow API_ARCHITECTURE.md.

API layer:

```text
/SecureEdu.Api
  /Controllers
  /Contracts
  /Middleware
  /Filters
  /Authentication
  /Authorization
  /Configuration
  /Swagger
```

Application layer:

```text
/SecureEdu.Application
  /Abstractions
  /Auth
  /Playback
  /Lessons
  /Devices
  /Configuration
  /Logs
  /Administration
  /DTOs
  /Validation
  /Mapping
  /Common
```

Domain layer:

```text
/SecureEdu.Domain
  /Sites
  /Users
  /Courses
  /Lessons
  /VideoSources
  /Playback
  /Devices
  /ApiKeys
  /Audit
  /Configuration
  /Versions
  /Security
  /Common
```

Infrastructure layer:

```text
/SecureEdu.Infrastructure
  /Persistence
  /Repositories
  /Identity
  /Jwt
  /ApiKeys
  /Caching
  /VideoSources
  /Logging
  /Audit
  /Cryptography
  /Configuration
  /RateLimiting
  /Clock
```

Folder rules:

- One public type per file unless a small nested type is clearly private to its parent.
- Keep request and response contracts out of domain entities.
- Keep EF Core configuration in Infrastructure.
- Keep provider-specific video source logic in Infrastructure.
- Keep cross-cutting HTTP middleware in API.
- Keep use-case orchestration in Application.
- Do not create miscellaneous `Helpers` folders for business logic.

---

## 19. Documentation Rules

Every future implementation must keep documentation aligned with behavior.

Document:

- Public endpoint contracts.
- Authentication schemes.
- JWT claims.
- Token lifetimes.
- Replay behavior.
- Error envelope.
- Rate limiting behavior.
- Device validation behavior.
- Version compatibility behavior.
- Deployment configuration.
- Key rotation.
- Revocation.
- Incident response.

Documentation must not expose:

- Real video storage paths.
- Provider credentials.
- Production API keys.
- Real JWT values.
- Authorization headers.
- Refresh tokens.
- Database credentials.
- Internal filesystem paths.

Code documentation rules:

- Public APIs should have concise XML documentation where useful.
- Comments must explain non-obvious security, concurrency, replay, or source-resolution behavior.
- Do not add comments that merely restate the code.
- Do not leave TODO comments in production code.
- Do not leave placeholder documentation.

---

## 20. Forbidden Patterns

Forbidden implementation patterns:

- Redesigning the plugin workflow.
- Replacing Launch Tokens with sessions.
- Adding a different launch contract.
- Changing `secureedu://play?token=JWT`.
- Renaming documented endpoints.
- Changing documented request payloads.
- Requiring WordPress cookies for API authorization.
- Requiring WordPress nonces for API playback endpoints.
- Reading WordPress databases from the API.
- Reading Tutor LMS tables from the API.
- Reading WooCommerce tables from the API.
- Reading Elementor data from the API.
- Reading WordPress upload folders from the API.
- Requiring the plugin to send media source data.
- Returning real video URLs to WordPress, browser, logs, or unauthorized clients.
- Logging raw JWTs.
- Logging refresh tokens.
- Logging API key secrets.
- Logging Authorization headers.
- Logging full launch URLs.
- Storing raw JWTs.
- Storing raw API keys.
- Storing raw refresh tokens.
- Accepting session-scoped JWTs as Launch Tokens.
- Resolving protected sources before authorization.
- Letting controllers query EF Core directly.
- Letting repositories own business authorization.
- Letting repositories generate JWTs.
- Returning EF entities from controllers.
- Swallowing security exceptions silently.
- Returning stack traces in API responses.
- Using cache as source of truth for token consumption.
- Committing secrets.
- Adding undocumented public endpoints.
- Adding placeholder implementations.
- Adding fake production values.

---

## 21. Required Patterns

Required implementation patterns:

- Clean Architecture.
- Constructor injection.
- Strongly typed options.
- Startup configuration validation.
- Centralized exception handling.
- Common safe error envelope.
- Correlation ID propagation.
- FluentValidation at request boundaries.
- Explicit DTO mapping.
- Repository abstractions for persistence.
- EF Core configurations in Infrastructure.
- Atomic token consumption.
- Hashed `jti` storage.
- Strong hashing for API keys and refresh tokens.
- Encrypted or protected source references.
- Session-scoped JWTs for runtime playback endpoints.
- API key authentication for plugin token issuance.
- Bearer JWT authentication for playback initialization.
- Admin scopes for administration endpoints.
- Rate limiting on sensitive endpoints.
- Serilog with secret redaction.
- Durable audit records for security-sensitive events.
- Failed request records for security-relevant failures.
- Security events for suspicious or high-risk behavior.
- Contract tests for plugin compatibility.
- Negative tests for security-sensitive flows.
- Swagger examples with placeholders only.

The implementation must preserve this required workflow:

```text
Plugin validates WordPress/Tutor/WooCommerce access
Plugin requests Launch Token
API validates API key and request
API issues short-lived JWT
Plugin launches secureedu://play?token=JWT
Desktop Player submits Launch Token
API validates Launch Token
API consumes Launch Token once
API validates device and player version
API creates Playback Session
API resolves protected source internally
API returns player-safe Playback Descriptor
Runtime playback uses session-scoped endpoints
```

---

## 22. Final Rule

The documentation is the source of truth.

If generated code conflicts with PROJECT_RULES.md, SYSTEM_ARCHITECTURE.md, DATABASE.md, REST_API.md, PLUGIN_SPEC.md, SECURITY.md, API_PROJECT_RULES.md, API_ARCHITECTURE.md, API_DATABASE.md, API_ENDPOINTS.md, API_SECURITY.md, API_IMPLEMENTATION_PLAN.md, or this document, the generated code is invalid.

The SecureEdu API succeeds only when the existing production SecureEdu Connector plugin can communicate with it without modification and real video source data remains protected inside API-controlled infrastructure.
