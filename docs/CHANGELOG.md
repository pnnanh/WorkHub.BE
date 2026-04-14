# Changelog

All notable changes to WorkHub Backend are documented here.
Format follows [Keep a Changelog](https://keepachangelog.com/) + [Conventional Commits](https://www.conventionalcommits.org/).

---

## [Unreleased]

### Added (Unreleased)

- Custom CQRS dispatch (`CustomRequestSender`) replacing MediatR dependency
- `MediatorMigration` config with `Adapter` / `DualRun` modes for gradual transition
- `DefaultRequestSenderAdapter` for backward compatibility
- DualRun telemetry and result comparison metrics
- Chat thread replies, pinned messages, room mute or unmute, room deletion, and mention notifications
- Task labels, checklist reorder, due-today and due-this-week statistics, and bulk task operations
- Chat schema migration `AddMessagePinAndRoomMuteSupport`
- GraphQL mutations expanded from 4 to 10: `bulkUpdateTaskStatus`, `bulkAssignTasks`, `bulkCancelTasks`, `addTaskLabel`, `removeTaskLabel`, `reorderTaskChecklist`
- GraphQL relationship fields: `User.teams`, `User.organizations`, `User.assignedTasks`, `Team.lead`, `Team.members`, `Meeting.organizer`
- Batch query handlers: `GetUsersByIdsQuery`, `GetTeamsByIdsQuery`, `GetMeetingsByIdsQuery`, `GetTeamsByUserIdQuery`, `GetOrganizationsByUserIdQuery`
- GraphQL subscription topic integration tests (`GQL-SUB-01`, `GQL-SUB-02`) validating all 9 topic naming patterns
- GraphQL relationship resolver integration tests (`GQL-INT-08`, `GQL-INT-09`, `GQL-INT-10`)
- Notifications migration `EnhanceNotificationsSoftDeletePriorityFiltering`
- Notification priority support (`Low`, `Medium`, `High`, `Urgent`) and soft-delete query filtering
- DB-level unique index for active task titles per organization (`UX_Tasks_OrganizationId_Title_Active`)

### Changed (Unreleased)

- `IRequestSender` now resolves handlers directly via DI instead of MediatR
- Module registration uses `AddModuleCqrs<T>()` instead of `AddModuleMediatR<T>()`
- OutboxProcessor publishes via `IEventPublisher` instead of MediatR `IPublisher`
- `UsersDataLoader`, `TeamsDataLoader`, `MeetingsDataLoader` now use batch queries (N+1 eliminated)
- GraphQL `myTasks` query fixed to correctly filter by authenticated user's `AssigneeId`
- `createTask`, `createTeam`, `createMeeting` mutations now enforce authentication guard consistently
- Auth refresh/logout now revoke current access token when bearer token is provided
- JWT generation now includes role claims with safe fallback to `Member`
- Notifications API now supports filtering by notification type and cached unread-count query
- Outbox poison messages are terminally marked to prevent infinite retries
- Health endpoints (`/health`, `/health/ready`) are now probe-friendly without authorization

### Removed (Unreleased)

- MediatR NuGet package dependency (fully removed from all projects)

---

## [3.2.1] — 2026-03-15

### Added (3.2.1)

- Redis Commander (port 8081) and Adminer (port 8080) to docker-compose
- `HubRateLimitingFilter` for SignalR ChatHub (SendMessage: 30/min, Typing: 120/min)
- Cursor-based pagination for chat message history (`beforeMessageId` parameter)
- SSE notification stream (`GET /api/notifications/stream`) with 30s heartbeat

### Fixed (3.2.1)

- Token validation middleware now checks blacklist before processing
- Chat room creator transfer correctly updates member role

---

## [3.2.0] — 2026-02-28

### Added (3.2.0)

- GraphQL API via HotChocolate 15.1.12 (`/graphql`)
  - 11 queries (tasks, users, teams, meetings, organizations)
  - 4 mutations (createTask, updateProfile, createTeam, createMeeting)
  - 9 subscriptions (real-time task, chat, notification, meeting, presence events)
  - 5 DataLoaders (N+1 prevention)
  - 5 custom types (User, Team, Task, Organization, Meeting)
- Feature flags via `Microsoft.FeatureManagement` (GraphQL, AdvancedSearch, VideoMeetings, etc.)
- `IGraphQLEventPublisher` for publishing subscription events from domain event handlers

### Changed (3.2.0)

- Upgraded HotChocolate from 14.x to 15.1.12

---

## [3.1.0] — 2026-01-20

### Added (3.1.0)

- AuditLog module (5 endpoints) with immutable records and configurable retention
- Audit log export (CSV/JSON) for compliance
- Cross-module domain event subscriptions (all modules → AuditLog)
- OpenTelemetry integration (traces + metrics via OTLP exporter)
- `MetricsMiddleware` and `MetricsController` for application metrics
- `WorkHubInstrumentation` for custom OpenTelemetry meters

### Changed (3.1.0)

- Background cleanup service now handles audit log retention (90 days)

---

## [3.0.0] — 2025-12-01

### Added (3.0.0)

- FileStorage module (11 endpoints) with upload, download, pre-signed URLs
- File type whitelist and 50MB size limit
- Azure Blob / S3 storage strategy for production
- SHA-256 content hashing for integrity verification
- Organization invitation system (bulk invite, resend, cancel)
- Team unarchive functionality

### Changed (3.0.0)

- **BREAKING:** Upgraded to .NET 10
- **BREAKING:** EF Core upgraded to 10.0.5
- Upgraded all NuGet packages to latest compatible versions

---

## [2.5.0] — 2025-10-15

### Added (2.5.0)

- Chat module with real-time messaging (SignalR ChatHub)
  - Room types: Direct, Group, Channel
  - Message reactions (6 types)
  - Typing indicators with 3s debounce
  - Message edit (1h window) and soft delete (24h window)
- User presence tracking via Redis `IConnectionTracker`
- `UserPresenceController` (4 endpoints)

---

## [2.4.0] — 2025-09-01

### Added (2.4.0)

- Meetings module (20 endpoints)
  - Full meeting lifecycle: Scheduled → InProgress → Completed/Cancelled
  - Agenda items, minutes, action items
  - Cross-module schedule conflict checks with Calendar
- Meeting reminders via `ScheduledJobBackgroundService`

---

## [2.3.0] — 2025-07-15

### Added (2.3.0)

- Calendar module (13 endpoints)
  - Event types: Meeting, Personal, Leave, TaskDeadline
  - Conflict detection and availability checks
  - Time suggestion algorithm for multi-attendee scheduling
- Notification module (10 endpoints + SSE stream)
  - 15 notification types covering all modules
  - Auto-cleanup of read notifications (30 days)

---

## [2.2.0] — 2025-06-01

### Added (2.2.0)

- Tasks module (26 endpoints)
  - Status workflow: Todo → InProgress → InReview → Done (+ Cancelled)
  - Comments, checklist items, reminders, attachments
  - Task duplication and history tracking
  - Overdue detection and statistics
- Policy-based authorization (TaskCreate, TaskRead, TaskUpdate, etc.)

---

## [2.1.0] — 2025-04-15

### Added (2.1.0)

- Teams module (12 endpoints)
  - Team leadership model with transfer
  - Archive/unarchive with cascade to tasks
- Organization module (15 endpoints)
  - Role hierarchy: Owner > Admin > Member
  - Last Owner protection
  - Archive cascades: teams → tasks → meetings

---

## [2.0.0] — 2025-03-01

### Added (2.0.0)

- Modular monolith architecture (Clean Architecture + DDD + CQRS)
- BuildingBlocks: `ICommand`, `IQuery`, `IRequestSender`, `Result<T>`, `AggregateRoot<TId>`
- SharedKernel: 18 domain enums, 3 value objects (Email, Address, PhoneNumber)
- Transactional Outbox pattern (`OutboxInterceptor` + `OutboxProcessor`)
- Idempotent domain event handling (`ProcessedMessage`)
- Auth module (8 endpoints) — JWT + refresh tokens, registration, password management
- Users module (10 endpoints) — Profile management, search, status workflow
- Infrastructure: Redis caching, distributed rate limiting, SendGrid email
- WorkHub.OutboxWorker with 4 background services

### Changed (2.0.0)

- **BREAKING:** Complete rewrite from monolithic to modular monolith architecture

---

## [1.0.0] — 2025-01-15

### Added (1.0.0)

- Initial monolithic ASP.NET Core backend
- Basic CRUD for users and organizations
- JWT authentication
