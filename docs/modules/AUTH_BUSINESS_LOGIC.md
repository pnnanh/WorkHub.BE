# AUTH MODULE - BUSINESS LOGIC REFERENCE

## Module Overview

**Purpose:** User authentication, authorization, and token management  
**Schema:** `auth`  
**Aggregate Roots:** RefreshToken  
**Dependencies:** Users module

---

## Domain Model

### Aggregates

#### RefreshToken

- **ID:** RefreshTokenId (strongly-typed)
- **Properties:**
  - Token (string, unique, hashed)
  - UserId (Guid)
  - ExpiresAt (DateTime)
  - IsRevoked (bool)
  - CreatedAt (DateTime)
  - RevokedAt (DateTime?)

**Business Rules:**

1. Token must be unique
2. Token is valid if not expired and not revoked
3. Token can only be used once (rotation policy)
4. Expired tokens automatically become invalid
5. Max 5 active refresh tokens per user

---

## Features Implemented

### 1. Register User

**Command:** `RegisterCommand`
**Endpoint:** `POST /api/v1/auth/register`

**Input:**

- Email (required, unique, valid format)
- Password (required, min 8 chars, uppercase, lowercase, digit)
- FirstName (required)
- LastName (required)

**Business Rules:**

- Email must be unique across system
- Password strength: minimum 8 characters, at least 1 uppercase, 1 lowercase, 1 digit
- Initial user status = PENDING (requires email verification)
- Generate verification token (24h expiry)
- Hash password using BCrypt

**Output:** UserId (Guid)

**Domain Events:**

- `UserRegisteredDomainEvent`

**Side Effects:**

- Creates user in Users module
- Sends verification email

---

### 2. Login User

**Command:** `LoginCommand`
**Endpoint:** `POST /api/v1/auth/login`

**Input:**

- Email (required)
- Password (required)

**Business Rules:**

- User must exist
- User status must be ACTIVE (not PENDING, INACTIVE, or SUSPENDED)
- Password must match hash
- Max 5 failed login attempts (account locks for 15 minutes)
- Generate JWT access token (15 minutes expiry)
- Generate refresh token (7 days expiry)

**Output:**

- AccessToken (JWT)
- RefreshToken (string)
- ExpiresAt (DateTime)

**Domain Events:**

- `UserLoggedInDomainEvent`

**Security:**

- Failed login attempts are tracked
- Account locks after 5 consecutive failures
- Passwords are never logged or exposed

---

### 3. Refresh Token

**Command:** `RefreshTokenCommand`
**Endpoint:** `POST /api/v1/auth/refresh`

**Input:**

- RefreshToken (string)
- AccessToken (optional, extracted from bearer token)

**Business Rules:**

- Token must exist and be valid
- Token must not be expired
- Token must not be revoked
- Old token is revoked after use (one-time use policy)
- New access token issued (15 minutes)
- New refresh token issued (7 days)
- Token rotation enforced

**Output:**

- AccessToken (new JWT)
- RefreshToken (new token)
- ExpiresAt (DateTime)

**Domain Events:**

- `TokenRefreshedDomainEvent`

**Security:**

- Token rotation prevents replay attacks
- Old tokens immediately invalidated
- When access token is provided, it is revoked via token revocation service

---

### 4. Verify Email

**Command:** `VerifyEmailCommand`
**Endpoint:** `POST /api/v1/auth/verify-email`

**Input:**

- UserId (Guid)
- VerificationToken (string)

**Business Rules:**

- Token must match user's verification token
- Token must not be expired (24h window)
- User status must be PENDING
- User status changes to ACTIVE after verification

**Output:** Result (success/failure)

**Domain Events:**

- `EmailVerifiedDomainEvent`

**Side Effects:**

- User status updated in Users module

---

### 5. Change Password

**Command:** `ChangePasswordCommand`
**Endpoint:** `PUT /api/v1/auth/change-password`

**Input:**

- UserId (Guid)
- OldPassword (string)
- NewPassword (string)

**Business Rules:**

- User must be authenticated
- Old password must match current password hash
- New password must be different from old password
- New password must meet strength requirements
- All existing refresh tokens are revoked (force re-login)

**Output:** Result (success/failure)

**Domain Events:**

- `PasswordChangedDomainEvent`

**Security:**

- Requires current password verification
- Forces re-authentication on all devices

---

### 6. Logout

**Command:** `LogoutCommand`
**Endpoint:** `POST /api/v1/auth/logout`

**Input:**

- UserId (Guid)
- RefreshToken (string)
- AccessToken (optional, extracted from bearer token)

**Business Rules:**

- Revoke the specified refresh token
- Token added to blacklist (optional: Redis)
- Current session invalidated
- Access token is revoked when available

**Output:** Result (success/failure)

**Domain Events:**

- `UserLoggedOutDomainEvent`

---

### 7. Forgot Password

**Command:** `ForgotPasswordCommand`
**Endpoint:** `POST /api/v1/auth/forgot-password`

**Input:**

- Email (string)

**Business Rules:**

- User must exist with that email
- Generate password reset token (1 hour expiry)
- Send reset email with token
- No error message if email doesn't exist (security: prevent email enumeration)

**Output:** Result (always success for security)

**Domain Events:**

- `PasswordResetRequestedDomainEvent`

**Security:**

- Always returns success (prevents email enumeration)
- Token expires in 1 hour
- Token is single-use

---

### 8. Reset Password

**Command:** `ResetPasswordCommand`
**Endpoint:** `POST /api/v1/auth/reset-password`

**Input:**

- ResetToken (string)
- NewPassword (string)

**Business Rules:**

- Reset token must be valid
- Token must not be expired (1 hour)
- New password must meet strength requirements
- Token is invalidated after use
- All refresh tokens revoked

**Output:** Result (success/failure)

**Domain Events:**

- `PasswordResetDomainEvent`

**Security:**

- Token single-use only
- Forces re-login on all devices

---

## Security Considerations

### Password Security

- **Hashing:** BCrypt with salt
- **Strength Requirements:** Min 8 chars, uppercase, lowercase, digit
- **Never Stored Plain:** Passwords only stored as hashes
- **Rotation:** Change password invalidates all sessions

### Token Security

- **JWT Access Token:**
  - 15 minute expiry
  - Signed with HMAC-SHA256
  - Contains: UserId, Email, Roles (defaults to `Member` if role list is empty)
  - Stateless (not stored in DB)

- **Refresh Token:**
  - 7 day expiry
  - Cryptographically random
  - Stored in database (hashed)
  - One-time use (rotation)
  - Revoked on logout/password change

### Attack Prevention

- **Brute Force:** Account lock after 5 failed attempts
- **Token Replay:** Refresh token rotation
- **Email Enumeration:** Always return success on forgot password
- **XSS:** HTTPOnly cookies (if used)
- **CSRF:** Anti-forgery tokens (if using cookies)

---

## Database Schema

### Table: auth.RefreshTokens

```sql
CREATE TABLE auth.RefreshTokens (
    Id UNIQUEIDENTIFIER PRIMARY KEY,
    Token NVARCHAR(500) NOT NULL UNIQUE,
    UserId UNIQUEIDENTIFIER NOT NULL,
    ExpiresAt DATETIME2 NOT NULL,
    IsRevoked BIT NOT NULL DEFAULT 0,
    CreatedAt DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
    RevokedAt DATETIME2 NULL,
    
    INDEX IX_RefreshTokens_Token (Token),
    INDEX IX_RefreshTokens_UserId (UserId),
    INDEX IX_RefreshTokens_ExpiresAt (ExpiresAt)
);
```

---

## Integration Points

### Outgoing Events

- `UserRegisteredDomainEvent` ? Users, Notifications, AuditLog
- `UserLoggedInDomainEvent` ? AuditLog
- `EmailVerifiedDomainEvent` ? Users, Notifications
- `PasswordChangedDomainEvent` ? Notifications, AuditLog

### Dependencies

- **Users Module:** User entity, email uniqueness check
- **Infrastructure:** Email service, JWT token generator, password hasher

---

## Validation Rules Summary

| Field | Rules |
| ----- | ----- |
| Email | Required, valid format, max 255 chars, unique |
| Password | Required, min 8 chars, 1 uppercase, 1 lowercase, 1 digit |
| FirstName | Required, max 100 chars |
| LastName | Required, max 100 chars |
| RefreshToken | Required, valid format |
| VerificationToken | Required, not expired, matches user |
| ResetToken | Required, not expired, single-use |

---

## Error Codes

| Code | Message | HTTP Status |
| ---- | ------- | ----------- |
| Auth.EmailAlreadyExists | Email is already registered | 400 |
| Auth.InvalidCredentials | Invalid email or password | 401 |
| Auth.AccountLocked | Account is locked due to failed login attempts | 403 |
| Auth.AccountNotActive | Account is not active | 403 |
| Auth.InvalidToken | Token is invalid or expired | 401 |
| Auth.TokenExpired | Token has expired | 401 |
| Auth.PasswordTooWeak | Password does not meet requirements | 400 |
| Auth.SamePassword | New password must be different | 400 |

---

## Testing Scenarios

### Happy Path

1. Register ? Verify Email ? Login ? Refresh Token ? Logout
2. Register ? Verify Email ? Login ? Change Password ? Login
3. Register ? Forgot Password ? Reset Password ? Login

### Edge Cases

1. Register with existing email ? Error
2. Login with PENDING account ? Error
3. Login with wrong password 6 times ? Account locked
4. Use expired verification token ? Error
5. Use refresh token twice ? Second use fails
6. Change password with wrong old password ? Error

---

**Last Updated:** February 2026  
**Version:** 1.0.0  
**Status:** Production Ready
