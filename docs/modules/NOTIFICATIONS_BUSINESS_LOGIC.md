# NOTIFICATIONS MODULE - BUSINESS LOGIC REFERENCE

## Module Overview

**Purpose:** User notifications and real-time alerts  
**Schema:** `notifications`  
**Aggregate Roots:** Notification  
**Dependencies:** ALL modules (event subscribers)

---

## Domain Model

### Notification Aggregate

- **ID:** NotificationId (strongly-typed)
- **Properties:**
  - UserId (recipient)
  - Title, Message
  - Type (NotificationType enum)
  - Priority (NotificationPriority enum)
  - SourceEntityId? (reference to related entity)
  - ReadAt (DateTime?, null if unread)
  - IsDeleted (bool, soft delete)
  - CreatedAt

**Business Rules:**

1. Triggered by domain events from other modules
2. Stored in DB for persistence
3. Sent via SignalR for real-time delivery
4. Auto-cleanup: Delete read notifications > 30 days
5. Priority determines urgency (UI display)

---

## Features

### 1. Send Notification (Internal)

**Command:** `SendNotificationCommand`
**Endpoint:** None (internal only)

**Input:**

- UserId, Title, Message, Type, SourceEntityId?, Priority

**Business Rules:**

- Triggered by domain event handlers
- Stored in database
- Real-time push via SignalR
- Event: `NotificationSentDomainEvent`

**Notification Types:**

- TASK_ASSIGNED
- TASK_STATUS_CHANGED
- MEETING_SCHEDULED
- MEETING_REMINDER
- TEAM_INVITATION
- MENTION
- ORGANIZATION_INVITATION
- PASSWORD_RESET
- etc.

---

### 2. Mark Read

**Command:** `MarkReadCommand`
**Endpoint:** `PUT /api/v1/notifications/{id}/read`

**Input:**

- NotificationId, UserId

**Business Rules:**

- User must be recipient
- Sets ReadAt timestamp
- Event: `NotificationReadDomainEvent`

---

### 3. Mark All Read

**Command:** `MarkAllReadCommand`
**Endpoint:** `PUT /api/v1/notifications/read-all`

**Input:**

- UserId (from authentication)

**Business Rules:**

- Marks all unread notifications as read
- Bulk update operation
- Event: `AllNotificationsReadDomainEvent`

---

### 4. Delete Notification

**Command:** `DeleteNotificationCommand`
**Endpoint:** `DELETE /api/v1/notifications/{id}`

**Input:**

- NotificationId, UserId

**Business Rules:**

- User must be recipient
- Soft delete (IsDeleted = true)
- Event: `NotificationDeletedDomainEvent`

---

### 5. Clear All

**Command:** `ClearAllCommand`
**Endpoint:** `DELETE /api/v1/notifications/clear`

**Input:**

- UserId (from authentication)

**Business Rules:**

- Deletes all READ notifications older than 30 days
- Cleanup operation
- Event: `NotificationsClearedDomainEvent`

---

### 6. Get User Notifications

**Query:** `GetUserNotificationsQuery`
**Endpoint:** `GET /api/v1/notifications`

**Input (Query Parameters):**

- UserId (from authentication)
- IsRead (bool?, filter by read status)
- Type (NotificationType?, filter by type)
- PageNumber, PageSize

**Business Rules:**

- User's notifications only
- Paginated (mandatory)
- Filter by read status and/or type
- Ordered by CreatedAt DESC (newest first)

**Output:** `List<NotificationDto>` (ordered by newest first)

---

### 7. Get Unread Count

**Query:** `GetUnreadCountQuery`
**Endpoint:** `GET /api/v1/notifications/unread-count`

**Input:**

- UserId (from authentication)

**Business Rules:**

- Count unread notifications for user
- Frequently accessed and cached via `ICachedQuery` with very short TTL
- Fast query (indexed)

**Output:** int (count)

---

## Enums

```csharp
public enum NotificationType
{
    TaskAssigned = 0,
    TaskStatusChanged = 1,
    TaskCommentAdded = 2,
    MeetingScheduled = 3,
    MeetingRescheduled = 4,
    MeetingReminder = 5,
    MeetingStarted = 6,
    TeamInvitation = 7,
    OrganizationInvitation = 8,
    Mention = 9,
    PasswordReset = 10,
    EmailVerification = 11,
    MessageReceived = 12,
    FileUploaded = 13,
    System = 99
}

public enum NotificationPriority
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
CREATE TABLE notifications.Notifications (
    Id UNIQUEIDENTIFIER PRIMARY KEY,
    UserId UNIQUEIDENTIFIER NOT NULL,
    Title NVARCHAR(200) NOT NULL,
    Message NVARCHAR(1000) NOT NULL,
    Type NVARCHAR(50) NOT NULL,
    Priority NVARCHAR(20) NOT NULL,
    SourceEntityId UNIQUEIDENTIFIER NULL,
    ReadAt DATETIME2 NULL,
    IsDeleted BIT NOT NULL DEFAULT 0,
    DeletedAt DATETIME2 NULL,
    CreatedAt DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
    
    INDEX IX_Notifications_UserId_IsDeleted (UserId, IsDeleted),
    INDEX IX_Notifications_UserId_ReadAt (UserId, ReadAt),
    INDEX IX_Notifications_CreatedAt (CreatedAt DESC),
    INDEX IX_Notifications_Type (Type)
);
```

**Latest Migration:** `20260411111629_EnhanceNotificationsSoftDeletePriorityFiltering`

---

## Domain Event Handlers

**Subscribed Events (Examples):**

| Source Module | Event | Notification Created |
| ------------- | ----- | -------------------- |
| Auth | UserRegisteredDomainEvent | Welcome notification |
| Tasks | TaskAssignedDomainEvent | "Task assigned to you" |
| Tasks | TaskStatusChangedDomainEvent | "Task status updated" |
| Tasks | TaskCommentAddedDomainEvent | "New comment on task" (if mentioned) |
| Meetings | MeetingCreatedDomainEvent | "Meeting invitation" |
| Meetings | MeetingRescheduledDomainEvent | "Meeting rescheduled" |
| Teams | TeamMemberAddedDomainEvent | "Added to team" |
| Organization | MemberAddedDomainEvent | "Added to organization" |
| Chat | MessageSentDomainEvent | "New message" (if mentioned) |

**Pattern:**

```csharp
public class TaskAssignedDomainEventHandler 
    : INotificationHandler<TaskAssignedDomainEvent>
{
    public async Task Handle(TaskAssignedDomainEvent @event, CancellationToken ct)
    {
        await _sender.Send(new SendNotificationCommand(
            @event.AssignedToId,
            "Task Assigned",
            $"You have been assigned a new task",
            NotificationType.TaskAssigned,
            @event.TaskId
        ), ct);
    }
}
```

---

## Real-Time (SignalR)

### Hub: NotificationHub (`/hubs/notifications`)

**Methods:**

- `GetUnreadCount()` ? Returns unread count
- `MarkAsRead(notificationId)` ? Mark notification read
- `MarkAllAsRead()` ? Mark all read

**Events (Server ? Client):**

- `ReceiveNotification(notification)` - New notification push
- `UnreadCountChanged(count)` - Updated unread count

**Connection:**

- User connects on login
- Receives real-time notifications
- Grouped by UserId

---

## Integration Points

**Incoming Events (Subscribed):**

- ALL module domain events that require notifications

**Outgoing Events:**

- `NotificationSentDomainEvent` ? AuditLog
- `NotificationReadDomainEvent` ? AuditLog

---

## Caching Strategy (Future)

## Caching Strategy

```plaintext
Key: "notifications:unread:{userId}"
TTL: 5 minutes
Invalidate on: Send, MarkRead, MarkAllRead, Delete
```

---

## Error Codes

- `Notification.NotFound` (404)
- `Notification.Forbidden` (403) - Not recipient
- `Notification.AlreadyRead` (400)

---

## Background Jobs

**Cleanup Job:**

- Schedule: Daily at 2 AM
- Action: hard-delete soft-deleted rows older than retention; soft-delete expired notifications
- Prevents database bloat

**Reminder Job:**

- Schedule: Every 15 minutes
- Action: Send meeting/task reminders
- Check upcoming events

---

**Last Updated:** February 2026  
**Status:** Production Ready
