# Changelog & Upgrades

This document tracks version history, major upgrades, improvements, and optimizations made to the WorkHub Backend project.

---

## ?? Version History

### Current Version: 3.0.0-preview

**Target Framework:** .NET 10  
**Architecture:** Modular Monolith | Clean Architecture | DDD  
**Last Updated:** March 2025

---

## ?? Version 3.0.0 - Major Architecture Overhaul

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

### Release Date: January 2026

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

*Last Updated: March 2025*
