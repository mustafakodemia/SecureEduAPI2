# SecureEdu API Security Architecture

Version: 1.0.0

Status: Backend Security Architecture Specification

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
- API_DATABASE.md
- API_ENDPOINTS.md

---

## 1. Purpose

This document defines the complete backend security architecture for SecureEdu API.

The API is the security authority for Launch Token issuance, Launch Token validation, replay protection, Playback Session creation, device validation, heartbeat handling, API key authentication, rate limiting, request signing, logging, audit, incident response, and API-controlled protected video source resolution.

This document is documentation only. It does not define implementation code.

The SecureEdu API must remain fully compatible with the existing SecureEdu Connector WordPress plugin and the external SecureEdu Desktop Player.

The fixed Desktop Player launch contract is:

```text
secureedu://play?token=JWT
```

The plugin sends lesson identity and authorization context only. The plugin must never send, receive, store, cache, log, render, or infer real video URLs, MP4 paths, upload paths, Tutor LMS storage paths, attachment URLs, CDN URLs, provider references, or storage credentials.

---

## 2. Security Goals

The backend security architecture exists to protect:

- Paid and protected lesson video sources.
- API-controlled lesson-to-video-source mappings.
- Launch Tokens and session-scoped JWTs.
- JWT signing keys and validation keys.
- API keys and refresh tokens.
- Device trust state.
- Playback Session state.
- Audit, failed request, and security event history.
- Runtime configuration and secret references.
- Tenant and site boundaries.

The API must guarantee:

- Authentication happens before authorization.
- Authorization happens before protected source resolution.
- Replay protection happens before Playback Session creation.
- Device validation happens before playback delivery.
- Protected source references stay inside API-controlled infrastructure.
- Runtime playback uses session-scoped authorization.
- Security-relevant events are logged and audited without leaking secrets.

---

## 3. Trust Boundaries

SecureEdu has three runtime surfaces:

- SecureEdu Connector WordPress plugin.
- SecureEdu API on ASP.NET Core .NET 9.
- Existing external SecureEdu Desktop Player.

The WordPress plugin is trusted only to report server-side WordPress, Tutor LMS Pro, and WooCommerce context after it authenticates the user and validates entitlement. The API still validates API key authentication, site identity, plugin compatibility, request shape, entitlement result, active lesson mapping, and configured policy before issuing a Launch Token.

The Desktop Player is trusted only after it submits a valid Launch Token and receives a session-scoped token from the API. Protocol handler input is always treated as untrusted.

SQL Server is the source of truth for token lifecycle, replay protection, Playback Sessions, devices, lesson mappings, API keys, audit logs, failed requests, security events, configuration, and version policy.

---

## 4. Security Invariants

The following rules are non-negotiable:

- HTTPS is mandatory in production.
- API endpoints must remain versioned under `/api/v1`.
- The plugin launch workflow must remain Launch Token based.
- A Launch Token is not a Playback Session.
- One Launch Token may initialize at most one Playback Session.
- Session-scoped JWTs must not be accepted as Launch Tokens.
- Refresh tokens must not issue or renew Launch Tokens.
- The API must not read WordPress, Tutor LMS, WooCommerce, Elementor, or WordPress media databases.
- Raw JWTs must never be stored.
- Raw API keys must never be stored.
- Raw refresh tokens must never be stored.
- Authorization headers must never be stored.
- Full `secureedu://play?token=JWT` URLs must never be logged or stored.
- Protected video source references must remain encrypted or otherwise protected at rest.
- Responses must not expose stack traces, filesystem paths, provider internals, storage paths, or real video URLs.
- Admin operations must require privileged authentication, explicit scopes, and audit logging.

---

## 5. Security Layering

Security is enforced in layers:

1. Transport security through HTTPS and production TLS rules.
2. Correlation ID propagation and request normalization.
3. Request size, content type, method, and payload validation.
4. Authentication through API keys, bearer JWTs, or privileged admin credentials.
5. Endpoint authorization through explicit scopes and token purpose.
6. Version compatibility checks for plugins and players.
7. Launch Token cryptographic validation.
8. Replay protection through atomic token consumption.
9. Device validation and trust policy.
10. Playback authorization and concurrency policy.
11. API-only protected source resolution.
12. Session-scoped manifest, license, heartbeat, and end-session validation.
13. Safe logging, audit records, failed request records, and security events.

Protected source resolution must never occur before the required earlier layers succeed.

---

## 6. Authentication Model

The API supports the documented authentication schemes only.

Plugin-to-API authentication uses API key headers:

```text
X-SecureEdu-Key-Id
X-SecureEdu-Key
```

Desktop Player playback initialization uses:

```text
Authorization: Bearer <playback-jwt>
```

Playback runtime calls use:

```text
Authorization: Bearer <session-scoped-jwt>
```

Admin endpoints require a privileged bearer token or privileged API key with explicit scopes.

The API must not require WordPress cookies, WordPress nonces, browser sessions, or direct WordPress database access.

---

## 7. Launch Token Validation

Launch Tokens are short-lived JWTs issued by:

```text
POST /api/v1/auth/playback-token
```

They are passed to the Desktop Player through:

```text
secureedu://play?token=JWT
```

They are submitted by the player to:

```text
POST /api/v1/playback/initialize
```

Launch Token validation requires:

- A syntactically valid bearer token.
- A supported token purpose for playback initialization.
- A permitted signing algorithm.
- A valid signature.
- A valid issuer.
- A valid audience.
- A valid `iat`.
- A valid `exp`.
- A valid `nbf` when present.
- A tight clock skew policy.
- A unique `jti`.
- A matching stored `PlaybackTokens.TokenJtiHash`.
- A token lifecycle state of `Issued`.
- No revocation, expiration, rejection, failure, or prior consumption.
- Site, user, lesson, course, and mapping context consistent with stored token metadata.

Launch Token validation must reject:

- Missing tokens.
- Malformed tokens.
- Unsigned tokens.
- Tampered tokens.
- Tokens using unexpected algorithms.
- Expired tokens.
- Premature tokens.
- Tokens with invalid issuer or audience.
- Tokens missing required claims.
- Tokens with forbidden claims.
- Tokens whose `jti` is unknown or not in an acceptable state.
- Replayed, revoked, consumed, rejected, failed, or expired tokens.

The API must not resolve video source data while a Launch Token is invalid or unconsumed.

---

## 8. JWT

JWTs are authorization artifacts, not video access artifacts. They must never contain real source material.

Required Launch Token claims:

- `iss`
- `aud`
- `sub`
- `jti`
- `iat`
- `exp`
- `lessonId`
- `siteKey` when tenant or site context applies
- `courseId` when required by authorization context

Allowed Launch Token claim data:

- API-safe user or student reference.
- Site key.
- Tutor LMS lesson identifier.
- Tutor LMS course identifier when needed.
- Token purpose.
- Issuer.
- Audience.
- Issued-at timestamp.
- Expiration timestamp.
- Unique token identifier.

Forbidden JWT claim data:

- Real video URLs.
- MP4 paths.
- Upload paths.
- Tutor LMS storage paths.
- Attachment URLs.
- CDN URLs.
- Provider source references.
- Provider credentials.
- Payment data.
- Raw device secrets.
- Passwords.
- Email addresses unless explicitly approved by future documentation.
- Phone numbers.
- Unnecessary personal data.

Session-scoped JWTs must:

- Be issued only after successful playback initialization.
- Identify the Playback Session.
- Be scoped to one session.
- Be accepted only by session runtime endpoints.
- Be rejected by `/api/v1/playback/initialize`.
- Expire according to playback policy.
- Be revoked when the session is terminal or security policy requires it.

JWT signing keys must support rotation. Key identifiers should allow multiple validation keys during planned rotations.

---

## 9. Replay Protection

Replay protection prevents a captured Launch Token from creating more than one Playback Session.

The required replay architecture is:

- Every Launch Token has a unique `jti`.
- The raw `jti` is hashed before storage.
- `PlaybackTokens.TokenJtiHash` is unique.
- Newly issued tokens start with `TokenStatus` of `Issued`.
- Successful initialization atomically changes token state from `Issued` to `Consumed`.
- `PlaybackSessions.PlaybackTokenId` is unique.
- A consumed token cannot initialize another session.
- SQL Server is the source of truth for replay state.
- Shared cache may accelerate denial checks but must not replace database correctness.

Replay detection must create:

- A `FailedRequests` record.
- An `AuditLogs` record.
- A `SecurityEvents` record with replay semantics such as `ReplayDetected`.

Replay responses must be safe and must not reveal whether a guessed token, user, lesson, or device exists beyond the documented error envelope.

---

## 10. Device Validation

Device validation applies during playback initialization and session runtime.

The Desktop Player submits device information in:

```text
POST /api/v1/playback/initialize
```

Device data includes:

- External device identifier.
- Device fingerprint hash.
- Platform.
- Player version.

Device security rules:

- Store external device identifiers as hashes.
- Store fingerprints as hashes.
- Track first seen and last seen timestamps.
- Track trust state.
- Track player version.
- Reject blocked or revoked devices.
- Apply `RequiresDeviceTrust` from lesson mapping policy where configured.
- Record suspicious device changes.
- Enforce player version compatibility before playback.
- Validate device and session context on runtime calls.

Supported trust states should include:

- Unknown.
- Trusted.
- Limited.
- Blocked.
- Revoked.

Device validation supplements token and user authorization. It must not replace Launch Token validation, replay protection, entitlement context, or session-scoped authorization.

---

## 11. Heartbeat

Heartbeat validates that a Playback Session is still active and that the player remains within allowed runtime policy.

Heartbeat endpoint:

```text
POST /api/v1/playback/sessions/{playbackSessionId}/heartbeat
```

Heartbeat authentication:

```text
Authorization: Bearer <session-scoped-jwt>
```

Heartbeat validation requires:

- A valid session-scoped JWT.
- JWT session claim matching the route `playbackSessionId`.
- Active, unexpired, non-revoked session state.
- Allowed device trust state.
- Supported player version where policy requires it.
- Valid `positionSeconds`.
- Approved `playerState`.
- `reportedAt` within accepted timestamp bounds.
- Heartbeat frequency matching server policy.

Heartbeat events should update `PlaybackSessions.LastHeartbeatAt` and may create `PlaybackHeartbeats` records or summarized heartbeat history according to retention policy.

Heartbeat failures must be recorded when security-relevant, especially for expired sessions, revoked sessions, blocked devices, invalid session tokens, excessive heartbeat frequency, or mismatched session identity.

---

## 12. API Keys

API keys authenticate plugin and trusted system clients.

Plugin token issuance requires:

```text
X-SecureEdu-Key-Id: <public-key-id>
X-SecureEdu-Key: <api-key-secret>
```

API key rules:

- Raw API keys are shown only once at creation.
- Raw API keys are never stored.
- `ApiKeys.PublicKeyId` identifies the key record.
- `ApiKeys.KeyHash` stores a strong hash of the secret.
- API key comparison must use constant-time comparison where applicable.
- Keys must have explicit scopes.
- Keys must be associated with a site or approved client type.
- Keys may be Active, Suspended, Revoked, or Expired.
- Key usage must update safe last-used metadata.
- Key failures must create failed request records.
- Key creation, suspension, revocation, expiration, and suspicious use must be audited.

Required plugin scope for Launch Token issuance:

```text
playback:issue
```

API key authentication must not leak whether a public key ID exists, whether the secret was wrong, or whether the site is registered through distinct client-facing messages.

---

## 13. Rate Limiting

Rate limiting protects security-sensitive paths and reduces brute force, replay, and abuse.

Required rate-limit dimensions:

- API key.
- Site key.
- User.
- Lesson.
- Device.
- Playback token or token hash context.
- Client IP hash.
- Admin principal.
- Endpoint.

High-risk endpoints include:

- `POST /api/v1/auth/playback-token`
- `POST /api/v1/playback/initialize`
- `POST /api/v1/auth/refresh`
- `POST /api/v1/auth/revoke`
- `POST /api/v1/playback/sessions/{playbackSessionId}/heartbeat`
- `GET /api/v1/playback/sessions/{playbackSessionId}/manifest`
- `POST /api/v1/playback/sessions/{playbackSessionId}/license`
- Admin configuration, device, lesson mapping, and log endpoints.

Rate limiting must become stricter for:

- Invalid API keys.
- Invalid JWTs.
- Replayed Launch Tokens.
- Denied entitlement.
- Blocked devices.
- Unsupported versions.
- Excessive heartbeat frequency.
- Repeated admin authorization failures.

Rate-limit decisions should create `FailedRequests` records and may create `SecurityEvents` when thresholds indicate abuse.

Rate-limit responses must use the documented safe error envelope and must not reveal sensitive policy thresholds when doing so would aid attackers.

---

## 14. Request Signing

API key authentication proves possession of a shared secret. Request signing provides optional defense against tampering, stale requests, and credential replay for high-risk server-to-server calls.

Request signing is recommended for plugin and trusted system clients where deployment constraints allow it. It must be additive and must not break the documented v1 plugin token issuance payload.

Request signing may cover:

- HTTP method.
- Route path.
- Canonical query string.
- Body hash.
- UTC request timestamp.
- Nonce or request identifier.
- Public key ID.
- Client type.
- Client version.

Request signing rules:

- Signatures must not include raw secrets in the request.
- Timestamps must be bounded.
- Nonces must be single-use inside an accepted time window.
- Signature verification must occur before use-case execution.
- Failed signatures must be generic in client-facing responses.
- Signature failures must be written to `FailedRequests`.
- Repeated signature failures may create `SecurityEvents`.

Request signing must not replace HTTPS, API key validation, JWT validation, replay protection, or authorization.

---

## 15. HTTPS Rules

HTTPS is mandatory for production.

Rules:

- The plugin must call only HTTPS API endpoints in production.
- The Desktop Player must call only HTTPS API endpoints in production.
- Admin clients must call only HTTPS API endpoints in production.
- TLS certificate validation must not be disabled.
- HTTP-to-HTTPS redirects are not a substitute for correct secure configuration.
- HSTS should be enabled where appropriate.
- Secure cookies should be used where cookies are part of admin authentication.
- Local development exceptions must be explicit and impossible to enable accidentally in production.
- Production startup must reject disabled TLS validation, insecure API base URLs, permissive CORS, weak JWT settings, or missing issuer/audience.

No production request may downgrade to plaintext HTTP.

---

## 16. OWASP

The API must be designed, reviewed, and tested against OWASP Web Application and API risks.

Broken access control:

- Enforce endpoint scopes.
- Validate tenant and site boundaries.
- Validate session ownership.
- Validate device and session context.
- Resolve sources only after authorization.
- Prevent admin tooling from bypassing playback authorization.

Cryptographic failures:

- Use strong JWT signing keys.
- Store secrets outside source control.
- Store API keys and refresh tokens only as hashes.
- Encrypt protected source references.
- Rotate keys through documented procedures.
- Enforce HTTPS.

Injection:

- Validate request models at the boundary.
- Use parameterized access through EF Core or approved persistence patterns.
- Bound filters, pagination, sort fields, and search input.
- Reject malformed JSON, unexpected media source fields, unsafe identifiers, and oversized payloads.

Insecure design:

- Preserve the separation between WordPress lesson context and API video source resolution.
- Make replay protection mandatory.
- Treat logs, metrics, support tools, and admin search as exposure surfaces.

Security misconfiguration:

- Disable detailed errors in production.
- Validate configuration at startup.
- Reject insecure production defaults.
- Keep Swagger examples free of secrets and real identifiers.

Vulnerable and outdated components:

- Track plugin versions in `PluginVersions`.
- Track player versions in `PlayerVersions`.
- Block vulnerable versions according to policy.
- Monitor dependency vulnerabilities.

Identification and authentication failures:

- Validate API keys.
- Validate JWT issuer, audience, signature, expiration, not-before, token purpose, and `jti`.
- Use generic authentication failure messages.
- Avoid user, token, device, or key enumeration.

Software and data integrity failures:

- Protect deployment pipelines.
- Sign release artifacts where practical.
- Protect plugin and player update channels.
- Audit configuration and key changes.

Logging and monitoring failures:

- Record token issuance, denial, consumption, replay, session start, heartbeat anomalies, source resolution, blocked devices, unsupported versions, and admin changes.
- Alert on suspicious patterns.

Server-side request forgery:

- Restrict outbound requests.
- Validate configured provider endpoints.
- Prevent user-controlled URLs from driving backend HTTP requests.
- Block loopback, private, link-local, metadata, and internal network targets unless explicitly required by trusted deployment.

---

## 17. Logging

Logging must support operations, diagnostics, and security review without leaking secrets.

Use Serilog for application logging and durable database-backed records where required by the data model.

Always prefer:

- Correlation IDs.
- Stable event codes.
- Route templates instead of full URLs where tokens may appear.
- Token record IDs instead of token values.
- API key IDs instead of secrets.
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

Security-relevant logs must be structured enough to support detection and incident response.

---

## 18. Audit

Audit records provide durable traceability for security-sensitive and business-critical events.

Events that must be audited:

- Playback token issued.
- Playback token denied.
- Playback token consumed.
- Playback token expired.
- Playback token revoked.
- Playback token replay attempted.
- Playback session started.
- Playback session heartbeat accepted or rejected when security-relevant.
- Playback session ended.
- Playback session expired, revoked, or failed.
- Video source resolved.
- Access denied.
- API key created, used, suspended, revoked, expired, or abused.
- Configuration changed.
- Device trusted, limited, blocked, or revoked.
- Unsupported plugin version detected.
- Unsupported player version detected.
- Rate-limit threshold exceeded.
- Admin action performed.

Audit records must include safe context:

- Event type.
- Severity.
- Related user ID when known.
- Related device ID when known.
- Related Playback Session ID when known.
- Related Playback Token ID when known.
- Related API key ID when known.
- Correlation ID.
- Occurred timestamp in UTC.
- Sanitized metadata.

Audit records must not contain secrets, bearer tokens, full launch URLs, raw request bodies containing credentials, or protected video source details.

---

## 19. Secrets Management

Secrets include:

- JWT signing keys.
- JWT validation keys.
- API key secrets.
- Refresh tokens.
- Encryption keys.
- Provider credentials.
- Database credentials.
- Cache credentials.
- Deployment credentials.
- Bootstrap registration credentials.

Secrets management rules:

- Never commit secrets to source control.
- Never place production secrets in documentation.
- Never expose secrets to browser JavaScript.
- Never log secrets.
- Store production secrets in an approved secret manager or secure provider.
- Use least-privilege access.
- Separate development, staging, and production secrets.
- Rotate secrets on a schedule and immediately after suspected compromise.
- Audit secret creation, rotation, and revocation.
- Ensure backups preserve encrypted values without exposing decryption material.

API keys and refresh tokens must be stored as strong hashes. Protected source references and sensitive configuration values must be encrypted or represented as secret references.

---

## 20. Configuration Security

Configuration must be secure by default and validated before the API starts.

Configuration sections include:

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

Configuration security rules:

- Required production configuration must fail fast when missing.
- Insecure production settings must be rejected.
- Sensitive values must come from secure providers, encrypted database fields, or secret references.
- `/api/v1/configuration/runtime` must return only safe runtime settings.
- Sensitive settings must never be returned to plugin, player, browser, or admin clients.
- Configuration changes must be audited.
- Configuration values must not enable real video URL exposure through WordPress.
- Production must not run with debug secrets, test keys, disabled TLS validation, disabled token validation, permissive CORS, or unbounded rate limits.

Runtime configuration may be cached, but cache invalidation must occur after configuration, key, version, device, site, or mapping changes.

---

## 21. Protected Source Resolution

Protected source resolution is the final security-sensitive step before playback delivery.

The API may resolve source data only after:

- The request is authenticated.
- The caller is authorized.
- The Launch Token is valid when initializing playback.
- Replay protection has consumed the Launch Token.
- The lesson mapping is active.
- Device validation has passed where required.
- Player version policy allows playback.
- Playback policy allows the requested session.

Protected source rules:

- `VideoSources.SourceReferenceEncrypted` stores protected provider references.
- Real video URLs must not be returned to WordPress, browsers, logs, audit records, failed request records, or unauthorized clients.
- Playback descriptors must be player-safe.
- Manifest segment references must point back to API session endpoints when exposed.
- Provider-specific tickets must be short-lived, scoped, and not equivalent to reusable source URLs.
- Provider errors must be translated into safe API errors.

---

## 22. Error Response Security

All API errors must use the documented envelope:

```json
{
  "error": {
    "code": "SECUREEDU_ERROR_CODE",
    "message": "Safe user-facing message.",
    "correlationId": "01JABCDEF123456789"
  }
}
```

Error responses must not expose:

- Stack traces.
- Internal exception messages.
- SQL details.
- Filesystem paths.
- Provider internals.
- Token values.
- API key secrets.
- Authorization headers.
- Real video source details.
- Whether a guessed key, token, user, device, or lesson exists when doing so would aid enumeration.

Security failures must be deterministic, safe, and compatible with documented status codes.

---

## 23. Threat Model

Primary assets:

- Protected video sources.
- Lesson mappings.
- Launch Tokens.
- Session-scoped JWTs.
- API keys.
- Refresh tokens.
- JWT signing keys.
- Encryption keys.
- Device trust state.
- Playback Sessions.
- Audit and security event history.
- Configuration and secret references.

Primary attackers:

- Unauthenticated internet users.
- Students attempting to bypass payment, enrollment, or lesson access.
- Users sharing captured Launch Tokens or protocol URLs.
- Users sharing devices or attempting device impersonation.
- Bots performing brute force, replay, scraping, or credential stuffing.
- Network attackers attempting interception or tampering.
- Compromised WordPress plugins or sites.
- Malicious or careless administrators.
- Insiders with excessive database, hosting, logging, or configuration access.

Primary threats and controls:

| Threat | Primary Controls |
| --- | --- |
| Token replay | Short TTL, unique `jti`, hashed `TokenJtiHash`, atomic consumption, unique Playback Session per token, security events |
| Token tampering | Strong JWT signatures, issuer and audience validation, algorithm policy, token purpose validation |
| Entitlement bypass | Plugin-side Tutor/Woo validation, API key authentication, entitlement result validation, active lesson mapping validation |
| Video URL exposure | API-only source resolution, encrypted source references, player-safe descriptors, log redaction |
| API key compromise | Key hashing, scopes, revocation, rotation, rate limits, audit, security events |
| Device abuse | Device hashing, trust states, player version checks, blocking, revocation, anomaly detection |
| Brute force | Rate limits, failed request logging, generic error messages, security escalation |
| Misconfiguration | Startup validation, secure defaults, production rejection of unsafe settings, audited changes |
| Insider exposure | Least privilege, secret manager, encrypted source references, no raw token storage, audit trails |
| SSRF | Approved outbound targets, provider allowlists, private network blocking, redirect validation |
| Logging leakage | Redaction, safe metadata, no raw tokens, no full launch URLs, no real source URLs |

---

## 24. Incident Response

Security incidents must be handled with fast containment, evidence preservation, and safe recovery.

Potential incidents:

- JWT signing key compromise.
- API key compromise.
- Refresh token replay.
- Launch Token replay spike.
- Unauthorized video source exposure.
- Database access anomaly.
- Compromised WordPress site or plugin settings.
- Abusive device.
- Vulnerable Desktop Player version.
- Vulnerable SecureEdu Connector version.
- Provider credential compromise.
- Configuration change that weakens security.

Response phases:

1. Detect through `SecurityEvents`, alerts, logs, support reports, or monitoring.
2. Triage severity, affected sites, affected users, affected keys, and affected assets.
3. Preserve evidence through audit logs, failed request records, security events, correlation IDs, and immutable log exports.
4. Contain by revoking API keys, rotating signing keys, blocking devices, suspending sites, disabling mappings, reducing token TTL, or tightening rate limits.
5. Eradicate the root cause.
6. Recover service with validated secure configuration.
7. Rotate affected secrets.
8. Review audit history for related abuse.
9. Notify stakeholders according to legal, commercial, and operational obligations.
10. Add regression tests, monitoring rules, and documentation updates.

Emergency controls:

- Revoke API keys.
- Rotate JWT signing keys.
- Disable token issuance for a site key.
- Block Desktop Player versions.
- Block devices.
- Disable lesson mappings.
- Revoke sessions.
- Reduce Launch Token TTL.
- Increase rate-limit strictness.
- Disable provider integration credentials.

---

## 25. Security Monitoring

Security monitoring must detect abuse patterns and operational risk.

Monitor for:

- Replay attempts.
- Invalid JWT spikes.
- Invalid API key spikes.
- API key use from unusual IP hashes or user agents.
- Blocked device attempts.
- Unsupported plugin or player versions.
- Excessive token issuance for a user, site, lesson, or API key.
- Excessive playback initialization failures.
- Heartbeat anomalies.
- Manifest or license access anomalies.
- Admin authorization failures.
- Configuration changes.
- Source resolution failures.
- Provider errors.

High severity events should create `SecurityEvents` and alert security operators according to deployment policy.

---

## 26. Data Retention

Retention must balance security investigation, privacy, storage cost, and operational performance.

Retention applies to:

- `ApplicationLogs`
- `AuditLogs`
- `FailedRequests`
- `SecurityEvents`
- `PlaybackTokens`
- `PlaybackSessions`
- `PlaybackHeartbeats`
- `RefreshTokens`

Retention rules:

- Audit and security retention must satisfy commercial and compliance requirements.
- Expired Launch Token records may be archived after the operational investigation window.
- Heartbeats may be summarized or pruned after session diagnostics windows expire.
- Failed requests should remain long enough to detect abuse patterns.
- Security events should remain queryable until resolved and then retained according to policy.
- Non-production restores must scrub or re-encrypt sensitive fields.

---

## 27. Future Improvements

Future improvements must preserve the existing plugin contract and must not move real video URL knowledge into WordPress.

Recommended improvements:

- Managed HSM or hardware-backed key storage.
- Automated JWT signing key rotation.
- Automated API key rotation workflows.
- Signed Desktop Player builds and update verification.
- Device attestation where practical.
- Tenant-level security policies.
- Centralized SIEM integration.
- Security dashboards for replay attempts, token failures, device blocks, and source resolution.
- Advanced anomaly detection over `FailedRequests` and `SecurityEvents`.
- Formal penetration testing.
- Static application security testing.
- Dependency vulnerability scanning.
- Provider credential rotation automation.
- Privacy-aware audit retention controls.
- Emergency security kill switches per site, mapping, version, or provider.

Future features must remain additive. They must not rename v1 endpoints, change documented payloads, replace the Launch Token workflow, or change the `secureedu://play?token=JWT` launch contract.

---

## 28. Final Security Rule

If a security design conflicts with the existing SecureEdu Connector workflow, REST API specification, database specification, endpoint specification, or architecture documents, the design must be rejected.

The SecureEdu API security architecture succeeds only when the existing production SecureEdu Connector plugin can use it without modification while real video source data remains protected inside API-controlled infrastructure.
