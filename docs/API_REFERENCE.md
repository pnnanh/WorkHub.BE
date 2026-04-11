# API Reference

**Total Surface:** 134 REST endpoints + 21 GraphQL operations + 9 subscriptions + 2 SignalR hubs + 1 SSE stream

---

## Table of Contents

- [Authentication](#authentication)
- [REST API](#rest-api)
  - [Auth (8)](#auth)
  - [Users (10)](#users)
  - [Organizations (18)](#organizations)
  - [Teams (12)](#teams)
  - [Tasks (32)](#tasks)
  - [Calendar (13)](#calendar)
  - [Meetings (20)](#meetings)
  - [Chat (24)](#chat)
  - [User Presence (4)](#user-presence)
  - [Notifications (10)](#notifications)
  - [Notification Stream (1)](#notification-stream)
  - [FileStorage (11)](#filestorage)
  - [AuditLog (5)](#auditlog)
- [GraphQL API](#graphql-api)
- [GraphQL Usage Examples](#graphql-usage-examples)
- [SignalR Hubs](#signalr-hubs)
- [Common Patterns](#common-patterns)

---

## Authentication

All endpoints require `Authorization: Bearer <JWT>` unless marked **Public**.

- **Access Token:** JWT, 15 min TTL, HMAC-SHA256
- **Refresh Token:** One-time use, 7 day TTL, rotation on each refresh
- **Rate Limiting:** Per-user + per-IP (configurable per endpoint group)

---

## REST API

Base URL: `/api/v1`

### Auth

**Route prefix:** `/api/v1/auth`

| Method | Route | Description | Auth | Rate Limit |
| -------- | ------- | ------------- | ------ | ------------ |
| POST | `/register` | Register new user | Public | 10/min |
| POST | `/login` | Login (returns JWT + refresh token) | Public | 10/min |
| POST | `/verify-email` | Verify email with token | Public | 10/min |
| POST | `/refresh` | Refresh access token (token rotation) | Public | 10/min |
| PUT | `/change-password` | Change password (revokes all tokens) | Bearer | Default |
| POST | `/logout` | Logout (revoke refresh token) | Bearer | Default |
| POST | `/forgot-password` | Request password reset (always returns 200) | Public | 5/min |
| POST | `/reset-password` | Reset password with token | Public | 5/min |

**Request/Response Examples:**

```json
// POST /api/v1/auth/login
{
  "email": "user@example.com",
  "password": "SecureP@ss1"
}
// â†’ 200 OK
{
  "accessToken": "eyJ...",
  "refreshToken": "a1b2c3...",
  "expiresAt": "2026-03-29T12:15:00Z"
}
```

---

### Users

**Route prefix:** `/api/v1/users` | **Auth:** Bearer (all endpoints)

| Method | Route | Description | Parameters |
| -------- | ------- | ------------- | ------------ |
| GET | `/me` | Current user profile | â€” |
| GET | `/{id}` | User profile by ID | `id: Guid` (route) |
| PUT | `/{id}/profile` | Update profile (self or admin) | `id: Guid` (route), body: `UpdateProfileCommand` |
| DELETE | `/{id}` | Deactivate user (soft delete) | `id: Guid` (route), body: `DeactivateUserCommand` |
| PUT | `/{id}/activate` | Activate user (admin) | `id: Guid` (route) |
| PUT | `/{id}/suspend` | Suspend user (admin) | `id: Guid` (route), body: `SuspendUserRequest` |
| GET | `/` | List users (paginated) | `?pageNumber=1&pageSize=20&searchTerm=&status=` |
| GET | `/search` | Search users | `?searchTerm=&organizationId=&pageNumber=1&pageSize=20` |
| PUT | `/preferences` | Update current user preferences | body: `UpdateUserPreferencesRequest` |
| GET | `/{id}/preferences` | Get user preferences | `id: Guid` (route) |

---

### Organizations

**Route prefix:** `/api/v1/organizations` | **Auth:** Bearer (all endpoints)

| Method | Route | Description | Parameters |
| -------- | ------- | ------------- | ------------ |
| POST | `/` | Create organization (creator = Owner) | body: `CreateOrganizationCommand` |
| GET | `/{id}` | Get organization details | `id: Guid` (route) |
| PUT | `/{id}` | Update organization | `id: Guid` (route), body: `UpdateOrganizationCommand` |
| GET | `/` | List user's organizations | `?pageNumber=1&pageSize=10` |
| DELETE | `/{id}` | Archive organization (cascade) | `id: Guid` (route) |
| POST | `/{id}/members` | Add member | `id: Guid` (route), body: `AddMemberCommand` |
| DELETE | `/{id}/members/{userId}` | Remove member | `id, userId: Guid` (route) |
| PUT | `/{id}/members/{userId}/role` | Change member role | body: `UpdateMemberRoleCommand` |
| GET | `/{id}/members` | List members | `?pageNumber=1&pageSize=10` |
| PUT | `/{id}/transfer-ownership` | Transfer ownership | body: `TransferOwnershipRequest` |
| POST | `/{id}/invite` | Bulk invite members | body: `BulkInviteMembersRequest` |
| POST | `/{id}/invitations` | Invite single user | body: `InviteUserRequest` |
| GET | `/{id}/statistics` | Organization statistics | â€” |
| GET | `/{id}/invitations` | List invitations | `?pageNumber=1&pageSize=20` |
| DELETE | `/{id}/invitations/{invitationId}` | Cancel invitation | `invitationId: Guid` (route) |
| POST | `/{id}/invitations/{invitationId}/resend` | Resend invitation | `invitationId: Guid` (route) |
| POST | `/{id}/invitations/{invitationId}/accept` | Accept invitation (contract) | `invitationId: Guid` (route) |
| POST | `/{id}/invitations/{invitationId}/decline` | Decline invitation (contract) | `invitationId: Guid` (route) |

---

### Teams

**Route prefix:** `/api/v1/teams` | **Auth:** Bearer (all endpoints)

| Method | Route | Description | Parameters |
| -------- | ------- | ------------- | ------------ |
| POST | `/` | Create team | body: `CreateTeamCommand` |
| GET | `/{id}` | Team details | `id: Guid` (route) |
| PUT | `/{id}` | Update team | `id: Guid` (route), body: `UpdateTeamCommand` |
| GET | `/` | List teams | `?organizationId=&pageNumber=1&pageSize=10` |
| POST | `/{id}/members` | Add member | body: `AddTeamMemberCommand` |
| DELETE | `/{id}/members/{userId}` | Remove member | `id, userId: Guid` (route) |
| PUT | `/{id}/lead` | Transfer leadership | body: `TransferLeadCommand` |
| GET | `/{id}/members` | List members | `?pageNumber=1&pageSize=10` |
| DELETE | `/{id}` | Archive team (cascade tasks) | `id: Guid` (route) |
| GET | `/{id}/statistics` | Team statistics | â€” |
| GET | `/search` | Search teams | `?organizationId=&searchTerm=&pageNumber=1&pageSize=20` |
| PUT | `/{id}/unarchive` | Unarchive team | `id: Guid` (route) |

---

### Tasks

**Route prefix:** `/api/v1/tasks` | **Auth:** Bearer (all endpoints) | **Policy-based auth on CRUD**

| Method | Route | Description | Policy | Parameters |
| -------- | ------- | ------------- | -------- | ------------ |
| POST | `/` | Create task | `TaskCreate` | body: `CreateTaskRequest` |
| GET | `/{id}` | Get task details | `TaskRead` | `id: Guid` (route) |
| PUT | `/{id}` | Update task | `TaskUpdate` | body: `UpdateTaskRequest` |
| DELETE | `/{id}` | Cancel task | `TaskDelete` | `id: Guid` (route) |
| PUT | `/{id}/assign` | Assign to user | `TaskAssign` | body: `AssignTaskRequest` |
| PUT | `/{id}/unassign` | Unassign | â€” | `id: Guid` (route) |
| PUT | `/{id}/status` | Change status | â€” | body: `ChangeTaskStatusRequest` |
| PUT | `/bulk/status` | Bulk update status | â€” | body: `BulkUpdateTaskStatusRequest` |
| PUT | `/bulk/assign` | Bulk assign tasks | â€” | body: `BulkAssignTaskRequest` |
| POST | `/bulk/cancel` | Bulk cancel tasks | â€” | body: `BulkCancelTasksRequest` |
| POST | `/{id}/complete` | Mark complete | `TaskComplete` | `id: Guid` (route) |
| GET | `/` | List tasks (filtered) | â€” | `?organizationId=&teamId=&status=&priority=&pageNumber=1&pageSize=20` |
| GET | `/my` | Current user's tasks | â€” | `?status=&sortBy=&sortOrder=&pageNumber=1&pageSize=20` |
| GET | `/search` | Search tasks | â€” | query: `SearchTasksRequest` |
| GET | `/overdue` | Overdue tasks | â€” | `?organizationId=&teamId=&assigneeId=` |
| GET | `/statistics` | Task statistics | â€” | `?organizationId=&teamId=` |
| GET | `/{id}/history` | Task change history | â€” | `id: Guid` (route) |
| POST | `/{id}/duplicate` | Duplicate task | â€” | `id: Guid` (route) |
| POST | `/{id}/comments` | Add comment | â€” | body: `AddCommentRequest` |
| PUT | `/{id}/comments/{commentId}` | Update comment | â€” | body: `UpdateCommentRequest` |
| DELETE | `/{id}/comments/{commentId}` | Delete comment | â€” | `commentId: Guid` (route) |
| GET | `/{id}/comments` | List comments | â€” | `?pageNumber=1&pageSize=20` |
| POST | `/{id}/checklist` | Add checklist item | â€” | body: `AddChecklistItemRequest` |
| PUT | `/{id}/checklist/{itemId}/toggle` | Toggle checklist item | â€” | `itemId: Guid` (route) |
| DELETE | `/{id}/checklist/{itemId}` | Delete checklist item | â€” | `itemId: Guid` (route) |
| PUT | `/{id}/checklist/reorder` | Reorder checklist items | â€” | body: `ReorderChecklistItemsRequest` |
| POST | `/{id}/reminder` | Set reminder | â€” | body: `SetReminderRequest` |
| DELETE | `/{id}/reminder` | Remove reminder | â€” | `id: Guid` (route) |
| GET | `/{id}/attachments` | List attachments | â€” | `id: Guid` (route) |
| POST | `/{id}/attachments` | Add attachment | â€” | body: `AddTaskAttachmentRequest` |
| POST | `/{id}/labels` | Add label | â€” | body: `AddLabelRequest` |
| DELETE | `/{id}/labels/{labelId}` | Remove label | â€” | `labelId: Guid` (route) |

---

### Calendar

**Route prefix:** `/api/v1/calendar` | **Auth:** Bearer (all endpoints)

| Method | Route | Description | Parameters |
| -------- | ------- | ------------- | ------------ |
| POST | `/events` | Create event | body: `CreateEventRequest` |
| GET | `/events/{id}` | Get event | `id: Guid` (route) |
| PUT | `/events/{id}` | Update event | body: `UpdateEventRequest` |
| DELETE | `/events/{id}` | Delete event | `id: Guid` (route) |
| GET | `/` | User's events (date range) | `?startDate=&endDate=` |
| POST | `/events/{id}/attendees` | Add attendee | body: `AddAttendeeRequest` |
| DELETE | `/events/{id}/attendees/{userId}` | Remove attendee | `userId: Guid` (route) |
| GET | `/events/{id}/attendees` | List attendees | `id: Guid` (route) |
| PUT | `/events/{id}/respond` | RSVP | body: `RespondToEventRequest` |
| GET | `/conflict-check` | Check time conflicts | `?userId=&startTime=&endTime=` |
| GET | `/availability` | User availability | `?userId=&startDate=&endDate=` |
| GET | `/suggest-times` | Suggest meeting times | `?attendeeIds=&durationMinutes=&startDate=&endDate=` |
| POST | `/leave` | Mark leave/vacation | body: `MarkLeaveRequest` |

---

### Meetings

**Route prefix:** `/api/v1/meetings` | **Auth:** Bearer (all endpoints)

| Method | Route | Description | Parameters |
| -------- | ------- | ------------- | ------------ |
| POST | `/` | Create meeting | body: `CreateMeetingRequest` |
| GET | `/{id}` | Get meeting details | `id: Guid` (route) |
| PUT | `/{id}` | Update meeting | body: `UpdateMeetingRequest` |
| POST | `/{id}/cancel` | Cancel meeting | body: `CancelMeetingRequest` |
| PUT | `/{id}/reschedule` | Reschedule | body: `RescheduleMeetingRequest` |
| POST | `/{id}/start` | Start meeting | `id: Guid` (route) |
| POST | `/{id}/end` | End meeting | `id: Guid` (route) |
| GET | `/` | List meetings | `?startDate=&endDate=&status=` |
| GET | `/search` | Search meetings | query: `SearchMeetingsRequest` |
| GET | `/upcoming` | Upcoming meetings | `?organizationId=&userId=&daysAhead=7` |
| POST | `/{id}/attendees` | Add attendee | body: `AddAttendeeRequest` |
| DELETE | `/{id}/attendees/{userId}` | Remove attendee | `userId: Guid` (route) |
| GET | `/{id}/attendees` | List attendees | `id: Guid` (route) |
| PUT | `/{id}/respond` | RSVP | body: `RespondToMeetingRequest` |
| POST | `/{id}/agenda` | Add agenda item | body: `AddAgendaItemRequest` |
| PUT | `/{id}/agenda/{agendaItemId}` | Update agenda item | body: `UpdateAgendaItemRequest` |
| DELETE | `/{id}/agenda/{agendaItemId}` | Delete agenda item | `agendaItemId: Guid` (route) |
| GET | `/{id}/agenda` | List agenda items | `id: Guid` (route) |
| POST | `/{id}/minutes` | Add meeting minutes | body: `AddMinutesRequest` |
| PUT | `/{id}/minutes` | Update meeting minutes | body: `UpdateMinutesRequest` |

---

### Chat

**Route prefix:** `/api/v1/chat` | **Auth:** Bearer (all endpoints)

| Method | Route | Description | Parameters |
| -------- | ------- | ------------- | ------------ |
| POST | `/rooms` | Create room | body: `CreateRoomRequest` |
| GET | `/rooms` | List user's rooms | â€” |
| PUT | `/rooms/{roomId}` | Update room | body: `UpdateRoomRequest` |
| DELETE | `/rooms/{roomId}` | Delete room | `roomId: Guid` (route) |
| POST | `/rooms/{roomId}/messages` | Send message | body: `SendMessageRequest` |
| GET | `/rooms/{roomId}/messages` | Get message history | `?pageSize=50&beforeMessageId=` (cursor) |
| GET | `/rooms/{roomId}/messages/{parentMessageId}/replies` | Get thread replies | `?pageSize=50&beforeMessageId=` (cursor) |
| GET | `/rooms/{roomId}/search` | Search messages in room | `?searchTerm=&pageSize=50&pageNumber=1` |
| POST | `/rooms/{roomId}/members` | Add member to room | body: `AddRoomMemberRequest` |
| DELETE | `/rooms/{roomId}/members/{userId}` | Remove member | `userId: Guid` (route) |
| GET | `/rooms/{roomId}/members` | List room members | `roomId: Guid` (route) |
| PUT | `/rooms/{roomId}/members/{userId}/role` | Change member role | body: `ChangeMemberRoleRequest` |
| PUT | `/rooms/{roomId}/transfer-creator` | Transfer room creator | body: `TransferCreatorRequest` |
| POST | `/rooms/{roomId}/leave` | Leave room | `roomId: Guid` (route) |
| POST | `/rooms/{roomId}/mute` | Mute room for current user | body: `MuteRoomRequest` |
| DELETE | `/rooms/{roomId}/mute` | Unmute room for current user | `roomId: Guid` (route) |
| PUT | `/rooms/{roomId}/read` | Mark as read | body: `MarkAsReadRequest` |
| PUT | `/messages/{id}` | Edit message | body: `EditMessageRequest` |
| DELETE | `/messages/{id}` | Delete message (soft) | `id: Guid` (route) |
| POST | `/messages/{id}/pin` | Pin message | `id: Guid` (route) |
| DELETE | `/messages/{id}/pin` | Unpin message | `id: Guid` (route) |
| GET | `/rooms/{roomId}/pinned` | List pinned messages | `roomId: Guid` (route) |
| POST | `/messages/{id}/react` | Add reaction | body: `ReactToMessageRequest` |
| DELETE | `/messages/{id}/react` | Remove reaction | `id: Guid` (route) |

---

### User Presence

**Route prefix:** `/api/users/presence` | **Auth:** Bearer (all endpoints)

| Method | Route | Description | Parameters |
| -------- | ------- | ------------- | ------------ |
| GET | `/{userId}` | Get user presence status | `userId: Guid` (route) |
| POST | `/bulk` | Get bulk user presence | body: `List<Guid>` |
| GET | `/online/count` | Online user count | â€” |
| GET | `/online/users` | List online users | â€” |

---

### Notifications

**Route prefix:** `/api/v1/notifications` | **Auth:** Bearer (all endpoints)

| Method | Route | Description | Parameters |
| -------- | ------- | ------------- | ------------ |
| POST | `/send` | Send notification | body: `SendNotificationRequest` |
| GET | `/` | List notifications | `?onlyUnread=false&pageSize=50&pageNumber=1` |
| PUT | `/{id}/read` | Mark as read | `id: Guid` (route) |
| PUT | `/read-all` | Mark all as read | â€” |
| DELETE | `/{id}` | Delete notification | `id: Guid` (route) |
| DELETE | `/clear` | Clear old read notifications | â€” |
| GET | `/unread-count` | Get unread count | â€” |
| PUT | `/settings` | Update notification preferences | body: `UpdateNotificationSettingsRequest` |
| GET | `/settings/{userId}` | Get notification settings | `userId: Guid` (route) |
| GET | `/statistics` | Notification statistics | `?userId=` |

---

### Notification Stream

**Route prefix:** `/api/notifications` | **Auth:** Bearer

| Method | Route | Description | Notes |
| -------- | ------- | ------------- | ------- |
| GET | `/stream` | SSE notification stream | Server-Sent Events, 30s heartbeat, auto-reconnection |

---

### FileStorage

**Route prefix:** `/api/v1/files` | **Auth:** Bearer (all endpoints)

| Method | Route | Description | Parameters |
| -------- | ------- | ------------- | ------------ |
| POST | `/upload` | Upload file (multipart) | `[FromForm]`, max 50MB, `multipart/form-data` |
| GET | `/{id}` | Get file metadata | `id: Guid` (route) |
| GET | `/{id}/download` | Download file | `id: Guid` (route) |
| GET | `/{id}/url` | Get temporary pre-signed URL | `?expiryMinutes=60` |
| PUT | `/{id}` | Update metadata | body: `UpdateFileMetadataRequest` |
| DELETE | `/{id}` | Delete file (soft) | `id: Guid` (route) |
| GET | `/` | List files | `?pageSize=50&pageNumber=1` |
| GET | `/recent` | Recent files | `?pageSize=20&pageNumber=1` |
| POST | `/{id}/share` | Share file | body: `ShareFileRequest` |
| GET | `/entity/{type}/{id}` | Files by entity type/ID | `type: string, id: Guid` (route) |
| GET | `/statistics` | Storage statistics | `?organizationId=` |

---

### AuditLog

**Route prefix:** `/api/v1/audit` | **Auth:** Bearer (Admin only)

| Method | Route | Description | Parameters |
| -------- | ------- | ------------- | ------------ |
| POST | `/` | Log action (internal/system) | body: `LogActionRequest` |
| GET | `/entities/{type}/{id}` | Entity change history | `?pageSize=50&pageNumber=1` |
| GET | `/users/{userId}/activity` | User activity log | `?startDate=&endDate=&pageSize=50&pageNumber=1` |
| GET | `/search` | Search audit logs | `?userId=&entityType=&entityId=&action=&startDate=&endDate=&pageSize=50&pageNumber=1` |
| GET | `/export` | Export (CSV/JSON) | `?userId=&entityType=&entityId=&action=&startDate=&endDate=&format=json` |

---

## GraphQL API

**Endpoint:** `/graphql` (requires authentication)
**Framework:** HotChocolate 15.1.12
**Transport:** HTTP POST + WebSocket (subscriptions)

### Queries (11)

| Field | Return Type | Parameters | Description |
| ------- | ------------- | ------------ | ------------- |
| `tasks` | `PagedTasksResult` | `input: GetTasksInput` | Paginated tasks with filters |
| `myTasks` | `PagedTasksResult` | `status?, pageNumber, pageSize` | Current user's assigned tasks |
| `searchTasks` | `SearchTasksResult` | `input: SearchTasksInput` | Full-text task search |
| `task` | `Task` | `id: Guid` | Task details by ID |
| `user` | `User` | `id: Guid` | User profile by ID |
| `me` | `User` | â€” | Current authenticated user |
| `team` | `Team` | `id: Guid` | Team details by ID |
| `meeting` | `Meeting` | `id: Guid` | Meeting details by ID |
| `upcomingMeetings` | `[UpcomingMeeting]` | `organizationId, days` | Upcoming meetings |
| `organization` | `Organization` | `id: Guid` | Organization details by ID |
| `myOrganizations` | `[OrganizationListItem]` | `pageNumber, pageSize` | Current user's organizations |

### Mutations (10)

| Field | Return Type | Input | Description |
| ------- | ------------- | ------- | ------------- |
| `createTask` | `TaskMutationResult` | `CreateTaskInput` | Create a new task |
| `updateProfile` | `UserMutationResult` | `UpdateProfileInput` | Update current user profile |
| `createTeam` | `TeamMutationResult` | `CreateTeamInput` | Create a new team |
| `createMeeting` | `MeetingMutationResult` | `CreateMeetingInput` | Create a new meeting |
| `bulkUpdateTaskStatus` | `MutationResult` | `BulkUpdateTaskStatusInput` | Bulk update status on multiple tasks |
| `bulkAssignTasks` | `MutationResult` | `BulkAssignTasksInput` | Bulk assign multiple tasks to a user |
| `bulkCancelTasks` | `MutationResult` | `BulkCancelTasksInput` | Bulk cancel multiple tasks |
| `addTaskLabel` | `TaskLabelMutationResult` | `AddTaskLabelInput` | Add a label to a task |
| `removeTaskLabel` | `MutationResult` | `RemoveTaskLabelInput` | Remove a label from a task |
| `reorderTaskChecklist` | `MutationResult` | `ReorderTaskChecklistInput` | Reorder checklist items on a task |

### Subscriptions (9)

| Field | Topic Pattern | Event Type | Description |
| ------- | --------------- | ------------ | ------------- |
| `onTaskUpdated` | `task-updated-{taskId}` | `TaskUpdatedEvent` | Task field changes |
| `onTaskCreated` | `task-created-{organizationId}` | `TaskCreatedEvent` | New task in organization |
| `onTaskStatusChanged` | `task-status-changed-{taskId}` | `TaskStatusChangedEvent` | Task status transitions |
| `onNotificationReceived` | `notification-{userId}` | `NotificationReceivedEvent` | User notifications |
| `onChatMessage` | `chat-message-{roomId}` | `ChatMessageEvent` | New message in chat room |
| `onUserPresenceChanged` | `user-presence` | `UserPresenceEvent` | Online/offline status |
| `onMeetingReminder` | `meeting-reminder-{userId}` | `MeetingReminderEvent` | Meeting reminders |
| `onMeetingStatusChanged` | `meeting-status-{meetingId}` | `MeetingStatusChangedEvent` | Meeting status changes |
| `onMeetingCreated` | `meeting-created-{organizationId}` | `MeetingCreatedEvent` | New meeting in org |

### GraphQL Types

| Type | Source DTO | Description |
| ------ | ----------- | ------------- |
| `User` | `UserProfileDto` | User profile with `fullName`, `teams`, `organizations`, `assignedTasks` relationship fields |
| `Team` | `TeamDetailsDto` | Team with `lead` (via `UsersDataLoader`), `members` relationship fields |
| `TeamListItem` | `TeamListItemDto` | Lightweight team item (used in `User.teams`) |
| `TeamMember` | `TeamMemberDto` | Team member with role and join date |
| `Task` | `TaskListItemDto` | Task with `assignee` field (cross-module via `UsersDataLoader`) |
| `TaskSearchResult` | `TaskSearchResultDto` | Lightweight search result |
| `Organization` | `OrganizationDetailsDto` | Organization with member count |
| `OrganizationListItem` | `OrganizationListItemDto` | Lightweight org item (used in `User.organizations`) |
| `Meeting` | `MeetingDetailsDto` | Meeting with attendees, agenda, action items, and `organizer` (via `UsersDataLoader`) |
| `MeetingAttendee` | `MeetingAttendeeDto` | Attendee with response status |
| `AgendaItem` | `AgendaItemDto` | Meeting agenda item |
| `ActionItem` | `ActionItemDto` | Meeting action item with status |

### DataLoaders (N+1 Prevention)

| DataLoader | Batches | Strategy |
| ------------ | --------- | ---------- |
| `UsersDataLoader` | `Guid â†’ UserProfileDto` | Batch via `GetUsersByIdsQuery` â†’ `IUserRepository.GetByIdsAsync` |
| `TeamsDataLoader` | `Guid â†’ TeamDetailsDto` | Batch via `GetTeamsByIdsQuery` â†’ `ITeamRepository.GetByIdsAsync` |
| `TasksDataLoader` | `Guid â†’ TaskListItemDto` | Batch via `ITasksReadStore.GetTasksByIdsAsync` |
| `OrganizationsDataLoader` | `Guid â†’ OrganizationDetailsDto` | Batch via `IOrganizationReadStore` |
| `MeetingsDataLoader` | `Guid â†’ MeetingDetailsDto` | Batch via `GetMeetingsByIdsQuery` â†’ `IMeetingRepository.GetByIdsAsync` |

---

## GraphQL Usage Examples

### Query Example

```graphql
query GetTasks($input: GetTasksInput) {
  tasks(input: $input) {
    items {
      id
      title
      status
      priority
      assignee {
        id
        email
      }
    }
    totalCount
    pageNumber
    pageSize
  }
}
```

Variables:

```json
{
  "input": {
    "organizationId": "00000000-0000-0000-0000-000000000001",
    "status": "InProgress",
    "pageNumber": 1,
    "pageSize": 20
  }
}
```

### Mutation Example

```graphql
mutation CreateTask($input: CreateTaskInput!) {
  createTask(input: $input) {
    success
    taskId
    errorMessage
  }
}
```

### Subscription Example

```graphql
subscription OnTaskUpdated($taskId: ID!) {
  onTaskUpdated(taskId: $taskId) {
    taskId
    title
    status
    updatedAt
  }
}
```

---

## SignalR Hubs

### ChatHub

**URL:** `/hubs/chat` | **Auth:** Bearer token required | **Rate Limited**

#### Server Methods (NotificationHub)

| Method | Parameters | Description | Rate Limit |
| -------- | ----------- | ------------- | ------------ |
| `JoinRoom` | `roomId: string` | Join chat room group | â€” |
| `LeaveRoom` | `roomId: string` | Leave chat room group | â€” |
| `SendMessage` | `roomId: string, content: string` | Send message (persisted + broadcast) | 30/min |
| `NotifyTyping` | `roomId: string` | Typing indicator (3s debounce) | 120/min |
| `MemberAddedToRoom` | `roomId: string, userId: string` | Notify member added | â€” |
| `RoomMemberRemoved` | `roomId: string, userId: string` | Notify member removed | â€” |
| `RoomMemberLeft` | `roomId: string` | Notify member left | â€” |
| `RoomMessagesRead` | `roomId: string` | Notify messages read | â€” |

#### Client Events (Server â†’ Client)

| Event | Payload | Description |
| ------- | --------- | ------------- |
| `UserOnline` | `{ userId, connectionId }` | User came online |
| `UserOffline` | `{ userId }` | User went offline |
| `ReceiveMessage` | `{ messageId, roomId, senderId, content, sentAt }` | New message |
| `MessageFailed` | `{ error }` | Message send failed |
| `UserTyping` | `{ userId, roomId }` | User is typing |
| `MemberAdded` | `{ roomId, userId }` | Member added to room |
| `MemberRemoved` | `{ roomId, userId }` | Member removed from room |
| `MemberLeft` | `{ roomId, userId }` | Member left room |
| `MessagesRead` | `{ roomId, userId }` | Messages marked as read |
| `MessagePinned` | `{ messageId, chatRoomId, pinnedById, pinnedAt }` | Message pinned in room |
| `MessageUnpinned` | `{ messageId, chatRoomId }` | Message unpinned in room |
| `Mentioned` | `{ messageId, chatRoomId, senderId }` | Mention notification for user |
| `RoomDeleted` | `{ chatRoomId, deletedById }` | Room deleted by creator |

#### Connection Lifecycle

- `OnConnectedAsync` â€” Track user presence via `IConnectionTracker`, broadcast `UserOnline`
- `OnDisconnectedAsync` â€” Remove tracking, broadcast `UserOffline` if no remaining connections

### NotificationHub

**URL:** `/hubs/notifications` | **Auth:** Bearer token required

#### Server Methods (Client â†’ Server)

| Method | Parameters | Description |
| -------- | ------------ | ------------- |
| `JoinUserGroup` | `userId: string` | Join user-specific notification group |
| `LeaveUserGroup` | `userId: string` | Leave user-specific notification group |

---

## Common Patterns

### Pagination

**Request:** `?pageNumber=1&pageSize=20` (defaults vary per endpoint)

**Response Headers:**

- `X-Total-Count` â€” Total matching records
- `X-Page-Number` â€” Current page
- `X-Page-Size` â€” Page size

### Error Responses

All errors follow RFC 7807 ProblemDetails:

```json
{
  "type": "https://tools.ietf.org/html/rfc7807",
  "title": "Validation Error",
  "status": 400,
  "detail": "One or more validation errors occurred.",
  "errors": {
    "Title": ["'Title' must not be empty."]
  }
}
```

### Status Codes

| Code | Meaning |
| ------ | --------- |
| 200 | Success |
| 201 | Created (with `Location` header) |
| 204 | No Content (successful delete/update) |
| 400 | Validation error |
| 401 | Missing or invalid token |
| 403 | Insufficient permissions |
| 404 | Resource not found |
| 409 | Conflict (duplicate, invalid state transition) |
| 429 | Rate limit exceeded |
| 500 | Internal server error |

### Rate Limits

| Group | Limit | Scope |
| ------- | ------- | ------- |
| Default | 100/min | Per-user |
| Auth | 10/min | Per-IP |
| Password Reset | 5/min | Per-IP |
| File Upload | 20/min | Per-user |
| Search | 30/min | Per-user |
| Chat | 60/min | Per-user |
| SignalR SendMessage | 30/min | Per-connection |
| SignalR Typing | 120/min | Per-connection |
