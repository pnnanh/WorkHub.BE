# WorkHub.BE — Request Lifecycle

## 1. REST Request — Complete Lifecycle

### 1.1 Middleware Traversal (inbound)

A request to `POST /api/v1/organizations/{orgId}/tasks` traces through:

```
Client → Kestrel (TLS termination)
       → ResponseCompressionMiddleware (production)
       → SecurityHeadersMiddleware
           Sets: Strict-Transport-Security, X-Content-Type-Options,
                 X-Frame-Options, Content-Security-Policy, Permissions-Policy
       → RequestResponseLoggingMiddleware
           Logs: method, path, query string, body (sanitized), correlation ID
       → ExceptionHandlerMiddleware
           Catches: any unhandled exception → GlobalExceptionHandler → ProblemDetails (RFC 7807)
       → HttpsRedirectionMiddleware (HTTP→HTTPS 307)
       → CorsMiddleware
           Checks: Origin against allowed list; adds CORS response headers
       → CorrelationIdMiddleware
           Reads: X-Correlation-Id header (or generates new GUID)
           Sets: Activity.Current.TraceId, response header X-Correlation-Id
       → SessionMiddleware (if session enabled in config)
       → MetricsMiddleware
           Records: request start timestamp, endpoint name, HTTP method
       → RateLimitingMiddleware
           Checks: Redis distributed rate limit for this user+endpoint
           Rejects: 429 Too Many Requests if limit exceeded
           Limits: 100 req/min default; /api/v1/auth=10/min; /api/v1/search=30/min
       → AuthenticationMiddleware
           Validates: JWT Bearer token (HS256, signature + expiry)
           Sets: ClaimsPrincipal on HttpContext.User
       → TokenValidationMiddleware
           Checks 1: Is individual token blacklisted? (Redis key: tokens:blacklist:{jti})
           Checks 2: Is user-level revocation active? (Redis key: tokens:user:{userId}:revoke-before)
           Checks 3: Is user account active? (via IUserIdentityIntegrationService)
           Rejects: 401 if any check fails
       → OrganizationContextMiddleware
           Extracts orgId: X-Organization-Id header → route param → query param
           Exempts: /api/v1/auth, /api/v1/users/me, /api/v1/notifications, /graphql, /health
           Resolves: org existence via IOrganizationMembershipIntegrationService
           Sets: IOrganizationContext (scoped, injectable)
           Rejects: 400 if required but missing; 404 if org not found
       → AuthorizationMiddleware
           Checks: permission policies (e.g., policy "task:create")
           Runs: PermissionAuthorizationHandler → reads permissions from cache
           Rejects: 403 if permission not held
```

### 1.2 Controller Entry

```csharp
// TasksController.cs (thin controller)
[HttpPost]
[RequirePermission("task:create")]
public async Task<IActionResult> CreateTask(
    [FromRoute] Guid orgId,
    [FromBody] CreateTaskRequest request,
    CancellationToken ct)
{
    var command = new CreateTaskCommand(orgId, UserId, request.Title, ...);
    var result = await _sender.Send(command, ct);
    return result.ToActionResult(StatusCodes.Status201Created);
}
```

### 1.3 Request Sender Pipeline

`IRequestSender.Send<TCommand, TResult>(command, ct)` executes:

```
CustomRequestSender.Send()
  ├─ 1. SystemGuardBehavior
  │     Checks: IRequiresOrganizationContext → validates IOrganizationContext is set
  │     Checks: IBypassOrganizationScope → skips org check for admin operations
  │
  ├─ 2. IdempotencyBehavior (if command implements IIdempotencyRequest)
  │     Reads: command.IdempotencyKey (nullable Guid)
  │     Checks: IIdempotencyStore.HasProcessedAsync(key, handlerType)
  │     Short-circuits: returns cached result if already processed
  │
  ├─ 3. ValidationBehavior
  │     Resolves: all IValidator<TCommand> from DI
  │     Runs: FluentValidation.ValidateAsync()
  │     Returns: Result.Failure(ValidationError) if invalid
  │
  └─ 4. Handler Execution
        CreateTaskCommandHandler.Handle(command, ct)
          ├─ Authorization: check caller is org member (IOrganizationMembershipIntegrationService)
          ├─ Domain: Task.Create(orgId, title, ...) → raises TaskCreatedDomainEvent
          ├─ Repository: await _taskRepository.AddAsync(task, ct)
          ├─ Persistence: SaveChanges() → OutboxInterceptor captures domain events
          │                              → Outbox row inserted atomically
          └─ Returns: Result<TaskId>.Success(task.Id)
```

### 1.4 Repository + EF Core

```
TaskRepository.AddAsync(task, ct)
  └─ _dbContext.Tasks.Add(task)

TasksDbContext.SaveChangesAsync()
  ├─ OutboxInterceptor.SavingChangesAsync()
  │   ├─ Collects: all AggregateRoot.DomainEvents from tracked entities
  │   ├─ Serializes: events to JSON
  │   └─ Inserts: OutboxMessage rows (Priority, Type, Payload, CreatedAt)
  ├─ OrganizationFilterAuditInterceptor (audit touch)
  └─ SQL Server: atomic commit (Tasks INSERT + OutboxMessages INSERT)
```

### 1.5 Response Serialization

```
Result<TaskId>.Success(taskId)
  → result.ToActionResult(201)
  → IActionResult: CreatedAtRouteResult or OkObjectResult
  → JSON serialization (System.Text.Json, camelCase, enum-as-string)
  → PaginationHeaderFilter writes X-Total-Count, X-Page-Number, X-Page-Size headers (if paginated)
  → CORS headers added by CorsMiddleware
  → Compression applied (Brotli/Gzip, production)
```

### 1.6 Async Continuation (Outbox)

After HTTP response is sent:

```
OutboxBackgroundService (WorkHub.OutboxWorker)
  ├─ Polls: outbox.OutboxMessages WHERE ProcessedAt IS NULL
  ├─ Batch: up to N messages per iteration (configured)
  ├─ For each message:
  │   ├─ OutboxProcessor.ProcessAsync(message, ct)
  │   ├─ Deserializes: event payload (System.Text.Json)
  │   ├─ Resolves: all IDomainEventHandler<TEvent> from DI
  │   ├─ Executes: each handler sequentially
  │   │   ├─ TaskCreatedIntegrationEventHandler (Notifications module)
  │   │   │   ├─ IdempotencyCheck: IIdempotencyStore.HasProcessedAsync(messageId, handlerType)
  │   │   │   ├─ Creates: Notification aggregate
  │   │   │   ├─ Saves: NotificationsDbContext
  │   │   │   └─ Pushes: IRealtimeEventPublisher.PublishAsync(NotificationReceived, userId)
  │   │   └─ AuditLogHandler (AuditLog module)
  │   │       ├─ Creates: AuditEntry
  │   │       └─ Saves: AuditLogDbContext
  │   └─ Updates: OutboxMessage.ProcessedAt = UtcNow
  └─ Sleeps: configured polling interval
```

---

## 2. GraphQL Request Lifecycle

```
POST /graphql
  → ExceptionHandlerMiddleware (wraps HotChocolate errors)
  → AuthenticationMiddleware (JWT from Authorization header)
  → TokenValidationMiddleware
  → HotChocolate GraphQL Server
      ├─ Query parsing + validation
      ├─ Cost analysis (MaxFieldCost: 200; 30s timeout)
      ├─ Resolver execution
      │   ├─ Uses DataLoaders (Users, Teams, Meetings, Tasks, Organizations)
      │   │   → batches N+1 queries into single DB round-trips
      │   ├─ Authorization: [Authorize] attributes on resolvers
      │   └─ Returns: DTO objects (never domain entities)
      └─ Response: JSON (errors + data)
```

---

## 3. SignalR Request Lifecycle

```
WebSocket /hubs/chat
  → AuthenticationMiddleware (JWT from query string: ?access_token=...)
  → TokenValidationMiddleware
  → ChatHub.OnConnectedAsync()
      ├─ IConnectionTracker.RegisterConnectionAsync(userId, connectionId)
      ├─ IUserPresenceService.SetOnlineAsync(userId)
      └─ Broadcasts: UserPresenceChanged to room members

Hub Method Invocation (client calls Hub.SendMessage):
  → HubRateLimitingFilter.InvokeMethodAsync()
      ├─ Checks: Redis rate limit for userId + hub + method
      └─ Rejects: 429 if exceeded
  → ChatHub.SendMessage(roomId, content, clientMessageId)
      ├─ IRequestSender.Send(new SendMessageCommand(...))
      │   └─ (same CQRS pipeline as REST)
      └─ SignalR: Clients.Group(roomId).SendAsync("MessageReceived", messageDto)

Hub Disconnect:
  → ChatHub.OnDisconnectedAsync()
      ├─ IConnectionTracker.UnregisterConnectionAsync(userId, connectionId)
      ├─ IUserPresenceService.SetOfflineAsync(userId) (if no other connections)
      └─ Broadcasts: UserPresenceChanged
```

---

## 4. Error Handling and Result Mapping

All commands/queries return `Result` or `Result<T>`. The `ToActionResult()` extension maps:

| ErrorType | HTTP Status |
|-----------|-------------|
| None (success) | 200 OK / 201 Created |
| Validation | 400 Bad Request |
| NotFound | 404 Not Found |
| Conflict | 409 Conflict |
| Unauthorized | 401 Unauthorized |
| Forbidden | 403 Forbidden |
| Internal | 500 Internal Server Error |

Unhandled exceptions bypass the `Result` pipeline and are caught by `GlobalExceptionHandler`:
- Returns `ProblemDetails` with `traceId` (correlation ID)
- Logs structured error with stack trace
- Reports to Sentry with context

---

## 5. Auth-Exempt Routes

The following routes bypass OrganizationContextMiddleware and some auth checks:
- `/api/v1/auth/**` — all auth operations
- `/api/v1/users/me` — current user profile (needs auth, no org context)
- `/api/v1/notifications` — notification list (user-scoped, not org-scoped)
- `/api/v1/admin/**` — admin operations (use `IBypassOrganizationScope`)
- `/graphql` — org context resolved per-resolver if needed
- `/health/**` — health probes (no auth)
- `/swagger/**` — API docs (development only)
- `/hubs/**` — SignalR (org context resolved per-hub-method)
