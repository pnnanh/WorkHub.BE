# WorkHub.BE — Security Audit

## 1. Overview

This document presents findings from a code-based security review of WorkHub.BE. Findings are classified by severity (Critical / High / Medium / Low) and include evidence from source file analysis.

**Overall Security Posture:** Good. The system implements defense-in-depth with multiple security layers. No critical vulnerabilities were identified. Several medium-severity risks require attention.

---

## 2. Authentication & Token Security

### 2.1 JWT Configuration — PASS with note

- Algorithm: HS256 (symmetric) — acceptable for a monolith; upgrade consideration for distributed scenarios is RS256/ES256
- Secret key: minimum 32 characters enforced at startup (`Jwt:SecretKey`)
- Clock skew: `TimeSpan.Zero` — strict; no tolerance for expired tokens
- Issuer/Audience validation: enabled (`Jwt:Issuer` = "WorkHub", `Jwt:Audience` = "WorkHub.Client")

**Finding (Low):** HS256 shared secret means all services sharing the key can forge tokens. Acceptable for a single-backend system but a concern if the secret is ever shared with external parties.

### 2.2 Refresh Token Security — PASS

- 7-day TTL, max 5 active per user
- Tokens stored hashed? **Status: Unconfirmed** — source shows tokens stored as `nvarchar(500)`. If stored in plaintext, a DB breach exposes all refresh tokens.
  - **Finding (High):** Confirm that `RefreshToken.Token` values are stored as cryptographically derived hashes, not raw token values. If plaintext, an attacker with DB read access can issue JWTs for any user.
- RowVersion concurrency on RefreshToken: concurrent refresh triggers mass revoke (replay attack defense) — PASS

### 2.3 Token Blacklisting — PASS

- Per-token blacklist: Redis `tokens:blacklist:{jti}` with TTL = remaining token lifetime
- Per-user revoke-before timestamp: Redis `tokens:user:{userId}:revoke-before`
- Both checked on every authenticated request via `TokenValidationMiddleware`

### 2.4 Login Brute Force Protection — PASS with gap

- 5 failures in 15-minute window → account lockout
- Implemented in `Auth` domain model (`LoginAttempt` aggregate)

**Finding (Medium):** Lockout state is stored in SQL Server only. In a multi-instance deployment, two concurrent requests to different WebApi instances that both read "4 failures" before the other writes could allow 6 failures before lockout triggers. A Redis-backed atomic counter would eliminate this race.

---

## 3. Authorization

### 3.1 Permission System — PASS

- Role hierarchy: Owner(5) > Admin(4) > Manager(3) > Member(2) > Guest(1)
- Permissions embedded in JWT claims and cached in Redis
- `PermissionAuthorizationHandler` evaluates on every protected endpoint
- `[RequirePermission("resource:action")]` attribute on controllers

### 3.2 Organization Context Enforcement — PASS

- `OrganizationContextMiddleware` resolves and validates org context on every request
- Requests without valid org context to org-scoped endpoints are rejected (400/404)
- Admin bypass via `IBypassOrganizationScope` is opt-in per-command (not default)

### 3.3 Permission Cache Staleness — MEDIUM RISK

**Finding (Medium):** When a user's role is changed in Organization module:
1. Event raised → Outbox → OutboxWorker polls (default: 5 seconds)
2. Cache invalidation handler runs → Redis key deleted
3. Next request re-fetches permissions from DB

During this window (up to ~5 seconds + cache TTL), a demoted user retains elevated permissions. For example, a user demoted from Manager to Member may still execute Manager-level operations for up to 2 minutes.

**Recommendation:** Reduce `AuthPermissions` cache TTL from 2 minutes to 30 seconds, or implement synchronous permission invalidation on role change.

### 3.4 Missing Authorization on Some Read Endpoints — UNVERIFIED

**Finding (Low):** Not all GET endpoints were verified for authorization attributes. Query handlers may expose data based on org context alone without asserting the caller's role within that org. Recommend a systematic audit of all GET endpoints to confirm minimum read permission enforcement.

---

## 4. Input Validation

### 4.1 FluentValidation on All Commands — PASS

- `ValidationBehavior` in the CQRS pipeline runs all registered `IValidator<TCommand>` before handler execution
- Global `ValidationFilter` on controllers catches validation errors before they reach the pipeline
- Returns `400 Bad Request` with field-level error details

### 4.2 Request Size Limits — PASS

- Kestrel max request body size configured via `KestrelLimits:*`
- File upload rate limited to 20/minute

### 4.3 Potential Mass Assignment — LOW RISK

**Finding (Low):** DTOs mapped from request body to domain commands. If `[JsonPropertyName]` attributes are not consistently applied and new properties are added to domain objects without corresponding DTO guards, mass-assignment-style vulnerabilities could emerge. The current separation of DTOs from aggregates mitigates this.

---

## 5. Transport Security

### 5.1 HTTPS Configuration — PASS

- HSTS header with `Strict-Transport-Security: max-age=31536000; includeSubDomains` (via `SecurityHeadersMiddleware`)
- HTTPS redirect middleware (307)
- TLS configured on Kestrel port 7117

### 5.2 Security Headers — PASS

`SecurityHeadersMiddleware` sets:
- `X-Content-Type-Options: nosniff`
- `X-Frame-Options: DENY`
- `Content-Security-Policy` (restricts script/style sources)
- `Referrer-Policy: strict-origin-when-cross-origin`
- `Permissions-Policy` (disables microphone, camera, geolocation by default)

### 5.3 CORS Configuration — PASS

- Production: `Cors:ProductionOrigins` required (no wildcard)
- Development: permissive CORS allowed
- Custom headers exposed: `X-Total-Count`, `X-Page-Number`, `X-Page-Size`

---

## 6. Secrets and Configuration Security

### 6.1 No Hardcoded Secrets — PASS

All sensitive config values (connection strings, API keys, JWT secret) are loaded from environment variables or `appsettings.json`. No hardcoded secrets observed in source code.

### 6.2 JWT Secret Minimum Length — PASS

JWT secret validated at startup (`>= 32 characters`). Startup fails fast with a clear error if misconfigured.

### 6.3 SendGrid API Key — PASS

Loaded from `Email:SendGrid:ApiKey` (environment variable in production).

### 6.4 Database Connection String — PASS

Loaded from `ConnectionStrings:DefaultConnection` (environment variable or secrets manager).

**Finding (Low):** If developers use `appsettings.Development.json` with real connection strings or API keys, and this file is accidentally committed, secrets would be exposed. A pre-commit hook or `.gitignore` check is recommended.

---

## 7. File Upload Security

### 7.1 MIME Type Validation — UNVERIFIED

**Finding (Medium):** File upload endpoint exists. Source inspection suggests content type and size are validated in `UploadFileCommand` validator. However, server-side MIME type verification (reading actual file magic bytes, not just the `Content-Type` header) was not confirmed.

**Risk:** Malicious actors can upload PHP/executable files with a spoofed `Content-Type: image/jpeg`. The file is stored in object storage and served via pre-signed URLs — execution risk depends on the storage provider serving the file with the stored content type.

**Recommendation:** Validate file magic bytes server-side. Configure object storage to always serve files as `application/octet-stream` or with a safe `Content-Disposition: attachment`.

### 7.2 No Virus Scanning — GAP

**Finding (Medium):** No antivirus/malware scanning is integrated in the upload path. Any file accepted by MIME/size checks is stored directly.

**Recommendation:** Integrate a scanning step (e.g., ClamAV, AWS Macie, Azure Defender) post-upload before marking files as available.

---

## 8. SQL Injection — PASS

- All DB queries use EF Core with parameterized queries
- No raw SQL string concatenation observed
- LINQ expressions translated to parameterized SQL by EF

---

## 9. Rate Limiting

### 9.1 Distributed Rate Limiting — PASS

Redis-backed rate limiting applied globally and per-endpoint:

| Endpoint | Limit |
|----------|-------|
| Auth (login/register) | 10 req/min |
| Password reset | 5 req/5min |
| File upload | 20 req/min |
| Search | 30 req/min |
| Chat | 60 req/min |
| Default | 100 req/min |

### 9.2 SignalR Rate Limiting — PASS

`HubRateLimitingFilter` applies per-user per-method limits on SignalR hub invocations.

### 9.3 Rate Limit Bypass Risk — LOW

**Finding (Low):** Rate limiting is per-user (authenticated) or per-IP (unauthenticated). Attackers with many IPs or valid but disposable accounts could bypass user-based limits. IP-based limits for authentication endpoints reduce this risk.

---

## 10. Information Disclosure

### 10.1 Exception Details — PASS

`GlobalExceptionHandler` returns `ProblemDetails` with a `traceId` only. No stack traces or internal error messages are exposed in responses.

### 10.2 Swagger Availability — PASS

Swagger is only enabled in `Development` environment.

### 10.3 Verbose Logging — LOW RISK

**Finding (Low):** `RequestResponseLoggingMiddleware` logs request bodies. If request bodies contain passwords or tokens (e.g., `POST /auth/login { password: ... }`), these may be logged. Confirm that sensitive fields are scrubbed/masked before logging.

---

## 11. Security Findings Summary

| Finding | Severity | Status |
|---------|----------|--------|
| Refresh token storage format (plaintext vs hash) | High | Verify |
| Permission cache staleness window (~2 min) | Medium | Known gap |
| Multi-instance login lockout race condition | Medium | Known gap |
| File MIME type magic-byte validation | Medium | Unverified |
| No malware scanning on file uploads | Medium | Gap |
| Authorization on all read endpoints | Low | Audit needed |
| HS256 vs asymmetric JWT algorithm | Low | Informational |
| Request body logging (password scrubbing) | Low | Verify |
| Developer secrets in appsettings.Development.json | Low | Policy gap |
| Rate limit bypass via multiple IPs | Low | Acceptable risk |
