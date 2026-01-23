# Advanced Features

This document covers the advanced architectural patterns and features implemented in the WorkHub Backend, including the Outbox Pattern, Background Services, Caching, and more.

---

## ?? Outbox Pattern

The Outbox Pattern ensures reliable event publishing by persisting domain events atomically with business data before publishing them asynchronously.

### Why Outbox Pattern?

**Problem:**
- Publishing events after database commit can fail (network issues, service down)
- Database changes succeed but events are lost
- Inconsistent state between services

**Solution:**
- Store events in the same database transaction as business data
- Background process publishes events asynchronously
- Retry mechanism for failed deliveries
- Guaranteed at-least-once delivery

### Architecture

```
???????????????????????????????????????????????????????????????????????????
?                         APPLICATION FLOW                                 ?
???????????????????????????????????????????????????????????????????????????
?                                                                         ?
?   ????????????     ????????????????     ???????????????????            ?
?   ? Command  ???????   Handler    ???????    Aggregate    ?            ?
?   ????????????     ????????????????     ? RaiseDomainEvent?            ?
?                                         ???????????????????            ?
?                                                  ?                      ?
?                                         ???????????????????            ?
?                                         ?  SaveChanges    ?            ?
?                                         ???????????????????            ?
?                                                  ?                      ?
?   ??????????????????????????????????????????????????????????????????   ?
?   ?                    OutboxInterceptor                            ?   ?
?   ?  1. Collect domain events from aggregates                      ?   ?
?   ?  2. Serialize to OutboxMessage                                 ?   ?
?   ?  3. Save in SAME transaction                                   ?   ?
?   ??????????????????????????????????????????????????????????????????   ?
?                                                 ?                      ?
?                              ???????????????????????????????????????   ?
?                              ?         Database                     ?   ?
?                              ?  ?????????????? ??????????????????  ?   ?
?                              ?  ? Business   ? ? outbox.        ?  ?   ?
?                              ?  ? Tables     ? ? OutboxMessages ?  ?   ?
?                              ?  ?????????????? ??????????????????  ?   ?
?                              ????????????????????????????????????????   ?
?                                                                         ?
???????????????????????????????????????????????????????????????????????????

???????????????????????????????????????????????????????????????????????????
?                    BACKGROUND PROCESSING (Worker Service)               ?
???????????????????????????????????????????????????????????????????????????
?                                                                         ?
?   ??????????????????????????                                           ?
?   ? OutboxBackgroundService? (runs every 5 seconds)                    ?
?   ??????????????????????????                                           ?
?               ?                                                         ?
?   ??????????????????????????     ???????????????????????????????       ?
?   ?   OutboxProcessor      ??????? Get unprocessed messages    ?       ?
?   ??????????????????????????     ???????????????????????????????       ?
?               ?                                                         ?
?   ??????????????????????????                                           ?
?   ? For each message:      ?                                           ?
?   ? 1. Deserialize event   ?                                           ?
?   ? 2. Publish via MediatR ?????? INotificationHandler<TEvent>         ?
?   ? 3. Mark as processed   ?                                           ?
?   ? 4. Handle errors/retry ?                                           ?
?   ??????????????????????????                                           ?
?                                                                         ?
???????????????????????????????????????????????????????????????????????????
```

### Key Components

#### 1. OutboxInterceptor
Intercepts EF Core SaveChanges to capture domain events:

```csharp
// Location: src/BuildingBlocks/Persistence/OutboxInterceptor.cs
public sealed class OutboxInterceptor : SaveChangesInterceptor
{
    public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        var dbContext = eventData.Context;
        
        // 1. Collect domain events from all aggregates
        var outboxMessages = ConvertDomainEventsToOutboxMessages(dbContext);
        
        // 2. Persist in same transaction
        await PersistOutboxMessagesAsync(dbContext, outboxMessages, cancellationToken);
        
        return await base.SavingChangesAsync(eventData, result, cancellationToken);
    }
}
```

#### 2. OutboxMessage
The persisted event record:

```csharp
// Location: src/BuildingBlocks/Outbox/OutboxMessage.cs
public sealed class OutboxMessage
{
    public Guid MessageId { get; private set; }
    public string AggregateType { get; private set; }    // e.g., "Tasks.Domain.Aggregates.TaskEntity"
    public string AggregateId { get; private set; }      // Entity ID
    public string EventType { get; private set; }        // e.g., "Tasks.Domain.Events.TaskCreatedDomainEvent"
    public string EventData { get; private set; }        // JSON serialized event
    public string? CorrelationId { get; private set; }   // Request correlation
    public DateTime OccurredOn { get; private set; }
    public DateTime? ProcessedOn { get; private set; }
    public int RetryCount { get; private set; }
    public string? Error { get; private set; }
}
```

#### 3. OutboxProcessor
Processes messages in batches:

```csharp
// Location: src/BuildingBlocks/Outbox/OutboxProcessor.cs
public sealed class OutboxProcessor
{
    public async Task ProcessAsync(CancellationToken cancellationToken = default)
    {
        var messages = await _outboxRepository.GetUnprocessedAsync(_options.BatchSize, cancellationToken);

        foreach (var message in messages)
        {
            if (message.RetryCount >= _options.MaxRetryAttempts)
            {
                _logger.LogCritical("Poison message: {MessageId}", message.MessageId);
                continue;
            }

            try
            {
                // Deserialize and publish
                var domainEvent = JsonSerializer.Deserialize(message.EventData, eventType);
                await _publisher.Publish(domainEvent, cancellationToken);
                message.MarkAsProcessed();
            }
            catch (Exception ex)
            {
                message.MarkAsFailed(ex.Message);
            }

            await _outboxRepository.UpdateAsync(message, cancellationToken);
        }
    }
}
```

#### 4. OutboxBackgroundService
Background worker that polls for messages:

```csharp
// Location: src/WorkHub.OutboxWorker/OutboxBackgroundService.cs
public sealed class OutboxBackgroundService : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            await _processor.ProcessAsync(stoppingToken);
            
            // Cleanup hourly
            if (ShouldRunCleanup())
                await _processor.CleanupAsync(stoppingToken);
            
            await Task.Delay(TimeSpan.FromSeconds(_options.ProcessingIntervalSeconds), stoppingToken);
        }
    }
}
```

### Configuration

```json
// appsettings.json
{
  "Outbox": {
    "ProcessingIntervalSeconds": 5,
    "BatchSize": 100,
    "MaxRetryAttempts": 5,
    "RetentionDays": 7
  }
}
```

---

## ?? Idempotency

Ensures event handlers process each message exactly once, even with retries.

### Implementation

```csharp
// Location: src/BuildingBlocks/Idempotency/IIdempotencyStore.cs
public interface IIdempotencyStore
{
    Task<bool> HasProcessedAsync(Guid messageId, string handlerType, CancellationToken ct);
    Task MarkAsProcessedAsync(Guid messageId, string handlerType, string? data, CancellationToken ct);
    Task MarkAsFailedAsync(Guid messageId, string handlerType, string error, CancellationToken ct);
}
```

### Usage in Event Handlers

```csharp
public class TaskAssignedNotificationHandler : INotificationHandler<TaskAssignedDomainEvent>
{
    private readonly IIdempotencyStore _idempotency;

    public async Task Handle(TaskAssignedDomainEvent notification, CancellationToken ct)
    {
        var messageId = notification.EventId;
        var handlerType = nameof(TaskAssignedNotificationHandler);

        // Check if already processed
        if (await _idempotency.HasProcessedAsync(messageId, handlerType, ct))
        {
            _logger.LogInformation("Duplicate event {MessageId}, skipping", messageId);
            return;
        }

        // Process the event
        await CreateNotificationForAssignee(notification, ct);

        // Mark as processed
        await _idempotency.MarkAsProcessedAsync(messageId, handlerType, null, ct);
    }
}
```

### Database Schema

```sql
CREATE TABLE outbox.ProcessedMessages (
    Id UNIQUEIDENTIFIER PRIMARY KEY,
    MessageId UNIQUEIDENTIFIER NOT NULL,
    HandlerType NVARCHAR(500) NOT NULL,
    ProcessedAt DATETIME2 NOT NULL,
    Data NVARCHAR(MAX) NULL,
    Error NVARCHAR(MAX) NULL,
    CONSTRAINT UQ_ProcessedMessages UNIQUE (MessageId, HandlerType)
);
```

---

## ? Background Services

The `WorkHub.OutboxWorker` project contains background services for various tasks.

### Service Overview

| Service | Purpose | Schedule |
|---------|---------|----------|
| `OutboxBackgroundService` | Process domain events | Every 5 seconds |
| `CleanupBackgroundService` | Clean old data | Every hour |
| `ReminderBackgroundService` | Send reminders | Every minute |

### CleanupBackgroundService

```csharp
// Location: src/WorkHub.OutboxWorker/BackgroundServices/CleanupBackgroundService.cs
public sealed class CleanupBackgroundService : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            await _cleanupService.CleanupAsync(stoppingToken);
            await Task.Delay(TimeSpan.FromHours(1), stoppingToken);
        }
    }
}
```

### ReminderBackgroundService

```csharp
// Location: src/WorkHub.OutboxWorker/BackgroundServices/ReminderBackgroundService.cs
public sealed class ReminderBackgroundService : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            await _reminderService.ProcessDueRemindersAsync(stoppingToken);
            await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken);
        }
    }
}
```

---

## ?? Caching

Redis-based distributed caching for improved performance.

### Cache Service

```csharp
// Location: src/Infrastructure/Caching/ICacheService.cs
public interface ICacheService
{
    Task<T?> GetAsync<T>(string key, CancellationToken ct = default);
    Task SetAsync<T>(string key, T value, TimeSpan? expiration = null, CancellationToken ct = default);
    Task RemoveAsync(string key, CancellationToken ct = default);
    Task RemoveByPrefixAsync(string prefix, CancellationToken ct = default);
}
```

### Cached Query Pattern

Mark queries as cacheable:

```csharp
// Query definition
public record GetTaskDetailsQuery(Guid TaskId) : IQuery<Result<TaskDetailsDto>>, ICachedQuery
{
    public string CacheKey => $"task:{TaskId}";
    public TimeSpan? Expiration => TimeSpan.FromMinutes(5);
}
```

### Cache Decorator

Automatically caches query results:

```csharp
// Location: src/Infrastructure/Decorators/CachedQueryDecorator.cs
public class CachedQueryDecorator<TQuery, TResponse> : IQueryHandler<TQuery, TResponse>
    where TQuery : IQuery<TResponse>, ICachedQuery
{
    public async Task<TResponse> Handle(TQuery query, CancellationToken ct)
    {
        // Try get from cache
        var cached = await _cache.GetAsync<TResponse>(query.CacheKey, ct);
        if (cached is not null)
            return cached;

        // Execute query
        var result = await _inner.Handle(query, ct);

        // Cache result
        await _cache.SetAsync(query.CacheKey, result, query.Expiration, ct);

        return result;
    }
}
```

### Cache Invalidation

```csharp
// Location: src/Infrastructure/Caching/ICacheInvalidationService.cs
public interface ICacheInvalidationService
{
    Task InvalidateTaskAsync(Guid taskId, CancellationToken ct = default);
    Task InvalidateTeamAsync(Guid teamId, CancellationToken ct = default);
    Task InvalidateUserAsync(Guid userId, CancellationToken ct = default);
}
```

### Cache Keys Convention

```csharp
// Location: src/Infrastructure/Caching/CacheKeys.cs
public static class CacheKeys
{
    public static string Task(Guid id) => $"task:{id}";
    public static string TaskList(Guid orgId) => $"tasks:org:{orgId}";
    public static string User(Guid id) => $"user:{id}";
    public static string Team(Guid id) => $"team:{id}";
    public static string TeamMembers(Guid teamId) => $"team:{teamId}:members";
}
```

---

## ? Validation Pipeline

Automatic validation using FluentValidation with MediatR pipeline behavior.

### ValidationBehavior

```csharp
// Location: src/BuildingBlocks/Validation/ValidationBehavior.cs
public class ValidationBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    where TRequest : IRequest<TResponse>
    where TResponse : Result
{
    private readonly IEnumerable<IValidator<TRequest>> _validators;

    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        if (!_validators.Any())
            return await next();

        var context = new ValidationContext<TRequest>(request);
        var validationResults = await Task.WhenAll(
            _validators.Select(v => v.ValidateAsync(context, cancellationToken)));

        var failures = validationResults
            .Where(r => !r.IsValid)
            .SelectMany(r => r.Errors)
            .ToList();

        if (failures.Any())
        {
            var errorMessage = string.Join("; ", failures.Select(f => f.ErrorMessage));
            return (TResponse)(object)Result.Failure(Error.Validation("Validation.Failed", errorMessage));
        }

        return await next();
    }
}
```

### Creating Validators

```csharp
// Example: src/Modules/Tasks/Tasks.Application/Commands/CreateTask/CreateTaskCommandValidator.cs
public class CreateTaskCommandValidator : AbstractValidator<CreateTaskCommand>
{
    public CreateTaskCommandValidator()
    {
        RuleFor(x => x.Title)
            .NotEmpty().WithMessage("Title is required")
            .MaximumLength(200).WithMessage("Title cannot exceed 200 characters");

        RuleFor(x => x.OrganizationId)
            .NotEmpty().WithMessage("Organization is required");

        RuleFor(x => x.DueDate)
            .GreaterThan(DateTime.UtcNow).WithMessage("Due date must be in the future")
            .When(x => x.DueDate.HasValue);

        RuleFor(x => x.Priority)
            .IsInEnum().WithMessage("Invalid priority value");
    }
}
```

---

## ?? Security Features

### Token Blacklisting

Revoke tokens on logout:

```csharp
// Location: src/Infrastructure/Security/TokenBlacklistService.cs
public interface ITokenBlacklistService
{
    Task BlacklistTokenAsync(string token, DateTime expiresAt, CancellationToken ct = default);
    Task<bool> IsBlacklistedAsync(string token, CancellationToken ct = default);
}
```

### Security Headers Middleware

```csharp
// Location: src/WebApi/Middlewares/SecurityHeadersMiddleware.cs
app.Use(async (context, next) =>
{
    context.Response.Headers.Add("X-Content-Type-Options", "nosniff");
    context.Response.Headers.Add("X-Frame-Options", "DENY");
    context.Response.Headers.Add("X-XSS-Protection", "1; mode=block");
    context.Response.Headers.Add("Referrer-Policy", "strict-origin-when-cross-origin");
    context.Response.Headers.Add("Content-Security-Policy", "default-src 'self'");
    await next();
});
```

### Permission-Based Authorization

```csharp
// Location: src/SharedKernel/Authorization/Permissions.cs
public static class Permissions
{
    public const string TaskCreate = "task:create";
    public const string TaskRead = "task:read";
    public const string TaskUpdate = "task:update";
    public const string TaskDelete = "task:delete";
    public const string TaskAssign = "task:assign";
    // ... more permissions
}
```

Usage in controllers:
```csharp
[HttpPost]
[Authorize(Policy = Permissions.TaskCreate)]
public async Task<IActionResult> CreateTask([FromBody] CreateTaskRequest request)
```

---

## ?? Error Handling

### Result Pattern

```csharp
// Success
return Result.Success(taskId);
return Result<TaskDto>.Success(dto);

// Failure
return Result.Failure(Error.NotFound("Task.NotFound", "Task not found"));
return Result.Failure(Error.Validation("Task.InvalidStatus", "Invalid status transition"));
return Result.Failure(Error.Conflict("Task.AlreadyCompleted", "Task is already completed"));
```

### Error Types

```csharp
// Location: src/BuildingBlocks/Result/ErrorType.cs
public enum ErrorType
{
    None,
    Validation,
    NotFound,
    Conflict,
    Unauthorized,
    Forbidden,
    Internal
}
```

### Global Exception Handler

```csharp
// Location: src/WebApi/Middlewares/GlobalExceptionHandler.cs
public sealed class GlobalExceptionHandler : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var (statusCode, error) = exception switch
        {
            UnauthorizedAccessException => (401, Error.Unauthorized(...)),
            _ => (500, Error.Internal(...))
        };

        var problemDetails = new ProblemDetails
        {
            Status = statusCode,
            Title = GetTitle(error.Type),
            Detail = error.Message,
            Instance = httpContext.Request.Path
        };

        await httpContext.Response.WriteAsJsonAsync(problemDetails, cancellationToken);
        return true;
    }
}
```

---

## ?? Observability

### Structured Logging (Serilog)

```csharp
// Configuration in Program.cs
builder.Host.UseSerilog((context, configuration) =>
    configuration.ReadFrom.Configuration(context.Configuration));
```

```json
// appsettings.json
{
  "Serilog": {
    "MinimumLevel": {
      "Default": "Information",
      "Override": {
        "Microsoft": "Warning",
        "System": "Warning"
      }
    },
    "WriteTo": [
      { "Name": "Console" },
      { "Name": "File", "Args": { "path": "logs/log-.txt", "rollingInterval": "Day" } }
    ],
    "Enrich": ["FromLogContext", "WithMachineName", "WithThreadId"]
  }
}
```

### Correlation ID Middleware

```csharp
// Location: src/WebApi/Middlewares/CorrelationIdMiddleware.cs
app.Use(async (context, next) =>
{
    var correlationId = context.Request.Headers["X-Correlation-ID"].FirstOrDefault()
        ?? Guid.NewGuid().ToString();
    
    context.Response.Headers["X-Correlation-ID"] = correlationId;
    using (LogContext.PushProperty("CorrelationId", correlationId))
    {
        await next();
    }
});
```

### Health Checks

```csharp
// Location: src/WebApi/HealthChecks/
app.MapHealthChecks("/health", new HealthCheckOptions
{
    ResponseWriter = UIResponseWriter.WriteHealthCheckUIResponse
});
```

---

*Last Updated: 2025*
