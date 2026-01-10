# TEAMS MODULE - BUSINESS LOGIC REFERENCE

## Module Overview
**Purpose:** Team management within organizations  
**Schema:** `teams`  
**Aggregate Roots:** Team  
**Dependencies:** Organization, Users

---

## Domain Model

### Team Aggregate
- TeamId, OrganizationId, TeamName (unique per org), Description
- LeadId, Status (Active/Archived)
- Members: Collection of TeamMember (UserId, Role, JoinedAt)

**Business Rules:**
1. Team name unique per organization (not globally)
2. Creator or specified user becomes Lead
3. Lead must be organization member
4. Must have exactly one Lead
5. Cannot remove Lead (transfer first)

---

## Features (9 Endpoints)

### 1. Create Team
- **POST** `/api/v1/teams`
- Creator becomes Lead automatically
- Lead must be org member
- Event: `TeamCreatedDomainEvent`

### 2. Update Team
- **PUT** `/api/v1/teams/{id}`
- Lead or org admin only
- Name unique in organization
- Event: `TeamUpdatedDomainEvent`

### 3. Add Member
- **POST** `/api/v1/teams/{id}/members`
- User must be org member
- Lead only can add
- Event: `TeamMemberAddedDomainEvent`

### 4. Remove Member
- **DELETE** `/api/v1/teams/{id}/members/{userId}`
- Cannot remove Lead (must transfer first)
- Lead only can remove
- Event: `TeamMemberRemovedDomainEvent`

### 5. Transfer Lead
- **PUT** `/api/v1/teams/{id}/transfer-lead`
- Current lead or org admin only
- New lead must be team member
- Old lead becomes Member
- Event: `TeamLeadTransferredDomainEvent`

### 6. Archive Team
- **DELETE** `/api/v1/teams/{id}`
- Lead or org admin only
- Cascades: All tasks archived
- Event: `TeamArchivedDomainEvent`

### 7. Get Team Details
- **GET** `/api/v1/teams/{id}`
- Returns: Id, Name, Description, Lead, MemberCount, Status

### 8. List Teams
- **GET** `/api/v1/teams`
- Filter by OrganizationId
- Paginated results

### 9. Get Team Members
- **GET** `/api/v1/teams/{id}/members`
- Returns: UserId, UserName, Email, Role, JoinedAt
- Paginated

---

## Database Schema

```sql
teams.Teams (Id, OrganizationId, Name, Description, LeadId, Status, CreatedAt, UpdatedAt)
teams.TeamMembers (Id, TeamId, UserId, Role, JoinedAt)

INDEX IX_Teams_OrganizationId
INDEX IX_Teams_Name_OrgId UNIQUE
INDEX IX_TeamMembers_TeamId
INDEX IX_TeamMembers_UserId
```

---

## Authorization
- Create: Org members
- Update: Team lead or org admin
- Add/Remove Member: Team lead
- Transfer Lead: Current lead or org admin
- Archive: Team lead or org admin
- View: Team members

---

## Key Validations
- TeamName: Required, max 100 chars, unique per org
- Lead: Must be team member
- Members: Must be org members

---

## Integration
- Outgoing: TeamArchivedDomainEvent ? Tasks, Notifications
- Dependencies: Organization (membership check), Users

**Last Updated:** January 2026  
**Status:** Production Ready
