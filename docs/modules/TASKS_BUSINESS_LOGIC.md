# TASKS MODULE - BUSINESS LOGIC REFERENCE

## Module Overview
**Purpose:** Task management and tracking  
**Schema:** `tasks`  
**Aggregate Roots:** Task  
**Dependencies:** Teams, Users, Organizations

---

## Domain Model

### Task Aggregate
- TaskId, OrganizationId, TeamId (optional), TaskTitle, Description
- Status (TODO, IN_PROGRESS, IN_REVIEW, DONE, CANCELLED)
- Priority (LOW, MEDIUM, HIGH, URGENT)
- CreatorId, AssigneeId, DueDate, CompletedAt
- Comments: Collection of TaskComment
- CreatedAt, UpdatedAt

**Business Rules:**
1. DueDate must be >= today for new tasks
2. Assignee must be team member
3. Status workflow: TODO ? IN_PROGRESS ? IN_REVIEW ? DONE or CANCELLED
4. Cannot modify cancelled tasks
5. Comments max 2000 chars

---

## Features (11 Endpoints)

### 1. Create Task
- **POST** `/api/v1/tasks`
- Default status: TODO, Assignee: Creator
- Validates DueDate, Priority, TeamId
- Event: `TaskCreatedDomainEvent`

### 2. Update Task
- **PUT** `/api/v1/tasks/{id}`
- Creator or Assignee only
- Updates: Title, Description, Priority, DueDate
- Event: `TaskUpdatedDomainEvent`

### 3. Assign Task
- **PUT** `/api/v1/tasks/{id}/assign`
- Assignee must be team member
- Cannot assign cancelled/completed tasks
- Event: `TaskAssignedDomainEvent`

### 4. Change Status
- **PUT** `/api/v1/tasks/{id}/status`
- Validates status workflow
- Sets CompletedAt when DONE
- Event: `TaskStatusChangedDomainEvent`

### 5. Complete Task
- **POST** `/api/v1/tasks/{id}/complete`
- Sets Status=DONE, CompletedAt=now
- Event: `TaskCompletedDomainEvent`

### 6. Add Comment
- **POST** `/api/v1/tasks/{id}/comments`
- Max 2000 chars, min 1 char
- Team members only
- Event: `TaskCommentAddedDomainEvent`

### 7. Update Comment
- **PUT** `/api/v1/tasks/{id}/comments/{commentId}`
- Author only, within 24h
- Event: `CommentUpdatedDomainEvent` (future)

### 8. Delete Comment
- **DELETE** `/api/v1/tasks/{id}/comments/{commentId}`
- Author or task creator only
- Soft delete
- Event: `CommentDeletedDomainEvent` (future)

### 9. Add Checklist Item
- **POST** `/api/v1/tasks/{id}/checklist`
- Team members only
- Event: `ChecklistItemAddedDomainEvent` (future)

### 10. Toggle Checklist Item
- **PUT** `/api/v1/tasks/{id}/checklist/{itemId}/toggle`
- Toggles IsCompleted flag
- Event: `ChecklistItemToggledDomainEvent` (future)

### 11. Get Task Details
- **GET** `/api/v1/tasks/{id}`
- Returns task + comments + checklist
- Team members only

### 12. List Tasks
- **GET** `/api/v1/tasks`
- Filters: TeamId, AssigneeId, Status, Priority, DueDateRange
- Paginated, sorted

---

## Database Schema

```sql
tasks.Tasks (Id, OrganizationId, TeamId, Title, Description, Status, Priority, CreatorId, AssigneeId, DueDate, CompletedAt, CreatedAt, UpdatedAt)
tasks.Comments (Id, TaskId, AuthorId, Content, CreatedAt, UpdatedAt, IsDeleted)
tasks.ChecklistItems (Id, TaskId, Description, IsCompleted, Order, CreatedAt)

INDEX IX_Tasks_OrganizationId
INDEX IX_Tasks_TeamId
INDEX IX_Tasks_AssigneeId
INDEX IX_Tasks_Status
INDEX IX_Tasks_DueDate
INDEX IX_Comments_TaskId
```

---

## Status Workflow
```
TODO ? IN_PROGRESS ? IN_REVIEW ? DONE
TODO ? CANCELLED (can cancel from any status except DONE)
```

---

## Authorization
- Create/Update: Team members
- Assign: Team members (must assign to team member)
- Change Status: Assignee or Creator
- Comments: Team members

---

## Key Validations
- TaskTitle: Required, max 200 chars
- Description: Max 5000 chars
- DueDate: Must be >= today (for new tasks)
- Comment: Min 1 char, max 2000 chars

---

## Integration
- Outgoing: TaskCreatedDomainEvent ? Calendar, Notifications
- Outgoing: TaskAssignedDomainEvent ? Notifications
- Outgoing: TaskStatusChangedDomainEvent ? Notifications
- Dependencies: Teams (membership check)

**Last Updated:** January 2026  
**Status:** Production Ready
