# WorkHub.BE — Authentication Architecture

## 1. Overview

WorkHub.BE uses **JWT Bearer (HS256)** for stateless authentication combined with a **refresh token rotation** scheme. The system supports per-token and per-user blacklisting, account-status enforcement, and organization-context-aware role resolution.

---

## 2. Token Configuration

| Parameter                 | Value / Config Key                                            |
| ------------------------- | ------------------------------------------------------------- |
| Algorithm                 | HS256                                                         |
| Issuer                    | `"WorkHub"` (from `Jwt:Issuer`)                               |
| Audience                  | `"WorkHub.Client"` (from `Jwt:Audience`)                      |
| Secret                    | `Jwt:SecretKey` (minimum 32 characters, validated at startup) |
| Access Token TTL          | `Jwt:ExpirationMinutes` (default: 15 minutes)                 |
| Clock Skew                | `TimeSpan.Zero` (no leeway — strict expiry)                   |
| Refresh Token TTL         | 7 days                                                        |
| Max Active Refresh Tokens | 5 per user (oldest revoked when exceeded)                     |

---

## 3. Registration Flow

```
POST /api/v1/auth/register
  → CreateUserCommand (Users module)
      ├─ Validates: email format, password strength (FluentValidation)
      ├─ Checks: email uniqueness (IUserIdentityIntegrationService)
      ├─ Creates: User aggregate (Status=Pending, PasswordHash=PBKDF2-SHA256-600k-iter)
      ├─ Saves: UsersDbContext
      ├─ Outbox: UserRegisteredDomainEvent → email verification email (via Notifications)
      └─ Returns: Result<UserId>
```

Password hashing:

- Algorithm: PBKDF2 + SHA-256
- Iterations: 600,000
- Salt: 16 bytes (cryptographic random)
- Key length: 32 bytes

---

## 4. Login Flow

```
POST /api/v1/auth/login
  ├─ Input: { email, password, rememberMe }
  │
  ├─ LoginAttemptRepository.GetRecentFailuresAsync(userId, 15min window)
  │   → If 5+ failures: return Result.Failure("Account locked")
  │
  ├─ IUserIdentityIntegrationService.AuthenticateAsync(email, password)
  │   → Users.Infrastructure: loads User, verifies PBKDF2 hash
  │   → Returns: Result<AuthenticatedUserDto>
  │
  ├─ On failure: LoginAttempt.RecordFailure() → save
  │
  ├─ On success:
  │   ├─ LoginAttempt.RecordSuccess() → reset counter
  │   ├─ IOrganizationMembershipIntegrationService.GetUserRolesAsync(userId)
  │   │   → Returns: Dictionary<OrgId, Role>
  │   ├─ JWT generation:
  │   │   Claims:
  │   │   ├─ sub = userId
  │   │   ├─ email = user email
  │   │   ├─ jti = new Guid (token ID for blacklisting)
  │   │   ├─ org_roles = serialized org→role map
  │   │   ├─ permissions = flattened permission list (from role hierarchy)
  │   │   └─ exp = now + ExpirationMinutes
  │   ├─ RefreshToken.Create(userId) → stored in auth.RefreshTokens
  │   └─ Returns: { accessToken, refreshToken, expiresIn }
```

---

## 5. Token Refresh Flow

```
POST /api/v1/auth/refresh
  ├─ Input: { refreshToken }
  │
  ├─ RefreshTokenRepository.GetByTokenAsync(refreshToken)
  │   → Not found: Result.Failure(NotFound)
  │
  ├─ RefreshToken validity checks:
  │   ├─ Is expired? (ExpiresAt < UtcNow)
  │   ├─ Is revoked? (RevokedAt != null)
  │   └─ RowVersion concurrency check (prevents replay of same refresh token)
  │
  ├─ On valid:
  │   ├─ Old token: RefreshToken.Revoke()
  │   ├─ Enforce max 5 active: if exceeded, revoke oldest
  │   ├─ New RefreshToken.Create(userId)
  │   ├─ Re-resolve org roles (roles may have changed since last login)
  │   ├─ Issue new JWT (new jti, fresh exp)
  │   └─ Returns: { accessToken, refreshToken, expiresIn }
  │
  └─ On concurrency conflict (RowVersion mismatch):
      └─ Treat as replay attack: revoke ALL user tokens
```

---

## 6. Logout and Token Revocation

```
POST /api/v1/auth/logout
  ├─ Revokes: specific RefreshToken by value
  ├─ Blacklists: JWT jti (Redis key: tokens:blacklist:{jti}, TTL = remaining JWT lifetime)
  └─ Returns: 204 No Content

POST /api/v1/auth/revoke-all
  ├─ Revokes: ALL active RefreshTokens for userId
  ├─ Sets: Redis key tokens:user:{userId}:revoke-before = UtcNow
  │   → Any JWT issued before this timestamp is treated as revoked
  └─ Returns: 204 No Content
```

**Password Change/Reset** also triggers user-level token revocation (`revoke-before` timestamp).

---

## 7. Token Validation Middleware

`TokenValidationMiddleware` runs **after** JWT authentication on every authenticated request:

```
1. Extract jti claim from ClaimsPrincipal
2. Check Redis: GET tokens:blacklist:{jti}
   → Exists: return 401 (token revoked)

3. Extract sub (userId) claim
4. Check Redis: GET tokens:user:{userId}:revoke-before
   → If key exists AND jwt.iat < revoke-before timestamp: return 401

5. Check user account status via IUserIdentityIntegrationService.IsUserActiveAsync(userId)
   → Result cached per-user (short TTL)
   → If Inactive or Suspended: return 401
```

---

## 8. Permission System

### 8.1 Role Hierarchy (numeric comparison)

```
Owner(5) → Admin(4) → Manager(3) → Member(2) → Guest(1)
```

Each role includes all permissions of roles below it.

### 8.2 Permission Format

`{resource}:{action}` — Examples:

- `task:create`, `task:delete`, `task:view`
- `team:manage-members`, `team:view`
- `organization:manage`, `organization:view`
- `meeting:create`, `chat:send-message`

### 8.3 Permission Resolution

1. At login: roles per org loaded → permissions calculated from role hierarchy
2. Embedded in JWT `permissions` claim
3. Cached in Redis (`auth:permissions:{userId}`, TTL: 2 min via `CacheKeys.AuthPermissions`)
4. `PermissionAuthorizationHandler` reads from cache or JWT claims on each request

### 8.4 Authorization in Code

```csharp
// Controller level
[RequirePermission("task:create")]
public async Task<IActionResult> CreateTask(...)

// Policy registered at startup (one policy per permission string)
builder.Services.AddAuthorization(opts =>
    opts.AddPolicy("task:create",
        p => p.Requirements.Add(new PermissionRequirement("task:create"))));
```

### 8.5 Cache Invalidation on Role Change

When `MemberRoleChangedDomainEvent` is raised in Organization module:

- Outbox captures event
- `MemberAddedInvalidatePermissionCacheHandler` or `MemberRemovedInvalidatePermissionCacheHandler` runs (OutboxWorker)
- Calls: `ICacheService.DeleteAsync(CacheKeys.AuthPermissions(userId))`

**Risk:** There is an async window (Outbox poll interval + cache TTL) during which stale permissions may be served.

---

## 9. Email Verification Flow

```
1. UserRegisteredDomainEvent raised during registration
2. Outbox → Notifications module → sends verification email
3. User clicks link: GET /api/v1/auth/verify-email?token={token}
4. Auth module: validates token, marks user Active via IUserIdentityIntegrationService.VerifyEmailAsync()
5. UserEmailVerifiedDomainEvent raised → User.Status updated to Active
```

---

## 10. Password Reset Flow

```
1. POST /api/v1/auth/forgot-password  { email }
   → Token generated (time-limited, single-use)
   → Stored in auth DB (hashed)
   → Email sent with reset link

2. POST /api/v1/auth/reset-password  { token, newPassword }
   → Token validated (expiry + hash match)
   → IUserIdentityIntegrationService.ResetPasswordAsync(userId, newPassword)
   → All active refresh tokens revoked
   → User-level JWT revocation timestamp set
   → Token consumed (single-use)
```

---

## 11. SignalR Authentication

SignalR clients pass the JWT via query parameter (WebSocket handshake):

```
wss://api.workhub.io/hubs/chat?access_token={jwt}
```

`JwtBearerEvents.OnMessageReceived` reads from `context.Request.Query["access_token"]` and assigns to `context.Token`. Full token validation middleware applies.

---

## 12. Security Controls Summary

| Control                      | Implementation                                                      |
| ---------------------------- | ------------------------------------------------------------------- |
| Short-lived access tokens    | 15-minute JWT TTL                                                   |
| Refresh token rotation       | Every refresh issues new token, revokes old                         |
| Replay attack prevention     | RowVersion on RefreshToken; concurrency conflict = mass revoke      |
| Login brute force protection | 5 failures in 15 min → lockout                                      |
| Token blacklisting           | Redis, per-token (jti) and per-user (revoke-before timestamp)       |
| Account status enforcement   | Active status checked on every request via middleware               |
| Permission staleness         | Async cache invalidation on role changes (known risk: ~2min window) |
| Password security            | PBKDF2-SHA256, 600k iterations, 16-byte salt                        |
| Transport security           | HSTS header, HTTPS redirect, TLS on Kestrel                         |
