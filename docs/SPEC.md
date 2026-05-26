# WorkHub.BE — Unified System Business Specification

> **Version:** 1.0  
> **Date:** 2025-06  
> **Authors:** Principal Backend Engineer, Software Architect, Senior BA, Senior QA, Product Manager (AI-assisted panel)  
> **Audience:** Backend Developers, Frontend Team, QA Engineers, Product Stakeholders  
> **Runtime:** .NET 10 | ASP.NET Core | Modular Monolith + Clean Architecture + DDD + CQRS

---

## Table of Contents

1. [System Overview](#1-system-overview)
2. [Architecture Summary](#2-architecture-summary)
3. [Module Specifications](#3-module-specifications)
   - 3.1 [Auth Module](#31-auth-module)
   - 3.2 [Users Module](#32-users-module)
   - 3.3 [Organization Module](#33-organization-module)
   - 3.4 [Teams Module](#34-teams-module)
   - 3.5 [Tasks Module](#35-tasks-module)
   - 3.6 [Calendar Module](#36-calendar-module)
   - 3.7 [Meetings Module](#37-meetings-module)
   - 3.8 [Chat Module](#38-chat-module)
   - 3.9 [File Storage Module](#39-file-storage-module)
   - 3.10 [Notifications Module](#310-notifications-module)
   - 3.11 [Audit Log Module](#311-audit-log-module)
4. [Cross-Module Interaction Map](#4-cross-module-interaction-map)
5. [End-to-End Business Flows](#5-end-to-end-business-flows)
6. [Data Flow & State Machines](#6-data-flow--state-machines)
7. [Conflict Resolution & Business Rules](#7-conflict-resolution--business-rules)
8. [API Surface Reference](#8-api-surface-reference)
9. [Real-Time Events Reference](#9-real-time-events-reference)
10. [Security & Authorization Model](#10-security--authorization-model)
11. [Regression Risk Analysis](#11-regression-risk-analysis)
12. [Known Gaps & Implementation Status](#12-known-gaps--implementation-status)
13. [Product Upgrade Roadmap](#13-product-upgrade-roadmap)
14. [Real-World Simulation Scenarios](#14-real-world-simulation-scenarios)
15. [Release Decision](#15-release-decision)

---

## 1. System Overview

WorkHub is a comprehensive workplace collaboration platform. The backend consists of **11 isolated modules** communicating via domain events and shared integration services.

### Platform Statistics

| Metric                      | Count                                               |
| --------------------------- | --------------------------------------------------- |
| Modules                     | 11                                                  |
| REST Endpoints              | 145                                                 |
| GraphQL Queries             | 11                                                  |
| GraphQL Mutations           | 10                                                  |
| GraphQL Subscriptions       | 9                                                   |
| SignalR Hubs                | 2 (12 methods)                                      |
| FluentValidation Validators | 87                                                  |
| Domain Events               | 102                                                 |
| Integration Event Handlers  | 17+ cascade handlers                                |
| Notification Handlers       | 17                                                  |
| Scheduled Jobs              | 3 (TaskReminder, MeetingReminder, TaskReminderPush) |
| Total Tests                 | 333 (220 unit + 100 integration + 13 E2E)           |

### Module Dependency Overview

```plaintext
                    ┌───────────────┐
                    │  SharedKernel │
                    │  (Interfaces) │
                    └──────┬────────┘
                           │
    ┌──────────────────────┼──────────────────────┐
    │                      │                      │
┌───┴───┐  ┌───────┐  ┌────┴───┐  ┌──────┐  ┌─────┴───┐
│ Auth  │  │ Users │  │  Org   │  │Teams │  │ Tasks   │
└───────┘  └───────┘  └────────┘  └──────┘  └─────────┘
    │          │           │         │          │
    │    ┌─────┴─────┐     │    ┌────┴────┐     │
    │    │ Calendar  │     │    │Meetings │     │
    │    └───────────┘     │    └─────────┘     │
    │          │           │         │          │
    │    ┌─────┴───────────┴─────────┴──────────┴┐
    │    │           Chat   │  FileStorage       │
    │    └──────────────────┴────────────────────┘
    │                      │
    │    ┌─────────────────┴───────────────────┐
    └────┤       Notifications  │  AuditLog    │
         └──────────────────────┴──────────────┘
```

**Communication patterns:**

- **Domain Events** (async, via Outbox): Cross-module cascades (user deactivation, org archive, etc.)
- **Integration Services** (sync, via SharedKernel): Cross-module queries (membership checks, user identity)
- **No direct module-to-module domain imports** — architecture verified clean

---

## 2. Architecture Summary

### Layer Responsibilities

| Layer              | Contains                                                                  | Rules                                                        |
| ------------------ | ------------------------------------------------------------------------- | ------------------------------------------------------------ |
| **Domain**         | Aggregates, Entities, Value Objects, Domain Events, Repository Interfaces | No infrastructure dependencies; all invariants enforced here |
| **Application**    | Commands, Queries, Handlers, Validators, DTOs, Event Handlers             | Orchestrates use cases; no direct DbContext access           |
| **Infrastructure** | EF Core, Repositories, Read Stores, External integrations                 | No business rules; implements domain/application contracts   |
| **API**            | Controllers (REST), GraphQL types, SignalR hubs                           | Thin controllers; use IRequestSender/IEventPublisher only    |

### CQRS Pattern

```text
Write: Controller → IRequestSender → Command → CommandHandler → Domain Aggregate → Repository → DB
Read:  Controller → IRequestSender → Query  → QueryHandler  → Read Store/DTO  → DB
```

- Commands return `Result` or `Result<T>` (no exceptions for business failures)
- Queries return DTOs only (never domain entities)
- One command = one transaction boundary

### Cross-Module Communication

```text
Module A raises DomainEvent → OutboxInterceptor persists atomically →
OutboxProcessor (Worker) dispatches → IdempotentDomainEventHandler in Module B
```

All cross-module handlers extend `IdempotentDomainEventHandler<TEvent>` with automatic deduplication via `IIdempotencyStore`.

---

## 3. Module Specifications

### 3.1 Auth Module

**Purpose:** Authentication, token management, password security.

#### Auth Domain Model

| Entity                                | Key Fields                             | Notes        |
| ------------------------------------- | -------------------------------------- | ------------ |
| `RefreshToken` (Value Object on User) | Token, ExpiresAt, IsRevoked, CreatedAt | One-time use |

#### Auth Business Rules

| Rule                                                     | Status         | Implementation                                                           |
| -------------------------------------------------------- | -------------- | ------------------------------------------------------------------------ |
| Password hashing uses PBKDF2-SHA256 with 100K iterations | ✅ Implemented | `PasswordHash.cs` — `Rfc2898DeriveBytes` with 128-bit salt               |
| Max 5 active refresh tokens per user                     | ✅ Implemented | `LoginCommandHandler` — oldest token revoked when limit reached          |
| Account lockout after 5 failed login attempts (15 min)   | ✅ Implemented | `LoginCommandHandler` — `FailedLoginAttempts >= 5`, `LockoutEnd` checked |
| Token rotation on refresh                                | ✅ Implemented | `RefreshTokenCommandHandler` — old token revoked, new issued atomically  |
| Access token: 15 min TTL                                 | ✅ Implemented | JWT configuration                                                        |
| Refresh token: 7-day TTL                                 | ✅ Implemented | Configurable, default 7 days                                             |

#### Auth API Endpoints

| Method | Path                           | Description          | Auth                         |
| ------ | ------------------------------ | -------------------- | ---------------------------- |
| POST   | `/api/v1/auth/register`        | Register new user    | Public                       |
| POST   | `/api/v1/auth/login`           | Authenticate         | Public                       |
| POST   | `/api/v1/auth/refresh-token`   | Refresh access token | Public (valid refresh token) |
| POST   | `/api/v1/auth/revoke-token`    | Revoke refresh token | Authenticated                |
| POST   | `/api/v1/auth/change-password` | Change password      | Authenticated                |

#### Auth Known Gaps

| Gap                                                           | Severity | Notes                                                                      |
| ------------------------------------------------------------- | -------- | -------------------------------------------------------------------------- |
| Documentation says "BCrypt" but code uses PBKDF2-SHA256       | Low      | Docs inaccuracy — PBKDF2 is industry-acceptable. Update docs to match code |
| No `UserDeactivatedIntegrationEvent` handler to revoke tokens | Medium   | Deactivated user's tokens remain valid until natural expiry                |

---

### 3.2 Users Module

**Purpose:** User profile management, lifecycle, status transitions.

#### Users Domain Model

| Entity                  | Key Fields                                                        |
| ----------------------- | ----------------------------------------------------------------- |
| `User` (Aggregate Root) | Id, Email, FirstName, LastName, Bio, AvatarUrl, Status, CreatedAt |

#### Users State Machine

```plaintext
                ┌──────────┐
  Register ────>│ Pending  │
                └────┬─────┘
                     │ Activate()
                     ▼
                ┌──────────┐
       ┌───────│  Active   │◄──────┐
       │        └──┬───┬───┘       │
       │           │   │           │ Reactivate()
       │Deactivate()│   │Suspend()  │
       │           │   │           │
       ▼           │   ▼           │
  ┌──────────┐    │  ┌──────────┐ │
  │ Inactive │    │  │Suspended │─┘
  └──────────┘    │  └──────────┘
                  │
                  └─ No self-transition back from Inactive
```

#### Users Business Rules

| Rule                                                  | Status         | Implementation                                              |
| ----------------------------------------------------- | -------------- | ----------------------------------------------------------- |
| Email is immutable after creation                     | ✅ Implemented | `UpdateProfile()` has no email parameter                    |
| Status transitions enforced in domain                 | ✅ Implemented | State checks in `Activate()`, `Deactivate()`, `Suspend()`   |
| Bio sanitized against XSS                             | ✅ Implemented | `TextSanitizer.SanitizePlainText(bio)` in `UpdateProfile()` |
| Avatar URL max 500 chars                              | ✅ Implemented | FluentValidation in `UpdateProfileCommandValidator`         |
| Profile update raises `UserProfileUpdatedDomainEvent` | ✅ Implemented | Event raised at end of `UpdateProfile()`                    |
| Deactivation cascades to all modules                  | ✅ Implemented | 5 handlers (Org, Teams, Tasks, Meetings, Notifications)     |

#### Users API Endpoints

| Method | Path                            | Description            |
| ------ | ------------------------------- | ---------------------- |
| GET    | `/api/v1/users/me`              | Current user profile   |
| GET    | `/api/v1/users/{id}`            | Get user by ID         |
| PUT    | `/api/v1/users/profile`         | Update profile         |
| POST   | `/api/v1/users/{id}/activate`   | Activate user          |
| POST   | `/api/v1/users/{id}/deactivate` | Deactivate user        |
| POST   | `/api/v1/users/{id}/suspend`    | Suspend user           |
| GET    | `/api/v1/users`                 | List users (paginated) |

---

### 3.3 Organization Module

**Purpose:** Organization lifecycle, membership management, role hierarchy.

#### Organization Domain Model

| Entity                          | Key Fields                                  |
| ------------------------------- | ------------------------------------------- |
| `Organization` (Aggregate Root) | Id, Name, Description, IsArchived           |
| `OrganizationMember` (Entity)   | UserId, Role (Owner/Admin/Member), JoinedAt |

#### Role Hierarchy

```plaintext
Owner (full control, can archive, manage all roles)
  └── Admin (can manage members, cannot archive)
       └── Member (basic access only)
```

#### Organization Business Rules

| Rule                                                      | Status         | Implementation                                           |
| --------------------------------------------------------- | -------------- | -------------------------------------------------------- |
| Only Owner can archive organization                       | ✅ Implemented | `Archive()` checks `requestingMember.Role != Owner`      |
| Last owner cannot be removed/leave                        | ✅ Implemented | Domain check: "Cannot remove the last owner"             |
| Only Owner can change member roles                        | ✅ Implemented | Role update restricted to Owner role                     |
| Archive cascades to Teams, Tasks, Meetings, Notifications | ✅ Implemented | 4 `OrganizationArchivedIntegrationEvent` handlers        |
| Member removal cascades to Teams + Tasks                  | ✅ Implemented | `MemberRemovedFromOrganizationIntegrationEvent` handlers |

#### Organization API Endpoints

| Method | Path                                               | Description          |
| ------ | -------------------------------------------------- | -------------------- |
| POST   | `/api/v1/organizations`                            | Create organization  |
| GET    | `/api/v1/organizations/{id}`                       | Get organization     |
| PUT    | `/api/v1/organizations/{id}`                       | Update organization  |
| POST   | `/api/v1/organizations/{id}/archive`               | Archive organization |
| POST   | `/api/v1/organizations/{id}/members`               | Add member           |
| DELETE | `/api/v1/organizations/{id}/members/{userId}`      | Remove member        |
| PUT    | `/api/v1/organizations/{id}/members/{userId}/role` | Update member role   |
| POST   | `/api/v1/organizations/{id}/members/bulk-invite`   | Bulk invite          |
| GET    | `/api/v1/organizations/{id}/members`               | List members         |

#### Organization Known Gaps

| Gap                                                     | Severity | Notes                                           |
| ------------------------------------------------------- | -------- | ----------------------------------------------- |
| No max member limit enforced                            | Low      | Could cause performance issues at extreme scale |
| Archive cascade missing for Calendar, Chat, FileStorage | Medium   | Events not handled in those modules             |

---

### 3.4 Teams Module

**Purpose:** Team management within organizations.

#### Teams Domain Model

| Entity                  | Key Fields                                   |
| ----------------------- | -------------------------------------------- |
| `Team` (Aggregate Root) | Id, Name, OrganizationId, LeadId, IsArchived |
| `TeamMember` (Entity)   | UserId, JoinedAt                             |

#### Teams Business Rules

| Rule                                            | Status         | Implementation                                             |
| ----------------------------------------------- | -------------- | ---------------------------------------------------------- |
| Team name unique per organization               | ✅ Implemented | `CreateTeamCommandHandler` checks via `GetByNameAsync`     |
| Lead cannot be removed (must transfer first)    | ✅ Implemented | `RemoveMember()` blocks if `userId == LeadId`              |
| Lead transfer requires current lead to initiate | ✅ Implemented | `TransferLead()` validates requesting user is current lead |
| New lead must be existing member                | ✅ Implemented | `TransferLead()` checks membership                         |
| Archive cascades to Tasks                       | ✅ Implemented | `TeamArchivedCancelTasksHandler`                           |
| Member removal cascades to Tasks + Meetings     | ✅ Implemented | 2 handlers for `TeamMemberRemovedIntegrationEvent`         |

#### Teams API Endpoints

| Method | Path                                  | Description         |
| ------ | ------------------------------------- | ------------------- |
| POST   | `/api/v1/teams`                       | Create team         |
| GET    | `/api/v1/teams/{id}`                  | Get team            |
| PUT    | `/api/v1/teams/{id}`                  | Update team         |
| POST   | `/api/v1/teams/{id}/archive`          | Archive team        |
| POST   | `/api/v1/teams/{id}/members`          | Add member          |
| DELETE | `/api/v1/teams/{id}/members/{userId}` | Remove member       |
| POST   | `/api/v1/teams/{id}/transfer-lead`    | Transfer leadership |
| GET    | `/api/v1/teams/{id}/members`          | List members        |

#### Teams Known Gaps

| Gap                                                      | Severity | Notes                                         |
| -------------------------------------------------------- | -------- | --------------------------------------------- |
| No max team member limit                                 | Low      | No business constraint on team size           |
| Org membership not explicitly validated at team-add time | Low      | Indirectly enforced via permission layer      |
| Archive cascade missing for Chat, Calendar, Meetings     | Medium   | Team archive doesn't cascade to those modules |

---

### 3.5 Tasks Module

**Purpose:** Task management with full lifecycle, checklists, comments, labels, assignments, and reminders.

#### Tasks Domain Model

| Entity                       | Key Fields                                                                       |
| ---------------------------- | -------------------------------------------------------------------------------- |
| `Task` (Aggregate Root)      | Id, Title, Description, Status, Priority, DueDate, TeamId, AssigneeId, CreatorId |
| `TaskComment` (Entity)       | Content, AuthorId, CreatedAt, EditedAt                                           |
| `TaskChecklistItem` (Entity) | Title, IsCompleted                                                               |
| `TaskLabel` (Entity)         | Name, Color                                                                      |
| `TaskReminder` (Entity)      | ReminderTime, IsTriggered                                                        |

#### Tasks State Machine

```plaintext
         ┌──────────┐
Create──>│   ToDo   │◄──────────────────────┐
         └────┬─────┘                       │
              │ MoveToInProgress()          │ Reopen()
              ▼                             │
         ┌──────────┐                       │
         │InProgress│                       │
         └────┬─────┘                       │
              │ MoveToInReview()            │
              ▼                             │
         ┌──────────┐                       │
         │ InReview │                       │
         └────┬─────┘                       │
              │ Complete()                  │
              ▼                             │
         ┌──────────┐                       │
         │   Done   │───────────────────────┘
         └──────────┘

Any state ──Cancel()──> Cancelled (terminal)
```

#### Tasks Business Rules

| Rule                                         | Status         | Implementation                                               |
| -------------------------------------------- | -------------- | ------------------------------------------------------------ |
| Status transitions enforced by state machine | ✅ Implemented | `IsValidStatusTransition()` in domain                        |
| Done → ToDo allowed via `Reopen()`           | ✅ Implemented | Resets status, clears CompletedAt                            |
| Cancelled is terminal (no transitions out)   | ✅ Implemented | State machine returns false for all Cancelled → X            |
| Max 50 checklist items                       | ✅ Implemented | Domain check in `AddChecklistItem()`                         |
| Max 20 labels                                | ✅ Implemented | Domain check in `AddLabel()`                                 |
| Comment edit limited to 24 hours             | ✅ Implemented | Timestamp check in `EditComment()`                           |
| Due date cannot be in the past               | ✅ Implemented | Domain validation in `Create()` and `UpdateDueDate()`        |
| Assignment requires team membership          | ✅ Implemented | `AssignTaskCommandHandler` validates via integration service |
| Title & Description sanitized against XSS    | ✅ Implemented | `TextSanitizer.SanitizePlainText()` in domain                |
| Reminder fires as scheduled job              | ✅ Implemented | `TaskReminderHandler` as `IScheduledJobHandler`              |

#### Tasks API Endpoints

| Method | Path                                      | Description                        |
| ------ | ----------------------------------------- | ---------------------------------- |
| POST   | `/api/v1/tasks`                           | Create task                        |
| GET    | `/api/v1/tasks/{id}`                      | Get task                           |
| PUT    | `/api/v1/tasks/{id}`                      | Update task                        |
| DELETE | `/api/v1/tasks/{id}`                      | Delete task                        |
| POST   | `/api/v1/tasks/{id}/assign`               | Assign task                        |
| POST   | `/api/v1/tasks/{id}/unassign`             | Unassign task                      |
| POST   | `/api/v1/tasks/{id}/move`                 | Change status                      |
| POST   | `/api/v1/tasks/{id}/complete`             | Complete task                      |
| POST   | `/api/v1/tasks/{id}/cancel`               | Cancel task                        |
| POST   | `/api/v1/tasks/{id}/reopen`               | Reopen completed task              |
| POST   | `/api/v1/tasks/{id}/comments`             | Add comment                        |
| PUT    | `/api/v1/tasks/{id}/comments/{commentId}` | Edit comment                       |
| DELETE | `/api/v1/tasks/{id}/comments/{commentId}` | Delete comment                     |
| POST   | `/api/v1/tasks/{id}/checklist`            | Add checklist item                 |
| PUT    | `/api/v1/tasks/{id}/checklist/{itemId}`   | Toggle checklist item              |
| POST   | `/api/v1/tasks/{id}/checklist/reorder`    | Reorder checklist                  |
| POST   | `/api/v1/tasks/{id}/labels`               | Add label                          |
| DELETE | `/api/v1/tasks/{id}/labels/{labelId}`     | Remove label                       |
| POST   | `/api/v1/tasks/{id}/reminders`            | Set reminder                       |
| GET    | `/api/v1/tasks`                           | List tasks (paginated, filterable) |

---

### 3.6 Calendar Module

**Purpose:** Personal and shared calendar events with overlap detection.

#### Calendar Domain Model

| Entity                           | Key Fields                                                             |
| -------------------------------- | ---------------------------------------------------------------------- |
| `CalendarEvent` (Aggregate Root) | Id, Title, Description, Location, StartTime, EndTime, UserId, IsAllDay |
| `CalendarEventAttendee` (Entity) | UserId, Status (Pending/Accepted/Declined)                             |

#### Calendar Business Rules

| Rule                               | Status         | Implementation                                                   |
| ---------------------------------- | -------------- | ---------------------------------------------------------------- |
| Overlap detection for creator      | ✅ Implemented | `HasOverlapAsync()` checks before create/update                  |
| Overlap detection for attendees    | ✅ Implemented | Attendee conflicts checked during add                            |
| Description & Location sanitized   | ✅ Implemented | `TextSanitizer.SanitizePlainText()` in `Create()` and `Update()` |
| Attendee response (Accept/Decline) | ✅ Implemented | `RespondToAttendance()` method                                   |
| Suggest available times            | ✅ Implemented | `SuggestMeetingTimesQuery` cross-checks Calendar + Meetings      |

#### Calendar API Endpoints

| Method | Path                                              | Description              |
| ------ | ------------------------------------------------- | ------------------------ |
| POST   | `/api/v1/calendar/events`                         | Create event             |
| GET    | `/api/v1/calendar/events/{id}`                    | Get event                |
| PUT    | `/api/v1/calendar/events/{id}`                    | Update event             |
| DELETE | `/api/v1/calendar/events/{id}`                    | Delete event             |
| POST   | `/api/v1/calendar/events/{id}/attendees`          | Add attendee             |
| DELETE | `/api/v1/calendar/events/{id}/attendees/{userId}` | Remove attendee          |
| POST   | `/api/v1/calendar/events/{id}/respond`            | Respond to invitation    |
| GET    | `/api/v1/calendar/events`                         | List events (date range) |
| GET    | `/api/v1/calendar/suggest-times`                  | Suggest available times  |

#### Calendar Known Gaps

| Gap                                         | Severity | Notes                                           |
| ------------------------------------------- | -------- | ----------------------------------------------- |
| Recurring events not implemented            | High     | No recurrence fields or expansion logic         |
| Timezone handling not implemented           | High     | All times assumed UTC; no user timezone support |
| No cascade handler for UserDeactivated      | Medium   | Deactivated user's events remain                |
| No cascade handler for OrganizationArchived | Low      | Calendar events are user-scoped, not org-scoped |

---

### 3.7 Meetings Module

**Purpose:** Virtual meeting scheduling, attendance, minutes, and recording management.

#### Meetings Domain Model

| Entity                      | Key Fields                                                                   |
| --------------------------- | ---------------------------------------------------------------------------- |
| `Meeting` (Aggregate Root)  | Id, Title, Description, StartTime, EndTime, OrganizerId, Status, MeetingLink |
| `MeetingAttendee` (Entity)  | UserId, Status (Invited/Accepted/Declined/Attended)                          |
| `MeetingMinutes` (Entity)   | Content, CreatedBy                                                           |
| `MeetingRecording` (Entity) | FileUrl, Duration                                                            |
| `MeetingRoom` (Entity)      | Name, Capacity, Equipment                                                    |

#### Meetings State Machine

```plaintext
     ┌───────────┐
     │ Scheduled │
     └─────┬─────┘
           │ Start() [±5 min window]
           ▼
     ┌───────────┐
     │ InProgress│
     └─────┬─────┘
           │ End()
           ▼
     ┌───────────┐
     │ Completed │
     └───────────┘

Any state ──Cancel()──> Cancelled (terminal)
```

#### Meetings Business Rules

| Rule                                            | Status         | Implementation                                                |
| ----------------------------------------------- | -------------- | ------------------------------------------------------------- |
| Start window: ±5 minutes of scheduled StartTime | ✅ Implemented | `Start()` validates `utcNow` within window                    |
| Only organizer can start/end/cancel             | ✅ Implemented | Organizer check in all control methods                        |
| Only organizer can manage attendees             | ✅ Implemented | `RemoveAttendee()` checks organizerId                         |
| Only organizer can add/update minutes           | ✅ Implemented | `UpdateMinutes()` validates author                            |
| Conflict check against other meetings           | ✅ Implemented | `CreateMeetingCommandHandler` checks for scheduling conflicts |
| Description sanitized                           | ✅ Implemented | `TextSanitizer.SanitizePlainText()` in domain                 |
| Meeting reminders as scheduled job              | ✅ Implemented | `MeetingReminderHandler` as `IScheduledJobHandler`            |

#### Meetings API Endpoints

| Method | Path                                       | Description     |
| ------ | ------------------------------------------ | --------------- |
| POST   | `/api/v1/meetings`                         | Create meeting  |
| GET    | `/api/v1/meetings/{id}`                    | Get meeting     |
| PUT    | `/api/v1/meetings/{id}`                    | Update meeting  |
| POST   | `/api/v1/meetings/{id}/start`              | Start meeting   |
| POST   | `/api/v1/meetings/{id}/end`                | End meeting     |
| POST   | `/api/v1/meetings/{id}/cancel`             | Cancel meeting  |
| POST   | `/api/v1/meetings/{id}/attendees`          | Add attendee    |
| DELETE | `/api/v1/meetings/{id}/attendees/{userId}` | Remove attendee |
| POST   | `/api/v1/meetings/{id}/respond`            | RSVP response   |
| PUT    | `/api/v1/meetings/{id}/minutes`            | Update minutes  |
| POST   | `/api/v1/meetings/{id}/recordings`         | Add recording   |
| GET    | `/api/v1/meetings/{id}/minutes`            | Get minutes     |
| GET    | `/api/v1/meetings`                         | List meetings   |
| GET    | `/api/v1/meetings/rooms`                   | List rooms      |
| POST   | `/api/v1/meetings/rooms`                   | Create room     |

#### Meetings Known Gaps

| Gap                                              | Severity | Notes                                                        |
| ------------------------------------------------ | -------- | ------------------------------------------------------------ |
| Recording consent not implemented                | Medium   | No consent field/check before recording                      |
| Calendar↔Meetings cross-check is one-directional | Low      | Meetings check conflicts but Calendar doesn't check meetings |
| No TeamArchived cascade handler                  | Medium   | Team meetings not cancelled when team archived               |

---

### 3.8 Chat Module

**Purpose:** Real-time messaging with direct, group, and channel conversations.

#### Chat Domain Model

| Entity                      | Key Fields                                          |
| --------------------------- | --------------------------------------------------- |
| `ChatRoom` (Aggregate Root) | Id, Name, Type (Direct/Group/Channel), CreatorId    |
| `ChatRoomMember` (Entity)   | UserId, JoinedAt, Role                              |
| `Message` (Aggregate Root)  | Id, ChatRoomId, SenderId, Content, ReplyToMessageId |
| `MessageReaction` (Entity)  | UserId, Emoji                                       |

#### Chat Room Types

| Type    | Min Members | Max Members | Name Required | Public |
| ------- | ----------- | ----------- | ------------- | ------ |
| Direct  | 2           | 2           | No            | No     |
| Group   | 2           | Unlimited   | Yes           | No     |
| Channel | 2           | Unlimited   | Yes           | Yes    |

#### Chat Business Rules

| Rule                                             | Status         | Implementation                                      |
| ------------------------------------------------ | -------------- | --------------------------------------------------- |
| Direct rooms: exactly 2 members                  | ✅ Implemented | `ChatRoom.Create()` validates count                 |
| Group rooms: 2+ members, name required           | ✅ Implemented | Domain validation                                   |
| Channel rooms: 2+ members, name required, public | ✅ Implemented | Domain validation                                   |
| Message edit window: 1 hour                      | ✅ Implemented | `Message.Edit()` checks timestamp                   |
| Message delete window: 24 hours                  | ✅ Implemented | `Message.Delete()` checks timestamp                 |
| Only sender can edit/delete own messages         | ✅ Implemented | SenderId validation                                 |
| Content sanitized against XSS                    | ✅ Implemented | `TextSanitizer` applied to message content          |
| Threaded replies supported                       | ✅ Implemented | `ReplyToMessageId` field, `GetThreadRepliesAsync()` |
| Mention extraction (`@{userId}`)                 | ✅ Implemented | Regex extraction in message processing              |
| Reactions (add/remove emoji)                     | ✅ Implemented | `AddReaction()`, `RemoveReaction()` on Message      |
| Typing indicators (real-time)                    | ✅ Implemented | SignalR hub method                                  |

#### Chat API Endpoints

| Method | Path                                                 | Description               |
| ------ | ---------------------------------------------------- | ------------------------- |
| POST   | `/api/v1/chat/rooms`                                 | Create chat room          |
| GET    | `/api/v1/chat/rooms/{id}`                            | Get room                  |
| PUT    | `/api/v1/chat/rooms/{id}`                            | Update room               |
| POST   | `/api/v1/chat/rooms/{id}/members`                    | Add member                |
| DELETE | `/api/v1/chat/rooms/{id}/members/{userId}`           | Remove member             |
| POST   | `/api/v1/chat/rooms/{id}/messages`                   | Send message              |
| PUT    | `/api/v1/chat/rooms/{id}/messages/{msgId}`           | Edit message              |
| DELETE | `/api/v1/chat/rooms/{id}/messages/{msgId}`           | Delete message            |
| POST   | `/api/v1/chat/rooms/{id}/messages/{msgId}/reactions` | Add reaction              |
| DELETE | `/api/v1/chat/rooms/{id}/messages/{msgId}/reactions` | Remove reaction           |
| GET    | `/api/v1/chat/rooms/{id}/messages`                   | List messages (paginated) |
| GET    | `/api/v1/chat/rooms/{id}/messages/{msgId}/thread`    | Get thread                |
| GET    | `/api/v1/chat/rooms`                                 | List rooms                |

#### SignalR Hub: ChatHub

| Method              | Direction       | Description                |
| ------------------- | --------------- | -------------------------- |
| `SendMessage`       | Client → Server | Send message in room       |
| `EditMessage`       | Client → Server | Edit existing message      |
| `DeleteMessage`     | Client → Server | Delete message             |
| `StartTyping`       | Client → Server | Broadcast typing indicator |
| `StopTyping`        | Client → Server | Clear typing indicator     |
| `OnMessageReceived` | Server → Client | New message in room        |
| `OnMessageEdited`   | Server → Client | Message was edited         |
| `OnMessageDeleted`  | Server → Client | Message was deleted        |
| `OnTypingStarted`   | Server → Client | User started typing        |
| `OnTypingStopped`   | Server → Client | User stopped typing        |

#### Chat Known Gaps

| Gap                                | Severity | Notes                                  |
| ---------------------------------- | -------- | -------------------------------------- |
| No UserDeactivated cascade handler | Medium   | Deactivated user remains in chat rooms |
| No OrgArchived cascade handler     | Medium   | Org chat rooms not archived            |
| No TeamArchived cascade handler    | Medium   | Team chat rooms not archived           |

---

### 3.9 File Storage Module

**Purpose:** File upload, storage, access control, and lifecycle management.

#### File Storage Domain Model

| Entity                          | Key Fields                                                                                                               |
| ------------------------------- | ------------------------------------------------------------------------------------------------------------------------ |
| `FileMetadata` (Aggregate Root) | Id, FileName, ContentType, SizeBytes, StoragePath, UploadedBy, EntityType, EntityId, AccessControl, IsDeleted, DeletedAt |

#### Access Control Levels

| Level      | Description                                    |
| ---------- | ---------------------------------------------- |
| Public     | Anyone can access                              |
| Private    | Only the uploader                              |
| Restricted | Entity-based (team members, org members, etc.) |

#### File Storage Business Rules

| Rule                                       | Status         | Implementation                                                             |
| ------------------------------------------ | -------------- | -------------------------------------------------------------------------- |
| Max file size: 50 MB (52,428,800 bytes)    | ✅ Implemented | Domain constant `MaxFileSizeBytes`, validated in `Create()`                |
| Extension whitelist enforced               | ✅ Implemented | `UploadFileCommandValidator` checks `AllowedExtensions`                    |
| Entity-based access control                | ✅ Implemented | `FileAccessControl` enum + `UpdateAccessControl()` method                  |
| Soft delete sets `IsDeleted` + `DeletedAt` | ⚠️ Partial     | `FileMetadata` has fields, but `DeleteFileCommandHandler` does hard delete |

#### File Storage API Endpoints

| Method | Path                                | Description            |
| ------ | ----------------------------------- | ---------------------- |
| POST   | `/api/v1/files/upload`              | Upload file            |
| GET    | `/api/v1/files/{id}`                | Get file metadata      |
| GET    | `/api/v1/files/{id}/download`       | Download file          |
| DELETE | `/api/v1/files/{id}`                | Delete file            |
| PUT    | `/api/v1/files/{id}/access-control` | Update access control  |
| GET    | `/api/v1/files`                     | List files (paginated) |

#### File Storage Known Gaps

| Gap                                            | Severity | Notes                                                                              |
| ---------------------------------------------- | -------- | ---------------------------------------------------------------------------------- |
| 7-day soft delete grace period not implemented | High     | Files are hard-deleted immediately; `CleanupService` stub exists but unimplemented |
| No scheduled cleanup job registered            | High     | `DataRetentionOptions.FileRetentionDays = 7` defined but not wired                 |
| No UserDeactivated cascade handler             | Medium   | Deactivated user's file permissions not revoked                                    |
| No OrgArchived cascade handler                 | Low      | Org files not cascaded                                                             |

---

### 3.10 Notifications Module

**Purpose:** System-generated notifications with real-time delivery, TTL, and per-type suppression.

#### Notifications Domain Model

| Entity                          | Key Fields                                          |
| ------------------------------- | --------------------------------------------------- |
| `Notification` (Aggregate Root) | Id, UserId, Title, Message, Type, IsRead, CreatedAt |
| `NotificationSettings` (Entity) | UserId, Type, IsSuppressed                          |

#### Notification Types

Generated by 17 event handlers covering: user registration, profile updates, user deactivation, org creation, org archive, team creation, team member added, task creation, task assignment, task completion, meeting creation, meeting update, message sent, calendar event create/update, file upload, and org member added.

#### Notifications Business Rules

| Rule                                    | Status         | Implementation                                         |
| --------------------------------------- | -------------- | ------------------------------------------------------ |
| System-generated only (no user-to-user) | ✅ Implemented | `SendNotificationCommandHandler` is internal sealed    |
| Title & Message sanitized against XSS   | ✅ Implemented | `TextSanitizer` in `Notification.Create()`             |
| 30-day TTL for read notifications       | ✅ Implemented | `ClearOldNotificationsCommandHandler` purges > 30 days |
| Per-type suppression settings           | ✅ Implemented | `NotificationSettings` checked before delivery         |
| Real-time push via SignalR              | ✅ Implemented | `IRealtimeEventPublisher` + Redis backplane            |
| Mark as read / mark all as read         | ✅ Implemented | Domain methods                                         |

#### Notifications API Endpoints

| Method | Path                                 | Description                    |
| ------ | ------------------------------------ | ------------------------------ |
| GET    | `/api/v1/notifications`              | List notifications (paginated) |
| POST   | `/api/v1/notifications/{id}/read`    | Mark as read                   |
| POST   | `/api/v1/notifications/read-all`     | Mark all as read               |
| DELETE | `/api/v1/notifications/{id}`         | Delete notification            |
| GET    | `/api/v1/notifications/settings`     | Get notification settings      |
| PUT    | `/api/v1/notifications/settings`     | Update suppression settings    |
| GET    | `/api/v1/notifications/unread-count` | Get unread count               |

#### SignalR Hub: NotificationHub

| Method                   | Direction       | Description              |
| ------------------------ | --------------- | ------------------------ |
| `OnNotificationReceived` | Server → Client | Push new notification    |
| `OnNotificationRead`     | Server → Client | Notification marked read |

---

### 3.11 Audit Log Module

**Purpose:** Immutable audit trail for all significant system actions.

#### Audit Log Domain Model

| Entity                           | Key Fields                                                                           |
| -------------------------------- | ------------------------------------------------------------------------------------ |
| `AuditLogEntry` (Aggregate Root) | Id, Action, EntityType, EntityId, UserId, OldValues, NewValues, Timestamp, IpAddress |

#### Audit Log Business Rules

| Rule                                            | Status         | Implementation                                      |
| ----------------------------------------------- | -------------- | --------------------------------------------------- |
| Records are immutable (create only)             | ✅ Implemented | Only `Create()` factory method; no Update/Delete    |
| Automatic capture via `DomainEventAuditHandler` | ✅ Implemented | Listens to all domain events, creates audit entries |
| Query by entity, user, action, date range       | ✅ Implemented | Read store supports multi-filter queries            |

#### Audit Log API Endpoints

| Method | Path                      | Description                             |
| ------ | ------------------------- | --------------------------------------- |
| GET    | `/api/v1/audit-logs`      | List audit logs (paginated, filterable) |
| GET    | `/api/v1/audit-logs/{id}` | Get audit log entry                     |

#### Audit Log Known Gaps

| Gap                                  | Severity | Notes                                                              |
| ------------------------------------ | -------- | ------------------------------------------------------------------ |
| 1-year retention policy not enforced | Medium   | No scheduled cleanup job for old entries                           |
| Sensitive data redaction missing     | High     | Passwords/tokens captured in OldValues/NewValues without redaction |

---

## 4. Cross-Module Interaction Map

### 4.1 Event Cascade Matrix

| Event ↓ \ Handler →   | Auth | Users | Org | Teams | Tasks | Calendar | Meetings | Chat | Files | Notif | Audit |
| --------------------- | ---- | ----- | --- | ----- | ----- | -------- | -------- | ---- | ----- | ----- | ----- |
| **UserDeactivated**   | ❌   | —     | ✅  | ✅    | ✅    | ❌       | ✅       | ❌   | ❌    | ✅    | auto  |
| **OrgArchived**       | —    | —     | —   | ✅    | ✅    | ❌       | ✅       | ❌   | ❌    | ✅    | auto  |
| **TeamArchived**      | —    | —     | —   | —     | ✅    | ❌       | ❌       | ❌   | —     | auto  | auto  |
| **OrgMemberRemoved**  | —    | —     | —   | ✅    | ✅    | —        | —        | —    | —     | auto  | auto  |
| **TeamMemberRemoved** | —    | —     | —   | —     | ✅    | —        | ✅       | —    | —     | auto  | auto  |

**Legend:** ✅ Handler exists | ❌ Handler missing | — Not applicable | auto = AuditLog captures automatically

### 4.2 Integration Services (Synchronous Cross-Module Queries)

| Service                                     | Defined In   | Implemented In              | Consumed By                       |
| ------------------------------------------- | ------------ | --------------------------- | --------------------------------- |
| `IUserIdentityIntegrationService`           | SharedKernel | Users.Infrastructure        | Auth module                       |
| `IOrganizationMembershipIntegrationService` | SharedKernel | Organization.Infrastructure | Tasks, Teams, Chat, Notifications |
| `ITeamMembershipIntegrationService`         | SharedKernel | Teams.Infrastructure        | Tasks                             |
| `ITeamStatisticsIntegrationService`         | SharedKernel | Teams.Infrastructure        | Organization, Notifications       |
| `ICalendarScheduleIntegrationService`       | SharedKernel | Calendar.Infrastructure     | (Not yet consumed)                |
| `IMeetingScheduleIntegrationService`        | SharedKernel | Meetings.Infrastructure     | (Not yet consumed)                |

### 4.3 Cross-Module Cascade Coverage

**Fully cascaded operations:**

- Organization member removal → Teams membership + Task unassignment
- Team member removal → Task unassignment + Meeting attendance removal
- User deactivation → 5 modules handled (Org, Teams, Tasks, Meetings, Notifications)

**Partially cascaded operations:**

- Organization archive → Teams + Tasks + Meetings + Notifications (missing: Calendar, Chat, FileStorage)
- Team archive → Tasks only (missing: Meetings, Chat)

**Not cascaded:**

- User deactivation → Auth (tokens not revoked), Calendar, Chat, FileStorage

---

## 5. End-to-End Business Flows

### 5.1 New User Onboarding Flow

```plaintext
1. POST /api/v1/auth/register
   → Creates User (Status: Pending)
   → Raises UserRegisteredDomainEvent
   → NotificationHandler sends welcome notification
   → AuditLog entry created

2. Admin: POST /api/v1/users/{id}/activate
   → User.Activate() → Status: Active
   → UserActivatedDomainEvent raised
   → User can now log in

3. POST /api/v1/auth/login
   → PasswordHash verified (PBKDF2-SHA256)
   → Access token (15 min) + Refresh token (7 day) issued
   → Max 5 active refresh tokens per user

4. POST /api/v1/organizations/{orgId}/members
   → User added to organization
   → MemberAddedIntegrationEvent → Notification sent

5. POST /api/v1/teams/{teamId}/members
   → User added to team (requires org membership)
   → TeamMemberAddedNotificationHandler → Notification sent
```

### 5.2 Task Lifecycle Flow

```plaintext
1. POST /api/v1/tasks
   → Task.Create() [Status: ToDo, DueDate validated]
   → XSS sanitization on Title + Description
   → TaskCreatedDomainEvent → Notification to team
   → AuditLog entry

2. POST /api/v1/tasks/{id}/assign
   → Validates assignee is team member (via ITeamMembershipIntegrationService)
   → TaskAssignedDomainEvent → Notification to assignee

3. POST /api/v1/tasks/{id}/move {status: "InProgress"}
   → IsValidStatusTransition(ToDo → InProgress) ✓

4. POST /api/v1/tasks/{id}/move {status: "InReview"}
   → IsValidStatusTransition(InProgress → InReview) ✓

5. POST /api/v1/tasks/{id}/complete
   → Status → Done, CompletedAt set
   → TaskCompletedDomainEvent → Notification

6. POST /api/v1/tasks/{id}/reopen  (if needed)
   → Status Done → ToDo, CompletedAt cleared
   → TaskReopenedDomainEvent
```

### 5.3 Meeting Scheduling Flow

```plaintext
1. POST /api/v1/calendar/suggest-times
   → Checks Calendar events + Meeting conflicts for all attendees
   → Returns available time slots

2. POST /api/v1/meetings
   → Conflict check against existing meetings
   → Meeting.Create() [Status: Scheduled]
   → MeetingCreatedDomainEvent → Notification to attendees
   → Scheduled reminder job registered

3. POST /api/v1/meetings/{id}/attendees
   → Add attendee
   → RSVP: POST /api/v1/meetings/{id}/respond {status: "Accepted"}

4. POST /api/v1/meetings/{id}/start
   → Must be within ±5 min of StartTime
   → Only organizer can start
   → Status → InProgress

5. POST /api/v1/meetings/{id}/end
   → Status → Completed
   → PUT /api/v1/meetings/{id}/minutes (organizer adds notes)
```

### 5.4 Organization Archive Flow

```plaintext
1. POST /api/v1/organizations/{id}/archive
   → Only Owner role can archive
   → OrganizationArchivedDomainEvent raised

2. Async cascade (via Outbox):
   a. Teams: OrganizationArchivedArchiveTeamsHandler → All teams archived
      → Each team archive raises TeamArchivedIntegrationEvent
      → Tasks: TeamArchivedCancelTasksHandler → Team tasks cancelled
   b. Tasks: OrganizationArchivedCancelTasksHandler → Org tasks cancelled
   c. Meetings: OrganizationArchivedCancelMeetingsHandler → Future meetings cancelled
   d. Notifications: OrganizationArchivedNotificationHandler → All members notified
   e. AuditLog: Automatic entry
```

### 5.5 User Deactivation Flow

```plaintext
1. POST /api/v1/users/{id}/deactivate
   → User.Deactivate() → Status: Inactive
   → UserDeactivatedDomainEvent raised

2. Async cascade (via Outbox):
   a. Organization: UserDeactivatedRemoveMembershipHandler → Removed from all orgs
      → Each removal raises MemberRemovedFromOrganizationIntegrationEvent
      → Teams: MemberRemovedFromOrganizationRemoveTeamMembershipHandler → Removed from teams
      → Tasks: OrgMemberRemovedUnassignTasksHandler → Unassigned from tasks
   b. Teams: UserDeactivatedRemoveTeamMembershipHandler → Removed from all teams
      → TeamMemberRemovedIntegrationEvent raised
      → Tasks: TeamMemberRemovedUnassignTasksHandler → Unassigned
      → Meetings: TeamMemberRemovedFromMeetingsHandler → Removed from meetings
   c. Tasks: UserDeactivatedUnassignTasksHandler → Unassigned from all tasks
   d. Meetings: UserDeactivatedRemoveAttendanceHandler → Removed from all meetings
   e. Notifications: UserDeactivatedNotificationHandler → Admins notified
```

### 5.6 Chat Messaging Flow

```plaintext
1. POST /api/v1/chat/rooms (or via SignalR)
   → ChatRoom.Create() validates type rules (Direct=2, Group/Channel=2+)

2. SignalR: ChatHub.SendMessage
   → Message.Create() with XSS sanitization
   → Mention extraction (@{userId} pattern)
   → MessageSentDomainEvent → Notification to room members
   → Real-time push to connected clients via OnMessageReceived

3. SignalR: ChatHub.EditMessage (within 1 hour)
   → Message.Edit() validates time window
   → OnMessageEdited pushed to clients

4. SignalR: ChatHub.DeleteMessage (within 24 hours)
   → Message.Delete() validates time window
   → OnMessageDeleted pushed to clients

5. Typing indicators:
   → StartTyping/StopTyping → OnTypingStarted/OnTypingStopped
```

---

## 6. Data Flow & State Machines

### 6.1 Task Status Transitions

| From \ To      | ToDo        | InProgress | InReview | Done | Cancelled |
| -------------- | ----------- | ---------- | -------- | ---- | --------- |
| **ToDo**       | —           | ✅         | ❌       | ❌   | ✅        |
| **InProgress** | ❌          | —          | ✅       | ❌   | ✅        |
| **InReview**   | ❌          | ❌         | —        | ✅   | ✅        |
| **Done**       | ✅ (Reopen) | ❌         | ❌       | —    | ❌        |
| **Cancelled**  | ❌          | ❌         | ❌       | ❌   | —         |

### 6.2 Meeting Status Transitions

| From \ To      | Scheduled | InProgress | Completed | Cancelled |
| -------------- | --------- | ---------- | --------- | --------- |
| **Scheduled**  | —         | ✅ (±5min) | ❌        | ✅        |
| **InProgress** | ❌        | —          | ✅        | ✅        |
| **Completed**  | ❌        | ❌         | —         | ❌        |
| **Cancelled**  | ❌        | ❌         | ❌        | —         |

### 6.3 User Status Transitions

| From \ To     | Pending | Active | Inactive | Suspended |
| ------------- | ------- | ------ | -------- | --------- |
| **Pending**   | —       | ✅     | ❌       | ❌        |
| **Active**    | ❌      | —      | ✅       | ✅        |
| **Inactive**  | ❌      | ❌     | —        | ❌        |
| **Suspended** | ❌      | ✅     | ❌       | —         |

### 6.4 Meeting Attendee Response Flow

```text
Invited → Accepted
Invited → Declined
Accepted → Declined (change mind)
Declined → Accepted (change mind)
Any → Attended (when meeting starts)
```

### 6.5 Calendar Attendee Response Flow

```text
Pending → Accepted
Pending → Declined
Accepted → Declined
Declined → Accepted
```

---

## 7. Conflict Resolution & Business Rules

### 7.1 Scheduling Conflicts

| Scenario                                    | Resolution                                                    |
| ------------------------------------------- | ------------------------------------------------------------- |
| Calendar event overlaps with existing event | **Blocked** — `HasOverlapAsync()` returns error               |
| Meeting overlaps with existing meeting      | **Blocked** — conflict check in `CreateMeetingCommandHandler` |
| Calendar event overlaps with meeting        | **Not checked** — gap in cross-module validation              |
| Meeting scheduled during calendar event     | **Partially checked** — via `SuggestMeetingTimesQuery`        |

### 7.2 Membership Conflicts

| Scenario                       | Resolution                                                          |
| ------------------------------ | ------------------------------------------------------------------- |
| Add non-org member to team     | **Blocked** — permission check prevents access                      |
| Assign non-team member to task | **Blocked** — `AssignTaskCommandHandler` validates team membership  |
| Remove last owner from org     | **Blocked** — domain check: "Cannot remove the last owner"          |
| Remove team lead               | **Blocked** — "Cannot remove team lead. Transfer leadership first." |
| Add > 2 members to Direct chat | **Blocked** — domain validation in `ChatRoom.Create()`              |

### 7.3 Time Window Rules

| Rule                    | Window              | Enforcement                          |
| ----------------------- | ------------------- | ------------------------------------ |
| Chat message edit       | 1 hour              | Domain check in `Message.Edit()`     |
| Chat message delete     | 24 hours            | Domain check in `Message.Delete()`   |
| Task comment edit       | 24 hours            | Domain check in `Task.EditComment()` |
| Meeting start           | ±5 min of scheduled | Domain check in `Meeting.Start()`    |
| Notification TTL (read) | 30 days             | Background cleanup job               |

### 7.4 Capacity Limits

| Resource              | Limit     | Enforcement                               |
| --------------------- | --------- | ----------------------------------------- |
| Task checklist items  | 50        | Domain: `_checklistItems.Count >= 50`     |
| Task labels           | 20        | Domain: `_labels.Count >= 20`             |
| File upload size      | 50 MB     | Domain: `MaxFileSizeBytes = 52,428,800`   |
| Active refresh tokens | 5         | Application: oldest revoked when exceeded |
| Failed login attempts | 5         | Application: 15-min lockout               |
| Avatar URL length     | 500 chars | Validator                                 |
| GraphQL query depth   | 15        | Middleware                                |
| GraphQL complexity    | 200       | Middleware                                |

---

## 8. API Surface Reference

### 8.1 REST API Convention

```text
Base: /api/v1/{module}/{resource}
Content-Type: application/json
Auth: Bearer JWT in Authorization header
Errors: RFC 7807 ProblemDetails format
Pagination: PagedList<T> with page/pageSize parameters
Idempotency: Idempotency-Key header for POST mutations
```

### 8.2 GraphQL Endpoint

```text
Endpoint: /graphql
Auth: Bearer JWT
Protection: Max depth 15, complexity 200
DataLoaders: Users, Teams, Tasks, Organizations, Meetings
```

### 8.3 Error Response Format

```json
{
  "type": "https://tools.ietf.org/html/rfc7807",
  "title": "Business Rule Violation",
  "status": 400,
  "detail": "Cannot remove the last owner of the organization",
  "traceId": "00-abc123..."
}
```

### 8.4 Pagination Response Format

```json
{
  "items": [...],
  "page": 1,
  "pageSize": 20,
  "totalCount": 150,
  "hasNextPage": true,
  "hasPreviousPage": false
}
```

---

## 9. Real-Time Events Reference

### 9.1 SignalR Hubs

| Hub             | Path                  | Auth         |
| --------------- | --------------------- | ------------ |
| ChatHub         | `/hubs/chat`          | JWT required |
| NotificationHub | `/hubs/notifications` | JWT required |

Both hubs protected by `HubRateLimitingFilter` and Redis backplane for multi-instance scaling.

### 9.2 GraphQL Subscriptions

| Subscription             | Description                   |
| ------------------------ | ----------------------------- |
| `onTaskCreated`          | New task in scope             |
| `onTaskUpdated`          | Task status/assignment change |
| `onTaskDeleted`          | Task deleted                  |
| `onMeetingCreated`       | New meeting                   |
| `onMeetingUpdated`       | Meeting change                |
| `onCalendarEventCreated` | New calendar event            |
| `onCalendarEventUpdated` | Calendar event change         |
| `onMessageReceived`      | New chat message              |
| `onNotificationReceived` | New notification              |

---

## 10. Security & Authorization Model

### 10.1 Authentication

| Mechanism        | Details                                            |
| ---------------- | -------------------------------------------------- |
| Password hashing | PBKDF2-SHA256, 100K iterations, 128-bit salt       |
| Access token     | JWT, 15-min TTL, signed with RSA                   |
| Refresh token    | Opaque, 7-day TTL, one-time use, rotation enforced |
| Lockout          | 5 failed attempts → 15-min lock                    |

### 10.2 Authorization

- **IDOR Protection:** `ICurrentUserService` validates ownership in 20+ command handlers
- **Role-based:** Organization roles (Owner/Admin/Member) checked in domain
- **Permission-based:** `[Authorize(Policy = Permissions.X)]` on endpoints

### 10.3 Input Validation

- **FluentValidation:** 87 validators covering all command inputs
- **XSS Prevention:** `TextSanitizer.SanitizePlainText()` using `Ganss.Xss.HtmlSanitizer` applied to:
  - Task: Title, Description
  - Chat: Message Content
  - Meeting: Description
  - Calendar: Description, Location
  - User: Bio
  - Notification: Title, Message

### 10.4 Infrastructure Security

| Control                                       | Status |
| --------------------------------------------- | ------ |
| Security headers (CSP, X-Frame-Options, etc.) | ✅     |
| CORS lockdown (specific origins)              | ✅     |
| Rate limiting (Redis-backed, per-endpoint)    | ✅     |
| PII sanitization in logs                      | ✅     |
| GraphQL depth/complexity limits               | ✅     |
| SignalR auth + rate limiting                  | ✅     |
| REST idempotency (Idempotency-Key header)     | ✅     |

---

## 11. Regression Risk Analysis

### 11.1 Changes Made in This Audit Cycle

| Change                                                   | Risk Area               | Regression Test Cases                                                                                                                                        |
| -------------------------------------------------------- | ----------------------- | ------------------------------------------------------------------------------------------------------------------------------------------------------------ |
| XSS sanitization added to Calendar, Users, Notifications | Data integrity          | Verify stored text is clean; verify legitimate text with `<` `>` characters preserved correctly                                                              |
| `Done → ToDo` transition added (ReopenTask)              | Task state machine      | Verify only Done→ToDo allowed (not Done→InProgress); verify CompletedAt is cleared; verify previously terminal Done behavior unchanged for other transitions |
| OrganizationArchivedCancelMeetingsHandler added          | Meeting lifecycle       | Verify only future/scheduled meetings cancelled; verify completed meetings untouched; verify idempotency (double dispatch)                                   |
| OrganizationArchivedNotificationHandler added            | Notification delivery   | Verify all org members receive notification; verify idempotent (no duplicate notifications)                                                                  |
| `GetMemberUserIdsAsync` added to integration service     | Shared interface change | Verify returns correct member list; verify empty org returns empty list                                                                                      |
| StopAsync added to CacheWarmupHostedService              | Startup/shutdown        | Verify graceful shutdown completes; verify no crash on double-stop                                                                                           |
| StopAsync added to CacheInvalidationSubscriber           | Pub/sub lifecycle       | Verify Redis unsubscribe called; verify no message loss during shutdown                                                                                      |

### 11.2 High-Risk Areas

| Area                                 | Risk                                                       | Mitigation                                                        |
| ------------------------------------ | ---------------------------------------------------------- | ----------------------------------------------------------------- |
| Task state machine change            | New `Reopen()` path could conflict with existing workflows | State machine has explicit transition table; only Done→ToDo added |
| Outbox event processing ordering     | New handlers may execute in unexpected order               | All handlers are idempotent; order-independent                    |
| Integration service interface change | New method could break existing implementations            | Only addition (no signature changes); backward compatible         |
| TextSanitizer on existing data       | Existing stored data may contain HTML that was intentional | Sanitizer only affects new writes; existing data untouched        |

### 11.3 Critical Test Cases for QA

1. **Create task → Complete → Reopen → verify status is ToDo, CompletedAt is null**
2. **Archive organization → verify meetings cancelled, teams archived, tasks cancelled, members notified**
3. **Create calendar event with `<script>` in description → verify sanitized on retrieval**
4. **Update user bio with HTML → verify sanitized on retrieval**
5. **Send notification with HTML in title → verify sanitized**
6. **Deactivate user → verify removed from orgs, teams, tasks, meetings**
7. **Shutdown server during cache warmup → verify clean exit (no hung process)**
8. **Create task with > 50 checklist items → verify domain error**
9. **Edit chat message after 1 hour → verify rejected**
10. **Start meeting outside ±5 min window → verify rejected**

---

## 12. Known Gaps & Implementation Status

### 12.1 Gap Severity Matrix

| #   | Module      | Gap                                                              | Severity   | Impact                                                | Recommendation               |
| --- | ----------- | ---------------------------------------------------------------- | ---------- | ----------------------------------------------------- | ---------------------------- |
| G1  | Calendar    | Recurring events not implemented                                 | **High**   | Major feature gap for daily users                     | Post-launch P1               |
| G2  | Calendar    | Timezone handling missing                                        | **High**   | Users in different timezones will see wrong times     | Post-launch P1               |
| G3  | FileStorage | 7-day soft delete not implemented (hard deletes)                 | **High**   | GDPR data recovery compliance risk                    | Pre-launch or launch-day fix |
| G4  | FileStorage | Cleanup job stub not wired                                       | **High**   | Pairs with G3                                         | Pre-launch or launch-day fix |
| G5  | AuditLog    | Sensitive data redaction missing                                 | **High**   | Password hashes/tokens may appear in audit logs       | Pre-launch fix               |
| G6  | AuditLog    | 1-year retention not enforced                                    | **Medium** | DB growth unbounded; compliance risk                  | Post-launch P2               |
| G7  | Auth        | No UserDeactivated token revocation                              | **Medium** | Deactivated users' tokens valid until expiry (15 min) | Post-launch P2 (low window)  |
| G8  | Chat        | No cascade handlers (UserDeactivated, OrgArchived, TeamArchived) | **Medium** | Orphaned chat memberships                             | Post-launch P2               |
| G9  | Calendar    | No cascade handlers                                              | **Medium** | Orphaned calendar entries                             | Post-launch P2               |
| G10 | Meetings    | No TeamArchived cascade                                          | **Medium** | Team meetings not cancelled on archive                | Post-launch P2               |
| G11 | Meetings    | Recording consent missing                                        | **Low**    | Legal risk if recordings enabled                      | Pre-recording feature        |
| G12 | Org/Teams   | No max member limit                                              | **Low**    | Theoretical scale issue                               | Post-launch P3               |
| G13 | Auth        | Docs say BCrypt, code uses PBKDF2                                | **Low**    | Documentation inaccuracy only                         | Update docs                  |

### 12.2 Implementation Completeness by Module

| Module        | Rules Checked | Implemented | %        | Grade  |
| ------------- | ------------- | ----------- | -------- | ------ |
| Auth          | 4             | 3           | 75%      | B      |
| Users         | 3             | 3           | 100%     | A      |
| Organization  | 4             | 3           | 75%      | B      |
| Teams         | 5             | 3           | 60%      | C+     |
| **Tasks**     | **5**         | **5**       | **100%** | **A**  |
| Calendar      | 4             | 1           | 25%      | D      |
| Meetings      | 4             | 2           | 50%      | C      |
| **Chat**      | **7**         | **7**       | **100%** | **A**  |
| FileStorage   | 5             | 3           | 60%      | C+     |
| Notifications | 4             | 3           | 75%      | B      |
| AuditLog      | 3             | 1           | 33%      | D      |
| **Overall**   | **48**        | **34**      | **71%**  | **B-** |

---

## 13. Product Upgrade Roadmap

### 13.1 Phase 1 — Pre-Launch Fixes (Required)

| Item                     | Module      | Effort | Description                                                                 |
| ------------------------ | ----------- | ------ | --------------------------------------------------------------------------- |
| Soft delete grace period | FileStorage | Medium | Change `DeleteFile` to set `IsDeleted=true`, implement cleanup job          |
| Audit log redaction      | AuditLog    | Small  | Add `SensitiveFieldRedactor` to `DomainEventAuditHandler` before persisting |

### 13.2 Phase 2 — Post-Launch Sprint 1 (High Value)

| Item                      | Module   | Effort | Description                                                       |
| ------------------------- | -------- | ------ | ----------------------------------------------------------------- |
| Calendar recurring events | Calendar | Large  | Add recurrence rules (RRULE), event expansion, exception handling |
| Calendar timezone support | Calendar | Medium | Add `TimeZoneId` field, convert to/from UTC for display           |
| Chat cascade handlers     | Chat     | Small  | Add UserDeactivated/OrgArchived/TeamArchived handlers             |
| Calendar cascade handlers | Calendar | Small  | Add UserDeactivated handler                                       |
| Audit log retention job   | AuditLog | Small  | Register `IScheduledJobHandler` to purge entries > 1 year         |

### 13.3 Phase 3 — Post-Launch Sprint 2 (Enhancement)

| Item                        | Module             | Effort | Description                                               |
| --------------------------- | ------------------ | ------ | --------------------------------------------------------- |
| Meeting recording consent   | Meetings           | Medium | Add `RequiresConsentForRecording` field, consent workflow |
| Read replica routing        | Infrastructure     | Medium | Enable `ConnectionRouter` for query separation            |
| File storage virus scanning | FileStorage        | Medium | Integrate ClamAV or cloud scanning on upload              |
| Task templates              | Tasks              | Medium | Reusable task templates with predefined checklists/labels |
| Calendar sharing            | Calendar           | Medium | Share calendars with team members                         |
| Meeting transcription       | Meetings           | Large  | AI-powered meeting minutes from recordings                |
| Advanced search             | Global             | Large  | Full-text search across tasks, messages, files            |
| Mobile push notifications   | Notifications      | Medium | Firebase/APNs integration                                 |
| Organization billing/plans  | Organization       | Large  | Subscription tiers with member limits                     |
| Team analytics dashboard    | Teams              | Medium | Velocity, burndown, member activity metrics               |
| Chat file sharing           | Chat + FileStorage | Small  | Attach files to chat messages                             |
| Webhook integrations        | Global             | Large  | Outbound webhooks for third-party integrations            |

---

## 14. Real-World Simulation Scenarios

### 14.1 Scenario: New Company Onboarding (Day 1)

```text
Actor: IT Admin (Alex)

1. Alex registers → Gets welcome notification
2. System admin activates Alex → Alex can log in
3. Alex creates organization "Acme Corp"
   → Alex is auto-assigned Owner role
   → OrgCreatedNotification sent
4. Alex bulk invites 50 employees
   → POST /api/v1/organizations/{id}/members/bulk-invite
   → 50 MemberAdded notifications generated
5. Alex creates 5 teams (Engineering, Design, Marketing, Sales, HR)
   → Each team creation notifies members
6. Alex creates task boards per team
   → Creates initial tasks with checklists and labels
7. Alex schedules a company all-hands meeting
   → Conflict check runs for 50 attendees
   → All invited, RSVP tracked

Expected outcomes:
✅ All 50 users onboarded
✅ 5 teams with correct membership
✅ Notifications delivered to all users
✅ Meeting created without conflicts
✅ Audit trail captures all actions
```

### 14.2 Scenario: Daily Workflow (Week 2)

```text
Actors: Dev Team (5 members)

Morning:
1. Team lead creates 3 tasks for the sprint
   → Assigns to team members
   → Sets due dates (validated: no past dates)
   → Adds checklist items (max 50 enforced)
2. Members receive task notifications
3. Member A starts Task 1 → Status: InProgress
4. Team has standup meeting
   → POST /meetings/start (within ±5 min window)
   → Meeting runs → POST /meetings/end
   → Organizer adds minutes

Afternoon:
5. Member A moves Task 1 to InReview
6. Team lead reviews → Completes Task 1
7. Member B has questions → Opens Direct chat with Member A
   → Messages exchanged with real-time delivery
   → @mention triggers notification
8. Member B realizes Task 2 is wrong → Comments on task
9. Team lead reopens Task 1 for revisions
   → POST /tasks/{id}/reopen → Status: ToDo

Evening:
10. Member A uploads design file (40MB < 50MB limit)
    → Access control: Restricted to team
11. Calendar overlap detected when scheduling review meeting
    → Error returned, user picks new time

Expected outcomes:
✅ Task lifecycle working (ToDo→InProgress→InReview→Done→Reopen→ToDo)
✅ Real-time chat delivery
✅ Meeting time windows enforced
✅ File upload within limits
✅ Overlap detection working
```

### 14.3 Scenario: Employee Offboarding

```text
Actor: HR Admin (removes departing employee)

1. Admin deactivates user
   → POST /api/v1/users/{id}/deactivate

2. Cascade triggers (async via Outbox):
   a. Organization: User removed from "Acme Corp" membership
      → Cascades: Removed from all teams
      → Cascades: Unassigned from all tasks
   b. Teams: User removed from "Engineering" team
      → Cascades: Unassigned from team tasks
      → Cascades: Removed from team meeting attendance
   c. Tasks: User unassigned from 3 active tasks
   d. Meetings: User removed from 2 upcoming meetings
   e. Notifications: Admin notified of deactivation

3. After cascade completes:
   ✅ User cannot log in (but access token valid for up to 15 min — known gap)
   ✅ Not a member of any org/team
   ✅ Not assigned to any tasks
   ✅ Not attending any meetings
   ❌ Still in chat rooms (known gap — no Chat cascade handler)
   ❌ Calendar events remain (known gap — no Calendar cascade handler)
   ❌ Files still accessible with user's permissions (known gap — no FileStorage cascade handler)
```

### 14.4 Scenario: Organization Shutdown

```text
Actor: Org Owner (archives organization)

1. Owner archives organization
   → POST /api/v1/organizations/{id}/archive

2. Cascade triggers:
   a. Teams: All 5 teams archived
      → Each team archive: All team tasks cancelled
   b. Tasks: All org tasks cancelled directly
   c. Meetings: All future meetings cancelled
   d. Notifications: All 50 members notified

3. After cascade:
   ✅ All teams archived (5 teams)
   ✅ All tasks cancelled (30+ tasks)
   ✅ Future meetings cancelled
   ✅ All members received notification
   ❌ Chat rooms still active (known gap)
   ❌ Calendar events unchanged (known gap)
   ❌ Files still accessible (known gap)
```

### 14.5 Scenario: Concurrent Access Edge Cases

```text
1. Two users claim the same task simultaneously
   → EF Core concurrency token prevents double-assignment
   → One succeeds, other gets ConcurrencyException → retry

2. Two users edit the same chat message (impossible: only sender can edit)
   → Domain rule: only SenderId can edit → second user gets Forbidden

3. Meeting start race condition (two organizer tabs)
   → First Start() succeeds → Status: InProgress
   → Second Start() fails → Already started

4. File upload exceeds 50MB
   → Domain validation catches before storage
   → Error: "File size exceeds maximum of 50MB"

5. 6th login with wrong password
   → Account locked for 15 minutes
   → loginAttemptCount >= 5 check returns lockout error
```

### 14.6 Scenario: System Failure & Recovery

```text
1. OutboxWorker crashes mid-dispatch
   → Messages remain in outbox (uncommitted = lost, committed = retry)
   → Worker restarts, re-processes pending messages
   → IdempotentDomainEventHandler prevents duplicate processing

2. Redis cache goes down
   → CacheInvalidationSubscriber reconnects on restart
   → Queries bypass cache, hit database directly
   → Application degrades gracefully (slower, not broken)

3. Database connection pool exhausted
   → Health checks report Unhealthy
   → Load balancer routes traffic away
   → Pool recovers when connections freed

4. Server shutdown during request processing
   → CacheWarmupHostedService.StopAsync() logs and exits cleanly
   → CacheInvalidationSubscriber.StopAsync() unsubscribes from Redis
   → No hung background tasks
```

---

## 15. Release Decision

### 15.1 Scoring Summary

| Category            | Score      | Notes                                                                          |
| ------------------- | ---------- | ------------------------------------------------------------------------------ |
| Security            | 9/10       | Comprehensive: IDOR, XSS, rate limiting, JWT hardening, CORS, security headers |
| Architecture        | 9/10       | Clean module boundaries, no cross-module violations, proper CQRS               |
| Core Business Logic | 8/10       | Tasks, Chat, Users excellent; Calendar and AuditLog have gaps                  |
| Cascade Handling    | 7/10       | User deactivation solid (5/9 modules); missing Chat, Calendar, FileStorage     |
| Testing             | 8/10       | 333 tests, architecture guards; load tests cover core flows                    |
| Infrastructure      | 9/10       | Docker, health checks, OpenTelemetry, Sentry, Redis, RabbitMQ                  |
| API Design          | 9/10       | 87 validators, ProblemDetails, idempotency, proper REST conventions            |
| **Overall**         | **8.4/10** |                                                                                |

### 15.2 Release Recommendation

## CONDITIONAL GO ✅

**The system is ready for production launch with the following conditions:**

### Must Fix Before Launch (Blocking)

| #   | Item                                                         | Effort             | Reason                                                             |
| --- | ------------------------------------------------------------ | ------------------ | ------------------------------------------------------------------ |
| 1   | Audit log sensitive data redaction                           | Small (1-2 hours)  | Password hashes appearing in audit logs is a security exposure     |
| 2   | File storage soft delete (change hard-delete to soft-delete) | Medium (2-4 hours) | Current behavior permanently deletes files with no recovery window |

#### Should Fix Within First Sprint Post-Launch

| #   | Item                                    | Effort            | Reason                                                   |
| --- | --------------------------------------- | ----------------- | -------------------------------------------------------- |
| 3   | File storage cleanup job implementation | Small (1-2 hours) | Complete the soft-delete lifecycle                       |
| 4   | Chat module cascade handlers            | Small (2-3 hours) | Orphaned memberships after user deactivation/org archive |
| 5   | Auth token revocation on deactivation   | Small (1 hour)    | 15-min window of valid tokens for deactivated users      |
| 6   | Audit log 1-year retention job          | Small (1 hour)    | Unbounded DB growth                                      |

#### Can Wait (Post-Launch Roadmap)

| #   | Item                                  | Notes                                       |
| --- | ------------------------------------- | ------------------------------------------- |
| 7   | Calendar recurring events             | Major feature, not blocking MVP             |
| 8   | Calendar timezone support             | Solvable via UTC convention + FE display    |
| 9   | Meeting recording consent             | Only needed when recordings feature is live |
| 10  | Calendar/FileStorage cascade handlers | Lower data consistency risk                 |
| 11  | Max member limits (org/team)          | Theoretical scale concern                   |
| 12  | Read replica routing                  | Performance optimization for scale          |

### 15.3 Risk Assessment

| Risk                                  | Likelihood | Impact | Mitigation                                        |
| ------------------------------------- | ---------- | ------ | ------------------------------------------------- |
| Audit log data exposure               | Medium     | High   | Fix #1 before launch                              |
| Accidental file hard-delete           | Medium     | High   | Fix #2 before launch                              |
| Orphaned chat memberships             | High       | Low    | Sprint 1 fix; cosmetic not functional             |
| Deactivated user 15-min access window | Low        | Medium | Access token is short-lived; risk is time-bounded |
| Calendar without timezones            | High       | Medium | Document UTC-only policy; FE handles display      |
| Scale without member limits           | Low        | Low    | Monitor; add limits when needed                   |

### 15.4 Confidence Level

**Backend readiness: 85%** — Core flows are solid. Security is strong. Architecture is clean. Two blocking items (audit redaction + file soft-delete) require small fixes. Post-launch sprint covers remaining medium-priority gaps.

---

### End of Unified System Business Specification Document
