# TASKS MODULE - BUSINESS LOGIC REFERENCE

## Module Overview

| Attribute | Value |
| --------- | ----- |
| **Purpose** | Task/work item management and tracking |
| **Schema** | `tasks` |
| **Aggregate Roots** | `TaskEntity` |
| **Dependencies** | Teams, Users, Organization modules |
| **API Base Path** | `/api/v1/tasks` |

---

## 📊 Domain Model

### Task Aggregate Root

The `TaskEntity` is the main aggregate root that manages task lifecycle, comments, and checklist items.

```text
┌─────────────────────────────────────────────────────────────┐
│                        TaskEntity                            │
├─────────────────────────────────────────────────────────────┤
│ + Id: Guid                                                  │
│ + OrganizationId: Guid                                      │
│ + TeamId: Guid? (null for personal tasks)                   │
│ + Title: string (max 200 chars)                             │
│ + Description: string? (max 5000 chars)                     │
│ + Status: TaskStatus                                        │
│ + Priority: TaskPriority                                    │
│ + CreatorId: Guid                                           │
│ + AssigneeId: Guid                                          │
│ + DueDate: DateTime?                                        │
│ + ReminderAt: DateTime?                                     │
│ + CompletedAt: DateTime?                                    │
│ + CreatedAt: DateTime                                       │
│ + UpdatedAt: DateTime?                                      │
├─────────────────────────────────────────────────────────────┤
│ + Comments: List<TaskComment>                               │
│ + ChecklistItems: List<ChecklistItem>                       │
├─────────────────────────────────────────────────────────────┤
│ + Create(...): Result<TaskEntity>                           │
│ + Update(...): Result                                       │
│ + AssignTo(userId): Result                                  │
│ + ChangeStatus(newStatus): Result                           │
│ + Complete(): Result                                        │
│ + Cancel(): Result                                          │
│ + SetReminder(dateTime): Result                             │
│ + AddComment(userId, content): Result<TaskComment>          │
│ + AddChecklistItem(description): Result<ChecklistItem>      │
└─────────────────────────────────────────────────────────────┘
```

### Properties Reference

| Property | Type | Constraints | Description |
| -------- | ---- | ----------- | ----------- |
| `Id` | `Guid` | Required | Unique identifier |
| `OrganizationId` | `Guid` | Required | Parent organization |
| `TeamId` | `Guid?` | Optional | Team (null = personal task) |
| `Title` | `string` | Required, max 200 | Task title |
| `Description` | `string?` | Max 5000 | Detailed description |
| `Status` | `TaskStatus` | Required | Current status |
| `Priority` | `TaskPriority` | Required | Priority level |
| `CreatorId` | `Guid` | Required | User who created the task |
| `AssigneeId` | `Guid` | Required | Currently assigned user |
| `DueDate` | `DateTime?` | Must be future | Task deadline |
| `ReminderAt` | `DateTime?` | Before DueDate | Reminder notification time |
| `CompletedAt` | `DateTime?` | Auto-set | When task was completed |

### Status Workflow

```plaintext
     ┌─────────────────────────────────────────────────────────┐
     │                                                         │
     │  ┌──────┐    ┌─────────────┐    ┌──────────┐    ┌────┐ │
     │  │ Todo │───▶│ In Progress │───▶│ In Review│───▶│Done│ │
     │  └──────┘    └─────────────┘    └──────────┘    └────┘ │
     │      │              │                 │                 │
     │      │              │                 │                 │
     │      └──────────────┴─────────────────┘                 │
     │                     │                                   │
     │                     ▼                                   │
     │               ┌───────────┐                             │
     │               │ Cancelled │                             │
     │               └───────────┘                             │
     └─────────────────────────────────────────────────────────┘
```

**Valid Transitions:**

- `Todo` → `InProgress`, `Cancelled`
- `InProgress` → `InReview`, `Todo`, `Cancelled`
- `InReview` → `Done`, `InProgress`, `Cancelled`
- `Done` → (terminal state, no transitions)
- `Cancelled` → (terminal state, no transitions)

### Business Rules

| # | Rule | Enforcement |
| --- | ------ | ------------- |
| 1 | DueDate must be in the future for incomplete tasks | Domain validation |
| 2 | Assignee must be a team member (if TeamId is set) | Command handler |
| 3 | Status transitions must follow valid workflow | Domain method |
| 4 | Cannot modify cancelled or completed tasks | Domain method |
| 5 | CompletedAt is set automatically when status = Done | Domain method |
| 6 | ReminderAt must be before DueDate | Domain validation |
| 7 | Maximum 50 checklist items per task | Domain method |
| 8 | Comments can only be edited within 24 hours | Domain validation |

---

### Child Entities

#### TaskComment

Comments allow team collaboration on tasks.

| Property | Type | Constraints | Description |
| -------- | ---- | ----------- | ----------- |
| `Id` | `Guid` | Required | Unique identifier |
| `TaskId` | `Guid` | Required | Parent task |
| `UserId` | `Guid` | Required | Comment author |
| `Content` | `string` | 1-2000 chars | Comment content |
| `CreatedAt` | `DateTime` | Required | Creation timestamp |
| `UpdatedAt` | `DateTime?` | Optional | Last edit timestamp |
| `IsDeleted` | `bool` | Default: false | Soft delete flag |

**Business Rules:**

1. Only the comment author can edit their comments
2. Editing is only allowed within 24 hours of creation
3. Deletion is soft (shows "deleted" placeholder in UI)
4. Comment author OR task creator can delete comments

#### ChecklistItem

Checklist items track sub-tasks within a task.

| Property | Type | Constraints | Description |
| ---------- | ------ | ------------- | ------------- |
| `Id` | `Guid` | Required | Unique identifier |
| `TaskId` | `Guid` | Required | Parent task |
| `Description` | `string` | Max 500 chars | Item description |
| `IsCompleted` | `bool` | Default: false | Completion status |
| `CompletedAt` | `DateTime?` | Auto-set | When completed |
| `CompletedBy` | `Guid?` | Auto-set | Who completed it |
| `Order` | `int` | 0-indexed | Display order |
| `CreatedAt` | `DateTime` | Required | Creation timestamp |

**Business Rules:**

1. Maximum 50 checklist items per task
2. Order is 0-indexed, auto-incremented
3. `CompletedBy` and `CompletedAt` set automatically when toggled to complete

---

## 🔌 API Endpoints

### Endpoint Summary

| Method | Endpoint | Description | Permission |
| -------- | ---------- | ------------- | ------------ |
| POST | `/` | Create task | `task:create` |
| GET | `/{id}` | Get task details | `task:read` |
| PUT | `/{id}` | Update task | `task:update` |
| DELETE | `/{id}` | Cancel task | `task:delete` |
| PUT | `/{id}/assign` | Assign task | `task:assign` |
| PUT | `/{id}/status` | Change status | `task:update` |
| POST | `/{id}/complete` | Complete task | `task:complete` |
| PUT | `/bulk/status` | Bulk update status | `task:update` |
| PUT | `/bulk/assign` | Bulk assign tasks | `task:assign` |
| POST | `/bulk/cancel` | Bulk cancel tasks | `task:delete` |
| GET | `/` | List tasks | `task:read` |
| GET | `/my` | List my tasks | `task:read` |
| GET | `/search` | Search tasks | `task:read` |
| GET | `/overdue` | Get overdue tasks | `task:read` |
| GET | `/statistics` | Get statistics | `task:read` |
| POST | `/{id}/comments` | Add comment | `task:update` |
| PUT | `/{id}/comments/{commentId}` | Update comment | `task:update` |
| DELETE | `/{id}/comments/{commentId}` | Delete comment | `task:update` |
| GET | `/{id}/comments` | Get comments | `task:read` |
| POST | `/{id}/checklist` | Add checklist item | `task:update` |
| PUT | `/{id}/checklist/{itemId}/toggle` | Toggle item | `task:update` |
| DELETE | `/{id}/checklist/{itemId}` | Delete item | `task:update` |
| PUT | `/{id}/checklist/reorder` | Reorder checklist items | `task:update` |
| POST | `/{id}/reminder` | Set reminder | `task:update` |
| DELETE | `/{id}/reminder` | Remove reminder | `task:update` |
| POST | `/{id}/labels` | Add label | `task:update` |
| DELETE | `/{id}/labels/{labelId}` | Remove label | `task:update` |

---

### 1. Create Task

**Command:** `CreateTaskCommand`  
**Endpoint:** `POST /api/v1/tasks`

**Request Body:**

```json
{
  "organizationId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "teamId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "title": "Implement user authentication",
  "description": "Add JWT-based authentication to the API",
  "priority": "High",
  "dueDate": "2025-03-20T17:00:00Z"
}
```

**Business Rules:**

- `OrganizationId` is required
- `TeamId` is optional (null = personal task)
- Organization must exist and creator must be a member of that organization
- `Title` is required, max 200 characters
- Active task title must be unique within organization (`IsDeleted = 0` scope)
- `Priority` must be valid enum: `Low`, `Medium`, `High`, `Critical`
- `DueDate` must be in the future (if provided)
- Creator is automatically assigned as the initial assignee
- Initial status is `Todo`

**Response:** `201 Created`

```json
{
  "taskId": "3fa85f64-5717-4562-b3fc-2c963f66afa6"
}
```

**Domain Events:** `TaskCreatedDomainEvent`

**Consumers:**

- Notifications module creates notification for creator
- AuditLog module records the creation

---

### 2. Update Task

**Command:** `UpdateTaskCommand`  
**Endpoint:** `PUT /api/v1/tasks/{id}`

**Request Body:**

```json
{
  "title": "Updated task title",
  "description": "Updated description",
  "priority": "Critical",
  "dueDate": "2025-03-25T17:00:00Z"
}
```

**Business Rules:**

- Only the creator or current assignee can update
- Cannot update cancelled or completed tasks
- All fields are optional (partial update)

**Response:** `204 No Content`

**Domain Events:** `TaskUpdatedDomainEvent`

---

### 3. Assign Task

**Command:** `AssignTaskCommand`  
**Endpoint:** `PUT /api/v1/tasks/{id}/assign`

**Request Body:**

```json
{
  "assigneeId": "3fa85f64-5717-4562-b3fc-2c963f66afa6"
}
```

**Business Rules:**

- If task belongs to a team, assignee must be a team member
- Cannot assign cancelled or completed tasks
- Previous assignee is notified

**Response:** `204 No Content`

**Domain Events:** `TaskAssignedDomainEvent`

---

### Bulk Operations

**Endpoints:**

- `PUT /api/v1/tasks/bulk/status`
- `PUT /api/v1/tasks/bulk/assign`
- `POST /api/v1/tasks/bulk/cancel`

**Business Rules:**

- At least one task ID is required
- Maximum 100 task IDs per request
- Duplicate IDs are de-duplicated before execution
- Request fails if any referenced task is not found
- Bulk status change still enforces normal workflow transitions per task
- Bulk status change only allowed for tasks where current user is creator or assignee
- Bulk assign or cancel still enforces the same domain restrictions as single-item operations

### Labels

**Endpoints:**

- `POST /api/v1/tasks/{id}/labels`
- `DELETE /api/v1/tasks/{id}/labels/{labelId}`

**Business Rules:**

- Maximum 20 labels per task
- Label name required, max 50 chars
- No duplicate label names on the same task

### Checklist Reorder

**Endpoint:** `PUT /api/v1/tasks/{id}/checklist/reorder`

**Business Rules:**

- Must provide all checklist item IDs exactly once
- Reorder is not allowed for cancelled tasks

**Consumers:**

- Notifications module notifies new assignee
- Notifications module notifies previous assignee (if different)

---

### 4. Change Status

**Command:** `ChangeTaskStatusCommand`  
**Endpoint:** `PUT /api/v1/tasks/{id}/status`

**Request Body:**

```json
{
  "newStatus": "InProgress"
}
```

**Business Rules:**

- Must follow valid status workflow transitions
- `CompletedAt` is set automatically when status becomes `Done`
- Cannot transition from terminal states (`Done`, `Cancelled`)

**Response:** `204 No Content`

**Domain Events:** `TaskStatusChangedDomainEvent`

---

### 5. Complete Task

**Command:** `CompleteTaskCommand`  
**Endpoint:** `POST /api/v1/tasks/{id}/complete`

**Business Rules:**

- Shortcut for setting status to `Done`
- Cannot complete already cancelled tasks
- Sets `CompletedAt` to current UTC time

**Response:** `204 No Content`

**Domain Events:** `TaskCompletedDomainEvent`

**Consumers:**

- Notifications module notifies task creator (if different from completer)

---

### 6. Cancel Task

**Command:** `CancelTaskCommand`  
**Endpoint:** `DELETE /api/v1/tasks/{id}`

**Business Rules:**

- Cannot cancel already completed tasks
- Sets status to `Cancelled`
- Creator or team lead can cancel

**Response:** `204 No Content`

**Domain Events:** `TaskCancelledDomainEvent`

---

### 7. List Tasks

**Query:** `ListTasksQuery`  
**Endpoint:** `GET /api/v1/tasks`

**Query Parameters:**

| Parameter | Type | Description |
| ----------- | ------ | ------------- |
| `organizationId` | Guid | Filter by organization |
| `teamId` | Guid | Filter by team |
| `assigneeId` | Guid | Filter by assignee |
| `status` | TaskStatus | Filter by status |
| `priority` | TaskPriority | Filter by priority |
| `dueDateFrom` | DateTime | Due date range start |
| `dueDateTo` | DateTime | Due date range end |
| `pageNumber` | int | Page number (default: 1) |
| `pageSize` | int | Items per page (default: 20) |

**Response:** `200 OK`

```json
{
  "items": [
    {
      "id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
      "title": "Implement user authentication",
      "status": "InProgress",
      "priority": "High",
      "assigneeId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
      "assigneeName": "John Doe",
      "dueDate": "2025-03-20T17:00:00Z",
      "createdAt": "2025-03-15T10:00:00Z"
    }
  ],
  "pageNumber": 1,
  "pageSize": 20,
  "totalCount": 1,
  "totalPages": 1
}
```

---

### 8. Search Tasks

**Query:** `SearchTasksQuery`  
**Endpoint:** `GET /api/v1/tasks/search`

**Query Parameters:**

| Parameter | Type | Description |
| ----------- | ------ | ------------- |
| `query` | string | Search term (searches title, description) |
| `organizationId` | Guid | Filter by organization |
| `pageNumber` | int | Page number |
| `pageSize` | int | Items per page |

---

### 9. Get Overdue Tasks

**Query:** `GetOverdueTasksQuery`  
**Endpoint:** `GET /api/v1/tasks/overdue`

Returns all tasks where `DueDate < Now` and `Status` is not `Done` or `Cancelled`.

---

### 10. Task Statistics

**Query:** `GetTaskStatisticsQuery`  
**Endpoint:** `GET /api/v1/tasks/statistics`

**Response:**

```json
{
  "totalTasks": 100,
  "todoCount": 25,
  "inProgressCount": 40,
  "inReviewCount": 15,
  "doneCount": 15,
  "cancelledCount": 5,
  "overdueCount": 8,
  "dueTodayCount": 3,
  "dueThisWeekCount": 12
}
```

---

## 🎯 Domain Events

| Event | Trigger | Consumers |
| ------- | --------- | ----------- |
| `TaskCreatedDomainEvent` | Task created | Notifications, AuditLog |
| `TaskUpdatedDomainEvent` | Task updated | AuditLog |
| `TaskAssignedDomainEvent` | Assignee changed | Notifications, AuditLog |
| `TaskStatusChangedDomainEvent` | Status changed | Notifications, AuditLog |
| `TaskCompletedDomainEvent` | Task completed | Notifications, AuditLog |
| `TaskCancelledDomainEvent` | Task cancelled | Notifications, AuditLog |
| `TaskCommentAddedDomainEvent` | Comment added | Notifications |
| `TaskReminderDueDomainEvent` | Reminder time reached | Notifications |

---

## 💾 Database Schema

```sql
CREATE TABLE tasks.Tasks (
    Id UNIQUEIDENTIFIER PRIMARY KEY,
    OrganizationId UNIQUEIDENTIFIER NOT NULL,
    TeamId UNIQUEIDENTIFIER NULL,
    Title NVARCHAR(200) NOT NULL,
    Description NVARCHAR(MAX) NULL,
    Status NVARCHAR(20) NOT NULL,
    Priority NVARCHAR(20) NOT NULL,
    CreatorId UNIQUEIDENTIFIER NOT NULL,
    AssigneeId UNIQUEIDENTIFIER NOT NULL,
    DueDate DATETIME2 NULL,
    ReminderAt DATETIME2 NULL,
    CompletedAt DATETIME2 NULL,
    CreatedAt DATETIME2 NOT NULL,
    UpdatedAt DATETIME2 NULL,
    CONSTRAINT FK_Tasks_Organizations FOREIGN KEY (OrganizationId) 
        REFERENCES organization.Organizations(Id)
);

CREATE TABLE tasks.TaskComments (
    Id UNIQUEIDENTIFIER PRIMARY KEY,
    TaskId UNIQUEIDENTIFIER NOT NULL,
    UserId UNIQUEIDENTIFIER NOT NULL,
    Content NVARCHAR(2000) NOT NULL,
    CreatedAt DATETIME2 NOT NULL,
    UpdatedAt DATETIME2 NULL,
    IsDeleted BIT NOT NULL DEFAULT 0,
    CONSTRAINT FK_Comments_Tasks FOREIGN KEY (TaskId) 
        REFERENCES tasks.Tasks(Id) ON DELETE CASCADE
);

CREATE TABLE tasks.ChecklistItems (
    Id UNIQUEIDENTIFIER PRIMARY KEY,
    TaskId UNIQUEIDENTIFIER NOT NULL,
    Description NVARCHAR(500) NOT NULL,
    IsCompleted BIT NOT NULL DEFAULT 0,
    CompletedAt DATETIME2 NULL,
    CompletedBy UNIQUEIDENTIFIER NULL,
    [Order] INT NOT NULL,
    CreatedAt DATETIME2 NOT NULL,
    CONSTRAINT FK_Checklist_Tasks FOREIGN KEY (TaskId) 
        REFERENCES tasks.Tasks(Id) ON DELETE CASCADE
);

-- Indexes
CREATE INDEX IX_Tasks_OrganizationId ON tasks.Tasks(OrganizationId);
CREATE INDEX IX_Tasks_TeamId ON tasks.Tasks(TeamId);
CREATE INDEX IX_Tasks_AssigneeId ON tasks.Tasks(AssigneeId);
CREATE INDEX IX_Tasks_Status ON tasks.Tasks(Status);
CREATE INDEX IX_Tasks_DueDate ON tasks.Tasks(DueDate);
```

---

## Last Updated: 2025

**Output:** ChecklistItemId (Guid)

**Domain Events:**

- `ChecklistItemAddedDomainEvent`

---

### 14. Toggle Checklist Item

**Command:** `ToggleChecklistItemCommand`
**Endpoint:** `PUT /api/v1/tasks/{id}/checklist/{itemId}/toggle`

**Input:**

- TaskId, ChecklistItemId

**Business Rules:**

- Team members only
- Toggles IsCompleted (true ↔ false)
- Sets CompletedAt & CompletedBy when completing
- Clears CompletedAt & CompletedBy when uncompleting
- Cannot toggle on cancelled/completed tasks

**Output:** Result (success/failure)

**Domain Events:**

- `ChecklistItemToggledDomainEvent`

---

### 15. Delete Checklist Item

**Command:** `DeleteChecklistItemCommand`
**Endpoint:** `DELETE /api/v1/tasks/{id}/checklist/{itemId}`

**Input:**

- TaskId, ChecklistItemId

**Business Rules:**

- Creator or Assignee only
- Hard delete (no soft delete for checklist)
- Reorders remaining items

**Output:** Result (success/failure)

**Domain Events:**

- `ChecklistItemDeletedDomainEvent`

---

### 16. Reorder Checklist Items

**Command:** `ReorderChecklistCommand`
**Endpoint:** `PUT /api/v1/tasks/{id}/checklist/reorder`

**Input:**

- TaskId
- ItemIds (Guid[], ordered list)

**Business Rules:**

- Creator or Assignee only
- All item IDs must belong to task
- Updates Order property for each item

**Output:** Result (success/failure)

**Domain Events:**

- `ChecklistReorderedDomainEvent`

---

### 17. Set Due Date Reminder

**Command:** `SetReminderCommand`
**Endpoint:** `POST /api/v1/tasks/{id}/reminder`

**Input:**

- TaskId (Guid)
- ReminderAt (DateTime)

**Business Rules:**

- Assignee or Creator only
- ReminderAt must be in future
- ReminderAt must be before DueDate (if set)
- Replaces existing reminder
- Cannot set on cancelled/completed tasks

**Output:** Result (success/failure)

**Domain Events:**

- `TaskReminderSetDomainEvent`

**Side Effects:**

- Creates calendar reminder event
- Triggers notification at reminder time (background job)

---

### 18. Remove Reminder

**Command:** `RemoveReminderCommand`
**Endpoint:** `DELETE /api/v1/tasks/{id}/reminder`

**Input:**

- TaskId (Guid)

**Business Rules:**

- Assignee or Creator only
- Sets ReminderAt to null

**Output:** Result (success/failure)

**Domain Events:**

- `TaskReminderRemovedDomainEvent`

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
    ReminderAt DATETIME2 NULL,
    CompletedAt DATETIME2 NULL,
    CreatedAt DATETIME2 NOT NULL,
    UpdatedAt DATETIME2 NULL,
    
    INDEX IX_Tasks_TeamId (TeamId),
    INDEX IX_Tasks_AssigneeId (AssigneeId),
    INDEX IX_Tasks_Status (Status),
    INDEX IX_Tasks_Priority (Priority),
    INDEX IX_Tasks_DueDate (DueDate),
    INDEX IX_Tasks_ReminderAt (ReminderAt),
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
    DeletedAt DATETIME2 NULL,
    
    FOREIGN KEY (TaskId) REFERENCES tasks.Tasks(Id) ON DELETE CASCADE,
    INDEX IX_Comments_TaskId (TaskId),
    INDEX IX_Comments_UserId (UserId)
);

CREATE TABLE tasks.ChecklistItems (
    Id UNIQUEIDENTIFIER PRIMARY KEY,
    TaskId UNIQUEIDENTIFIER NOT NULL,
    Description NVARCHAR(500) NOT NULL,
    IsCompleted BIT NOT NULL DEFAULT 0,
    CompletedAt DATETIME2 NULL,
    CompletedBy UNIQUEIDENTIFIER NULL,
    [Order] INT NOT NULL DEFAULT 0,
    CreatedAt DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
    
    FOREIGN KEY (TaskId) REFERENCES tasks.Tasks(Id) ON DELETE CASCADE,
    INDEX IX_ChecklistItems_TaskId (TaskId)
);
```

---

## Integration Points

**Dependencies:**

- Teams: Validate team exists, user is member
- Users: Validate user exists and active
- Organization: Validate org exists

**Outgoing Events:**

- `TaskCreatedDomainEvent` → Calendar (optional reminder), Notifications, AuditLog
- `TaskAssignedDomainEvent` → Notifications, AuditLog
- `TaskStatusChangedDomainEvent` → Notifications, AuditLog
- `TaskCompletedDomainEvent` → Notifications, AuditLog
- `TaskCommentAddedDomainEvent` → Notifications (mentions), AuditLog
- `TaskCommentUpdatedDomainEvent` → AuditLog
- `TaskCommentDeletedDomainEvent` → AuditLog
- `TaskCancelledDomainEvent` → Notifications, AuditLog
- `ChecklistItemAddedDomainEvent` → AuditLog
- `ChecklistItemToggledDomainEvent` → AuditLog
- `TaskReminderSetDomainEvent` → Calendar, Notifications (scheduled)

---

## Access Control

| Action | Creator | Assignee | Team Member | Non-Member |
| ------ | ------- | -------- | ----------- | ---------- |
| Create | ✓ | - | ✓ | ✗ |
| Update | ✓ | ✓ | ✗ | ✗ |
| Assign | ✓ | ✓ | ✗ | ✗ |
| Change Status | ✓ | ✓ | ✗ | ✗ |
| Add Comment | ✓ | ✓ | ✓ | ✗ |
| Edit Own Comment | ✓ | ✓ | ✓ | ✗ |
| Delete Comment | ✓ | Own only | Own only | ✗ |
| Add Checklist | ✓ | ✓ | ✓ | ✗ |
| Toggle Checklist | ✓ | ✓ | ✓ | ✗ |
| Delete Checklist | ✓ | ✓ | ✗ | ✗ |
| Set Reminder | ✓ | ✓ | ✗ | ✗ |
| View | ✓ | ✓ | ✓ | ✗ |

---

## Error Codes

- `Task.NotFound` (404)
- `Task.Cancelled` (400)
- `Task.Completed` (400)
- `Task.DueDateInPast` (400)
- `Task.InvalidAssignee` (400)
- `Task.Forbidden` (403)
- `Task.InvalidStatusTransition` (400)
- `Task.CommentNotFound` (404)
- `Task.CommentEditExpired` (400) - Beyond 24h edit window
- `Task.ChecklistItemNotFound` (404)
- `Task.ChecklistLimitExceeded` (400) - Max 50 items
- `Task.ReminderAfterDueDate` (400)
- `Task.ReminderInPast` (400)

---

**Last Updated:** February 2026  
**Status:** Production Ready
