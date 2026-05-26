# WorkHub.BE — External Integrations

## 1. Overview

WorkHub.BE integrates with five categories of external services: email delivery, file storage, real-time infrastructure (Redis/SignalR), search, and error/observability tracking. All integrations are abstraction-backed with provider-swappable implementations.

---

## 2. Email Delivery

### 2.1 Providers

| Provider | Use Case | Config Section |
|----------|----------|----------------|
| **SendGrid** (primary) | Production transactional email | `Email:SendGrid:*` |
| **SMTP** (fallback) | Development / self-hosted | `Email:Smtp:*` |

Provider selection is determined by `Email:Provider` config value (`"SendGrid"` or `"Smtp"`).

### 2.2 Integration Points

```
Application Layer → ITemplatedEmailService (abstraction)
                                │
                    ┌───────────┴───────────┐
                    ▼                       ▼
           SendGridEmailService        SmtpEmailService
               │                           │
               ▼                           ▼
         SendGrid v3 API            System.Net.Mail.SmtpClient
         (REST HTTP)                (TCP port 25/587/465)
```

### 2.3 Email Flow

```
1. Domain event raised (e.g., UserRegisteredIntegrationEvent)
2. Outbox captures event
3. OutboxWorker dispatches to email handler
4. Handler: ITemplatedEmailService.SendAsync(template, recipient, data)
5. SendGridEmailService:
   └─ POST https://api.sendgrid.com/v3/mail/send
      { to, template_id (mapped from Email:TemplateMapping), dynamic_template_data }
```

### 2.4 Message Types via RabbitMQ (when enabled)

| Message | Handler | Content |
|---------|---------|---------|
| `SendEmailEvent` | `SendEmailMessageConsumer` | Plain email (to, subject, body) |
| `SendTemplatedEmailEvent` | `SendTemplatedEmailMessageConsumer` | Template ID + data |
| `SendBulkEmailEvent` | `SendBulkEmailMessageConsumer` | Array of recipients + template |

### 2.5 Retry and Failure Handling

- **No automatic retry at transport level** (single attempt to SendGrid/SMTP per invocation)
- **RabbitMQ retry**: 3 attempts with exponential backoff (5s → 10s → 20s) → dead-letter
- **Outbox retry**: message retried on next poll cycle if handler throws

### 2.6 Risks

- No per-recipient bounce tracking or delivery status webhooks implemented
- SMTP fallback does not support templates (template rendering falls back to plain text)
- No email rate limiting guard at the application level (rate limiting is only at the HTTP API layer)

---

## 3. File Storage

### 3.1 Providers

| Provider | Config Key |
|----------|-----------|
| **Amazon S3** | `FileStorage:Provider = "S3"`, `FileStorage:S3:*` |
| **Azure Blob Storage** | `FileStorage:Provider = "Azure"`, `FileStorage:Azure:*` |
| **Local Disk** | `FileStorage:Provider = "Local"`, `FileStorage:Local:BasePath` |

### 3.2 Integration Points

```
FileStorage.Application → IFileStorageService (abstraction)
                                  │
          ┌───────────────────────┼────────────────────────┐
          ▼                       ▼                        ▼
   S3FileStorageService  AzureBlobStorageService  LocalFileStorageService
          │                       │                        │
          ▼                       ▼                        ▼
   AWS SDK (AWSSDK.S3)   Azure.Storage.Blobs          System.IO
```

### 3.3 File Upload Flow

```
POST /api/v1/files/upload (multipart/form-data)
  ├─ Rate limited: 20 uploads/minute
  ├─ UploadFileCommand:
  │   ├─ Validates: file size, MIME type whitelist
  │   ├─ Generates: storage key (orgId/userId/guid.ext)
  │   ├─ IFileStorageService.UploadAsync(stream, storageKey, contentType)
  │   │   └─ Stores bytes in provider (S3/Azure/Local)
  │   ├─ Creates: StoredFile aggregate (metadata only)
  │   └─ Saves: FileStorageDbContext
  └─ Returns: { fileId, fileName, url, size }
```

### 3.4 Download URL Generation

Pre-signed URLs are generated on demand (not stored):
```
GET /api/v1/files/{fileId}/download
  └─ IFileStorageService.GenerateDownloadUrlAsync(storageKey, expiry: 15min)
      └─ Returns: time-limited pre-signed URL (S3/Azure SAS token / local URL)
```

### 3.5 Risks

- Local disk storage does not work across multiple WebApi instances (no shared FS)
- No virus/malware scanning on uploaded files
- Pre-signed URL expiry is fixed at 15 minutes — no configurable TTL
- No orphan file cleanup (files stored in object store without a DB record due to crash)

---

## 4. Search (Elasticsearch)

### 4.1 Configuration

```json
{
  "Search": {
    "Enabled": true,
    "ElasticsearchUrl": "http://localhost:9200",
    "IndexPrefix": "workhub"
  }
}
```

### 4.2 Search Integration

```
Tasks.Application.Queries.SearchTasks
  └─ ITaskSearchService (abstraction)
      ├─ ElasticsearchTaskSearchService (when enabled)
      │   └─ Elasticsearch.Net / NEST → workhub-tasks index
      └─ DbTaskSearchService (fallback)
          └─ LIKE '%{term}%' query on tasks.Tasks
```

### 4.3 Index Maintenance

- `TaskCreatedIntegrationEvent` → index new document
- `Task updated` domain events → update document
- `Task deleted` → remove from index

**Risk:** Index consistency depends on Outbox handlers succeeding. A failed indexing handler leaves the index stale until the next retry.

### 4.4 Indexed Fields (Tasks)

```json
{
  "id": "guid",
  "orgId": "guid",
  "title": "text (analyzed)",
  "description": "text (analyzed)",
  "assignedUserId": "keyword",
  "status": "keyword",
  "priority": "keyword",
  "dueDate": "date",
  "tags": ["keyword"]
}
```

---

## 5. Error Tracking (Sentry)

### 5.1 Configuration

```json
{
  "Sentry": {
    "Dsn": "https://...",  // omit to disable
    "TracesSampleRate": 0.1,     // 10% distributed tracing
    "ProfilesSampleRate": 0.05   // 5% profiling
  }
}
```

### 5.2 Integration Points

- **SDK initialization**: `SentrySdk.Init()` at application startup (before Serilog)
- **Automatic capture**: unhandled exceptions in ASP.NET Core request pipeline
- **Manual enrichment**: `GlobalExceptionHandler` adds correlation ID, user context
- **Performance tracing**: 10% of requests sampled for Sentry Performance

---

## 6. Observability (OpenTelemetry)

### 6.1 Configuration

```json
{
  "OpenTelemetry": {
    "OtlpEndpoint": "http://otelcollector:4317",
    "ServiceName": "WorkHub.BE"
  }
}
```

### 6.2 Signals Collected

| Signal | Implementation |
|--------|---------------|
| **Traces** | ASP.NET Core instrumentation + HttpClient + SQL Server (EF) + Redis + custom spans |
| **Metrics** | `MetricsMiddleware` records endpoint/status/duration; ASP.NET Core runtime metrics |
| **Logs** | Serilog → structured JSON → OTel exporter OR direct to sink (Seq/console) |

### 6.3 Correlation

- `CorrelationIdMiddleware` generates or propagates `X-Correlation-Id`
- Correlation ID added to `Activity.Current.TraceId` (W3C `traceparent`)
- All log entries include `correlationId` structured property
- Error responses include `traceId` in ProblemDetails

---

## 7. Integration Health Checks

Exposed at `/health/ready`:

| Check | Target | Config |
|-------|--------|--------|
| `DatabaseConnectionPool` | SQL Server (primary) | Connection timeout check |
| `ReadReplica` | SQL Server (read replica) | Optional |
| `Cache` | Redis | Ping check |
| `RateLimit` | Redis | Ping check (same instance) |
| `RabbitMq` | RabbitMQ | Connection check |
| `SendGrid` | SendGrid API | Connectivity check |
| `Elasticsearch` | Elasticsearch | Cluster health |
| `Outbox` | SQL Server | Pending message count + last processed time |
| `CircuitBreaker` | Custom | Integration circuit states |

---

## 8. Integration Risk Summary

| Integration | Risk | Severity | Mitigation |
|-------------|------|----------|-----------|
| SendGrid | Downtime = no transactional emails | High | SMTP fallback; no retry beyond Outbox |
| Redis | Downtime = no rate limiting, no backplane, no chat sequence | High | In-memory cache fallback; no chat fallback |
| SQL Server | Downtime = total outage | Critical | Connection pool, retry policy, read replica |
| Elasticsearch | Downtime = degraded search (DB fallback) | Low | DB fallback search |
| RabbitMQ | Disabled = no async cross-process messaging | Medium | Feature-flagged; in-process Outbox covers most cases |
| Sentry | Downtime = no error tracking | Low | Non-blocking; conditional init |
| File Storage | Downtime = no uploads/downloads | Medium | Pre-signed URL generation also fails |
| OTel Collector | Downtime = no distributed traces | Low | Non-blocking; traces dropped |
