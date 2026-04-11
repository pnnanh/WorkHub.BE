# Infrastructure & Deployment

---

## Table of Contents

- [Docker Services](#1-docker-services)
- [Configuration Reference](#2-configuration-reference)
- [Database](#3-database)
- [Caching (Redis)](#4-caching-redis)
- [Messaging (RabbitMQ)](#5-messaging-rabbitmq)
- [Search (Elasticsearch)](#6-search-elasticsearch)
- [Email](#7-email)
- [Observability](#8-observability)
- [Security](#9-security)
- [Health Checks](#10-health-checks)
- [Middleware Pipeline](#11-middleware-pipeline)
- [Background Processing](#12-background-processing)
- [Feature Flags](#13-feature-flags)
- [Deployment](#14-deployment)

---

## 1. Docker Services

```bash
docker compose up -d
```

| Service | Image | Port | Credentials | Purpose |
| --------- | ------- | ------ | ------------- | --------- |
| SQL Server | `mcr.microsoft.com/mssql/server:2022-latest` | 1433 | `sa / WorkHub@2025!` | Primary database |
| Redis | `redis:7-alpine` | 6379 | `WorkHub@2025!` | Cache, rate limiting, pub/sub, presence |
| RabbitMQ | `rabbitmq:3-management-alpine` | 5672 / 15672 | `workhub / WorkHub@2025!` | Integration events |
| Elasticsearch | `elasticsearch:8.11.0` | 9200 / 9300 | â€” (security disabled) | Full-text search |
| Redis Commander | `rediscommander/redis-commander` | 8081 | â€” | Redis UI |
| Adminer | `adminer` | 8080 | â€” | SQL Server UI |

**Network:** `workhub-network` (bridge)
**Volumes:** `sqlserver-data`, `redis-data`, `rabbitmq-data`, `elasticsearch-data`

---

## 2. Configuration Reference

Configuration files: `appsettings.json`, `appsettings.Development.json`, `appsettings.Production.json`

### ConnectionStrings

| Key | Purpose | Environment Variable Override |
| ----- | --------- | ------------------------------- |
| `DefaultConnection` | Primary SQL Server | `ConnectionStrings__DefaultConnection` |
| `ReadReplicaConnection` | Read-only replica (optional) | `ConnectionStrings__ReadReplicaConnection` |
| `Redis` | Redis connection | `ConnectionStrings__Redis` |

### Application

```json
{
  "Application": {
    "FrontendUrl": "http://localhost:3000",
    "ApiUrl": "http://localhost:5000",
    "LoginPath": "/login",
    "ResetPasswordPath": "/reset-password"
  }
}
```

### JWT

```json
{
  "Jwt": {
    "SecretKey": "",          // MUST set via env var in production
    "Issuer": "WorkHub",
    "Audience": "WorkHub.Client",
    "ExpirationMinutes": 15
  }
}
```

### Database

```json
{
  "Database": {
    "UsePrimaryDatabase": true,
    "UseReadReplica": false,
    "ReadReplicaPercentage": 0,
    "MaxReplicationLagSeconds": 5
  }
}
```

| Setting | Dev | Prod |
| --------- | ----- | ------ |
| `UseReadReplica` | `false` | `true` |
| `ReadReplicaPercentage` | `0` | `100` |

### Kestrel Limits

```json
{
  "KestrelLimits": {
    "MaxRequestBodySizeBytes": 104857600,
    "MaxConcurrentConnections": 5000,
    "KeepAliveTimeoutSeconds": 120,
    "RequestHeadersTimeoutSeconds": 30
  }
}
```

### RabbitMQ

```json
{
  "RabbitMQ": {
    "Enabled": false,
    "HostName": "localhost",
    "Port": 5672,
    "Username": "workhub",
    "Password": "WorkHub@2025!",
    "VirtualHost": "/",
    "EventsExchange": "workhub.events",
    "CommandsExchange": "workhub.commands",
    "PrefetchCount": 10,
    "MaxRetryAttempts": 3,
    "RetryDelaySeconds": 5
  }
}
```

| Setting | Dev | Prod |
| --------- | ----- | ------ |
| `Enabled` | `false` | `true` |
| `PrefetchCount` | `10` | `20` |
| `MaxRetryAttempts` | `3` | `5` |

### Elasticsearch

```json
{
  "Elasticsearch": {
    "Enabled": false,
    "Uri": "http://localhost:9200",
    "IndexPrefix": "workhub",
    "RequestTimeoutSeconds": 30
  }
}
```

### Rate Limiting (Security)

```json
{
  "RateLimiting": {
    "EnableDistributed": false,
    "EnablePerUserLimiting": true,
    "EnablePerIpLimiting": true,
    "Limits": {
      "Default": { "PermitLimit": 100, "WindowMinutes": 1 },
      "Auth": { "PermitLimit": 10, "WindowMinutes": 1 },
      "PasswordReset": { "PermitLimit": 5, "WindowMinutes": 1 },
      "FileUpload": { "PermitLimit": 20, "WindowMinutes": 1 },
      "Search": { "PermitLimit": 30, "WindowMinutes": 1 },
      "Chat": { "PermitLimit": 60, "WindowMinutes": 1 }
    },
    "WhitelistedIpAddresses": [],
    "WhitelistedUserIds": []
  }
}
```

| Setting | Dev | Prod |
| --------- | ----- | ------ |
| `EnableDistributed` | `false` | `true` |

### OutboxProcessor

```json
{
  "OutboxProcessor": {
    "BatchSize": 500,
    "ProcessingIntervalSeconds": 10,
    "MaxRetryAttempts": 5,
    "MaxDegreeOfParallelism": 10,
    "CleanupRetentionDays": 30
  }
}
```

| Setting | Dev | Prod |
| --------- | ----- | ------ |
| `BatchSize` | `500` | `1000` |
| `ProcessingIntervalSeconds` | `10` | `5` |
| `MaxDegreeOfParallelism` | `10` | `20` |

### BackgroundJobs

```json
{
  "BackgroundJobs": {
    "ReminderProcessingIntervalSeconds": 60,
    "CleanupIntervalSeconds": 3600,
    "RetentionDays": {
      "RefreshTokens": 7,
      "OutboxMessages": 30,
      "ReadNotifications": 30,
      "AuditLogs": 90
    }
  }
}
```

| Setting | Dev | Prod |
| --------- | ----- | ------ |
| `ReminderProcessingIntervalSeconds` | `60` | `30` |
| `CleanupIntervalSeconds` | `3600` | `1800` |

### ScheduledJobs (OutboxWorker)

```json
{
  "ScheduledJobs": {
    "ProcessingIntervalSeconds": 30,
    "BatchSize": 50,
    "RetentionDays": 7,
    "MaxRetryAttempts": 3
  }
}
```

### Email

```json
{
  "Email": {
    "Provider": "SMTP",
    "SmtpHost": "smtp.gmail.com",
    "SmtpPort": 587,
    "UseSsl": true,
    "Username": "",
    "Password": "",
    "FromEmail": "noreply@workhub.com",
    "FromName": "WorkHub"
  }
}
```

Providers: `SMTP` (default), `SendGrid` (set `SendGridApiKey`)

### MediatorMigration

```json
{
  "MediatorMigration": {
    "Mode": "Adapter",
    "EnableResultComparison": true,
    "DualRunCommands": false
  }
}
```

Modes: `Adapter` (default â€” uses `DefaultRequestSenderAdapter`), `Custom` (direct `CustomRequestSender`), `DualRun` (runs both, compares results)

### Session

```json
{
  "Session": {
    "Enabled": false,
    "IdleTimeoutMinutes": 20,
    "CookieName": ".WorkHub.Session"
  }
}
```

| Setting | Dev | Prod |
| --------- | ----- | ------ |
| `Enabled` | `false` | `true` |
| `IdleTimeoutMinutes` | `20` | `30` |

### CORS

```json
{
  "Cors": {
    "AllowedOrigins": ["http://localhost:3000", "http://localhost:3001"]
  }
}
```

**Production origins:** `https://workhub.com`, `https://www.workhub.com`, `https://app.workhub.com`
**Exposed headers:** `X-Total-Count`, `X-Page-Number`, `X-Page-Size`

### Logging (Serilog)

```json
{
  "Serilog": {
    "MinimumLevel": { "Default": "Information" },
    "WriteTo": [
      { "Name": "Console" },
      { "Name": "File", "Args": { "path": "logs/workhub-.log", "rollingInterval": "Day" } }
    ]
  }
}
```

| Setting | Dev | Prod |
| --------- | ----- | ------ |
| Default Level | `Information` | `Warning` |
| EF Commands | `Information` | â€” |
| File retention | 30 days | 90 days |
| File size limit | â€” | 100 MB |

---

## 3. Database

### Schema Separation

Each module owns a separate schema:

| Module | Schema |
| -------- | -------- |
| Auth | `auth` |
| Users | `users` |
| Organization | `organization` |
| Teams | `teams` |
| Tasks | `tasks` |
| Calendar | `calendar` |
| Meetings | `meetings` |
| Chat | `chat` |
| Notifications | `notifications` |
| FileStorage | `filestorage` |
| AuditLog | `auditlog` |
| Outbox | `outbox` |

### Migration Management

```powershell
# Apply all module migrations
.\tools\apply-all-migrations.ps1

# Add new migration for a module
.\tools\add-migration.ps1 -Module <ModuleName> -Name <MigrationName>

# Check migration status
.\tools\check-migration-status.ps1

# Rollback all migrations
.\tools\rollback-all-migrations.ps1
```

### Read Replica Support

- Configurable percentage of reads routed to replica
- Max replication lag enforcement (default: 5 seconds)
- Automatic fallback to primary if replica unavailable
- `AsNoTracking()` for all read queries

### Connection Pooling

- MARS (Multiple Active Result Sets) enabled
- Connection string includes retry configuration
- Health check monitors pool saturation

### Performance And Index Strategy

- Apply additive index scripts from `scripts/database/01_AddPerformanceIndexes.sql`.
- Keep indexes aligned with high-frequency filters and sorts in module endpoints.
- Prefer composite indexes matching real query predicate order.
- Avoid over-indexing write-heavy tables such as `chat.Messages` and `auditlog.AuditLogs`.

#### Focus Areas

- Tasks: status, priority, assignee, due date, organization/team filters
- Meetings: start/end time, organizer, status
- Notifications: user, read state, created time
- Chat: room timeline and member lookups

#### Operational SQL Checks

```sql
-- Top expensive statements by average elapsed time
SELECT TOP 20
  qs.execution_count,
  qs.total_elapsed_time / NULLIF(qs.execution_count, 0) AS avg_elapsed_time,
  qs.total_logical_reads / NULLIF(qs.execution_count, 0) AS avg_logical_reads,
  SUBSTRING(st.text, (qs.statement_start_offset / 2) + 1,
    ((CASE qs.statement_end_offset WHEN -1 THEN DATALENGTH(st.text)
      ELSE qs.statement_end_offset END - qs.statement_start_offset) / 2) + 1) AS statement_text
FROM sys.dm_exec_query_stats qs
CROSS APPLY sys.dm_exec_sql_text(qs.sql_handle) st
ORDER BY avg_elapsed_time DESC;
```

```sql
-- Index usage and potential low-value indexes
SELECT
  OBJECT_SCHEMA_NAME(i.object_id) AS schema_name,
  OBJECT_NAME(i.object_id) AS table_name,
  i.name AS index_name,
  ISNULL(us.user_seeks, 0) AS user_seeks,
  ISNULL(us.user_scans, 0) AS user_scans,
  ISNULL(us.user_lookups, 0) AS user_lookups,
  ISNULL(us.user_updates, 0) AS user_updates
FROM sys.indexes i
LEFT JOIN sys.dm_db_index_usage_stats us
  ON us.object_id = i.object_id
  AND us.index_id = i.index_id
  AND us.database_id = DB_ID()
WHERE i.object_id > 100
ORDER BY user_seeks + user_scans + user_lookups DESC;
```

#### EF Core Query Hygiene

- Return DTOs in query handlers; do not materialize full aggregates for read use cases.
- Use `Select` projection and `AsNoTracking()` for read-only paths.
- Prevent N+1 issues in REST and GraphQL by batching and DataLoader patterns.

#### Maintenance Checklist

- Check migration status before deployment: `./tools/check-migration-status.ps1`
- Apply pending migrations in controlled windows: `./tools/apply-all-migrations.ps1`
- Baseline and compare P95 latency, CPU, and logical reads for major schema/index changes

---

## 4. Caching (Redis)

### Registration Strategy

- **Redis available:** `RedisCacheService`, `RedisTaggedCacheService`, `RedisConnectionTracker`
- **Redis unavailable:** `InMemoryCacheService` fallback (no real-time features)

### Cache Patterns

- **Query Caching:** Queries implement `ICachedQuery` with `CacheKey` and `TimeToLive`
- **Tagged Cache:** Invalidate groups of keys by tag (e.g., clear all user caches)
- **Cache Warmup:** `CacheWarmupHostedService` pre-loads critical data on startup

### Redis Uses

| Feature | Purpose |
| --------- | --------- |
| Query cache | CQRS read-side caching |
| Rate limiting | Distributed rate limiter (sliding window) |
| SignalR backplane | Multi-instance hub message broadcast |
| Connection tracking | User online/offline presence |
| GraphQL subscriptions | HotChocolate subscription transport |

---

## 5. Messaging (RabbitMQ)

### Exchanges

| Exchange | Type | Purpose |
| ---------- | ------ | --------- |
| `workhub.events` | Topic | Domain events / integration events |
| `workhub.commands` | Direct | Cross-module commands |

### Consumer Registration

5 specialized consumers registered when RabbitMQ is enabled (configured in `InfrastructureModule`).

### Retry Policy

- Max attempts: 3 (dev) / 5 (prod)
- Retry delay: 5 seconds
- Dead-letter queue for permanently failed messages

---

## 6. Search (Elasticsearch)

### Configuration

- **Disabled by default** in development
- Index prefix: `workhub` (e.g., `workhub-tasks`, `workhub-users`)
- Request timeout: 30 seconds
- Single-node cluster (dev), multi-node (prod)

### Fallback

When Elasticsearch is disabled, in-memory search is used (limited functionality).

---

## 7. Email

### Providers

| Provider | Config | Use Case |
| ---------- | -------- | ---------- |
| SMTP | `SmtpHost`, `SmtpPort`, `Username`, `Password` | Development (Gmail) |
| SendGrid | `SendGridApiKey` | Production |

### Email Templates

- Email verification
- Password reset
- Organization invitation
- Meeting notification
- Task assignment

---

## 8. Observability

### OpenTelemetry

- **Traces:** ASP.NET Core, HTTP client, EF Core, custom spans
- **Metrics:** Request duration, error rates, active connections, outbox queue depth
- **Exporter:** OTLP (production), Console (development)
- **Service name:** `WorkHub.WebApi` / `WorkHub.OutboxWorker`

### Structured Logging (Serilog)

- Correlation ID propagation (`CorrelationIdMiddleware`)
- Request/response logging (`RequestResponseLoggingMiddleware`)
- Rolling file logs with configurable retention

### Metrics Endpoint

- `GET /api/v1/metrics` â€” Custom application metrics (via `MetricsController`)

---

## 9. Security

### Authentication

- JWT Bearer tokens (HMAC-SHA256)
- Refresh token rotation (one-time use, max 5 per user)
- Token blacklist (`TokenValidationMiddleware`)
- Brute force protection (5 failed attempts â†’ 15 min lockout)

### Authorization

- RBAC via claims-based permissions
- Policy-based authorization (e.g., `Permissions.TaskCreate`)
- System roles: `Admin`, `User` (defined in `SharedKernel.Domain.Constants.SystemRoles`)

### Security Headers (`SecurityHeadersMiddleware`)

- `X-Content-Type-Options: nosniff`
- `X-Frame-Options: DENY`
- `X-XSS-Protection: 1; mode=block`
- `Referrer-Policy: strict-origin-when-cross-origin`
- `Content-Security-Policy`

### Rate Limiting

- Distributed via Redis (production) or in-memory (development)
- Per-user + per-IP limiting
- Configurable whitelists
- See [Configuration Reference](#rate-limiting) for limits per endpoint group

---

## 10. Health Checks

### Endpoints

| Endpoint | Purpose | Checks |
| ---------- | --------- | -------- |
| `GET /health` | Full health report | All checks, JSON response |
| `GET /health/live` | Liveness probe | None (process alive) |
| `GET /health/ready` | Readiness probe (K8s) | All tagged `"ready"` |

### Registered Checks

| Check | Component | Tag |
| ------- | ----------- | ----- |
| Outbox | Event publisher | `ready` |
| Cache | Redis / in-memory | `ready` |
| RateLimit | Redis rate limiter | `ready` |
| RabbitMQ | Message broker | `ready` |
| SendGrid | Email service | `ready` |
| Elasticsearch | Search service | `ready` |
| Database Pool | Connection pool | `ready` |
| Read Replica | Secondary database | `ready` |
| Circuit Breaker | External service resilience | `ready` |

---

## 11. Middleware Pipeline

### Service Registration Order

1. Serilog â†’ 2. Kestrel limits â†’ 3. Response compression â†’ 4. MVC + filters â†’ 5. Swagger â†’ 6. JWT auth â†’ 7. Authorization â†’ 8. HTTPS redirect â†’ 9. CORS â†’ 10. Global exception handler â†’ 11. Outbox DB â†’ 12. Caching + SignalR â†’ 13. Rate limiting â†’ 14. Session â†’ 15. Read replica â†’ 16. Search â†’ 17. Infrastructure â†’ 18. RabbitMQ â†’ 19. Analytics â†’ 20. Cache warmup â†’ 21. Scheduled jobs â†’ 22. OpenTelemetry â†’ 23. Module registrations â†’ 24. GraphQL â†’ 25. Request logging â†’ 26. Health checks

### HTTP Pipeline Order

```text
1. Response compression (prod only)
2. SecurityHeadersMiddleware
3. RequestResponseLoggingMiddleware
4. GlobalExceptionHandler
5. Swagger UI (dev only)
6. HTTPS redirection
7. CORS
8. CorrelationIdMiddleware
9. Session (conditional)
10. MetricsMiddleware
11. RateLimitingMiddleware
12. Authentication
13. TokenValidationMiddleware
14. Authorization
15. MapControllers
16. MapGraphQL (/graphql, requires auth)
17. MapHealthChecks (/health, /health/live, /health/ready)
18. MapChatHub + MapNotificationHub (SignalR)
```

---

## 12. Background Processing

### OutboxWorker Services

| Service | Interval | Purpose |
| --------- | ---------- | --------- |
| `OutboxBackgroundService` | 5-10s | Process outbox messages (domain events) |
| `ScheduledJobBackgroundService` | 30s | Execute scheduled jobs |
| `ReminderBackgroundService` | 30-60s | Task and meeting reminders |
| `CleanupBackgroundService` | 1800-3600s | Token, notification, audit log cleanup |

### Scheduled Job Handlers

| Handler | Trigger | Action |
| --------- | --------- | -------- |
| `TaskReminderHandler` | Before task due date | Send reminder notification |
| `MeetingReminderHandler` | Before meeting start | Send reminder notification |

### Cleanup Retention

| Data | Retention |
| ------ | ----------- |
| Expired refresh tokens | 7 days |
| Processed outbox messages | 30 days |
| Read notifications | 30 days |
| Audit logs | 90 days |
| Completed scheduled jobs | 7 days |

---

## 13. Feature Flags

Managed via `Microsoft.FeatureManagement`:

| Flag | Dev | Prod | Description |
| ------ | ----- | ------ | ------------- |
| `GraphQL` | On | On | Enable GraphQL endpoint |
| `EmailNotifications` | On | On | Send email notifications |
| `AdvancedSearch` | 50% | 100% | Elasticsearch-powered search |
| `FileUpload` | On | On | File upload feature |
| `VideoMeetings` | Admin/Beta | Admin/Beta | Video meeting support |
| `AiAssistant` | Admin | Admin | AI assistant features |
| `BetaFeatures` | Off | Off | Experimental features |

---

## 14. Deployment

### Production Checklist

- [ ] Set `Jwt:SecretKey` via environment variable (min 256-bit)
- [ ] Set `ConnectionStrings__DefaultConnection` via environment variable
- [ ] Set `ConnectionStrings__Redis` via environment variable
- [ ] Enable RabbitMQ: `RabbitMQ__Enabled=true`
- [ ] Enable Elasticsearch: `Elasticsearch__Enabled=true`
- [ ] Enable distributed rate limiting: `RateLimiting__EnableDistributed=true`
- [ ] Configure CORS origins for production domains
- [ ] Configure SendGrid API key for email
- [ ] Set OTLP endpoint for telemetry
- [ ] Enable session: `Session__Enabled=true`
- [ ] Enable read replica if available
- [ ] Verify health check: `GET /health/ready`

### Environment Variables (Production Overrides)

```bash
# Required
Jwt__SecretKey=<256-bit-secret>
ConnectionStrings__DefaultConnection=Server=...;Database=WorkHub;...
ConnectionStrings__Redis=<redis-host>:6379,password=...

# Optional
ConnectionStrings__ReadReplicaConnection=Server=...
RabbitMQ__Enabled=true
RabbitMQ__HostName=<rabbitmq-host>
Elasticsearch__Enabled=true
Elasticsearch__Uri=http://<es-host>:9200
Email__SendGridApiKey=<api-key>
OTEL_EXPORTER_OTLP_ENDPOINT=http://<collector>:4317
```

### Running in Production

```bash
# WebApi
dotnet run --project src/WebApi --environment Production

# Background Worker (separate process)
dotnet run --project src/WorkHub.OutboxWorker --environment Production
```

### Kubernetes Probes

```yaml
livenessProbe:
  httpGet:
    path: /health/live
    port: 7117
  initialDelaySeconds: 10
  periodSeconds: 30

readinessProbe:
  httpGet:
    path: /health/ready
    port: 7117
  initialDelaySeconds: 15
  periodSeconds: 10
```
