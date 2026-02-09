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


---

# Part 2: Prompt Templates

# AI Backend Prompt Templates

> **Purpose**  
> This document provides **ready-to-use AI prompt templates** for common backend use cases.  
> All prompts **MUST be used together with** `AI_AUTOCODING_GUIDE.md`.

**Version:** 3.2.0  
**Last Updated:** February 2026

---

## 0. How to Use (MANDATORY)

Before using any template below, **ALWAYS prepend this line:**

```
Use AI_AUTOCODING_GUIDE.md as the single source of truth for WorkHub backend code generation.
```

If the AI violates architecture, **STOP and regenerate**.

---

## 1. Authentication Prompts

### 1.1 Register User

```
Use AI_AUTOCODING_GUIDE.md as the single source of truth.

Generate backend code for **Register User**.

Scope:
- Auth module (Application layer)
- User module (Domain + Infrastructure)

Requirements:
- Create RegisterCommand, RegisterCommandHandler, RegisterCommandValidator
- Use MediatR
- Password hashing in Domain layer
- Persist user via repository interface
- Raise UserRegisteredDomainEvent
- Return Result<Guid> with new user ID

Output:
- Only generate files related to Register User
- Code must compile
- No TODO comments
```

### 1.2 Login User (JWT)

```
Use AI_AUTOCODING_GUIDE.md as the single source of truth.

Generate backend code for **Login User**.

Scope:
- Auth module only

Requirements:
- Create LoginCommand, LoginCommandHandler, LoginCommandValidator
- Validate credentials via UserRepository
- Generate JWT access token and refresh token
- Raise UserLoggedInDomainEvent
- Return Result<LoginResponse> with tokens

Output:
- Application + API layer only
- Code must compile
```

### 1.3 Refresh Token

```
Use AI_AUTOCODING_GUIDE.md as the single source of truth.

Generate backend code for **Refresh Token**.

Scope:
- Auth module

Requirements:
- Create RefreshTokenCommand and handler
- Validate refresh token
- Rotate refresh token (invalidate old, create new)
- Re-issue access token
- Raise TokenRefreshedDomainEvent

Output:
- Application + Infrastructure only
```

---

## 2. CRUD Prompts

### 2.1 Create Entity (Aggregate Root)

```
Use AI_AUTOCODING_GUIDE.md as the single source of truth.

Generate backend code for **Create <EntityName>**.

Module: <ModuleName>

Requirements:
- Create AggregateRoot in Domain layer if not exists
- Create Create<Entity>Command, Handler, Validator
- Enforce business rules in Domain (not Handler)
- Raise <Entity>CreatedDomainEvent
- Persist using repository pattern
- Return Result<Guid> with created ID

Output:
- Only files related to Create use case
- Vertical slice structure
- Code must compile
```

### 2.2 Update Entity

```
Use AI_AUTOCODING_GUIDE.md as the single source of truth.

Generate backend code for **Update <EntityName>**.

Module: <ModuleName>

Requirements:
- Use existing AggregateRoot
- Create Update<Entity>Command, Handler, Validator
- Validate ownership and state in Handler
- Apply changes via aggregate method
- Raise <Entity>UpdatedDomainEvent
- No direct DbContext usage

Output:
- Command + Handler + Validator only
```

### 2.3 Delete Entity (Soft Delete)

```
Use AI_AUTOCODING_GUIDE.md as the single source of truth.

Generate backend code for **Delete <EntityName> (Soft Delete)**.

Module: <ModuleName>

Requirements:
- Implement IsDeleted flag in aggregate
- Create Delete<Entity>Command, Handler, Validator
- Validate authorization
- Call aggregate.MarkAsDeleted() method
- Raise <Entity>DeletedDomainEvent
- Prevent hard delete

Output:
- Domain (aggregate update) + Application changes only
```

### 2.4 Get Entity Details (Query)

```
Use AI_AUTOCODING_GUIDE.md as the single source of truth.

Generate backend code for **Get <EntityName> Details**.

Module: <ModuleName>

Requirements:
- Create Get<Entity>DetailsQuery
- Create Get<Entity>DetailsQueryHandler
- Create <Entity>DetailsDto (response DTO)
- Use IReadStore or Repository for data access
- Return Result<DTO>, not domain entity
- No business logic in handler

Output:
- Query + Handler + DTO in vertical slice folder
```

### 2.5 List Entities (Paginated Query)

```
Use AI_AUTOCODING_GUIDE.md as the single source of truth.

Generate backend code for **List <EntityName>s** with pagination.

Module: <ModuleName>

Requirements:
- Create List<Entity>sQuery with PageNumber, PageSize, optional filters
- Create List<Entity>sQueryHandler
- Create <Entity>ListItemDto
- Return PagedList<<Entity>ListItemDto>
- Support filtering by common fields
- Optimize query for performance

Output:
- Query + Handler + DTO
```

---

## 3. Domain Event Prompts

### 3.1 Create Domain Event

```
Use AI_AUTOCODING_GUIDE.md as the single source of truth.

Generate a Domain Event for **<EventName>**.

Module: <ModuleName>

Requirements:
- Event must be immutable (record type)
- Located in Domain/Events/ folder
- Inherit from DomainEvent base class
- Include EventId, OccurredAt from base
- Include relevant entity IDs

Output:
- Domain Event record only
```

### 3.2 Domain Event Handler (Cross-Module)

```
Use AI_AUTOCODING_GUIDE.md as the single source of truth.

Generate Domain Event Handler for **<EventName>**.

Target Module: <TargetModuleName> (handles event from <SourceModuleName>)

Requirements:
- Handler in Application/Events/ folder
- Implement INotificationHandler<<EventName>>
- Check idempotency before processing
- Must not call other modules directly
- Can create local entities or publish notifications
- Mark as processed after completion

Output:
- EventHandler class only
```

---

## 4. Infrastructure Prompts

### 4.1 Repository Implementation

```
Use AI_AUTOCODING_GUIDE.md as the single source of truth.

Generate EF Core repository implementation for **<AggregateName>**.

Module: <ModuleName>

Requirements:
- Implement I<Aggregate>Repository interface from Domain
- Use <Module>DbContext
- Include async CRUD methods
- No business logic in repository
- Include proper Include() for navigation properties

Output:
- Repository implementation only
```

### 4.2 EF Core Configuration

```
Use AI_AUTOCODING_GUIDE.md as the single source of truth.

Generate EF Core configuration for **<EntityName>**.

Module: <ModuleName>

Requirements:
- Create IEntityTypeConfiguration<<Entity>>
- Use Fluent API only (no annotations in Domain)
- Configure table name with schema
- Configure all properties (max length, required, etc.)
- Configure relationships
- Configure indexes for common queries

Output:
- EntityTypeConfiguration class only
```

### 4.3 Database Migration

```
Use AI_AUTOCODING_GUIDE.md as the single source of truth.

Generate EF Core migration commands for **<ModuleName>** module.

Requirements:
- Show dotnet ef migrations add command
- Show dotnet ef database update command
- Include correct project paths
- Include migration name convention: <Timestamp>_<Description>

Output:
- CLI commands only
```

---

## 5. API Layer Prompts

### 5.1 Controller Generation

```
Use AI_AUTOCODING_GUIDE.md as the single source of truth.

Generate API Controller for **<ModuleName>** module.

Requirements:
- Thin controller (no business logic)
- Use MediatR ISender for all operations
- Map Request DTOs to Commands/Queries
- Return appropriate HTTP status codes
- Include [Authorize] attributes
- Include Swagger documentation attributes

Output:
- Controller class only
```

### 5.2 Request DTO

```
Use AI_AUTOCODING_GUIDE.md as the single source of truth.

Generate Request DTO for **<ActionName>** endpoint.

Module: <ModuleName>

Requirements:
- Create <Action>Request record
- Include data annotations for basic validation
- Located in API/Requests/ folder
- Matches Command properties

Output:
- Request DTO only
```

---

## 6. GraphQL Prompts (NEW)

### 6.1 GraphQL Type

```
Use AI_AUTOCODING_GUIDE.md as the single source of truth.

Generate GraphQL Type for **<EntityName>**.

Requirements:
- Create <Entity>Type extending ObjectType<<Entity>Dto>
- Use DTO from Application layer (not domain entity)
- Configure field types explicitly
- Add DataLoader for related entities
- Located in WebApi/GraphQL/Types/

Output:
- GraphQL Type class only
```

### 6.2 GraphQL Query

```
Use AI_AUTOCODING_GUIDE.md as the single source of truth.

Add GraphQL Query for **<QueryName>**.

Requirements:
- Add method to Query.cs
- Use MediatR to execute query
- Return DTO (not domain entity)
- Include parameters for filtering
- Add authorization if needed

Output:
- Query method only
```

### 6.3 GraphQL Mutation

```
Use AI_AUTOCODING_GUIDE.md as the single source of truth.

Add GraphQL Mutation for **<MutationName>**.

Requirements:
- Add method to Mutation.cs
- Create input type if needed
- Use MediatR to execute command
- Return mutation result type
- Handle Result<T> pattern

Output:
- Mutation method only
```

### 6.4 GraphQL Subscription

```
Use AI_AUTOCODING_GUIDE.md as the single source of truth.

Add GraphQL Subscription for **<SubscriptionName>**.

Requirements:
- Add method to Subscription.cs
- Use ITopicEventReceiver
- Define topic naming convention
- Include authorization

Output:
- Subscription method only
```

### 6.5 DataLoader

```
Use AI_AUTOCODING_GUIDE.md as the single source of truth.

Generate DataLoader for **<EntityName>**.

Requirements:
- Create <Entity>sDataLoader in WebApi/GraphQL/DataLoaders/
- Inherit from BatchDataLoader<Guid, <Entity>Dto>
- Use MediatR or ReadStore for batch loading
- Prevent N+1 queries

Output:
- DataLoader class only
```

---

## 7. Background Service Prompts

### 7.1 Scheduled Job Handler

```
Use AI_AUTOCODING_GUIDE.md as the single source of truth.

Generate Scheduled Job Handler for **<JobName>**.

Requirements:
- Implement IScheduledJobHandler
- Define JobType constant
- Process job payload
- Handle errors gracefully
- Located in WorkHub.OutboxWorker/Handlers/

Output:
- Job handler class only
```

### 7.2 Background Service

```
Use AI_AUTOCODING_GUIDE.md as the single source of truth.

Generate Background Service for **<ServiceName>**.

Requirements:
- Inherit from BackgroundService
- Implement ExecuteAsync with cancellation support
- Include configurable interval
- Add proper logging
- Handle exceptions without crashing

Output:
- BackgroundService class only
```

---

## 8. Testing Prompts

### 8.1 Unit Test for Command Handler

```
Use AI_AUTOCODING_GUIDE.md as the single source of truth.

Generate unit tests for **<CommandName>CommandHandler**.

Requirements:
- Use xUnit framework
- Use NSubstitute for mocking
- Use FluentAssertions
- Test success scenario
- Test validation failures
- Test domain rule violations
- Mock repository and UnitOfWork

Output:
- Test class with all test methods
```

### 8.2 Integration Test for API Endpoint

```
Use AI_AUTOCODING_GUIDE.md as the single source of truth.

Generate integration test for **<EndpointName>** endpoint.

Requirements:
- Use WebApplicationFactory
- Test happy path
- Test authentication required
- Test validation errors
- Use Testcontainers for database

Output:
- Integration test class
```

---

## 9. Validation Prompts

### 9.1 FluentValidation Validator

```
Use AI_AUTOCODING_GUIDE.md as the single source of truth.

Generate FluentValidation validator for **<CommandName>Command**.

Requirements:
- Create <Command>Validator class
- Inherit from AbstractValidator<<Command>>
- Include all property validations
- Add custom error messages
- Located with Command in same folder

Output:
- Validator class only
```

---

## 10. Module Registration

### 10.1 Module DI Registration

```
Use AI_AUTOCODING_GUIDE.md as the single source of truth.

Generate or update Module Registration for **<ModuleName>**.

Requirements:
- Create or update <ModuleName>Module.cs
- Register DbContext
- Register repositories
- Register application services
- Register MediatR handlers from assembly
- Register FluentValidation validators

Output:
- Module registration class
```

---

## 11. Safety Check Prompt

Use this prompt **after** any code generation:

```
Review the generated code against AI_AUTOCODING_GUIDE.md.

Check for:
1. Correct namespace pattern
2. Correct layer placement
3. No forbidden references
4. Uses Result<T> for errors
5. DTOs for responses (not entities)
6. Validation included
7. Domain events raised where appropriate

List any violations found.
Do not rewrite code - only identify issues.
```

---

## 12. Quick Reference

### Command Template

```csharp
public sealed record Create<Entity>Command(
    Guid OrganizationId,
    string Name,
    string? Description
) : ICommand<Result<Guid>>;
```

### Query Template

```csharp
public sealed record Get<Entity>DetailsQuery(
    Guid Id
) : IQuery<Result<<Entity>DetailsDto>>;
```

### Handler Template

```csharp
public sealed class Create<Entity>CommandHandler : ICommandHandler<Create<Entity>Command, Result<Guid>>
{
    private readonly I<Entity>Repository _repository;
    private readonly IUnitOfWork _unitOfWork;

    public async Task<Result<Guid>> Handle(Create<Entity>Command request, CancellationToken ct)
    {
        var entity = <Entity>.Create(request.Name, request.Description);
        if (entity.IsFailure)
            return Result.Failure<Guid>(entity.Error);

        await _repository.AddAsync(entity.Value, ct);
        await _unitOfWork.SaveChangesAsync(ct);

        return Result.Success(entity.Value.Id);
    }
}
```

### Validator Template

```csharp
public sealed class Create<Entity>CommandValidator : AbstractValidator<Create<Entity>Command>
{
    public Create<Entity>CommandValidator()
    {
        RuleFor(x => x.OrganizationId)
            .NotEmpty()
            .WithMessage("Organization is required");

        RuleFor(x => x.Name)
            .NotEmpty()
            .MaximumLength(200)
            .WithMessage("Name is required and cannot exceed 200 characters");
    }
}
```

---

## Golden Rule

> If the AI generates code faster than you can review,  
> you are using it correctly.

---

*Last Updated: February 2026 | Version 3.2.0*

