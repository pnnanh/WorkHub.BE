# TEAMS MODULE - BUSINESS LOGIC REFERENCE

## Module Overview

**Purpose:** Team management within organizations  
**Schema:** `teams`  
**Aggregate Roots:** Team  
**Dependencies:** Organization module, Users module

---

## Domain Model

### Team Aggregate

- **ID:** TeamId (strongly-typed)
- **Properties:**
  - OrganizationId (Guid) - parent organization
  - Name (TeamName value object, unique per org)
  - Description (string, optional)
  - LeadId (Guid) - team leader
  - Status (TeamStatus: Active, Archived)
  - Members (collection of TeamMember entities)

**Business Rules:**

1. Team name unique per organization (not globally)
2. Creator or specified user becomes Lead
3. Lead must be organization member
4. Cannot remove Lead (must transfer first)
5. Only Lead or Org Admin can modify team
6. Archived teams cannot be modified

---

## Features

### 1. Create Team

**Endpoint:** `POST /api/v1/teams`

- OrganizationId, Name, Description, LeadId
- Lead automatically added as member
- Domain Event: `TeamCreatedDomainEvent`

### 2. Update Team

**Endpoint:** `PUT /api/v1/teams/{id}`

- Lead or Org Admin only
- Name unique per organization
- Cannot update archived team

### 3. Add Member

**Endpoint:** `POST /api/v1/teams/{id}/members`

- User must be org member
- Not already team member
- Lead or Org Admin only

### 4. Remove Member

**Endpoint:** `DELETE /api/v1/teams/{id}/members/{userId}`

- Cannot remove Lead
- Lead or Org Admin only
- Domain Event: `TeamMemberRemovedDomainEvent`

### 5. Transfer Lead

**Endpoint:** `PUT /api/v1/teams/{id}/lead`

- Current Lead or Org Admin only
- New Lead must be team member
- Old Lead becomes regular Member
- Domain Event: `TeamLeadTransferredDomainEvent`

### 6. Archive Team

**Endpoint:** `DELETE /api/v1/teams/{id}`

- Lead or Org Admin only
- Cascade: Archive all tasks
- Domain Event: `TeamArchivedDomainEvent`

### 7. Get Team Details

**Endpoint:** `GET /api/v1/teams/{id}`

- Team members only
- Include: member count, active tasks count

### 8. List Teams

**Endpoint:** `GET /api/v1/teams`

- Filter by OrganizationId
- Paginated (mandatory)
- Search by name

### 9. Get Team Members

**Endpoint:** `GET /api/v1/teams/{id}/members`

- Team members only
- Paginated
- Include user details (join with Users)

---

## Database Schema

```sql
CREATE TABLE teams.Teams (
    Id UNIQUEIDENTIFIER PRIMARY KEY,
    OrganizationId UNIQUEIDENTIFIER NOT NULL,
    Name NVARCHAR(100) NOT NULL,
    Description NVARCHAR(500) NULL,
    LeadId UNIQUEIDENTIFIER NOT NULL,
    Status NVARCHAR(20) NOT NULL,
    CreatedAt DATETIME2 NOT NULL,
    UpdatedAt DATETIME2 NULL,
    
    INDEX IX_Teams_OrganizationId (OrganizationId),
    INDEX IX_Teams_LeadId (LeadId),
    INDEX IX_Teams_Status (Status),
    UNIQUE (OrganizationId, Name)
);

CREATE TABLE teams.TeamMembers (
    Id UNIQUEIDENTIFIER PRIMARY KEY,
    TeamId UNIQUEIDENTIFIER NOT NULL,
    UserId UNIQUEIDENTIFIER NOT NULL,
    Role NVARCHAR(20) NOT NULL, -- Lead, Member
    JoinedAt DATETIME2 NOT NULL,
    
    FOREIGN KEY (TeamId) REFERENCES teams.Teams(Id) ON DELETE CASCADE,
    INDEX IX_TeamMembers_TeamId (TeamId),
    INDEX IX_TeamMembers_UserId (UserId),
    UNIQUE (TeamId, UserId)
);
```

---

## Enums

```csharp
public enum TeamMemberRole { Lead = 0, Member = 1 }
public enum TeamStatus { Active = 0, Archived = 1 }
```

---

## Integration Points

**Dependencies:**

- Organization: Validate org exists, user is org member
- Users: Validate user exists and active

**Outgoing Events:**

- `TeamCreatedDomainEvent` ? Notifications, AuditLog
- `TeamMemberAddedDomainEvent` ? Notifications, AuditLog
- `TeamMemberRemovedDomainEvent` ? Tasks (unassign), Notifications, AuditLog
- `TeamLeadTransferredDomainEvent` ? Notifications, AuditLog
- `TeamArchivedDomainEvent` ? Tasks (archive), Notifications, AuditLog

---

## Access Control

| Action | Lead | Org Admin | Member | Non-Member |
| ------ | ---- | --------- | ------ | ---------- |
| Create | ? | ? | ? | ? |
| Update | ? | ? | ? | ? |
| Add Member | ? | ? | ? | ? |
| Remove Member | ? | ? | ? | ? |
| Transfer Lead | ? | ? | ? | ? |
| Archive | ? | ? | ? | ? |
| View Details | ? | ? | ? | ? |

---

## Error Codes

- `Team.NotFound` (404)
- `Team.NameAlreadyExists` (400)
- `Team.Archived` (400)
- `Team.InsufficientPermissions` (403)
- `Team.MemberAlreadyExists` (400)
- `Team.MemberNotFound` (404)
- `Team.CannotRemoveLead` (400)
- `Team.NewLeadNotMember` (400)

---

**Last Updated:** February 2026  
**Status:** Production Ready
