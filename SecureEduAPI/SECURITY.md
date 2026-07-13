# SecureEdu Security Bible

## Threat Model

SecureEdu protects paid e-learning video playback across three boundaries:

- WordPress with SecureEdu Connector, Tutor LMS Pro, WooCommerce, and Elementor compatibility.
- SecureEdu API on ASP.NET Core .NET 9.
- Existing external Desktop Player launched by `secureedu://play?token=JWT`.

Primary assets:

- Protected video sources.
- Playback JWT signing keys.
- Refresh tokens and API keys.
- Lesson-to-video mappings.
- Student identity and entitlement state.
- Device trust state.
- Audit and security event history.

Primary attackers:

- Unauthenticated internet users.
- Students attempting to bypass payment or enrollment.
- Users sharing tokens, devices, or captured protocol URLs.
- Malicious WordPress administrators or compromised WordPress plugins.
- Automated bots performing brute force, replay, or scraping attempts.
- Network attackers attempting interception or tampering.
- Insiders with excessive database, hosting, or logging access.

Security invariants:

- The plugin never knows the real video URL.
- The browser never receives the real video URL.
- The Desktop Player must validate through the SecureEdu API before playback.
- The API resolves video source data only after authentication, authorization, JWT validation, and replay checks.
- Raw JWTs, refresh tokens, API keys, Authorization headers, and full protocol URLs must never be logged.

## OWASP Risks

SecureEdu must be designed and reviewed against OWASP risks for web applications, APIs, and WordPress plugins.

### Broken Access Control

- Enforce Tutor LMS lesson access before token issuance.
- Enforce WooCommerce entitlement before token issuance when commerce access applies.
- Enforce API playback authorization before video source resolution.
- Do not trust lesson IDs, user IDs, course IDs, device IDs, or entitlement claims from the client without validation.
- Never expose video source data through WordPress, browser markup, API errors, logs, or client-side configuration.

### Cryptographic Failures

- Use strong JWT signing algorithms and keys.
- Store secrets outside source control.
- Store refresh tokens and API keys only as strong hashes.
- Encrypt protected video source references at rest.
- Require HTTPS in production.
- Rotate keys through documented operational procedures.

### Injection

- Use WordPress database APIs and prepared statements in plugin code.
- Use parameterized queries or trusted ORM patterns in the .NET API.
- Validate all request models at the boundary.
- Reject unexpected fields, unsafe identifiers, malformed JSON, and oversized payloads.

### Insecure Design

- Maintain strict separation between WordPress lesson context and API video source resolution.
- Design all playback around short-lived, single-use JWTs.
- Make replay protection a core workflow, not an optional feature.
- Treat logs, analytics, and support tools as data exposure surfaces.

### Security Misconfiguration

- Disable detailed errors in production.
- Require secure default settings.
- Validate configuration at startup.
- Reject insecure API base URLs, weak JWT settings, missing issuer/audience, and unsafe CORS rules.
- Keep WordPress plugin settings minimal and explicit.

### Vulnerable and Outdated Components

- Track supported Desktop Player versions in `PlayerVersions`.
- Track supported plugin versions in `PluginVersions`.
- Monitor WordPress, Tutor LMS Pro, WooCommerce, Elementor, PHP, .NET, and dependency security updates.
- Block or warn unsupported client versions according to risk.

### Identification and Authentication Failures

- Validate WordPress sessions and capabilities for plugin operations.
- Validate API keys for plugin-to-API communication.
- Validate JWT issuer, audience, signature, expiration, not-before, and `jti`.
- Do not accept unsigned JWTs or weak algorithms.

### Software and Data Integrity Failures

- Sign and verify release artifacts where practical.
- Protect deployment pipelines and environment configuration.
- Treat plugin update channels and player update channels as security-sensitive.

### Logging and Monitoring Failures

- Record token issuance, denial, consumption, replay attempts, source resolution, failed requests, device blocks, and configuration changes.
- Use `AuditLogs`, `FailedRequests`, and `SecurityEvents` according to `DATABASE.md`.
- Alert on suspicious patterns.

### Server-Side Request Forgery

- Restrict outbound requests from the plugin and API.
- Validate configured API hosts in WordPress.
- Do not let user-controlled URLs drive backend HTTP requests.

## JWT Security

Playback JWTs authorize the Desktop Player to ask the API to initialize playback. They are not video URLs, download tokens, or storage credentials.

Required JWT properties:

- Short-lived.
- Signed with strong keys.
- Contains a unique `jti`.
- Contains only required claims.
- Has explicit issuer and audience.
- Has issued-at and expiration timestamps.
- May include not-before when needed.

Allowed claims:

- User or student identifier.
- Lesson ID.
- Course ID when needed.
- Issuer.
- Audience.
- Issued-at time.
- Expiration time.
- Unique token ID.
- Optional site or tenant key.

Forbidden claims:

- Real video URLs.
- MP4 paths.
- Upload paths.
- Tutor LMS storage paths.
- Attachment URLs.
- CDN URLs.
- Payment data.
- Raw device secrets.
- Unnecessary personal data.

Validation rules:

- Reject missing, malformed, expired, premature, unsigned, or tampered tokens.
- Reject invalid issuer or audience.
- Reject unexpected algorithms.
- Enforce a tight clock skew policy.
- Validate `jti` against replay protection state.
- Validate that token user, lesson, device, and site context match authorization rules.

## Replay Protection

Replay protection prevents a captured playback JWT from initializing more than one playback session.

Required replay controls:

- Every playback JWT has a unique `jti`.
- The API stores only a hash of `jti` in `PlaybackTokens.TokenJtiHash`.
- `PlaybackTokens.TokenJtiHash` is unique.
- A newly issued token starts as `Issued`.
- On first valid use, the API atomically marks it `Consumed`.
- `PlaybackSessions.PlaybackTokenId` is unique.
- Any second use is rejected.
- Replay attempts create `AuditLogs` and `SecurityEvents` with type `ReplayDetected`.

The database is the source of truth for replay protection. Shared cache may accelerate checks but must not replace atomic SQL Server state transitions.

## Token Rotation

Playback JWTs should not be rotated because they are short-lived, single-use launch tokens. If a playback token is lost, expired, or rejected, the student must repeat the authorized launch flow from WordPress.

Refresh token rotation applies only where refresh tokens are enabled:

- Raw refresh tokens are never stored.
- Store only strong hashes in `RefreshTokens.TokenHash`.
- Rotate refresh tokens on use.
- Link rotated tokens through `RotatedFromRefreshTokenId`.
- Reuse of an old refresh token is treated as suspicious.
- Reuse creates a `SecurityEvents` record and may revoke the token family.

API key rotation:

- API keys must support planned rotation without downtime.
- New keys are issued before old keys are revoked.
- Old keys are suspended or revoked after all clients have migrated.
- Raw API keys are displayed only once at creation.

## Key Rotation

JWT signing keys, API keys, encryption keys, and provider credentials must have documented rotation procedures.

JWT signing key rules:

- Use strong asymmetric or symmetric keys according to the final deployment model.
- Prefer key identifiers so multiple active validation keys can coexist.
- Support overlap between old and new validation keys.
- Stop issuing with the old key before removing it from validation.
- Emergency rotation must revoke or reject affected tokens when compromise is suspected.

Encryption key rules:

- Protected video source references must remain encrypted at rest.
- Key rotation must support re-encryption or envelope encryption.
- Backups must remain decryptable only through authorized recovery procedures.

Operational rules:

- Key rotation must be audited.
- Key material must not be committed, logged, emailed, or placed in documentation.
- Access to production keys must be least privilege.

## HTTPS Rules

HTTPS is mandatory for all production API communication.

Rules:

- The plugin must call only HTTPS API endpoints in production.
- The Desktop Player must call only HTTPS API endpoints in production.
- TLS certificate validation must not be disabled.
- HTTP-to-HTTPS redirects are not a substitute for secure configuration.
- HSTS should be enabled where appropriate.
- Local development exceptions must be explicit and impossible to enable accidentally in production.

## Plugin Security

The SecureEdu Connector is an integration layer, not a media access layer.

Plugin rules:

- Never know, read, store, infer, cache, log, or expose real video URLs.
- Never expose Tutor LMS attachment URLs, upload paths, storage paths, or embedded media source fields.
- Use WordPress APIs for options, metadata, HTTP, REST, nonces, escaping, sanitization, and capabilities.
- Validate and sanitize all input.
- Escape all output.
- Keep frontend output minimal.
- Do not place secrets in JavaScript, HTML, data attributes, localized scripts, or public REST responses.
- Do not depend on Elementor internals for security.
- Do not use insecure debug output.

## WordPress Security

WordPress is responsible for authenticated user context and plugin execution.

Rules:

- Use capabilities rather than role names.
- Use nonces for state-changing admin, AJAX, and REST operations.
- Validate the current user before generating or requesting playback tokens.
- Keep admin settings protected by appropriate capabilities.
- Store plugin settings through WordPress options APIs.
- Treat every WordPress hook, shortcode, block, AJAX action, and REST route as a public boundary unless explicitly protected.
- Do not trust client-side values for user, course, lesson, or entitlement state.

## Tutor LMS Security

Tutor LMS Pro is the source of lesson, course, enrollment, and progression context inside WordPress.

Rules:

- Use stable Tutor LMS and WordPress extension points.
- Confirm the current lesson ID from server-side context.
- Confirm the current user can access the lesson before token issuance.
- Respect preview, enrollment, progression, and lesson availability rules.
- Do not read Tutor LMS media source fields for playback.
- Do not expose Tutor LMS storage details to the browser or API clients.

## WooCommerce Security

WooCommerce is the source of commerce entitlement where purchases, subscriptions, memberships, refunds, cancellations, or payment states affect access.

Rules:

- Use WooCommerce APIs for entitlement checks.
- Do not duplicate payment or order logic.
- Deny playback when order, subscription, or membership state no longer grants access.
- Do not put payment data, card data, order secrets, or sensitive customer data into JWTs.
- Treat refunds, chargebacks, cancellations, expirations, and pending payments as authorization-relevant states.

## REST API Security

The SecureEdu API is the security authority for playback.

Rules:

- Expose only versioned endpoints.
- Validate all request models at the boundary.
- Authenticate before use-case execution.
- Authorize before video source resolution.
- Rate-limit sensitive endpoints.
- Return safe, consistent error responses.
- Do not expose stack traces, filesystem paths, provider internals, source references, or storage details.
- Use correlation IDs.
- Store only safe token metadata.
- Keep controllers thin and enforce security through application services and middleware.

## Desktop Protocol Security

The only supported Desktop Player launch contract is:

```text
secureedu://play?token=JWT
```

Rules:

- The protocol URL contains a JWT only, not a video URL.
- The protocol URL must not be logged in full.
- The browser must not receive a real video source.
- The Desktop Player must call the SecureEdu API before playback.
- The API must reject expired, invalid, replayed, revoked, or unauthorized tokens.
- Protocol handlers must be treated as untrusted entry points.

## Rate Limiting

Rate limiting protects authentication, token issuance, playback initialization, and abuse-sensitive endpoints.

Required rate-limit dimensions:

- API key.
- User.
- Device.
- Client IP hash.
- Site or tenant key.
- Endpoint.

High-risk flows:

- Playback token issuance.
- Playback initialization.
- Refresh token use.
- API key authentication.
- Failed JWT validation.
- Device registration or trust changes.

Rate-limit events should be written to `FailedRequests` and may create `SecurityEvents` when thresholds indicate abuse.

## Nonce Strategy

WordPress nonces protect plugin state-changing browser-originated actions.

Rules:

- Use nonces for admin saves, AJAX actions, and WordPress REST routes that change state.
- Pair nonces with capability checks.
- Nonces do not replace authentication or authorization.
- Nonces must not authorize playback by themselves.
- Nonces must not contain secrets, JWTs, or video source data.

## CSRF

CSRF defenses are required for all browser-triggered state changes.

Rules:

- Require WordPress nonces for plugin admin and AJAX state changes.
- Require capability checks.
- Avoid GET requests for state changes.
- Use SameSite cookies where applicable.
- API endpoints intended for server-to-server or player communication must not rely on browser cookies alone.

## XSS

XSS prevention is mandatory because a compromised lesson page could steal launch tokens or manipulate student actions.

Rules:

- Escape all output using the correct WordPress escaping function for the context.
- Sanitize all saved settings and request input.
- Avoid inline scripts where possible.
- Do not expose JWTs in persistent browser storage.
- Do not expose secrets through localized scripts or DOM attributes.
- Apply Content Security Policy where deployment allows.

## SQL Injection

Rules:

- Use WordPress prepared statements and platform APIs in the plugin.
- Use parameterized data access in the .NET API.
- Never concatenate user-controlled values into SQL.
- Validate identifiers such as lesson IDs, user IDs, site keys, and token IDs.
- Treat reporting, audit search, and admin filters as injection surfaces.

## SSRF

SSRF controls are required for plugin and API outbound calls.

Rules:

- Validate configured API base URLs in the plugin.
- Restrict production API hosts to approved domains.
- Do not allow arbitrary user-provided URLs for backend requests.
- Block private, loopback, link-local, metadata, and internal network targets unless explicitly required for trusted deployment.
- Do not follow redirects to unapproved hosts.

## Timing Attacks

Timing side channels must be minimized for secrets and authentication outcomes.

Rules:

- Compare token hashes, API key hashes, and signatures using constant-time comparison where applicable.
- Return generic authentication failure messages.
- Avoid revealing whether a user, key, token, or device exists through response timing or wording.
- Normalize failure paths for invalid JWTs, revoked tokens, and unknown tokens where practical.

## Replay Attacks

Replay attacks are attempts to reuse captured tokens, protocol URLs, refresh tokens, or API credentials.

Rules:

- Playback JWTs are short-lived and single-use.
- Refresh tokens rotate on use.
- API keys are scoped, revocable, and monitored.
- Device and IP hash correlation should be used to detect unusual reuse.
- Replays must be audited and escalated to `SecurityEvents`.

## Brute Force

Brute-force defenses apply to token validation, API keys, refresh tokens, and repeated playback attempts.

Rules:

- Rate-limit by IP hash, API key, device, user, and endpoint.
- Record repeated failures in `FailedRequests`.
- Escalate suspicious patterns into `SecurityEvents`.
- Lock, suspend, or challenge risky devices or API keys according to policy.
- Do not reveal whether a guessed identifier is valid.

## Device Validation

Device validation supports trust decisions for the Desktop Player.

Rules:

- Track devices in `Devices`.
- Store device identifiers and fingerprints as hashes.
- Associate device trust state with users and player versions.
- Reject blocked or revoked devices.
- Restrict outdated player versions through `PlayerVersions`.
- Record suspicious device changes.
- Device trust must supplement, not replace, user and token authorization.

## Audit Strategy

Audit strategy follows the database model in `DATABASE.md`.

Events that must be audited:

- Playback token issuance, denial, consumption, expiry, revocation, and replay.
- Playback session start, heartbeat anomalies, completion, failure, expiration, and revocation.
- Video source resolution.
- Tutor LMS or WooCommerce access denial.
- API key creation, use, suspension, and revocation.
- Configuration changes.
- Device trust changes.
- Unsupported player or plugin versions.
- Rate-limit and brute-force events.

Audit safety:

- Do not log raw JWTs.
- Do not log raw refresh tokens.
- Do not log API key secrets.
- Do not log full protocol URLs.
- Do not log Authorization headers.
- Do not log real video URLs.
- Hash sensitive correlation values such as IP and user agent.

## Secrets Management

Secrets include JWT signing keys, API keys, refresh tokens, encryption keys, provider credentials, database credentials, and deployment credentials.

Rules:

- Never commit secrets to source control.
- Never place secrets in documentation.
- Never expose secrets to browser JavaScript.
- Never log secrets.
- Store production secrets in an approved secret manager.
- Use least-privilege access.
- Rotate secrets on a schedule and immediately after suspected compromise.
- Separate development, staging, and production secrets.

## Configuration Security

Configuration must be validated and secure by default.

Rules:

- Reject insecure production settings at startup.
- Store sensitive configuration encrypted or as secret references.
- Use `Configurations` for API-managed runtime settings where appropriate.
- Audit configuration changes.
- Keep plugin admin settings minimal.
- Prevent configuration from enabling real video URL exposure through WordPress.
- Do not allow production to run with debug secrets, test keys, disabled TLS validation, or permissive CORS.

## Environment Variables

Environment variables may be used for deployment-specific settings and secret references.

Rules:

- Environment variables must not be printed in logs.
- Environment variable names should be descriptive and scoped to SecureEdu.
- Production secrets should prefer secret-manager injection over plain environment values where available.
- Missing required variables must fail fast at startup.
- Development defaults must not silently apply to production.
- Environment variables must not contain raw video URLs unless they are provider-level configuration controlled by the API environment and never exposed to WordPress.

## Logging Rules

Logging must be useful for operations and safe for security.

Never log:

- Raw JWTs.
- Refresh tokens.
- API key secrets.
- Authorization headers.
- Full `secureedu://play?token=JWT` URLs.
- Real video URLs.
- Provider source references.
- Payment data.
- Stack traces in user-facing responses.

Always prefer:

- Correlation IDs.
- Safe event codes.
- Token record IDs instead of token values.
- Hashed IPs and user agents.
- Sanitized metadata.
- Stable failure reasons that do not reveal secrets.

## Incident Response

Security incidents must be handled with speed, evidence preservation, and clear containment.

Potential incidents:

- JWT signing key compromise.
- API key compromise.
- Refresh token replay.
- Playback token replay spike.
- Unauthorized video source exposure.
- Database access anomaly.
- Compromised WordPress site or plugin settings.
- Abusive device or player version.
- Vulnerable plugin, player, or API release.

Response phases:

- Detect through `SecurityEvents`, alerts, logs, and support reports.
- Triage severity and affected assets.
- Contain by revoking keys, blocking devices, suspending API keys, disabling mappings, or tightening rate limits.
- Eradicate root cause.
- Recover service with validated secure configuration.
- Review audit trails.
- Rotate affected secrets.
- Notify stakeholders according to legal and commercial obligations.
- Add regression tests and monitoring rules.

Emergency controls:

- Revoke API keys.
- Rotate JWT signing keys.
- Disable token issuance for a site key.
- Block player versions.
- Block devices.
- Disable lesson mappings.
- Reduce JWT TTL.
- Increase rate limits strictness.

## Future Security Improvements

Future improvements must preserve the existing architecture and never move real video URL knowledge into WordPress.

Recommended improvements:

- Hardware-backed key storage or managed HSM integration.
- Signed Desktop Player builds and update verification.
- Device attestation where practical.
- Stronger anomaly detection over `FailedRequests` and `SecurityEvents`.
- Tenant-level security policies.
- Security dashboards for replay attempts, token failures, and source resolution.
- Automated secret rotation.
- Formal penetration testing.
- Static application security testing.
- Dependency vulnerability scanning.
- Content Security Policy hardening for plugin-rendered pages.
- Centralized SIEM integration.
- Privacy-aware audit retention policies.
