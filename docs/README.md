# WorkHub Backend Documentation

**Version:** 3.2.1 | **Framework:** .NET 10 | **Architecture:** Modular Monolith + Clean Architecture + DDD + CQRS

---

## Quick Start

### Prerequisites

- .NET 10 SDK
- SQL Server 2022+ (or LocalDB)
- Redis 7+
- RabbitMQ 3+ (optional for local dev)
- Docker Desktop (recommended)

### 1. Start Infrastructure

```bash
docker compose up -d
```

Services: SQL Server (:1433), Redis (:6379), RabbitMQ (:5672/:15672), Elasticsearch (:9200), Redis Commander (:8081), Adminer (:8080).

### 2. Apply Migrations

```powershell
.\tools\apply-all-migrations.ps1
```

### 3. Run

```bash
# WebApi
dotnet run --project src/WebApi

# Background Worker (separate terminal)
dotnet run --project src/WorkHub.OutboxWorker
```

### 4. Verify

| Endpoint | URL |
| ---------- | ----- |
| REST API | `https://localhost:7117/api/v1/` |
| GraphQL | `https://localhost:7117/graphql` |
| Health | `https://localhost:7117/health` |
| Swagger | `https://localhost:7117/swagger` |

---

## Documentation

| Document | Content |
| ---------- | --------- |
| [ARCHITECTURE.md](./ARCHITECTURE.md) | Architecture, project structure, patterns, decisions, request flow |
| [DEVELOPMENT.md](./DEVELOPMENT.md) | Setup, coding standards, contributing, testing, troubleshooting |
| [MODULES.md](./MODULES.md) | All 11 business modules � domain models, features, rules, schemas |
| [API_REFERENCE.md](./API_REFERENCE.md) | REST (131 endpoints) + GraphQL (15 operations + 9 subscriptions) + SignalR hubs |
| [INFRASTRUCTURE.md](./INFRASTRUCTURE.md) | Configuration, database, caching, messaging, deployment, health checks |
| [CHANGELOG.md](./CHANGELOG.md) | Version history |

---

## Project Overview

```text
src/
+-- BuildingBlocks/          # Shared technical abstractions (CQRS, Result, Outbox, Pagination)
+-- SharedKernel/            # Shared domain concepts (Enums, Value Objects, Errors, Authorization)
+-- Infrastructure/          # Cross-cutting implementations (Redis, RabbitMQ, Email, Search)
+-- WebApi/                  # Host (REST, GraphQL, SignalR, Middleware)
+-- WorkHub.OutboxWorker/    # Background worker (Outbox, Scheduled Jobs, Reminders, Cleanup)
+-- Modules/                 # 11 business modules
    +-- <Module>/
        +-- <Module>.API/            # Controllers, requests, module registration
        +-- <Module>.Application/    # Commands, queries, handlers, validators, DTOs
        +-- <Module>.Domain/         # Aggregates, entities, value objects, domain events
        +-- <Module>.Infrastructure/ # EF Core, repositories, migrations
```

### Modules

| Module | Schema | Aggregate Roots | Endpoints |
| -------- | -------- | ----------------- | ----------- |
| Auth | `auth` | RefreshToken | 8 |
| Users | `users` | User | 10 |
| Organization | `organization` | Organization | 18 |
| Teams | `teams` | Team | 12 |
| Tasks | `tasks` | Task | 32 |
| Calendar | `calendar` | CalendarEvent | 13 |
| Meetings | `meetings` | Meeting | 20 |
| Chat | `chat` | ChatRoom, Message | 24 |
| Notifications | `notifications` | Notification | 11 |
| FileStorage | `filestorage` | FileRecord | 11 |
| AuditLog | `auditlog` | AuditLogEntry | 5 |

### Key Abstractions

| Abstraction | Location | Purpose |
| ------------- | ---------- | --------- |
| `IRequestSender` | BuildingBlocks/Cqrs | Dispatch commands and queries (custom DI-based resolver) |
| `IEventPublisher` | BuildingBlocks/Domain | Publish domain events |
| `ICommand<T>` / `IQuery<T>` | BuildingBlocks/Cqrs | CQRS message contracts |
| `Result<T>` / `Error` | BuildingBlocks/Results | Railway-oriented error handling |
| `AggregateRoot<TId>` | BuildingBlocks/Domain | DDD aggregate base with domain events + row version |
| `Entity<TId>` / `ValueObject` | BuildingBlocks/Domain | DDD building blocks |
| `OutboxInterceptor` | BuildingBlocks/Persistence | Captures domain events on SaveChanges |
| `ValidationBehavior` | BuildingBlocks/Validation | FluentValidation pipeline for commands/queries |
| `ICachedQuery` | SharedKernel/Caching | Opt-in query caching marker |
| `ICurrentUserService` | SharedKernel/Interfaces | Request context (UserId, Roles, Permissions) |
| `IUnitOfWork` | SharedKernel/Interfaces | Transaction boundary per command |
