# WorkHub Backend - Project Structure & Architecture Documentation

> **Version:** 3.2.1  
> **Last Updated:** February 2026  
> **Target Framework:** .NET 10  
> **Architecture:** Modular Monolith with Clean Architecture + GraphQL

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
| **GraphQL** (NEW) | Flexible API queries | HotChocolate implementation in WebApi |
| **DataLoader Pattern** (NEW) | Batch loading to prevent N+1 | UsersDataLoader, TeamsDataLoader, MeetingsDataLoader |
| **Pub/Sub Pattern** (NEW) | Cache invalidation, real-time events | Redis Pub/Sub |
| **Dependency Inversion** (NEW) | Application Layer interfaces, Infrastructure implements | IRealtimeEventPublisher |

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
│   ├── EndToEndTests/                # End-to-end tests
│   └── PerformanceTests/             # Load and performance testing (planned)
├── docs/                             # Documentation
│   ├── architecture/                 # Architecture deep-dives
│   │   ├── OVERVIEW.md               # High-level architecture overview
│   │   ├── PROJECT_STRUCTURE.md      # This file - complete project structure
│   │   ├── DECISIONS.md              # Architecture decisions (ADRs)
│   │   └── PATTERNS.md               # Architectural patterns
│   ├── guides/                       # Developer guides
│   │   ├── DEVELOPMENT.md            # Coding standards & patterns
│   │   ├── TESTING.md                # Testing strategy
│   │   ├── DEPLOYMENT.md             # Deployment & rollback
│   │   ├── PERFORMANCE.md            # Performance optimization
│   │   ├── TROUBLESHOOTING.md        # Common issues & solutions
│   │   └── AI_CODING.md              # AI-assisted development
│   ├── modules/                      # Module-specific business logic docs
│   │   ├── AUDITLOG_BUSINESS_LOGIC.md
│   │   ├── AUTH_BUSINESS_LOGIC.md
│   │   ├── CALENDAR_BUSINESS_LOGIC.md
│   │   ├── CHAT_BUSINESS_LOGIC.md
│   │   ├── FILESTORAGE_BUSINESS_LOGIC.md
│   │   ├── MEETINGS_BUSINESS_LOGIC.md
│   │   ├── NOTIFICATIONS_BUSINESS_LOGIC.md
│   │   ├── ORGANIZATION_BUSINESS_LOGIC.md
│   │   ├── TASKS_BUSINESS_LOGIC.md
│   │   ├── TEAMS_BUSINESS_LOGIC.md
│   │   └── USERS_BUSINESS_LOGIC.md
│   ├── reference/                    # Reference material
│   │   ├── CONFIGURATION.md          # All configuration options
│   │   ├── IMPLEMENTATION_STATUS.md  # API status & endpoint list
│   │   ├── DATABASE.md               # Database schema & optimization
│   │   ├── DATABASE_ER_DIAGRAM.md    # ER diagrams
│   │   ├── GRAPHQL.md                # GraphQL implementation
│   │   └── ADVANCED_FEATURES.md      # Outbox, caching, messaging
│   ├── API_REFERENCE.md              # API endpoint documentation
│   ├── CHANGELOG.md                  # Version changelog
│   ├── CONTRIBUTING.md               # Contributor guidelines
│   ├── DEVELOPER_GUIDE.md            # Complete dev onboarding guide
│   ├── GETTING_STARTED.md            # Setup and running instructions
│   ├── QUICK_START.md                # 5-minute setup
│   ├── README.md                     # Documentation index
│   └── SECURITY.md                   # Security policy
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
├── Compression/                           # Response compression (NEW)
│   └── (configuration files)
├── Configurations/                        # Application configurations (NEW)
│   └── (configuration files)
├── Controllers/
│   ├── MetricsController.cs               # System metrics endpoints
│   └── V1/                                # API Version 1 controllers (NEW)
│       └── (versioned controllers)
├── Extensions/
│   └── AuthorizationExtensions.cs         # DI extensions for authorization
├── Features/                              # Feature flags (NEW)
│   └── (feature flag configurations)
├── Filters/
│   ├── GlobalExceptionFilter.cs           # MVC exception handling filter
│   ├── PaginationHeaderFilter.cs          # Pagination response headers (NEW)
│   ├── RequestSizeLimitAttribute.cs       # Request size limiting
│   └── ValidationFilter.cs                # Request validation filter
├── GraphQL/                               # GraphQL API (NEW)
│   ├── DataLoaders/                       # Batch data loading
│   │   ├── MeetingsDataLoader.cs          # Batch load meetings
│   │   ├── OrganizationsDataLoader.cs     # Batch load organizations
│   │   ├── TasksDataLoader.cs             # Batch load tasks
│   │   ├── TeamsDataLoader.cs             # Batch load teams
│   │   └── UsersDataLoader.cs             # Batch load users
│   ├── Mutations/
│   │   └── Mutation.cs                    # GraphQL mutations (Create, Update, Delete)
│   ├── Queries/
│   │   └── Query.cs                       # GraphQL queries (Read operations)
│   ├── Subscriptions/
│   │   ├── GraphQLEventPublisher.cs       # Event publishing for subscriptions
│   │   └── Subscription.cs                # Real-time subscriptions
│   └── Types/                             # GraphQL types
│       ├── MeetingType.cs                 # Meeting GraphQL type
│       ├── OrganizationType.cs            # Organization GraphQL type
│       ├── TaskType.cs                    # Task GraphQL type
│       ├── TeamType.cs                    # Team GraphQL type
│       └── UserType.cs                    # User GraphQL type
├── HealthChecks/
│   ├── CacheHealthCheck.cs                # Redis cache health verification
│   ├── EnhancedHealthChecks.cs            # Enhanced health checks (NEW)
│   ├── OutboxHealthCheck.cs               # Outbox processing health check
│   └── RateLimitHealthCheck.cs            # Rate limiter health check
├── Middlewares/
│   ├── CorrelationIdMiddleware.cs         # Request correlation for tracing
│   ├── GlobalExceptionHandler.cs          # Global exception handling
│   ├── MetricsMiddleware.cs               # Performance metrics collection
│   ├── RateLimitingMiddleware.cs          # API rate limiting
│   ├── RequestResponseLoggingMiddleware.cs # Request/response logging (NEW)
│   ├── SecurityHeadersMiddleware.cs       # Security headers (CSP, HSTS, etc.)
│   └── TokenValidationMiddleware.cs       # JWT token validation
├── Versioning/                            # API versioning (NEW)
│   └── (versioning configuration)
└── Program.cs                             # Application entry point & DI setup
```

**Key Responsibilities:**
- Application entry point and configuration
- Middleware pipeline setup
- Module registration
- Authentication/Authorization configuration
- CORS and security policies
- **GraphQL API** (NEW) - HotChocolate implementation
- **API Versioning** (NEW) - Asp.Versioning support
- **Response Compression** (NEW) - Gzip/Brotli compression

**Purpose of Files:**

**Authorization:**
- **PermissionAuthorizationHandler.cs**: Custom authorization handler for permission-based access control

**Controllers:**
- **MetricsController.cs**: Exposes system metrics (requests/sec, error rate, health)
- **V1/**: Versioned controllers for API v1 (NEW)

**Extensions:**
- **AuthorizationExtensions.cs**: Extension methods for registering authorization policies and handlers

**Filters:**
- **GlobalExceptionFilter.cs**: MVC action filter for handling exceptions in controllers
- **PaginationHeaderFilter.cs**: Adds pagination metadata to response headers (NEW)
- **ValidationFilter.cs**: Validates request DTOs using ModelState
- **RequestSizeLimitAttribute.cs**: Limits request body size to prevent large payloads

**GraphQL (NEW):**
- **DataLoaders/UsersDataLoader.cs**: Batch loads users to prevent N+1 queries
- **DataLoaders/TeamsDataLoader.cs**: Batch loads teams to prevent N+1 queries
- **DataLoaders/TasksDataLoader.cs**: Batch loads tasks to prevent N+1 queries
- **DataLoaders/MeetingsDataLoader.cs**: Batch loads meetings to prevent N+1 queries
- **DataLoaders/OrganizationsDataLoader.cs**: Batch loads organizations to prevent N+1 queries
- **Mutations/Mutation.cs**: GraphQL mutations for Tasks, Users, Teams, Meetings
- **Queries/Query.cs**: GraphQL queries for Tasks, Users, Teams, Meetings
- **Subscriptions/Subscription.cs**: Real-time subscriptions for Tasks, Meetings, Notifications, Chat, User Presence
- **Subscriptions/GraphQLEventPublisher.cs**: Publishes events to GraphQL subscriptions (implements IRealtimeEventPublisher)
- **Types/TaskType.cs**: GraphQL type for Task using TaskListItemDto (Clean Architecture compliant)
- **Types/UserType.cs**: GraphQL type for User using UserProfileDto
- **Types/TeamType.cs**: GraphQL type for Team using TeamDetailsDto
- **Types/MeetingType.cs**: GraphQL type for Meeting with attendees, agenda, action items
- **Types/OrganizationType.cs**: GraphQL type for Organization with members and statistics

**HealthChecks:**
- **CacheHealthCheck.cs**: Checks Redis cache connectivity and responsiveness
- **EnhancedHealthChecks.cs**: Advanced health checks with detailed diagnostics (NEW)
- **OutboxHealthCheck.cs**: Verifies outbox processing is running and not stalled
- **RateLimitHealthCheck.cs**: Checks rate limiter service availability

**Middlewares:**
- **CorrelationIdMiddleware.cs**: Generates/extracts correlation ID for request tracing (added to logs)
- **GlobalExceptionHandler.cs**: Catches unhandled exceptions and returns standardized error responses
- **MetricsMiddleware.cs**: Records request duration, status codes, and custom metrics
- **RateLimitingMiddleware.cs**: Applies rate limits per IP/user and returns 429 Too Many Requests
- **RequestResponseLoggingMiddleware.cs**: Logs request/response details for debugging (NEW)
- **SecurityHeadersMiddleware.cs**: Adds security headers (X-Content-Type-Options, X-Frame-Options, CSP)
- **TokenValidationMiddleware.cs**: Validates JWT tokens and checks blacklist

**Program.cs:**
- Application entry point
- Configures services (DI container)
- Builds middleware pipeline
- Registers modules
- Configures logging, authentication, Swagger, **GraphQL**, etc.

---

### 2. WorkHub.OutboxWorker (`src/WorkHub.OutboxWorker/`)

A separate .NET Worker Service for background processing tasks.

```
src/WorkHub.OutboxWorker/
├── BackgroundServices/
│   ├── OutboxBackgroundService.cs         # Main outbox message processor
│   ├── CleanupBackgroundService.cs        # Periodic cleanup of old data
│   ├── ReminderBackgroundService.cs       # Task/meeting reminder processing
│   └── ScheduledJobBackgroundService.cs   # Scheduled job execution
├── Services/
│   ├── ICleanupService.cs                 # Cleanup service interface
│   ├── CleanupService.cs                  # Cleanup implementation
│   ├── IReminderService.cs                # Reminder service interface
│   └── ReminderService.cs                 # Reminder implementation
├── Handlers/
│   ├── TaskReminderHandler.cs             # Task reminder domain event handler
│   └── MeetingReminderHandler.cs          # Meeting reminder domain event handler
└── Program.cs                             # Worker service entry point
```

**Background Services Schedule:**

| Service | Purpose | Interval |
|---------|---------|----------|
| `OutboxBackgroundService` | Process and publish domain events | Every 5 seconds |
| `CleanupBackgroundService` | Clean old processed messages, expired tokens | Hourly |
| `ReminderBackgroundService` | Send task/meeting reminders | Every minute |
| `ScheduledJobBackgroundService` | Execute scheduled jobs (recurring tasks, reports, etc.) | Configurable |

**Purpose of Files:**
- **OutboxBackgroundService.cs**: Continuously polls the outbox table for new domain events and publishes them to message bus
- **CleanupBackgroundService.cs**: Removes old processed outbox messages, expired tokens, and cleans up stale data
- **ReminderBackgroundService.cs**: Queries upcoming tasks/meetings and sends reminder notifications
- **ScheduledJobBackgroundService.cs**: Executes scheduled jobs based on cron expressions or intervals
- **TaskReminderHandler.cs**: Processes task reminder events and sends notifications
- **MeetingReminderHandler.cs**: Processes meeting reminder events and sends notifications
- **ICleanupService.cs / CleanupService.cs**: Encapsulates cleanup logic (repositories, caching, etc.)
- **IReminderService.cs / ReminderService.cs**: Encapsulates reminder logic (querying, sending notifications)

---

### 3. BuildingBlocks (`src/BuildingBlocks/`)

Foundational infrastructure components shared across all modules.

```
src/BuildingBlocks/
├── Application/                           # Application layer abstractions (NEW)
│   └── Events/
│       └── IRealtimeEventPublisher.cs     # Real-time event publishing interface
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
├── Messaging/                             # Message bus integration
│   ├── IMessageBus.cs                     # Message bus abstraction
│   ├── IMessageConsumer.cs                # Message consumer interface
│   └── IntegrationEvent.cs                # Base class for integration events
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
│   ├── ErrorCodes.cs                      # Centralized error codes (NEW)
│   ├── ErrorType.cs                       # Error type enumeration
│   ├── Result.cs                          # Non-generic result
│   └── Result{T}.cs                       # Generic result with value
├── ScheduledJobs/                         # Scheduled job infrastructure
│   ├── IScheduledJobHandler.cs            # Scheduled job handler interface
│   ├── IScheduledJobRepository.cs         # Repository interface for scheduled jobs
│   ├── ScheduledJob.cs                    # Scheduled job entity
│   ├── ScheduledJobOptions.cs             # Configuration options
│   └── ScheduledJobProcessor.cs           # Job execution processor
└── Validation/                            # Validation pipeline
    └── ValidationBehavior.cs              # MediatR validation behavior
```

**Purpose of Files:**

**Application (NEW):**
- **Events/IRealtimeEventPublisher.cs**: Interface for publishing real-time events (implemented by GraphQLEventPublisher in WebApi). Enables Application Layer to publish events without depending on Presentation Layer (Dependency Inversion Principle).

**CQRS:**
- **ICommand.cs / ICommand{TResponse}.cs**: Marker interfaces for commands (write operations)
- **ICommandHandler.cs**: Handler interface for processing commands
- **IQuery{TResponse}.cs**: Marker interface for queries (read operations)
- **IQueryHandler.cs**: Handler interface for processing queries

**Domain:**
- **AggregateRoot.cs**: Base class providing domain event collection for aggregate roots
- **Entity.cs**: Base class with identity (Id) and equality comparison for entities
- **ValueObject.cs**: Base class with value-based equality for immutable value objects
- **DomainEvent.cs**: Base class for domain events with timestamp and event ID
- **IAggregateRoot.cs**: Marker interface to identify aggregate roots
- **IDomainEventHandler.cs**: Interface for domain event handlers

**Idempotency:**
- **IIdempotencyStore.cs**: Interface for checking and storing processed message IDs
- **ProcessedMessage.cs**: Entity representing a processed message (prevents duplicate processing)

**Messaging:**
- **IMessageBus.cs**: Abstraction for publishing integration events to message broker (RabbitMQ, Azure Service Bus, etc.)
- **IMessageConsumer.cs**: Interface for consuming messages from message broker
- **IntegrationEvent.cs**: Base class for cross-module/cross-service events

**Outbox:**
- **IOutboxRepository.cs**: Interface for outbox message persistence
- **OutboxDbContext.cs**: Dedicated DbContext for outbox table
- **OutboxMessage.cs**: Entity representing an unpublished domain event
- **OutboxOptions.cs**: Configuration for outbox processing (batch size, intervals)
- **OutboxProcessor.cs**: Logic for polling, processing, and marking outbox messages
- **OutboxPublisher.cs**: Publishes outbox messages to the message bus

**Pagination:**
- **PagedList{T}.cs**: Generic container with items, page number, total count, and page size
- **PaginationExtensions.cs**: Extension methods to convert IQueryable to PagedList
- **PaginationRequest.cs**: DTO for page number and page size parameters

**Persistence:**
- **OutboxInterceptor.cs**: EF Core SaveChangesInterceptor that captures domain events and saves them to the outbox table

**Result:**
- **Error.cs**: Represents an error with code, message, and type
- **ErrorType.cs**: Enum for error types (Validation, NotFound, Conflict, Unauthorized, etc.)
- **Result.cs**: Non-generic result indicating success or failure
- **Result{T}.cs**: Generic result containing a value on success or error on failure

**ScheduledJobs:**
- **IScheduledJobHandler.cs**: Interface for scheduled job handlers (Execute method)
- **IScheduledJobRepository.cs**: Repository for persisting scheduled job metadata
- **ScheduledJob.cs**: Entity representing a scheduled job with name, schedule (cron), and status
- **ScheduledJobOptions.cs**: Configuration for scheduled job processing
- **ScheduledJobProcessor.cs**: Logic for executing scheduled jobs based on schedule

**Validation:**
- **ValidationBehavior.cs**: MediatR pipeline behavior that validates commands/queries using FluentValidation

---

## GraphQL API (NEW)

WorkHub provides a GraphQL API alongside REST APIs for flexible data querying.

### Architecture Compliance

The GraphQL implementation follows **Clean Architecture** principles:

| Requirement | Implementation | Status |
|-------------|---------------|--------|
| Types use DTOs | TaskType uses TaskListItemDto | ✅ |
| Queries via Mediator | All queries go through IMediator | ✅ |
| Mutations via Mediator | All mutations go through IMediator | ✅ |
| DataLoaders for N+1 | UsersDataLoader, TeamsDataLoader, MeetingsDataLoader | ✅ |
| No Domain Exposure | GraphQL types never expose domain entities | ✅ |

### GraphQL Schema

```graphql
type Query {
  # Tasks
  getTasks(...): PagedTasksResult
  getMyTasks(...): PagedTasksResult
  searchTasks(...): SearchTasksResult
  
  # Users
  getUser(id: ID!): User
  getMe: User
  
  # Teams
  getTeam(id: ID!): Team
  
  # Meetings
  getMeeting(id: ID!): Meeting
  getUpcomingMeetings(organizationId: ID!, days: Int): [UpcomingMeeting]
}

type Mutation {
  # Tasks
  createTask(input: CreateTaskInput!): TaskMutationResult
  
  # Users
  updateProfile(input: UpdateProfileInput!): UserMutationResult
  
  # Teams
  createTeam(input: CreateTeamInput!): TeamMutationResult
  
  # Meetings
  createMeeting(input: CreateMeetingInput!): MeetingMutationResult
}

type Subscription {
  # Tasks
  onTaskUpdated(taskId: ID!): TaskUpdatedEvent
  onTaskCreated(organizationId: ID!): TaskCreatedEvent
  onTaskStatusChanged(taskId: ID!): TaskStatusChangedEvent
  
  # Meetings
  onMeetingReminder(userId: ID!): MeetingReminderEvent
  onMeetingStatusChanged(meetingId: ID!): MeetingStatusChangedEvent
  onMeetingCreated(organizationId: ID!): MeetingCreatedEvent
  
  # General
  onNotificationReceived(userId: ID!): NotificationReceivedEvent
  onChatMessage(roomId: ID!): ChatMessageEvent
  onUserPresenceChanged: UserPresenceEvent
}
```

### GraphQL Files

| File | Purpose |
|------|---------|
| `Query.cs` | Root query type with all read operations (Tasks, Users, Teams, Meetings) |
| `Mutation.cs` | Root mutation type with all write operations (Create, Update) |
| `Subscription.cs` | Real-time subscription definitions (9 subscriptions) |
| `GraphQLEventPublisher.cs` | Implements IRealtimeEventPublisher for Presentation |
| `TaskType.cs` | GraphQL type using TaskListItemDto |
| `UserType.cs` | GraphQL type using UserProfileDto |
| `TeamType.cs` | GraphQL type using TeamDetailsDto |
| `MeetingType.cs` | GraphQL type with nested types (Attendee, Agenda, ActionItem) |
| `OrganizationType.cs` | GraphQL type with members and statistics |
| `UsersDataLoader.cs` | Batch loads users (prevents N+1) |
| `TeamsDataLoader.cs` | Batch loads teams (prevents N+1) |
| `TasksDataLoader.cs` | Batch loads tasks (prevents N+1) |
| `MeetingsDataLoader.cs` | Batch loads meetings (prevents N+1) |
| `OrganizationsDataLoader.cs` | Batch loads organizations (prevents N+1) |

**Implemented GraphQL Operations:**

| Category | Queries | Mutations | Subscriptions |
|----------|---------|-----------|---------------|
| **Tasks** | getTasks, getMyTasks, searchTasks | createTask | onTaskUpdated, onTaskCreated, onTaskStatusChanged |
| **Users** | getUser, getMe | updateProfile | - |
| **Teams** | getTeam | createTeam | - |
| **Meetings** | getMeeting, getUpcomingMeetings | createMeeting | onMeetingReminder, onMeetingStatusChanged, onMeetingCreated |
| **Notifications** | - | - | onNotificationReceived |
| **Chat** | - | - | onChatMessage, onUserPresenceChanged |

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
├── Errors/                                # Centralized error definitions (NEW)
│   ├── DomainErrors.cs                    # Domain-specific errors
│   └── ValidationErrors.cs                # Validation error codes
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
├── BackgroundJobs/
│   └── JobSchedulingService.cs            # Background job scheduling (Hangfire, Quartz)
├── Caching/
│   ├── ICacheService.cs                   # Cache service interface
│   ├── RedisCacheService.cs               # Redis cache implementation
│   ├── InMemoryCacheService.cs            # In-memory cache implementation (NEW)
│   ├── ICacheInvalidationService.cs       # Cache invalidation interface
│   ├── CacheInvalidationService.cs        # Cache invalidation implementation
│   ├── CacheInvalidationKeys.cs           # Bulk invalidation key helpers
│   ├── CacheInvalidationPubSub.cs         # Redis Pub/Sub for cache invalidation (NEW)
│   ├── CacheWarmupHostedService.cs        # Cache warmup on startup (NEW)
│   ├── ITaggedCacheService.cs             # Tagged cache service interface
│   ├── InMemoryTaggedCacheService.cs      # In-memory tagged cache (NEW)
│   ├── RedisTaggedCacheService.cs         # Redis tagged cache implementation
│   └── NoOpCacheInvalidationPublisher.cs  # No-op publisher for non-Redis (NEW)
├── Configuration/                         # Application configuration (NEW)
│   └── ApplicationSettings.cs             # Strongly-typed settings
├── Decorators/
│   └── CachedQueryDecorator.cs            # Automatic query result caching
├── Email/
│   ├── IEmailService.cs                   # Email service interface
│   ├── SmtpEmailService.cs                # SMTP email implementation
│   ├── SendGridEmailService.cs            # SendGrid email implementation (NEW)
│   ├── ITemplatedEmailService.cs          # Templated email interface (NEW)
│   ├── EmailTemplateService.cs            # Email template rendering
│   ├── EmailTemplates.cs                  # Email template definitions (NEW)
│   ├── EmailMessage.cs                    # Email message DTO
│   ├── EmailSettings.cs                   # Email configuration
│   └── Templates/                         # Email templates (NEW)
│       ├── PasswordResetEmailTemplate.cs  # Password reset email template
│       ├── PasswordResetSuccessEmailTemplate.cs # Password reset success template
│       └── TemplateDataModels.cs          # Template data models
├── EventHandlers/                         # Domain event handlers (NEW)
│   ├── PasswordResetTokenGeneratedDomainEventHandler.cs # Sends password reset email
│   └── PasswordResetCompletedDomainEventHandler.cs      # Sends password reset confirmation
├── Messaging/
│   ├── RabbitMqMessageBus.cs              # RabbitMQ message bus implementation
│   ├── RabbitMqConsumerService.cs         # RabbitMQ consumer background service
│   ├── RabbitMqDomainEventPublisher.cs    # Domain event publisher to RabbitMQ (NEW)
│   ├── RabbitMqOptions.cs                 # RabbitMQ configuration options
│   ├── Events/
│   │   ├── NotificationEvents.cs          # Integration events for notifications
│   │   └── EmailEvents.cs                 # Integration events for emails
│   └── Consumers/
│       ├── NotificationConsumers.cs       # Notification event consumers
│       └── EmailConsumers.cs              # Email event consumers
├── Observability/
│   └── MetricsService.cs                  # Application metrics collection (Prometheus, AppInsights)
├── Persistence/
│   ├── ConnectionRouter.cs                # Database read/write connection routing
│   ├── IdempotencyStore.cs                # Idempotency store implementation
│   ├── IReadWriteDbContext.cs             # Interface for read/write DbContext
│   ├── ReadWriteDbContextBase.cs          # Base class for read/write DbContext
│   ├── ReadReplicaOptions.cs              # Read replica configuration options
│   └── Repositories/
│       ├── OutboxRepository.cs            # Outbox repository implementation
│       └── ScheduledJobRepository.cs      # Scheduled job repository implementation
├── RateLimiting/
│   ├── IDistributedRateLimiter.cs         # Distributed rate limiter interface
│   ├── RedisRateLimiter.cs                # Redis-based rate limiter
│   ├── DistributedRateLimitOptions.cs     # Rate limit configuration
│   └── RateLimitResult.cs                 # Rate limit check result
├── Realtime/                              # Real-time infrastructure (NEW)
│   ├── IConnectionTracker.cs              # Interface for tracking user connections
│   ├── INotificationPushService.cs        # Interface for pushing notifications
│   ├── NotificationData.cs                # Notification data DTO
│   ├── RedisConnectionTracker.cs          # Tracks connected users via Redis
│   └── RedisNotificationPushService.cs    # Redis Pub/Sub notification push
├── Search/
│   ├── SearchService.cs                   # Full-text search service (basic)
│   ├── ElasticSearchService.cs            # Elasticsearch implementation
│   └── ElasticSearchOptions.cs            # Elasticsearch configuration
├── Security/
│   └── TokenBlacklistService.cs           # JWT token blacklisting
├── Services/
│   └── CurrentUserService.cs              # Current user from HTTP context
└── InfrastructureModule.cs                # DI registration for infrastructure
```

**Purpose of Files:**

**Analytics:**
- **AnalyticsService.cs**: Tracks user actions, page views, and custom events (Application Insights, Google Analytics, etc.)

**BackgroundJobs:**
- **JobSchedulingService.cs**: Schedules background jobs using Hangfire or Quartz.NET (recurring jobs, delayed jobs)

**Caching:**
- **ICacheService.cs**: Interface for basic cache operations (Get, Set, Remove)
- **RedisCacheService.cs**: Redis cache implementation with serialization/deserialization
- **ICacheInvalidationService.cs**: Interface for cache invalidation strategies
- **CacheInvalidationService.cs**: Implements cache invalidation by key patterns, tags, or events
- **CacheInvalidationKeys.cs**: Helper class for generating cache invalidation key patterns
- **ITaggedCacheService.cs**: Interface for tagged caching (invalidate by tag)
- **RedisTaggedCacheService.cs**: Redis implementation supporting tag-based invalidation

**Decorators:**
- **CachedQueryDecorator.cs**: MediatR pipeline behavior that caches query results (for queries implementing ICachedQuery)

**Email:**
- **IEmailService.cs**: Interface for sending emails
- **SmtpEmailService.cs**: SMTP email sender (supports SendGrid, Mailgun, etc.)
- **EmailTemplateService.cs**: Renders email templates using Razor or Handlebars
- **EmailMessage.cs**: DTO containing To, From, Subject, Body, Attachments
- **EmailSettings.cs**: Configuration for SMTP server, port, credentials

**Messaging:**
- **RabbitMqMessageBus.cs**: Publishes integration events to RabbitMQ exchanges
- **RabbitMqConsumerService.cs**: Background service that consumes messages from RabbitMQ queues
- **RabbitMqOptions.cs**: Configuration for RabbitMQ connection, exchanges, queues
- **NotificationEvents.cs**: Integration events for cross-module notification triggers
- **EmailEvents.cs**: Integration events for email sending requests
- **NotificationConsumers.cs**: Handlers for notification integration events
- **EmailConsumers.cs**: Handlers for email integration events

**Observability:**
- **MetricsService.cs**: Collects custom metrics (request count, latency, business metrics) for Prometheus, App Insights

**Persistence:**
- **ConnectionRouter.cs**: Routes queries to read replicas and commands to primary database
- **IdempotencyStore.cs**: Stores processed message IDs in database to prevent duplicate processing
- **IReadWriteDbContext.cs**: Interface for DbContext supporting read/write separation
- **ReadWriteDbContextBase.cs**: Base DbContext with connection routing logic
- **ReadReplicaOptions.cs**: Configuration for read replica connection strings
- **OutboxRepository.cs**: Persists and retrieves outbox messages
- **ScheduledJobRepository.cs**: Persists and retrieves scheduled job metadata

**RateLimiting:**
- **IDistributedRateLimiter.cs**: Interface for distributed rate limiting
- **RedisRateLimiter.cs**: Redis-based rate limiter using sliding window algorithm
- **DistributedRateLimitOptions.cs**: Configuration for rate limits (requests per window)
- **RateLimitResult.cs**: Result indicating if request is allowed and retry-after time

**Search:**
- **SearchService.cs**: Basic full-text search using database LIKE queries
- **ElasticSearchService.cs**: Advanced search using Elasticsearch (indexing, querying, aggregations)
- **ElasticSearchOptions.cs**: Configuration for Elasticsearch cluster, index names

**Security:**
- **TokenBlacklistService.cs**: Stores revoked JWT tokens in Redis to prevent reuse

**Services:**
- **CurrentUserService.cs**: Extracts current user ID, roles, permissions from HttpContext claims

**InfrastructureModule.cs:**
- Registers all infrastructure services in DI container (called from Program.cs)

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

**Note:** WorkHub uses both **Vertical Slice Architecture** and **Layered Architecture** depending on module complexity. See [Architecture Decisions](DECISIONS.md) for details.

#### Domain Layer (`*.Domain`)
```
{ModuleName}.Domain/
├── Aggregates/                    # Aggregate root entities
│   ├── {Entity}.cs                # Aggregate root with business logic
│   └── {Entity}Id.cs              # Strongly-typed ID (optional)
├── Entities/                      # Child entities (owned by aggregates)
│   └── {ChildEntity}.cs
├── ValueObjects/                  # Immutable value objects
│   └── {ValueObject}.cs
├── Events/                        # Domain events
│   └── {Entity}{Action}DomainEvent.cs
└── Repositories/                  # Repository interfaces
    └── I{Entity}Repository.cs
```

**Purpose of Files:**
- **{Entity}.cs**: Aggregate root containing business rules, invariants, and domain logic
- **{Entity}Id.cs**: Strongly-typed ID (e.g., TaskId) to prevent primitive obsession
- **{ChildEntity}.cs**: Entity owned by aggregate (e.g., TaskComment owned by Task)
- **{ValueObject}.cs**: Immutable value object (e.g., TaskTitle, Email, Address)
- **{Entity}{Action}DomainEvent.cs**: Domain event raised when business rule is triggered
- **I{Entity}Repository.cs**: Repository interface for aggregate persistence (implementation in Infrastructure)

#### Application Layer (`*.Application`)
```
{ModuleName}.Application/
├── Commands/{UseCase}/            # Write operations (Vertical Slice)
│   ├── {UseCase}Command.cs
│   ├── {UseCase}CommandHandler.cs
│   └── {UseCase}CommandValidator.cs
├── Queries/{UseCase}/             # Read operations (Vertical Slice)
│   ├── {UseCase}Query.cs
│   ├── {UseCase}QueryHandler.cs
│   └── {UseCase}Dto.cs
├── Events/                        # Domain event handlers (optional)
│   └── {Event}Handler.cs
├── Services/                      # Application services (optional)
│   ├── I{Service}.cs
│   └── {Service}.cs
├── ReadStores/                    # Read model interfaces
│   └── I{Module}ReadStore.cs
└── {ModuleName}ApplicationMarker.cs

# OR (Layered Architecture - for simple modules)

{ModuleName}.Application/
├── Commands/
│   └── {Command}.cs               # All commands in one folder
├── Queries/
│   └── {Query}.cs                 # All queries in one folder
├── Handlers/
│   ├── {CommandHandler}.cs        # All command handlers
│   └── {QueryHandler}.cs          # All query handlers
├── DTOs/                          # Shared DTOs across all use cases
│   └── {Dto}.cs
├── Validators/                    # Validators (optional)
│   └── {CommandValidator}.cs
└── {ModuleName}ApplicationMarker.cs
```

**Purpose of Files:**
- **{UseCase}Command.cs**: Represents a write operation (Create, Update, Delete, etc.)
- **{UseCase}CommandHandler.cs**: Contains business logic for processing the command
- **{UseCase}CommandValidator.cs**: FluentValidation rules for the command
- **{UseCase}Query.cs**: Represents a read operation (Get, List, Search, etc.)
- **{UseCase}QueryHandler.cs**: Retrieves data from read store or repository
- **{UseCase}Dto.cs**: Data Transfer Object for query results
- **{Event}Handler.cs**: Handles domain events from other modules
- **I{Service}.cs / {Service}.cs**: Application services for complex orchestration
- **I{Module}ReadStore.cs**: Interface for optimized read queries (separate from write repository)
- **{ModuleName}ApplicationMarker.cs**: Empty marker class for assembly scanning (MediatR, AutoMapper, etc.)

#### Infrastructure Layer (`*.Infrastructure`)
```
{ModuleName}.Infrastructure/
├── EF/
│   ├── {ModuleName}DbContext.cs
│   └── {ModuleName}DbContextFactory.cs
├── Configurations/                # EF entity configurations
│   ├── {Entity}Configuration.cs
│   └── {ChildEntity}Configuration.cs
├── Migrations/                    # Database migrations
│   ├── {Timestamp}_{MigrationName}.cs
│   ├── {Timestamp}_{MigrationName}.Designer.cs
│   └── {ModuleName}DbContextModelSnapshot.cs
├── Repositories/                  # Repository implementations
│   └── {Entity}Repository.cs
└── ReadStores/                    # Read store implementations
    └── {Module}ReadStore.cs
```

**Purpose of Files:**
- **{ModuleName}DbContext.cs**: EF Core DbContext with DbSets and configuration
- **{ModuleName}DbContextFactory.cs**: Design-time factory for EF Core tools (migrations, scaffolding)
- **{Entity}Configuration.cs**: Fluent API configuration for entity mapping (table name, columns, relationships)
- **{Timestamp}_{MigrationName}.cs**: EF Core migration (Up/Down methods)
- **{Entity}Repository.cs**: Implements domain repository interface (uses DbContext)
- **{Module}ReadStore.cs**: Optimized read queries using Dapper or raw SQL (bypasses EF tracking)

#### API Layer (`*.API`)
```
{ModuleName}.API/
├── Controllers/                   # API controllers
│   └── {Module}Controller.cs
├── Requests/                      # API request DTOs
│   └── {Action}Request.cs
├── EventHandlers/                 # Integration event handlers (optional)
│   └── {Event}Handler.cs
├── Hubs/                          # SignalR hubs (optional - for real-time modules)
│   └── {Module}Hub.cs
└── {ModuleName}Module.cs          # DI registration
```

**Purpose of Files:**
- **{Module}Controller.cs**: MVC controller with API endpoints (maps HTTP requests to commands/queries)
- **{Action}Request.cs**: Request DTO for API endpoints (different from command/query - API layer concern)
- **{Event}Handler.cs**: Handles integration events from message bus
- **{Module}Hub.cs**: SignalR hub for real-time communication (e.g., ChatHub, NotificationsHub)
- **{ModuleName}Module.cs**: Registers module services in DI container (called from Program.cs)

---

### Complete Module Listing

| Module | Purpose | Key Features | Architecture | Use Cases |
|--------|---------|--------------|--------------|-----------|
| **Auth** | Authentication & authorization | JWT tokens, login, register, password reset, email verification, refresh tokens | Vertical Slice | 8 commands |
| **Users** | User profile management | Profile CRUD, activation, suspension, preferences | Vertical Slice | 6 commands + 5 queries |
| **Organization** | Organization management | Create org, members, roles, ownership transfer, multi-tenancy | Vertical Slice | 6 commands + 5 queries |
| **Teams** | Team management | Teams within orgs, members, leads, archive/unarchive | Vertical Slice | 7 commands + 5 queries |
| **Tasks** | Task management | Tasks, comments, checklists, reminders, status, attachments | Vertical Slice | 17 commands + 8 queries |
| **Meetings** | Meeting scheduling | Meetings, attendees, agenda, minutes, responses, reschedule | Vertical Slice | 12 commands + 6 queries |
| **Calendar** | Calendar events | Events, availability, conflicts, smart suggestions, leave tracking | Vertical Slice | 7 commands + 6 queries |
| **Chat** | Real-time messaging | Rooms, messages, reactions, member management, **user presence** (SignalR) | Vertical Slice | 13 commands + 4 queries |
| **Notifications** | Push notifications | Alerts, read status, preferences, **SSE streaming**, 15 event handlers (SignalR) | Vertical Slice | 6 commands + 4 queries |
| **FileStorage** | File management | Upload, download, metadata, access control, sharing | Layered | 4 commands + 5 queries |
| **AuditLog** | Audit trail | Activity logging, compliance, search, export | Layered | 1 command + 4 queries |

---

### Detailed Module Breakdown

#### Tasks Module (Vertical Slice - Complex)

**Application Layer:**
```
Tasks.Application/
├── Commands/
│   ├── CreateTask/
│   ├── UpdateTask/
│   ├── AssignTask/
│   ├── UnassignTask/
│   ├── CompleteTask/
│   ├── CancelTask/
│   ├── ChangeTaskStatus/
│   ├── DuplicateTask/
│   ├── AddComment/
│   ├── UpdateComment/
│   ├── DeleteComment/
│   ├── AddChecklistItem/
│   ├── ToggleChecklistItem/
│   ├── DeleteChecklistItem/
│   ├── SetReminder/
│   ├── RemoveReminder/
│   └── AddTaskAttachment/
├── Queries/
│   ├── GetTaskDetails/
│   ├── ListTasks/
│   ├── SearchTasks/
│   ├── GetTaskComments/
│   ├── GetTaskHistory/
│   ├── GetOverdueTasks/
│   ├── GetTaskStatistics/
│   └── GetTaskAttachments/
├── ReadStores/
│   └── ITasksReadStore.cs
└── TasksApplicationMarker.cs
```

**Domain Layer:**
```
Tasks.Domain/
├── Aggregates/
│   ├── Task.cs                    # Rich domain model with business rules
│   └── TaskId.cs                  # Strongly-typed ID
├── Entities/
│   ├── TaskComment.cs             # Child entity
│   └── ChecklistItem.cs           # Child entity
├── ValueObjects/
│   └── TaskTitle.cs               # Value object with validation
├── Events/
│   ├── TaskCreatedDomainEvent.cs
│   ├── TaskAssignedDomainEvent.cs
│   ├── TaskUnassignedDomainEvent.cs
│   ├── TaskCompletedDomainEvent.cs
│   ├── TaskCancelledDomainEvent.cs
│   ├── TaskStatusChangedDomainEvent.cs
│   ├── TaskUpdatedDomainEvent.cs
│   ├── TaskCommentAddedDomainEvent.cs
│   ├── TaskCommentUpdatedDomainEvent.cs
│   ├── TaskCommentDeletedDomainEvent.cs
│   ├── ChecklistItemAddedDomainEvent.cs
│   ├── ChecklistItemToggledDomainEvent.cs
│   ├── ChecklistItemDeletedDomainEvent.cs
│   ├── ReminderSetDomainEvent.cs
│   ├── ReminderRemovedDomainEvent.cs
│   └── TaskAttachmentAddedDomainEvent.cs
└── Repositories/
    └── ITaskRepository.cs
```

**Infrastructure Layer:**
```
Tasks.Infrastructure/
├── EF/
│   ├── TasksDbContext.cs
│   └── TasksDbContextFactory.cs
├── Configurations/
│   ├── TaskConfiguration.cs
│   ├── TaskCommentConfiguration.cs
│   └── ChecklistItemConfiguration.cs
├── Migrations/
│   ├── 20260125160749_InitialMigration.cs
│   ├── 20260125160749_InitialMigration.Designer.cs
│   └── TasksDbContextModelSnapshot.cs
├── Repositories/
│   └── TaskRepository.cs
└── ReadStores/
    └── TasksReadStore.cs
```

**API Layer:**
```
Tasks.API/
├── Controllers/
│   └── TasksController.cs
├── Requests/
│   ├── CreateTaskRequest.cs
│   ├── UpdateTaskRequest.cs
│   ├── AssignTaskRequest.cs
│   ├── ChangeTaskStatusRequest.cs
│   ├── AddCommentRequest.cs
│   ├── UpdateCommentRequest.cs
│   ├── AddChecklistItemRequest.cs
│   ├── SetReminderRequest.cs
│   └── AddTaskAttachmentRequest.cs
└── TasksModule.cs
```

---

#### Chat Module (Vertical Slice - Complex with SignalR)

**API Layer:**
```
Chat.API/
├── Controllers/
│   ├── ChatController.cs
│   └── UserPresenceController.cs          # User online status endpoints (NEW)
├── Requests/
│   ├── AddRoomMemberRequest.cs
│   ├── ChangeMemberRoleRequest.cs
│   ├── CreateRoomRequest.cs
│   ├── EditMessageRequest.cs
│   ├── MarkAsReadRequest.cs
│   ├── ReactToMessageRequest.cs
│   ├── SendMessageRequest.cs
│   ├── TransferCreatorRequest.cs
│   └── UpdateRoomRequest.cs
├── Hubs/
│   └── ChatHub.cs                     # SignalR hub for real-time messaging
├── EventHandlers/
│   ├── MemberLeftRoomEventHandler.cs
│   ├── MessagesReadEventHandler.cs
│   ├── RoomMemberAddedEventHandler.cs
│   └── RoomMemberRemovedEventHandler.cs
└── ChatModule.cs
```

**Application Layer:**
```
Chat.Application/
├── Commands/
│   ├── CreateRoom/
│   ├── UpdateRoom/
│   ├── AddRoomMember/
│   ├── RemoveRoomMember/
│   ├── ChangeMemberRole/
│   ├── TransferRoomCreator/
│   ├── LeaveRoom/
│   ├── SendMessage/
│   ├── EditMessage/
│   ├── DeleteMessage/
│   ├── ReactToMessage/
│   └── MarkAsRead/
├── Queries/
│   ├── GetRooms/
│   ├── GetRoomMembers/
│   ├── GetHistory/
│   └── SearchMessages/
└── ChatApplicationMarker.cs
```

**Domain Layer:**
```
Chat.Domain/
├── Aggregates/
│   ├── ChatIds.cs                     # Chat-related strongly-typed IDs
│   ├── ChatRoom.cs                    # Chat room aggregate
│   └── Message.cs                     # Message aggregate
├── Entities/
│   ├── MessageReaction.cs             # Message reaction entity
│   └── RoomMember.cs                  # Room member entity
├── Events/
│   └── ChatDomainEvents.cs            # All chat domain events
├── Repositories/
│   └── IChatRepositories.cs           # Chat repository interfaces
└── ValueObjects/
    └── MessageContent.cs              # Message content value object
```

**Infrastructure Layer:**
```
Chat.Infrastructure/
├── Configurations/
│   ├── ChatRoomConfiguration.cs
│   ├── MessageConfiguration.cs
│   ├── MessageReactionConfiguration.cs
│   └── RoomMemberConfiguration.cs
├── EF/
│   ├── ChatDbContext.cs
│   └── ChatDbContextFactory.cs
├── Migrations/
│   ├── 20260125154652_InitialMigration.cs
│   └── ChatDbContextModelSnapshot.cs
└── Repositories/
    └── ChatRepositories.cs
```

---

#### AuditLog Module (Layered - Simple)

**API Layer:**
```
AuditLog.API/
├── Controllers/
│   └── AuditLogController.cs
├── Requests/
│   └── LogActionRequest.cs
└── AuditLogModule.cs
```

**Application Layer:**
```
AuditLog.Application/
├── Commands/
│   └── LogActionCommand.cs        # Single command for logging
├── Queries/
│   ├── SearchAuditLogsQuery.cs
│   ├── GetEntityAuditQuery.cs
│   ├── GetUserActivityQuery.cs
│   └── ExportAuditLogs/           # Vertical slice for complex export
│       ├── ExportAuditLogsQuery.cs
│       └── ExportAuditLogsQueryHandler.cs
├── Handlers/
│   ├── LogActionCommandHandler.cs
│   ├── SearchAuditLogsQueryHandler.cs
│   ├── GetEntityAuditQueryHandler.cs
│   └── GetUserActivityQueryHandler.cs
├── Validators/
│   └── LogActionCommandValidator.cs
├── DTOs/
│   └── AuditLogDto.cs             # Shared DTO across all queries
├── Events/
│   └── DomainEventAuditHandler.cs # Subscribes to all domain events
└── AuditLogApplicationMarker.cs
```

**Domain Layer:**
```
AuditLog.Domain/
├── Aggregates/
│   ├── AuditLogEntry.cs               # Audit log entry aggregate
│   └── AuditLogId.cs                  # Strongly-typed ID
└── Repositories/
    └── IAuditLogRepository.cs
```

**Infrastructure Layer:**
```
AuditLog.Infrastructure/
├── Configurations/
│   └── AuditLogConfiguration.cs
├── EF/
│   ├── AuditLogDbContext.cs
│   └── AuditLogDbContextFactory.cs
├── Migrations/
│   ├── 20260125154719_InitialMigration.cs
│   └── AuditLogDbContextModelSnapshot.cs
└── Repositories/
    └── AuditLogRepository.cs
```

**Why Layered:** Simple module with shared DTOs, minimal business logic, utility purpose.

---

#### Meetings Module (Vertical Slice - Complex)

**API Layer:**
```
Meetings.API/
├── Controllers/
│   └── MeetingsController.cs
├── Requests/
│   ├── AddAgendaItemRequest.cs
│   ├── AddAttendeeRequest.cs
│   ├── AddMeetingNotesRequest.cs
│   ├── AddMinutesActionItemDto.cs
│   ├── AddMinutesRequest.cs
│   ├── CancelMeetingRequest.cs
│   ├── CreateMeetingRequest.cs
│   ├── RescheduleMeetingRequest.cs
│   ├── RespondToMeetingRequest.cs
│   ├── UpdateAgendaItemRequest.cs
│   └── UpdateMinutesRequest.cs
└── MeetingsModule.cs
```

**Application Layer:**
```
Meetings.Application/
├── Commands/
│   ├── AddAgendaItem/
│   ├── AddAttendee/
│   ├── AddMeetingNotes/
│   ├── AddMinutes/
│   ├── CancelMeeting/
│   ├── CreateMeeting/
│   ├── DeleteAgendaItem/
│   ├── EndMeeting/
│   ├── RemoveAttendee/
│   ├── RescheduleMeeting/
│   ├── RespondToMeeting/
│   ├── StartMeeting/
│   ├── UpdateAgendaItem/
│   └── UpdateMinutes/
├── Queries/
│   ├── GetMeetingDetails/
│   ├── ListMeetings/
│   ├── SearchMeetings/
│   ├── GetUpcomingMeetings/
│   ├── GetMeetingAgenda/
│   └── GetMeetingAttendees/
├── ReadStores/
│   └── IMeetingReadStore.cs
└── MeetingsApplicationMarker.cs
```

**Domain Layer:**
```
Meetings.Domain/
├── Aggregates/
│   ├── Meeting.cs                     # Meeting aggregate root
│   └── MeetingId.cs                   # Strongly-typed ID
├── Entities/
│   ├── ActionItem.cs                  # Action item entity
│   ├── AgendaItem.cs                  # Agenda item entity
│   └── MeetingAttendee.cs             # Attendee entity
├── Events/
│   ├── AttendeeRespondedToMeetingDomainEvent.cs
│   ├── MeetingCreatedDomainEvent.cs
│   └── MeetingDomainEvents.cs         # Other meeting events
├── Repositories/
│   └── IMeetingRepository.cs
└── ValueObjects/
    └── MeetingTitle.cs                # Value object with validation
```

**Infrastructure Layer:**
```
Meetings.Infrastructure/
├── Configurations/
│   ├── ActionItemConfiguration.cs
│   ├── AgendaItemConfiguration.cs
│   ├── MeetingAttendeeConfiguration.cs
│   └── MeetingConfiguration.cs
├── EF/
│   ├── MeetingsDbContext.cs
│   └── MeetingsDbContextFactory.cs
├── Migrations/
│   ├── 20260125154643_InitialMigration.cs
│   └── MeetingsDbContextModelSnapshot.cs
├── ReadStores/
│   └── MeetingReadStore.cs
└── Repositories/
    └── MeetingRepository.cs
```

---

#### Notifications Module (Vertical Slice with Event Handlers)

**API Layer:**
```
Notifications.API/
├── Controllers/
│   ├── NotificationsController.cs
│   └── NotificationStreamController.cs    # SSE notification stream (NEW)
├── Requests/
│   ├── SendNotificationRequest.cs
│   └── UpdateNotificationSettingsRequest.cs
├── Hubs/
│   └── NotificationsHub.cs            # SignalR hub for real-time notifications
└── NotificationsModule.cs
```

**Application Layer:**
```
Notifications.Application/
├── Commands/
│   ├── SendNotification/
│   ├── MarkAsRead/
│   ├── MarkAllAsRead/
│   ├── DeleteNotification/
│   ├── ClearOldNotifications/
│   └── UpdateNotificationSettings/
├── Queries/
│   ├── GetNotifications/
│   ├── GetUnreadCount/
│   ├── GetNotificationStatistics/
│   └── GetNotificationSettings/
├── Events/                        # Subscribes to domain events from other modules
│   ├── UserRegisteredNotificationHandler.cs
│   ├── UserProfileUpdatedNotificationHandler.cs
│   ├── OrganizationCreatedNotificationHandler.cs
│   ├── TeamCreatedNotificationHandler.cs
│   ├── TeamMemberAddedNotificationHandler.cs
│   ├── MemberAddedNotificationHandler.cs
│   ├── TaskCreatedNotificationHandler.cs
│   ├── TaskAssignedNotificationHandler.cs
│   ├── TaskCompletedNotificationHandler.cs
│   ├── MeetingCreatedNotificationHandler.cs
│   ├── MeetingUpdatedNotificationHandler.cs
│   ├── CalendarEventCreatedNotificationHandler.cs
│   ├── CalendarEventUpdatedNotificationHandler.cs
│   ├── MessageSentNotificationHandler.cs
│   └── FileUploadedNotificationHandler.cs
└── NotificationsApplicationMarker.cs
```

**Domain Layer:**
```
Notifications.Domain/
├── Aggregates/
│   ├── Notification.cs                # Notification aggregate
│   └── NotificationId.cs              # Strongly-typed ID
├── Events/
│   └── NotificationDomainEvents.cs    # Notification domain events
└── Repositories/
    └── INotificationRepository.cs
```

**Infrastructure Layer:**
```
Notifications.Infrastructure/
├── Configurations/
│   └── NotificationConfiguration.cs
├── EF/
│   ├── NotificationsDbContext.cs
│   └── NotificationsDbContextFactory.cs
├── Migrations/
│   ├── 20260125154700_InitialMigration.cs
│   └── NotificationsDbContextModelSnapshot.cs
└── Repositories/
    └── NotificationRepository.cs
```

---

#### Auth Module (Vertical Slice)

**API Layer:**
```
Auth.API/
├── Controllers/
│   └── AuthController.cs              # Login, Register, Logout, RefreshToken, etc.
└── AuthModule.cs                      # DI registration
```

**Application Layer:**
```
Auth.Application/
├── Commands/
│   ├── Register/
│   ├── Login/
│   ├── Logout/
│   ├── RefreshToken/
│   ├── VerifyEmail/
│   ├── ForgotPassword/
│   ├── ResetPassword/
│   └── ChangePassword/
├── Services/
│   └── IJwtTokenGenerator.cs          # JWT generation interface
└── AuthApplicationMarker.cs
```

**Domain Layer:**
```
Auth.Domain/
├── Aggregates/
│   └── RefreshToken.cs                # Refresh token aggregate
├── Events/
│   ├── EmailVerifiedDomainEvent.cs
│   ├── PasswordChangedDomainEvent.cs
│   ├── PasswordResetDomainEvent.cs
│   ├── PasswordResetRequestedDomainEvent.cs
│   ├── TokenRefreshedDomainEvent.cs
│   ├── UserLoggedInDomainEvent.cs
│   ├── UserLoggedOutDomainEvent.cs
│   └── UserRegisteredDomainEvent.cs
├── Repositories/
│   └── IRefreshTokenRepository.cs
└── ValueObjects/
    ├── PasswordHash.cs
    ├── ResetToken.cs
    └── VerificationToken.cs
```

**Infrastructure Layer:**
```
Auth.Infrastructure/
├── Configurations/
│   └── RefreshTokenConfiguration.cs   # EF configuration
├── EF/
│   ├── AuthDbContext.cs
│   └── AuthDbContextFactory.cs
├── Migrations/
│   ├── 20260125154517_InitialMigration.cs
│   └── AuthDbContextModelSnapshot.cs
├── Repositories/
│   └── RefreshTokenRepository.cs
└── Services/
    ├── JwtSettings.cs                 # JWT configuration
    └── JwtTokenGenerator.cs           # JWT implementation
```

---

#### Users Module (Vertical Slice - Medium Complexity)

**API Layer:**
```
Users.API/
├── Controllers/
│   └── UsersController.cs
├── Requests/
│   ├── SuspendUserRequest.cs
│   └── UpdateUserPreferencesRequest.cs
└── UsersModule.cs
```

**Application Layer:**
```
Users.Application/
├── Commands/
│   ├── RegisterUser/              # User registration (called from Auth)
│   ├── UpdateProfile/             # Update user profile
│   ├── ActivateUser/              # Activate user account
│   ├── DeactivateUser/            # Deactivate user account
│   ├── SuspendUser/               # Suspend user (admin action)
│   └── UpdateUserPreferences/     # Update user preferences (theme, notifications)
├── Queries/
│   ├── GetUserProfile/
│   ├── GetCurrentUser/            # Get currently authenticated user
│   ├── ListUsers/
│   ├── SearchUsers/
│   ├── GetUserPreferences/
│   └── GetUserStatistics/ (planned)
├── ReadStores/
│   └── IUsersReadStore.cs
└── UsersApplicationMarker.cs
```

**Domain Layer:**
```
Users.Domain/
├── Aggregates/
│   └── User.cs                        # User aggregate with profile, status
├── Events/
│   ├── PasswordResetCompletedDomainEvent.cs
│   ├── PasswordResetTokenGeneratedDomainEvent.cs
│   ├── UserActivatedDomainEvent.cs
│   ├── UserDeactivatedDomainEvent.cs
│   ├── UserProfileUpdatedDomainEvent.cs
│   ├── UserRegisteredDomainEvent.cs
│   └── UserSuspendedDomainEvent.cs
└── Repositories/
    └── IUserRepository.cs
```

**Infrastructure Layer:**
```
Users.Infrastructure/
├── Configurations/
│   └── UserConfiguration.cs
├── EF/
│   ├── UsersDbContext.cs
│   └── UsersDbContextFactory.cs
├── Migrations/
│   ├── 20260125154524_InitialMigration.cs
│   └── UsersDbContextModelSnapshot.cs
├── ReadStores/
│   └── UsersReadStore.cs
└── Repositories/
    └── UserRepository.cs
```

**Key Features:**
- User profile management (name, bio, avatar)
- User preferences (theme, language, notification settings)
- User lifecycle (active, inactive, suspended)
- Search and list users

---

#### Organization Module (Vertical Slice - High Complexity)

**API Layer:**
```
Organization.API/
├── Controllers/
│   └── OrganizationController.cs
├── Requests/
│   ├── BulkInviteMembersRequest.cs
│   └── TransferOwnershipRequest.cs
└── OrganizationModule.cs
```

**Application Layer:**
```
Organization.Application/
├── Commands/
│   ├── CreateOrganization/
│   ├── UpdateOrganization/
│   ├── ArchiveOrganization/
│   ├── AddMember/                 # Invite member to organization
│   ├── RemoveMember/
│   ├── UpdateMemberRole/          # Change member role (Admin, Member, etc.)
│   ├── TransferOwnership/         # Transfer organization ownership
│   ├── BulkInviteMembers/         # Bulk invite via email list
│   ├── ResendInvitation/          # Resend invitation email
│   └── CancelInvitation/          # Cancel pending invitation
├── Queries/
│   ├── GetOrganizationDetails/
│   ├── ListOrganizations/
│   ├── ListMembers/
│   ├── GetPendingInvitations/
│   ├── GetOrganizationStatistics/
│   └── SearchOrganizations/ (planned)
├── ReadStores/
│   └── IOrganizationReadStore.cs
└── OrganizationApplicationMarker.cs
```

**Domain Layer:**
```
Organization.Domain/
├── Aggregates/
│   ├── Organization.cs                # Organization aggregate root
│   └── OrganizationId.cs              # Strongly-typed ID
├── Entities/
│   └── OrganizationMember.cs          # Member entity with role
├── Events/
│   ├── InvitationCancelledDomainEvent.cs
│   ├── InvitationResentDomainEvent.cs
│   ├── MemberAddedDomainEvent.cs
│   ├── MemberRemovedDomainEvent.cs
│   ├── MemberRoleUpdatedDomainEvent.cs
│   ├── OrganizationArchivedDomainEvent.cs
│   ├── OrganizationCreatedDomainEvent.cs
│   ├── OrganizationUpdatedDomainEvent.cs
│   └── OwnershipTransferredDomainEvent.cs
├── Repositories/
│   └── IOrganizationRepository.cs
└── ValueObjects/
    └── OrganizationName.cs            # Value object with validation
```

**Infrastructure Layer:**
```
Organization.Infrastructure/
├── Configurations/
│   ├── OrganizationConfiguration.cs
│   └── OrganizationMemberConfiguration.cs
├── EF/
│   ├── OrganizationDbContext.cs
│   └── OrganizationDbContextFactory.cs
├── Migrations/
│   ├── 20260125154612_InitialMigration.cs
│   └── OrganizationDbContextModelSnapshot.cs
├── ReadStores/
│   └── OrganizationReadStore.cs
└── Repositories/
    └── OrganizationRepository.cs
```

**Key Features:**
- Multi-tenant organization management
- Member invitation system with email notifications
- Role-based access (Owner, Admin, Member, Guest)
- Ownership transfer with validation
- Bulk member operations
- Organization statistics (member count, teams, projects)

---

#### Teams Module (Vertical Slice - High Complexity)

**API Layer:**
```
Teams.API/
├── Controllers/
│   └── TeamsController.cs
└── TeamsModule.cs
```

**Application Layer:**
```
Teams.Application/
├── Commands/
│   ├── CreateTeam/
│   ├── UpdateTeam/
│   ├── ArchiveTeam/
│   ├── UnarchiveTeam/
│   ├── AddTeamMember/
│   ├── RemoveTeamMember/
│   └── TransferLead/              # Transfer team lead role
├── Queries/
│   ├── GetTeamDetails/
│   ├── ListTeams/
│   ├── SearchTeams/
│   ├── GetTeamMembers/
│   ├── GetTeamStatistics/
│   └── GetTeamActivity/ (planned)
├── ReadStores/
│   └── ITeamsReadStore.cs
└── TeamsApplicationMarker.cs
```

**Domain Layer:**
```
Teams.Domain/
├── Aggregates/
│   ├── Team.cs                    # Team aggregate root
│   └── TeamId.cs                  # Strongly-typed ID
├── Entities/
│   └── TeamMember.cs                  # Team member entity
├── Events/
│   ├── TeamArchivedDomainEvent.cs
│   ├── TeamCreatedDomainEvent.cs
│   ├── TeamLeadTransferredDomainEvent.cs
│   ├── TeamMemberAddedDomainEvent.cs
│   ├── TeamMemberRemovedDomainEvent.cs
│   ├── TeamUnarchivedDomainEvent.cs
│   └── TeamUpdatedDomainEvent.cs
├── Repositories/
│   └── ITeamRepository.cs
└── ValueObjects/
    └── TeamName.cs                    # Value object with validation
```

**Infrastructure Layer:**
```
Teams.Infrastructure/
├── Configurations/
│   ├── TeamConfiguration.cs
│   └── TeamMemberConfiguration.cs
├── EF/
│   ├── TeamsDbContext.cs
│   └── TeamsDbContextFactory.cs
├── Migrations/
│   ├── 20260125154620_InitialMigration.cs
│   └── TeamsDbContextModelSnapshot.cs
├── ReadStores/
│   └── TeamsReadStore.cs
└── Repositories/
    └── TeamRepository.cs
```

**Key Features:**
- Team creation within organizations
- Team member management
- Team lead assignment
- Archive/unarchive teams
- Team statistics (task count, member count, completion rate)
- Search teams by name, description

---

#### Calendar Module (Vertical Slice - High Complexity)

**API Layer:**
```
Calendar.API/
├── Controllers/
│   └── CalendarController.cs
├── Requests/
│   ├── AddAttendeeRequest.cs
│   ├── CreateEventRequest.cs
│   ├── MarkLeaveRequest.cs
│   ├── RespondToEventRequest.cs
│   └── UpdateEventRequest.cs
└── CalendarModule.cs
```

**Application Layer:**
```
Calendar.Application/
├── Commands/
│   ├── CreateEvent/
│   ├── UpdateEvent/
│   ├── DeleteEvent/
│   ├── AddAttendee/
│   ├── RemoveAttendee/
│   ├── RespondToEvent/            # Accept/Decline event invitation
│   └── MarkLeave/                 # Mark leave/vacation days
├── Queries/
│   ├── GetEventDetails/
│   ├── GetCalendar/               # Get calendar view (day/week/month)
│   ├── GetAvailability/           # Check user availability
│   ├── CheckConflict/             # Check scheduling conflicts
│   ├── SuggestMeetingTimes/       # Suggest available meeting times
│   └── GetEventAttendees/
└── CalendarApplicationMarker.cs
```

**Domain Layer:**
```
Calendar.Domain/
├── Aggregates/
│   ├── CalendarEvent.cs               # Calendar event aggregate
│   └── CalendarEventId.cs             # Strongly-typed ID
├── Entities/
│   └── EventAttendee.cs               # Attendee entity with response status
├── Events/
│   ├── AttendeeAddedDomainEvent.cs
│   ├── AttendeeRemovedDomainEvent.cs
│   ├── AttendeeRespondedDomainEvent.cs
│   ├── CalendarEventCreatedDomainEvent.cs
│   ├── CalendarEventDeletedDomainEvent.cs
│   ├── CalendarEventUpdatedDomainEvent.cs
│   └── LeaveMarkedDomainEvent.cs
├── Repositories/
│   └── ICalendarEventRepository.cs
└── ValueObjects/
    ├── DateTimeRange.cs               # Value object for start/end time
    └── EventTitle.cs                  # Value object with validation
```

**Infrastructure Layer:**
```
Calendar.Infrastructure/
├── Configurations/
│   ├── CalendarEventConfiguration.cs
│   └── EventAttendeeConfiguration.cs
├── EF/
│   ├── CalendarDbContext.cs
│   └── CalendarDbContextFactory.cs
├── Migrations/
│   ├── 20260125154635_InitialMigration.cs
│   └── CalendarDbContextModelSnapshot.cs
└── Repositories/
    └── CalendarEventRepository.cs
```

**Key Features:**
- Calendar event creation (meetings, appointments)
- Event attendee management with RSVP
- Availability checking across users
- Conflict detection for scheduling
- Smart meeting time suggestions
- Leave/vacation day tracking
- Recurring events support (planned)
- Timezone support

---

#### FileStorage Module (Layered - Low Complexity)

**API Layer:**
```
FileStorage.API/
├── Controllers/
│   └── FilesController.cs
├── Requests/
│   ├── ShareFileRequest.cs
│   ├── UpdateFileMetadataRequest.cs
│   └── UploadFileRequest.cs
└── FileStorageModule.cs
```

**Application Layer:**
```
FileStorage.Application/
├── Commands/
│   ├── UploadFileCommand.cs
│   ├── DeleteFileCommand.cs
│   ├── UpdateFileMetadata/
│   └── ShareFile/
├── Queries/
│   ├── GetFileMetadataQuery.cs
│   ├── ListFilesQuery.cs
│   ├── GetFileUrl/                # Generate download URL
│   ├── GetRecentFiles/
│   └── GetFileStatistics/
├── Handlers/
│   ├── UploadFileCommandHandler.cs
│   ├── DeleteFileCommandHandler.cs
│   ├── GetFileMetadataQueryHandler.cs
│   └── ListFilesQueryHandler.cs
├── Validators/
│   ├── UploadFileCommandValidator.cs
│   └── DeleteFileCommandValidator.cs
├── DTOs/
│   └── FileMetadataDto.cs         # Shared DTO
└── FileStorageApplicationMarker.cs
```

**Domain Layer:**
```
FileStorage.Domain/
├── Aggregates/
│   ├── FileMetadata.cs                # File metadata aggregate
│   └── FileMetadataId.cs              # Strongly-typed ID
├── Events/
│   └── FileStorageDomainEvents.cs     # All file storage events
├── Repositories/
│   └── IFileMetadataRepository.cs
└── Services/
    └── IFileStorageService.cs         # Domain service for file operations
```

**Infrastructure Layer:**
```
FileStorage.Infrastructure/
├── Configurations/
│   └── FileMetadataConfiguration.cs
├── EF/
│   ├── FileStorageDbContext.cs
│   └── FileStorageDbContextFactory.cs
├── Migrations/
│   ├── 20260125154708_InitialMigration.cs
│   └── FileStorageDbContextModelSnapshot.cs
├── Repositories/
│   └── FileMetadataRepository.cs
└── Services/
    └── LocalFileStorageService.cs     # Local file system implementation
```

**Key Features:**
- File upload to cloud storage (Azure Blob, AWS S3)
- File metadata management (name, size, type, uploaded by)
- File download URL generation (with expiration)
- File access control (public, private, organization)
- File sharing with users/teams
- Recent files tracking
- File type validation and size limits

**Why Layered:** Simple CRUD operations with shared DTOs, minimal business logic, utility purpose.

---

## Module Infrastructure Comparison

This section provides a comprehensive comparison of infrastructure components across all modules.

### Database Contexts and Migrations

| Module | DbContext | Entities Configured | Migrations | Read Store |
|--------|-----------|-------------------|------------|------------|
| **Auth** | `AuthDbContext` | User, RefreshToken, VerificationToken | Yes | No |
| **Users** | `UsersDbContext` | User | Yes | `UsersReadStore` |
| **Organization** | `OrganizationDbContext` | Organization, OrganizationMember | Yes | `OrganizationReadStore` |
| **Teams** | `TeamsDbContext` | Team, TeamMember | Yes | `TeamsReadStore` |
| **Tasks** | `TasksDbContext` | Task, TaskComment, ChecklistItem | Yes | `TasksReadStore` |
| **Meetings** | `MeetingsDbContext` | Meeting, Attendee, AgendaItem, Minutes | Yes | `MeetingReadStore` |
| **Calendar** | `CalendarDbContext` | CalendarEvent, EventAttendee | Yes | No |
| **Chat** | `ChatDbContext` | ChatRoom, ChatMessage, RoomMember | Yes | No |
| **Notifications** | `NotificationsDbContext` | Notification, NotificationSettings | Yes | No |
| **FileStorage** | `FileStorageDbContext` | FileMetadata | Yes | No |
| **AuditLog** | `AuditLogDbContext` | AuditLogEntry | Yes | No |

### Module Complexity Metrics

| Module | Commands | Queries | Domain Events | Aggregates | Entities | Value Objects | Architecture |
|--------|----------|---------|---------------|------------|----------|---------------|--------------|
| **Auth** | 8 | 0 | 5+ | 1 (User) | 2 | 1 | Vertical Slice |
| **Users** | 5 | 5 | 5 | 1 (User) | 0 | 0 | Vertical Slice |
| **Organization** | 10 | 5 | 9 | 1 (Organization) | 1 | 1 | Vertical Slice |
| **Teams** | 7 | 5 | 7 | 1 (Team) | 1 | 1 | Vertical Slice |
| **Tasks** | 17 | 8 | 16 | 1 (Task) | 2 | 1 | Vertical Slice |
| **Meetings** | 14 | 6 | 12+ | 1 (Meeting) | 3+ | 0 | Vertical Slice |
| **Calendar** | 7 | 6 | 7 | 1 (CalendarEvent) | 1 | 2 | Vertical Slice |
| **Chat** | 12 | 4 | 10+ | 1 (ChatRoom) | 2 | 0 | Vertical Slice |
| **Notifications** | 6 | 4 | 15 event handlers | 1 (Notification) | 1 | 0 | Vertical Slice |
| **FileStorage** | 4 | 5 | Few | 1 (FileMetadata) | 0 | 0 | Layered |
| **AuditLog** | 1 | 4 | 1 handler | 1 (AuditLogEntry) | 0 | 0 | Layered |

### Module Dependencies and Integration Points

| Module | Depends On | Raises Events For | Consumes Events From |
|--------|------------|-------------------|----------------------|
| **Auth** | Users | Auth events | - |
| **Users** | - | User lifecycle events | Auth |
| **Organization** | Users | Organization events | Users, Teams |
| **Teams** | Organization, Users | Team events | Organization, Users |
| **Tasks** | Teams, Users | Task events | Teams, Users |
| **Meetings** | Calendar, Users, Teams | Meeting events | Calendar, Users |
| **Calendar** | Users | Calendar events | - |
| **Chat** | Users, Teams | Chat events | Users, Teams |
| **Notifications** | All modules | - | All modules (via event handlers) |
| **FileStorage** | Users, Teams, Tasks | File events | - |
| **AuditLog** | All modules | - | All modules (via domain event handler) |

### SignalR Real-Time Modules

| Module | Hub Name | Real-Time Features |
|--------|----------|-------------------|
| **Chat** | `ChatHub` | Real-time messaging, typing indicators, message reactions |
| **Notifications** | `NotificationsHub` | Real-time notification delivery, read receipts |

### Background Processing

| Module | Background Jobs | Scheduled Tasks |
|--------|----------------|-----------------|
| **Tasks** | - | Task reminders (via ReminderBackgroundService) |
| **Meetings** | - | Meeting reminders (via ReminderBackgroundService) |
| **AuditLog** | - | Old log cleanup (via CleanupBackgroundService) |
| **Auth** | - | Expired token cleanup (via CleanupBackgroundService) |
| **All Modules** | Outbox processing | - |

---

## Module File Count Summary

This table shows the **actual file count** for each module layer based on the current source code.

| Module | Domain Files | Application Files | Infrastructure Files | API Files | Total |
|--------|--------------|-------------------|---------------------|-----------|-------|
| **Auth** | 12 | 27 | 8 | 2 | **49** |
| **Users** | 8 | 32 | 8 | 4 | **52** |
| **Organization** | 12 | 32 | 8 | 3 | **55** |
| **Teams** | 10 | 36 | 8 | 2 | **56** |
| **Tasks** | 18 | 67 | 9 | 11 | **105** |
| **Meetings** | 9 | 43 | 10 | 3 | **65** |
| **Calendar** | 10 | 42 | 6 | 6 | **64** |
| **Chat** | 7 | 48 | 8 | 11 | **74** |
| **Notifications** | 4 | 37 | 6 | 4 | **51** |
| **FileStorage** | 5 | 21 | 6 | 4 | **36** |
| **AuditLog** | 3 | 13 | 6 | 3 | **25** |

**Total Source Files:** ~632 files across all modules

**Note:** File counts include source files only (excluding generated files, obj/, bin/ folders, *.Designer.cs files).

---

## Test Projects

```
tests/
├── UnitTests/                     # Fast, isolated unit tests
│   └── SampleUnitTests.cs         # Example unit test
├── IntegrationTests/              # Tests with real dependencies
│   └── SampleIntegrationTests.cs  # Example integration test
├── EndToEndTests/                 # Full system tests
│   └── SampleEndToEndTests.cs     # Example E2E test
└── PerformanceTests/              # Load and performance testing
    (Not yet implemented)
```

**Testing Strategy:**
- **Unit Tests**: Domain logic, command/query handlers (mocked dependencies)
  - Test aggregate business rules
  - Test command/query handlers with mocked repositories
  - Test value object validation
  - Fast execution (no I/O)
  
- **Integration Tests**: Repository tests with real database, API controller tests
  - Test repository implementations with real database (SQL Server/PostgreSQL)
  - Test EF Core configurations and migrations
  - Test API endpoints with TestServer
  - Test message bus integrations
  
- **E2E Tests**: Full workflow tests simulating real user scenarios
  - Test complete user workflows (register → login → create task → assign task)
  - Test cross-module interactions
  - Test real-time features (SignalR)
  - Test background services
  
- **Performance Tests**: Load testing with performance test runner
  - Test API throughput (requests/sec)
  - Test database query performance
  - Test caching effectiveness
  - Test message bus throughput

**Test Framework:** xUnit v3  
**Mocking Framework:** NSubstitute  
**Assertion Library:** FluentAssertions  
**Integration Test Database:** Testcontainers (Docker)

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

- [Architecture Overview](OVERVIEW.md) - High-level architecture overview
- [Architecture Decisions](DECISIONS.md) - Architecture decision records (ADRs)
- [Architecture Patterns](PATTERNS.md) - Architectural patterns used
- [API Reference](../API_REFERENCE.md) - REST API endpoint documentation
- [Implementation Status](../reference/IMPLEMENTATION_STATUS.md) - API status & endpoint list
- [Advanced Features](../reference/ADVANCED_FEATURES.md) - Outbox, caching, messaging
- [GraphQL](../reference/GRAPHQL.md) - GraphQL implementation
- [Configuration](../reference/CONFIGURATION.md) - All configuration options
- [Database](../reference/DATABASE.md) - Database schema & optimization
- [Development Guide](../guides/DEVELOPMENT.md) - Coding standards and best practices
- [Testing Guide](../guides/TESTING.md) - Testing approach and guidelines
- [Deployment Guide](../guides/DEPLOYMENT.md) - Deployment & rollback
- [Troubleshooting](../guides/TROUBLESHOOTING.md) - Common issues and solutions
- [Getting Started](../GETTING_STARTED.md) - Setup and running instructions

---

## File Types and Extensions Guide

### Source Code Files

| Extension | Purpose | Example |
|-----------|---------|---------|
| `.cs` | C# source code | `TasksController.cs`, `Task.cs`, `TaskRepository.cs` |
| `.csproj` | C# project file (SDK-style) | `Tasks.Domain.csproj` |
| `.sln` | Visual Studio solution file | `WorkHub.BE.sln` |

### Configuration Files

| File | Purpose | Location |
|------|---------|----------|
| `appsettings.json` | Application configuration (production) | `src/WebApi/`, module API projects |
| `appsettings.Development.json` | Development environment overrides | `src/WebApi/`, module API projects |
| `appsettings.Production.json` | Production environment overrides | `src/WorkHub.OutboxWorker/` |
| `.gitignore` | Git ignored files/folders | Root |
| `.gitattributes` | Git line ending configuration | Root |
| `.editorconfig` | Code style rules (planned) | Root |

### Migration Files

| Pattern | Purpose | Example |
|---------|---------|---------|
| `{Timestamp}_{Name}.cs` | EF Core migration code | `20260125160749_InitialMigration.cs` |
| `{Timestamp}_{Name}.Designer.cs` | Migration metadata | `20260125160749_InitialMigration.Designer.cs` |
| `{Module}DbContextModelSnapshot.cs` | Current database schema snapshot | `TasksDbContextModelSnapshot.cs` |

### Documentation Files

| File | Purpose |
|------|---------|
| `docs/README.md` | Documentation index and navigation |
| `docs/architecture/PROJECT_STRUCTURE.md` | This file - complete project structure reference |
| `docs/architecture/OVERVIEW.md` | High-level architecture overview |
| `docs/architecture/DECISIONS.md` | Architecture decision records (ADRs) |
| `docs/architecture/PATTERNS.md` | Architectural patterns used |
| `docs/API_REFERENCE.md` | REST API endpoint documentation |
| `docs/reference/IMPLEMENTATION_STATUS.md` | API status & endpoint list |
| `docs/reference/CONFIGURATION.md` | All configuration options |
| `docs/guides/DEVELOPMENT.md` | Coding standards and best practices |
| `docs/guides/TESTING.md` | Testing approach and guidelines |
| `docs/GETTING_STARTED.md` | Setup and running instructions |

---

## Common Folder Names and Their Purpose



### Application Layer Folders

| Folder | Purpose | Used In |
|--------|---------|---------|
| `Commands/` | Write operations (creates, updates, deletes) | All modules |
| `Queries/` | Read operations (gets, lists, searches) | All modules |
| `Handlers/` | Command/query handlers (Layered architecture) | AuditLog, FileStorage |
| `Validators/` | FluentValidation validators (Layered architecture) | AuditLog |
| `DTOs/` | Shared data transfer objects (Layered architecture) | AuditLog |
| `Events/` | Domain event handlers | Notifications, AuditLog |
| `Services/` | Application services | Auth |
| `ReadStores/` | Read model interfaces | Tasks, Meetings |

### Domain Layer Folders

| Folder | Purpose | Contains |
|--------|---------|----------|
| `Aggregates/` | Aggregate root entities | Business logic, invariants, domain events |
| `Entities/` | Child entities | Entities owned by aggregates |
| `ValueObjects/` | Immutable value objects | Email, Address, TaskTitle, etc. |
| `Events/` | Domain events | Events raised by aggregates |
| `Repositories/` | Repository interfaces | Data access abstractions |

### Infrastructure Layer Folders

| Folder | Purpose | Contains |
|--------|---------|----------|
| `EF/` | Entity Framework Core | DbContext, DbContextFactory |
| `Configurations/` | EF entity configurations | Fluent API mappings |
| `Migrations/` | Database migrations | EF Core migration files |
| `Repositories/` | Repository implementations | Repository pattern implementations |
| `ReadStores/` | Read store implementations | Optimized read queries |

### API Layer Folders

| Folder | Purpose | Contains |
|--------|---------|----------|
| `Controllers/` | MVC controllers | API endpoints |
| `Requests/` | API request DTOs | Request validation models |
| `EventHandlers/` | Integration event handlers | Handlers for message bus events |
| `Hubs/` | SignalR hubs | Real-time communication hubs |

### WebApi Folders

| Folder | Purpose | Contains |
|--------|---------|----------|
| `Authorization/` | Authorization handlers | Permission-based authorization |
| `Controllers/` | System controllers | Metrics, health checks |
| `Extensions/` | DI extensions | Service registration helpers |
| `Filters/` | MVC filters | Exception filters, validation filters |
| `HealthChecks/` | Health check implementations | Cache, outbox, rate limit checks |
| `Middlewares/` | ASP.NET Core middlewares | Exception handling, security, metrics |

### Infrastructure Folders

| Folder | Purpose | Contains |
|--------|---------|----------|
| `Analytics/` | Analytics services | Event tracking |
| `BackgroundJobs/` | Job scheduling | Hangfire, Quartz integration |
| `Caching/` | Caching services | Redis cache, invalidation |
| `Decorators/` | MediatR decorators | Query caching decorator |
| `Email/` | Email services | SMTP, templates |
| `Messaging/` | Message bus integration | RabbitMQ, consumers, events |
| `Observability/` | Monitoring services | Metrics, logging |
| `Persistence/` | Data access | Connection routing, repositories |
| `RateLimiting/` | Rate limiting services | Distributed rate limiter |
| `Search/` | Search services | Elasticsearch integration |
| `Security/` | Security services | Token blacklist |
| `Services/` | Cross-cutting services | Current user service |

---

## Generated Files (Not in Source Control)

These files are auto-generated and should not be manually edited:

| Pattern | Purpose | Folder |
|---------|---------|--------|
| `*.AssemblyInfo.cs` | Assembly metadata | `obj/Debug/net10.0/` |
| `*.GlobalUsings.g.cs` | Global using directives | `obj/Debug/net10.0/` |
| `.NETCoreApp,Version=v10.0.AssemblyAttributes.cs` | .NET attributes | `obj/Debug/net10.0/` |
| `XunitAutoGeneratedEntryPoint.cs` | xUnit test runner entry point | `obj/Debug/net10.0/` (test projects) |
| `SelfRegisteredExtensions.cs` | xUnit self-registered extensions | `obj/Debug/net10.0/` (test projects) |
| `bin/` | Build output | All projects |
| `obj/` | Intermediate build files | All projects |

---

## Marker Classes

Several projects contain marker classes used for assembly scanning:

| File | Purpose | Used By |
|------|---------|---------|
| `{Module}ApplicationMarker.cs` | Assembly marker for Application layer | MediatR, FluentValidation, AutoMapper |
| Empty class with no members | Used to identify the assembly for registration |

Example:
```csharp
namespace Tasks.Application;

public class TasksApplicationMarker
{
    // Marker class for assembly scanning
}
```

---

## Architectural Decision Rationale by Module

This section explains why each module uses its chosen architecture (Vertical Slice vs Layered).

### Vertical Slice Modules

| Module | Complexity Score | Rationale |
|--------|-----------------|-----------|
| **Auth** | Medium | 8 distinct authentication flows, future expansion (MFA, OAuth, SSO) |
| **Users** | Medium | User lifecycle management, profile updates, preference system |
| **Organization** | High | Complex multi-tenancy, member management, invitation system, ownership transfer |
| **Teams** | High | Team hierarchy, member roles, collaboration features, statistics |
| **Tasks** | Very High | 17 commands with rich domain logic, comments, checklists, reminders, attachments |
| **Meetings** | Very High | Complex scheduling, attendee management, agenda items, minutes, RSVP system |
| **Calendar** | High | Event management, availability checking, conflict detection, smart suggestions |
| **Chat** | High | Real-time messaging, room management, SignalR integration, message history |
| **Notifications** | Medium | Event-driven notification system, cross-module integration, real-time delivery |

**Why Vertical Slice for These Modules:**
- ✅ Each use case has unique business rules
- ✅ Feature-specific DTOs (not shared across all features)
- ✅ High probability of becoming microservices
- ✅ Multiple teams may work on different features
- ✅ Complex domain logic requiring encapsulation

### Layered Modules

| Module | Complexity Score | Rationale |
|--------|-----------------|-----------|
| **FileStorage** | Low | Simple CRUD operations over blob storage |
| **AuditLog** | Low | Single write operation (log), multiple read queries with shared DTO |

**Why Layered for These Modules:**
- ✅ Simple CRUD operations with minimal business logic
- ✅ Shared DTOs across all queries (`AuditLogDto`, `FileMetadataDto`)
- ✅ Utility/infrastructure purpose rather than core domain
- ✅ Low probability of microservice extraction
- ✅ Single team maintenance
- ✅ Simpler folder structure reduces overhead

---

## Cross-Module Communication Patterns

### Domain Events (Asynchronous)

Modules communicate via domain events to maintain loose coupling:

```
Tasks Module                    Notifications Module
     │                               │
     │ TaskCreatedDomainEvent        │
     ├──────────────────────────────>│
     │                               │
     │                               │ Sends notification
     │                               │
```

**Event Flow:**
1. Task module raises `TaskCreatedDomainEvent`
2. OutboxInterceptor captures event and saves to outbox table
3. OutboxBackgroundService publishes event to message bus
4. Notifications module consumes event via `TaskCreatedNotificationHandler`
5. Notification is created and sent to user via NotificationsHub (SignalR)

### Integration Events (Cross-Service)

For future microservice migration, modules can publish integration events:

```csharp
// Example: Publishing integration event
public class TaskCreatedIntegrationEvent : IntegrationEvent
{
    public Guid TaskId { get; set; }
    public Guid AssignedToUserId { get; set; }
    public string TaskTitle { get; set; }
}
```

### Read-Side Queries (Synchronous - Avoid)

Direct queries between modules should be avoided. Use eventual consistency instead:

❌ **Anti-Pattern:**
```csharp
// DON'T: Direct dependency on another module's read store
public class TaskQueryHandler
{
    private readonly IUsersReadStore _usersReadStore; // Wrong!
}
```

✅ **Correct Pattern:**
```csharp
// DO: Use domain events to maintain denormalized data
public class TaskCreatedDomainEventHandler
{
    // Cache user info when task is created
    // Task module stores its own copy of user name
}
```

---

## Module Interaction Examples

### Example 1: Creating a Task

**Actors:** Tasks, Users, Notifications, AuditLog

```
1. User → Tasks.API: POST /api/tasks
2. Tasks.API → CreateTaskCommandHandler
3. CreateTaskCommandHandler:
   - Validates command
   - Creates Task aggregate
   - Raises TaskCreatedDomainEvent
   - Saves to TasksDbContext
4. OutboxInterceptor → Saves event to Outbox table
5. OutboxBackgroundService → Publishes event to message bus
6. NotificationsModule → TaskCreatedNotificationHandler
   - Creates notification for assigned user
   - Sends via NotificationsHub (SignalR)
7. AuditLogModule → DomainEventAuditHandler
   - Creates audit log entry
```

### Example 2: Adding a Team Member

**Actors:** Teams, Users, Notifications

```
1. User → Teams.API: POST /api/teams/{teamId}/members
2. Teams.API → AddTeamMemberCommandHandler
3. AddTeamMemberCommandHandler:
   - Validates team exists
   - Validates user exists (via query to Users module - cached)
   - Adds member to team
   - Raises TeamMemberAddedDomainEvent
4. NotificationsModule → TeamMemberAddedNotificationHandler
   - Sends welcome notification to new member
   - Notifies team lead
```

### Example 3: Meeting Reminder

**Actors:** Meetings, Notifications, WorkHub.OutboxWorker

```
1. ScheduledJobBackgroundService (runs every minute)
2. ReminderBackgroundService → Queries upcoming meetings
3. For each meeting in next 15 minutes:
   - Publishes MeetingReminderDue integration event
4. MeetingReminderHandler → Processes reminder
5. NotificationsModule → Creates reminder notification
6. NotificationsHub → Sends real-time reminder to attendees
```

---

*Document Version: 3.2.1 | Last Updated: February 2026*
