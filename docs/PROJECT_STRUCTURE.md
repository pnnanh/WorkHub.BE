# Project Structure

This document provides a detailed explanation of the WorkHub Backend source code organization, naming conventions, and file placement rules.

---

## ?? Root Directory Structure

```
WorkHub.BE/
??? src/                           # Source code
?   ??? WebApi/                    # Main API host application
?   ??? WorkHub.OutboxWorker/      # Background worker service
?   ??? BuildingBlocks/            # Shared infrastructure components
?   ??? SharedKernel/              # Shared domain concepts
?   ??? Infrastructure/            # Cross-cutting infrastructure
?   ??? Modules/                   # Business modules (11 modules)
??? tests/                         # Test projects
?   ??? UnitTests/                 # Unit tests
?   ??? IntegrationTests/          # Integration tests
?   ??? EndToEndTests/             # End-to-end tests
??? docs/                          # Documentation
?   ??? modules/                   # Module-specific business logic docs
?   ??? *.md                       # General documentation
??? WorkHub.sln                    # Solution file
```

---

## ?? WebApi Project

The main host application that runs the API server.

```
src/WebApi/
??? Controllers/                   # (Not used - controllers in modules)
??? Extensions/                    # Extension methods for DI
?   ??? AuthorizationExtensions.cs
??? Filters/                       # MVC filters
?   ??? GlobalExceptionFilter.cs   # Catch unhandled exceptions
?   ??? ValidationFilter.cs        # Request validation
?   ??? RequestSizeLimitAttribute.cs
??? HealthChecks/                  # Health check implementations
?   ??? CacheHealthCheck.cs
?   ??? OutboxHealthCheck.cs
??? Middlewares/                   # Custom middleware
?   ??? CorrelationIdMiddleware.cs # Request tracing
?   ??? GlobalExceptionHandler.cs  # Exception handling
?   ??? MetricsMiddleware.cs       # Performance metrics
?   ??? RateLimitingMiddleware.cs  # Rate limiting
?   ??? SecurityHeadersMiddleware.cs
?   ??? TokenValidationMiddleware.cs
??? Authorization/                 # Authorization handlers
?   ??? PermissionAuthorizationHandler.cs
??? Program.cs                     # Application entry point & DI setup
??? appsettings.json              # Base configuration
??? appsettings.Development.json  # Development overrides
```

### Key File: `Program.cs`

The main entry point that:
- Configures Kestrel server settings
- Sets up Serilog logging
- Registers all modules
- Configures JWT authentication
- Sets up CORS policies
- Adds middleware pipeline

---

## ?? WorkHub.OutboxWorker Project

A separate .NET Worker Service for background processing.

```
src/WorkHub.OutboxWorker/
??? BackgroundServices/
?   ??? CleanupBackgroundService.cs   # Cleanup old data
?   ??? ReminderBackgroundService.cs  # Send reminders
??? Services/
?   ??? ICleanupService.cs
?   ??? CleanupService.cs
?   ??? IReminderService.cs
?   ??? ReminderService.cs
??? OutboxBackgroundService.cs        # Main outbox processor
??? Program.cs                        # Worker entry point
```

### Background Services

| Service | Purpose | Schedule |
|---------|---------|----------|
| `OutboxBackgroundService` | Process domain events | Every 5 seconds |
| `CleanupBackgroundService` | Clean old data | Hourly |
| `ReminderBackgroundService` | Send reminders | Every minute |

---

## ?? BuildingBlocks Project

Shared infrastructure components used across all modules.

```
src/BuildingBlocks/
??? Cqrs/                          # CQRS interfaces
?   ??? ICommand.cs                # Command without response
?   ??? ICommand{TResponse}.cs     # Command with response
?   ??? ICommandHandler.cs         # Command handler interface
?   ??? IQuery{TResponse}.cs       # Query interface
?   ??? IQueryHandler.cs           # Query handler interface
??? Domain/                        # Domain building blocks
?   ??? AggregateRoot.cs           # Base aggregate root class
?   ??? Entity.cs                  # Base entity class
?   ??? ValueObject.cs             # Base value object class
?   ??? DomainEvent.cs             # Domain event base
?   ??? IAggregateRoot.cs          # Aggregate root interface
?   ??? IDomainEventHandler.cs     # Event handler interface
??? Outbox/                        # Outbox pattern implementation
?   ??? OutboxMessage.cs           # Outbox message entity
?   ??? OutboxDbContext.cs         # Outbox database context
?   ??? OutboxOptions.cs           # Configuration options
?   ??? OutboxProcessor.cs         # Message processor
?   ??? OutboxPublisher.cs         # Event publisher
?   ??? IOutboxRepository.cs       # Repository interface
??? Idempotency/                   # Idempotency support
?   ??? ProcessedMessage.cs        # Processed message record
?   ??? IIdempotencyStore.cs       # Store interface
??? Pagination/                    # Pagination utilities
?   ??? PagedList{T}.cs            # Paginated result
?   ??? PaginationRequest.cs       # Pagination parameters
?   ??? PaginationExtensions.cs    # Extension methods
??? Persistence/                   # EF Core interceptors
?   ??? OutboxInterceptor.cs       # Captures domain events
??? Result/                        # Result pattern
?   ??? Result.cs                  # Basic result
?   ??? Result{T}.cs               # Generic result
?   ??? Error.cs                   # Error representation
?   ??? ErrorType.cs               # Error type enum
??? Validation/                    # Validation pipeline
    ??? ValidationBehavior.cs      # MediatR pipeline behavior
```

### Key Components

#### Result Pattern
```csharp
// Success
return Result.Success(taskId);

// Failure
return Result.Failure(Error.NotFound("Task.NotFound", "Task not found"));
```

#### CQRS Interfaces
```csharp
// Commands modify state
public interface ICommand<out TResponse> : IRequest<TResponse> { }

// Queries read state
public interface IQuery<out TResponse> : IRequest<TResponse> { }
```

---

## ?? SharedKernel Project

Shared domain concepts that can be used across modules.

```
src/SharedKernel/
??? Application/
?   ??? IDateTimeProvider.cs       # Time abstraction
??? Authorization/
?   ??? Permissions.cs             # Permission constants
?   ??? Roles.cs                   # Role constants
??? Caching/
?   ??? ICachedQuery.cs            # Cacheable query marker
?   ??? CacheKeyHelper.cs          # Cache key generation
??? Domain/
?   ??? Constants/
?   ?   ??? SystemRoles.cs         # System role constants
?   ??? Enums/                     # Shared enums
?   ?   ??? UserStatus.cs
?   ?   ??? TaskStatus.cs
?   ?   ??? TaskPriority.cs
?   ?   ??? TeamStatus.cs
?   ?   ??? MeetingStatus.cs
?   ?   ??? NotificationType.cs
?   ?   ??? ... (other enums)
?   ??? ValueObjects/              # Shared value objects
?       ??? Email.cs
?       ??? PhoneNumber.cs
?       ??? Address.cs
??? Infrastructure/
?   ??? DateTimeProvider.cs        # Time provider implementation
??? Interfaces/
    ??? ICurrentUserService.cs     # Current user abstraction
    ??? IUnitOfWork.cs             # Unit of work pattern
```

---

## ?? Infrastructure Project

Cross-cutting infrastructure concerns.

```
src/Infrastructure/
??? Caching/
?   ??? ICacheService.cs           # Cache interface
?   ??? RedisCacheService.cs       # Redis implementation
?   ??? ICacheInvalidationService.cs
?   ??? CacheInvalidationService.cs
?   ??? CacheKeys.cs               # Cache key constants
??? Decorators/
?   ??? CachedQueryDecorator.cs    # Query caching decorator
??? Email/
?   ??? IEmailService.cs           # Email interface
?   ??? SmtpEmailService.cs        # SMTP implementation
?   ??? EmailTemplateService.cs    # Email templates
?   ??? EmailSettings.cs           # Email configuration
?   ??? EmailMessage.cs            # Email message DTO
??? Persistence/
?   ??? IdempotencyStore.cs        # Idempotency implementation
?   ??? Repositories/
?       ??? OutboxRepository.cs
??? Security/
?   ??? TokenBlacklistService.cs   # Token blacklisting
??? Services/
?   ??? CurrentUserService.cs      # Current user from JWT
??? Search/
?   ??? SearchService.cs           # Search functionality
??? Analytics/
?   ??? AnalyticsService.cs        # Analytics tracking
??? Observability/
?   ??? MetricsService.cs          # Metrics collection
??? InfrastructureModule.cs        # DI registration
```

---

## ?? Module Structure

Each business module follows Clean Architecture with 4 projects:

```
src/Modules/{ModuleName}/
??? {ModuleName}.API/              # API Layer
?   ??? Controllers/
?   ?   ??? {ModuleName}Controller.cs
?   ??? Requests/
?   ?   ??? Create{Entity}Request.cs
?   ?   ??? Update{Entity}Request.cs
?   ?   ??? ...
?   ??? {ModuleName}Module.cs      # DI registration
?   ??? Program.cs                 # (Usually empty marker)
?
??? {ModuleName}.Application/      # Application Layer
?   ??? Commands/
?   ?   ??? {UseCase}/
?   ?       ??? {UseCase}Command.cs
?   ?       ??? {UseCase}CommandHandler.cs
?   ?       ??? {UseCase}CommandValidator.cs
?   ??? Queries/
?   ?   ??? {UseCase}/
?   ?       ??? {UseCase}Query.cs
?   ?       ??? {UseCase}QueryHandler.cs
?   ?       ??? {UseCase}Dto.cs
?   ??? Events/                    # Domain event handlers
?   ?   ??? {Event}Handler.cs
?   ??? ReadStores/                # Read model interfaces
?   ?   ??? I{Module}ReadStore.cs
?   ??? {ModuleName}ApplicationMarker.cs
?
??? {ModuleName}.Domain/           # Domain Layer
?   ??? Aggregates/
?   ?   ??? {AggregateRoot}.cs
?   ??? Entities/
?   ?   ??? {ChildEntity}.cs
?   ??? ValueObjects/
?   ?   ??? {ValueObject}.cs
?   ??? Events/
?   ?   ??? {DomainEvent}.cs
?   ??? Repositories/
?       ??? I{Entity}Repository.cs
?
??? {ModuleName}.Infrastructure/   # Infrastructure Layer
    ??? EF/
    ?   ??? {ModuleName}DbContext.cs
    ?   ??? Configurations/
    ?       ??? {Entity}Configuration.cs
    ??? Migrations/
    ?   ??? ... (EF migrations)
    ??? Repositories/
    ?   ??? {Entity}Repository.cs
    ??? ReadStores/
        ??? {Module}ReadStore.cs
```

### Example: Tasks Module

```
src/Modules/Tasks/
??? Tasks.API/
?   ??? Controllers/
?   ?   ??? TasksController.cs     # API endpoints
?   ??? Requests/
?   ?   ??? CreateTaskRequest.cs
?   ?   ??? UpdateTaskRequest.cs
?   ?   ??? AssignTaskRequest.cs
?   ?   ??? ...
?   ??? TasksModule.cs             # DI registration
?
??? Tasks.Application/
?   ??? Commands/
?   ?   ??? CreateTask/
?   ?   ?   ??? CreateTaskCommand.cs
?   ?   ?   ??? CreateTaskCommandHandler.cs
?   ?   ?   ??? CreateTaskCommandValidator.cs
?   ?   ??? UpdateTask/
?   ?   ??? AssignTask/
?   ?   ??? CompleteTask/
?   ?   ??? ...
?   ??? Queries/
?   ?   ??? GetTaskDetails/
?   ?   ?   ??? GetTaskDetailsQuery.cs
?   ?   ?   ??? GetTaskDetailsQueryHandler.cs
?   ?   ?   ??? TaskDetailsDto.cs
?   ?   ??? ListTasks/
?   ?   ??? ...
?   ??? ReadStores/
?       ??? ITasksReadStore.cs
?
??? Tasks.Domain/
?   ??? Aggregates/
?   ?   ??? TaskEntity.cs          # Aggregate root
?   ??? Entities/
?   ?   ??? TaskComment.cs
?   ?   ??? ChecklistItem.cs
?   ??? ValueObjects/
?   ?   ??? TaskTitle.cs
?   ??? Events/
?   ?   ??? TaskCreatedDomainEvent.cs
?   ?   ??? TaskCompletedDomainEvent.cs
?   ?   ??? ...
?   ??? Repositories/
?       ??? ITaskRepository.cs
?
??? Tasks.Infrastructure/
    ??? EF/
    ?   ??? TasksDbContext.cs
    ?   ??? Configurations/
    ?       ??? TaskConfiguration.cs
    ??? Migrations/
    ??? Repositories/
        ??? TaskRepository.cs
```

---

## ?? Naming Conventions

### Files

| Type | Convention | Example |
|------|------------|---------|
| Command | `{Action}{Entity}Command.cs` | `CreateTaskCommand.cs` |
| Command Handler | `{Action}{Entity}CommandHandler.cs` | `CreateTaskCommandHandler.cs` |
| Command Validator | `{Action}{Entity}CommandValidator.cs` | `CreateTaskCommandValidator.cs` |
| Query | `{Get/List}{Entity}Query.cs` | `GetTaskDetailsQuery.cs` |
| Query Handler | `{Query}Handler.cs` | `GetTaskDetailsQueryHandler.cs` |
| DTO | `{Entity}Dto.cs` or `{UseCase}Dto.cs` | `TaskDetailsDto.cs` |
| Domain Event | `{Entity}{Action}DomainEvent.cs` | `TaskCreatedDomainEvent.cs` |
| Event Handler | `{Event}Handler.cs` | `TaskCreatedNotificationHandler.cs` |
| Request | `{Action}{Entity}Request.cs` | `CreateTaskRequest.cs` |
| Controller | `{Module}Controller.cs` | `TasksController.cs` |
| Repository | `I{Entity}Repository.cs` | `ITaskRepository.cs` |
| DbContext | `{Module}DbContext.cs` | `TasksDbContext.cs` |

### Folders

| Location | Purpose |
|----------|---------|
| `Commands/{UseCase}/` | Contains command, handler, and validator |
| `Queries/{UseCase}/` | Contains query, handler, and DTOs |
| `Events/` | Domain event handlers (consumers) |
| `Aggregates/` | Aggregate root entities |
| `Entities/` | Child entities |
| `ValueObjects/` | Value objects |

---

## ?? Module Dependencies

```
                    ???????????????????
                    ?   SharedKernel  ?
                    ???????????????????
                             ?
                    ???????????????????
                    ?  BuildingBlocks ?
                    ???????????????????
                             ?
              ???????????????????????????????
              ?              ?              ?
     ??????????????????     ?     ??????????????????
     ? Infrastructure ?     ?     ? Module.Domain  ?
     ??????????????????     ?     ??????????????????
                            ?              ?
                   ??????????????????      ?
                   ?Module.Application??????
                   ??????????????????
                            ?
                   ??????????????????
                   ?   Module.API   ?
                   ??????????????????
```

**Rules:**
1. Domain layer has NO dependencies on other layers
2. Application depends on Domain
3. Infrastructure implements Domain interfaces
4. API orchestrates everything
5. Modules do NOT directly reference each other
6. Cross-module communication via domain events

---

## ?? Test Projects

```
tests/
??? UnitTests/
?   ??? Domain/                    # Domain logic tests
?   ??? Application/               # Handler tests
?   ??? ...
??? IntegrationTests/
?   ??? Repositories/              # Repository tests
?   ??? API/                       # Controller tests
?   ??? ...
??? EndToEndTests/
    ??? Scenarios/                 # Full workflow tests
```

---

*Last Updated: 2025*
