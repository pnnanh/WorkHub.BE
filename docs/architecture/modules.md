# WorkHub.BE — Module Analysis

## Overview

WorkHub.BE has 11 business modules each following a strict four-layer structure:

```plaintext
<Module>.Domain          → Aggregates, entities, value objects, domain events, repository interfaces
<Module>.Application     → Commands, queries, handlers, validators, DTOs, read-store contracts
<Module>.Infrastructure  → EF Core DbContext, repository implementations, read stores
<Module>.API             → Controllers (thin), module DI registration
```

---

## Module 01: Auth

**Responsibility:** User authentication — credential verification, JWT/refresh-token lifecycle, login-attempt tracking, account lockout.

### Exposed API (`/api/v1/auth`)

| Verb | Route              | Operation                                  |
| ---- | ------------------ | ------------------------------------------ |
| POST | `/register`        | Create account (delegates to Users module) |
| POST | `/login`           | Issue JWT + refresh token                  |
| POST | `/refresh`         | Rotate refresh token                       |
| POST | `/logout`          | Revoke refresh token                       |
| POST | `/revoke-all`      | Revoke all user tokens                     |
| POST | `/forgot-password` | Initiate password reset                    |
| POST | `/reset-password`  | Complete password reset                    |
| POST | `/verify-email`    | Confirm email with token                   |

### Domain Aggregates

- **`RefreshToken`** — 7-day validity, max 5 active per user, `RowVersion` for replay-attack prevention
- **`LoginAttempt`** — tracks per-user failed attempts; 5 failures in 15-minute window → account lockout

### Key Application Flows

- **Login** → validate credentials via `IUserIdentityIntegrationService.AuthenticateAsync` → check lockout → resolve org membership roles → issue JWT + RefreshToken
- **Token Refresh** → validate refresh token (RowVersion check) → rotate → re-issue JWT
- **Password Reset** → generate token → send email → validate + change via `IUserIdentityIntegrationService.ResetPasswordAsync`
- **Permissions query** → cached at `cache:auth:permissions:{userId}` (TTL: 2 min)

### Inbound Dependencies

- `SharedKernel.IUserIdentityIntegrationService` (for password operations)
- `SharedKernel.IOrganizationMembershipIntegrationService` (for role resolution at login)
- `SharedKernel.ICurrentUserService` (JWT context)

### Outbound Events Published

- None directly; auth operations trigger `ITokenRevocationService` which writes to Redis blacklist

### DB Schema (`auth`)

- `LoginAttempts` (UserId, CreatedAt, IsSuccessful)
- `RefreshTokens` (Id, UserId, Token, ExpiresAt, RevokedAt, RowVersion)

### Risks

- Permission cache TTL (2 min) creates a staleness window after role changes
- Login lockout state is only in DB — no distributed lockout coordination (multiple WebApi instances)

---

## Module 02: Users

**Responsibility:** User profile management, lifecycle state (Pending → Active → Inactive/Suspended), email verification.

### Exposed API (`/api/v1/users`)

| Verb | Route            | Operation                |
| ---- | ---------------- | ------------------------ |
| GET  | `/me`            | Current user profile     |
| PUT  | `/me`            | Update profile           |
| GET  | `/{userId}`      | Get user by ID           |
| POST | `/activate`      | Activate account (admin) |
| POST | `/suspend`       | Suspend user (admin)     |
| POST | `/deactivate`    | Deactivate user          |
| POST | `/upload-avatar` | Upload profile avatar    |

### Domain Aggregates

- **`User`** — Email (complex property), DisplayName, AvatarUrl, Status enum (Pending/Active/Inactive/Suspended), PasswordHash (500 chars, PBKDF2/SHA256 600k iterations)

### Status Lifecycle

```plaintext
[Created] → Pending → Active (email verified) → Inactive | Suspended
                   ↑_______reactivate___________↑
```

### Integration Events Published

- `UserRegisteredIntegrationEvent` → consumed by Notifications module (welcome email)
- `UserProfileUpdatedIntegrationEvent` → consumed by any module caching user data
- `UserDeactivatedIntegrationEvent` → consumed by Organization, Teams, Tasks, Meetings modules

### DB Schema (`users`)

- `Users` (Id, Email_Value [unique], DisplayName, AvatarUrl, Status, IsDeleted, PasswordHash, RowVersion)

### Risks

- User suspension is a flag only — suspended user's active JWT tokens remain valid until TTL unless `ITokenRevocationService.RevokeUserTokensAsync` is called
- Avatar upload goes through `FileStorage` module integration service

---

## Module 03: Organization

**Responsibility:** Organization creation and lifecycle, member management, invitations, role assignment, organization-level archiving.

### Exposed API (`/api/v1/organizations`)

| Verb   | Route                            | Operation                |
| ------ | -------------------------------- | ------------------------ |
| POST   | `/`                              | Create organization      |
| GET    | `/{orgId}`                       | Get organization         |
| PUT    | `/{orgId}`                       | Update organization      |
| POST   | `/{orgId}/archive`               | Archive organization     |
| GET    | `/{orgId}/members`               | List members (paginated) |
| POST   | `/{orgId}/members`               | Add member               |
| DELETE | `/{orgId}/members/{userId}`      | Remove member            |
| PUT    | `/{orgId}/members/{userId}/role` | Change member role       |
| POST   | `/{orgId}/invitations`           | Send invitation          |
| GET    | `/{orgId}/invitations`           | List invitations         |
| DELETE | `/{orgId}/invitations/{invId}`   | Cancel invitation        |
| POST   | `/invitations/{token}/accept`    | Accept invitation        |

### Domain Aggregates

- **`Organization`** — has `_members: List<OrganizationMember>` + `_invitations: List<Invitation>` as private navigation collections; enforces owner-protection invariant (cannot remove last owner), auto-promotes an admin to owner when last owner is removed

### Invariants Enforced

- Member uniqueness (OrgId + UserId unique constraint in DB)
- Invitation deduplication (no duplicate pending invitations per email)
- Invitation expiry (7 days)
- Owner count protection

### Role Hierarchy

Owner(5) → Admin(4) → Manager(3) → Member(2) → Guest(1)

### Integration Events Published

- `OrganizationCreatedIntegrationEvent`
- `OrganizationArchivedIntegrationEvent`
- `MemberAddedToOrganizationIntegrationEvent` → triggers cache invalidation
- `MemberRemovedFromOrganizationIntegrationEvent` → triggers auth permission cache invalidation + Teams/Tasks cleanup

### Inbound Integration Service

- `IOrganizationMembershipIntegrationService` — implemented by `Organization.Infrastructure`, consumed by ALL other modules

### DB Schema (`organization`)

- `Organizations` (Id, Name, Slug, AvatarUrl, IsArchived, RowVersion)
- `OrganizationMembers` (Id, OrganizationId, UserId, Role, JoinedAt, RowVersion) [unique: OrgId+UserId]
- `Invitations` (Id, OrganizationId, InvitedEmail, Token, ExpiresAt, Status)

---

## Module 04: Teams

**Responsibility:** Team management within organizations — team CRUD, membership, lead assignment, archiving.

### Exposed API (`/api/v1/organizations/{orgId}/teams`)

| Verb   | Route                        | Operation              |
| ------ | ---------------------------- | ---------------------- |
| POST   | `/`                          | Create team            |
| GET    | `/`                          | List teams (paginated) |
| GET    | `/{teamId}`                  | Get team details       |
| PUT    | `/{teamId}`                  | Update team            |
| POST   | `/{teamId}/archive`          | Archive team           |
| POST   | `/{teamId}/members`          | Add member to team     |
| DELETE | `/{teamId}/members/{userId}` | Remove member          |
| PUT    | `/{teamId}/lead`             | Transfer lead          |

### Domain Aggregates

- **`Team`** — has `LeadUserId`, `IsArchived`, collection of `TeamMember`; enforces lead-replacement on member removal (if removed member was lead, lead is unset or auto-replaced by next available member)

### Outbound Events Published

- `TeamMemberAddedIntegrationEvent`
- `TeamMemberRemovedIntegrationEvent`
- `TeamArchivedIntegrationEvent`

### Inbound Events Consumed

- `MemberRemovedFromOrganizationIntegrationEvent` → removes from all teams in that org
- `OrganizationArchivedIntegrationEvent` → archives all org teams
- `UserDeactivatedIntegrationEvent` → removes from teams

### Integration Services Used

- `IOrganizationMembershipIntegrationService` (validates org membership before adding to team)

### DB Schema (`teams`)

- `Teams` (Id, OrgId, Name, Description, LeadUserId, IsArchived, RowVersion)
- `TeamMembers` (Id, TeamId_FK, UserId, JoinedAt) [unique: TeamId+UserId]

---

## Module 05: Tasks

**Responsibility:** Task lifecycle, assignment, comments, checklist items, labels, dependencies (DAG), reminders, search, statistics.

### Exposed API (`/api/v1/organizations/{orgId}/tasks`)

| Verb   | Route                            | Operation                        |
| ------ | -------------------------------- | -------------------------------- |
| POST   | `/`                              | Create task                      |
| GET    | `/`                              | List tasks (paginated, filtered) |
| GET    | `/{taskId}`                      | Get task details                 |
| PUT    | `/{taskId}`                      | Update task                      |
| DELETE | `/{taskId}`                      | Delete task (soft)               |
| POST   | `/{taskId}/assign`               | Assign task                      |
| POST   | `/{taskId}/unassign`             | Unassign task                    |
| PUT    | `/{taskId}/status`               | Change task status               |
| POST   | `/{taskId}/comments`             | Add comment                      |
| DELETE | `/{taskId}/comments/{commentId}` | Delete comment                   |
| POST   | `/{taskId}/checklist`            | Add checklist item               |
| PUT    | `/{taskId}/checklist/{itemId}`   | Update checklist item            |
| DELETE | `/{taskId}/checklist/{itemId}`   | Remove checklist item            |
| POST   | `/{taskId}/labels`               | Add label                        |
| DELETE | `/{taskId}/labels/{labelId}`     | Remove label                     |
| POST   | `/{taskId}/dependencies`         | Add dependency                   |
| DELETE | `/{taskId}/dependencies/{depId}` | Remove dependency                |
| POST   | `/{taskId}/reminders`            | Set reminder                     |
| GET    | `/statistics`                    | Get task statistics              |
| GET    | `/search`                        | Full-text search                 |

### Domain Aggregates

- **`Task`** — rich aggregate with nested `TaskComment`, `ChecklistItem`, `TaskLabel`, `TaskDependency` collections
- **Status machine:** `ToDo → InProgress → InReview → Done`, `Cancelled` from any state
- **DAG with cycle detection:** Dependencies tracked, cycle detection in aggregate before adding
- **`IsOverdue` flag:** Set by `MarkOverdueTasksJob` (scheduled job) to avoid repeated `TaskOverdueDomainEvent` events

### Integration Events Published

- `TaskCreatedIntegrationEvent`
- `TaskAssignedIntegrationEvent`
- `TaskCompletedIntegrationEvent`

### Inbound Events Consumed

- `UserDeactivatedIntegrationEvent` → unassign tasks
- `TeamArchivedIntegrationEvent` → orphan or close team-linked tasks

### Scheduled Jobs

- `MarkOverdueTasksJob` — runs periodically, sets `IsOverdue = true` on past-deadline tasks, raises `TaskOverdueDomainEvent`

### DB Schema (`tasks`)

- `Tasks` (Id, OrgId, Title, Description, Status, Priority, DueDate, IsOverdue, AssignedUserId, TeamId, RowVersion)
- `TaskComments` (Id, TaskId, AuthorId, Content, CreatedAt, EditedAt)
- `ChecklistItems` (Id, TaskId, Title, IsCompleted, Order)
- `TaskLabels` (Id, TaskId, Name, Color)
- `TaskDependencies` (TaskId, DependsOnTaskId) [PK composite]

---

## Module 06: Calendar

**Responsibility:** Calendar events, scheduling, participant management, overlap detection.

### Exposed API (`/api/v1/organizations/{orgId}/calendar`)

| Verb   | Route                                     | Operation                |
| ------ | ----------------------------------------- | ------------------------ |
| POST   | `/events`                                 | Create calendar event    |
| GET    | `/events`                                 | List events (date range) |
| GET    | `/events/{eventId}`                       | Get event                |
| PUT    | `/events/{eventId}`                       | Update event             |
| DELETE | `/events/{eventId}`                       | Cancel/delete event      |
| POST   | `/events/{eventId}/participants`          | Add participant          |
| DELETE | `/events/{eventId}/participants/{userId}` | Remove participant       |

### Integration Services Implemented

- `ICalendarAccessIntegrationService` — implemented by `Calendar.Infrastructure`, used by Meetings module
- `ICalendarScheduleIntegrationService` — overlap detection queries

### Domain Events Published

- `CalendarEventCreatedDomainEvent`
- `CalendarEventUpdatedDomainEvent`
- `CalendarEventCancelledDomainEvent`

### DB Schema (`calendar`)

- `CalendarEvents` (Id, OrgId, Title, Description, StartTime, EndTime, Location, IsAllDay, OwnerId, RowVersion)
- `CalendarParticipants` (Id, EventId, UserId, Status [Accepted/Declined/Tentative])

---

## Module 07: Meetings

**Responsibility:** Meeting lifecycle, agenda items, action items, attendee management, reminder workflows.

### Exposed API (`/api/v1/organizations/{orgId}/meetings`)

| Verb   | Route                                | Operation                 |
| ------ | ------------------------------------ | ------------------------- |
| POST   | `/`                                  | Create meeting            |
| GET    | `/`                                  | List meetings (paginated) |
| GET    | `/{meetingId}`                       | Get meeting details       |
| PUT    | `/{meetingId}`                       | Update meeting            |
| DELETE | `/{meetingId}`                       | Cancel meeting            |
| POST   | `/{meetingId}/attendees`             | Add attendee              |
| DELETE | `/{meetingId}/attendees/{userId}`    | Remove attendee           |
| POST   | `/{meetingId}/agenda`                | Add agenda item           |
| PUT    | `/{meetingId}/agenda/{itemId}`       | Update agenda item        |
| DELETE | `/{meetingId}/agenda/{itemId}`       | Remove agenda item        |
| POST   | `/{meetingId}/action-items`          | Add action item           |
| PUT    | `/{meetingId}/action-items/{itemId}` | Update action item        |

### Domain Aggregates

- **`Meeting`** — has `Attendees` collection, `AgendaItems`, `ActionItems`; supports reminder scheduling

### Integration Services Used

- `IMeetingAccessIntegrationService` — implemented by `Meetings.Infrastructure`
- `IMeetingScheduleIntegrationService` — overlap detection

### DB Schema (`meetings`)

- `Meetings` (Id, OrgId, Title, Description, StartTime, EndTime, Location, Status, OrganizerUserId, RowVersion)
- `MeetingAttendees` (Id, MeetingId, UserId, Status)
- `AgendaItems` (Id, MeetingId, Title, Duration, Order)
- `ActionItems` (Id, MeetingId, Title, AssignedUserId, DueDate, IsCompleted)

---

## Module 08: Chat

**Responsibility:** Real-time messaging, chat rooms (direct + group), message history, reactions, threading, presence.

### Exposed API (`/api/v1/organizations/{orgId}/chat`)

| Verb   | Route                                               | Operation                          |
| ------ | --------------------------------------------------- | ---------------------------------- |
| POST   | `/rooms`                                            | Create room (direct or group)      |
| GET    | `/rooms`                                            | List rooms for current user        |
| GET    | `/rooms/{roomId}`                                   | Get room details                   |
| POST   | `/rooms/{roomId}/members`                           | Add member                         |
| DELETE | `/rooms/{roomId}/members/{userId}`                  | Remove member                      |
| GET    | `/rooms/{roomId}/messages`                          | Get message history (cursor-based) |
| POST   | `/rooms/{roomId}/messages`                          | Send message                       |
| PUT    | `/rooms/{roomId}/messages/{msgId}`                  | Edit message (1hr window)          |
| DELETE | `/rooms/{roomId}/messages/{msgId}`                  | Delete message (24hr window)       |
| POST   | `/rooms/{roomId}/messages/{msgId}/reactions`        | Add reaction                       |
| DELETE | `/rooms/{roomId}/messages/{msgId}/reactions/{type}` | Remove reaction                    |

### SignalR Hub (`/hubs/chat` → `ChatHub`)

Hub events pushed to clients:

- `MessageReceived`, `MessageEdited`, `MessageDeleted`
- `ReactionAdded`, `ReactionRemoved`
- `MemberJoined`, `MemberLeft`
- `RoomCreated`, `RoomUpdated`
- `UserTyping`, `UserStoppedTyping`
- `UserPresenceChanged` (online/offline/idle)
- `MessageRead` (read receipts)

### Domain Aggregates

- **`ChatRoom`** — has members, permissions (owner/admin/member roles within room), room type (Direct/Group)
- **`Message`** — sequence number (Redis INCR monotonic), content, reactions, edit/delete audit, `ClientMessageId` (idempotency key)

### Message Ordering

Redis key `chat:sequence:{roomId}` (INCR) provides monotonically increasing sequence numbers per room. **Risk:** If Redis is unavailable, sequence number generation fails.

### Edit/Delete Windows

- Edit: 1 hour from creation
- Delete: 24 hours from creation

### DB Schema (`chat`)

- `ChatRooms` (Id, OrgId, Name, Type, CreatedByUserId, RowVersion)
- `Messages` (Id, RoomId, AuthorId, Content, SequenceNumber [unique per room], ClientMessageId [idempotency], EditedAt, DeletedAt)
- `RoomMembers` (Id, RoomId, UserId, Role, JoinedAt, LastReadSequenceNumber)
- `MessageReactions` (Id, MessageId, UserId, ReactionType)

---

## Module 09: Notifications

**Responsibility:** In-app notification creation, delivery state tracking, bulk notification dispatch.

### Exposed API (`/api/v1/notifications`)

| Verb   | Route             | Operation                      |
| ------ | ----------------- | ------------------------------ |
| GET    | `/`               | List notifications (paginated) |
| PUT    | `/{notifId}/read` | Mark as read                   |
| PUT    | `/read-all`       | Mark all as read               |
| DELETE | `/{notifId}`      | Delete notification            |
| GET    | `/unread-count`   | Get unread count               |

### SignalR Hub (`/hubs/notifications` → `NotificationHub`)

- `NotificationReceived` — pushed to connected user on new notification

### Integration Events Consumed

- `UserRegisteredIntegrationEvent` → send welcome notification
- `TaskAssignedIntegrationEvent` → notify assignee
- `TaskCompletedIntegrationEvent` → notify creator
- `MeetingCreatedIntegrationEvent` → notify attendees
- `OrganizationArchivedIntegrationEvent` → notify all members

### DB Schema (`notifications`)

- `Notifications` (Id, UserId, OrgId, Type, Title, Body, IsRead, ReadAt, Metadata [JSON], CreatedAt)

### Cleanup

- `CleanupBackgroundService` in OutboxWorker purges old read notifications

---

## Module 10: FileStorage

**Responsibility:** File upload, metadata management, pre-signed URL generation, file deletion.

### Exposed API (`/api/v1/files`)

| Verb   | Route                | Operation                     |
| ------ | -------------------- | ----------------------------- |
| POST   | `/upload`            | Upload file (multipart)       |
| GET    | `/{fileId}`          | Get file metadata             |
| GET    | `/{fileId}/download` | Get download URL (pre-signed) |
| DELETE | `/{fileId}`          | Delete file                   |

### Domain

- **`StoredFile`** — metadata only (filename, size, MIME type, storage key, uploader, orgId)
- Actual bytes are in the cloud storage provider

### DB Schema (`filestorage`)

- `StoredFiles` (Id, OrgId, UploadedByUserId, OriginalFileName, StorageKey, MimeType, SizeBytes, CreatedAt)

---

## Module 11: AuditLog

**Responsibility:** Immutable audit trail of user and system actions.

### Exposed API (`/api/v1/admin/audit-logs`)

| Verb | Route | Operation                             |
| ---- | ----- | ------------------------------------- |
| GET  | `/`   | Query audit log (paginated, filtered) |

### Domain

- **`AuditEntry`** — EntityType, EntityId, Action, ActorUserId, OrgId, OldValues (JSON), NewValues (JSON), Timestamp
- Append-only: no updates or deletes

### Integration Events Consumed

- Various events from all modules → audit log entry creation

### DB Schema (`auditlog`)

- `AuditEntries` (Id, OrgId, EntityType, EntityId, Action, ActorUserId, OldValues, NewValues, Timestamp)

---

## Cross-Module Communication Map

```plaintext
Auth       ──uses──► IUserIdentityIntegrationService (Users.Infrastructure)
Auth       ──uses──► IOrganizationMembershipIntegrationService (Org.Infrastructure)

Teams      ──uses──► IOrganizationMembershipIntegrationService
Teams      ──consumes──► MemberRemovedFromOrganizationIntegrationEvent (from Org)
Teams      ──consumes──► UserDeactivatedIntegrationEvent (from Users)

Tasks      ──uses──► IOrganizationMembershipIntegrationService
Tasks      ──uses──► ITeamMembershipIntegrationService
Tasks      ──consumes──► UserDeactivatedIntegrationEvent

Calendar   ──uses──► IOrganizationMembershipIntegrationService
Calendar   ──implements──► ICalendarScheduleIntegrationService (consumed by Meetings)

Meetings   ──uses──► ICalendarScheduleIntegrationService
Meetings   ──uses──► IMeetingScheduleIntegrationService
Meetings   ──implements──► IMeetingAccessIntegrationService (consumed externally)

Chat       ──uses──► IOrganizationMembershipIntegrationService
Chat       ──uses──► IChatRoomAccessIntegrationService
Chat       ──uses──► IUserPresenceService

Notifications ──consumes──► UserRegisteredIntegrationEvent, TaskAssignedIntegrationEvent, etc.

AuditLog   ──consumes──► events from most other modules
```
