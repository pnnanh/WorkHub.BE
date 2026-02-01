# WorkHub Backend - Project Structure & Architecture Documentation

> **Version:** 2.0  
> **Last Updated:** January 2025  
> **Target Framework:** .NET 10  
> **Architecture:** Modular Monolith with Clean Architecture

This document provides a comprehensive explanation of the WorkHub Backend source code organization, architectural patterns, design decisions, and the purpose of each file and folder.

---

## Table of Contents

1. [Architecture Overview](#architecture-overview)
2. [Root Directory Structure](#root-directory-structure)
3. [Core Projects](#core-projects)
4. [Business Modules](#business-modules)
5. [Test Projects](#test-projects)
6. [Design Patterns and Principles](#design-patterns-and-principles)
7. [Naming Conventions](#naming-conventions)
8. [Module Dependencies](#module-dependencies)

---

## Architecture Overview

### Architectural Patterns Applied

| Pattern | Description | Implementation |
|---------|-------------|----------------|
| **Modular Monolith** | Application split into independent modules with clear boundaries | 11 business modules under `src/Modules/` |
| **Clean Architecture** | Dependency inversion with layers (Domain → Application → Infrastructure → API) | Each module has 4 projects |
| **CQRS** | Command Query Responsibility Segregation | Separate Command/Query handlers in Application layer |
| **Domain-Driven Design (DDD)** | Rich domain models with aggregates, entities, value objects | Domain layer in each module |
| **Outbox Pattern** | Reliable event publishing with transactional consistency | `BuildingBlocks/Outbox/` + Worker Service |
| **Repository Pattern** | Data access abstraction | Interface in Domain, implementation in Infrastructure |
| **Unit of Work** | Transaction management | `IUnitOfWork` interface, DbContext implementation |
| **Result Pattern** | Explicit error handling without exceptions | `Result<T>` in BuildingBlocks |
| **Mediator Pattern** | Decoupled request/response handling | MediatR for commands and queries |

### Key Principles

- **Separation of Concerns**: Each layer has a single responsibility
- **Dependency Inversion**: High-level modules don't depend on low-level modules
- **Module Independence**: Modules communicate via domain events, not direct references
- **Database per Module**: Each module has its own schema (logical separation)

---

## Root Directory Structure

```
WorkHub.BE/
├── src/                              # Source code
│   ├── WebApi/                       # Main API host application (entry point)
│   ├── WorkHub.OutboxWorker/         # Background worker service
│   ├── BuildingBlocks/               # Shared infrastructure building blocks
│   ├── SharedKernel/                 # Shared domain concepts across modules
│   ├── Infrastructure/               # Cross-cutting infrastructure services
│   └── Modules/                      # Business modules (11 modules)
│       ├── Auth/                     # Authentication & authorization
│       ├── Users/                    # User management
│       ├── Organization/             # Organization management
│       ├── Teams/                    # Team management
│       ├── Tasks/                    # Task management
│       ├── Meetings/                 # Meeting management
│       ├── Calendar/                 # Calendar & scheduling
│       ├── Chat/                     # Real-time messaging
│       ├── Notifications/            # Notification system
│       ├── FileStorage/              # File management
│       └── AuditLog/                 # Audit logging
├── tests/                            # Test projects
│   ├── UnitTests/                    # Unit tests
│   ├── IntegrationTests/             # Integration tests
│   └── EndToEndTests/                # End-to-end tests
├── docs/                             # Documentation
│   ├── modules/                      # Module-specific business logic docs
│   └── *.md                          # General documentation files
└── WorkHub.sln                       # Solution file
```

---

## Core Projects

### 1. WebApi (`src/WebApi/`)

The main host application that runs the API server. This is the **only executable** in the main application.

```
src/WebApi/
├── Authorization/
│   └── PermissionAuthorizationHandler.cs  # Custom permission-based authorization
├── Controllers/
│   └── MetricsController.cs               # System metrics endpoints
├── Extensions/
│   └── AuthorizationExtensions.cs         # DI extensions for authorization
├── Filters/
│   ├── GlobalExceptionFilter.cs           # MVC exception handling filter
│   ├── ValidationFilter.cs                # Request validation filter
│   └── RequestSizeLimitAttribute.cs       # Request size limiting
├── HealthChecks/
│   ├── CacheHealthCheck.cs                # Redis cache health verification
│   └── OutboxHealthCheck.cs               # Outbox processing health check
├── Middlewares/
│   ├── CorrelationIdMiddleware.cs         # Request correlation for tracing
│   ├── GlobalExceptionHandler.cs          # Global exception handling
│   ├── MetricsMiddleware.cs               # Performance metrics collection
│   ├── RateLimitingMiddleware.cs          # API rate limiting
│   ├── SecurityHeadersMiddleware.cs       # Security headers (CSP, HSTS, etc.)
│   └── TokenValidationMiddleware.cs       # JWT token validation
└── Program.cs                             # Application entry point & DI setup
```

**Key Responsibilities:**
- Application entry point and configuration
- Middleware pipeline setup
- Module registration
- Authentication/Authorization configuration
- CORS and security policies

---

### 2. WorkHub.OutboxWorker (`src/WorkHub.OutboxWorker/`)

A separate .NET Worker Service for background processing tasks.

```
src/WorkHub.OutboxWorker/
├── BackgroundServices/
│   ├── CleanupBackgroundService.cs        # Periodic cleanup of old data
│   └── ReminderBackgroundService.cs       # Task/meeting reminder processing
├── Services/
│   ├── ICleanupService.cs                 # Cleanup service interface
│   ├── CleanupService.cs                  # Cleanup implementation
│   ├── IReminderService.cs                # Reminder service interface
│   └── ReminderService.cs                 # Reminder implementation
├── OutboxBackgroundService.cs             # Main outbox message processor
└── Program.cs                             # Worker service entry point
```

**Background Services Schedule:**

| Service | Purpose | Interval |
|---------|---------|----------|
| `OutboxBackgroundService` | Process and publish domain events | Every 5 seconds |
| `CleanupBackgroundService` | Clean old processed messages, expired tokens | Hourly |
| `ReminderBackgroundService` | Send task/meeting reminders | Every minute |

---

### 3. BuildingBlocks (`src/BuildingBlocks/`)

Foundational infrastructure components shared across all modules.

```
src/BuildingBlocks/
├── Cqrs/                                  # CQRS pattern interfaces
│   ├── ICommand.cs                        # Command without response
│   ├── ICommand{TResponse}.cs             # Command with typed response
│   ├── ICommandHandler.cs                 # Command handler interface
│   ├── IQuery{TResponse}.cs               # Query with typed response
│   └── IQueryHandler.cs                   # Query handler interface
├── Domain/                                # DDD building blocks
│   ├── AggregateRoot.cs                   # Base class for aggregate roots
│   ├── Entity.cs                          # Base class for entities
│   ├── ValueObject.cs                     # Base class for value objects
│   ├── DomainEvent.cs                     # Base class for domain events
│   ├── IAggregateRoot.cs                  # Aggregate root marker interface
│   └── IDomainEventHandler.cs             # Domain event handler interface
├── Idempotency/                           # Idempotent message processing
│   ├── IIdempotencyStore.cs               # Store interface
│   └── ProcessedMessage.cs                # Processed message entity
├── Outbox/                                # Transactional outbox pattern
│   ├── IOutboxRepository.cs               # Repository interface
│   ├── OutboxDbContext.cs                 # Outbox database context
│   ├── OutboxMessage.cs                   # Outbox message entity
│   ├── OutboxOptions.cs                   # Configuration options
│   ├── OutboxProcessor.cs                 # Message processing logic
│   └── OutboxPublisher.cs                 # Event publishing
├── Pagination/                            # Pagination utilities
│   ├── PagedList{T}.cs                    # Paginated result container
│   ├── PaginationExtensions.cs            # IQueryable extensions
│   └── PaginationRequest.cs               # Pagination parameters
├── Persistence/                           # EF Core interceptors
│   └── OutboxInterceptor.cs               # Captures domain events on SaveChanges
├── Result/                                # Result pattern for error handling
│   ├── Error.cs                           # Error representation
│   ├── ErrorType.cs                       # Error type enumeration
│   ├── Result.cs                          # Non-generic result
│   └── Result{T}.cs                       # Generic result with value
└── Validation/                            # Validation pipeline
    └── ValidationBehavior.cs              # MediatR validation behavior
```

---

### 4. SharedKernel (`src/SharedKernel/`)

Shared domain concepts that can be safely used across module boundaries.

```
src/SharedKernel/
├── Application/
│   └── IDateTimeProvider.cs               # Abstraction for current time (testable)
├── Authorization/
│   ├── Permissions.cs                     # System-wide permission constants
│   └── Roles.cs                           # System role constants
├── Caching/
│   ├── ICachedQuery.cs                    # Marker interface for cacheable queries
│   └── CacheKeys.cs                       # Centralized cache key generation & TTL values
├── Domain/
│   ├── Constants/
│   │   └── SystemRoles.cs                 # System role string constants
│   ├── Enums/                             # Shared enumerations
│   │   ├── ActionItemStatus.cs            # Meeting action item status
│   │   ├── AttendeeResponseStatus.cs      # Meeting attendee response
│   │   ├── AuditAction.cs                 # Audit log action types
│   │   ├── ChatRoomType.cs                # Chat room types
│   │   ├── EventType.cs                   # Calendar event types
│   │   ├── FileAccessControl.cs           # File access levels
│   │   ├── LeaveType.cs                   # Leave request types
│   │   ├── MeetingStatus.cs               # Meeting lifecycle status
│   │   ├── NotificationType.cs            # Notification categories
│   │   ├── OrganizationMemberRole.cs      # Organization member roles
│   │   ├── OrganizationStatus.cs          # Organization status
│   │   ├── Reaction.cs                    # Message reactions
│   │   ├── RoomMemberRole.cs              # Chat room member roles
│   │   ├── TaskPriority.cs                # Task priority levels
│   │   ├── TaskStatus.cs                  # Task lifecycle status
│   │   ├── TeamMemberRole.cs              # Team member roles
│   │   ├── TeamStatus.cs                  # Team status
│   │   └── UserStatus.cs                  # User account status
│   └── ValueObjects/                      # Shared value objects
│       ├── Address.cs                     # Address value object
│       ├── Email.cs                       # Email address with validation
│       └── PhoneNumber.cs                 # Phone number with validation
├── Infrastructure/
│   └── DateTimeProvider.cs                # DateTime provider implementation
└── Interfaces/
    ├── ICurrentUserService.cs             # Current authenticated user abstraction
    └── IUnitOfWork.cs                     # Unit of work pattern interface
```

---

### 5. Infrastructure (`src/Infrastructure/`)

Cross-cutting infrastructure services and implementations.

```
src/Infrastructure/
├── Analytics/
│   └── AnalyticsService.cs                # Analytics event tracking
├── Caching/
│   ├── ICacheService.cs                   # Cache service interface
│   ├── RedisCacheService.cs               # Redis cache implementation
│   ├── ICacheInvalidationService.cs       # Cache invalidation interface
│   ├── CacheInvalidationService.cs        # Cache invalidation implementation
│   └── CacheInvalidationKeys.cs           # Bulk invalidation key helpers
├── Decorators/
│   └── CachedQueryDecorator.cs            # Automatic query result caching
├── Email/
│   ├── IEmailService.cs                   # Email service interface
│   ├── SmtpEmailService.cs                # SMTP email implementation
│   ├── EmailTemplateService.cs            # Email template rendering
│   ├── EmailMessage.cs                    # Email message DTO
│   └── EmailSettings.cs                   # Email configuration
├── Observability/
│   └── MetricsService.cs                  # Application metrics collection
├── Persistence/
│   ├── IdempotencyStore.cs                # Idempotency store implementation
│   └── Repositories/
│       └── OutboxRepository.cs            # Outbox repository implementation
├── Search/
│   └── SearchService.cs                   # Full-text search service
├── Security/
│   └── TokenBlacklistService.cs           # JWT token blacklisting
├── Services/
│   └── CurrentUserService.cs              # Current user from HTTP context
└── InfrastructureModule.cs                # DI registration for infrastructure
```

---

## Business Modules

Each business module follows **Clean Architecture** with 4 layers:

```
src/Modules/{ModuleName}/
├── {ModuleName}.Domain/           # Core business logic (innermost layer)
├── {ModuleName}.Application/      # Use cases and application logic
├── {ModuleName}.Infrastructure/   # External concerns (database, etc.)
└── {ModuleName}.API/              # HTTP API endpoints (outermost layer)
```

### Module Layer Structure

#### Domain Layer (`*.Domain`)
```
{ModuleName}.Domain/
├── Aggregates/                    # Aggregate root entities
│   ├── {Entity}.cs                # Aggregate root with business logic
│   └── {Entity}Id.cs              # Strongly-typed ID (optional)
├── Entities/                      # Child entities (owned by aggregates)
├── ValueObjects/                  # Immutable value objects
├── Events/                        # Domain events
└── Repositories/                  # Repository interfaces
```

#### Application Layer (`*.Application`)
```
{ModuleName}.Application/
├── Commands/{UseCase}/            # Write operations
│   ├── {UseCase}Command.cs
│   ├── {UseCase}CommandHandler.cs
│   └── {UseCase}CommandValidator.cs
├── Queries/{UseCase}/             # Read operations
│   ├── {UseCase}Query.cs
│   ├── {UseCase}QueryHandler.cs
│   └── {UseCase}Dto.cs
├── ReadStores/                    # Read model interfaces
└── {ModuleName}ApplicationMarker.cs
```

#### Infrastructure Layer (`*.Infrastructure`)
```
{ModuleName}.Infrastructure/
├── EF/
│   ├── {ModuleName}DbContext.cs
│   └── {ModuleName}DbContextFactory.cs
├── Configurations/                # EF entity configurations
├── Migrations/                    # Database migrations
├── Repositories/                  # Repository implementations
└── ReadStores/                    # Read store implementations
```

#### API Layer (`*.API`)
```
{ModuleName}.API/
├── Controllers/                   # API controllers
├── Requests/                      # API request DTOs
├── Hubs/                          # SignalR hubs (optional)
└── {ModuleName}Module.cs          # DI registration
```

---

### Complete Module Listing

| Module | Purpose | Key Features |
|--------|---------|--------------|
| **Auth** | Authentication & authorization | JWT tokens, login, register, password reset |
| **Users** | User profile management | Profile CRUD, activation, suspension |
| **Organization** | Organization management | Create org, members, roles, ownership |
| **Teams** | Team management | Teams within orgs, members, leads |
| **Tasks** | Task management | Tasks, comments, checklists, reminders |
| **Meetings** | Meeting scheduling | Meetings, attendees, agenda, minutes |
| **Calendar** | Calendar events | Events, availability, conflicts |
| **Chat** | Real-time messaging | Rooms, messages, reactions (SignalR) |
| **Notifications** | Push notifications | Alerts, read status (SignalR) |
| **FileStorage** | File management | Upload, download, metadata |
| **AuditLog** | Audit trail | Activity logging, compliance |

---

## Test Projects

```
tests/
├── UnitTests/                     # Fast, isolated unit tests
├── IntegrationTests/              # Tests with real dependencies
└── EndToEndTests/                 # Full system tests
```

**Testing Strategy:**
- **Unit Tests**: Domain logic, command/query handlers (mocked dependencies)
- **Integration Tests**: Repository tests with real database, API controller tests
- **E2E Tests**: Full workflow tests simulating real user scenarios

---

## Design Patterns and Principles

### Patterns Implemented

| Pattern | Location | Purpose |
|---------|----------|---------|
| **Repository** | Domain (interface) / Infrastructure (impl) | Data access abstraction |
| **Unit of Work** | `IUnitOfWork` / DbContext | Transaction management |
| **CQRS** | Application layer | Separate read/write models |
| **Mediator** | MediatR | Decoupled request handling |
| **Result** | `Result<T>` | Explicit error handling |
| **Outbox** | BuildingBlocks | Reliable event publishing |
| **Decorator** | `CachedQueryDecorator` | Query caching |
| **Factory** | `DbContextFactory` | Design-time DbContext creation |

### SOLID Principles

- **S**ingle Responsibility: Each class has one reason to change
- **O**pen/Closed: Extend via decorators and handlers, not modification
- **L**iskov Substitution: Interfaces allow swappable implementations
- **I**nterface Segregation: Small, focused interfaces
- **D**ependency Inversion: Depend on abstractions, not concretions

---

## Naming Conventions

### File Naming

| Type | Pattern | Example |
|------|---------|---------|
| Command | `{Action}{Entity}Command.cs` | `CreateTaskCommand.cs` |
| Command Handler | `{Action}{Entity}CommandHandler.cs` | `CreateTaskCommandHandler.cs` |
| Command Validator | `{Action}{Entity}CommandValidator.cs` | `CreateTaskCommandValidator.cs` |
| Query | `{Get/List/Search}{Entity}Query.cs` | `GetTaskDetailsQuery.cs` |
| Query Handler | `{Query}QueryHandler.cs` | `GetTaskDetailsQueryHandler.cs` |
| DTO | `{Entity}Dto.cs` | `TaskDetailsDto.cs` |
| Domain Event | `{Entity}{Action}DomainEvent.cs` | `TaskCreatedDomainEvent.cs` |
| Repository Interface | `I{Entity}Repository.cs` | `ITaskRepository.cs` |
| DbContext | `{Module}DbContext.cs` | `TasksDbContext.cs` |
| Read Store | `I{Module}ReadStore.cs` / `{Module}ReadStore.cs` | `ITasksReadStore.cs` |

---

## Module Dependencies

```
                        ┌─────────────────┐
                        │   SharedKernel  │
                        │  (Shared Types) │
                        └────────┬────────┘
                                 │
                        ┌────────┴────────┐
                        │  BuildingBlocks │
                        │   (Patterns)    │
                        └────────┬────────┘
                                 │
              ┌──────────────────┼──────────────────┐
              │                  │                  │
     ┌────────┴────────┐        │        ┌────────┴────────┐
     │  Infrastructure │        │        │  Module.Domain  │
     │   (Services)    │        │        │  (No deps)      │
     └────────┬────────┘        │        └────────┬────────┘
              │                 │                  │
              │        ┌────────┴────────┐        │
              └───────►│Module.Application│◄───────┘
                       │   (Use Cases)    │
                       └────────┬────────┘
                                │
                       ┌────────┴────────┐
                       │   Module.API    │
                       │  (Controllers)  │
                       └─────────────────┘
```

### Dependency Rules

1. **Domain Layer**: Zero dependencies (pure business logic)
2. **Application Layer**: Depends on Domain, SharedKernel, BuildingBlocks
3. **Infrastructure Layer**: Depends on Domain, Application (implements interfaces)
4. **API Layer**: Depends on all lower layers (orchestrates DI)
5. **Cross-Module**: Communication only via domain events (no direct references)

---

## Related Documentation

- [Architecture Overview](ARCHITECTURE_OVERVIEW.md)
- [API Reference](API_REFERENCE.md)
- [Development Guidelines](DEVELOPMENT_GUIDELINES.md)
- [Configuration Reference](CONFIGURATION_REFERENCE.md)
- [Testing Strategy](TESTING_STRATEGY.md)
- [Getting Started](GETTING_STARTED.md)

---

*Document Version: 2.0 | Last Updated: January 2025*
