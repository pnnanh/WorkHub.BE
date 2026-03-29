# Architecture

## 1. System Shape

WorkHub Backend is a **Modular Monolith** deployed as two processes:

1. **WebApi** — HTTP host serving REST (`/api/v1/...`), GraphQL (`/graphql`), and SignalR hubs.
2. **WorkHub.OutboxWorker** — Background worker processing outbox messages, scheduled jobs, reminders, and cleanup.

Both processes share the same SQL Server database, Redis, and RabbitMQ infrastructure.

---

## 2. Layering Model (Per Module)

```
API  →  Application  →  Domain
              ↑
        Infrastructure (implements interfaces from Application/Domain)
```

| Layer | Contains | Rules |
|-------|----------|-------|
| **Domain** | Aggregates, Entities, Value Objects, Domain Events, Repository Interfaces | No EF Core, no ASP.NET Core, no infrastructure dependencies |
| **Application** | Commands, Queries, Handlers, Validators, DTOs, Domain Event Handlers | Orchestrates use cases. No direct DbContext access |
| **Infrastructure** | EF Core DbContext, Repository implementations, External integrations | No business rules |
| **API** | Controllers, Request DTOs, Module registration | Thin controllers using `IRequestSender` / `IEventPublisher` |

### Dependency Rules

- Dependencies flow **inward only**: API → Application → Domain.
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

```
src/
├── BuildingBlocks/                    # Technical infrastructure abstractions
│   ├── Api/                           # ResultExtensions (Result → HTTP response)
│   ├── Cqrs/                          # ICommand, IQuery, IRequestSender, handlers
│   ├── Domain/                        # Entity, AggregateRoot, ValueObject, DomainEvent, IEventPublisher
│   ├── Idempotency/                   # ProcessedMessage, IIdempotencyStore
│   ├── IntegrationEvents/             # Cross-module event contracts
│   ├── Messaging/                     # IMessageBus, IntegrationEvent base
│   ├── Outbox/                        # OutboxMessage, OutboxProcessor, OutboxDbContext
│   ├── Pagination/                    # PaginationRequest, PagedList<T>
│   ├── Persistence/                   # OutboxInterceptor, ModelBuilderExtensions
│   ├── Results/                       # Result<T>, Error, ErrorType, ErrorCodes
│   ├── ScheduledJobs/                 # ScheduledJob, IScheduledJobHandler, Processor
│   └── Validation/                    # ValidationBehavior (FluentValidation pipeline)
│
├── SharedKernel/                      # Domain-level shared concepts
│   ├── Application/                   # IDateTimeProvider
│   ├── Authorization/                 # Permissions, Roles (RBAC)
│   ├── Caching/                       # ICachedQuery, CacheKeys
│   ├── Domain/
│   │   ├── Constants/                 # SystemRoles
│   │   ├── Enums/                     # 18 domain enums
│   │   └── ValueObjects/              # Email, Address, PhoneNumber
│   ├── Errors/                        # DomainErrors, ValidationErrors
│   └── Interfaces/                    # ICurrentUserService, IUnitOfWork, IConnectionTracker
│
├── Infrastructure/                    # Cross-cutting implementations
│   ├── Caching/                       # Redis, InMemory, Tagged Cache, Warmup, Invalidation
│   ├── Decorators/                    # CachedQueryDecorator
│   ├── Email/                         # SMTP, SendGrid, templated emails
│   ├── EventHandlers/                 # Cross-module domain event handlers
│   ├── Messaging/                     # RabbitMQ (MessageBus, Consumers, Publishers)
│   ├── Observability/                 # OpenTelemetry, Metrics
│   ├── Persistence/                   # ReadWrite DbContext base, IdempotencyStore, Repositories
│   ├── RateLimiting/                  # Redis distributed rate limiter
│   ├── Realtime/                      # Redis connection tracker, notification push
│   ├── Search/                        # Elasticsearch
│   ├── Security/                      # Token blacklist
│   └── Services/                      # CurrentUserService
│
├── WebApi/                            # Host application
│   ├── Controllers/                   # MetricsController
│   ├── Extensions/                    # ModuleExtensions (AddAllModules)
│   ├── Filters/                       # ValidationFilter, PaginationHeaderFilter
│   ├── GraphQL/                       # Types, Queries, Mutations, Subscriptions, DataLoaders
│   ├── HealthChecks/                  # Liveness, readiness probes
│   ├── Middlewares/                   # SecurityHeaders, Metrics, RateLimiting, TokenValidation, CorrelationId
│   ├── Realtime/                      # SignalR hubs (Chat, Notifications)
│   └── Program.cs                     # App startup and DI configuration
│
├── WorkHub.OutboxWorker/              # Background processing
│   ├── BackgroundServices/            # OutboxBG, ScheduledJobBG, ReminderBG, CleanupBG
│   ├── Handlers/                      # TaskReminderHandler, MeetingReminderHandler
│   └── Services/                      # ReminderService, CleanupService
│
└── Modules/                           # 11 business modules
    └── <Module>/
        ├── <Module>.API/
        │   ├── Controllers/
        │   ├── Requests/              # API request DTOs
        │   └── <Module>Module.cs      # DI registration
        ├── <Module>.Application/
        │   ├── Commands/<UseCase>/    # Command + Handler + Validator
        │   ├── Queries/<UseCase>/     # Query + Handler
        │   ├── ReadStores/            # DTOs / read models
        │   └── I<Module>UnitOfWork.cs
        ├── <Module>.Domain/
        │   ├── Aggregates/
        │   ├── Events/
        │   └── Repositories/          # Repository interfaces
        └── <Module>.Infrastructure/
            ├── EF/                    # Entity configurations
            ├── Migrations/
            └── Repositories/          # Repository implementations
```

---

## 5. Request Flow

### Command (Write)

```
HTTP Request
  → Controller (thin, uses IRequestSender)
    → ValidationBehavior (FluentValidation, returns Result.Failure if invalid)
      → CommandHandler
        → Domain aggregate enforces invariants
        → Repository persists state
        → UnitOfWork.SaveChangesAsync()
          → OutboxInterceptor captures domain events → OutboxMessage (same transaction)
  → Result<T>.ToActionResult() → HTTP Response
```

### Query (Read)

```
HTTP Request
  → Controller (uses IRequestSender)
    → [CachedQueryDecorator checks cache if ICachedQuery]
      → QueryHandler
        → Read store / repository (AsNoTracking)
        → Returns DTO
  → Result<T>.ToActionResult() → HTTP Response
```

### Domain Event (Async)

```
SaveChangesAsync()
  → OutboxInterceptor serializes DomainEvents → OutboxMessages table
  → OutboxBackgroundService polls unprocessed messages
    → OutboxProcessor deserializes and publishes via IEventPublisher
      → IDomainEventHandler<T> executes (idempotent, with ProcessedMessage tracking)
        → May trigger: notifications, audit logs, cross-module side effects
        → May publish IntegrationEvents to RabbitMQ
```

---

## 6. Architectural Patterns

### CQRS

- **Commands** (writes): `ICommand` / `ICommand<TResponse>` → `ICommandHandler<T>` → returns `Result` or `Result<T>`
- **Queries** (reads): `IQuery<TResponse>` → `IQueryHandler<T>` → returns DTOs (never domain entities)
- Dispatched via `IRequestSender` (custom in-house implementation using `CustomRequestSender` with DI-based handler resolution)

### Result Pattern

- Business failures return `Result.Failure(Error)` — **never throw exceptions** for business rules.
- `Error` has: `ErrorType` (Validation, NotFound, Conflict, Unauthorized, Forbidden, Internal), `Code`, `Message`.
- Controllers use `.ToActionResult()` to map Result → ProblemDetails HTTP responses.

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

- Controllers must be **thin** — no business logic.
- Use `IRequestSender` for commands/queries, `IEventPublisher` for events.
- Controllers must **never** access repositories or DbContext directly.
