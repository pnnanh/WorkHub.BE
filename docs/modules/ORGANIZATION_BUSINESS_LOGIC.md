# ORGANIZATION MODULE - BUSINESS LOGIC REFERENCE

## Module Overview
**Purpose:** Company/organization structure and membership management  
**Schema:** `organization`  
**Aggregate Roots:** Organization  
**Dependencies:** Users module

---

## Domain Model

### Aggregates

#### Organization
- **ID:** OrganizationId (strongly-typed)
- **Properties:**
  - Name (OrganizationName value object, unique, max 100)
  - Description (string, optional)
  - Industry (string, optional)
  - LogoUrl (string URL, optional)
  - Status (OrganizationStatus enum: Active, Archived)
  - Members (collection of OrganizationMember)
  - CreatedAt (DateTime)
  - UpdatedAt (DateTime?)

**Child Entities:**
- **OrganizationMember:**
  - Id (Guid)
  - OrganizationId (Guid)
  - UserId (Guid)
  - Role (OrganizationMemberRole enum)
  - JoinedAt (DateTime)

**Business Rules:**
1. Organization name must be unique globally
2. Creator automatically becomes Owner
3. Must have at least one Owner
4. Cannot remove the last Owner
5. Only Owner/Admin can manage members
6. Owner only can archive organization

---

## Features Implemented

### 1. Create Organization
**Command:** `CreateOrganizationCommand`
**Endpoint:** `POST /api/v1/organizations`

**Input:**
- Name (string, required, max 100, unique)
- Description (string, optional)
- Industry (string, optional)
- LogoUrl (string URL, optional)

**Business Rules:**
- Name must be unique across all organizations
- Creator automatically becomes Owner
- Initial member count = 1 (creator)
- Status = Active by default

**Output:** OrganizationId (Guid)

**Domain Events:**
- `OrganizationCreatedDomainEvent`

**Side Effects:**
- Creator added as Owner member
- Audit log entry created

---

### 2. Update Organization
**Command:** `UpdateOrganizationCommand`
**Endpoint:** `PUT /api/v1/organizations/{id}`

**Input:**
- OrganizationId (Guid, required)
- Name (string, required, max 100)
- Description (string, optional)
- Industry (string, optional)
- LogoUrl (string URL, optional)

**Business Rules:**
- Owner or Admin only
- Name must be unique if changed
- Cannot update archived organization
- All fields except Status can be updated

**Output:** Result (success/failure)

**Domain Events:**
- `OrganizationUpdatedDomainEvent`

---

### 3. Get Organization Details
**Query:** `GetOrganizationDetailsQuery`
**Endpoint:** `GET /api/v1/organizations/{id}`

**Input:**
- OrganizationId (Guid, required)

**Business Rules:**
- User must be a member to view details
- Returns organization info + member count + teams count

**Output:** OrganizationDetailsDto
- Id, Name, Description, Industry, LogoUrl, Status
- MemberCount, TeamsCount (future)
- CreatedAt, UpdatedAt

**Domain Events:** None (read-only)

---

### 4. Add Member
**Command:** `AddMemberCommand`
**Endpoint:** `POST /api/v1/organizations/{id}/members`

**Input:**
- OrganizationId (Guid, required)
- UserId (Guid, required)
- Role (OrganizationMemberRole: Owner, Admin, Member)

**Business Rules:**
- Owner or Admin only can add members
- User must exist and be ACTIVE
- User cannot already be a member
- Valid roles: Owner, Admin, Member

**Output:** Result (success/failure)

**Domain Events:**
- `MemberAddedDomainEvent`

**Side Effects:**
- User added to organization
- Welcome notification sent
- Audit log entry created

---

### 5. Remove Member
**Command:** `RemoveMemberCommand`
**Endpoint:** `DELETE /api/v1/organizations/{id}/members/{userId}`

**Input:**
- OrganizationId (Guid, required)
- UserId (Guid, required)

**Business Rules:**
- Owner or Admin only can remove members
- Cannot remove Owner (must transfer ownership first)
- Cannot remove self if last Owner
- Cascades: User removed from all teams in organization

**Output:** Result (success/failure)

**Domain Events:**
- `MemberRemovedDomainEvent`

**Side Effects:**
- User removed from all teams
- User's tasks reassigned (future)
- Audit log entry created

---

### 6. Update Member Role
**Command:** `UpdateMemberRoleCommand`
**Endpoint:** `PUT /api/v1/organizations/{id}/members/{userId}/role`

**Input:**
- OrganizationId (Guid, required)
- UserId (Guid, required)
- NewRole (OrganizationMemberRole)

**Business Rules:**
- Owner or Admin only
- Cannot demote the last Owner
- Cannot change self if last Owner
- Valid role transitions enforced

**Output:** Result (success/failure)

**Domain Events:**
- `MemberRoleUpdatedDomainEvent`

**Side Effects:**
- Member's permissions updated
- Audit log entry created

---

### 7. List Members
**Query:** `ListMembersQuery`
**Endpoint:** `GET /api/v1/organizations/{id}/members`

**Input:**
- OrganizationId (Guid, required)
- PageNumber (int, default 1)
- PageSize (int, default 20, max 100)
- RoleFilter (OrganizationMemberRole, optional)

**Business Rules:**
- Members only can view member list
- Pagination mandatory
- Can filter by role

**Output:** PagedList<OrganizationMemberDto>
- UserId, UserName, Email, Role, JoinedAt
- Pagination metadata

**Domain Events:** None (read-only)

---

### 8. Archive Organization
**Command:** `ArchiveOrganizationCommand`
**Endpoint:** `DELETE /api/v1/organizations/{id}`

**Input:**
- OrganizationId (Guid, required)

**Business Rules:**
- Owner only
- Status changes to ARCHIVED
- Soft delete (data preserved)
- Cascades: All teams archived, all tasks archived

**Output:** Result (success/failure)

**Domain Events:**
- `OrganizationArchivedDomainEvent`

**Side Effects:**
- All teams in organization archived
- All tasks in teams archived
- Members notified
- Audit log entry created

---

### 9. List Organizations
**Query:** `ListOrganizationsQuery`
**Endpoint:** `GET /api/v1/organizations`

**Input:**
- UserId (from current user, implicit)
- PageNumber (int, default 1)
- PageSize (int, default 20, max 100)

**Business Rules:**
- Returns only organizations where user is a member
- Pagination mandatory
- Sorted by name

**Output:** PagedList<OrganizationListItemDto>
- Id, Name, Industry, LogoUrl, MemberCount, Status
- Pagination metadata

**Domain Events:** None (read-only)

---

## Security Considerations

### Authorization Rules
- **Create:** Authenticated users
- **Update:** Owner or Admin only
- **Get Details:** Members only
- **Add Member:** Owner or Admin only
- **Remove Member:** Owner or Admin only
- **Update Role:** Owner or Admin only
- **Archive:** Owner only
- **List:** Authenticated users (own organizations)

### Business Constraints
- Last Owner protection (cannot remove or demote)
- Cascade deletion on archive
- Member count tracking

---

## Database Schema

### Tables

#### organization.Organizations
```sql
CREATE TABLE organization.Organizations (
    Id UNIQUEIDENTIFIER PRIMARY KEY,
    Name NVARCHAR(100) NOT NULL UNIQUE,
    Description NVARCHAR(MAX) NULL,
    Industry NVARCHAR(100) NULL,
    LogoUrl NVARCHAR(500) NULL,
    Status NVARCHAR(20) NOT NULL,
    CreatedAt DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
    UpdatedAt DATETIME2 NULL,
    
    INDEX IX_Organizations_Name (Name) UNIQUE,
    INDEX IX_Organizations_Status (Status)
);
```

#### organization.OrganizationMembers
```sql
CREATE TABLE organization.OrganizationMembers (
    Id UNIQUEIDENTIFIER PRIMARY KEY,
    OrganizationId UNIQUEIDENTIFIER NOT NULL,
    UserId UNIQUEIDENTIFIER NOT NULL,
    Role NVARCHAR(20) NOT NULL,
    JoinedAt DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
    
    FOREIGN KEY (OrganizationId) REFERENCES organization.Organizations(Id) ON DELETE CASCADE,
    INDEX IX_OrganizationMembers_OrgId (OrganizationId),
    INDEX IX_OrganizationMembers_UserId (UserId),
    UNIQUE INDEX IX_OrganizationMembers_OrgUser (OrganizationId, UserId)
);
```

---

## Integration Points

### Outgoing Events
- `OrganizationCreatedDomainEvent` ? Notifications, AuditLog
- `MemberAddedDomainEvent` ? Notifications, AuditLog
- `MemberRemovedDomainEvent` ? Teams, AuditLog
- `OrganizationArchivedDomainEvent` ? Teams, Tasks, Notifications, AuditLog

### Dependencies
- **Users Module:** User existence validation

---

## Validation Rules Summary

| Field | Rules |
|-------|-------|
| Name | Required, max 100 chars, unique globally |
| Description | Optional, max 5000 chars |
| Industry | Optional, max 100 chars |
| LogoUrl | Optional, URL format, max 500 chars |
| Role | Must be Owner, Admin, or Member |

---

## Error Codes

| Code | Message | HTTP Status |
|------|---------|-------------|
| Organization.NotFound | Organization not found | 404 |
| Organization.NameAlreadyExists | Organization name already exists | 400 |
| Organization.Archived | Cannot perform action on archived organization | 400 |
| Organization.InsufficientPermissions | Only owners/admins can perform this action | 403 |
| Organization.MemberAlreadyExists | User is already a member | 400 |
| Organization.MemberNotFound | Member not found | 404 |
| Organization.LastOwner | Cannot remove or demote the last owner | 400 |

---

## Testing Scenarios

### Happy Path
1. Create organization ? Creator becomes Owner
2. Add members with different roles ? Success
3. Update organization details ? Success
4. Archive organization ? Cascades to teams

### Edge Cases
1. Create org with duplicate name ? Error
2. Remove last owner ? Error
3. Non-admin tries to add member ? 403
4. Archive organization ? All teams archived
5. Remove member cascades to teams ? Success

---

**Last Updated:** January 2026  
**Version:** 1.0.0  
**Status:** Production Ready
