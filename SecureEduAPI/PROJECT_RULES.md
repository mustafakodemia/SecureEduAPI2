# SecureEdu Project Rules

## Project Vision

SecureEdu is a commercial, production-ready secure e-learning platform composed of two primary systems:

1. **SecureEdu Connector**, a WordPress plugin that integrates with Tutor LMS Pro, WooCommerce, Elementor, and modern WordPress installations.
2. **SecureEdu API**, an ASP.NET Core .NET 9 backend that authenticates playback requests, resolves lesson video sources, and serves the external Desktop Player.

The Desktop Player already exists as a separate application. This project must not redesign, reimplement, or generate code for the Desktop Player. The only supported launch contract is:

```text
secureedu://play?token=JWT
```

The platform must protect premium lesson videos by ensuring WordPress never exposes or handles real video locations. WordPress may identify a lesson, authorize the current user, and request or generate a playback token, but it must never reveal MP4 paths, upload paths, Tutor LMS storage paths, attachment URLs, CDN URLs, or any equivalent video source.

## Architecture Rules

- The system boundary is strictly divided between WordPress, the SecureEdu API, and the external Desktop Player.
- The WordPress plugin is responsible for LMS and commerce integration only.
- The SecureEdu API is responsible for playback authorization, token validation, video source resolution, audit logging, and player-facing APIs.
- The Desktop Player is external and communicates only with the SecureEdu API after being launched with a JWT.
- The plugin must only know the Tutor LMS lesson ID and the minimum student/course context required for authorization.
- The API must resolve the lesson ID to the protected video source.
- No implementation may require the plugin to store, render, log, cache, or transmit a real video URL.
- All player launch flows must follow this sequence:

```text
Student opens lesson
Plugin reads Lesson ID
Plugin validates WordPress/Tutor/WooCommerce access
Plugin requests an API-issued JWT
Plugin launches secureedu://play?token=JWT
Desktop Player validates through SecureEdu API
API resolves Lesson ID to video source
Video playback starts
```

- All new features must preserve this separation of responsibility.

## Technology Stack

- **WordPress Plugin:** PHP 8.0+, WordPress latest stable release.
- **LMS:** Tutor LMS Pro.
- **Commerce:** WooCommerce.
- **Page Builder Compatibility:** Elementor.
- **Backend API:** ASP.NET Core on .NET 9.
- **Authentication Token Format:** JWT.
- **Database Access:** Use platform-native database abstractions unless a specific service layer requires otherwise.
- **Transport Security:** HTTPS is mandatory for all API communication.
- **Desktop Launch Protocol:** `secureedu://play?token=JWT`.

## Folder Standards

### Repository Layout

The repository should remain organized around the two owned deliverables:

```text
/wordpress-plugin
/api
/docs
/tests
PROJECT_RULES.md
```

### WordPress Plugin Structure

The plugin should follow a clear, maintainable structure:

```text
/wordpress-plugin
  /assets
  /includes
  /languages
  /templates
  /tests
  secureedu-connector.php
```

- `assets` contains CSS, JavaScript, icons, and static plugin assets.
- `includes` contains PHP classes and service code.
- `languages` contains translation files.
- `templates` contains WordPress-facing template overrides or partials.
- `tests` contains plugin tests.
- The main plugin bootstrap file must remain thin.

### API Structure

The API should follow a layered architecture:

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

- `SecureEdu.Api` contains controllers, middleware, request/response contracts, and API configuration.
- `SecureEdu.Application` contains use cases, orchestration services, authorization workflows, and interfaces.
- `SecureEdu.Domain` contains domain entities, value objects, and domain rules.
- `SecureEdu.Infrastructure` contains persistence, external integrations, configuration providers, and implementation details.

## PHP Standards

- PHP code must support PHP 8.0 and newer.
- Use strict, readable, object-oriented PHP where appropriate.
- Avoid global mutable state except where WordPress plugin bootstrapping requires it.
- Prefix all functions, classes, constants, hooks, options, transients, and metadata keys with a SecureEdu-specific prefix.
- Validate and sanitize all input.
- Escape all output.
- Use WordPress nonce verification for state-changing admin and AJAX actions.
- Do not suppress errors with `@`.
- Do not use short PHP opening tags.
- Do not hardcode environment-specific URLs, secrets, filesystem paths, or credentials.
- Do not log JWTs, real video sources, access tokens, or personally sensitive data.

## WordPress Standards

- Follow WordPress Coding Standards.
- Use WordPress APIs for hooks, options, metadata, HTTP requests, REST endpoints, nonces, capabilities, localization, and escaping.
- The plugin must be compatible with WordPress latest stable release.
- The plugin must be compatible with both classic themes and block themes.
- The plugin must not assume a specific theme.
- The plugin must not depend on Elementor internals for core playback behavior.
- Elementor support must be additive and should not be required for the plugin to function.
- Use capabilities instead of role names wherever possible.
- Admin settings must be minimal, explicit, and secure by default.
- Public frontend output must not expose implementation details.
- Plugin activation and deactivation must be reversible and must not destroy user data without explicit uninstall behavior.

## Tutor LMS Integration Rules

- Tutor LMS Pro is the source of course, lesson, enrollment, and learning context inside WordPress.
- The plugin must integrate through stable Tutor LMS and WordPress extension points wherever possible.
- The plugin must identify the current lesson ID from Tutor LMS context.
- The lesson ID is the only video-related identifier the plugin may pass into the playback token flow.
- The plugin must not read, expose, transform, or infer the real lesson video URL.
- The plugin must not expose Tutor LMS attachment URLs, upload paths, protected storage paths, or embedded media source fields.
- The plugin must respect Tutor LMS enrollment, lesson availability, course progression, preview settings, and access rules.
- If a lesson is not playable by the current user, the plugin must not generate or request a playback JWT.
- Any Tutor LMS template override must be minimal and isolated.
- Tutor LMS updates must not require invasive plugin changes.

## WooCommerce Integration Rules

- WooCommerce is responsible for purchases, orders, subscriptions, memberships, and payment-related access where applicable.
- The plugin must use WooCommerce APIs to determine purchase and entitlement state.
- The plugin must not duplicate WooCommerce order, payment, refund, or subscription logic.
- Playback authorization must account for refunded, cancelled, expired, failed, or pending orders when those states affect course access.
- WooCommerce integration must be resilient when WooCommerce is inactive, but paid-course features may be disabled with a clear admin notice.
- No payment data, card data, or sensitive WooCommerce customer data may be placed inside playback JWTs.

## REST API Rules

- The SecureEdu API must expose only versioned endpoints.
- API routes must be explicit, stable, and documented.
- All API requests must use HTTPS in production.
- API responses must use consistent error formats.
- API endpoints must validate input at the boundary.
- API endpoints must not leak internal paths, storage providers, stack traces, or video source details to unauthorized clients.
- Player-facing endpoints must validate JWTs before resolving lesson video sources.
- WordPress-facing endpoints must authenticate the plugin before issuing playback tokens.
- API contracts must be backward-compatible within a major version.
- Breaking API changes require a new API version.

## JWT Rules

- JWTs are used to launch the Desktop Player and authorize playback initialization.
- JWTs must be short-lived.
- JWTs must include only required claims.
- Required playback claims should include:
  - Student/user identifier.
  - Lesson ID.
  - Course ID when needed for authorization.
  - Issuer.
  - Audience.
  - Issued-at time.
  - Expiration time.
  - Unique token ID.
- JWTs must not include:
  - Real video URLs.
  - MP4 paths.
  - Upload paths.
  - Tutor LMS storage paths.
  - Attachment URLs.
  - CDN URLs.
  - Payment data.
  - Unnecessary personal data.
- JWTs must be signed with strong keys.
- JWT signing secrets or private keys must never be committed to source control.
- JWT validation must enforce issuer, audience, signature, expiration, and clock skew policy.
- Replay protection should be implemented for sensitive playback flows.
- Token revocation or denylisting must be supported where operationally required.

## Security Rules

- The plugin must never know the real video URL.
- The browser must never receive the real video URL.
- The Desktop Player must receive authorization from the SecureEdu API before playback.
- All secrets must be stored securely and outside source control.
- Production systems must use HTTPS only.
- Validate, sanitize, and authorize every request.
- Use least-privilege access for API keys, database accounts, and service credentials.
- Avoid exposing stack traces, exception details, filesystem paths, or infrastructure identifiers.
- Implement audit logs for playback token issuance, playback validation, failed authorization attempts, and suspicious activity.
- Rate-limit sensitive API endpoints.
- Protect against CSRF in WordPress admin and AJAX actions.
- Protect against XSS in all rendered WordPress output.
- Protect against SQL injection by using prepared statements and platform query APIs.
- Protect against SSRF by restricting outbound requests and validating configured API hosts.
- Do not store JWTs in persistent browser storage unless explicitly required and reviewed.
- Do not log Authorization headers.
- Do not log full `secureedu://play?token=JWT` URLs.

## Performance Rules

- The plugin must add minimal overhead to lesson pages.
- Do not perform expensive entitlement checks repeatedly when safe platform caching is available.
- Cache non-sensitive configuration and derived permission checks carefully.
- Never cache real video URLs inside WordPress.
- API endpoints must be optimized for low-latency player startup.
- Database queries must be indexed and bounded.
- Avoid loading plugin assets on unrelated WordPress pages.
- Avoid blocking frontend rendering with unnecessary synchronous work.
- Background jobs should handle non-critical audit processing where appropriate.
- Performance optimizations must not weaken authorization or token validation.

## Coding Standards

- Code must be readable, maintainable, and production-oriented.
- Prefer simple, explicit services over clever abstractions.
- Keep bootstrap files thin.
- Keep business rules in services or application layers, not templates or controllers.
- Validate at system boundaries.
- Use dependency injection in the .NET API.
- Use configuration binding and options validation in the .NET API.
- Use async I/O in .NET for database, network, and file operations.
- Avoid duplicating authorization rules across layers.
- Centralize token creation and validation logic.
- Centralize video source resolution inside the API.
- Errors must be actionable for operators and safe for end users.

## Naming Conventions

### General

- Use names that describe business intent.
- Avoid abbreviations unless they are widely understood.
- Names must distinguish WordPress plugin concepts from API/domain concepts.

### WordPress Plugin

- Prefix plugin identifiers with `secureedu`.
- PHP classes should use a project namespace or consistent class prefix.
- WordPress option names should use `secureedu_`.
- Hook names should use `secureedu_`.
- Nonces should use descriptive `secureedu_*` action names.
- Translation text domain should be `secureedu-connector`.

### .NET API

- Projects should use the `SecureEdu` root namespace.
- Controllers should be named by resource or workflow.
- Application services should be named by use case.
- Interfaces should describe capabilities, not implementations.
- Configuration sections should use clear names such as `Jwt`, `Playback`, `WordPress`, and `VideoSources`.

## Git Strategy

- Use feature branches for all non-trivial changes.
- Branch names should be descriptive and may use the `codex/` prefix for assistant-created work.
- Keep commits focused and reviewable.
- Commit messages should describe the behavior or rule being changed.
- Do not commit secrets, generated credentials, local environment files, build output, or dependency caches.
- Use pull requests for review before merging production-impacting changes.
- Require tests and security-sensitive review for authentication, authorization, JWT, entitlement, and video source changes.
- Main branches must remain deployable.

## Future Scalability

- The architecture must support multiple video storage providers.
- The API must be able to resolve lesson IDs to different protected source types without changing the plugin contract.
- The JWT contract should remain stable as new playback features are added.
- The plugin should support future LMS and commerce extension points without coupling playback to a single template.
- The API should support horizontal scaling.
- Stateless API nodes are preferred.
- Shared replay protection, token revocation, and audit state should use scalable infrastructure.
- Multi-tenant support should be considered in naming, configuration, and data modeling.
- Observability must include logs, metrics, and traces for playback startup and authorization flows.

## Documentation Rules

- Document all public API endpoints.
- Document JWT claims, expiration policy, issuer, audience, and validation rules.
- Document WordPress admin settings.
- Document Tutor LMS integration assumptions.
- Document WooCommerce access assumptions.
- Document deployment configuration without exposing secrets.
- Document operational procedures for key rotation, token revocation, and incident response.
- Keep documentation updated with code changes.
- Do not document or expose real video storage paths in user-facing documentation.

## Testing Rules

- Tests must cover playback authorization workflows.
- Tests must prove the plugin does not expose real video URLs.
- Tests must cover Tutor LMS lesson access decisions.
- Tests must cover WooCommerce entitlement edge cases.
- Tests must cover JWT creation, validation, expiration, invalid signature, invalid issuer, invalid audience, and replay scenarios.
- Tests must cover API authorization failures and safe error responses.
- Tests must cover configuration validation.
- WordPress plugin tests should include PHP unit tests and integration tests where practical.
- API tests should include unit, integration, and contract tests.
- Security-sensitive code must include negative tests.
- Regression tests are required for any bug involving token leakage, unauthorized playback, entitlement bypass, or video URL exposure.
