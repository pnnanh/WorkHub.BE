# Module Business Logic Reference

This document consolidates the domain models, business rules, features, and schemas for all 11 modules.

---

## Auth Module

**Schema:** `auth` | **Aggregate Root:** RefreshToken | **Dependencies:** Users

### Domain Model (Auth)

**RefreshToken** â€” Token (hashed, unique), UserId, ExpiresAt, IsRevoked, CreatedAt, RevokedAt?

### Features (Auth)

| Endpoint | Method | Description | Auth |
| ---------- | -------- | ------------- | ------ |
| `/api/v1/auth/register` | POST | Register new user | No |
| `/api/v1/auth/login` | POST | Login (returns JWT + refresh token) | No |
| `/api/v1/auth/verify-email` | POST | Verify email with token | No |
| `/api/v1/auth/refresh` | POST | Refresh access token (token rotation) | No |
| `/api/v1/auth/change-password` | PUT | Change password (revokes all tokens) | Yes |
| `/api/v1/auth/logout` | POST | Logout (revoke refresh token) | Yes |
| `/api/v1/auth/forgot-password` | POST | Request password reset (always returns success) | No |
| `/api/v1/auth/reset-password` | POST | Reset password with token | No |

### Key Business Rules (Auth)

- **Password:** Min 8 chars, 1 uppercase, 1 lowercase, 1 digit, BCrypt hashed.
- **JWT Access Token:** 15 min expiry, HMAC-SHA256, contains UserId/Email/Roles.
- **Refresh Token:** 7 day expiry, one-time use (rotation), max 5 per user.
- **Brute Force Protection:** Account locks after 5 failed login attempts (15 min lockout).
- **Email Enumeration Prevention:** Forgot-password always returns success.
- Change password / reset password â†’ revokes all existing refresh tokens.

### Domain Events (Auth)

`UserRegisteredDomainEvent`, `UserLoggedInDomainEvent`, `EmailVerifiedDomainEvent`, `PasswordChangedDomainEvent`, `PasswordResetRequestedDomainEvent`, `PasswordResetDomainEvent`

### Database Schema (Auth)

```sql
-- auth.RefreshTokens
Id UNIQUEIDENTIFIER PK, Token NVARCHAR(500) UNIQUE, UserId UNIQUEIDENTIFIER,
ExpiresAt DATETIME2, IsRevoked BIT, CreatedAt DATETIME2, RevokedAt DATETIME2?
-- Indexes: Token, UserId, ExpiresAt
```

---

## Users Module

**Schema:** `users` | **Aggregate Root:** User | **Dependencies:** None (foundation module)

### Domain Model (Users)

**User** â€” Email (immutable, ValueObject), FirstName, LastName, PasswordHash, Status (UserStatus), Phone?, Avatar?, Bio?, VerificationToken?, ResetToken?, CreatedAt, UpdatedAt?

**UserStatus:** `Pending` â†’ `Active` â†” `Inactive`, `Active` â†” `Suspended`

### Features (Users)

| Endpoint | Method | Description | Auth |
| ---------- | -------- | ------------- | ------ |
| `/api/v1/users/me` | GET | Current user profile | Yes |
| `/api/v1/users/{id}` | GET | User profile by ID | Yes |
| `/api/v1/users/{id}/profile` | PUT | Update profile (self or admin) | Yes |
| `/api/v1/users/search` | GET | Search users | Yes |
| `/api/v1/users/preferences` | PUT | Update preferences | Yes |
| `/api/v1/users/{id}/preferences` | GET | Get preferences | Yes |
| `/api/v1/users/{id}/activate` | PUT | Activate user (admin only) | Yes |
| `/api/v1/users/{id}` | DELETE | Deactivate user (soft delete) | Yes |
| `/api/v1/users/{id}/suspend` | PUT | Suspend user (admin only) | Yes |
| `/api/v1/users` | GET | List users (paginated) | Yes |

### Key Business Rules (Users)

- Email is immutable after creation, globally unique, validated via `Email` value object.
- Deactivation is soft delete â€” cascades to: remove from orgs/teams, unassign tasks, cancel meetings.
- Only ACTIVE users can log in.
- Pagination mandatory (default 20, max 100).
- Profile updates: self or admin only.

### Domain Events (Users)

`UserProfileUpdatedDomainEvent`, `UserDeactivatedDomainEvent`, `UserActivatedDomainEvent`

### Database Schema (Users)

```sql
-- users.Users
Id UNIQUEIDENTIFIER PK, Email NVARCHAR(255) UNIQUE, FirstName NVARCHAR(100),
LastName NVARCHAR(100), PasswordHash NVARCHAR(500), Status NVARCHAR(20),
PhoneNumber NVARCHAR(20)?, Avatar NVARCHAR(500)?, Bio NVARCHAR(500)?,
VerificationToken NVARCHAR(500)?, ResetToken NVARCHAR(500)?,
CreatedAt DATETIME2, UpdatedAt DATETIME2?, IsDeleted BIT
-- Indexes: Email (unique), Status, VerificationToken, ResetToken
```

---

## Organization Module

**Schema:** `organization` | **Aggregate Root:** Organization | **Dependencies:** Users

### Domain Model (Organization)

**Organization** â€” Name (globally unique), Description?, Industry?, LogoUrl?, Status (Active/Archived), Members (child entities), CreatedAt, UpdatedAt?

**OrganizationMember** â€” OrganizationId, UserId, Role (Owner/Admin/Member), JoinedAt

### Features (Organization)

| Endpoint | Method | Description | Access |
| ---------- | -------- | ------------- | -------- |
| `/api/v1/organizations` | POST | Create org (creator = Owner) | Authenticated |
| `/api/v1/organizations/{id}` | GET | Get details | Member |
| `/api/v1/organizations/{id}` | PUT | Update org | Owner/Admin |
| `/api/v1/organizations/{id}` | DELETE | Archive org (cascade) | Owner |
| `/api/v1/organizations` | GET | List user's orgs | Authenticated |
| `/api/v1/organizations/{id}/members` | POST | Add member | Owner/Admin |
| `/api/v1/organizations/{id}/members/{userId}` | DELETE | Remove member | Owner/Admin |
| `/api/v1/organizations/{id}/members/{userId}/role` | PUT | Change role | Owner |
| `/api/v1/organizations/{id}/members` | GET | List members | Member |
| `/api/v1/organizations/{id}/invite` | POST | Bulk invite | Owner/Admin |
| `/api/v1/organizations/{id}/invitations` | POST | Invite single user | Owner/Admin |
| `/api/v1/organizations/{id}/statistics` | GET | Get stats | Member |
| `/api/v1/organizations/{id}/transfer-ownership` | PUT | Transfer ownership | Owner |
| `/api/v1/organizations/{id}/invitations` | GET | List invitations | Owner/Admin |
| `/api/v1/organizations/{id}/invitations/{inviteId}` | DELETE | Cancel invitation | Owner/Admin |
| `/api/v1/organizations/{id}/invitations/{inviteId}/resend` | POST | Resend invitation | Owner/Admin |
| `/api/v1/organizations/{id}/invitations/{inviteId}/accept` | POST | Accept invitation (contract) | Authenticated |
| `/api/v1/organizations/{id}/invitations/{inviteId}/decline` | POST | Decline invitation (contract) | Authenticated |

### Key Business Rules (Organization)

- Org name globally unique (max 100 chars).
- Creator automatically becomes Owner.
- **Last Owner protection** â€” cannot remove/demote last Owner.
- Archive cascades: archive teams â†’ archive tasks â†’ cancel meetings.
- Only active users can be added as members.
- No unarchive feature (permanent).

### Domain Events (Organization)

`OrganizationCreatedDomainEvent`, `MemberAddedDomainEvent`, `MemberRemovedDomainEvent`, `MemberRoleUpdatedDomainEvent`, `OrganizationArchivedDomainEvent`, `OwnershipTransferredDomainEvent`, `InvitationCreatedDomainEvent`, `InvitationCancelledDomainEvent`, `InvitationResentDomainEvent`, `InvitationAcceptedDomainEvent`, `InvitationDeclinedDomainEvent`

### Database Schema (Organization)

```sql
-- organization.Organizations
Id UNIQUEIDENTIFIER PK, Name NVARCHAR(100) UNIQUE, Description NVARCHAR(500)?,
Industry NVARCHAR(100)?, LogoUrl NVARCHAR(500)?, Status NVARCHAR(20),
CreatedAt DATETIME2, UpdatedAt DATETIME2?

-- organization.OrganizationMembers
Id UNIQUEIDENTIFIER PK, OrganizationId UNIQUEIDENTIFIER FK, UserId UNIQUEIDENTIFIER,
Role NVARCHAR(20), JoinedAt DATETIME2
-- Unique: (OrganizationId, UserId)
```

---

## Teams Module

**Schema:** `teams` | **Aggregate Root:** Team | **Dependencies:** Organization, Users

### Domain Model (Teams)

**Team** â€” OrganizationId, Name (unique per org), Description?, LeadId, Status (Active/Archived), Members (child entities)

**TeamMember** â€” TeamId, UserId, Role (Lead/Member), JoinedAt

### Features (Teams)

| Endpoint | Method | Description | Access |
| ---------- | -------- | ------------- | -------- |
| `/api/v1/teams` | POST | Create team | Org Member |
| `/api/v1/teams/{id}` | GET | Details | Team Member |
| `/api/v1/teams/{id}` | PUT | Update | Lead/Org Admin |
| `/api/v1/teams/{id}` | DELETE | Archive (cascade tasks) | Lead/Org Admin |
| `/api/v1/teams` | GET | List teams | Authenticated |
| `/api/v1/teams/{id}/members` | POST | Add member | Lead/Org Admin |
| `/api/v1/teams/{id}/members/{userId}` | DELETE | Remove member | Lead/Org Admin |
| `/api/v1/teams/{id}/lead` | PUT | Transfer leadership | Lead/Org Admin |
| `/api/v1/teams/{id}/members` | GET | List members | Team Member |
| `/api/v1/teams/{id}/statistics` | GET | Statistics | Team Member |
| `/api/v1/teams/search` | GET | Search teams | Authenticated |
| `/api/v1/teams/{id}/unarchive` | PUT | Unarchive team | Lead/Org Admin |

### Key Business Rules (Teams)

- Team name unique per organization (not globally).
- Lead must be an organization member.
- Cannot remove Lead â€” must transfer leadership first.
- Archive cascades to all team tasks.
- New members must be org members.

### Domain Events (Teams)

`TeamCreatedDomainEvent`, `TeamMemberAddedDomainEvent`, `TeamMemberRemovedDomainEvent`, `TeamLeadTransferredDomainEvent`, `TeamArchivedDomainEvent`

### Database Schema (Teams)

```sql
-- teams.Teams
Id UNIQUEIDENTIFIER PK, OrganizationId UNIQUEIDENTIFIER, Name NVARCHAR(100),
Description NVARCHAR(500)?, LeadId UNIQUEIDENTIFIER, Status NVARCHAR(20),
CreatedAt DATETIME2, UpdatedAt DATETIME2?
-- Unique: (OrganizationId, Name)

-- teams.TeamMembers
Id UNIQUEIDENTIFIER PK, TeamId UNIQUEIDENTIFIER FK, UserId UNIQUEIDENTIFIER,
Role NVARCHAR(20), JoinedAt DATETIME2
-- Unique: (TeamId, UserId)
```

---

## Tasks Module

**Schema:** `tasks` | **Aggregate Root:** Task | **Dependencies:** Organization, Teams, Users

### Domain Model (Tasks)

**Task** â€” OrganizationId, TeamId?, Title (max 200), Description?, Status, Priority, AssigneeId?, DueDate?, CompletedAt?, CreatedById, Comments (child), ChecklistItems (child)

**TaskComment** â€” TaskId, AuthorId, Content (max 2000), CreatedAt, UpdatedAt?

**ChecklistItem** â€” TaskId, Title (max 200), IsCompleted, CompletedAt?, Order

**TaskStatus:** `Todo` â†’ `InProgress` â†’ `InReview` â†’ `Done` | any â†’ `Cancelled`

**TaskPriority:** Low, Medium, High, Urgent

### Features (Tasks)

| Endpoint | Method | Description |
| ---------- | -------- | ------------- |
| `/api/v1/tasks` | POST | Create task |
| `/api/v1/tasks/{id}` | GET | Get details |
| `/api/v1/tasks/{id}` | PUT | Update task |
| `/api/v1/tasks/{id}` | DELETE | Cancel task |
| `/api/v1/tasks/{id}/assign` | PUT | Assign to user |
| `/api/v1/tasks/{id}/unassign` | PUT | Unassign |
| `/api/v1/tasks/{id}/status` | PUT | Change status |
| `/api/v1/tasks/{id}/complete` | POST | Mark complete |
| `/api/v1/tasks/bulk/status` | PUT | Bulk update status |
| `/api/v1/tasks/bulk/assign` | PUT | Bulk assign |
| `/api/v1/tasks/bulk/cancel` | POST | Bulk cancel |
| `/api/v1/tasks` | GET | List (paginated, filtered) |
| `/api/v1/tasks/my` | GET | Current user's tasks |
| `/api/v1/tasks/search` | GET | Search tasks |
| `/api/v1/tasks/overdue` | GET | Overdue tasks |
| `/api/v1/tasks/statistics` | GET | Statistics |
| `/api/v1/tasks/{id}/comments` | POST/PUT/DELETE/GET | Comment CRUD |
| `/api/v1/tasks/{id}/checklist` | POST | Add checklist item |
| `/api/v1/tasks/{id}/checklist/{itemId}/toggle` | PUT | Toggle item |
| `/api/v1/tasks/{id}/checklist/{itemId}` | DELETE | Delete item |
| `/api/v1/tasks/{id}/checklist/reorder` | PUT | Reorder checklist |
| `/api/v1/tasks/{id}/reminder` | POST/DELETE | Set/remove reminder |
| `/api/v1/tasks/{id}/history` | GET | Task history |
| `/api/v1/tasks/{id}/duplicate` | POST | Duplicate task |
| `/api/v1/tasks/{id}/attachments` | GET/POST | Attachments |
| `/api/v1/tasks/{id}/labels` | POST | Add label |
| `/api/v1/tasks/{id}/labels/{labelId}` | DELETE | Remove label |

Total endpoints: 32.

### Key Business Rules (Tasks)

- Status transitions enforced by domain (no skipping steps except â†’ Cancelled).
- Only assignee or team lead can change status.
- Complete requires all checklist items completed (if any exist).
- Overdue detection: `DueDate < now && Status != Done && Status != Cancelled`.
- Duplicate creates a new task with same properties (new ID, status = Todo).

### Domain Events (Tasks)

`TaskCreatedDomainEvent`, `TaskAssignedDomainEvent`, `TaskStatusChangedDomainEvent`, `TaskCompletedDomainEvent`, `TaskCommentAddedDomainEvent`

### Database Schema (Tasks)

```sql
-- tasks.Tasks
Id UNIQUEIDENTIFIER PK, OrganizationId UNIQUEIDENTIFIER, TeamId UNIQUEIDENTIFIER?,
Title NVARCHAR(200), Description NVARCHAR(MAX)?, Status NVARCHAR(20),
Priority NVARCHAR(20), AssigneeId UNIQUEIDENTIFIER?, DueDate DATETIME2?,
CompletedAt DATETIME2?, CreatedById UNIQUEIDENTIFIER,
CreatedAt DATETIME2, UpdatedAt DATETIME2?, IsDeleted BIT
-- Indexes: AssigneeId+Status, TeamId+Status, DueDate+Status, OrganizationId

-- tasks.TaskComments
Id UNIQUEIDENTIFIER PK, TaskId UNIQUEIDENTIFIER FK, AuthorId UNIQUEIDENTIFIER,
Content NVARCHAR(2000), CreatedAt DATETIME2, UpdatedAt DATETIME2?

-- tasks.ChecklistItems
Id UNIQUEIDENTIFIER PK, TaskId UNIQUEIDENTIFIER FK, Title NVARCHAR(200),
IsCompleted BIT, CompletedAt DATETIME2?, [Order] INT
```

---

## Calendar Module

**Schema:** `calendar` | **Aggregate Root:** CalendarEvent | **Dependencies:** Users

### Domain Model (Calendar)

**CalendarEvent** â€” CreatorId, Title (max 200), Description?, StartTime, EndTime, EventType, Location?, IsAllDay, Attendees (child entities)

**EventAttendee** â€” EventId, UserId, ResponseStatus (Pending/Accepted/Declined/Tentative), RespondedAt?

**EventType:** Meeting, Personal, Leave, TaskDeadline

**LeaveType:** Annual, Sick, Unpaid

### Features (Calendar)

| Endpoint | Method | Description |
| ---------- | -------- | ------------- |
| `/api/v1/calendar/events` | POST | Create event |
| `/api/v1/calendar/events/{id}` | GET/PUT/DELETE | Event CRUD |
| `/api/v1/calendar` | GET | User's events (date range) |
| `/api/v1/calendar/events/{id}/attendees` | POST/DELETE/GET | Attendee management |
| `/api/v1/calendar/events/{id}/respond` | PUT | RSVP |
| `/api/v1/calendar/conflict-check` | GET | Check time conflicts |
| `/api/v1/calendar/availability` | GET | User availability |
| `/api/v1/calendar/suggest-times` | GET | Suggest meeting times |
| `/api/v1/calendar/leave` | POST | Mark leave/vacation |

Total endpoints: 13.

### Key Business Rules (Calendar)

- EndTime must be > StartTime.
- Overlap detection for same user.
- Cannot modify attendees after event starts.
- Creator is implicitly the owner (not added as attendee).
- Suggest-times algorithm finds common free slots for all attendees.

### Domain Events (Calendar)

`CalendarEventCreatedDomainEvent`, `CalendarEventUpdatedDomainEvent`, `CalendarEventDeletedDomainEvent`, `AttendeeAddedDomainEvent`, `AttendeeRespondedDomainEvent`, `LeaveMarkedDomainEvent`

### Database Schema (Calendar)

```sql
-- calendar.CalendarEvents
Id UNIQUEIDENTIFIER PK, CreatorId UNIQUEIDENTIFIER, Title NVARCHAR(200),
Description NVARCHAR(2000)?, StartTime DATETIME2, EndTime DATETIME2,
EventType NVARCHAR(20), Location NVARCHAR(200)?, IsAllDay BIT,
CreatedAt DATETIME2, UpdatedAt DATETIME2?
-- Indexes: CreatorId, StartTime, EndTime, EventType

-- calendar.EventAttendees
Id UNIQUEIDENTIFIER PK, EventId UNIQUEIDENTIFIER FK, UserId UNIQUEIDENTIFIER,
ResponseStatus NVARCHAR(20), AddedAt DATETIME2, RespondedAt DATETIME2?
-- Unique: (EventId, UserId)
```

---

## Meetings Module

**Schema:** `meetings` | **Aggregate Root:** Meeting | **Dependencies:** Calendar, Users

### Domain Model (Meetings)

**Meeting** â€” OrganizerId, Title, Description?, StartTime, EndTime, ActualStartTime?, ActualEndTime?, Status (MeetingStatus), Location?, MeetingUrl?, Minutes?, Attendees (child), AgendaItems (child), ActionItems (child)

**MeetingStatus:** `Scheduled` â†’ `InProgress` â†’ `Completed` | `Scheduled` â†’ `Cancelled`

**MeetingAttendee** â€” MeetingId, UserId, ResponseStatus, IsRequired

**AgendaItem** â€” MeetingId, Title, Description?, Duration?, Order

### Features (Meetings)

| Endpoint | Method | Description |
| ---------- | -------- | ------------- |
| `/api/v1/meetings` | POST | Create meeting |
| `/api/v1/meetings/{id}` | GET/PUT | Meeting details/update |
| `/api/v1/meetings/{id}/cancel` | POST | Cancel meeting |
| `/api/v1/meetings` | GET | List meetings (paginated) |
| `/api/v1/meetings/search` | GET | Search meetings |
| `/api/v1/meetings/upcoming` | GET | Upcoming meetings |
| `/api/v1/meetings/{id}/attendees` | POST/DELETE/GET | Attendee management |
| `/api/v1/meetings/{id}/respond` | PUT | RSVP |
| `/api/v1/meetings/{id}/agenda` | POST/PUT/DELETE/GET | Agenda CRUD |
| `/api/v1/meetings/{id}/start` | POST | Start meeting |
| `/api/v1/meetings/{id}/end` | POST | End meeting |
| `/api/v1/meetings/{id}/minutes` | POST/PUT | Minutes CRUD |
| `/api/v1/meetings/{id}/reschedule` | PUT | Reschedule |

Total endpoints: 20.

### Key Business Rules (Meetings)

- At least 1 attendee required.
- Can start Â± 5 minutes from scheduled time.
- Only organizer can start/end meeting.
- Cross-module conflict checks run against Calendar and Meetings schedules.
- Attendees can only be modified before meeting starts.

### Domain Events (Meetings)

`MeetingCreatedDomainEvent`, `MeetingStartedDomainEvent`, `MeetingEndedDomainEvent`, `MeetingCancelledDomainEvent`, `MeetingRescheduledDomainEvent`, `AttendeeAddedDomainEvent`, `AttendeeRespondedDomainEvent`

### Database Schema (Meetings)

```sql
-- meetings.Meetings
Id UNIQUEIDENTIFIER PK, OrganizerId UNIQUEIDENTIFIER, Title NVARCHAR(200),
Description NVARCHAR(2000)?, StartTime DATETIME2, EndTime DATETIME2,
ActualStartTime DATETIME2?, ActualEndTime DATETIME2?, Status NVARCHAR(20),
Location NVARCHAR(200)?, MeetingUrl NVARCHAR(500)?, Minutes NVARCHAR(MAX)?,
CreatedAt DATETIME2, UpdatedAt DATETIME2?
-- Indexes: StartTime+Status, OrganizerId+StartTime

-- meetings.MeetingAttendees
Id UNIQUEIDENTIFIER PK, MeetingId UNIQUEIDENTIFIER FK, UserId UNIQUEIDENTIFIER,
ResponseStatus NVARCHAR(20), IsRequired BIT
-- Unique: (MeetingId, UserId)

-- meetings.AgendaItems
Id UNIQUEIDENTIFIER PK, MeetingId UNIQUEIDENTIFIER FK, Title NVARCHAR(200),
Description NVARCHAR(1000)?, Duration INT?, [Order] INT
```

---

## Chat Module

**Schema:** `chat` | **Aggregate Roots:** ChatRoom, Message | **Dependencies:** Users, Teams

### Domain Model (Chat)

**ChatRoom** â€” Name?, Type (Direct/Group/Channel), CreatorId, Members (child entities)

**Message** â€” RoomId, SenderId, Content (max 5000), SentAt, IsEdited, IsDeleted, Reactions (child entities)

**RoomMember** â€” RoomId, UserId, Role (Creator/Admin/Member), JoinedAt, LastReadMessageId?

**MessageReaction** â€” MessageId, UserId, Reaction (ThumbsUp/Heart/Laugh/Wow/Sad/Angry)

### Features (Chat)

| Endpoint | Method | Description |
| ---------- | -------- | ------------- |
| `/api/v1/chat/rooms` | POST/GET | Create/list rooms |
| `/api/v1/chat/rooms/{id}` | PUT/DELETE | Update or delete room |
| `/api/v1/chat/rooms/{id}/members` | POST/DELETE/GET | Member management |
| `/api/v1/chat/rooms/{id}/members/{userId}/role` | PUT | Change member role |
| `/api/v1/chat/rooms/{id}/transfer-creator` | PUT | Transfer room creator |
| `/api/v1/chat/rooms/{id}/messages` | POST/GET | Send/get messages |
| `/api/v1/chat/rooms/{id}/messages/{parentMessageId}/replies` | GET | Thread replies |
| `/api/v1/chat/messages/{id}` | PUT/DELETE | Edit/delete message |
| `/api/v1/chat/messages/{id}/pin` | POST/DELETE | Pin or unpin message |
| `/api/v1/chat/rooms/{id}/search` | GET | Search messages |
| `/api/v1/chat/rooms/{id}/pinned` | GET | Pinned messages |
| `/api/v1/chat/messages/{id}/react` | POST/DELETE | Add/remove reaction |
| `/api/v1/chat/rooms/{id}/leave` | POST | Leave room |
| `/api/v1/chat/rooms/{id}/mute` | POST/DELETE | Mute or unmute room |
| `/api/v1/chat/rooms/{id}/read` | PUT | Mark as read |

Total endpoints: 24.

### Real-Time (SignalR Hub: `/hubs/chat`)

| Event | Description |
| ------- | ------------- |
| `ReceiveMessage` | New message broadcast to room |
| `MessageEdited` | Edit notification |
| `MessageDeleted` | Delete notification |
| `UserTyping` | Typing indicator |
| `MessageReaction` | New reaction |

### Key Business Rules (Chat)

- **DIRECT rooms:** Exactly 2 members, no name required.
- **GROUP rooms:** â‰¥2 members, name required, creator is admin.
- **CHANNEL rooms:** â‰¥2 members, public visibility.
- Edit messages within 1 hour only (sender only).
- Delete messages within 24 hours only (soft delete).
- Cannot remove room creator â€” must transfer first.
- Cursor-based pagination for message history (reverse chronological).

### Domain Events (Chat)

`ChatRoomCreatedDomainEvent`, `MessageSentDomainEvent`, `MessageEditedDomainEvent`, `MessageDeletedDomainEvent`, `RoomMemberAddedDomainEvent`, `RoomCreatorTransferredDomainEvent`

### Database Schema (Chat)

```sql
-- chat.ChatRooms
Id UNIQUEIDENTIFIER PK, Name NVARCHAR(100)?, Type NVARCHAR(20),
CreatorId UNIQUEIDENTIFIER, CreatedAt DATETIME2
-- Indexes: CreatorId, Type

-- chat.Messages
Id UNIQUEIDENTIFIER PK, RoomId UNIQUEIDENTIFIER FK, SenderId UNIQUEIDENTIFIER,
Content NVARCHAR(5000), SentAt DATETIME2, IsEdited BIT, EditedAt DATETIME2?,
IsDeleted BIT, DeletedAt DATETIME2?
-- Indexes: (RoomId, SentAt DESC), SenderId

-- chat.RoomMembers
RoomId UNIQUEIDENTIFIER FK, UserId UNIQUEIDENTIFIER, Role NVARCHAR(20),
JoinedAt DATETIME2, LastReadMessageId UNIQUEIDENTIFIER?
-- Unique: (RoomId, UserId)

-- chat.MessageReactions
MessageId UNIQUEIDENTIFIER FK, UserId UNIQUEIDENTIFIER, Reaction NVARCHAR(20)
-- Unique: (MessageId, UserId, Reaction)
```

---

## Notifications Module

**Schema:** `notifications` | **Aggregate Root:** Notification | **Dependencies:** All modules (event subscriber)

### Domain Model (Notifications)

**Notification** â€” UserId (recipient), Title, Message, Type (NotificationType), Priority, SourceEntityId?, ReadAt?, IsDeleted, CreatedAt

**NotificationType:** TaskAssigned, TaskStatusChanged, TaskCommentAdded, MeetingScheduled, MeetingRescheduled, MeetingReminder, MeetingStarted, TeamInvitation, OrganizationInvitation, Mention, PasswordReset, EmailVerification, MessageReceived, FileUploaded, System

### Features (Notifications)

| Endpoint | Method | Description |
| ---------- | -------- | ------------- |
| `/api/v1/notifications` | GET | List notifications |
| `/api/v1/notifications/send` | POST | Send notification |
| `/api/v1/notifications/{id}/read` | PUT | Mark as read |
| `/api/v1/notifications/read-all` | PUT | Mark all as read |
| `/api/v1/notifications/{id}` | DELETE | Delete notification |
| `/api/v1/notifications/clear` | DELETE | Clear old read notifications |
| `/api/v1/notifications/unread-count` | GET | Get unread count |
| `/api/v1/notifications/settings` | PUT | Update preferences |
| `/api/v1/notifications/settings/{userId}` | GET | Get settings |
| `/api/v1/notifications/statistics` | GET | Statistics |
| `/api/notifications/stream` | GET | SSE notification stream |

Total endpoints: 11.

### Real-Time (Notifications)

- **SignalR Hub:** `/hubs/notifications` â€” `ReceiveNotification`, `UnreadCountChanged`
- **SSE Stream:** `GET /api/notifications/stream` â€” Server-Sent Events with heartbeat (30s)

### Key Business Rules (Notifications)

- Notifications triggered by domain events from other modules (not direct creation).
- Auto-cleanup: delete read notifications > 30 days.
- SSE supports automatic reconnection and multi-device connections per user.
- Priority determines urgency for UI display.

### Domain Event Subscriptions

| Source Event | Notification |
| ------------- | ------------- |
| `TaskAssignedDomainEvent` | "Task assigned to you" |
| `MeetingCreatedDomainEvent` | "Meeting invitation" |
| `TeamMemberAddedDomainEvent` | "Added to team" |
| `MemberAddedDomainEvent` | "Added to organization" |
| `MessageSentDomainEvent` | "New message" (if mentioned) |

### Database Schema (Notifications)

```sql
-- notifications.Notifications
Id UNIQUEIDENTIFIER PK, UserId UNIQUEIDENTIFIER, Title NVARCHAR(200),
Message NVARCHAR(1000), Type NVARCHAR(50), Priority NVARCHAR(20),
SourceEntityId UNIQUEIDENTIFIER?, ReadAt DATETIME2?, IsDeleted BIT,
CreatedAt DATETIME2
-- Indexes: (UserId, IsDeleted), (UserId, ReadAt), CreatedAt DESC, Type
```

---

## FileStorage Module

**Schema:** `filestorage` | **Aggregate Root:** FileRecord | **Dependencies:** Users

### Domain Model (FileStorage)

**FileRecord** â€” FileName, OriginalName, ContentType, Size (bytes), StoragePath, EntityType, EntityId, UploadedById, Status (Uploading/Available/Deleted/Quarantined), Hash (SHA-256), UploadedAt

**FileEntityType:** UserAvatar, TaskAttachment, CommentAttachment, OrganizationLogo, ChatMessage

### Features (FileStorage)

| Endpoint | Method | Description |
| ---------- | -------- | ------------- |
| `/api/v1/files/upload` | POST | Upload file (multipart) |
| `/api/v1/files/{id}` | GET | File metadata |
| `/api/v1/files/{id}/download` | GET | Download file |
| `/api/v1/files/{id}/url` | GET | Temporary pre-signed URL |
| `/api/v1/files/{id}` | PUT | Update metadata |
| `/api/v1/files/{id}` | DELETE | Delete file (soft) |
| `/api/v1/files` | GET | List files |
| `/api/v1/files/recent` | GET | Recent files |
| `/api/v1/files/{id}/share` | POST | Share file |
| `/api/v1/files/entity/{type}/{id}` | GET | Files by entity |
| `/api/v1/files/statistics` | GET | Storage statistics |

Total endpoints: 11.

### Key Business Rules (FileStorage)

- Max file size: 50MB.
- File type whitelist (configurable allowed extensions).
- Files must be associated with an entity (EntityType + EntityId).
- Soft delete initially; physical deletion scheduled after 7-day grace period.
- Access control based on entity membership (e.g., task attachment â†’ team member access).

### Storage Strategy

- **Local dev:** `App_Data/Uploads/{EntityType}/{Date}/{Guid}_{FileName}`
- **Production:** Azure Blob / S3 with pre-signed URLs (60 min expiry)

### Database Schema (FileStorage)

```sql
-- filestorage.FileRecords
Id UNIQUEIDENTIFIER PK, FileName NVARCHAR(255), OriginalName NVARCHAR(255),
ContentType NVARCHAR(100), Size BIGINT, StoragePath NVARCHAR(500),
EntityType NVARCHAR(50), EntityId UNIQUEIDENTIFIER, UploadedById UNIQUEIDENTIFIER,
Status NVARCHAR(20), Hash NVARCHAR(100)?, UploadedAt DATETIME2
-- Indexes: (EntityType, EntityId), UploadedById
```

---

## AuditLog Module

**Schema:** `auditlog` | **Aggregate Root:** AuditLogEntry | **Dependencies:** All modules (event subscriber)

### Domain Model (AuditLog)

**AuditLogEntry** â€” UserId, UserEmail (snapshot), Action (AuditAction), EntityType, EntityId, OldValues (JSON)?, NewValues (JSON)?, IpAddress?, UserAgent?, Timestamp, AdditionalData (JSON)?

**AuditAction:** Create, Update, Delete, Login, Logout, Assign, Remove, Archive, Restore, StatusChange, PasswordChange, RoleChange

### Features (AuditLog)

| Endpoint | Method | Description | Access |
| ---------- | -------- | ------------- | -------- |
| `/api/v1/audit` | POST | Log action (internal) | System |
| `/api/v1/audit/entities/{type}/{id}` | GET | Entity change history | Admin |
| `/api/v1/audit/users/{userId}/activity` | GET | User activity log | Admin |
| `/api/v1/audit/search` | GET | Search audit logs | Admin |
| `/api/v1/audit/export` | GET | Export (CSV/JSON) | Admin |

Total endpoints: 5.

### Key Business Rules (AuditLog)

- Records are **immutable** â€” no UPDATE/DELETE at application level.
- Sensitive data (passwords, tokens) must be redacted before logging.
- Triggered by domain events from all modules.
- Retention policy: 1 year (configurable).
- Admin-only access for all queries.

### Database Schema (AuditLog)

```sql
-- auditlog.AuditLogs
Id UNIQUEIDENTIFIER PK, UserId UNIQUEIDENTIFIER, UserEmail NVARCHAR(255),
Action NVARCHAR(50), EntityType NVARCHAR(100), EntityId UNIQUEIDENTIFIER,
OldValues NVARCHAR(MAX)?, NewValues NVARCHAR(MAX)?,
IpAddress NVARCHAR(45)?, UserAgent NVARCHAR(500)?,
Timestamp DATETIME2, AdditionalData NVARCHAR(MAX)?
-- Indexes: (EntityType, EntityId), UserId, Timestamp, Action
```

---

## Cross-Module Event Map

| Source Module | Event | Consumed By |
| --------------- | ------- | ------------- |
| Auth | UserRegistered | Users, Notifications, AuditLog |
| Auth | PasswordChanged | Notifications, AuditLog |
| Users | UserDeactivated | Organization, Teams, Tasks, Meetings, AuditLog |
| Users | UserProfileUpdated | AuditLog |
| Organization | MemberRemoved | Teams, Tasks, Notifications, AuditLog |
| Organization | OrgArchived | Teams, Tasks, Meetings, Notifications, AuditLog |
| Teams | TeamMemberRemoved | Tasks, Notifications, AuditLog |
| Teams | TeamArchived | Tasks, Notifications, AuditLog |
| Tasks | TaskAssigned | Notifications, AuditLog |
| Tasks | TaskCompleted | Notifications, AuditLog |
| Meetings | MeetingCreated | Calendar, Notifications, AuditLog |
| Chat | MessageSent | Notifications (if mentioned), AuditLog |
| FileStorage | FileUploaded | Notifications, AuditLog |

---

## ER Diagram (Simplified)

```mermaid
erDiagram
    Users ||--o{ RefreshTokens : has
    Users ||--o{ OrganizationMembers : joins
    Organizations ||--o{ OrganizationMembers : contains
    Organizations ||--o{ Teams : owns
    Teams ||--o{ TeamMembers : contains
    Organizations ||--o{ Tasks : owns
    Teams ||--o{ Tasks : groups
    Tasks ||--o{ TaskComments : has
    Tasks ||--o{ ChecklistItems : has
    Users ||--o{ TaskComments : writes
    Meetings ||--o{ MeetingAttendees : has
    Meetings ||--o{ AgendaItems : has
    Users ||--o{ MeetingAttendees : attends
    CalendarEvents ||--o{ EventAttendees : has
    ChatRooms ||--o{ Messages : contains
    ChatRooms ||--o{ RoomMembers : has
    Messages ||--o{ MessageReactions : has
    Users ||--o{ Messages : sends
    Users ||--o{ Notifications : receives
    Users ||--o{ AuditLogs : produces
    Users ||--o{ FileRecords : uploads
```

---

## Schema Architecture (Detailed)

```mermaid
graph TB
    subgraph Identity
        U[users.Users]
        RT[auth.RefreshTokens]
    end

    subgraph Org
        O[organization.Organizations]
        OM[organization.OrganizationMembers]
        T[teams.Teams]
        TM[teams.TeamMembers]
    end

    subgraph Work
        TK[tasks.Tasks]
        TC[tasks.TaskComments]
        CI[tasks.ChecklistItems]
    end

    subgraph Schedule
        CE[calendar.CalendarEvents]
        EA[calendar.EventAttendees]
        M[meetings.Meetings]
        MA[meetings.MeetingAttendees]
        AG[meetings.AgendaItems]
    end

    subgraph Communication
        CR[chat.ChatRooms]
        RM[chat.RoomMembers]
        MSG[chat.Messages]
        RX[chat.MessageReactions]
    end

    subgraph Support
        N[notifications.Notifications]
        F[filestorage.FileRecords]
        A[auditlog.AuditLogs]
    end

    U --> RT
    U --> OM
    O --> OM
    O --> T
    T --> TM
    O --> TK
    T --> TK
    TK --> TC
    TK --> CI
    CE --> EA
    M --> MA
    M --> AG
    CR --> RM
    CR --> MSG
    MSG --> RX
    U --> N
    U --> F
    U --> A
```

---

## Module Dependency (Runtime)

```mermaid
graph LR
    Auth --> Users
    Organization --> Users
    Teams --> Organization
    Teams --> Users
    Tasks --> Teams
    Tasks --> Organization
    Tasks --> Users
    Calendar --> Users
    Meetings --> Calendar
    Meetings --> Users
    Chat --> Users
    Chat --> Teams
    Notifications --> Auth
    Notifications --> Users
    Notifications --> Tasks
    Notifications --> Meetings
    FileStorage --> Users
    AuditLog --> Auth
    AuditLog --> Users
    AuditLog --> Organization
    AuditLog --> Teams
    AuditLog --> Tasks
    AuditLog --> Meetings
    AuditLog --> Chat
    AuditLog --> FileStorage
```
