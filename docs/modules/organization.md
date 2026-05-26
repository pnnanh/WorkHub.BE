# ORGANIZATION MODULE - BUSINESS LOGIC REFERENCE

## Module Overview

**Purpose:** Company/organization structure and member management  
**Schema:** `organization`  
**Aggregate Roots:** Organization  
**Dependencies:** Users module

---

## Domain Model

### Aggregates

#### Organization

- **ID:** OrganizationId (strongly-typed)
- **Properties:**
  - Name (OrganizationName value object, unique globally)
  - Description (string, optional)
  - Industry (string, optional)
  - LogoUrl (string URL, optional)
  - Status (OrganizationStatus enum: Active, Archived)
  - Members (collection of OrganizationMember child entities)
  - CreatedAt (DateTime)
  - UpdatedAt (DateTime?)

**Business Rules:**

1. Organization name must be globally unique
2. Creator automatically becomes Owner
3. At least one Owner must exist at all times
4. Cannot remove the last Owner
5. Only Owner can archive organization
6. Archived organizations cannot be modified

---

### Child Entities

#### OrganizationMember

- **ID:** Guid (entity ID)
- **Properties:**
  - OrganizationId (Guid)
  - UserId (Guid)
  - Role (OrganizationMemberRole enum)
  - JoinedAt (DateTime)

**Member Roles:**

- **Owner:** Full control, can archive, manage all members
- **Admin:** Can manage members (except Owner), update org
- **Member:** Read-only access, can view org details

---

## Features Implemented

### 1. Create Organization

**Command:** `CreateOrganizationCommand`
**Endpoint:** `POST /api/v1/organizations`

**Input:**

- Name (string, required)
- Description (string, optional)
- Industry (string, optional)
- LogoUrl (string URL, optional)

**Business Rules:**

- Name must be unique globally
- Name max 100 characters
- Creator automatically becomes Owner
- Initial member count = 1 (creator)
- Status = Active on creation

**Output:** OrganizationId (Guid)

**Domain Events:**

- `OrganizationCreatedDomainEvent`

**Side Effects:**

- Creator added as first member with Owner role
- Notification sent to creator (welcome)

**Validation:**

- Name: required, max 100 chars, unique
- Description: optional, max 500 chars
- Industry: optional, max 100 chars
- LogoUrl: optional, valid URL

---

### 2. Update Organization

**Command:** `UpdateOrganizationCommand`
**Endpoint:** `PUT /api/v1/organizations/{id}`

**Input:**

- OrganizationId (Guid)
- Name (string, required)
- Description (string, optional)
- Industry (string, optional)
- LogoUrl (string URL, optional)

**Business Rules:**

- Owner or Admin can update
- Name must be unique if changed
- Cannot update archived organization
- UpdatedAt timestamp is set

**Output:** Result (success/failure)

**Domain Events:**

- `OrganizationUpdatedDomainEvent`

**Access Control:**

- Owner: ? Can update
- Admin: ? Can update
- Member: ? Cannot update

---

### 3. Get Organization Details

**Query:** `GetOrganizationDetailsQuery`
**Endpoint:** `GET /api/v1/organizations/{id}`

**Input:**

- OrganizationId (Guid)

**Business Rules:**

- User must be member to view details
- Returns org info + counts (members, teams)
- Include creation date and status

**Output:** OrganizationDetailsDto

- Id, Name, Description, Industry, LogoUrl
- Status
- MemberCount (computed)
- CreatedAt, UpdatedAt

**Performance:**

- Member count calculated via query
- No sensitive data exposed

---

### 4. Add Member

**Command:** `AddMemberCommand`
**Endpoint:** `POST /api/v1/organizations/{id}/members`

**Input:**

- OrganizationId (Guid)
- UserId (Guid)
- Role (OrganizationMemberRole: Owner, Admin, Member)

**Business Rules:**

- Owner or Admin can add members
- User must exist and be ACTIVE
- User cannot already be a member
- Role must be valid (Owner, Admin, Member)
- Cannot add to archived organization

**Output:** Result (success/failure)

**Domain Events:**

- `MemberAddedDomainEvent`

**Side Effects:**

- Notification sent to new member
- AuditLog entry created

**Validation:**

- UserId: must exist in Users module
- UserId: must be ACTIVE status
- UserId: not already in organization
- Role: valid enum value

---

### 5. Remove Member

**Command:** `RemoveMemberCommand`
**Endpoint:** `DELETE /api/v1/organizations/{id}/members/{userId}`

**Input:**

- OrganizationId (Guid)
- UserId (Guid)

**Business Rules:**

- Owner or Admin can remove members
- Cannot remove the last Owner
- Cannot remove from archived organization
- Cascade: Remove user from all teams in this org
- Cascade: Unassign from all tasks in this org

**Output:** Result (success/failure)

**Domain Events:**

- `MemberRemovedDomainEvent`

**Side Effects:**

- Cross-module event triggers:
  - Teams: Remove from all teams
  - Tasks: Unassign from all tasks
- Notification sent to removed member
- AuditLog entry created

**Protection:**

- Cannot remove last Owner (business rule enforced)

---

### 6. Update Member Role

**Command:** `UpdateMemberRoleCommand`
**Endpoint:** `PUT /api/v1/organizations/{id}/members/{userId}/role`

**Input:**

- OrganizationId (Guid)
- UserId (Guid)
- NewRole (OrganizationMemberRole)

**Business Rules:**

- Only Owner can update roles
- Cannot demote the last Owner
- New role must be valid
- Cannot update role in archived organization
- Cannot change own role (prevents accidental self-demotion)

**Output:** Result (success/failure)

**Domain Events:**

- `MemberRoleUpdatedDomainEvent`

**Access Control:**

- Owner: ? Can update any role
- Admin: ? Cannot update roles
- Member: ? Cannot update roles

**Protection:**

- Last Owner check prevents orphaned organization

---

### 7. List Members (Paginated)

**Query:** `ListMembersQuery`
**Endpoint:** `GET /api/v1/organizations/{id}/members`

**Input:**

- OrganizationId (Guid)
- PageNumber (int, default 1)
- PageSize (int, default 20, max 100)
- RoleFilter (OrganizationMemberRole, optional)

**Business Rules:**

- User must be member to view members list
- Pagination mandatory
- Can filter by role (Owner, Admin, Member)
- Ordered by JoinedAt ascending

**Output:** `PagedList<OrganizationMemberDto>`

- UserId, UserName, Email
- Role, JoinedAt

**Performance:**

- Join with Users module for user details
- Indexed on Role for filtering

---

### 8. Archive Organization

**Command:** `ArchiveOrganizationCommand`
**Endpoint:** `DELETE /api/v1/organizations/{id}`

**Input:**

- OrganizationId (Guid)

**Business Rules:**

- Only Owner can archive
- Status changes to ARCHIVED
- Soft delete (data retained for audit)
- Cascade effects:
  - Archive all teams in org
  - Archive all tasks in teams
  - Cancel all meetings
- Cannot archive already archived org

**Output:** Result (success/failure)

**Domain Events:**

- `OrganizationArchivedDomainEvent`

**Side Effects:**

- Cross-module cascade:
  - Teams: Archive all teams
  - Tasks: Archive all tasks
  - Meetings: Cancel all meetings
- Notifications sent to all members
- AuditLog comprehensive entry

**Recovery:**

- No unarchive feature (permanent)
- Data retained for compliance

---

### 9. List Organizations (User's Orgs)

**Query:** `ListOrganizationsQuery`
**Endpoint:** `GET /api/v1/organizations`

**Input:**

- UserId (Guid, from authentication)
- PageNumber (int, default 1)
- PageSize (int, default 20)

**Business Rules:**

- Returns only organizations where user is a member
- Excludes archived organizations by default
- Ordered by Name ascending

**Output:** `PagedList<OrganizationListItemDto>`

- Id, Name, Description
- LogoUrl, Status
- MemberRole (user's role in this org)
- CreatedAt

**Performance:**

- Join with OrganizationMembers
- Filter by UserId
- Exclude Status = Archived

---

### 10. Transfer Ownership

**Command:** `TransferOwnershipCommand`
**Endpoint:** `PUT /api/v1/organizations/{id}/transfer-ownership`

**Input:**

- OrganizationId (Guid)
- NewOwnerId (Guid)

**Business Rules:**

- Current Owner only
- New owner must be existing member
- New owner role changes to Owner
- Current owner role changes to Admin
- Cannot transfer to self
- Cannot transfer if org is archived

**Output:** Result (success/failure)

**Domain Events:**

- `OwnershipTransferredDomainEvent`

**Side Effects:**

- Notification sent to new owner
- Notification sent to all admins
- AuditLog entry created

**Validation:**

- NewOwnerId must be active org member
- NewOwnerId cannot be current owner

---

## Value Objects

### OrganizationName

- **Properties:** Value (string)
- **Validation:**
  - Required
  - Max 100 characters
  - Globally unique
  - No special characters except hyphen, underscore
- **Immutable:** Yes (after creation, update creates new value object)

---

## Enums

### OrganizationMemberRole

```csharp
public enum OrganizationMemberRole
{
    Owner = 0,   // Full control
    Admin = 1,   // Manage members, update org
    Member = 2   // Read-only
}
```

### OrganizationStatus

```csharp
public enum OrganizationStatus
{
    Active = 0,
    Archived = 1
}
```

---

## Database Schema

### Table: organization.Organizations

```sql
CREATE TABLE organization.Organizations (
    Id UNIQUEIDENTIFIER PRIMARY KEY,
    Name NVARCHAR(100) NOT NULL UNIQUE,
    Description NVARCHAR(500) NULL,
    Industry NVARCHAR(100) NULL,
    LogoUrl NVARCHAR(500) NULL,
    Status NVARCHAR(20) NOT NULL,
    CreatedAt DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
    UpdatedAt DATETIME2 NULL,
    
    INDEX IX_Organizations_Name (Name) UNIQUE,
    INDEX IX_Organizations_Status (Status)
);
```

### Table: organization.OrganizationMembers

```sql
CREATE TABLE organization.OrganizationMembers (
    Id UNIQUEIDENTIFIER PRIMARY KEY,
    OrganizationId UNIQUEIDENTIFIER NOT NULL,
    UserId UNIQUEIDENTIFIER NOT NULL,
    Role NVARCHAR(20) NOT NULL,
    JoinedAt DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
    
    FOREIGN KEY (OrganizationId) REFERENCES organization.Organizations(Id) ON DELETE CASCADE,
    INDEX IX_OrganizationMembers_OrganizationId (OrganizationId),
    INDEX IX_OrganizationMembers_UserId (UserId),
    INDEX IX_OrganizationMembers_Role (Role),
    UNIQUE (OrganizationId, UserId)
);
```

---

## Integration Points

### Dependencies

- **Users Module:** Validates user exists and is ACTIVE

### Outgoing Events

- `OrganizationCreatedDomainEvent` ? Notifications, AuditLog
- `MemberAddedDomainEvent` ? Notifications, AuditLog
- `MemberRemovedDomainEvent` ? Teams, Tasks, Notifications, AuditLog
- `MemberRoleUpdatedDomainEvent` ? Notifications, AuditLog
- `OrganizationUpdatedDomainEvent` ? AuditLog
- `OrganizationArchivedDomainEvent` ? Teams, Tasks, Meetings, Notifications, AuditLog

### Consumed By

- **Teams Module:** Validates organization exists before team creation
- **Tasks Module:** Validates organization for task creation

---

## Validation Rules Summary

| Field | Rules |
| ------- | ------- |
| Name | Required, max 100 chars, globally unique, alphanumeric + hyphen/underscore |
| Description | Optional, max 500 chars |
| Industry | Optional, max 100 chars |
| LogoUrl | Optional, valid URL, max 500 chars |
| Role | Required, valid enum (Owner/Admin/Member) |
| UserId | Required, must exist in Users module, must be ACTIVE |

---

## Error Codes

| Code | Message | HTTP Status |
| ------ | --------- | ------------- |
| Organization.NotFound | Organization not found | 404 |
| Organization.NameAlreadyExists | Organization name already exists | 400 |
| Organization.Archived | Cannot modify archived organization | 400 |
| Organization.AlreadyArchived | Organization is already archived | 400 |
| Organization.InsufficientPermissions | Only owners/admins can perform this action | 403 |
| Organization.MemberAlreadyExists | User is already a member | 400 |
| Organization.MemberNotFound | Member not found | 404 |
| Organization.LastOwner | Cannot remove or demote the last owner | 400 |
| Organization.CannotRemoveSelf | Cannot remove yourself from organization | 400 |

---

## Security Considerations

### Access Control Matrix

| Action | Owner | Admin | Member | Non-Member |
| ------ | ----- | ----- | ------ | ---------- |
| Create Org | ? | ? | ? | ? |
| Update Org | ? | ? | ? | ? |
| View Details | ? | ? | ? | ? |
| Add Member | ? | ? | ? | ? |
| Remove Member | ? | ? | ? | ? |
| Update Role | ? | ? | ? | ? |
| Archive Org | ? | ? | ? | ? |
| List Members | ? | ? | ? | ? |

### Business Rule Protection

- Last Owner protection prevents orphaned organizations
- Cascade delete ensures data consistency
- Archived state is immutable

---

## Testing Scenarios

### Happy Path

1. Create org ? Add members ? Update roles ? Archive
2. Create org ? Add admin ? Admin adds members
3. Create org ? Remove member ? Verify cascade to teams

### Edge Cases

1. Create org with duplicate name ? Error
2. Remove last owner ? Error
3. Archive org ? Verify teams/tasks archived
4. Add inactive user ? Error
5. Non-member tries to view ? Forbidden

### Concurrent Operations

1. Two owners archiving simultaneously ? One succeeds
2. Removing member while they're being added to team ? Consistent state

---

## Performance Considerations

### Indexes

- Name (unique) - for uniqueness check and search
- Status - for filtering active organizations
- OrganizationMembers.OrganizationId - for member queries
- OrganizationMembers.UserId - for user's organizations
- OrganizationMembers.Role - for role filtering

### Query Optimization

- Member count calculated efficiently
- Pagination prevents large result sets
- Composite index on (OrganizationId, UserId) for uniqueness

---

**Last Updated:** February 2026  
**Version:** 1.0.0  
**Status:** Production Ready
