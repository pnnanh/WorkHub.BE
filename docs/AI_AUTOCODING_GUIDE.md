# AI Backend Autocoding Guide

> **Purpose**  
> This document is a **STRICT contract** for AI agents (GitHub Copilot, ChatGPT, Cursor, etc.) to automatically generate backend code for **WorkHub**.  
> The AI **MUST follow all rules below**. Any deviation is considered a violation.

**Version:** 3.2.0  
**Target Framework:** .NET 10  
**Last Updated:** February 2026

---

## 0. Project Context

| Attribute | Value |
|-----------|-------|
| **Project Name** | **WorkHub** |
| **Backend Platform** | **ASP.NET Core (.NET 10)** |
| **Architecture Style** | Modular Monolith + Clean Architecture + DDD |
| **API Style** | REST + GraphQL (HotChocolate) |
| **Goal** | AI generates boilerplate; human debugs & extends |

---

## 1. High-Level Architecture

```
Clients (Web / Mobile / Desktop)
        ?
WebApi (Host) + GraphQL
        ?
11 Business Modules (Bounded Contexts)
        ?
SharedKernel + BuildingBlocks + Infrastructure
        ?
WorkHub.OutboxWorker (Background Services)
```

### Core Principles

- Each module is **logically independent**
- No direct module-to-module calls
- Communication via **Domain Events** (Outbox Pattern)
- Business logic lives in **Domain**, not Controllers
- GraphQL uses **DTOs only** (never domain entities)

---

## 2. Mandatory Solution Structure

AI **MUST** respect this folder structure:

```
src/
??? BuildingBlocks/              # Technical Abstractions (No Domain Logic)
?   ??? Application/Events/      # IRealtimeEventPublisher
?   ??? Cqrs/                    # ICommand, IQuery, ICommandHandler
?   ??? Domain/                  # Entity, AggregateRoot, ValueObject, DomainEvent
?   ??? Idempotency/             # IIdempotencyStore, ProcessedMessage
?   ??? Messaging/               # IMessageBus, IntegrationEvent
?   ??? Outbox/                  # OutboxMessage, OutboxProcessor
?   ??? Pagination/              # PagedList, PaginationRequest
?   ??? Result/                  # Result<T>, Error, ErrorType
?   ??? ScheduledJobs/           # ScheduledJob, IScheduledJobHandler
?   ??? Validation/              # ValidationBehavior
?
??? SharedKernel/                # Cross-cutting Domain Concepts
?   ??? Application/             # IDateTimeProvider
?   ??? Authorization/           # Permissions, Roles
?   ??? Caching/                 # ICachedQuery, CacheKeys
?   ??? Domain/
?   ?   ??? Constants/           # SystemRoles
?   ?   ??? Enums/               # TaskStatus, MeetingStatus, etc.
?   ?   ??? ValueObjects/        # Email, Address, PhoneNumber
?   ??? Interfaces/              # ICurrentUserService, IUnitOfWork
?
??? Infrastructure/              # Global Infrastructure
?   ??? Caching/                 # RedisCacheService, TaggedCacheService
?   ??? Email/                   # SmtpEmailService, EmailTemplateService
?   ??? Messaging/               # RabbitMqMessageBus
?   ??? Persistence/             # ConnectionRouter, IdempotencyStore
?   ??? RateLimiting/            # RedisRateLimiter
?   ??? Realtime/                # RedisNotificationPushService
?   ??? Search/                  # ElasticSearchService
?   ??? Security/                # TokenBlacklistService
?   ??? Services/                # CurrentUserService
?
??? WebApi/                      # Entry Point
?   ??? Authorization/           # PermissionAuthorizationHandler
?   ??? Controllers/             # MetricsController, V1/
?   ??? Filters/                 # GlobalExceptionFilter, ValidationFilter
?   ??? GraphQL/                 # GraphQL API
?   ?   ??? DataLoaders/         # UsersDataLoader, TeamsDataLoader
?   ?   ??? Mutations/           # Mutation.cs
?   ?   ??? Queries/             # Query.cs
?   ?   ??? Subscriptions/       # Subscription.cs, GraphQLEventPublisher
?   ?   ??? Types/               # TaskType, UserType, TeamType, MeetingType
?   ??? HealthChecks/            # CacheHealthCheck, OutboxHealthCheck
?   ??? Middlewares/             # GlobalExceptionHandler, RateLimitingMiddleware
?   ??? Program.cs               # Application entry point
?
??? WorkHub.OutboxWorker/        # Background Worker Service
?   ??? BackgroundServices/      # OutboxBackgroundService, CleanupBackgroundService
?   ??? Handlers/                # TaskReminderHandler, MeetingReminderHandler
?   ??? Services/                # CleanupService, ReminderService
?
??? Modules/                     # Business Modules (11 modules)
    ??? <ModuleName>/
        ??? <Module>.Domain/
        ?   ??? Aggregates/      # Aggregate roots
        ?   ??? Entities/        # Child entities
        ?   ??? ValueObjects/    # Module-specific value objects
        ?   ??? Events/          # Domain events
        ?   ??? Repositories/    # Repository interfaces
        ??? <Module>.Application/
        ?   ??? Commands/<UseCase>/   # Command, Handler, Validator
        ?   ??? Queries/<UseCase>/    # Query, Handler, DTO
        ?   ??? Events/               # Domain event handlers
        ?   ??? ReadStores/           # Read model interfaces
        ??? <Module>.Infrastructure/
        ?   ??? EF/                   # DbContext, DbContextFactory
        ?   ??? Configurations/       # EF entity configurations
        ?   ??? Migrations/           # Database migrations
        ?   ??? Repositories/         # Repository implementations
        ?   ??? ReadStores/           # Read store implementations
        ??? <Module>.API/
            ??? Controllers/          # API controllers
            ??? Requests/             # API request DTOs
            ??? Hubs/                 # SignalR hubs (optional)
            ??? <Module>Module.cs     # DI registration
```

AI **MUST NOT** create folders outside this structure.

---

## 3. BuildingBlocks vs SharedKernel

### BuildingBlocks (Technical)

- Pure technical abstractions
- No business meaning
- Reusable across projects

AI MUST use existing abstractions from `src/BuildingBlocks`:

| Type | Location | Purpose |
|------|----------|---------|
| `Entity` | `Domain/` | Base class for entities |
| `AggregateRoot` | `Domain/` | Base class for aggregate roots |
| `ValueObject` | `Domain/` | Base class for value objects |
| `DomainEvent` | `Domain/` | Base class for domain events |
| `Result<T>` | `Result/` | Result pattern for error handling |
| `ICommand<T>` | `Cqrs/` | Command marker interface |
| `IQuery<T>` | `Cqrs/` | Query marker interface |

**DO NOT** create alternative base classes.

### SharedKernel (Business)

- Shared **business** concepts across modules
- Minimal and stable
- Changes impact multiple modules

Examples: `Email`, `Address`, `TaskStatus`, `MeetingStatus`, `SystemRoles`

---

## 4. Layer Responsibilities (STRICT)

### 4.1 Domain Layer

**CAN contain:**
- Entities, Aggregates, Value Objects
- Domain Events
- Business rules and invariants
- Repository interfaces

**MUST NOT:**
- Reference EF Core
- Reference ASP.NET Core
- Perform I/O operations

**CAN reference:** BuildingBlocks, SharedKernel

---

### 4.2 Application Layer

**CAN contain:**
- Commands / Queries
- Command/Query Handlers
- FluentValidation Validators
- Domain Event Handlers
- DTOs (Data Transfer Objects)

**MUST NOT:**
- Access DbContext directly
- Contain core business rules (those belong in Domain)
- Reference Infrastructure layer

**CAN reference:** Domain, SharedKernel, BuildingBlocks

---

### 4.3 Infrastructure Layer

**CAN contain:**
- DbContext (EF Core)
- Repository implementations
- Read store implementations
- External service integrations

**MUST NOT:**
- Be referenced by Domain or Application

**CAN reference:** Domain, BuildingBlocks

---

### 4.4 API Layer

**CAN contain:**
- Controllers only
- Request DTOs
- SignalR Hubs
- Module registration

**MUST:**
- Delegate all logic via MediatR
- Be thin (no business logic)

**MUST NOT:**
- Contain business logic
- Access repositories or DbContext directly

---

## 5. Namespace Rules (MANDATORY)

**Pattern:**
```
<Module>.<Layer>.<Feature>
```

**Examples:**
- `Tasks.Application.Commands.CreateTask`
- `Tasks.Domain.Aggregates`
- `Teams.API.Controllers`
- `Notifications.Application.Events`

AI **MUST NOT** invent custom namespace patterns.

---

## 6. Reference Rules (CRITICAL)

| Project | Can Reference |
|---------|---------------|
| Domain | BuildingBlocks, SharedKernel |
| Application | Domain, SharedKernel, BuildingBlocks |
| Infrastructure | Domain, BuildingBlocks |
| API | Application, Domain |
| WebApi | All API projects |

**Forbidden References:**
- ? Domain ? Infrastructure
- ? Application ? Infrastructure
- ? Module ? Module (use domain events)
- ? SharedKernel ? Modules
- ? BuildingBlocks ? Any module

---

## 7. Vertical Slice Architecture (Default)

Each use case MUST be grouped in its own folder:

```
Commands/<UseCase>/
??? <UseCase>Command.cs
??? <UseCase>CommandHandler.cs
??? <UseCase>CommandValidator.cs
??? <UseCase>ResponseDto.cs (optional)

Queries/<UseCase>/
??? <UseCase>Query.cs
??? <UseCase>QueryHandler.cs
??? <UseCase>Dto.cs
```

**Example - CreateTask:**
```
Tasks.Application/
??? Commands/
    ??? CreateTask/
        ??? CreateTaskCommand.cs
        ??? CreateTaskCommandHandler.cs
        ??? CreateTaskCommandValidator.cs
        ??? CreateTaskResponse.cs
```

---

## 8. Module Classification

| Module | Architecture | Reason |
|--------|-------------|--------|
| **Tasks** | Vertical Slice | Complex lifecycle, 17+ commands |
| **Teams** | Vertical Slice | Membership, roles, hierarchy |
| **Organizations** | Vertical Slice | Multi-tenant, 10+ commands |
| **Meetings** | Vertical Slice | Complex scheduling, 12+ commands |
| **Calendar** | Vertical Slice | Event management, recurrence |
| **Users** | Vertical Slice | User lifecycle, preferences |
| **Chat** | Vertical Slice | Real-time, SignalR integration |
| **Notifications** | Vertical Slice | 15 event handlers, SignalR |
| **Auth** | Vertical Slice | 8 distinct auth flows |
| **FileStorage** | Layered | Simple CRUD, utility |
| **AuditLog** | Layered | Simple logging, shared DTO |

---

## 9. GraphQL Rules (NEW)

### 9.1 GraphQL Types MUST Use DTOs

```csharp
// ? CORRECT: Use DTO
public class TaskType : ObjectType<TaskListItemDto>
{
    protected override void Configure(IObjectTypeDescriptor<TaskListItemDto> descriptor)
    {
        descriptor.Field(t => t.Id).Type<NonNullType<IdType>>();
    }
}

// ? WRONG: Never expose domain entities
public class TaskType : ObjectType<TaskEntity> // VIOLATION!
```

### 9.2 Queries/Mutations via MediatR

```csharp
// ? CORRECT: Use MediatR
public async Task<TaskListItemDto> GetTask([Service] IMediator mediator, Guid id)
{
    var result = await mediator.Send(new GetTaskDetailsQuery(id));
    return result.Value;
}

// ? WRONG: Direct repository access
public async Task<Task> GetTask([Service] ITaskRepository repo, Guid id) // VIOLATION!
```

### 9.3 DataLoaders for N+1 Prevention

```csharp
// ? CORRECT: Use DataLoader for batch loading
public async Task<User> GetAssignee(
    [Parent] TaskListItemDto task,
    [Service] UsersDataLoader loader)
{
    return await loader.LoadAsync(task.AssigneeId);
}
```

---

## 10. Domain Event Rules

### 10.1 Raising Events

```csharp
// In Aggregate Root
public void Complete()
{
    if (Status == TaskStatus.Cancelled)
        throw new InvalidOperationException("Cannot complete cancelled task");
    
    Status = TaskStatus.Done;
    CompletedAt = DateTime.UtcNow;
    
    RaiseDomainEvent(new TaskCompletedDomainEvent(Id, AssigneeId));
}
```

### 10.2 Handling Events (Cross-Module)

```csharp
// In Notifications.Application/Events/
public class TaskCompletedNotificationHandler : INotificationHandler<TaskCompletedDomainEvent>
{
    public async Task Handle(TaskCompletedDomainEvent notification, CancellationToken ct)
    {
        // Check idempotency
        if (await _idempotency.HasProcessedAsync(notification.EventId, nameof(TaskCompletedNotificationHandler), ct))
            return;

        // Create notification
        var notif = Notification.Create(notification.AssigneeId, "Task Completed", ...);
        await _repository.AddAsync(notif, ct);
        
        // Mark processed
        await _idempotency.MarkAsProcessedAsync(notification.EventId, nameof(TaskCompletedNotificationHandler), ct);
    }
}
```

---

## 11. Common Mistakes to Avoid

| Mistake | Correct Approach |
|---------|-----------------|
| Business logic in Controller | Put in Domain or Application layer |
| DbContext in Application | Use Repository interface |
| Direct module-to-module call | Use Domain Events |
| Throwing exceptions for expected errors | Use `Result<T>` pattern |
| Domain entity as API response | Use DTOs |
| Hardcoded strings | Use constants or enums |
| Missing validation | Add FluentValidation validator |
| Sync methods for I/O | Use async/await |

---

## 12. Code Generation Checklist

Before generating code, AI MUST verify:

- [ ] Correct namespace pattern
- [ ] Correct layer placement
- [ ] No forbidden references
- [ ] Uses existing BuildingBlocks abstractions
- [ ] Follows vertical slice structure
- [ ] Includes FluentValidation validator
- [ ] Uses Result<T> for error handling
- [ ] Domain events raised in aggregate
- [ ] DTOs for query responses
- [ ] Repository interface in Domain, implementation in Infrastructure

---

## 13. Usage Instructions for AI Agents

1. **Read this document first** before generating any code
2. **Verify module exists** - check if the module folder exists
3. **Follow naming conventions** strictly
4. **Generate complete files** - no TODO comments, no placeholders
5. **Code must compile** - include all using statements
6. **One feature at a time** - don't generate unrelated code

---

*Last Updated: February 2026 | Version 3.2.0*
