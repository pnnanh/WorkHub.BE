# USERS MODULE - BUSINESS LOGIC REFERENCE

## Module Overview
**Purpose:** User profile management and user-related operations  
**Schema:** `users`  
**Aggregate Roots:** User  
**Dependencies:** None (foundation module)

---

## Domain Model

### Aggregates

#### User
- **ID:** UserId (strongly-typed)
- **Properties:**
  - Email (Email value object, unique)
  - FirstName (string, max 100)
  - LastName (string, max 100)
  - PasswordHash (string, hashed)
  - Status (UserStatus enum)
  - Phone (PhoneNumber value object, optional)
  - Avatar (string URL, optional)
  - Bio (string, max 500, optional)
  - VerificationToken (string, optional)
  - VerificationTokenExpiresAt (DateTime?, optional)
  - ResetToken (string, optional)
  - ResetTokenExpiresAt (DateTime?, optional)
  - CreatedAt (DateTime)
  - UpdatedAt (DateTime?)

**Business Rules:**
1. Email must be unique across system
2. Only active users can perform actions
3. Users can update their own profile or admins can
4. Email cannot be changed after registration
5. Phone number must be valid format if provided

---

## Features Implemented

### 1. Get User Profile
**Query:** `GetUserProfileQuery`
**Endpoint:** `GET /api/v1/users/{id}`

**Input:**
- UserId (Guid, required)

**Business Rules:**
- User must exist
- User must be ACTIVE (not PENDING, INACTIVE, or SUSPENDED)
- Returns full user profile

**Output:** UserProfileDto
- Id, Email, FirstName, LastName, Status
- PhoneNumber, Avatar, Bio
- CreatedAt, UpdatedAt

**Domain Events:** None (read-only)

---

### 2. Update Profile
**Command:** `UpdateProfileCommand`
**Endpoint:** `PUT /api/v1/users/{id}/profile`

**Input:**
- UserId (Guid, required)
- FirstName (string, required, max 100)
- LastName (string, required, max 100)
- PhoneNumber (string, optional, valid format)
- Avatar (string URL, optional)
- Bio (string, optional, max 500)

**Business Rules:**
- User can only update their own profile OR admin can update any
- Email is immutable (cannot be changed)
- Phone number must match valid format if provided
- Bio limited to 500 characters
- FirstName and LastName required

**Output:** Result (success/failure)

**Domain Events:**
- `UserProfileUpdatedDomainEvent`

**Side Effects:**
- UpdatedAt timestamp updated

---

### 3. Deactivate User
**Command:** `DeactivateUserCommand`
**Endpoint:** `DELETE /api/v1/users/{id}`

**Input:**
- UserId (Guid, required)
- Reason (string, optional)

**Business Rules:**
- Admin can deactivate any user OR user can deactivate themselves
- User status changes to INACTIVE
- Soft delete (user data preserved)
- Cascades to organizations and teams (user removed as member)

**Output:** Result (success/failure)

**Domain Events:**
- `UserDeactivatedDomainEvent`

**Side Effects:**
- User removed from all organizations and teams
- User's active sessions invalidated
- Audit log entry created

---

### 4. Activate User
**Command:** `ActivateUserCommand`
**Endpoint:** `PUT /api/v1/users/{id}/activate`

**Input:**
- UserId (Guid, required)

**Business Rules:**
- Admin only (not self-service)
- User status must be INACTIVE
- User status changes to ACTIVE
- User can login and perform actions again

**Output:** Result (success/failure)

**Domain Events:**
- `UserActivatedDomainEvent`

**Security:**
- Requires admin role

---

### 5. List Users
**Query:** `ListUsersQuery`
**Endpoint:** `GET /api/v1/users`

**Input:**
- PageNumber (int, default 1)
- PageSize (int, default 20, max 100)
- SearchTerm (string, optional)
- StatusFilter (string, optional)

**Business Rules:**
- Pagination mandatory
- Search by FirstName, LastName, or Email
- Filter by user status
- Results sorted by CreatedAt descending
- Only returns basic user info (not sensitive data)

**Output:** PagedList<UserListItemDto>
- Id, Email, FirstName, LastName, Status, CreatedAt
- Pagination metadata

**Domain Events:** None (read-only)

**Performance:**
- Indexed on Email and Status
- Max 100 items per page

---

### 6. Get User By Email (Internal)
**Query:** `GetUserByEmailQuery`
**Endpoint:** Internal only (not exposed via API)

**Input:**
- Email (string, required)

**Business Rules:**
- Used by Auth module for login
- Returns user if exists
- No public API endpoint

**Output:** Result<UserDto>

**Domain Events:** None

**Usage:**
- Auth module calls this during login

---

## Security Considerations

### Authorization Rules
- **Get Profile:** User themselves OR Admin
- **Update Profile:** User themselves OR Admin
- **Deactivate:** User themselves OR Admin
- **Activate:** Admin only
- **List Users:** Authenticated users (basic info only)

### Data Protection
- Password hash never exposed via API
- Verification/Reset tokens never returned in DTOs
- Sensitive fields excluded from list queries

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

### Outgoing Events
- `UserProfileUpdatedDomainEvent` ? AuditLog
- `UserDeactivatedDomainEvent` ? Organization, Teams, Tasks, AuditLog
- `UserActivatedDomainEvent` ? Notifications, AuditLog

### Incoming Dependencies
- **Auth Module:** User entity, email uniqueness

---

## Validation Rules Summary

| Field | Rules |
|-------|-------|
| Email | Required, valid format, max 255 chars, unique, immutable |
| FirstName | Required, max 100 chars |
| LastName | Required, max 100 chars |
| PhoneNumber | Optional, valid format, max 20 chars |
| Avatar | Optional, URL format, max 500 chars |
| Bio | Optional, max 500 chars |
| Status | Must be valid UserStatus enum |

---

## Error Codes

| Code | Message | HTTP Status |
|------|---------|-------------|
| User.NotFound | User not found | 404 |
| User.EmailAlreadyExists | Email is already registered | 400 |
| User.InvalidPhoneNumber | Invalid phone number format | 400 |
| User.NotActive | User account is not active | 403 |
| User.Unauthorized | You don't have permission to perform this action | 403 |
| User.BioTooLong | Bio cannot exceed 500 characters | 400 |

---

## Testing Scenarios

### Happy Path
1. Get user profile ? Success
2. Update profile with valid data ? Success
3. List users with filters ? Paginated results
4. Admin activates inactive user ? Success

### Edge Cases
1. Get profile of non-existent user ? 404
2. Update profile with invalid phone ? Error
3. Non-admin tries to activate user ? 403
4. Deactivate user cascades to organizations ? Success
5. Search users with special characters ? Proper escaping

---

**Last Updated:** January 2026  
**Version:** 1.0.0  
**Status:** Production Ready
