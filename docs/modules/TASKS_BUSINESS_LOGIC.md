# TASKS MODULE - BUSINESS LOGIC REFERENCE

## Module Overview
**Purpose:** Task/work item management and tracking  
**Schema:** `tasks`  
**Aggregate Roots:** Task  
**Dependencies:** Teams module, Users module, Organization module

---

## Domain Model

### Task Aggregate
- **ID:** TaskId (strongly-typed)
- **Properties:**
  - OrganizationId, TeamId (optional - personal tasks)
  - Title (TaskTitle value object, max 200)
  - Description (string, max 5000, optional)
  - Status (TaskStatus enum)
  - Priority (TaskPriority enum)
  - CreatorId, AssigneeId (Guid)
  - DueDate (DateTime?, optional)
  - CompletedAt (DateTime?, set when Done)
  - Comments (collection of TaskComment entities)

**Business Rules:**
1. DueDate cannot be in past (for incomplete tasks)
2. Assignee must be team member (if TeamId set)
3. Status workflow: TODO ? IN_PROGRESS ? IN_REVIEW ? DONE
4. Can cancel from any status (except Done)
5. CompletedAt set automatically when status = Done

---

## Features

### 1. Create Task
**Endpoint:** `POST /api/v1/tasks`
- OrganizationId, TeamId?, Title, Description?, Priority, DueDate?
- Default Status: TODO
- Creator initially assigned
- Event: `TaskCreatedDomainEvent`

### 2. Update Task
**Endpoint:** `PUT /api/v1/tasks/{id}`
- Creator or Assignee only
- Cannot update cancelled/completed tasks
- Title, Description, Priority, DueDate
- Event: `TaskUpdatedDomainEvent`

### 3. Assign Task
**Endpoint:** `PUT /api/v1/tasks/{id}/assign`
- Team member only (if team task)
- Cannot assign cancelled/completed
- Event: `TaskAssignedDomainEvent`

### 4. Change Status
**Endpoint:** `PUT /api/v1/tasks/{id}/status`
- Valid workflow transitions
- Auto-set CompletedAt when Done
- Event: `TaskStatusChangedDomainEvent`

### 5. Complete Task
**Endpoint:** `POST /api/v1/tasks/{id}/complete`
- Shortcut for status = Done
- Sets CompletedAt timestamp
- Event: `TaskCompletedDomainEvent`

### 6. Add Comment
**Endpoint:** `POST /api/v1/tasks/{id}/comments`
- Team members only
- Content: 1-2000 chars
- Event: `TaskCommentAddedDomainEvent`

### 7. Cancel Task
**Endpoint:** `POST /api/v1/tasks/{id}/cancel`
- Cannot cancel completed
- Status ? CANCELLED
- Event: `TaskCancelledDomainEvent`

### 8. Get Task Details
**Endpoint:** `GET /api/v1/tasks/{id}`
- Team members only
- Include: Comments, ChecklistItems

### 9. List Tasks
**Endpoint:** `GET /api/v1/tasks`
- Filter: TeamId, AssigneeId, Status, Priority, DueDateRange
- Paginated
- Order: DueDate ASC, CreatedAt DESC

---

## Enums

```csharp
public enum TaskStatus 
{ 
    ToDo = 0, 
    InProgress = 1, 
    InReview = 2, 
    Done = 3, 
    Cancelled = 4 
}

public enum TaskPriority 
{ 
    Low = 0, 
    Medium = 1, 
    High = 2, 
    Urgent = 3 
}
```

---

## Database Schema

```sql
CREATE TABLE tasks.Tasks (
    Id UNIQUEIDENTIFIER PRIMARY KEY,
    OrganizationId UNIQUEIDENTIFIER NOT NULL,
    TeamId UNIQUEIDENTIFIER NULL,
    Title NVARCHAR(200) NOT NULL,
    Description NVARCHAR(5000) NULL,
    Status NVARCHAR(20) NOT NULL,
    Priority NVARCHAR(20) NOT NULL,
    CreatorId UNIQUEIDENTIFIER NOT NULL,
    AssigneeId UNIQUEIDENTIFIER NULL,
    DueDate DATETIME2 NULL,
    CompletedAt DATETIME2 NULL,
    CreatedAt DATETIME2 NOT NULL,
    UpdatedAt DATETIME2 NULL,
    
    INDEX IX_Tasks_TeamId (TeamId),
    INDEX IX_Tasks_AssigneeId (AssigneeId),
    INDEX IX_Tasks_Status (Status),
    INDEX IX_Tasks_Priority (Priority),
    INDEX IX_Tasks_DueDate (DueDate),
    INDEX IX_Tasks_OrganizationId (OrganizationId)
);

CREATE TABLE tasks.Comments (
    Id UNIQUEIDENTIFIER PRIMARY KEY,
    TaskId UNIQUEIDENTIFIER NOT NULL,
    UserId UNIQUEIDENTIFIER NOT NULL,
    Content NVARCHAR(2000) NOT NULL,
    CreatedAt DATETIME2 NOT NULL,
    UpdatedAt DATETIME2 NULL,
    IsDeleted BIT NOT NULL DEFAULT 0,
    
    FOREIGN KEY (TaskId) REFERENCES tasks.Tasks(Id) ON DELETE CASCADE,
    INDEX IX_Comments_TaskId (TaskId),
    INDEX IX_Comments_UserId (UserId)
);
```

---

## Integration Points

**Dependencies:**
- Teams: Validate team exists, user is member
- Users: Validate user exists and active
- Organization: Validate org exists

**Outgoing Events:**
- `TaskCreatedDomainEvent` ? Calendar (optional reminder), Notifications, AuditLog
- `TaskAssignedDomainEvent` ? Notifications, AuditLog
- `TaskStatusChangedDomainEvent` ? Notifications, AuditLog
- `TaskCompletedDomainEvent` ? Notifications, AuditLog
- `TaskCommentAddedDomainEvent` ? Notifications (mentions), AuditLog
- `TaskCancelledDomainEvent` ? Notifications, AuditLog

---

## Access Control

| Action | Creator | Assignee | Team Member | Non-Member |
|--------|---------|----------|-------------|------------|
| Create | ? | - | ? | ? |
| Update | ? | ? | ? | ? |
| Assign | ? | ? | ? | ? |
| Change Status | ? | ? | ? | ? |
| Add Comment | ? | ? | ? | ? |
| View | ? | ? | ? | ? |

---

## Error Codes

- `Task.NotFound` (404)
- `Task.Cancelled` (400)
- `Task.Completed` (400)
- `Task.DueDateInPast` (400)
- `Task.InvalidAssignee` (400)
- `Task.Forbidden` (403)
- `Task.InvalidStatusTransition` (400)

---

**Last Updated:** January 2026  
**Status:** Production Ready
