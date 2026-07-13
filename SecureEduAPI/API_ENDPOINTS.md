# SecureEdu API Endpoints

Version: 1.0.0

Status: Backend API Endpoint Specification

Source of truth: `PROJECT_RULES.md`, `SYSTEM_ARCHITECTURE.md`, `DATABASE.md`, `REST_API.md`, `PLUGIN_SPEC.md`, `IMPLEMENTATION_PLAN.md`, `CODE_GENERATION_RULES.md`, and `SECURITY.md`.

---

## 1. Endpoint Contract Rules

The SecureEdu API must remain fully compatible with the existing SecureEdu Connector WordPress plugin.

The plugin workflow is final:

```text
Student opens lesson
Plugin detects Lesson ID, Course ID, and User ID
Plugin validates WordPress, Tutor LMS, and WooCommerce access
Plugin requests Launch Token from SecureEdu API
API validates request
API generates Launch Token
Plugin launches secureedu://play?token=LaunchToken
Desktop Player calls API
API validates Launch Token
API resolves Lesson ID
API creates Playback Session
API returns Playback Descriptor
```

The API must not redesign the communication contract, rename endpoints, change request payloads, replace Launch Tokens with sessions, or introduce a different authentication model.

The API never reads the WordPress database, Tutor LMS tables, WooCommerce tables, or video files directly. The plugin sends lesson identity and entitlement context only. The API owns Launch Token generation, Launch Token validation, lesson validation, course validation, playback session creation, device validation, heartbeat, logging, security, and administration.

---

## 2. Global API Rules

Base URL:

```text
https://api.secureedu.example/api/v1
```

Rules:

- HTTPS is mandatory in production.
- Every endpoint is versioned under `/api/v1`.
- Request and response bodies use JSON unless explicitly stated.
- All timestamps use UTC ISO 8601.
- All requests should include `X-Correlation-Id`.
- Responses must not expose stack traces, filesystem paths, provider internals, real video URLs, raw JWTs except the token issuance response, refresh token hashes, API key secrets, or Authorization headers.

Common headers:

| Header | Required | Purpose |
| --- | --- | --- |
| `Accept: application/json` | Yes | Response format. |
| `Content-Type: application/json` | Required for request bodies | Request format. |
| `X-Correlation-Id` | Recommended | End-to-end tracing. |
| `X-SecureEdu-Client` | Recommended | Client identifier such as `wordpress-plugin` or `desktop-player`. |
| `X-SecureEdu-Client-Version` | Recommended | Plugin or player version. |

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

Common non-exposure contract:

- No real video URLs.
- No MP4 paths.
- No upload paths.
- No Tutor LMS storage paths.
- No attachment URLs.
- No CDN URLs.
- No provider source references.
- No raw JWT values except the initial Launch Token issuance response.
- No refresh token hashes.
- No API key hashes.
- No Authorization headers.

The only allowed Desktop Player launch format remains:

```text
secureedu://play?token=JWT
```

---

## 3. Authentication Schemes

### API Key Authentication

Used by the SecureEdu Connector plugin and trusted system clients.

Headers:

| Header | Required |
| --- | --- |
| `X-SecureEdu-Key-Id` | Yes |
| `X-SecureEdu-Key` | Yes |

Rules:

- API keys are scoped.
- Raw API keys are never stored.
- API keys may be active, suspended, revoked, or expired.
- API key failures are recorded as failed requests.

### Bearer JWT Authentication

Used by the Desktop Player and runtime API clients.

Header:

```text
Authorization: Bearer <JWT>
```

Rules:

- Launch Tokens are short-lived playback JWTs.
- Launch Tokens are single-use for playback initialization.
- Session-scoped JWTs are used only after playback initialization.
- Refresh tokens are optional and must never replace the Launch Token workflow.

### Admin Authentication

Used by administration, configuration, and log endpoints.

Rules:

- Admin endpoints require a privileged bearer token or privileged API key.
- Admin callers must have explicit scopes.
- Admin access must be audited.

---

## 4. Endpoint Index

| Area | Endpoint |
| --- | --- |
| Launch | `POST /api/v1/auth/playback-token` |
| Authentication | `POST /api/v1/auth/refresh` |
| Authentication | `POST /api/v1/auth/revoke` |
| Playback | `POST /api/v1/playback/initialize` |
| Heartbeat | `POST /api/v1/playback/sessions/{playbackSessionId}/heartbeat` |
| Playback | `POST /api/v1/playback/sessions/{playbackSessionId}/end` |
| Playback | `GET /api/v1/playback/sessions/{playbackSessionId}` |
| Playback | `GET /api/v1/playback/sessions/{playbackSessionId}/manifest` |
| Playback | `POST /api/v1/playback/sessions/{playbackSessionId}/license` |
| Administration | `GET /api/v1/lessons/{siteKey}/{tutorLessonId}/mapping` |
| Administration | `POST /api/v1/lessons/mappings` |
| Administration | `PUT /api/v1/lessons/mappings/{lessonMappingId}` |
| Administration | `POST /api/v1/lessons/mappings/{lessonMappingId}/disable` |
| Health | `GET /api/v1/health/live` |
| Health | `GET /api/v1/health/ready` |
| Devices | `GET /api/v1/admin/devices` |
| Devices | `POST /api/v1/admin/devices/{deviceId}/trust` |
| Administration | `PUT /api/v1/admin/player-versions/{versionNumber}` |
| Plugin | `POST /api/v1/plugin/sites/register` |
| Plugin | `POST /api/v1/plugin/compatibility` |
| Configuration | `GET /api/v1/configuration/runtime` |
| Configuration | `PUT /api/v1/configuration/{scope}/{configKey}` |
| Logs | `GET /api/v1/logs/audit` |
| Logs | `GET /api/v1/logs/failed-requests` |
| Logs | `GET /api/v1/logs/security-events` |

---

## 5. Launch Endpoint

### Issue Playback Token

Purpose:

Allows the SecureEdu Connector plugin to request a short-lived Launch Token after WordPress, Tutor LMS, and WooCommerce access checks have passed. The request contains lesson identity and entitlement context only.

| Item | Value |
| --- | --- |
| Method | `POST` |
| URL | `/api/v1/auth/playback-token` |
| Authentication | API key with `playback:issue` permission |

Headers:

| Header | Required |
| --- | --- |
| `Content-Type: application/json` | Yes |
| `Accept: application/json` | Yes |
| `X-SecureEdu-Key-Id` | Yes |
| `X-SecureEdu-Key` | Yes |
| `X-Correlation-Id` | Recommended |
| `X-SecureEdu-Client: wordpress-plugin` | Recommended |
| `X-SecureEdu-Client-Version` | Recommended |

Request:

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

Response:

```json
{
  "playbackToken": "<short-lived-jwt>",
  "expiresAt": "2026-07-05T12:05:00Z",
  "launchUrl": "secureedu://play?token=<short-lived-jwt>",
  "correlationId": "01JABCDEF123456789"
}
```

Status Codes:

`200`, `400`, `401`, `403`, `404`, `422`, `429`, `500`

Validation:

- `siteKey`, `wordpressUserId`, and `tutorLessonId` are required.
- `tutorCourseId` is required when the course context is needed for authorization.
- `entitlement.isAllowed` must be true.
- `entitlement.checkedAt` must be a valid UTC timestamp.
- Plugin version must be supported when provided.
- Request must not include video URL, attachment URL, storage path, CDN URL, or provider reference.

Error Responses:

| Code | Meaning |
| --- | --- |
| `PLUGIN_API_KEY_INVALID` | API key is missing, invalid, expired, or revoked. |
| `PLUGIN_VERSION_UNSUPPORTED` | Plugin version is blocked or unsupported. |
| `LESSON_MAPPING_NOT_FOUND` | No active API lesson mapping exists. |
| `ENTITLEMENT_DENIED` | Entitlement is missing or denied. |
| `TOKEN_ISSUANCE_RATE_LIMITED` | Too many token requests. |

Example:

```http
POST /api/v1/auth/playback-token
Content-Type: application/json
Accept: application/json
X-SecureEdu-Key-Id: key_public_123
X-SecureEdu-Key: <api-key-secret>
X-SecureEdu-Client: wordpress-plugin
X-SecureEdu-Client-Version: 1.0.0
X-Correlation-Id: 01JABCDEF123456789
```

Swagger Example:

```json
{
  "summary": "Issue a playback Launch Token",
  "value": {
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
}
```

---

## 6. Authentication Endpoints

### Refresh Access Token

Purpose:

Refreshes an authenticated runtime access token when refresh-token workflows are enabled. This endpoint is optional and must not issue or renew Launch Tokens.

| Item | Value |
| --- | --- |
| Method | `POST` |
| URL | `/api/v1/auth/refresh` |
| Authentication | Refresh token in request body |

Headers:

| Header | Required |
| --- | --- |
| `Content-Type: application/json` | Yes |
| `Accept: application/json` | Yes |
| `X-Correlation-Id` | Recommended |

Request:

```json
{
  "refreshToken": "<refresh-token>",
  "deviceId": "device_abc123"
}
```

Response:

```json
{
  "accessToken": "<access-jwt>",
  "refreshToken": "<rotated-refresh-token>",
  "expiresAt": "2026-07-05T13:00:00Z"
}
```

Status Codes:

`200`, `400`, `401`, `403`, `409`, `410`, `429`, `500`

Validation:

- `refreshToken` is required.
- `deviceId` is required when device-bound refresh tokens are enabled.
- Refresh token must be active, unexpired, and unused since last rotation.
- Returned access token must not be accepted as a playback initialization token unless explicitly issued for that purpose.

Error Responses:

| Code | Meaning |
| --- | --- |
| `REFRESH_TOKEN_INVALID` | Token is unknown or malformed. |
| `REFRESH_TOKEN_REUSED` | Rotated token reuse detected. |
| `DEVICE_BLOCKED` | Device is blocked or revoked. |

Example:

```http
POST /api/v1/auth/refresh
Content-Type: application/json
Accept: application/json
X-Correlation-Id: 01JABCDEF123456789
```

Swagger Example:

```json
{
  "summary": "Rotate refresh token",
  "value": {
    "refreshToken": "<refresh-token>",
    "deviceId": "device_abc123"
  }
}
```

### Revoke Token

Purpose:

Revokes a refresh token, access token, or playback token record by safe identifier.

| Item | Value |
| --- | --- |
| Method | `POST` |
| URL | `/api/v1/auth/revoke` |
| Authentication | Bearer JWT with `token:revoke` scope or privileged admin authentication |

Headers:

| Header | Required |
| --- | --- |
| `Content-Type: application/json` | Yes |
| `Accept: application/json` | Yes |
| `Authorization: Bearer <admin-or-runtime-token>` | Yes |
| `X-Correlation-Id` | Recommended |

Request:

```json
{
  "tokenType": "refresh",
  "tokenId": "ref_123456",
  "reason": "user_logout"
}
```

Response:

```json
{
  "revoked": true,
  "revokedAt": "2026-07-05T12:10:00Z"
}
```

Status Codes:

`200`, `400`, `401`, `403`, `404`, `409`, `429`, `500`

Validation:

- `tokenType` must be an approved value.
- `tokenId` is required.
- `reason` must be safe text and must not contain secrets.
- Raw revoked token values must not be submitted unless the final workflow explicitly supports hash-only validation.

Error Responses:

| Code | Meaning |
| --- | --- |
| `TOKEN_NOT_FOUND` | Token record does not exist or is not visible. |
| `TOKEN_ALREADY_REVOKED` | Token is already revoked. |
| `TOKEN_REVOKE_FORBIDDEN` | Caller lacks permission. |

Example:

```http
POST /api/v1/auth/revoke
Content-Type: application/json
Accept: application/json
Authorization: Bearer <admin-or-runtime-token>
X-Correlation-Id: 01JABCDEF123456789
```

Swagger Example:

```json
{
  "summary": "Revoke a token record",
  "value": {
    "tokenType": "refresh",
    "tokenId": "ref_123456",
    "reason": "user_logout"
  }
}
```

---

## 7. Playback Endpoints

### Initialize Playback

Purpose:

Allows the Desktop Player to exchange a short-lived Launch Token for an authorized Playback Session. The API validates the token, enforces replay protection, validates device state, resolves lesson mapping, creates the Playback Session, and returns player-safe playback metadata.

| Item | Value |
| --- | --- |
| Method | `POST` |
| URL | `/api/v1/playback/initialize` |
| Authentication | Bearer playback JWT from `secureedu://play?token=JWT` |

Headers:

| Header | Required |
| --- | --- |
| `Content-Type: application/json` | Yes |
| `Accept: application/json` | Yes |
| `Authorization: Bearer <playback-jwt>` | Yes |
| `X-SecureEdu-Client: desktop-player` | Recommended |
| `X-SecureEdu-Client-Version` | Recommended |
| `X-Correlation-Id` | Recommended |

Request:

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

Response:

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

Status Codes:

`200`, `400`, `401`, `403`, `404`, `409`, `410`, `429`, `500`

Validation:

- Authorization header is required.
- Bearer JWT must be a Launch Token.
- JWT must include required claims: `iss`, `aud`, `sub`, `jti`, `iat`, `exp`, `lessonId`, and `siteKey` when tenant context applies.
- Token `jti` must be unused and consumed atomically on success.
- Device information is required when device validation is enabled.
- Player version must be supported.
- API must not resolve protected source details until authentication, authorization, token validation, replay protection, and device validation pass.

Error Responses:

| Code | Meaning |
| --- | --- |
| `PLAYBACK_TOKEN_INVALID` | JWT is malformed, unsigned, tampered, or invalid. |
| `PLAYBACK_TOKEN_EXPIRED` | JWT has expired. |
| `PLAYBACK_TOKEN_REPLAYED` | JWT has already been consumed. |
| `DEVICE_BLOCKED` | Device is blocked or revoked. |
| `PLAYER_VERSION_UNSUPPORTED` | Player version cannot play. |
| `LESSON_MAPPING_NOT_FOUND` | Lesson has no active mapping. |
| `PLAYBACK_FORBIDDEN` | Authorization failed. |

Example:

```http
POST /api/v1/playback/initialize
Content-Type: application/json
Accept: application/json
Authorization: Bearer <playback-jwt>
X-SecureEdu-Client: desktop-player
X-SecureEdu-Client-Version: 1.0.0
X-Correlation-Id: 01JABCDEF123456789
```

Swagger Example:

```json
{
  "summary": "Initialize playback",
  "value": {
    "device": {
      "externalDeviceId": "device_abc123",
      "fingerprintHash": "sha256-placeholder",
      "platform": "Windows",
      "playerVersion": "1.0.0"
    }
  }
}
```

### Get Playback Session

Purpose:

Returns safe Playback Session status for the Desktop Player or an authorized admin.

| Item | Value |
| --- | --- |
| Method | `GET` |
| URL | `/api/v1/playback/sessions/{playbackSessionId}` |
| Authentication | Session-scoped bearer JWT or admin JWT |

Headers:

| Header | Required |
| --- | --- |
| `Accept: application/json` | Yes |
| `Authorization: Bearer <session-scoped-or-admin-jwt>` | Yes |
| `X-Correlation-Id` | Recommended |

Request:

No body.

Response:

```json
{
  "playbackSessionId": "ps_123456",
  "lessonId": "98765",
  "sessionStatus": "Active",
  "startedAt": "2026-07-05T12:10:00Z",
  "lastHeartbeatAt": "2026-07-05T12:15:00Z"
}
```

Status Codes:

`200`, `400`, `401`, `403`, `404`, `429`, `500`

Validation:

- `playbackSessionId` must be valid format.
- Session-scoped callers may only view their own session.
- Admin callers require session read scope.
- Response must not include protected source details.

Error Responses:

| Code | Meaning |
| --- | --- |
| `SESSION_NOT_FOUND` | Session does not exist or is not visible. |
| `SESSION_ACCESS_FORBIDDEN` | Caller cannot view this session. |

Example:

```http
GET /api/v1/playback/sessions/ps_123456
Accept: application/json
Authorization: Bearer <session-scoped-or-admin-jwt>
X-Correlation-Id: 01JABCDEF123456789
```

Swagger Example:

```json
{
  "summary": "Get playback session",
  "parameters": {
    "playbackSessionId": "ps_123456"
  }
}
```

### Get Playback Manifest

Purpose:

Returns a player-safe manifest or manifest envelope for an authorized Playback Session. The API resolves protected source details internally and must not expose provider source references.

| Item | Value |
| --- | --- |
| Method | `GET` |
| URL | `/api/v1/playback/sessions/{playbackSessionId}/manifest` |
| Authentication | Session-scoped bearer JWT |

Headers:

| Header | Required |
| --- | --- |
| `Accept` | Yes |
| `Authorization: Bearer <session-scoped-jwt>` | Yes |
| `X-Correlation-Id` | Recommended |

Request:

No body.

Response:

The response may be JSON metadata, HLS, DASH, or another approved player-safe format. If a manifest contains media segment references, those references must point back to SecureEdu API session endpoints and must not expose real video URLs, CDN URLs, storage paths, provider references, or filesystem paths.

Example JSON response:

```json
{
  "playbackSessionId": "ps_123456",
  "contentType": "HLS",
  "manifestType": "application/vnd.apple.mpegurl",
  "manifestEndpoint": "/api/v1/playback/sessions/ps_123456/manifest",
  "segmentPolicy": "api_authorized"
}
```

Status Codes:

`200`, `400`, `401`, `403`, `404`, `410`, `429`, `500`

Validation:

- `playbackSessionId` is required.
- Session must be active and unexpired.
- Session-scoped JWT must match the session.
- Device and playback policy must allow delivery.
- Returned manifest must be player-safe.

Error Responses:

| Code | Meaning |
| --- | --- |
| `SESSION_NOT_FOUND` | Session does not exist or is not visible. |
| `SESSION_EXPIRED` | Session is expired. |
| `PLAYBACK_DELIVERY_FORBIDDEN` | Caller cannot access playback delivery. |

Example:

```http
GET /api/v1/playback/sessions/ps_123456/manifest
Accept: application/json
Authorization: Bearer <session-scoped-jwt>
X-Correlation-Id: 01JABCDEF123456789
```

Swagger Example:

```json
{
  "summary": "Get playback manifest",
  "parameters": {
    "playbackSessionId": "ps_123456"
  }
}
```

### Playback License

Purpose:

Handles player-safe license or key negotiation for protected playback when required by the selected provider.

| Item | Value |
| --- | --- |
| Method | `POST` |
| URL | `/api/v1/playback/sessions/{playbackSessionId}/license` |
| Authentication | Session-scoped bearer JWT |

Headers:

| Header | Required |
| --- | --- |
| `Content-Type: application/json` | Yes |
| `Accept: application/json` | Yes |
| `Authorization: Bearer <session-scoped-jwt>` | Yes |
| `X-Correlation-Id` | Recommended |

Request:

Provider-neutral player challenge data.

```json
{
  "challengeType": "drm_or_key_provider",
  "challenge": "<provider-neutral-challenge>",
  "reportedAt": "2026-07-05T12:15:00Z"
}
```

Response:

Provider-neutral license response or license envelope safe for the Desktop Player.

```json
{
  "playbackSessionId": "ps_123456",
  "licenseType": "provider-neutral",
  "license": "<provider-neutral-license-response>",
  "expiresAt": "2026-07-05T13:00:00Z"
}
```

Status Codes:

`200`, `400`, `401`, `403`, `404`, `410`, `422`, `429`, `500`

Validation:

- `playbackSessionId` is required.
- Challenge payload size must be bounded.
- Session, device, and playback policy must be validated before provider interaction.
- Response must not expose provider credentials or source locations.

Error Responses:

| Code | Meaning |
| --- | --- |
| `SESSION_NOT_FOUND` | Session does not exist or is not visible. |
| `SESSION_EXPIRED` | Session is expired. |
| `PLAYBACK_DELIVERY_FORBIDDEN` | Caller cannot access playback delivery. |
| `LICENSE_CHALLENGE_INVALID` | Challenge payload is malformed or unsupported. |

Example:

```http
POST /api/v1/playback/sessions/ps_123456/license
Content-Type: application/json
Accept: application/json
Authorization: Bearer <session-scoped-jwt>
X-Correlation-Id: 01JABCDEF123456789
```

Swagger Example:

```json
{
  "summary": "Request playback license",
  "value": {
    "challengeType": "drm_or_key_provider",
    "challenge": "<provider-neutral-challenge>",
    "reportedAt": "2026-07-05T12:15:00Z"
  }
}
```

### End Playback Session

Purpose:

Marks a Playback Session as completed, stopped, failed, or expired.

| Item | Value |
| --- | --- |
| Method | `POST` |
| URL | `/api/v1/playback/sessions/{playbackSessionId}/end` |
| Authentication | Session-scoped bearer JWT |

Headers:

| Header | Required |
| --- | --- |
| `Content-Type: application/json` | Yes |
| `Accept: application/json` | Yes |
| `Authorization: Bearer <session-scoped-jwt>` | Yes |
| `X-Correlation-Id` | Recommended |

Request:

```json
{
  "endReason": "completed",
  "positionSeconds": 1800,
  "endedAt": "2026-07-05T12:45:00Z"
}
```

Response:

```json
{
  "playbackSessionId": "ps_123456",
  "sessionStatus": "Completed",
  "endedAt": "2026-07-05T12:45:00Z"
}
```

Status Codes:

`200`, `400`, `401`, `403`, `404`, `409`, `429`, `500`

Validation:

- `playbackSessionId` is required.
- `endReason` must be approved.
- `positionSeconds` must be zero or greater.
- `endedAt` cannot be far in the future.
- JWT must match the active session context.

Error Responses:

| Code | Meaning |
| --- | --- |
| `SESSION_NOT_FOUND` | Session does not exist or is not visible. |
| `SESSION_ALREADY_ENDED` | Session is already terminal. |
| `SESSION_END_FORBIDDEN` | Caller cannot end this session. |

Example:

```http
POST /api/v1/playback/sessions/ps_123456/end
Content-Type: application/json
Accept: application/json
Authorization: Bearer <session-scoped-jwt>
X-Correlation-Id: 01JABCDEF123456789
```

Swagger Example:

```json
{
  "summary": "End playback session",
  "value": {
    "endReason": "completed",
    "positionSeconds": 1800,
    "endedAt": "2026-07-05T12:45:00Z"
  }
}
```

---

## 8. Heartbeat Endpoint

### Playback Heartbeat

Purpose:

Allows the Desktop Player to report that an active Playback Session is still alive.

| Item | Value |
| --- | --- |
| Method | `POST` |
| URL | `/api/v1/playback/sessions/{playbackSessionId}/heartbeat` |
| Authentication | Session-scoped bearer JWT |

Headers:

| Header | Required |
| --- | --- |
| `Content-Type: application/json` | Yes |
| `Accept: application/json` | Yes |
| `Authorization: Bearer <session-scoped-jwt>` | Yes |
| `X-Correlation-Id` | Recommended |

Request:

```json
{
  "positionSeconds": 120,
  "playerState": "playing",
  "reportedAt": "2026-07-05T12:15:00Z"
}
```

Response:

```json
{
  "playbackSessionId": "ps_123456",
  "sessionStatus": "Active",
  "nextHeartbeatInSeconds": 30
}
```

Status Codes:

`200`, `400`, `401`, `403`, `404`, `410`, `429`, `500`

Validation:

- `playbackSessionId` is required.
- `positionSeconds` must be zero or greater.
- `playerState` must be an approved value.
- `reportedAt` must be a valid UTC timestamp.
- JWT must identify the same user, device, and session context.
- Heartbeat frequency must match server policy.

Error Responses:

| Code | Meaning |
| --- | --- |
| `SESSION_NOT_FOUND` | Session does not exist or is not visible. |
| `SESSION_EXPIRED` | Session is expired. |
| `SESSION_REVOKED` | Session was revoked. |
| `HEARTBEAT_RATE_LIMITED` | Heartbeats are too frequent. |

Example:

```http
POST /api/v1/playback/sessions/ps_123456/heartbeat
Content-Type: application/json
Accept: application/json
Authorization: Bearer <session-scoped-jwt>
X-Correlation-Id: 01JABCDEF123456789
```

Swagger Example:

```json
{
  "summary": "Report playback heartbeat",
  "value": {
    "positionSeconds": 120,
    "playerState": "playing",
    "reportedAt": "2026-07-05T12:15:00Z"
  }
}
```

---

## 9. Device Endpoints

Device registration occurs as part of playback initialization. The Desktop Player supplies device information to `POST /api/v1/playback/initialize`, and the API creates or updates the API-owned device record after Launch Token validation.

### List Devices

Purpose:

Returns devices for support, investigation, and policy operations.

| Item | Value |
| --- | --- |
| Method | `GET` |
| URL | `/api/v1/admin/devices` |
| Authentication | Admin JWT with `devices:read` scope |

Headers:

| Header | Required |
| --- | --- |
| `Accept: application/json` | Yes |
| `Authorization: Bearer <admin-jwt>` | Yes |
| `X-Correlation-Id` | Recommended |

Request:

Query parameters:

| Parameter | Purpose |
| --- | --- |
| `userId` | Optional user filter. |
| `trustStatus` | Optional trust-state filter. |
| `playerVersion` | Optional player-version filter. |
| `page` | Pagination page. |
| `pageSize` | Pagination size. |

Response:

```json
{
  "items": [
    {
      "deviceId": "dev_123456",
      "userId": "usr_123456",
      "platform": "Windows",
      "playerVersion": "1.0.0",
      "trustStatus": "Trusted",
      "lastSeenAt": "2026-07-05T12:00:00Z"
    }
  ],
  "page": 1,
  "pageSize": 25,
  "totalCount": 1
}
```

Status Codes:

`200`, `400`, `401`, `403`, `429`, `500`

Validation:

- `pageSize` must be bounded.
- Filter values must be approved enums or valid IDs.
- Response must not expose device secrets, raw fingerprints, raw external device identifiers, or token values.

Error Responses:

| Code | Meaning |
| --- | --- |
| `ADMIN_SCOPE_REQUIRED` | Missing required admin scope. |
| `DEVICE_FILTER_INVALID` | Query filters are invalid. |

Example:

```http
GET /api/v1/admin/devices?trustStatus=Trusted&page=1&pageSize=25
Accept: application/json
Authorization: Bearer <admin-jwt>
X-Correlation-Id: 01JABCDEF123456789
```

Swagger Example:

```json
{
  "summary": "List devices",
  "parameters": {
    "trustStatus": "Trusted",
    "page": 1,
    "pageSize": 25
  }
}
```

### Update Device Trust

Purpose:

Changes device trust state for security operations.

| Item | Value |
| --- | --- |
| Method | `POST` |
| URL | `/api/v1/admin/devices/{deviceId}/trust` |
| Authentication | Admin JWT with `devices:write` scope |

Headers:

| Header | Required |
| --- | --- |
| `Content-Type: application/json` | Yes |
| `Accept: application/json` | Yes |
| `Authorization: Bearer <admin-jwt>` | Yes |
| `X-Correlation-Id` | Recommended |

Request:

```json
{
  "trustStatus": "Blocked",
  "reason": "suspicious_replay_activity"
}
```

Response:

```json
{
  "deviceId": "dev_123456",
  "trustStatus": "Blocked",
  "updatedAt": "2026-07-05T12:00:00Z"
}
```

Status Codes:

`200`, `400`, `401`, `403`, `404`, `409`, `429`, `500`

Validation:

- `deviceId` is required.
- `trustStatus` must be approved.
- `reason` must be safe text.
- Trust changes must be audited.

Error Responses:

| Code | Meaning |
| --- | --- |
| `DEVICE_NOT_FOUND` | Device does not exist. |
| `DEVICE_TRUST_INVALID` | Trust status is invalid. |
| `DEVICE_TRUST_CONFLICT` | Device state conflict. |

Example:

```http
POST /api/v1/admin/devices/dev_123456/trust
Content-Type: application/json
Accept: application/json
Authorization: Bearer <admin-jwt>
X-Correlation-Id: 01JABCDEF123456789
```

Swagger Example:

```json
{
  "summary": "Block a device",
  "value": {
    "trustStatus": "Blocked",
    "reason": "suspicious_replay_activity"
  }
}
```

---

## 10. Health Endpoints

### Liveness

Purpose:

Indicates whether the API process is running.

| Item | Value |
| --- | --- |
| Method | `GET` |
| URL | `/api/v1/health/live` |
| Authentication | None |

Headers:

| Header | Required |
| --- | --- |
| `Accept: application/json` | No |

Request:

No body.

Response:

```json
{
  "status": "Live",
  "checkedAt": "2026-07-05T12:00:00Z"
}
```

Status Codes:

`200`, `503`

Validation:

None.

Error Responses:

| Code | Meaning |
| --- | --- |
| `SERVICE_UNAVAILABLE` | API process cannot serve requests. |

Example:

```http
GET /api/v1/health/live
Accept: application/json
```

Swagger Example:

```json
{
  "summary": "Liveness probe"
}
```

### Readiness

Purpose:

Indicates whether required dependencies are ready.

| Item | Value |
| --- | --- |
| Method | `GET` |
| URL | `/api/v1/health/ready` |
| Authentication | None or internal network policy, depending on deployment |

Headers:

| Header | Required |
| --- | --- |
| `Accept: application/json` | No |

Request:

No body.

Response:

```json
{
  "status": "Ready",
  "dependencies": {
    "database": "Healthy",
    "cache": "Healthy"
  },
  "checkedAt": "2026-07-05T12:00:00Z"
}
```

Status Codes:

`200`, `503`

Validation:

None.

Error Responses:

| Code | Meaning |
| --- | --- |
| `DEPENDENCY_UNAVAILABLE` | Required dependency is unavailable. |

Example:

```http
GET /api/v1/health/ready
Accept: application/json
```

Swagger Example:

```json
{
  "summary": "Readiness probe"
}
```

---

## 11. Configuration Endpoints

### Get Runtime Configuration

Purpose:

Returns safe runtime configuration for a plugin, player, or admin client. Sensitive values are never returned.

| Item | Value |
| --- | --- |
| Method | `GET` |
| URL | `/api/v1/configuration/runtime` |
| Authentication | API key or bearer JWT with `configuration:read` scope |

Headers:

| Header | Required |
| --- | --- |
| `Accept: application/json` | Yes |
| `Authorization: Bearer <jwt>` or API key | Yes |
| `X-Correlation-Id` | Recommended |

Request:

Query parameters:

| Parameter | Purpose |
| --- | --- |
| `siteKey` | Optional site scope. |
| `clientType` | `wordpress-plugin`, `desktop-player`, or `admin`. |

Response:

```json
{
  "clientType": "desktop-player",
  "settings": {
    "heartbeatIntervalSeconds": 30,
    "minimumPlayerVersion": "1.0.0",
    "playbackTokenTtlSeconds": 300
  }
}
```

Status Codes:

`200`, `400`, `401`, `403`, `429`, `500`

Validation:

- `clientType` must be approved.
- Sensitive settings must be omitted or represented only as secret references.
- Runtime configuration must not include secrets, signing keys, raw API keys, source URLs, or provider paths.

Error Responses:

| Code | Meaning |
| --- | --- |
| `CONFIGURATION_FORBIDDEN` | Caller lacks scope. |
| `CONFIGURATION_SCOPE_INVALID` | Requested scope is invalid. |

Example:

```http
GET /api/v1/configuration/runtime?clientType=desktop-player&siteKey=wp-site-001
Accept: application/json
Authorization: Bearer <jwt>
X-Correlation-Id: 01JABCDEF123456789
```

Swagger Example:

```json
{
  "summary": "Get runtime configuration",
  "parameters": {
    "clientType": "desktop-player",
    "siteKey": "wp-site-001"
  }
}
```

### Update Configuration

Purpose:

Creates or updates API-managed configuration.

| Item | Value |
| --- | --- |
| Method | `PUT` |
| URL | `/api/v1/configuration/{scope}/{configKey}` |
| Authentication | Admin JWT with `configuration:write` scope |

Headers:

| Header | Required |
| --- | --- |
| `Content-Type: application/json` | Yes |
| `Accept: application/json` | Yes |
| `Authorization: Bearer <admin-jwt>` | Yes |
| `X-Correlation-Id` | Recommended |

Request:

```json
{
  "siteKey": "wp-site-001",
  "valueType": "Number",
  "value": 300,
  "isSensitive": false,
  "isActive": true,
  "changeReason": "set_default_playback_token_ttl"
}
```

Response:

```json
{
  "configurationId": "cfg_123456",
  "scope": "Playback",
  "configKey": "PlaybackTokenTtlSeconds",
  "isActive": true,
  "updatedAt": "2026-07-05T12:00:00Z"
}
```

Status Codes:

`200`, `201`, `400`, `401`, `403`, `422`, `429`, `500`

Validation:

- `scope` and `configKey` must be approved.
- `valueType` must match the supplied `value`.
- Sensitive values must use approved secret handling.
- Sensitive values must not be returned in responses.
- Production-insecure settings must be rejected.
- Configuration changes must be audited.

Error Responses:

| Code | Meaning |
| --- | --- |
| `CONFIGURATION_INVALID` | Value failed validation. |
| `CONFIGURATION_FORBIDDEN` | Caller lacks write permission. |
| `CONFIGURATION_SECRET_REQUIRED` | Sensitive value must use approved secret handling. |

Example:

```http
PUT /api/v1/configuration/Playback/PlaybackTokenTtlSeconds
Content-Type: application/json
Accept: application/json
Authorization: Bearer <admin-jwt>
X-Correlation-Id: 01JABCDEF123456789
```

Swagger Example:

```json
{
  "summary": "Update configuration",
  "value": {
    "siteKey": "wp-site-001",
    "valueType": "Number",
    "value": 300,
    "isSensitive": false,
    "isActive": true,
    "changeReason": "set_default_playback_token_ttl"
  }
}
```

---

## 12. Log Endpoints

### Search Audit Logs

Purpose:

Searches safe audit log records for authorized admin users.

| Item | Value |
| --- | --- |
| Method | `GET` |
| URL | `/api/v1/logs/audit` |
| Authentication | Admin JWT with `logs:read` scope |

Headers:

| Header | Required |
| --- | --- |
| `Accept: application/json` | Yes |
| `Authorization: Bearer <admin-jwt>` | Yes |
| `X-Correlation-Id` | Recommended |

Request:

Query parameters:

| Parameter | Purpose |
| --- | --- |
| `eventType` | Optional event type. |
| `userId` | Optional user filter. |
| `deviceId` | Optional device filter. |
| `from` | Start timestamp. |
| `to` | End timestamp. |
| `page` | Pagination page. |
| `pageSize` | Pagination size. |

Response:

```json
{
  "items": [
    {
      "auditLogId": "aud_123456",
      "eventType": "PlaybackStarted",
      "severity": "Info",
      "message": "Playback session started.",
      "correlationId": "01JABCDEF123456789",
      "occurredAt": "2026-07-05T12:00:00Z"
    }
  ],
  "page": 1,
  "pageSize": 25,
  "totalCount": 1
}
```

Status Codes:

`200`, `400`, `401`, `403`, `429`, `500`

Validation:

- Date range must be bounded.
- `pageSize` must be bounded.
- Response must not include secrets, raw tokens, Authorization headers, full launch URLs, or real video URLs.

Error Responses:

| Code | Meaning |
| --- | --- |
| `LOG_QUERY_INVALID` | Query filters are invalid. |
| `LOG_ACCESS_FORBIDDEN` | Caller lacks log access. |

Example:

```http
GET /api/v1/logs/audit?eventType=PlaybackStarted&from=2026-07-05T00:00:00Z&to=2026-07-05T23:59:59Z&page=1&pageSize=25
Accept: application/json
Authorization: Bearer <admin-jwt>
X-Correlation-Id: 01JABCDEF123456789
```

Swagger Example:

```json
{
  "summary": "Search audit logs",
  "parameters": {
    "eventType": "PlaybackStarted",
    "from": "2026-07-05T00:00:00Z",
    "to": "2026-07-05T23:59:59Z",
    "page": 1,
    "pageSize": 25
  }
}
```

### Search Failed Requests

Purpose:

Searches failed request records for diagnostics and security investigation.

| Item | Value |
| --- | --- |
| Method | `GET` |
| URL | `/api/v1/logs/failed-requests` |
| Authentication | Admin JWT with `logs:read` scope |

Headers:

| Header | Required |
| --- | --- |
| `Accept: application/json` | Yes |
| `Authorization: Bearer <admin-jwt>` | Yes |
| `X-Correlation-Id` | Recommended |

Request:

Query parameters:

| Parameter | Purpose |
| --- | --- |
| `failureCode` | Optional failure code. |
| `statusCode` | Optional HTTP status. |
| `from` | Start timestamp. |
| `to` | End timestamp. |
| `page` | Pagination page. |
| `pageSize` | Pagination size. |

Response:

```json
{
  "items": [
    {
      "failedRequestId": "fr_123456",
      "endpoint": "/api/v1/playback/initialize",
      "statusCode": 409,
      "failureCode": "PLAYBACK_TOKEN_REPLAYED",
      "correlationId": "01JABCDEF123456789",
      "occurredAt": "2026-07-05T12:01:00Z"
    }
  ],
  "page": 1,
  "pageSize": 25,
  "totalCount": 1
}
```

Status Codes:

`200`, `400`, `401`, `403`, `429`, `500`

Validation:

- Date range must be bounded.
- `pageSize` must be bounded.
- Response must not include request secrets, raw token values, API key secrets, Authorization headers, or real video URLs.

Error Responses:

| Code | Meaning |
| --- | --- |
| `FAILED_REQUEST_QUERY_INVALID` | Query filters are invalid. |
| `LOG_ACCESS_FORBIDDEN` | Caller lacks log access. |

Example:

```http
GET /api/v1/logs/failed-requests?failureCode=PLAYBACK_TOKEN_REPLAYED&statusCode=409&from=2026-07-05T00:00:00Z&to=2026-07-05T23:59:59Z
Accept: application/json
Authorization: Bearer <admin-jwt>
X-Correlation-Id: 01JABCDEF123456789
```

Swagger Example:

```json
{
  "summary": "Search failed requests",
  "parameters": {
    "failureCode": "PLAYBACK_TOKEN_REPLAYED",
    "statusCode": 409,
    "from": "2026-07-05T00:00:00Z",
    "to": "2026-07-05T23:59:59Z"
  }
}
```

### Search Security Events

Purpose:

Searches security events such as replay attempts, blocked devices, rate-limit abuse, suspicious API keys, token tampering, and suspicious activity.

| Item | Value |
| --- | --- |
| Method | `GET` |
| URL | `/api/v1/logs/security-events` |
| Authentication | Admin JWT with `security-events:read` scope |

Headers:

| Header | Required |
| --- | --- |
| `Accept: application/json` | Yes |
| `Authorization: Bearer <admin-jwt>` | Yes |
| `X-Correlation-Id` | Recommended |

Request:

Query parameters:

| Parameter | Purpose |
| --- | --- |
| `eventType` | Optional event type. |
| `severity` | Optional severity. |
| `status` | Optional event status. |
| `from` | Start timestamp. |
| `to` | End timestamp. |
| `page` | Pagination page. |
| `pageSize` | Pagination size. |

Response:

```json
{
  "items": [
    {
      "securityEventId": "sec_123456",
      "eventType": "ReplayDetected",
      "severity": "High",
      "status": "Open",
      "description": "Playback token replay attempt detected.",
      "detectedAt": "2026-07-05T12:01:00Z"
    }
  ],
  "page": 1,
  "pageSize": 25,
  "totalCount": 1
}
```

Status Codes:

`200`, `400`, `401`, `403`, `429`, `500`

Validation:

- Date range must be bounded.
- `pageSize` must be bounded.
- `severity` and `status` must be approved values.
- Response must contain sanitized metadata only.
- Response must not include secrets, raw tokens, Authorization headers, full launch URLs, or real video URLs.

Error Responses:

| Code | Meaning |
| --- | --- |
| `SECURITY_EVENT_QUERY_INVALID` | Query filters are invalid. |
| `SECURITY_EVENT_ACCESS_FORBIDDEN` | Caller lacks access. |

Example:

```http
GET /api/v1/logs/security-events?eventType=ReplayDetected&severity=High&status=Open
Accept: application/json
Authorization: Bearer <admin-jwt>
X-Correlation-Id: 01JABCDEF123456789
```

Swagger Example:

```json
{
  "summary": "Search security events",
  "parameters": {
    "eventType": "ReplayDetected",
    "severity": "High",
    "status": "Open"
  }
}
```

---

## 13. Administration Endpoints

### Get Lesson Mapping

Purpose:

Returns safe lesson mapping metadata. It does not return real video source references.

| Item | Value |
| --- | --- |
| Method | `GET` |
| URL | `/api/v1/lessons/{siteKey}/{tutorLessonId}/mapping` |
| Authentication | Admin bearer JWT or API key with `lessons:read` scope |

Headers:

| Header | Required |
| --- | --- |
| `Accept: application/json` | Yes |
| `Authorization: Bearer <admin-jwt>` or API key | Yes |
| `X-Correlation-Id` | Recommended |

Request:

No body.

Response:

```json
{
  "lessonMappingId": "lm_123456",
  "siteKey": "wp-site-001",
  "tutorLessonId": "98765",
  "tutorCourseId": "45678",
  "mappingStatus": "Active",
  "requiresDeviceTrust": true,
  "maxConcurrentSessions": 1
}
```

Status Codes:

`200`, `400`, `401`, `403`, `404`, `429`, `500`

Validation:

- `siteKey` and `tutorLessonId` are required.
- Caller must have `lessons:read`.
- Response must not contain video URL, provider source reference, storage path, CDN URL, or filesystem path.

Error Responses:

| Code | Meaning |
| --- | --- |
| `LESSON_MAPPING_NOT_FOUND` | Mapping does not exist. |
| `LESSON_MAPPING_FORBIDDEN` | Caller cannot view mapping. |

Example:

```http
GET /api/v1/lessons/wp-site-001/98765/mapping
Accept: application/json
Authorization: Bearer <admin-jwt>
X-Correlation-Id: 01JABCDEF123456789
```

Swagger Example:

```json
{
  "summary": "Get safe lesson mapping",
  "parameters": {
    "siteKey": "wp-site-001",
    "tutorLessonId": "98765"
  }
}
```

### Create Lesson Mapping

Purpose:

Creates a lesson-to-video-source mapping inside API-controlled storage.

| Item | Value |
| --- | --- |
| Method | `POST` |
| URL | `/api/v1/lessons/mappings` |
| Authentication | Admin JWT with `lessons:write` scope |

Headers:

| Header | Required |
| --- | --- |
| `Content-Type: application/json` | Yes |
| `Accept: application/json` | Yes |
| `Authorization: Bearer <admin-jwt>` | Yes |
| `X-Correlation-Id` | Recommended |

Request:

```json
{
  "siteKey": "wp-site-001",
  "tutorLessonId": "98765",
  "tutorCourseId": "45678",
  "videoSourceId": "vs_123456",
  "requiresDeviceTrust": true,
  "maxConcurrentSessions": 1
}
```

Response:

```json
{
  "lessonMappingId": "lm_123456",
  "mappingStatus": "Active",
  "createdAt": "2026-07-05T12:00:00Z"
}
```

Status Codes:

`201`, `400`, `401`, `403`, `404`, `409`, `422`, `429`, `500`

Validation:

- `siteKey`, `tutorLessonId`, and `videoSourceId` are required.
- `maxConcurrentSessions` must be greater than zero when provided.
- Request must use `videoSourceId`, not raw source paths.
- Request must not include video URLs, provider credentials, storage paths, or CDN URLs.

Error Responses:

| Code | Meaning |
| --- | --- |
| `LESSON_MAPPING_DUPLICATE` | Mapping already exists. |
| `VIDEO_SOURCE_NOT_FOUND` | Video source record does not exist. |
| `LESSON_MAPPING_INVALID` | Mapping failed validation. |

Example:

```http
POST /api/v1/lessons/mappings
Content-Type: application/json
Accept: application/json
Authorization: Bearer <admin-jwt>
X-Correlation-Id: 01JABCDEF123456789
```

Swagger Example:

```json
{
  "summary": "Create lesson mapping",
  "value": {
    "siteKey": "wp-site-001",
    "tutorLessonId": "98765",
    "tutorCourseId": "45678",
    "videoSourceId": "vs_123456",
    "requiresDeviceTrust": true,
    "maxConcurrentSessions": 1
  }
}
```

### Update Lesson Mapping

Purpose:

Updates safe playback policy or swaps the current API-controlled video source reference for a lesson.

| Item | Value |
| --- | --- |
| Method | `PUT` |
| URL | `/api/v1/lessons/mappings/{lessonMappingId}` |
| Authentication | Admin JWT with `lessons:write` scope |

Headers:

| Header | Required |
| --- | --- |
| `Content-Type: application/json` | Yes |
| `Accept: application/json` | Yes |
| `Authorization: Bearer <admin-jwt>` | Yes |
| `X-Correlation-Id` | Recommended |

Request:

```json
{
  "videoSourceId": "vs_789012",
  "mappingStatus": "Active",
  "requiresDeviceTrust": true,
  "maxConcurrentSessions": 1
}
```

Response:

```json
{
  "lessonMappingId": "lm_123456",
  "mappingStatus": "Active",
  "updatedAt": "2026-07-05T12:20:00Z"
}
```

Status Codes:

`200`, `400`, `401`, `403`, `404`, `409`, `422`, `429`, `500`

Validation:

- `lessonMappingId` is required.
- `mappingStatus` must be approved.
- No raw source URL, path, provider credential, CDN URL, or filesystem path is accepted.
- Caller must have `lessons:write`.

Error Responses:

| Code | Meaning |
| --- | --- |
| `LESSON_MAPPING_NOT_FOUND` | Mapping does not exist. |
| `VIDEO_SOURCE_NOT_FOUND` | New video source does not exist. |
| `LESSON_MAPPING_CONFLICT` | Update conflicts with current state. |

Example:

```http
PUT /api/v1/lessons/mappings/lm_123456
Content-Type: application/json
Accept: application/json
Authorization: Bearer <admin-jwt>
X-Correlation-Id: 01JABCDEF123456789
```

Swagger Example:

```json
{
  "summary": "Update lesson mapping",
  "value": {
    "videoSourceId": "vs_789012",
    "mappingStatus": "Active",
    "requiresDeviceTrust": true,
    "maxConcurrentSessions": 1
  }
}
```

### Disable Lesson Mapping

Purpose:

Disables playback for a lesson mapping without deleting audit history.

| Item | Value |
| --- | --- |
| Method | `POST` |
| URL | `/api/v1/lessons/mappings/{lessonMappingId}/disable` |
| Authentication | Admin JWT with `lessons:write` scope |

Headers:

| Header | Required |
| --- | --- |
| `Content-Type: application/json` | Yes |
| `Accept: application/json` | Yes |
| `Authorization: Bearer <admin-jwt>` | Yes |
| `X-Correlation-Id` | Recommended |

Request:

```json
{
  "reason": "content_retired"
}
```

Response:

```json
{
  "lessonMappingId": "lm_123456",
  "mappingStatus": "Disabled",
  "updatedAt": "2026-07-05T12:30:00Z"
}
```

Status Codes:

`200`, `400`, `401`, `403`, `404`, `409`, `429`, `500`

Validation:

- `lessonMappingId` is required.
- `reason` must be safe text.
- Caller must have `lessons:write`.
- Disable action must be audited.

Error Responses:

| Code | Meaning |
| --- | --- |
| `LESSON_MAPPING_NOT_FOUND` | Mapping does not exist. |
| `LESSON_MAPPING_ALREADY_DISABLED` | Mapping is already disabled. |

Example:

```http
POST /api/v1/lessons/mappings/lm_123456/disable
Content-Type: application/json
Accept: application/json
Authorization: Bearer <admin-jwt>
X-Correlation-Id: 01JABCDEF123456789
```

Swagger Example:

```json
{
  "summary": "Disable lesson mapping",
  "value": {
    "reason": "content_retired"
  }
}
```

### Manage Player Version

Purpose:

Creates or updates Desktop Player version compatibility policy.

| Item | Value |
| --- | --- |
| Method | `PUT` |
| URL | `/api/v1/admin/player-versions/{versionNumber}` |
| Authentication | Admin JWT with `versions:write` scope |

Headers:

| Header | Required |
| --- | --- |
| `Content-Type: application/json` | Yes |
| `Accept: application/json` | Yes |
| `Authorization: Bearer <admin-jwt>` | Yes |
| `X-Correlation-Id` | Recommended |

Request:

```json
{
  "platform": "Windows",
  "releaseChannel": "Stable",
  "minimumApiVersion": "v1",
  "isSupported": true,
  "isDeprecated": false,
  "forceUpdateRequired": false
}
```

Response:

```json
{
  "versionNumber": "1.0.0",
  "platform": "Windows",
  "isSupported": true,
  "updatedAt": "2026-07-05T12:00:00Z"
}
```

Status Codes:

`200`, `201`, `400`, `401`, `403`, `422`, `429`, `500`

Validation:

- `versionNumber`, `platform`, and `releaseChannel` must be valid.
- Unsupported versions may require `forceUpdateRequired`.
- Caller must have `versions:write`.
- Version policy changes must be audited.

Error Responses:

| Code | Meaning |
| --- | --- |
| `VERSION_POLICY_INVALID` | Policy is invalid. |
| `ADMIN_SCOPE_REQUIRED` | Missing version write scope. |

Example:

```http
PUT /api/v1/admin/player-versions/1.0.0
Content-Type: application/json
Accept: application/json
Authorization: Bearer <admin-jwt>
X-Correlation-Id: 01JABCDEF123456789
```

Swagger Example:

```json
{
  "summary": "Update player version policy",
  "value": {
    "platform": "Windows",
    "releaseChannel": "Stable",
    "minimumApiVersion": "v1",
    "isSupported": true,
    "isDeprecated": false,
    "forceUpdateRequired": false
  }
}
```

---

## 14. Plugin Endpoints

### Register Plugin Site

Purpose:

Registers or verifies a WordPress site using the SecureEdu Connector plugin.

| Item | Value |
| --- | --- |
| Method | `POST` |
| URL | `/api/v1/plugin/sites/register` |
| Authentication | Bootstrap registration credential, existing API key, or admin-approved registration workflow |

Headers:

| Header | Required |
| --- | --- |
| `Content-Type: application/json` | Yes |
| `Accept: application/json` | Yes |
| `X-SecureEdu-Key-Id` | Conditional |
| `X-SecureEdu-Key` | Conditional |
| `X-Correlation-Id` | Recommended |

Request:

```json
{
  "siteKey": "wp-site-001",
  "siteUrl": "https://learning.example",
  "pluginVersion": "1.0.0",
  "wordpressVersion": "6.x",
  "phpVersion": "8.2",
  "tutorLmsVersion": "3.x",
  "woocommerceVersion": "9.x"
}
```

Response:

```json
{
  "siteKey": "wp-site-001",
  "registrationStatus": "Registered",
  "apiKeyPublicId": "key_public_123",
  "apiKeySecret": "<shown-once-secret>"
}
```

Status Codes:

`200`, `201`, `400`, `401`, `403`, `409`, `422`, `429`, `500`

Validation:

- `siteKey`, `siteUrl`, and `pluginVersion` are required.
- `siteUrl` must be HTTPS in production.
- Registration response must not include video source data.
- API key secret may be shown only once.

Error Responses:

| Code | Meaning |
| --- | --- |
| `PLUGIN_VERSION_UNSUPPORTED` | Plugin version cannot register. |
| `SITE_ALREADY_REGISTERED` | Site key is already registered. |
| `REGISTRATION_FORBIDDEN` | Registration is not allowed. |

Example:

```http
POST /api/v1/plugin/sites/register
Content-Type: application/json
Accept: application/json
X-Correlation-Id: 01JABCDEF123456789
```

Swagger Example:

```json
{
  "summary": "Register plugin site",
  "value": {
    "siteKey": "wp-site-001",
    "siteUrl": "https://learning.example",
    "pluginVersion": "1.0.0",
    "wordpressVersion": "6.x",
    "phpVersion": "8.2",
    "tutorLmsVersion": "3.x",
    "woocommerceVersion": "9.x"
  }
}
```

### Plugin Compatibility Check

Purpose:

Allows the SecureEdu Connector to check whether its current runtime versions are supported.

| Item | Value |
| --- | --- |
| Method | `POST` |
| URL | `/api/v1/plugin/compatibility` |
| Authentication | API key with `plugin:read` scope |

Headers:

| Header | Required |
| --- | --- |
| `Content-Type: application/json` | Yes |
| `Accept: application/json` | Yes |
| `X-SecureEdu-Key-Id` | Yes |
| `X-SecureEdu-Key` | Yes |
| `X-Correlation-Id` | Recommended |

Request:

```json
{
  "siteKey": "wp-site-001",
  "pluginVersion": "1.0.0",
  "wordpressVersion": "6.x",
  "phpVersion": "8.2",
  "tutorLmsVersion": "3.x",
  "woocommerceVersion": "9.x"
}
```

Response:

```json
{
  "isSupported": true,
  "isDeprecated": false,
  "forceUpdateRequired": false,
  "minimumSupportedVersion": "1.0.0",
  "message": "Plugin version is supported."
}
```

Status Codes:

`200`, `400`, `401`, `403`, `429`, `500`

Validation:

- `siteKey` is required.
- Version fields must be valid semantic or approved version strings.
- API key must be valid for the site.

Error Responses:

| Code | Meaning |
| --- | --- |
| `PLUGIN_API_KEY_INVALID` | API key invalid. |
| `PLUGIN_VERSION_BLOCKED` | Version is blocked. |

Example:

```http
POST /api/v1/plugin/compatibility
Content-Type: application/json
Accept: application/json
X-SecureEdu-Key-Id: key_public_123
X-SecureEdu-Key: <api-key-secret>
X-Correlation-Id: 01JABCDEF123456789
```

Swagger Example:

```json
{
  "summary": "Check plugin compatibility",
  "value": {
    "siteKey": "wp-site-001",
    "pluginVersion": "1.0.0",
    "wordpressVersion": "6.x",
    "phpVersion": "8.2",
    "tutorLmsVersion": "3.x",
    "woocommerceVersion": "9.x"
  }
}
```

---

## 15. Endpoint Security Matrix

| Area | Endpoint Pattern | Authentication | Primary Scope |
| --- | --- | --- | --- |
| Launch | `/api/v1/auth/playback-token` | API key | `playback:issue` |
| Authentication | `/api/v1/auth/refresh` | Refresh token | Optional runtime renewal |
| Authentication | `/api/v1/auth/revoke` | Bearer/admin | `token:revoke` |
| Playback | `/api/v1/playback/*` | Bearer JWT | Playback/session scopes |
| Heartbeat | `/api/v1/playback/sessions/{playbackSessionId}/heartbeat` | Session-scoped bearer JWT | Session heartbeat |
| Devices | `/api/v1/admin/devices*` | Admin JWT | `devices:read/write` |
| Lessons | `/api/v1/lessons/*` | Admin/API key | `lessons:read/write` |
| Health | `/api/v1/health/*` | None/internal | Probe access |
| Plugin | `/api/v1/plugin/*` | API key/bootstrap | Plugin scopes |
| Configuration | `/api/v1/configuration/*` | JWT/API key | `configuration:read/write` |
| Logs | `/api/v1/logs/*` | Admin JWT | `logs:read` or `security-events:read` |
| Administration | `/api/v1/admin/*` | Admin JWT | Resource-specific admin scopes |

---

## 16. Final Endpoint Rule

Every endpoint must preserve the SecureEdu Connector plugin contract:

- The plugin sends WordPress user ID, Tutor LMS lesson ID, Tutor LMS course ID, site key, and entitlement state.
- The API issues a short-lived Launch Token.
- The plugin launches `secureedu://play?token=JWT`.
- The Desktop Player submits the Launch Token to the API.
- The API validates and consumes the Launch Token once.
- The API creates a Playback Session.
- Runtime playback uses session-scoped API endpoints.
- No endpoint exposes real video URLs, storage paths, provider references, raw secrets, or implementation internals to the plugin, browser, logs, or unauthorized clients.
