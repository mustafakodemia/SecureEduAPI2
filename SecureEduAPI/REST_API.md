# SecureEdu REST API Specification

## Technology

SecureEdu API is built with ASP.NET Core on .NET 9.

The API is the security authority for playback. It validates JWTs, enforces replay protection, resolves lesson IDs to API-controlled video source records, manages operational configuration, and records audit/security events.

The WordPress plugin must never receive or expose real video URLs. The Desktop Player must validate through the API before playback.

## Global API Rules

Base URL pattern:

```text
https://api.secureedu.example/api/v1
```

Production rules:

- HTTPS is mandatory.
- Every endpoint is versioned.
- All request and response bodies use JSON unless explicitly stated.
- All timestamps are UTC ISO 8601.
- All requests should include `X-Correlation-Id`.
- API responses must not expose stack traces, filesystem paths, provider internals, real video URLs, raw JWTs, refresh tokens, API key secrets, or Authorization headers.
- Error responses use the shared error envelope.

Common headers:

| Header | Required | Purpose |
| --- | --- | --- |
| `Accept: application/json` | Yes | Response format. |
| `Content-Type: application/json` | Required for request bodies | Request format. |
| `X-Correlation-Id` | Recommended | End-to-end tracing. |
| `X-SecureEdu-Client` | Recommended | Client identifier such as `desktop-player` or `wordpress-plugin`. |
| `X-SecureEdu-Client-Version` | Recommended | Player or plugin version. |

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

Common status codes:

| Status | Meaning |
| --- | --- |
| `200 OK` | Request succeeded. |
| `201 Created` | Resource created. |
| `202 Accepted` | Request accepted for processing. |
| `204 No Content` | Request succeeded with no response body. |
| `400 Bad Request` | Invalid request format or validation failure. |
| `401 Unauthorized` | Missing or invalid authentication. |
| `403 Forbidden` | Authenticated but not authorized. |
| `404 Not Found` | Resource not found or not visible to caller. |
| `409 Conflict` | State conflict, such as replay or duplicate mapping. |
| `410 Gone` | Token, version, or resource is expired/retired. |
| `422 Unprocessable Entity` | Semantically invalid request. |
| `429 Too Many Requests` | Rate limit exceeded. |
| `500 Internal Server Error` | Safe generic server error. |
| `503 Service Unavailable` | Dependency or health failure. |

## Authentication Schemes

### API Key Authentication

Used by the SecureEdu Connector plugin and trusted admin/system clients.

Headers:

| Header | Purpose |
| --- | --- |
| `X-SecureEdu-Key-Id` | Public API key identifier. |
| `X-SecureEdu-Key` | API key secret. |

Rules:

- Raw API keys are never stored.
- API keys are scoped.
- API keys may be suspended, revoked, or expired.
- API key failures are recorded in `FailedRequests`.

### Bearer JWT Authentication

Used by the Desktop Player for playback and authenticated runtime calls.

Header:

```text
Authorization: Bearer <JWT>
```

Rules:

- Playback JWTs are short-lived and single-use for playback initialization.
- Refresh/session JWTs, if enabled, must not replace playback token replay protection.
- JWTs must include issuer, audience, issued-at, expiration, and `jti`.

### Admin Authentication

Used by operational/admin endpoints.

Rules:

- Admin endpoints require a privileged bearer token or privileged API key.
- Admin callers must be scoped to explicit permissions.
- Admin access must be audited.

## JWT Requirements

Playback JWT required claims:

| Claim | Required | Purpose |
| --- | --- | --- |
| `iss` | Yes | Token issuer. |
| `aud` | Yes | API audience. |
| `sub` | Yes | Student/user identifier. |
| `jti` | Yes | Unique token identifier for replay protection. |
| `iat` | Yes | Issued-at time. |
| `exp` | Yes | Expiration time. |
| `lessonId` | Yes | Tutor LMS lesson ID or API lesson reference. |
| `courseId` | Conditional | Course context when needed for authorization. |
| `siteKey` | Conditional | WordPress site or tenant key. |

Forbidden JWT data:

- Real video URLs.
- MP4 paths.
- Upload paths.
- Tutor LMS storage paths.
- Attachment URLs.
- CDN URLs.
- Payment data.
- Raw device secrets.
- Unnecessary personal data.

Validation:

- Enforce signature, issuer, audience, expiration, not-before if present, and algorithm policy.
- Enforce tight clock skew.
- Enforce replay protection using the hashed `jti`.
- Reject revoked, expired, consumed, malformed, or tampered tokens.

## Versioning Strategy

Current API version:

```text
/api/v1
```

Rules:

- All public endpoints must include the major version in the URL.
- Backward-compatible additions may remain within `v1`.
- Breaking request or response changes require a new major version.
- Deprecated endpoints must remain documented until removed.
- Version-specific Swagger/OpenAPI documents must be published separately.
- Player and plugin compatibility must be checked against `PlayerVersions` and `PluginVersions`.

Swagger documents:

```text
/swagger/v1/swagger.json
/swagger/v1/index.html
```

Swagger rules:

- Swagger examples must not include raw secrets, real JWTs, real video URLs, provider paths, or production identifiers.
- Example JWT values must be placeholders.
- Example API keys must be placeholders.

## Authentication Endpoints

### Issue Playback Token

**Purpose**

Allows the SecureEdu Connector plugin to request a short-lived playback JWT after WordPress, Tutor LMS, and WooCommerce access checks have passed. The request contains lesson identity only and must not include a video URL.

**Method**

`POST`

**URL**

`/api/v1/auth/playback-token`

**Headers**

| Header | Required |
| --- | --- |
| `Content-Type: application/json` | Yes |
| `Accept: application/json` | Yes |
| `X-SecureEdu-Key-Id` | Yes |
| `X-SecureEdu-Key` | Yes |
| `X-Correlation-Id` | Recommended |
| `X-SecureEdu-Client: wordpress-plugin` | Recommended |
| `X-SecureEdu-Client-Version` | Recommended |

**Authentication**

Scoped API key with `playback:issue` permission.

**Request**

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

**Response**

```json
{
  "playbackToken": "<short-lived-jwt>",
  "expiresAt": "2026-07-05T12:05:00Z",
  "launchUrl": "secureedu://play?token=<short-lived-jwt>",
  "correlationId": "01JABCDEF123456789"
}
```

**Errors**

| Code | Meaning |
| --- | --- |
| `PLUGIN_API_KEY_INVALID` | API key is missing, invalid, expired, or revoked. |
| `PLUGIN_VERSION_UNSUPPORTED` | Plugin version is blocked or unsupported. |
| `LESSON_MAPPING_NOT_FOUND` | No active API lesson mapping exists. |
| `ENTITLEMENT_DENIED` | Entitlement is missing or denied. |
| `TOKEN_ISSUANCE_RATE_LIMITED` | Too many token requests. |

**Validation**

- `siteKey`, `wordpressUserId`, and `tutorLessonId` are required.
- `entitlement.isAllowed` must be true.
- Request must not include video URL, attachment URL, storage path, or provider reference.
- Plugin version must be supported when provided.

**Rate Limits**

- Per API key, user, lesson, site, and client IP hash.
- Stricter limits apply to repeated denied requests.

**Status Codes**

`200`, `400`, `401`, `403`, `404`, `422`, `429`, `500`

**JWT Requirements**

The issued JWT must include `iss`, `aud`, `sub`, `jti`, `iat`, `exp`, `lessonId`, and `siteKey`. It must not contain video source data.

**Swagger Example**

```json
{
  "summary": "Issue a playback token",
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

### Refresh Access Token

**Status**

Optional runtime workflow. This endpoint is not required for the v1 playback launch contract and must not be used to issue or renew playback initialization tokens.

**Purpose**

Refreshes an authenticated runtime access token when refresh-token workflows are enabled. This endpoint is not used to bypass playback token replay protection.

**Method**

`POST`

**URL**

`/api/v1/auth/refresh`

**Headers**

| Header | Required |
| --- | --- |
| `Content-Type: application/json` | Yes |
| `Accept: application/json` | Yes |
| `X-Correlation-Id` | Recommended |

**Authentication**

Refresh token in request body.

**Request**

```json
{
  "refreshToken": "<refresh-token>",
  "deviceId": "device_abc123"
}
```

**Response**

```json
{
  "accessToken": "<access-jwt>",
  "refreshToken": "<rotated-refresh-token>",
  "expiresAt": "2026-07-05T13:00:00Z"
}
```

**Errors**

| Code | Meaning |
| --- | --- |
| `REFRESH_TOKEN_INVALID` | Token is unknown or malformed. |
| `REFRESH_TOKEN_REUSED` | Rotated token reuse detected. |
| `DEVICE_BLOCKED` | Device is blocked or revoked. |

**Validation**

- `refreshToken` is required.
- `deviceId` is required when device-bound refresh tokens are enabled.
- Refresh token must be active, unexpired, and unused since last rotation.

**Rate Limits**

- Per device, user, token hash, and IP hash.

**Status Codes**

`200`, `400`, `401`, `403`, `409`, `410`, `429`, `500`

**JWT Requirements**

Returned access JWT must not be accepted as a playback initialization token unless explicitly issued for that purpose.

**Swagger Example**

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

**Purpose**

Revokes a refresh token, access token, or playback token record by safe identifier.

**Method**

`POST`

**URL**

`/api/v1/auth/revoke`

**Headers**

| Header | Required |
| --- | --- |
| `Content-Type: application/json` | Yes |
| `Authorization: Bearer <admin-or-runtime-token>` | Yes |
| `X-Correlation-Id` | Recommended |

**Authentication**

Bearer JWT with `token:revoke` scope or privileged admin authentication.

**Request**

```json
{
  "tokenType": "refresh",
  "tokenId": "ref_123456",
  "reason": "user_logout"
}
```

**Response**

```json
{
  "revoked": true,
  "revokedAt": "2026-07-05T12:10:00Z"
}
```

**Errors**

| Code | Meaning |
| --- | --- |
| `TOKEN_NOT_FOUND` | Token record does not exist or is not visible. |
| `TOKEN_ALREADY_REVOKED` | Token is already revoked. |
| `TOKEN_REVOKE_FORBIDDEN` | Caller lacks permission. |

**Validation**

- `tokenType` must be an approved value.
- `tokenId` is required.
- `reason` must be safe text and must not contain secrets.

**Rate Limits**

- Per user, admin principal, and IP hash.

**Status Codes**

`200`, `400`, `401`, `403`, `404`, `409`, `429`, `500`

**JWT Requirements**

Caller JWT must include revocation scope. Raw revoked token values must not be submitted unless the workflow explicitly supports hash-only validation.

**Swagger Example**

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

## Playback Endpoints

### Initialize Playback

**Purpose**

Allows the Desktop Player to exchange a short-lived playback JWT for an authorized playback session. The API validates the JWT, enforces replay protection, validates device state, resolves lesson mapping, and returns only player-safe playback metadata.

**Method**

`POST`

**URL**

`/api/v1/playback/initialize`

**Headers**

| Header | Required |
| --- | --- |
| `Content-Type: application/json` | Yes |
| `Accept: application/json` | Yes |
| `Authorization: Bearer <playback-jwt>` | Yes |
| `X-SecureEdu-Client: desktop-player` | Recommended |
| `X-SecureEdu-Client-Version` | Recommended |
| `X-Correlation-Id` | Recommended |

**Authentication**

Bearer playback JWT.

**Request**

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

**Response**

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

**Errors**

| Code | Meaning |
| --- | --- |
| `PLAYBACK_TOKEN_INVALID` | JWT is malformed, unsigned, or invalid. |
| `PLAYBACK_TOKEN_EXPIRED` | JWT has expired. |
| `PLAYBACK_TOKEN_REPLAYED` | JWT has already been consumed. |
| `DEVICE_BLOCKED` | Device is blocked or revoked. |
| `PLAYER_VERSION_UNSUPPORTED` | Player version cannot play. |
| `LESSON_MAPPING_NOT_FOUND` | Lesson has no active mapping. |
| `PLAYBACK_FORBIDDEN` | Authorization failed. |

**Validation**

- Authorization header is required.
- Device information is required when device validation is enabled.
- Player version must be supported.
- JWT must contain required claims.
- Token `jti` must be unused.

**Rate Limits**

- Per playback token, user, device, lesson, and IP hash.
- Replay attempts should be aggressively limited and audited.

**Status Codes**

`200`, `400`, `401`, `403`, `404`, `409`, `410`, `429`, `500`

**JWT Requirements**

The bearer JWT must be a playback token and must be consumed atomically during successful initialization.

The returned `sessionAccessToken` is scoped to the created playback session only. It is used for heartbeat, end-session, manifest, segment, and license requests. It must not be accepted as a playback initialization token.

**Playback Delivery Contract**

After initialization, the Desktop Player must request media only through API session endpoints returned in `playbackDescriptor`.

The API may internally proxy media, issue provider-specific short-lived tickets, or perform license negotiation, but responses must never expose real video URLs, MP4 paths, upload paths, Tutor LMS storage paths, attachment URLs, CDN URLs, provider source references, or filesystem paths.

The player must include the session-scoped bearer token on every playback delivery request.

**Swagger Example**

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

### Playback Heartbeat

**Purpose**

Allows the Desktop Player to report that an active playback session is still alive.

**Method**

`POST`

**URL**

`/api/v1/playback/sessions/{playbackSessionId}/heartbeat`

**Headers**

| Header | Required |
| --- | --- |
| `Content-Type: application/json` | Yes |
| `Authorization: Bearer <session-scoped-jwt>` | Yes |
| `X-Correlation-Id` | Recommended |

**Authentication**

Bearer session-scoped JWT returned by playback initialization.

**Request**

```json
{
  "positionSeconds": 120,
  "playerState": "playing",
  "reportedAt": "2026-07-05T12:15:00Z"
}
```

**Response**

```json
{
  "playbackSessionId": "ps_123456",
  "sessionStatus": "Active",
  "nextHeartbeatInSeconds": 30
}
```

**Errors**

| Code | Meaning |
| --- | --- |
| `SESSION_NOT_FOUND` | Session does not exist or is not visible. |
| `SESSION_EXPIRED` | Session is expired. |
| `SESSION_REVOKED` | Session was revoked. |
| `HEARTBEAT_RATE_LIMITED` | Heartbeats are too frequent. |

**Validation**

- `playbackSessionId` is required.
- `positionSeconds` must be zero or greater.
- `playerState` must be an approved value.

**Rate Limits**

- Per session and device.
- Heartbeat frequency must match server policy.

**Status Codes**

`200`, `400`, `401`, `403`, `404`, `410`, `429`, `500`

**JWT Requirements**

JWT must identify the same user/device/session context.

**Swagger Example**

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

### End Playback Session

**Purpose**

Marks a playback session as completed, stopped, failed, or expired.

**Method**

`POST`

**URL**

`/api/v1/playback/sessions/{playbackSessionId}/end`

**Headers**

| Header | Required |
| --- | --- |
| `Content-Type: application/json` | Yes |
| `Authorization: Bearer <session-scoped-jwt>` | Yes |
| `X-Correlation-Id` | Recommended |

**Authentication**

Bearer session-scoped JWT returned by playback initialization.

**Request**

```json
{
  "endReason": "completed",
  "positionSeconds": 1800,
  "endedAt": "2026-07-05T12:45:00Z"
}
```

**Response**

```json
{
  "playbackSessionId": "ps_123456",
  "sessionStatus": "Completed",
  "endedAt": "2026-07-05T12:45:00Z"
}
```

**Errors**

| Code | Meaning |
| --- | --- |
| `SESSION_NOT_FOUND` | Session does not exist or is not visible. |
| `SESSION_ALREADY_ENDED` | Session is already terminal. |
| `SESSION_END_FORBIDDEN` | Caller cannot end this session. |

**Validation**

- `endReason` must be approved.
- `positionSeconds` must be zero or greater.
- `endedAt` cannot be far in the future.

**Rate Limits**

- Per session and device.

**Status Codes**

`200`, `400`, `401`, `403`, `404`, `409`, `429`, `500`

**JWT Requirements**

JWT must match the active session context.

**Swagger Example**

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

### Get Playback Session

**Purpose**

Returns safe playback session status for the Desktop Player or an authorized admin.

**Method**

`GET`

**URL**

`/api/v1/playback/sessions/{playbackSessionId}`

**Headers**

| Header | Required |
| --- | --- |
| `Accept: application/json` | Yes |
| `Authorization: Bearer <session-scoped-or-admin-jwt>` | Yes |
| `X-Correlation-Id` | Recommended |

**Authentication**

Bearer session-scoped JWT returned by playback initialization or admin JWT.

**Request**

No body.

**Response**

```json
{
  "playbackSessionId": "ps_123456",
  "lessonId": "98765",
  "sessionStatus": "Active",
  "startedAt": "2026-07-05T12:10:00Z",
  "lastHeartbeatAt": "2026-07-05T12:15:00Z"
}
```

**Errors**

| Code | Meaning |
| --- | --- |
| `SESSION_NOT_FOUND` | Session does not exist or is not visible. |
| `SESSION_ACCESS_FORBIDDEN` | Caller cannot view this session. |

**Validation**

- `playbackSessionId` must be valid format.

**Rate Limits**

- Per user, device, and admin principal.

**Status Codes**

`200`, `400`, `401`, `403`, `404`, `429`, `500`

**JWT Requirements**

Session-scoped callers may only view their own session. Admin callers require session read scope.

**Swagger Example**

```json
{
  "summary": "Get playback session",
  "parameters": {
    "playbackSessionId": "ps_123456"
  }
}
```

### Get Playback Manifest

**Purpose**

Returns a player-safe manifest or manifest envelope for an authorized playback session. The API resolves protected source details internally and must not expose provider source references.

**Method**

`GET`

**URL**

`/api/v1/playback/sessions/{playbackSessionId}/manifest`

**Headers**

| Header | Required |
| --- | --- |
| `Accept` | Yes |
| `Authorization: Bearer <session-scoped-jwt>` | Yes |
| `X-Correlation-Id` | Recommended |

**Authentication**

Bearer session-scoped JWT returned by playback initialization.

**Response**

The response may be JSON metadata, HLS, DASH, or another approved player-safe format.

If a manifest contains media segment references, those references must point back to SecureEdu API session endpoints and must not expose real video URLs, CDN URLs, storage paths, provider references, or filesystem paths.

**Errors**

| Code | Meaning |
| --- | --- |
| `SESSION_NOT_FOUND` | Session does not exist or is not visible. |
| `SESSION_EXPIRED` | Session is expired. |
| `PLAYBACK_DELIVERY_FORBIDDEN` | Caller cannot access playback delivery. |

**Status Codes**

`200`, `400`, `401`, `403`, `404`, `410`, `429`, `500`

### Playback License

**Purpose**

Handles player-safe license or key negotiation for protected playback when required by the selected provider.

**Method**

`POST`

**URL**

`/api/v1/playback/sessions/{playbackSessionId}/license`

**Headers**

| Header | Required |
| --- | --- |
| `Content-Type: application/json` | Yes |
| `Authorization: Bearer <session-scoped-jwt>` | Yes |
| `X-Correlation-Id` | Recommended |

**Authentication**

Bearer session-scoped JWT returned by playback initialization.

**Request**

Provider-neutral player challenge data.

**Response**

Provider-neutral license response or license envelope safe for the Desktop Player.

**Validation**

- `playbackSessionId` is required.
- Challenge payload size must be bounded.
- The API must validate session, device, and playback policy before contacting a provider.

**Status Codes**

`200`, `400`, `401`, `403`, `404`, `410`, `422`, `429`, `500`

## Lesson Endpoints

### Get Lesson Mapping

**Purpose**

Returns safe lesson mapping metadata. Does not return real video source references.

**Method**

`GET`

**URL**

`/api/v1/lessons/{siteKey}/{tutorLessonId}/mapping`

**Headers**

| Header | Required |
| --- | --- |
| `Accept: application/json` | Yes |
| `Authorization: Bearer <admin-jwt>` or API key | Yes |
| `X-Correlation-Id` | Recommended |

**Authentication**

Admin bearer JWT or API key with `lessons:read` scope.

**Request**

No body.

**Response**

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

**Errors**

| Code | Meaning |
| --- | --- |
| `LESSON_MAPPING_NOT_FOUND` | Mapping does not exist. |
| `LESSON_MAPPING_FORBIDDEN` | Caller cannot view mapping. |

**Validation**

- `siteKey` and `tutorLessonId` are required.
- Response must not contain video URL or provider source reference.

**Rate Limits**

- Per API key, admin user, site, and IP hash.

**Status Codes**

`200`, `400`, `401`, `403`, `404`, `429`, `500`

**JWT Requirements**

Admin JWT must include `lessons:read`.

**Swagger Example**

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

**Purpose**

Creates a lesson-to-video-source mapping inside API-controlled storage.

**Method**

`POST`

**URL**

`/api/v1/lessons/mappings`

**Headers**

| Header | Required |
| --- | --- |
| `Content-Type: application/json` | Yes |
| `Authorization: Bearer <admin-jwt>` | Yes |
| `X-Correlation-Id` | Recommended |

**Authentication**

Admin JWT with `lessons:write` scope.

**Request**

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

**Response**

```json
{
  "lessonMappingId": "lm_123456",
  "mappingStatus": "Active",
  "createdAt": "2026-07-05T12:00:00Z"
}
```

**Errors**

| Code | Meaning |
| --- | --- |
| `LESSON_MAPPING_DUPLICATE` | Mapping already exists. |
| `VIDEO_SOURCE_NOT_FOUND` | Video source record does not exist. |
| `LESSON_MAPPING_INVALID` | Mapping failed validation. |

**Validation**

- `siteKey`, `tutorLessonId`, and `videoSourceId` are required.
- `maxConcurrentSessions` must be greater than zero when provided.
- Request must use `videoSourceId`, not raw source paths.

**Rate Limits**

- Per admin principal and site.

**Status Codes**

`201`, `400`, `401`, `403`, `404`, `409`, `422`, `429`, `500`

**JWT Requirements**

Admin JWT must include `lessons:write`.

**Swagger Example**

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

**Purpose**

Updates safe playback policy or swaps the current API-controlled video source reference for a lesson.

**Method**

`PUT`

**URL**

`/api/v1/lessons/mappings/{lessonMappingId}`

**Headers**

| Header | Required |
| --- | --- |
| `Content-Type: application/json` | Yes |
| `Authorization: Bearer <admin-jwt>` | Yes |
| `X-Correlation-Id` | Recommended |

**Authentication**

Admin JWT with `lessons:write` scope.

**Request**

```json
{
  "videoSourceId": "vs_789012",
  "mappingStatus": "Active",
  "requiresDeviceTrust": true,
  "maxConcurrentSessions": 1
}
```

**Response**

```json
{
  "lessonMappingId": "lm_123456",
  "mappingStatus": "Active",
  "updatedAt": "2026-07-05T12:20:00Z"
}
```

**Errors**

| Code | Meaning |
| --- | --- |
| `LESSON_MAPPING_NOT_FOUND` | Mapping does not exist. |
| `VIDEO_SOURCE_NOT_FOUND` | New video source does not exist. |
| `LESSON_MAPPING_CONFLICT` | Update conflicts with current state. |

**Validation**

- `lessonMappingId` is required.
- `mappingStatus` must be approved.
- No raw source URL or path is accepted.

**Rate Limits**

- Per admin principal and site.

**Status Codes**

`200`, `400`, `401`, `403`, `404`, `409`, `422`, `429`, `500`

**JWT Requirements**

Admin JWT must include `lessons:write`.

**Swagger Example**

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

**Purpose**

Disables playback for a lesson mapping without deleting audit history.

**Method**

`POST`

**URL**

`/api/v1/lessons/mappings/{lessonMappingId}/disable`

**Headers**

| Header | Required |
| --- | --- |
| `Content-Type: application/json` | Yes |
| `Authorization: Bearer <admin-jwt>` | Yes |
| `X-Correlation-Id` | Recommended |

**Authentication**

Admin JWT with `lessons:write` scope.

**Request**

```json
{
  "reason": "content_retired"
}
```

**Response**

```json
{
  "lessonMappingId": "lm_123456",
  "mappingStatus": "Disabled",
  "updatedAt": "2026-07-05T12:30:00Z"
}
```

**Errors**

| Code | Meaning |
| --- | --- |
| `LESSON_MAPPING_NOT_FOUND` | Mapping does not exist. |
| `LESSON_MAPPING_ALREADY_DISABLED` | Mapping is already disabled. |

**Validation**

- `reason` must be safe text.

**Rate Limits**

- Per admin principal.

**Status Codes**

`200`, `400`, `401`, `403`, `404`, `409`, `429`, `500`

**JWT Requirements**

Admin JWT must include `lessons:write`.

**Swagger Example**

```json
{
  "summary": "Disable lesson mapping",
  "value": {
    "reason": "content_retired"
  }
}
```

## Health Endpoints

### Liveness

**Purpose**

Indicates whether the API process is running.

**Method**

`GET`

**URL**

`/api/v1/health/live`

**Headers**

| Header | Required |
| --- | --- |
| `Accept: application/json` | No |

**Authentication**

None.

**Request**

No body.

**Response**

```json
{
  "status": "Live",
  "checkedAt": "2026-07-05T12:00:00Z"
}
```

**Errors**

| Code | Meaning |
| --- | --- |
| `SERVICE_UNAVAILABLE` | API process cannot serve requests. |

**Validation**

None.

**Rate Limits**

- Per IP hash.
- Should allow load balancer probes.

**Status Codes**

`200`, `503`

**JWT Requirements**

None.

**Swagger Example**

```json
{
  "summary": "Liveness probe"
}
```

### Readiness

**Purpose**

Indicates whether required dependencies are ready.

**Method**

`GET`

**URL**

`/api/v1/health/ready`

**Headers**

| Header | Required |
| --- | --- |
| `Accept: application/json` | No |

**Authentication**

None or internal network policy, depending on deployment.

**Request**

No body.

**Response**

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

**Errors**

| Code | Meaning |
| --- | --- |
| `DEPENDENCY_UNAVAILABLE` | Required dependency is unavailable. |

**Validation**

None.

**Rate Limits**

- Per IP hash.
- Should allow load balancer probes.

**Status Codes**

`200`, `503`

**JWT Requirements**

None.

**Swagger Example**

```json
{
  "summary": "Readiness probe"
}
```

## Admin Endpoints

### List Devices

**Purpose**

Returns devices for support, investigation, and policy operations.

**Method**

`GET`

**URL**

`/api/v1/admin/devices`

**Headers**

| Header | Required |
| --- | --- |
| `Accept: application/json` | Yes |
| `Authorization: Bearer <admin-jwt>` | Yes |
| `X-Correlation-Id` | Recommended |

**Authentication**

Admin JWT with `devices:read` scope.

**Request**

Query parameters:

| Parameter | Purpose |
| --- | --- |
| `userId` | Optional filter. |
| `trustStatus` | Optional filter. |
| `playerVersion` | Optional filter. |
| `page` | Pagination page. |
| `pageSize` | Pagination size. |

**Response**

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

**Errors**

| Code | Meaning |
| --- | --- |
| `ADMIN_SCOPE_REQUIRED` | Missing required admin scope. |
| `DEVICE_FILTER_INVALID` | Query filters are invalid. |

**Validation**

- `pageSize` must be bounded.
- Filter values must be approved enums or valid IDs.

**Rate Limits**

- Per admin principal and IP hash.

**Status Codes**

`200`, `400`, `401`, `403`, `429`, `500`

**JWT Requirements**

Admin JWT must include `devices:read`.

**Swagger Example**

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

**Purpose**

Changes device trust state for security operations.

**Method**

`POST`

**URL**

`/api/v1/admin/devices/{deviceId}/trust`

**Headers**

| Header | Required |
| --- | --- |
| `Content-Type: application/json` | Yes |
| `Authorization: Bearer <admin-jwt>` | Yes |
| `X-Correlation-Id` | Recommended |

**Authentication**

Admin JWT with `devices:write` scope.

**Request**

```json
{
  "trustStatus": "Blocked",
  "reason": "suspicious_replay_activity"
}
```

**Response**

```json
{
  "deviceId": "dev_123456",
  "trustStatus": "Blocked",
  "updatedAt": "2026-07-05T12:00:00Z"
}
```

**Errors**

| Code | Meaning |
| --- | --- |
| `DEVICE_NOT_FOUND` | Device does not exist. |
| `DEVICE_TRUST_INVALID` | Trust status is invalid. |
| `DEVICE_TRUST_CONFLICT` | Device state conflict. |

**Validation**

- `trustStatus` must be approved.
- `reason` must be safe text.

**Rate Limits**

- Per admin principal.

**Status Codes**

`200`, `400`, `401`, `403`, `404`, `409`, `429`, `500`

**JWT Requirements**

Admin JWT must include `devices:write`.

**Swagger Example**

```json
{
  "summary": "Block a device",
  "value": {
    "trustStatus": "Blocked",
    "reason": "suspicious_replay_activity"
  }
}
```

### Manage Player Version

**Purpose**

Creates or updates Desktop Player version compatibility policy.

**Method**

`PUT`

**URL**

`/api/v1/admin/player-versions/{versionNumber}`

**Headers**

| Header | Required |
| --- | --- |
| `Content-Type: application/json` | Yes |
| `Authorization: Bearer <admin-jwt>` | Yes |
| `X-Correlation-Id` | Recommended |

**Authentication**

Admin JWT with `versions:write` scope.

**Request**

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

**Response**

```json
{
  "versionNumber": "1.0.0",
  "platform": "Windows",
  "isSupported": true,
  "updatedAt": "2026-07-05T12:00:00Z"
}
```

**Errors**

| Code | Meaning |
| --- | --- |
| `VERSION_POLICY_INVALID` | Policy is invalid. |
| `ADMIN_SCOPE_REQUIRED` | Missing version write scope. |

**Validation**

- `versionNumber`, `platform`, and `releaseChannel` must be valid.
- Unsupported versions may require `forceUpdateRequired`.

**Rate Limits**

- Per admin principal.

**Status Codes**

`200`, `201`, `400`, `401`, `403`, `422`, `429`, `500`

**JWT Requirements**

Admin JWT must include `versions:write`.

**Swagger Example**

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

## Plugin Endpoints

### Register Plugin Site

**Purpose**

Registers or verifies a WordPress site using the SecureEdu Connector plugin.

**Method**

`POST`

**URL**

`/api/v1/plugin/sites/register`

**Headers**

| Header | Required |
| --- | --- |
| `Content-Type: application/json` | Yes |
| `X-SecureEdu-Key-Id` | Conditional |
| `X-SecureEdu-Key` | Conditional |
| `X-Correlation-Id` | Recommended |

**Authentication**

Bootstrap registration credential, existing API key, or admin-approved registration workflow.

**Request**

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

**Response**

```json
{
  "siteKey": "wp-site-001",
  "registrationStatus": "Registered",
  "apiKeyPublicId": "key_public_123",
  "apiKeySecret": "<shown-once-secret>"
}
```

**Errors**

| Code | Meaning |
| --- | --- |
| `PLUGIN_VERSION_UNSUPPORTED` | Plugin version cannot register. |
| `SITE_ALREADY_REGISTERED` | Site key is already registered. |
| `REGISTRATION_FORBIDDEN` | Registration is not allowed. |

**Validation**

- `siteKey`, `siteUrl`, and `pluginVersion` are required.
- `siteUrl` must be HTTPS in production.
- Registration response must not include video source data.

**Rate Limits**

- Per site key, IP hash, and registration credential.

**Status Codes**

`200`, `201`, `400`, `401`, `403`, `409`, `422`, `429`, `500`

**JWT Requirements**

None unless the registration workflow is admin-authorized.

**Swagger Example**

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

**Purpose**

Allows the SecureEdu Connector to check whether its current runtime versions are supported.

**Method**

`POST`

**URL**

`/api/v1/plugin/compatibility`

**Headers**

| Header | Required |
| --- | --- |
| `Content-Type: application/json` | Yes |
| `X-SecureEdu-Key-Id` | Yes |
| `X-SecureEdu-Key` | Yes |
| `X-Correlation-Id` | Recommended |

**Authentication**

API key with `plugin:read` scope.

**Request**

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

**Response**

```json
{
  "isSupported": true,
  "isDeprecated": false,
  "forceUpdateRequired": false,
  "minimumSupportedVersion": "1.0.0",
  "message": "Plugin version is supported."
}
```

**Errors**

| Code | Meaning |
| --- | --- |
| `PLUGIN_API_KEY_INVALID` | API key invalid. |
| `PLUGIN_VERSION_BLOCKED` | Version is blocked. |

**Validation**

- Version fields must be valid semantic or approved version strings.

**Rate Limits**

- Per API key, site, and IP hash.

**Status Codes**

`200`, `400`, `401`, `403`, `429`, `500`

**JWT Requirements**

None.

**Swagger Example**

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

## Configuration Endpoints

### Get Runtime Configuration

**Purpose**

Returns safe runtime configuration for a plugin, player, or admin client. Sensitive values are never returned.

**Method**

`GET`

**URL**

`/api/v1/configuration/runtime`

**Headers**

| Header | Required |
| --- | --- |
| `Accept: application/json` | Yes |
| `Authorization: Bearer <jwt>` or API key | Yes |
| `X-Correlation-Id` | Recommended |

**Authentication**

API key or bearer JWT with `configuration:read` scope.

**Request**

Query parameters:

| Parameter | Purpose |
| --- | --- |
| `siteKey` | Optional site scope. |
| `clientType` | `wordpress-plugin`, `desktop-player`, or `admin`. |

**Response**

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

**Errors**

| Code | Meaning |
| --- | --- |
| `CONFIGURATION_FORBIDDEN` | Caller lacks scope. |
| `CONFIGURATION_SCOPE_INVALID` | Requested scope is invalid. |

**Validation**

- `clientType` must be approved.
- Sensitive settings must be omitted or represented as secret references only.

**Rate Limits**

- Per client, site, and IP hash.

**Status Codes**

`200`, `400`, `401`, `403`, `429`, `500`

**JWT Requirements**

Bearer JWT must include configuration read scope when used.

**Swagger Example**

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

**Purpose**

Creates or updates API-managed configuration.

**Method**

`PUT`

**URL**

`/api/v1/configuration/{scope}/{configKey}`

**Headers**

| Header | Required |
| --- | --- |
| `Content-Type: application/json` | Yes |
| `Authorization: Bearer <admin-jwt>` | Yes |
| `X-Correlation-Id` | Recommended |

**Authentication**

Admin JWT with `configuration:write` scope.

**Request**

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

**Response**

```json
{
  "configurationId": "cfg_123456",
  "scope": "Playback",
  "configKey": "PlaybackTokenTtlSeconds",
  "isActive": true,
  "updatedAt": "2026-07-05T12:00:00Z"
}
```

**Errors**

| Code | Meaning |
| --- | --- |
| `CONFIGURATION_INVALID` | Value failed validation. |
| `CONFIGURATION_FORBIDDEN` | Caller lacks write permission. |
| `CONFIGURATION_SECRET_REQUIRED` | Sensitive value must use approved secret handling. |

**Validation**

- `scope` and `configKey` must be approved.
- Sensitive values must not be returned in responses.
- Production-insecure settings must be rejected.

**Rate Limits**

- Per admin principal.

**Status Codes**

`200`, `201`, `400`, `401`, `403`, `422`, `429`, `500`

**JWT Requirements**

Admin JWT must include `configuration:write`.

**Swagger Example**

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

## Logs Endpoints

### Search Audit Logs

**Purpose**

Searches safe audit log records for authorized admin users.

**Method**

`GET`

**URL**

`/api/v1/logs/audit`

**Headers**

| Header | Required |
| --- | --- |
| `Accept: application/json` | Yes |
| `Authorization: Bearer <admin-jwt>` | Yes |
| `X-Correlation-Id` | Recommended |

**Authentication**

Admin JWT with `logs:read` scope.

**Request**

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

**Response**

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

**Errors**

| Code | Meaning |
| --- | --- |
| `LOG_QUERY_INVALID` | Query filters are invalid. |
| `LOG_ACCESS_FORBIDDEN` | Caller lacks log access. |

**Validation**

- Date range must be bounded.
- `pageSize` must be bounded.
- Response must not include secrets, raw tokens, Authorization headers, or real video URLs.

**Rate Limits**

- Per admin principal and IP hash.

**Status Codes**

`200`, `400`, `401`, `403`, `429`, `500`

**JWT Requirements**

Admin JWT must include `logs:read`.

**Swagger Example**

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

**Purpose**

Searches failed request records for diagnostics and security investigation.

**Method**

`GET`

**URL**

`/api/v1/logs/failed-requests`

**Headers**

| Header | Required |
| --- | --- |
| `Accept: application/json` | Yes |
| `Authorization: Bearer <admin-jwt>` | Yes |
| `X-Correlation-Id` | Recommended |

**Authentication**

Admin JWT with `logs:read` scope.

**Request**

Query parameters:

| Parameter | Purpose |
| --- | --- |
| `failureCode` | Optional failure code. |
| `statusCode` | Optional HTTP status. |
| `from` | Start timestamp. |
| `to` | End timestamp. |
| `page` | Pagination page. |
| `pageSize` | Pagination size. |

**Response**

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

**Errors**

| Code | Meaning |
| --- | --- |
| `FAILED_REQUEST_QUERY_INVALID` | Query filters are invalid. |
| `LOG_ACCESS_FORBIDDEN` | Caller lacks log access. |

**Validation**

- Date range must be bounded.
- Response must not include request secrets or raw token values.

**Rate Limits**

- Per admin principal and IP hash.

**Status Codes**

`200`, `400`, `401`, `403`, `429`, `500`

**JWT Requirements**

Admin JWT must include `logs:read`.

**Swagger Example**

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

**Purpose**

Searches security events such as replay attempts, blocked devices, rate-limit abuse, and suspicious activity.

**Method**

`GET`

**URL**

`/api/v1/logs/security-events`

**Headers**

| Header | Required |
| --- | --- |
| `Accept: application/json` | Yes |
| `Authorization: Bearer <admin-jwt>` | Yes |
| `X-Correlation-Id` | Recommended |

**Authentication**

Admin JWT with `security-events:read` scope.

**Request**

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

**Response**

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

**Errors**

| Code | Meaning |
| --- | --- |
| `SECURITY_EVENT_QUERY_INVALID` | Query filters are invalid. |
| `SECURITY_EVENT_ACCESS_FORBIDDEN` | Caller lacks access. |

**Validation**

- Date range must be bounded.
- Severity and status must be approved values.
- Response must contain sanitized metadata only.

**Rate Limits**

- Per admin principal and IP hash.

**Status Codes**

`200`, `400`, `401`, `403`, `429`, `500`

**JWT Requirements**

Admin JWT must include `security-events:read`.

**Swagger Example**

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

## Endpoint Security Matrix

| Area | Endpoint Pattern | Authentication | Primary Scope |
| --- | --- | --- | --- |
| Authentication | `/api/v1/auth/playback-token` | API key | `playback:issue` |
| Authentication | `/api/v1/auth/refresh` | Refresh token | Optional runtime renewal |
| Authentication | `/api/v1/auth/revoke` | Bearer/admin | `token:revoke` |
| Playback | `/api/v1/playback/*` | Bearer JWT | Playback/session scopes |
| Lessons | `/api/v1/lessons/*` | Admin/API key | `lessons:read/write` |
| Health | `/api/v1/health/*` | None/internal | Probe access |
| Admin | `/api/v1/admin/*` | Admin JWT | Resource-specific admin scopes |
| Plugin | `/api/v1/plugin/*` | API key/bootstrap | Plugin scopes |
| Configuration | `/api/v1/configuration/*` | JWT/API key | `configuration:read/write` |
| Logs | `/api/v1/logs/*` | Admin JWT | `logs:read` or `security-events:read` |

## Non-Exposure Contract

No endpoint may return:

- Real video URLs.
- MP4 paths.
- Upload paths.
- Tutor LMS storage paths.
- Attachment URLs.
- CDN URLs.
- Provider source references.
- Raw JWT values except the initial token issuance response.
- Refresh token hashes.
- API key hashes.
- Authorization headers.

The only allowed Desktop Player launch format remains:

```text
secureedu://play?token=JWT
```
