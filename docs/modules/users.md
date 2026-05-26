# USERS MODULE - BUSINESS LOGIC REFERENCE

## Module Overview

**Purpose:** User profile management and administration  
**Schema:** `users`  
**Aggregate Roots:** User  
**Dependencies:** None (foundation module)

---

## Domain Model

### Aggregates

#### User

- **ID:** UserId (strongly-typed)
- **Properties:**
  - Email (Email value object from SharedKernel)
  - FirstName (string, max 100)
  - LastName (string, max 100)
  - PasswordHash (string, hashed)
  - Status (UserStatus enum: Pending, Active, Inactive, Suspended)
  - Phone (PhoneNumber value object from SharedKernel, optional)
  - Avatar (string URL, optional)
  - Bio (string, max 500, optional)
  - VerificationToken (string, optional)
  - VerificationTokenExpiresAt (DateTime?, 24h window)
  - ResetToken (string, optional)
  - ResetTokenExpiresAt (DateTime?, 1h window)
  - CreatedAt (DateTime)
  - UpdatedAt (DateTime?)

**Business Rules:**

1. Email must be unique across the system
2. User status controls access (only ACTIVE users can login)
3. Email is immutable after creation
4. VerificationToken expires after 24 hours
5. ResetToken expires after 1 hour
6. Password must be hashed (never stored plain)

---

## Features Implemented

### 1. Get User Profile

**Query:** `GetUserProfileQuery`
**Endpoint:** `GET /api/v1/users/{id}`

**Input:**

- UserId (Guid, from route)

**Business Rules:**

- User must exist
- Only ACTIVE users profiles are returned
- Returns full profile information

**Output:** UserProfileDto

- Id, Email, FirstName, LastName
- Status, PhoneNumber, Avatar, Bio
- CreatedAt, UpdatedAt

**Domain Events:** None (read operation)

**Access Control:**

- Any authenticated user can view profiles
- Admin can view all statuses

---

### 2. Update Profile

**Command:** `UpdateProfileCommand`
**Endpoint:** `PUT /api/v1/users/{id}/profile`

**Input:**

- UserId (Guid)
- FirstName (string, required)
- LastName (string, required)
- PhoneNumber (string, optional)
- Avatar (string URL, optional)
- Bio (string, optional)

**Business Rules:**

- Only user themselves or admin can update
- Email is immutable (cannot be changed)
- Phone number must be valid format if provided
- Bio max 500 characters
- FirstName/LastName max 100 characters each
- UpdatedAt timestamp is set

**Output:** Result (success/failure)

**Domain Events:**

- `UserProfileUpdatedDomainEvent`

**Validation:**

- FirstName: required, max 100 chars
- LastName: required, max 100 chars
- PhoneNumber: valid format (if provided)
- Avatar: valid URL (if provided)
- Bio: max 500 chars

---

### 3. Deactivate User

**Command:** `DeactivateUserCommand`
**Endpoint:** `DELETE /api/v1/users/{id}`

**Input:**

- UserId (Guid)
- Reason (string, optional)

**Business Rules:**

- Admin or user themselves can deactivate
- Status changes from ACTIVE ? INACTIVE
- Soft delete (user data retained)
- Cascade effects:
  - Remove from organizations
  - Remove from teams
  - Unassign from tasks
  - Cancel meetings
- All refresh tokens invalidated
- Cannot deactivate already inactive user

**Output:** Result (success/failure)

**Domain Events:**

- `UserDeactivatedDomainEvent`

**Side Effects:**

- Cross-module events trigger cleanup in:
  - Organization module
  - Teams module
  - Tasks module
  - Meetings module

---

### 4. Activate User

**Command:** `ActivateUserCommand`
**Endpoint:** `PUT /api/v1/users/{id}/activate`

**Input:**

- UserId (Guid)

**Business Rules:**

- Admin only operation
- Status changes from INACTIVE ? ACTIVE
- User must exist
- Cannot activate already active user

**Output:** Result (success/failure)

**Domain Events:**

- `UserActivatedDomainEvent`

**Access Control:**

- Admin role required

---

### 5. List Users (Paginated)

**Query:** `ListUsersQuery`
**Endpoint:** `GET /api/v1/users`

**Input (Query Parameters):**

- PageNumber (int, default 1)
- PageSize (int, default 20, max 100)
- SearchTerm (string, optional) - searches FirstName, LastName, Email
- StatusFilter (string, optional) - "Active", "Inactive", "Pending", "Suspended"

**Business Rules:**

- Pagination is mandatory (cannot retrieve all users)
- Default page size: 20
- Maximum page size: 100
- Search is case-insensitive
- Results ordered by CreatedAt descending

**Output:** PagedList`<UserListItemDto>`

- Items (list of users)
- PageNumber, PageSize
- TotalCount, TotalPages
- HasPreviousPage, HasNextPage

**UserListItemDto:**

- Id, Email, FirstName, LastName
- Status, CreatedAt

**Performance:**

- Indexed on: Email, Status
- Query optimization with pagination

---

### 6. Get User By Email (Internal)

**Query:** `GetUserByEmailQuery`
**Endpoint:** None (internal use only)

**Input:**

- Email (string)

**Business Rules:**

- Internal use for authentication
- Used by Auth module for login
- No HTTP endpoint exposed

**Output:** Result`<UserDto>`

**Usage:**

- Auth module: Login validation
- Auth module: Password reset

---

## Value Objects

### Email (from SharedKernel)

- **Properties:** Value (string)
- **Validation:**
  - Required
  - Valid email format
  - Max 255 characters
  - Lowercase normalized
- **Immutable:** Yes

### PhoneNumber (from SharedKernel)

- **Properties:** Value (string)
- **Validation:**
  - Optional
  - Valid phone format
  - Max 20 characters
- **Immutable:** Yes

---

## Enums

### UserStatus

```csharp
public enum UserStatus
{
    Pending = 0,    // Registered, not verified
    Active = 1,     // Email verified, can login
    Inactive = 2,   // Deactivated by user/admin
    Suspended = 3   // Suspended by admin (violation)
}
```

**Status Transitions:**

- Pending ? Active (email verification)
- Active ? Inactive (deactivation)
- Inactive ? Active (reactivation by admin)
- Active ? Suspended (admin action)
- Suspended ? Active (admin action)

---

## Database Schema

### Table: users.Users

```sql
CREATE TABLE users.Users (
    Id UNIQUEIDENTIFIER PRIMARY KEY,
    Email NVARCHAR(255) NOT NULL UNIQUE,
    FirstName NVARCHAR(100) NOT NULL,
    LastName NVARCHAR(100) NOT NULL,
    PasswordHash NVARCHAR(500) NOT NULL,
    Status NVARCHAR(20) NOT NULL,
    PhoneNumber NVARCHAR(20) NULL,
    Avatar NVARCHAR(500) NULL,
    Bio NVARCHAR(500) NULL,
    VerificationToken NVARCHAR(500) NULL,
    VerificationTokenExpiresAt DATETIME2 NULL,
    ResetToken NVARCHAR(500) NULL,
    ResetTokenExpiresAt DATETIME2 NULL,
    CreatedAt DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
    UpdatedAt DATETIME2 NULL,
    IsDeleted BIT NOT NULL DEFAULT 0,
    DeletedAt DATETIME2 NULL,
    
    INDEX IX_Users_Email (Email) UNIQUE,
    INDEX IX_Users_Status (Status),
    INDEX IX_Users_VerificationToken (VerificationToken),
    INDEX IX_Users_ResetToken (ResetToken)
);
```

---

## Integration Points

### Incoming Dependencies

- **Auth Module:**
  - Creates users during registration
  - Updates verification/reset tokens
  - Validates credentials

### Outgoing Events

- `UserProfileUpdatedDomainEvent` ? AuditLog, Notifications
- `UserDeactivatedDomainEvent` ? Organization, Teams, Tasks, Meetings, AuditLog
- `UserActivatedDomainEvent` ? Notifications, AuditLog

### Cross-Module Usage

- **Organization:** Validates user exists and is active before adding to org
- **Teams:** Validates user exists and is active before adding to team
- **Tasks:** Validates user exists for assignment
- **Meetings:** Validates user exists for attendee

---

## Validation Rules Summary

| Field | Rules |
| ------- | ------- |
| Email | Required, valid format, max 255 chars, unique, immutable |
| FirstName | Required, max 100 chars |
| LastName | Required, max 100 chars |
| PasswordHash | Required, max 500 chars, hashed only |
| Status | Required, valid enum value |
| PhoneNumber | Optional, valid format, max 20 chars |
| Avatar | Optional, valid URL, max 500 chars |
| Bio | Optional, max 500 chars |
| VerificationToken | System-generated, 24h expiry |
| ResetToken | System-generated, 1h expiry |

---

## Error Codes

| Code | Message | HTTP Status |
| ------ | --------- | ------------- |
| User.NotFound | User not found | 404 |
| User.EmailAlreadyExists | Email is already registered | 400 |
| User.InvalidStatus | Invalid user status | 400 |
| User.AlreadyActive | User is already active | 400 |
| User.AlreadyInactive | User is already inactive | 400 |
| User.Forbidden | Insufficient permissions | 403 |
| User.InvalidPhone | Invalid phone number format | 400 |

---

## Security Considerations

### Password Security

- Passwords never stored in Users module
- Only PasswordHash stored (from Auth module)
- BCrypt hashing with salt
- Hash verification only in Auth module

### Access Control

- Profile updates: Self or Admin only
- Deactivation: Self or Admin only
- Activation: Admin only
- List users: Authenticated users only
- Profile view: Authenticated users only

### Data Privacy

- Soft delete preserves data for audit
- Email is PII (handle with care)
- Phone number is PII (optional)
- Avatar URLs may be public

---

## Testing Scenarios

### Happy Path

1. Create user ? Update profile ? View profile
2. Create user ? Deactivate ? Activate ? View profile
3. List users with filters ? Pagination working

### Edge Cases

1. Update profile with invalid phone ? Error
2. Deactivate already inactive user ? Error
3. Activate with non-admin user ? Forbidden
4. Search users with special characters ? Sanitized results
5. Page size exceeding max ? Capped at 100

### Concurrent Operations

1. Two users updating same profile ? Last write wins (optimistic concurrency)
2. Deactivation while user is logging in ? Login fails

---

## Performance Considerations

### Indexes

- Email (unique) - for login/search
- Status - for filtering active users
- VerificationToken - for email verification
- ResetToken - for password reset

### Query Optimization

- Pagination prevents full table scans
- Search uses indexed columns (Email, FirstName, LastName)
- Status filter uses indexed column

### Caching Strategy (Future)

```yaml
Key: "user:profile:{userId}"
TTL: 15 minutes
Invalidate on: Update, Deactivate, Activate
```

---

**Last Updated:** February 2026  
**Version:** 1.0.0  
**Status:** Production Ready
