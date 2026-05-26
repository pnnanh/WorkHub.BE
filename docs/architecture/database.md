# WorkHub.BE — Database Architecture

## 1. Overview

WorkHub.BE uses **SQL Server** (Azure SQL compatible) as its primary persistence store. The database is organized into **per-module schemas**, providing logical isolation while sharing a single physical database instance. Each module owns its schema exclusively; no module directly queries another module's tables.

---

## 2. Schema Ownership Map

| Schema | Owner Module | Tables |
|--------|-------------|--------|
| `auth` | Auth | LoginAttempts, RefreshTokens |
| `users` | Users | Users |
| `organization` | Organization | Organizations, OrganizationMembers, Invitations |
| `teams` | Teams | Teams, TeamMembers |
| `tasks` | Tasks | Tasks, TaskComments, ChecklistItems, TaskLabels, TaskDependencies |
| `calendar` | Calendar | CalendarEvents, CalendarParticipants |
| `meetings` | Meetings | Meetings, MeetingAttendees, AgendaItems, ActionItems |
| `chat` | Chat | ChatRooms, Messages, RoomMembers, MessageReactions |
| `notifications` | Notifications | Notifications |
| `filestorage` | FileStorage | StoredFiles |
| `auditlog` | AuditLog | AuditEntries |
| `outbox` | BuildingBlocks | OutboxMessages, ProcessedMessages (idempotency) |

---

## 3. Cross-Cutting DB Patterns

### 3.1 Base Entity Pattern

All entities inherit from `Entity<TId>`:

```csharp
class Entity<TId>
{
    TId Id
    bool IsDeleted          // soft delete
    DateTime? DeletedAt
}
```

Aggregates additionally have:
```csharp
class AggregateRoot<TId> : Entity<TId>
{
    byte[] RowVersion       // SQL Server rowversion — optimistic concurrency
    List<IDomainEvent> _domainEvents  // collected during state changes
}
```

### 3.2 EF Core Context Architecture

- **`WriteDbContextBase`** — full tracking, explicit transaction support, used by command handlers
- **`ReadOnlyDbContextBase`** — `AsNoTracking()` enforced, throws if `SaveChanges` called, used by query handlers

### 3.3 Multi-Tenancy (Organization Filter)

`OrganizationFilterAuditInterceptor` applies global EF query filters:
- All entities with an `OrgId` column automatically filter by the current `IOrganizationContext.OrganizationId`
- Admin bypass: queries that implement `IBypassOrganizationScope` skip the filter

### 3.4 Soft Delete

All entities have `IsDeleted` / `DeletedAt` columns. EF global query filters exclude soft-deleted rows by default.

### 3.5 Optimistic Concurrency

All aggregate roots have `RowVersion` (SQL Server rowversion `timestamp` type). EF Core is configured to use it as the concurrency token. Concurrent updates fail with `DbUpdateConcurrencyException`.

---

## 4. Schema Definitions (Key Tables)

### 4.1 Auth Schema

```sql
-- auth.LoginAttempts
CREATE TABLE auth.LoginAttempts (
    Id           uniqueidentifier PRIMARY KEY,
    UserId       uniqueidentifier NOT NULL,
    CreatedAt    datetime2 NOT NULL,
    IsSuccessful bit NOT NULL
)

-- auth.RefreshTokens
CREATE TABLE auth.RefreshTokens (
    Id           uniqueidentifier PRIMARY KEY,
    UserId       uniqueidentifier NOT NULL,
    Token        nvarchar(500) NOT NULL UNIQUE,
    ExpiresAt    datetime2 NOT NULL,
    RevokedAt    datetime2 NULL,
    CreatedAt    datetime2 NOT NULL,
    RowVersion   rowversion NOT NULL,
    IsDeleted    bit NOT NULL DEFAULT 0,
    DeletedAt    datetime2 NULL
)
```

### 4.2 Users Schema

```sql
-- users.Users
CREATE TABLE users.Users (
    Id           uniqueidentifier PRIMARY KEY,
    Email_Value  nvarchar(256) NOT NULL UNIQUE,  -- EF owned type
    DisplayName  nvarchar(200) NOT NULL,
    AvatarUrl    nvarchar(500) NULL,
    Status       int NOT NULL,                   -- 0=Pending,1=Active,2=Inactive,3=Suspended
    PasswordHash nvarchar(500) NOT NULL,
    IsDeleted    bit NOT NULL DEFAULT 0,
    DeletedAt    datetime2 NULL,
    RowVersion   rowversion NOT NULL
)
```

### 4.3 Organization Schema

```sql
-- organization.Organizations
CREATE TABLE organization.Organizations (
    Id           uniqueidentifier PRIMARY KEY,
    Name         nvarchar(200) NOT NULL,
    Slug         nvarchar(100) NOT NULL UNIQUE,
    AvatarUrl    nvarchar(500) NULL,
    IsArchived   bit NOT NULL DEFAULT 0,
    RowVersion   rowversion NOT NULL,
    IsDeleted    bit NOT NULL DEFAULT 0,
    DeletedAt    datetime2 NULL
)

-- organization.OrganizationMembers
CREATE TABLE organization.OrganizationMembers (
    Id             uniqueidentifier PRIMARY KEY,
    OrganizationId uniqueidentifier NOT NULL REFERENCES organization.Organizations(Id),
    UserId         uniqueidentifier NOT NULL,
    Role           int NOT NULL,
    JoinedAt       datetime2 NOT NULL,
    RowVersion     rowversion NOT NULL,
    UNIQUE (OrganizationId, UserId)
)

-- organization.Invitations
CREATE TABLE organization.Invitations (
    Id             uniqueidentifier PRIMARY KEY,
    OrganizationId uniqueidentifier NOT NULL,
    InvitedEmail   nvarchar(256) NOT NULL,
    Token          nvarchar(500) NOT NULL UNIQUE,
    ExpiresAt      datetime2 NOT NULL,
    Status         int NOT NULL  -- 0=Pending,1=Accepted,2=Declined,3=Cancelled
)
```

### 4.4 Teams Schema

```sql
-- teams.Teams
CREATE TABLE teams.Teams (
    Id           uniqueidentifier PRIMARY KEY,
    OrgId        uniqueidentifier NOT NULL,
    Name         nvarchar(200) NOT NULL,
    Description  nvarchar(1000) NULL,
    LeadUserId   uniqueidentifier NULL,
    IsArchived   bit NOT NULL DEFAULT 0,
    RowVersion   rowversion NOT NULL,
    IsDeleted    bit NOT NULL DEFAULT 0,
    DeletedAt    datetime2 NULL
)

-- teams.TeamMembers  (TeamId_FK = shadow FK property naming convention)
CREATE TABLE teams.TeamMembers (
    Id           uniqueidentifier PRIMARY KEY,
    TeamId_FK    uniqueidentifier NOT NULL REFERENCES teams.Teams(Id),
    UserId       uniqueidentifier NOT NULL,
    JoinedAt     datetime2 NOT NULL,
    UNIQUE (TeamId_FK, UserId)
)
```

### 4.5 Tasks Schema

```sql
-- tasks.Tasks
CREATE TABLE tasks.Tasks (
    Id             uniqueidentifier PRIMARY KEY,
    OrgId          uniqueidentifier NOT NULL,
    Title          nvarchar(500) NOT NULL,
    Description    nvarchar(max) NULL,
    Status         int NOT NULL,
    Priority       int NOT NULL,
    DueDate        datetime2 NULL,
    IsOverdue      bit NOT NULL DEFAULT 0,
    AssignedUserId uniqueidentifier NULL,
    TeamId         uniqueidentifier NULL,
    RowVersion     rowversion NOT NULL,
    IsDeleted      bit NOT NULL DEFAULT 0,
    DeletedAt      datetime2 NULL
)

-- tasks.TaskComments
CREATE TABLE tasks.TaskComments (
    Id       uniqueidentifier PRIMARY KEY,
    TaskId   uniqueidentifier NOT NULL,
    AuthorId uniqueidentifier NOT NULL,
    Content  nvarchar(max) NOT NULL,
    CreatedAt datetime2 NOT NULL,
    EditedAt  datetime2 NULL
)

-- tasks.ChecklistItems
CREATE TABLE tasks.ChecklistItems (
    Id          uniqueidentifier PRIMARY KEY,
    TaskId      uniqueidentifier NOT NULL,
    Title       nvarchar(500) NOT NULL,
    IsCompleted bit NOT NULL DEFAULT 0,
    Order       int NOT NULL
)

-- tasks.TaskLabels
CREATE TABLE tasks.TaskLabels (
    Id     uniqueidentifier PRIMARY KEY,
    TaskId uniqueidentifier NOT NULL,
    Name   nvarchar(100) NOT NULL,
    Color  nvarchar(20) NOT NULL
)

-- tasks.TaskDependencies
CREATE TABLE tasks.TaskDependencies (
    TaskId         uniqueidentifier NOT NULL,
    DependsOnTaskId uniqueidentifier NOT NULL,
    PRIMARY KEY (TaskId, DependsOnTaskId)
)
```

### 4.6 Chat Schema

```sql
-- chat.ChatRooms
CREATE TABLE chat.ChatRooms (
    Id              uniqueidentifier PRIMARY KEY,
    OrgId           uniqueidentifier NOT NULL,
    Name            nvarchar(200) NULL,
    Type            int NOT NULL,  -- 0=Direct,1=Group
    CreatedByUserId uniqueidentifier NOT NULL,
    RowVersion      rowversion NOT NULL,
    IsDeleted       bit NOT NULL DEFAULT 0,
    DeletedAt       datetime2 NULL
)

-- chat.Messages
CREATE TABLE chat.Messages (
    Id             uniqueidentifier PRIMARY KEY,
    RoomId         uniqueidentifier NOT NULL,
    AuthorId       uniqueidentifier NOT NULL,
    Content        nvarchar(max) NOT NULL,
    SequenceNumber bigint NOT NULL,  -- unique per room (from Redis INCR)
    ClientMessageId uniqueidentifier NOT NULL UNIQUE,  -- idempotency
    EditedAt       datetime2 NULL,
    DeletedAt      datetime2 NULL,
    UNIQUE (RoomId, SequenceNumber)
)

-- chat.RoomMembers
CREATE TABLE chat.RoomMembers (
    Id                    uniqueidentifier PRIMARY KEY,
    RoomId                uniqueidentifier NOT NULL,
    UserId                uniqueidentifier NOT NULL,
    Role                  int NOT NULL,  -- 0=Member,1=Admin,2=Owner
    JoinedAt              datetime2 NOT NULL,
    LastReadSequenceNumber bigint NOT NULL DEFAULT 0,
    UNIQUE (RoomId, UserId)
)

-- chat.MessageReactions
CREATE TABLE chat.MessageReactions (
    Id           uniqueidentifier PRIMARY KEY,
    MessageId    uniqueidentifier NOT NULL,
    UserId       uniqueidentifier NOT NULL,
    ReactionType nvarchar(50) NOT NULL,
    UNIQUE (MessageId, UserId, ReactionType)
)
```

### 4.7 Outbox Schema

```sql
-- outbox.OutboxMessages
CREATE TABLE outbox.OutboxMessages (
    Id           uniqueidentifier PRIMARY KEY,
    OccurredOn   datetime2 NOT NULL,
    Type         nvarchar(500) NOT NULL,
    Content      nvarchar(max) NOT NULL,  -- JSON
    ProcessedAt  datetime2 NULL,
    Error        nvarchar(max) NULL,
    Priority     int NOT NULL DEFAULT 0,
    RetryCount   int NOT NULL DEFAULT 0
)
CREATE INDEX IX_OutboxMessages_ProcessedAt ON outbox.OutboxMessages (ProcessedAt) 
    WHERE ProcessedAt IS NULL;

-- outbox.ProcessedMessages (idempotency store)
CREATE TABLE outbox.ProcessedMessages (
    Id          uniqueidentifier PRIMARY KEY,  -- message ID
    HandlerType nvarchar(500) NOT NULL,
    ProcessedAt datetime2 NOT NULL,
    PRIMARY KEY (Id, HandlerType)
)
```

---

## 5. Read vs Write Context Split

All modules have two EF Core contexts:

| Context | Base Class | Used By | Key Properties |
|---------|-----------|---------|---------------|
| `<Module>WriteDbContext` | `WriteDbContextBase` | Command Handlers, Repositories | Change tracking ON, explicit transactions, interceptors attached |
| `<Module>ReadDbContext` | `ReadOnlyDbContextBase` | Query Handlers, Read Stores | `AsNoTracking()`, throws on SaveChanges |

Read contexts optionally use a **read replica connection** when `ReadReplica:Enabled = true`.

---

## 6. Indexing Assumptions (Inferred)

Based on common query patterns and UNIQUE constraints observed:

| Table | Index | Reason |
|-------|-------|--------|
| `auth.RefreshTokens` | UNIQUE(Token) | Token lookup |
| `auth.LoginAttempts` | IX(UserId, CreatedAt) | Lockout window queries |
| `users.Users` | UNIQUE(Email_Value) | Login by email |
| `organization.OrganizationMembers` | UNIQUE(OrgId, UserId) | Membership checks |
| `teams.TeamMembers` | UNIQUE(TeamId, UserId) | Membership checks |
| `tasks.Tasks` | IX(OrgId, AssignedUserId, Status) | Task list queries |
| `tasks.Tasks` | IX(OrgId, DueDate, IsOverdue) | Overdue job queries |
| `chat.Messages` | UNIQUE(RoomId, SequenceNumber) | Ordered message retrieval |
| `chat.Messages` | UNIQUE(ClientMessageId) | Idempotency checks |
| `chat.RoomMembers` | UNIQUE(RoomId, UserId) | Membership checks |
| `outbox.OutboxMessages` | IX(ProcessedAt) FILTERED (NULL) | Pending message poll |
| `notifications.Notifications` | IX(UserId, IsRead, CreatedAt) | Notification list queries |

---

## 7. Transaction Patterns

### 7.1 Atomic Command + Outbox
```
BEGIN TRANSACTION
  INSERT INTO tasks.Tasks (...)
  INSERT INTO outbox.OutboxMessages (...)  ← domain events captured atomically
COMMIT
```

### 7.2 Read-Modify-Write with Optimistic Concurrency
```
SELECT * FROM tasks.Tasks WHERE Id = @id  -- loads RowVersion
-- ... domain logic ...
UPDATE tasks.Tasks SET ..., WHERE Id = @id AND RowVersion = @originalRowVersion
-- If 0 rows affected: DbUpdateConcurrencyException → 409 Conflict
```

### 7.3 Explicit Transactions (when needed)
`WriteDbContextBase` exposes `BeginTransactionAsync()` for handlers that modify multiple aggregates.

---

## 8. Entity Relationship Summary (High Level)

```
Users ────────────────────────────────────────────────────────────────┐
  │ 1:N                                                                │
  ├──► OrganizationMembers ──N:1──► Organizations                    │
  │                                                                    │
  ├──► TeamMembers ──N:1──► Teams ──N:1──► Organizations             │
  │                                                                    │
  ├──► Tasks (AssignedTo) ──N:1──► Organizations                     │
  │      │                                                            │
  │      ├──► TaskComments                                            │
  │      ├──► ChecklistItems                                          │
  │      ├──► TaskLabels                                              │
  │      └──► TaskDependencies (self-referential)                     │
  │                                                                    │
  ├──► CalendarParticipants ──N:1──► CalendarEvents ──N:1──► Orgs    │
  │                                                                    │
  ├──► MeetingAttendees ──N:1──► Meetings ──N:1──► Organizations     │
  │      └──► AgendaItems, ActionItems                                │
  │                                                                    │
  ├──► RoomMembers ──N:1──► ChatRooms ──N:1──► Organizations        │
  │      └──► Messages ──1:N──► MessageReactions                     │
  │                                                                    │
  ├──► Notifications (per user)                                       │
  ├──► StoredFiles (uploaded by user)                                 │
  └──► RefreshTokens, LoginAttempts ◄──────────────────────────────────┘
```

**Note:** Cross-module FKs do not exist at the DB level. All references use `uniqueidentifier` (Guid) without FK constraints across schemas, maintaining module decoupling.
