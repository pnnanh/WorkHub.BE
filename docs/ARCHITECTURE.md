# Architecture

## 1. System Shape

WorkHub Backend is a **Modular Monolith** deployed as two processes:

1. **WebApi** â€” HTTP host serving REST (`/api/v1/...`), GraphQL (`/graphql`), and SignalR hubs.
2. **WorkHub.OutboxWorker** â€” Background worker processing outbox messages, scheduled jobs, reminders, and cleanup.

Both processes share the same SQL Server database, Redis, and RabbitMQ infrastructure.

---

## 2. Layering Model (Per Module)

```text
API  â†’  Application  â†’  Domain
              â†‘
        Infrastructure (implements interfaces from Application/Domain)
```

| Layer | Contains | Rules |
| ------- | ---------- | ------- |
| **Domain** | Aggregates, Entities, Value Objects, Domain Events, Repository Interfaces | No EF Core, no ASP.NET Core, no infrastructure dependencies |
| **Application** | Commands, Queries, Handlers, Validators, DTOs, Domain Event Handlers | Orchestrates use cases. No direct DbContext access |
| **Infrastructure** | EF Core DbContext, Repository implementations, External integrations | No business rules |
| **API** | Controllers, Request DTOs, Module registration | Thin controllers using `IRequestSender` / `IEventPublisher` |

### Dependency Rules

- Dependencies flow **inward only**: API â†’ Application â†’ Domain.
- Infrastructure implements contracts defined by inner layers.
- **Never** invert this direction.

---

## 3. Module Boundaries

- Each module is an isolated bounded context with its own DB schema.
- **No direct domain dependencies** between modules.
- Cross-module communication uses:
  - Domain Events (via Outbox Pattern)
  - Integration Events (via RabbitMQ)

---

## 4. Project Structure

```text
src/
â”œâ”€â”€ BuildingBlocks/                    # Technical infrastructure abstractions
â”‚   â”œâ”€â”€ Api/                           # ResultExtensions (Result â†’ HTTP response)
â”‚   â”œâ”€â”€ Cqrs/                          # ICommand, IQuery, IRequestSender, handlers
â”‚   â”œâ”€â”€ Domain/                        # Entity, AggregateRoot, ValueObject, DomainEvent, IEventPublisher
â”‚   â”œâ”€â”€ Idempotency/                   # ProcessedMessage, IIdempotencyStore
â”‚   â”œâ”€â”€ IntegrationEvents/             # Cross-module event contracts
â”‚   â”œâ”€â”€ Messaging/                     # IMessageBus, IntegrationEvent base
â”‚   â”œâ”€â”€ Outbox/                        # OutboxMessage, OutboxProcessor, OutboxDbContext
â”‚   â”œâ”€â”€ Pagination/                    # PaginationRequest, PagedList<T>
â”‚   â”œâ”€â”€ Persistence/                   # OutboxInterceptor, ModelBuilderExtensions
â”‚   â”œâ”€â”€ Results/                       # Result<T>, Error, ErrorType, ErrorCodes
â”‚   â”œâ”€â”€ ScheduledJobs/                 # ScheduledJob, IScheduledJobHandler, Processor
â”‚   â””â”€â”€ Validation/                    # ValidationBehavior (FluentValidation pipeline)
â”‚
â”œâ”€â”€ SharedKernel/                      # Domain-level shared concepts
â”‚   â”œâ”€â”€ Application/                   # IDateTimeProvider
â”‚   â”œâ”€â”€ Authorization/                 # Permissions, Roles (RBAC)
â”‚   â”œâ”€â”€ Caching/                       # ICachedQuery, CacheKeys
â”‚   â”œâ”€â”€ Domain/
â”‚   â”‚   â”œâ”€â”€ Constants/                 # SystemRoles
â”‚   â”‚   â”œâ”€â”€ Enums/                     # 18 domain enums
â”‚   â”‚   â””â”€â”€ ValueObjects/              # Email, Address, PhoneNumber
â”‚   â”œâ”€â”€ Errors/                        # DomainErrors, ValidationErrors
â”‚   â””â”€â”€ Interfaces/                    # ICurrentUserService, IUnitOfWork, IConnectionTracker
â”‚
â”œâ”€â”€ Infrastructure/                    # Cross-cutting implementations
â”‚   â”œâ”€â”€ Caching/                       # Redis, InMemory, Tagged Cache, Warmup, Invalidation
â”‚   â”œâ”€â”€ Decorators/                    # CachedQueryDecorator
â”‚   â”œâ”€â”€ Email/                         # SMTP, SendGrid, templated emails
â”‚   â”œâ”€â”€ EventHandlers/                 # Cross-module domain event handlers
â”‚   â”œâ”€â”€ Messaging/                     # RabbitMQ (MessageBus, Consumers, Publishers)
â”‚   â”œâ”€â”€ Observability/                 # OpenTelemetry, Metrics
â”‚   â”œâ”€â”€ Persistence/                   # ReadWrite DbContext base, IdempotencyStore, Repositories
â”‚   â”œâ”€â”€ RateLimiting/                  # Redis distributed rate limiter
â”‚   â”œâ”€â”€ Realtime/                      # Redis connection tracker, notification push
â”‚   â”œâ”€â”€ Search/                        # Elasticsearch
â”‚   â”œâ”€â”€ Security/                      # Token blacklist
â”‚   â””â”€â”€ Services/                      # CurrentUserService
â”‚
â”œâ”€â”€ WebApi/                            # Host application
â”‚   â”œâ”€â”€ Controllers/                   # MetricsController
â”‚   â”œâ”€â”€ Extensions/                    # ModuleExtensions (AddAllModules)
â”‚   â”œâ”€â”€ Filters/                       # ValidationFilter, PaginationHeaderFilter
â”‚   â”œâ”€â”€ GraphQL/                       # Types, Queries, Mutations, Subscriptions, DataLoaders
â”‚   â”œâ”€â”€ HealthChecks/                  # Liveness, readiness probes
â”‚   â”œâ”€â”€ Middlewares/                   # SecurityHeaders, Metrics, RateLimiting, TokenValidation, CorrelationId
â”‚   â”œâ”€â”€ Realtime/                      # SignalR hubs (Chat, Notifications)
â”‚   â””â”€â”€ Program.cs                     # App startup and DI configuration
â”‚
â”œâ”€â”€ WorkHub.OutboxWorker/              # Background processing
â”‚   â”œâ”€â”€ BackgroundServices/            # OutboxBG, ScheduledJobBG, ReminderBG, CleanupBG
â”‚   â”œâ”€â”€ Handlers/                      # TaskReminderHandler, MeetingReminderHandler
â”‚   â””â”€â”€ Services/                      # ReminderService, CleanupService
â”‚
â””â”€â”€ Modules/                           # 11 business modules
    â””â”€â”€ <Module>/
        â”œâ”€â”€ <Module>.API/
        â”‚   â”œâ”€â”€ Controllers/
        â”‚   â”œâ”€â”€ Requests/              # API request DTOs
        â”‚   â””â”€â”€ <Module>Module.cs      # DI registration
        â”œâ”€â”€ <Module>.Application/
        â”‚   â”œâ”€â”€ Commands/<UseCase>/    # Command + Handler + Validator
        â”‚   â”œâ”€â”€ Queries/<UseCase>/     # Query + Handler
        â”‚   â”œâ”€â”€ ReadStores/            # DTOs / read models
        â”‚   â””â”€â”€ I<Module>UnitOfWork.cs
        â”œâ”€â”€ <Module>.Domain/
        â”‚   â”œâ”€â”€ Aggregates/
        â”‚   â”œâ”€â”€ Events/
        â”‚   â””â”€â”€ Repositories/          # Repository interfaces
        â””â”€â”€ <Module>.Infrastructure/
            â”œâ”€â”€ EF/                    # Entity configurations
            â”œâ”€â”€ Migrations/
            â””â”€â”€ Repositories/          # Repository implementations
```

---

## 5. Request Flow

### Command (Write)

```text
HTTP Request
  â†’ Controller (thin, uses IRequestSender)
    â†’ ValidationBehavior (FluentValidation, returns Result.Failure if invalid)
      â†’ CommandHandler
        â†’ Domain aggregate enforces invariants
        â†’ Repository persists state
        â†’ UnitOfWork.SaveChangesAsync()
          â†’ OutboxInterceptor captures domain events â†’ OutboxMessage (same transaction)
  â†’ Result<T>.ToActionResult() â†’ HTTP Response
```

### Query (Read)

```text
HTTP Request
  â†’ Controller (uses IRequestSender)
    â†’ [CachedQueryDecorator checks cache if ICachedQuery]
      â†’ QueryHandler
        â†’ Read store / repository (AsNoTracking)
        â†’ Returns DTO
  â†’ Result<T>.ToActionResult() â†’ HTTP Response
```

### Domain Event (Async)

```text
SaveChangesAsync()
  â†’ OutboxInterceptor serializes DomainEvents â†’ OutboxMessages table
  â†’ OutboxBackgroundService polls unprocessed messages
    â†’ OutboxProcessor deserializes and publishes via IEventPublisher
      â†’ IDomainEventHandler<T> executes (idempotent, with ProcessedMessage tracking)
        â†’ May trigger: notifications, audit logs, cross-module side effects
        â†’ May publish IntegrationEvents to RabbitMQ
```

---

## 6. Architectural Patterns

### CQRS

- **Commands** (writes): `ICommand` / `ICommand<TResponse>` â†’ `ICommandHandler<T>` â†’ returns `Result` or `Result<T>`
- **Queries** (reads): `IQuery<TResponse>` â†’ `IQueryHandler<T>` â†’ returns DTOs (never domain entities)
- Dispatched via `IRequestSender` (custom in-house implementation using `CustomRequestSender` with DI-based handler resolution)

### Result Pattern

- Business failures return `Result.Failure(Error)` â€” **never throw exceptions** for business rules.
- `Error` has: `ErrorType` (Validation, NotFound, Conflict, Unauthorized, Forbidden, Internal), `Code`, `Message`.
- Controllers use `.ToActionResult()` to map Result â†’ ProblemDetails HTTP responses.

### Transactional Outbox

- Domain events and business state are persisted **atomically** in the same DB transaction.
- `OutboxInterceptor` (EF Core `SaveChangesInterceptor`) captures events from `AggregateRoot.DomainEvents`.
- `OutboxProcessor` in the worker publishes pending messages with idempotency guarantees.

### Domain-Driven Design

- **Aggregates** enforce invariants via methods (e.g., `order.AddItem(...)` not `order.Items.Add(...)`).
- **Value Objects** for immutable domain concepts (Email, PhoneNumber, Address).
- **Domain Events** for meaningful state changes.
- Repositories operate on **aggregate roots only**.

### Optimistic Concurrency

- `AggregateRoot<TId>` includes a SQL Server `rowversion` concurrency token.
- Prevents lost updates in concurrent scenarios.

### Caching

- Queries implement `ICachedQuery` (with `CacheKey` and `TimeToLive`) to opt-in to caching.
- `CachedQueryDecorator` checks Redis cache before executing the handler.
- Only successful results are cached.

---

## 7. Architectural Decision Records

### ADR-001: Modular Monolith over Microservices

**Context:** Startup-stage product with evolving domain boundaries.
**Decision:** Single deployable modular monolith.
**Rationale:** Simpler deployment, easier refactoring, extractable modules later.

### ADR-002: Custom CQRS Dispatch (MediatR Removed)

**Context:** Need in-process command/query dispatch with pipeline behaviors.
**Decision:** Custom `IRequestSender` / `CustomRequestSender` with DI-based handler resolution. MediatR fully removed.
**Rationale:** Zero external dependency, full control over dispatch pipeline, built-in FluentValidation integration. Migration adapter (`DefaultRequestSenderAdapter`) retained for backward compatibility. `MediatorMigration` config supports `Adapter` / `DualRun` modes for gradual transition.

### ADR-003: Outbox Pattern for Reliable Events

**Context:** Domain events must survive process crashes.
**Decision:** Persist events in OutboxMessages table atomically with business state.
**Rationale:** At-least-once delivery without distributed transactions.

### ADR-004: Result Pattern over Exceptions

**Context:** Business rule failures are expected, not exceptional.
**Decision:** Return `Result<T>` from all handlers; use `Error` types for classification.
**Rationale:** Explicit error handling, better API documentation, no exception overhead.

### ADR-005: Module Isolation via Schema Separation

**Context:** Prevent accidental cross-module data coupling.
**Decision:** Each module owns a separate DB schema (e.g., `tasks.*`, `users.*`).
**Rationale:** Clear ownership boundaries, independent migration paths.

### ADR-006: Redis for Distributed State

**Context:** Need shared cache, rate limiting, pub/sub, and connection tracking.
**Decision:** Redis 7 for all distributed state needs.
**Rationale:** Single infrastructure dependency for multiple concerns.

### ADR-007: HotChocolate for GraphQL

**Context:** Frontend needs flexible data fetching.
**Decision:** HotChocolate GraphQL server alongside REST.
**Rationale:** .NET-native, code-first schema, DataLoader support for N+1 prevention.

---

## 8. API Design Standards

### REST Conventions

- **URL Pattern:** `/api/v1/{module}/{resource}`
- **HTTP Methods:** GET (read), POST (create), PUT (update), DELETE (remove/archive)
- **Status Codes:** 200 OK, 201 Created, 204 No Content, 400 Bad Request, 401 Unauthorized, 403 Forbidden, 404 Not Found, 409 Conflict
- **Errors:** RFC 7807 ProblemDetails format
- **Pagination:** `?pageNumber=1&pageSize=20` with response headers `X-Total-Count`, `X-Page-Number`

### GraphQL Conventions

- Endpoint: `/graphql`
- Uses DTOs only (never domain entities)
- DataLoaders for N+1 prevention
- WebSocket subscriptions for real-time

### Controller Rules

- Controllers must be **thin** â€” no business logic.
- Use `IRequestSender` for commands/queries, `IEventPublisher` for events.
- Controllers must **never** access repositories or DbContext directly.
