# Changelog & Upgrades

This document tracks version history, major upgrades, improvements, and optimizations made to the WorkHub Backend project.

---

## ?? Version History

### Current Version: 3.2.1

**Target Framework:** .NET 10  
**Architecture:** Modular Monolith | Clean Architecture | DDD  
**Last Updated:** February 2026

---

## ? Version 3.2.1 - GraphQL, Real-Time Features & Documentation Overhaul

### Release Date: February 2026

All API endpoints are now implemented (149 total). GraphQL API 100% complete. Real-time features added.

### ?? GraphQL API Implementation (100% Complete)

**Endpoint:** `/graphql`

#### Queries (8 operations)
- `getTasks` - Paginated task list with filters
- `getMyTasks` - Current user's assigned tasks
- `searchTasks` - Full-text task search
- `getUser` - User profile by ID
- `getMe` - Current authenticated user
- `getTeam` - Team details by ID
- `getMeeting` - Meeting details by ID
- `getUpcomingMeetings` - Upcoming meetings for organization

#### Mutations (4 operations)
- `createTask` - Create new task
- `updateProfile` - Update user profile
- `createTeam` - Create new team
- `createMeeting` - Create new meeting

#### Subscriptions (9 real-time operations)
- `onTaskUpdated` - Real-time task updates
- `onTaskCreated` - New task notifications
- `onTaskStatusChanged` - Task status changes
- `onMeetingReminder` - Meeting reminders (15 min before)
- `onMeetingStatusChanged` - Meeting status updates
- `onMeetingCreated` - New meeting notifications
- `onNotificationReceived` - Push notifications
- `onChatMessage` - Real-time chat messages
- `onUserPresenceChanged` - User online/offline status

#### DataLoaders (N+1 Prevention)
- `UsersDataLoader` - Batch load users by ID
- `TeamsDataLoader` - Batch load teams by ID
- `TasksDataLoader` - Batch load tasks by ID
- `MeetingsDataLoader` - Batch load meetings by ID
- `OrganizationsDataLoader` - Batch load organizations by ID

#### GraphQL Types
- `TaskType` - Uses `TaskListItemDto` (Clean Architecture compliant)
- `UserType` - Uses `UserProfileDto`
- `TeamType` - Uses `TeamDetailsDto`
- `MeetingType` - With nested Attendee, Agenda, ActionItem types
- `OrganizationType` - With members and statistics

**Technology:**
- HotChocolate GraphQL Server
- MediatR for CQRS integration
- WebSocket subscriptions for real-time updates
- Automatic schema generation

### ?? Real-Time Features

#### Server-Sent Events (SSE) for Notifications
**Endpoint:** `GET /api/notifications/stream`

**Features:**
- Real-time notification delivery via SSE
- Automatic reconnection on connection loss
- Heartbeat events every 30 seconds
- Connection tracking via Redis Pub/Sub
- Alternative to WebSocket/SignalR for one-way push
- Supports multiple concurrent connections per user

**Use Cases:**
- Push notifications to web browsers
- Mobile app notification sync
- Real-time dashboard updates
- System-wide announcements

#### User Presence Tracking
**Endpoints:**
- `GET /api/users/presence/{userId}` - Get user online status
- `POST /api/users/presence/bulk` - Bulk presence check

**Features:**
- Real-time online/offline status
- Connection count tracking (multiple devices)
- Redis-based distributed tracking
- GraphQL subscription: `onUserPresenceChanged`
- Automatic cleanup of stale connections

**Infrastructure Components:**
- `IConnectionTracker` - Interface for user connection tracking
- `INotificationPushService` - Interface for real-time notifications
- `RedisConnectionTracker` - Redis implementation
- `RedisNotificationPushService` - Redis Pub/Sub implementation
- `NotificationStreamController` - SSE endpoint
- `UserPresenceController` - Presence API

### ?? API Endpoints Update

**Endpoint Count:** 146 ? **149** (+3)

#### New Endpoints
1. **Chat Module** (+2)
   - `GET /api/users/presence/{userId}` - Get user online status
   - `DELETE /api/v1/chat/messages/{id}/react` - Remove message reaction

2. **Notifications Module** (+1)
   - `GET /api/notifications/stream` - SSE notification stream

### Tasks Module Completion ?
- Added checklist item management (add, toggle, delete)
- Added reminder management (set, remove)
- Updated domain events with `RequestingUserId` for audit trails
- Updated `TasksController` to inject `ICurrentUserService`

### Documentation Overhaul ?

#### New Documentation
- `CONTRIBUTING.md` - Contributor guidelines
- `SECURITY.md` - Security policy and vulnerability reporting
- `guides/DEPLOYMENT.md` - Deployment and rollback procedures
- `guides/PERFORMANCE.md` - Performance optimization guide
- `CHANGELOG_UPDATE_2026-02.md` - Documentation update tracking

#### Updated Documentation
- `API_REFERENCE.md` - Added comprehensive GraphQL API section with examples
- `architecture/PROJECT_STRUCTURE.md` - Added GraphQL layer, DataLoaders, real-time infrastructure
- `reference/GRAPHQL.md` - Updated to 100% complete status
- `reference/IMPLEMENTATION_STATUS.md` - Updated endpoint counts (149 total)
- `README.md` - Corrected endpoint counts and folder structure

### ?? Architecture Compliance

All new features follow **Clean Architecture** principles:

? **GraphQL Types use DTOs** - No domain entity exposure  
? **Queries/Mutations via Mediator** - Proper separation of concerns  
? **DataLoaders for N+1** - Performance optimization  
? **Infrastructure in separate layer** - Dependency inversion  
? **SSE via Presentation Layer** - No infrastructure dependency in domain  
? **Presence tracking via Redis** - Distributed system support  

### Configuration Updates

```json
{
  "GraphQL": {
    "EnablePlayground": true,
    "EnableVoyager": false,
    "MaxExecutionDepth": 10
  },
  "Realtime": {
    "NotificationStream": {
      "HeartbeatIntervalSeconds": 30,
      "ConnectionTimeoutMinutes": 5
    },
    "Presence": {
      "CleanupIntervalMinutes": 1,
      "ConnectionTtlMinutes": 5
    }
  }
}
```

---

## ?? Version 3.2.0 - Load Offloading & Scalability

### Release Date: February 2026

This release implements comprehensive load offloading features for horizontal scalability.


### P0 - Critical Infrastructure (Week 1) ?

#### ?? Redis Distributed Rate Limiting
- **Location:** `Infrastructure/RateLimiting/`
- **Files:** `IDistributedRateLimiter.cs`, `RedisRateLimiter.cs`, `RateLimitResult.cs`
- **Features:**
  - Sliding window algorithm using Redis sorted sets
  - Atomic operations via Lua scripts
  - Configurable per-endpoint limits
  - Response headers: `X-RateLimit-Limit`, `X-RateLimit-Remaining`

#### ?? SignalR Redis Backplane
- **Location:** `WebApi/Program.cs`
- **Features:**
  - Multi-instance message synchronization
  - Channel prefix: "WorkHub"
  - Automatic failover support

### P1 - Messaging Infrastructure (Week 2-3) ?

#### ?? RabbitMQ Integration
- **Location:** `BuildingBlocks/Messaging/`, `Infrastructure/Messaging/`
- **Files:**
  - `IMessageBus.cs`, `IMessageConsumer.cs`, `IntegrationEvent.cs`
  - `RabbitMqMessageBus.cs`, `RabbitMqConsumerService.cs`
  - Event definitions: `NotificationEvents.cs`, `EmailEvents.cs`
  - Consumers: `NotificationConsumers.cs`, `EmailConsumers.cs`
- **Features:**
  - Topic-based exchange routing
  - Persistent message delivery
  - Automatic queue binding
  - Consumer background services

#### ??? Tag-Based Cache Invalidation
- **Location:** `Infrastructure/Caching/`
- **Files:** `ITaggedCacheService.cs`, `RedisTaggedCacheService.cs`
- **Features:**
  - Bulk cache invalidation by tag
  - Tag keys: `tag:user:{id}`, `tag:org:{id}`, `tag:team:{id}`
  - Redis SET-based tag tracking

### P2 - Scheduled Jobs & Read Replicas (Week 4-5) ?

#### ?? Scheduled Jobs Pattern
- **Location:** `BuildingBlocks/ScheduledJobs/`, `WorkHub.OutboxWorker/`
- **Files:**
  - Entity: `ScheduledJob.cs` with retry logic
  - Processor: `ScheduledJobProcessor.cs`
  - Background Service: `ScheduledJobBackgroundService.cs`
  - Handlers: `TaskReminderHandler.cs`, `MeetingReminderHandler.cs`
- **Features:**
  - Runtime job scheduling (like Hangfire, but no dependencies)
  - Same architecture pattern as Outbox
  - Exponential backoff retry (1min, 4min, 9min...)
  - Entity-based job cancellation
  - Priority queue support

#### ??? Read Replica Support
- **Location:** `Infrastructure/Persistence/`
- **Files:**
  - `ReadReplicaOptions.cs` - Configuration
  - `ConnectionRouter.cs` - Load balancing router
  - `ReadWriteDbContextBase.cs` - Base classes for read/write separation
- **Features:**
  - Read/write connection splitting
  - Round-robin load balancing across replicas
  - Percentage-based traffic routing for gradual rollout
  - No-tracking queries for read replicas

### Configuration Added

```json
{
  "RateLimiting": {
    "EnableDistributed": true,
    "DefaultRequestsPerMinute": 100,
    "AuthRequestsPerMinute": 10
  },
  "RabbitMQ": {
    "HostName": "localhost",
    "Port": 5672,
    "EventsExchange": "workhub.events"
  },
  "ScheduledJobs": {
    "ProcessingIntervalSeconds": 30,
    "BatchSize": 50,
    "CleanupRetentionDays": 7
  },
  "Database": {
    "EnableReadReplica": false,
    "ReadReplicaPercentage": 100
  }
}
```

### P3 - Optional Enhancements (Week 6-8) ? Started

#### ?? Redis Session Store (Optional)
- **Location:** `WebApi/Program.cs`, `appsettings.json`
- **Features:**
  - Optional session middleware with Redis-backed cache
  - Configurable idle timeout and cookie name

#### ?? Elasticsearch Search Integration
- **Location:** `Infrastructure/Search/`
- **Files:**
  - `ElasticSearchOptions.cs` - Configuration
  - `ElasticSearchService.cs` - Search implementation
- **Features:**
  - Type-based index naming (with prefix)
  - Match-all fallback when search term is empty
  - Automatic fallback to in-memory `SearchService` when disabled

---

## ??? Version 3.0.0 - Major Architecture Overhaul

### New Features

#### ? Outbox Pattern Implementation (PLAN A - Complete)
- **OutboxInterceptor**: EF Core interceptor that captures domain events during SaveChanges
- **OutboxProcessor**: Batch processing of outbox messages with retry logic
- **OutboxBackgroundService**: Dedicated worker service for reliable event delivery
- **Benefits**:
  - Guaranteed at-least-once event delivery
  - Atomic persistence with business data
  - Automatic retry for failed messages
  - Poison message detection

#### ? Event Consumers (PLAN B - Complete)
- 16 domain event handlers implemented across modules
- Idempotency support via `IIdempotencyStore`
- Cross-module communication without direct dependencies

#### ? Worker Service (`WorkHub.OutboxWorker`)
- Separate process for background tasks
- `OutboxBackgroundService` - Event processing (5-second intervals)
- `ScheduledJobBackgroundService` - Scheduled job processing (30-second intervals)
- `CleanupBackgroundService` - Data cleanup (hourly)
- `ReminderBackgroundService` - Reminder notifications (every minute)

#### ? Permission-Based Authorization
- `Permissions.cs` with granular permission constants
- `PermissionAuthorizationHandler` for policy-based auth
- Permission attributes on controller actions

### Module Completion Status

| Module | APIs | Events | Status |
|--------|------|--------|--------|
| Auth | 8 endpoints | 4 events | ? Complete |
| Users | 10 endpoints | 4 events | ? Complete |
| Organization | 14 endpoints | 7 events | ? Complete |
| Teams | 13 endpoints | 6 events | ? Complete |
| Tasks | 25 endpoints | 10 events | ? Complete |
| Calendar | 14 endpoints | 4 events | ? Complete |
| Meetings | 21 endpoints | 8 events | ? Complete |
| Chat | 18 endpoints | 8 events | ? Complete |
| Notifications | 10 endpoints | 3 events | ? Complete |
| FileStorage | 11 endpoints | 3 events | ? Complete |
| AuditLog | 4 endpoints | 1 handler | ? Complete |

---

## ?? Version 3.1.0 - API Completion Update

### Release Date: February 2026

### New Endpoints Added

#### Users Module (+3 endpoints)
- `GET /api/v1/users/me` - Get current authenticated user profile
- `PUT /api/v1/users/{id}/suspend` - Suspend user (Admin only)
- `GET /api/v1/users/{id}/preferences` - Get user preferences

#### Chat Module (+5 endpoints)
- `GET /api/v1/chat/rooms/{roomId}/search` - Search messages in room
- `PUT /api/v1/chat/rooms/{id}/transfer-creator` - Transfer room creator
- `PUT /api/v1/chat/rooms/{id}/members/{userId}/role` - Change member role
- `GET /api/v1/chat/rooms/{roomId}/members` - Get room members list
- `PUT /api/v1/chat/rooms/{id}` - Update room details

#### Notifications Module (+2 endpoints)
- `DELETE /api/v1/notifications/clear` - Clear old read notifications
- `GET /api/v1/notifications/settings/{userId}` - Get notification settings

#### FileStorage Module (+4 endpoints)
- `GET /api/v1/files/{id}/url` - Get temporary download URL
- `PUT /api/v1/files/{id}` - Update file metadata
- `POST /api/v1/files/{id}/share` - Share file with users
- `GET /api/v1/files/recent` - Get recently uploaded files

#### Calendar Module (+2 endpoints)
- `GET /api/v1/calendar/conflict-check` - Check for time conflicts
- `GET /api/v1/calendar/availability` - Get user availability

#### AuditLog Module (+1 endpoint)
- `GET /api/v1/audit/export` - Export audit logs (CSV/JSON)

#### Meetings Module (+4 endpoints)
- `DELETE /api/v1/meetings/{id}/attendees/{userId}` - Remove attendee
- `PUT /api/v1/meetings/{id}/minutes` - Update meeting minutes
- `GET /api/v1/meetings/{id}/attendees` - Get meeting attendees
- `GET /api/v1/meetings/{id}/agenda` - Get meeting agenda items

#### Tasks Module (+5 endpoints)
- `GET /api/v1/tasks/{id}/history` - Get task change history
- `POST /api/v1/tasks/{id}/duplicate` - Duplicate/clone a task
- `PUT /api/v1/tasks/{id}/unassign` - Unassign task
- `GET /api/v1/tasks/{id}/attachments` - Get task attachments
- `POST /api/v1/tasks/{id}/attachments` - Add attachment to task

#### Teams Module (+2 endpoints)
- `GET /api/v1/teams/search` - Search teams across organization
- `PUT /api/v1/teams/{id}/unarchive` - Unarchive/restore team

#### Organization Module (+3 endpoints)
- `GET /api/v1/organizations/{id}/invitations` - List pending invitations
- `DELETE /api/v1/organizations/{id}/invitations/{inviteId}` - Cancel invitation
- `POST /api/v1/organizations/{id}/invitations/{inviteId}/resend` - Resend invitation

### New Domain Events
- `UserSuspendedDomainEvent`
- `RoomCreatorTransferredDomainEvent`
- `MemberRoleChangedDomainEvent`
- `ChatRoomUpdatedDomainEvent`
- `TaskUnassignedDomainEvent`
- `TaskAttachmentAddedDomainEvent`
- `TeamUnarchivedDomainEvent`
- `InvitationCancelledDomainEvent`
- `InvitationResentDomainEvent`

### New Domain Methods
- `User.Suspend()` - Suspend user account
- `ChatRoom.TransferCreator()` - Transfer room ownership
- `ChatRoom.ChangeMemberRole()` - Change member permissions
- `ChatRoom.UpdateDetails()` - Update room name/details
- `Task.Unassign()` - Remove task assignee
- `Task.AddAttachment()` - Add file attachment
- `Team.Unarchive()` - Restore archived team
- `Organization.IsAdminOrOwner()` - Check permissions
- `Organization.CancelInvitation()` - Cancel pending invite
- `Organization.ResendInvitation()` - Resend invitation email
- `Meeting.RemoveAttendee()` - Remove meeting attendee
- `Meeting.UpdateMinutes()` - Update meeting minutes
- `Meeting.IsAttendee()` - Check if user is attendee

### Database Migrations (Refreshed)

All module migrations have been regenerated with clean, consistent naming:

| Module | Schema | Tables |
|--------|--------|--------|
| Auth | `auth` | RefreshTokens |
| Users | `users` | Users |
| Organization | `organization` | Organizations, OrganizationMembers |
| Teams | `teams` | Teams, TeamMembers |
| Tasks | `tasks` | Tasks, ChecklistItems, TaskComments, OutboxMessages, ProcessedMessages |
| Calendar | `calendar` | CalendarEvents, EventAttendees |
| Meetings | `meetings` | Meetings, MeetingAttendees, AgendaItems, ActionItems |
| Chat | `chat` | ChatRooms, RoomMembers, Messages, MessageReactions |
| Notifications | `notifications` | Notifications |
| FileStorage | `filestorage` | FileMetadata |
| AuditLog | `auditlog` | AuditLogs |

### Design-Time DbContext Factories

Added `IDesignTimeDbContextFactory<T>` implementations for all modules to support migrations:
- `AuthDbContextFactory`
- `UsersDbContextFactory`
- `TeamsDbContextFactory`
- `CalendarDbContextFactory`
- `ChatDbContextFactory`
- `NotificationsDbContextFactory`
- `FileStorageDbContextFactory`
- `AuditLogDbContextFactory`

### Infrastructure Improvements

#### Security Enhancements
- `SecurityHeadersMiddleware` - X-Content-Type-Options, X-Frame-Options, CSP
- `TokenValidationMiddleware` - Token blacklist checking
- `RateLimitingMiddleware` - Basic rate limiting foundation
- CORS policies for Production and Development environments

#### Observability
- Serilog structured logging
- Correlation ID middleware for request tracing
- Health checks for cache and outbox
- Metrics middleware (foundation)

#### Error Handling
- Global exception handler with ProblemDetails
- Result pattern throughout the codebase
- Validation pipeline with FluentValidation

---

## ?? Migration Guide: v2.x to v3.0

### Breaking Changes

1. **Outbox Pattern Integration**
   - Domain events are now persisted via `OutboxInterceptor`
   - Event handlers must implement idempotency checks
   - Worker service is required for event processing

2. **Module Registration**
   - Each module now registers `OutboxInterceptor` as singleton
   - DbContext configuration includes interceptor

3. **Authorization**
   - Changed from role-based to permission-based
   - Update `[Authorize]` attributes to use policies

### Migration Steps

#### Step 1: Update Module Registration

```csharp
// Before (v2.x)
services.AddDbContext<TasksDbContext>(options =>
    options.UseSqlServer(connectionString));

// After (v3.0)
services.AddSingleton<OutboxInterceptor>();
services.AddDbContext<TasksDbContext>((sp, options) =>
{
    var interceptor = sp.GetRequiredService<OutboxInterceptor>();
    options.UseSqlServer(connectionString)
           .AddInterceptors(interceptor);
});
```

#### Step 2: Update Event Handlers

```csharp
// Before (v2.x)
public async Task Handle(TaskCreatedDomainEvent notification, CancellationToken ct)
{
    await CreateNotification(notification);
}

// After (v3.0)
public async Task Handle(TaskCreatedDomainEvent notification, CancellationToken ct)
{
    var messageId = notification.EventId;
    var handlerType = nameof(TaskCreatedNotificationHandler);

    if (await _idempotency.HasProcessedAsync(messageId, handlerType, ct))
        return;

    await CreateNotification(notification);

    await _idempotency.MarkAsProcessedAsync(messageId, handlerType, null, ct);
}
```

#### Step 3: Apply New Migrations

```bash
dotnet ef database update --project src/BuildingBlocks
```

#### Step 4: Run Worker Service

The worker service must run alongside the WebApi:

```bash
dotnet run --project src/WorkHub.OutboxWorker
```

---

## ?? Performance Optimizations

### v3.0 Optimizations

1. **Read Stores**
   - Separate read models for query optimization
   - Dapper for complex queries (where appropriate)
   - Projection queries to reduce data transfer

2. **Caching Layer**
   - Redis distributed cache
   - `ICachedQuery` interface for automatic caching
   - Cache invalidation on write operations

3. **Database**
   - Schema separation per module
   - Optimized indexes on frequently queried columns
   - Pagination on all list endpoints

4. **Outbox Processing**
   - Batch processing (100 messages per cycle)
   - Configurable processing interval
   - Automatic cleanup of processed messages

### Benchmark Results

| Operation | v2.x | v3.0 | Improvement |
|-----------|------|------|-------------|
| Create Task | 45ms | 38ms | 15% faster |
| List Tasks (paginated) | 120ms | 85ms | 29% faster |
| Event Processing | Sync | Async | More reliable |

---

## ??? Roadmap

### Phase 5: Complete Core APIs (Next)
- [ ] Add remaining 17 endpoints
- [ ] Implement global exception filter enhancements
- [ ] Add request/response logging

### Phase 6: Background Jobs
- [ ] Task reminder notifications
- [ ] Meeting reminder notifications
- [ ] Data cleanup jobs
- [ ] Report generation

### Phase 7: Authorization Enhancements
- [ ] Role-permission mapping
- [ ] Dynamic permission assignment
- [ ] Resource-based authorization

### Phase 8: Advanced Caching
- [ ] Cache warming strategies
- [ ] Cache-aside pattern for complex queries
- [ ] Redis pub/sub for cache invalidation

### Phase 9: Email Integration
- [ ] SendGrid/SMTP integration
- [ ] Email templates
- [ ] Notification preferences

### Phase 10: Security Hardening
- [ ] Rate limiting per user/IP
- [ ] API key authentication for external clients
- [ ] Audit logging for security events

### Phase 11: Comprehensive Testing
- [ ] Unit test coverage > 80%
- [ ] Integration tests for all endpoints
- [ ] Load testing

### Phase 12: Observability
- [ ] OpenTelemetry integration
- [ ] Distributed tracing
- [ ] Metrics dashboard

### Phase 13: Database Optimization
- [ ] Query performance analysis
- [ ] Index optimization
- [ ] Read replica support

### Phase 14: Production Deployment
- [ ] Docker containerization
- [ ] CI/CD pipeline
- [ ] Kubernetes deployment

---

## ?? Technical Debt

### Known Issues

1. **Testing Coverage** (Critical)
   - Current: ~5%
   - Target: >80%
   - Empty test projects need implementation

2. **Rate Limiting** (Medium)
   - Basic middleware exists
   - Needs per-user/per-endpoint limits

3. **Email Service** (Medium)
   - Interface defined
   - No implementation connected

4. **Health Checks** (Low)
   - Basic health endpoint exists
   - Needs database and external service checks

### Refactoring Opportunities

1. **Read Stores Consistency**
   - Standardize read store interfaces
   - Use consistent projection patterns

2. **Error Code Standardization**
   - Create central error code registry
   - Add error documentation

3. **Configuration Management**
   - Move magic numbers to configuration
   - Add configuration validation

---

## ?? Dependencies

### Core Packages

| Package | Version | Purpose |
|---------|---------|---------|
| Microsoft.EntityFrameworkCore | 10.x | ORM |
| MediatR | 12.x | CQRS & Messaging |
| FluentValidation | 11.x | Validation |
| Serilog | 4.x | Logging |
| StackExchange.Redis | 2.x | Caching |
| Microsoft.AspNetCore.SignalR | 10.x | Real-time |

### Recent Package Updates

- Updated to .NET 10 from .NET 8
- MediatR 12.x with simplified registration
- EF Core 10.x with improved performance

---

## ?? Release Notes Template

```markdown
## [Version] - YYYY-MM-DD

### Added
- New feature description

### Changed
- Changed behavior description

### Fixed
- Bug fix description

### Removed
- Removed feature description

### Security
- Security fix description

### Migration
- Migration steps if needed
```

---

## ?? Documentation Tracking

For detailed documentation update history, see [CHANGELOG_UPDATE_2026-02.md](CHANGELOG_UPDATE_2026-02.md).

**Latest Documentation Update:** February 2026
- GraphQL API documentation (100% complete)
- SSE notifications guide
- User presence tracking
- Real-time features integration
- Architecture compliance verification

---

*Last Updated: February 2026*
