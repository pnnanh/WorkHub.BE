# WorkHub.BE — System Architecture

## 1. High-Level Architecture

```mermaid
┌─────────────────────────────────────────────────────────────────────┐
│                          Clients                                      │
│   Web SPA / Mobile / API Consumers / GraphQL Playground              │
└────────────┬──────────────────┬──────────────────┬───────────────────┘
             │ REST /api/v1/    │ GraphQL /graphql  │ WS /hubs/{hub}
             ▼                  ▼                   ▼
┌─────────────────────────────────────────────────────────────────────┐
│                         WebApi Host                                   │
│                      (src/WebApi)                                     │
│                                                                       │
│  ┌──────────┐  ┌───────────┐  ┌───────────────┐  ┌───────────────┐  │
│  │  REST    │  │  GraphQL  │  │  SignalR Hub  │  │  Health Check │  │
│  │Controllers│  │  Server   │  │  (Chat/Notif) │  │  Endpoints    │  │
│  └──────────┘  └───────────┘  └───────────────┘  └───────────────┘  │
│                                                                       │
│  ┌─────────────────────────────────────────────────────────────────┐ │
│  │                    Middleware Pipeline                           │ │
│  │  Security → Logging → Exceptions → CORS → CorrelationId         │ │
│  │  → Metrics → RateLimiting → Auth → TokenValidation              │ │
│  │  → OrgContext → Controllers/GraphQL/Hubs                        │ │
│  └─────────────────────────────────────────────────────────────────┘ │
│                                                                       │
│  ┌─────────────────────────────────────────────────────────────────┐ │
│  │               Module Layer (11 Bounded Contexts)                │ │
│  │  Auth │ Users │ Org │ Teams │ Tasks │ Calendar │ Meetings       │ │
│  │  Chat │ Notifications │ FileStorage │ AuditLog                  │ │
│  └─────────────────────────────────────────────────────────────────┘ │
└──────────┬──────────────────────────────────────────────┬────────────┘
           │ SaveChanges + Outbox                          │ Redis
           ▼                                              ▼
┌────────────────────────┐                    ┌────────────────────────┐
│   SQL Server           │                    │   Redis                │
│   (per-module schemas) │                    │   Cache / Backplane    │
│   + outbox schema      │                    │   / Rate Limiting      │
└────────────────────────┘                    └────────────────────────┘
           │ Outbox poll
           ▼
┌─────────────────────────────────────────────────────────────────────┐
│                    WorkHub.OutboxWorker                               │
│   OutboxBackgroundService → OutboxProcessor                           │
│   CleanupBackgroundService                                            │
│   ScheduledJobProcessor → IScheduledJobHandler implementations        │
│   Reminder, Overdue-Task, Notification-Cleanup jobs                  │
└──────────────────────────┬──────────────────────────────────────────┘
                           │ Integration event dispatch
                           ▼
                    ┌──────────────┐
                    │  RabbitMQ    │  (optional, feature-flagged)
                    │  3 exchanges │
                    └──────────────┘
```

---

## 2. Runtime Topology

### 2.1 WebApi Host (`src/WebApi`)

**Entry Point:** `Program.cs`

The application bootstraps in this order:

1. Sentry SDK initialization (conditional on `Sentry:Dsn` env var)
2. Serilog configuration from `appsettings.json`
3. Kestrel limits from `KestrelLimits:*` config section
4. Service registration pipeline (see §3 below)
5. Middleware pipeline construction (see §4 below)
6. Application run

**Key Kestrel/HTTPS configuration:**

- HTTPS port: `7117`
- HTTP → HTTPS redirect: `307 Temporary Redirect` (unless `DisableHttpsRedirection: true`)

### 2.2 OutboxWorker Host (`src/WorkHub.OutboxWorker`)

**Entry Point:** `WorkHub.OutboxWorker/Program.cs`

Background services registered:

- `OutboxBackgroundService` — polls `outbox.OutboxMessages` table on interval, dispatches via `OutboxProcessor`
- `CleanupBackgroundService` — purges processed outbox messages and expired notifications
- `ScheduledJobProcessor` — discovers and runs all `IScheduledJobHandler` implementations on cron-like schedule
- `ReminderProcessingService` — processes due task/meeting reminders
- Possibly `RabbitMqConsumerService<T>` instances (email, notification consumers)

---

## 3. Service Registration Pipeline

All services are registered in `Program.cs → builder.Services` in this order:

| Step | Extension                                       | Key Effect                                                                                                     |
| ---- | ----------------------------------------------- | -------------------------------------------------------------------------------------------------------------- |
| 1    | `AddResponseCompressionOptions()`               | Brotli + Gzip (Production)                                                                                     |
| 2    | `AddControllers()`                              | REST controllers + `ValidationFilter` (global) + `PaginationHeaderFilter` (global) + `JsonStringEnumConverter` |
| 3    | `AddSwagger()`                                  | Swashbuckle (Development only)                                                                                 |
| 4    | `AddJwtAuthentication(config)`                  | JWT Bearer HS256, `Jwt:*` config section                                                                       |
| 5    | `AddPermissionAuthorization()`                  | `PermissionAuthorizationHandler` (Singleton) + per-permission policies                                         |
| 6    | `AddCorsOptions(config, env)`                   | Production vs Development CORS policies                                                                        |
| 7    | `AddExceptionHandler<GlobalExceptionHandler>()` | RFC 7807 ProblemDetails                                                                                        |
| 8    | `AddOutboxDatabase(config)`                     | `OutboxDbContext` (Scoped factory) + `OutboxInterceptor`                                                       |
| 9    | `AddCachingAndSignalR(config, logging)`         | Redis cache + SignalR + backplane + HubFilters                                                                 |
| 10   | `AddDistributedRateLimiting(config)`            | Redis-backed per-user/per-IP rate limiting                                                                     |
| 11   | `AddReadReplicaSupport(config)`                 | Read-replica DB connection support                                                                             |
| 12   | `AddSearchServices(config)`                     | Elasticsearch client                                                                                           |
| 13   | `AddInfrastructureServices(config)`             | Email, file storage, security, realtime, etc.                                                                  |
| 14   | `AddRabbitMqMessaging(config)`                  | Conditional: `RabbitMQ:Enabled = true`                                                                         |
| 15   | `AddAllModules(config)`                         | All 11 module DI registrations                                                                                 |
| 16   | `AddWorkHubGraphQL(env, config)`                | HotChocolate with DataLoaders + cost limits                                                                    |
| 17   | `AddWorkHubOpenTelemetry(config, env)`          | OTel tracing + metrics                                                                                         |
| 18   | `AddScheduledJobScheduling()`                   | Scheduled job infrastructure                                                                                   |
| 19   | `CacheWarmupHostedService`                      | On-startup cache warming                                                                                       |

---

## 4. Middleware Pipeline (Execution Order)

The request pipeline processes in this exact order:

```plaintext
1.  ResponseCompressionMiddleware     (Production only)
2.  SecurityHeadersMiddleware         (CSP, HSTS, X-Frame-Options, etc.)
3.  RequestResponseLoggingMiddleware  (structured log of request + response)
4.  ExceptionHandlerMiddleware        (GlobalExceptionHandler → ProblemDetails)
5.  SwaggerMiddleware                 (Development: /swagger)
6.  HttpsRedirectionMiddleware        (307 redirect unless disabled)
7.  CorsMiddleware
8.  CorrelationIdMiddleware           (X-Correlation-Id header)
9.  SessionMiddleware                 (optional, config-gated)
10. MetricsMiddleware                 (records endpoint + status + duration)
11. RateLimitingMiddleware            (per-endpoint limits, Redis-backed)
12. AuthenticationMiddleware          (JWT Bearer)
13. TokenValidationMiddleware         (blacklist + user status checks)
14. OrganizationContextMiddleware     (resolves X-Organization-Id into IOrganizationContext)
15. AuthorizationMiddleware
16. MapControllers()
17. MapGraphQL("/graphql")
18. MapWorkHubHealthChecks()
19. MapHub<ChatHub>("/hubs/chat")
20. MapHub<NotificationHub>("/hubs/notifications")
```

---

## 5. Core Infrastructure

### 5.1 Database

- **Engine:** SQL Server (Azure SQL compatible)
- **ORM:** EF Core with code-first migrations
- **Connection:** `ConnectionStrings:DefaultConnection`
- **Pool:** Min 5, Max 200, Load Balance Timeout 300s, retry-on-failure (3 attempts, 5s delay)
- **Schema isolation:** Each module owns its schema (e.g., `auth.*`, `users.*`, `tasks.*`)
- **Outbox schema:** `outbox.*` — shared by all modules for transactional event capture
- **Concurrency:** `RowVersion` (SQL Server rowversion) on all aggregates

### 5.2 Redis

- **Connection:** `ConnectionStrings:Redis`
- **Instance prefix:** `WorkHub:`
- **Features:** Distributed cache, SignalR backplane, rate limiting, session, connection tracking, chat sequence numbers
- **Retry:** Exponential backoff (5–60 seconds)
- **Fallback:** In-memory cache if Redis unavailable (cache; no backplane fallback)

### 5.3 RabbitMQ

- **Connection:** `RabbitMQ:*` config section
- **Exchanges:**
  - `workhub.events` (Topic) — domain events fan-out
  - `workhub.commands` (Direct) — targeted commands
  - `workhub.delayed` (Headers) — time-delayed delivery
- **Prefetch:** 10 messages per consumer
- **Retry:** Max 3 attempts, 5s delay, dead-letter on exhaustion
- **Feature flag:** `RabbitMQ:Enabled` (default: true, but disabled in some environments)

### 5.4 Elasticsearch

- **Connection:** Configured via `Search:*` config section
- **Purpose:** Full-text search for tasks, messages, users
- **Fallback:** DB-backed LIKE queries when Elasticsearch unavailable

### 5.5 Email

- **Providers:** SendGrid (production) or SMTP (development/fallback)
- **Config:** `Email:*` section
- **Templates:** SendGrid dynamic templates mapped via `Email:TemplateMapping`

### 5.6 File Storage

- **Provider:** Cloud storage (S3/Azure Blob — configured via `FileStorage:*`)
- **Module:** `FileStorage` — stores metadata in DB; actual bytes in object store

---

## 6. Deployment Assumptions

- **Containerized:** `Dockerfile` + `docker-compose.yml` present
- **Secrets management:** Environment variables (no hardcoded secrets)
- **Migrations:** Applied via `tools/apply-all-migrations.ps1` before first run
- **Health probes:**
  - `/health/live` — liveness (process alive)
  - `/health/ready` — readiness (all infrastructure checks passing)
- **Environment config:** `appsettings.json` + `appsettings.{Environment}.json` + environment variable overrides
- **Sentry DSN** configurable via env var (`Sentry__Dsn`)
- **OTLP endpoint** configurable via `OpenTelemetry:OtlpEndpoint` for Grafana/Jaeger
