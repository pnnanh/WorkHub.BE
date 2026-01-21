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
  - ReminderAt (DateTime?, optional)
  - CompletedAt (DateTime?, set when Done)
  - Comments (collection of TaskComment entities)
  - ChecklistItems (collection of ChecklistItem entities)

**Business Rules:**
1. DueDate cannot be in past (for incomplete tasks)
2. Assignee must be team member (if TeamId set)
3. Status workflow: TODO → IN_PROGRESS → IN_REVIEW → DONE
4. Can cancel from any status (except Done)
5. CompletedAt set automatically when status = Done
6. ReminderAt must be before DueDate

---

### Child Entities

#### TaskComment
- **ID:** CommentId (strongly-typed)
- **Properties:**
  - TaskId (Guid)
  - UserId (Guid) - author
  - Content (string, 1-2000 chars)
  - CreatedAt (DateTime)
  - UpdatedAt (DateTime?)
  - IsDeleted (bool)

**Business Rules:**
1. Can only edit own comments
2. Edit allowed within 24 hours of creation
3. Soft delete (shows "deleted" placeholder)

#### ChecklistItem
- **ID:** ChecklistItemId (strongly-typed)
- **Properties:**
  - TaskId (Guid)
  - Description (string, max 500)
  - IsCompleted (bool)
  - CompletedAt (DateTime?)
  - CompletedBy (Guid?)
  - Order (int)
  - CreatedAt (DateTime)

**Business Rules:**
1. Max 50 checklist items per task
2. Order is 0-indexed
3. CompletedBy set when toggled to complete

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

### 7. Update Comment
**Command:** `UpdateCommentCommand`
**Endpoint:** `PUT /api/v1/tasks/{id}/comments/{commentId}`

**Input:**
- TaskId, CommentId, NewContent

**Business Rules:**
- Comment author only
- Within 24 hours of creation
- Content: 1-2000 chars
- Sets UpdatedAt, marks as edited

**Output:** Result (success/failure)

**Domain Events:**
- `TaskCommentUpdatedDomainEvent`

---

### 8. Delete Comment
**Command:** `DeleteCommentCommand`
**Endpoint:** `DELETE /api/v1/tasks/{id}/comments/{commentId}`

**Input:**
- TaskId, CommentId

**Business Rules:**
- Comment author or Task creator only
- Soft delete (IsDeleted = true)
- Shows "deleted" placeholder in UI

**Output:** Result (success/failure)

**Domain Events:**
- `TaskCommentDeletedDomainEvent`

---

### 9. Cancel Task
**Endpoint:** `POST /api/v1/tasks/{id}/cancel`
- Cannot cancel completed
- Status → CANCELLED
- Event: `TaskCancelledDomainEvent`

### 10. Get Task Details
**Endpoint:** `GET /api/v1/tasks/{id}`
- Team members only
- Include: Comments, ChecklistItems

### 11. List Tasks
**Endpoint:** `GET /api/v1/tasks`
- Filter: TeamId, AssigneeId, Status, Priority, DueDateRange
- Paginated
- Order: DueDate ASC, CreatedAt DESC

### 12. Get My Tasks
**Query:** `GetMyTasksQuery`
**Endpoint:** `GET /api/v1/tasks/my`

**Input:**
- UserId (from authentication)
- Status (optional filter)
- PageNumber, PageSize

**Business Rules:**
- Returns tasks where user is assignee
- Across all organizations/teams
- Paginated, ordered by DueDate ASC

**Output:** PagedList\<TaskListItemDto\>

---

### 13. Add Checklist Item
**Command:** `AddChecklistItemCommand`
**Endpoint:** `POST /api/v1/tasks/{id}/checklist`

**Input:**
- TaskId (Guid)
- Description (string, max 500)

**Business Rules:**
- Team members only
- Max 50 items per task
- Auto-order at end (highest Order + 1)
- Cannot add to cancelled/completed tasks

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
|--------|---------|----------|-------------|------------|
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

**Last Updated:** January 2026  
**Status:** Production Ready
