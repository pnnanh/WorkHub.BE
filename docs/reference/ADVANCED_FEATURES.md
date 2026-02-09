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
| `ScheduledJobBackgroundService` | Process scheduled jobs | Every 30 seconds |
| `CleanupBackgroundService` | Clean old data | Every hour |
| `ReminderBackgroundService` | Send reminders (legacy) | Every minute |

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

## ?? Scheduled Jobs Pattern

The Scheduled Jobs pattern provides runtime job scheduling, following the same architecture as the Outbox pattern. This allows scheduling jobs (like reminders) to run at specific times without external dependencies like Hangfire.

### Architecture

```
???????????????????????????????????????????????????????????????????????????
?                         SCHEDULING FLOW                                  ?
???????????????????????????????????????????????????????????????????????????
?                                                                         ?
?   ????????????     ??????????????????????     ???????????????????????? ?
?   ?  WebApi  ??????? IJobSchedulingService???????   ScheduledJobs    ? ?
?   ? Schedule ?     ?  ScheduleAsync()   ?     ?      Table          ? ?
?   ?   Job    ?     ??????????????????????     ???????????????????????? ?
?   ????????????                                                         ?
?                                                                         ?
???????????????????????????????????????????????????????????????????????????

???????????????????????????????????????????????????????????????????????????
?               PROCESSING FLOW (Worker Service)                          ?
???????????????????????????????????????????????????????????????????????????
?                                                                         ?
?   ???????????????????????????????                                      ?
?   ? ScheduledJobBackgroundService? (runs every 30 seconds)             ?
?   ???????????????????????????????                                      ?
?               ?                                                         ?
?   ???????????????????????????????     ???????????????????????????????? ?
?   ?  ScheduledJobProcessor     ???????  Get due jobs (ScheduledAt   ? ?
?   ???????????????????????????????     ?  <= DateTime.UtcNow)         ? ?
?               ?                        ???????????????????????????????? ?
?   ???????????????????????????????                                      ?
?   ? For each job:               ?                                      ?
?   ? 1. Find handler by JobType  ??????? IScheduledJobHandler          ?
?   ? 2. Execute handler          ?                                      ?
?   ? 3. Mark as completed/failed ?                                      ?
?   ? 4. Retry with backoff       ?                                      ?
?   ???????????????????????????????                                      ?
?                                                                         ?
???????????????????????????????????????????????????????????????????????????
```

### Key Components

#### 1. ScheduledJob Entity

```csharp
// Location: src/BuildingBlocks/ScheduledJobs/ScheduledJob.cs
public sealed class ScheduledJob
{
    public Guid Id { get; private set; }
    public string JobType { get; set; }           // e.g., "task.reminder"
    public string Payload { get; set; }            // JSON serialized data
    public DateTime ScheduledAt { get; set; }      // When to execute
    public DateTime CreatedAt { get; private set; }
    public DateTime? CompletedAt { get; set; }
    public ScheduledJobStatus Status { get; set; }
    public int RetryCount { get; set; }
    public int MaxRetries { get; set; } = 3;
    public string? ErrorMessage { get; set; }
    public int Priority { get; set; } = 100;       // Lower = higher priority
    public Guid? EntityId { get; set; }            // Related entity (e.g., MeetingId)
    public string? EntityType { get; set; }

    public void MarkAsFailed(string errorMessage)
    {
        RetryCount++;
        ErrorMessage = errorMessage;
        
        if (RetryCount >= MaxRetries)
        {
            Status = ScheduledJobStatus.Failed;
        }
        else
        {
            // Exponential backoff: 1min, 4min, 9min
            Status = ScheduledJobStatus.Pending;
            ScheduledAt = DateTime.UtcNow.AddMinutes(RetryCount * RetryCount);
        }
    }
}
```

#### 2. Job Handler Interface

```csharp
// Location: src/BuildingBlocks/ScheduledJobs/IScheduledJobHandler.cs
public interface IScheduledJobHandler
{
    string JobType { get; }
    Task HandleAsync(ScheduledJob job, CancellationToken cancellationToken = default);
}

public static class JobTypes
{
    public const string TaskReminder = "task.reminder";
    public const string MeetingReminder = "meeting.reminder";
    public const string EmailNotification = "email.notification";
}
```

#### 3. Job Scheduling Service (API Layer)

```csharp
// Location: src/Infrastructure/BackgroundJobs/JobSchedulingService.cs
public interface IJobSchedulingService
{
    Task<Guid> ScheduleAsync<TPayload>(
        string jobType,
        TPayload payload,
        DateTime scheduledAt,
        int priority = 100,
        Guid? entityId = null,
        string? entityType = null,
        CancellationToken ct = default) where TPayload : class;

    Task<Guid> ScheduleAfterAsync<TPayload>(
        string jobType,
        TPayload payload,
        TimeSpan delay,
        ...) where TPayload : class;

    Task CancelAsync(Guid jobId, CancellationToken ct = default);
    Task CancelForEntityAsync(string entityType, Guid entityId, CancellationToken ct = default);
}
```

#### 4. Scheduled Job Processor

```csharp
// Location: src/BuildingBlocks/ScheduledJobs/ScheduledJobProcessor.cs
public sealed class ScheduledJobProcessor
{
    public async Task<int> ProcessAsync(int batchSize, CancellationToken ct)
    {
        var dueJobs = await _repository.GetDueJobsAsync(batchSize, ct);
        var handlers = _serviceProvider.GetServices<IScheduledJobHandler>()
            .ToDictionary(h => h.JobType);

        foreach (var job in dueJobs)
        {
            job.MarkAsProcessing();
            await _repository.UpdateAsync(job, ct);

            if (!handlers.TryGetValue(job.JobType, out var handler))
            {
                job.MarkAsFailed($"No handler for: {job.JobType}");
                continue;
            }

            try
            {
                await handler.HandleAsync(job, ct);
                job.MarkAsCompleted();
            }
            catch (Exception ex)
            {
                job.MarkAsFailed(ex.Message);
            }

            await _repository.UpdateAsync(job, ct);
        }
        return dueJobs.Count;
    }
}
```

#### 5. Example Handler

```csharp
// Location: src/WorkHub.OutboxWorker/Handlers/MeetingReminderHandler.cs
public sealed class MeetingReminderHandler : IScheduledJobHandler
{
    public string JobType => JobTypes.MeetingReminder;

    public async Task HandleAsync(ScheduledJob job, CancellationToken ct)
    {
        var payload = JsonSerializer.Deserialize<MeetingReminderPayload>(job.Payload);
        
        var emailMessage = new EmailMessage
        {
            To = payload.UserEmail,
            Subject = $"Reminder: '{payload.MeetingTitle}' starts soon",
            Body = BuildEmailBody(payload),
            IsHtml = true
        };

        await _emailService.SendEmailAsync(emailMessage, ct);
    }
}
```

### Usage Example

```csharp
// In MeetingService when creating a meeting
public async Task CreateMeetingAsync(Meeting meeting)
{
    await _dbContext.Meetings.AddAsync(meeting);
    await _dbContext.SaveChangesAsync();

    // Schedule reminder 15 minutes before meeting
    await _jobScheduler.ScheduleAsync(
        JobTypes.MeetingReminder,
        new MeetingReminderPayload(
            meeting.Id,
            meeting.OrganizerId,
            meeting.OrganizerEmail,
            meeting.Title,
            meeting.StartTime,
            meeting.Location,
            meeting.MeetingUrl),
        meeting.StartTime.AddMinutes(-15),
        priority: 50,
        entityId: meeting.Id,
        entityType: "Meeting");
}

// When meeting is cancelled, cancel the reminder
public async Task CancelMeetingAsync(Guid meetingId)
{
    await _jobScheduler.CancelForEntityAsync("Meeting", meetingId);
    // ... cancel meeting logic
}
```

### Configuration


```json
// appsettings.json
{
  "ScheduledJobs": {
    "ProcessingIntervalSeconds": 30,
    "BatchSize": 50,
    "CleanupRetentionDays": 7,
    "DefaultMaxRetries": 3
  }
}
```

### Comparison: Outbox vs Scheduled Jobs

| Aspect | Outbox Pattern | Scheduled Jobs |
|--------|---------------|----------------|
| **Purpose** | Reliable event publishing | Delayed/scheduled execution |
| **Trigger** | After domain event raised | At specific DateTime |
| **Processing** | ASAP after creation | At ScheduledAt time |
| **Use Cases** | Notifications, cross-module events | Reminders, scheduled reports |

---

## ?? Distributed Rate Limiting

Redis-backed distributed rate limiting for API protection across multiple instances.

### Implementation

```csharp
// Location: src/Infrastructure/RateLimiting/IDistributedRateLimiter.cs
public interface IDistributedRateLimiter
{
    Task<RateLimitResult> CheckRateLimitAsync(
        string key, 
        int maxRequests, 
        TimeSpan window,
        CancellationToken cancellationToken = default);
}

public record RateLimitResult(bool IsAllowed, int CurrentCount, int Limit);
```

### Redis Rate Limiter (Sliding Window)

```csharp
// Location: src/Infrastructure/RateLimiting/RedisRateLimiter.cs
public sealed class RedisRateLimiter : IDistributedRateLimiter
{
    public async Task<RateLimitResult> CheckRateLimitAsync(
        string key, int maxRequests, TimeSpan window, CancellationToken ct)
    {
        var db = _redis.GetDatabase();
        var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        var windowStart = now - (long)window.TotalSeconds;
        
        // Lua script for atomic sliding window operation
        var script = @"
            redis.call('ZREMRANGEBYSCORE', KEYS[1], '-inf', ARGV[1])
            local count = redis.call('ZCARD', KEYS[1])
            if count < tonumber(ARGV[2]) then
                redis.call('ZADD', KEYS[1], ARGV[3], ARGV[3])
                redis.call('EXPIRE', KEYS[1], ARGV[4])
                return {1, count + 1, tonumber(ARGV[2])}
            else
                return {0, count, tonumber(ARGV[2])}
            end
        ";

        var result = await db.ScriptEvaluateAsync(script, ...);
        return new RateLimitResult(
            IsAllowed: (int)result[0] == 1,
            CurrentCount: (int)result[1],
            Limit: (int)result[2]);
    }
}
```

### Rate Limiting Middleware

```csharp
// Location: src/WebApi/Middlewares/RateLimitingMiddleware.cs
public class RateLimitingMiddleware
{
    public async Task InvokeAsync(HttpContext context)
    {
        var key = GetRateLimitKey(context); // IP or UserId
        var limit = GetLimitForEndpoint(context.Request.Path);
        
        var result = await _rateLimiter.CheckRateLimitAsync(
            key, limit.MaxRequests, limit.Window);

        context.Response.Headers["X-RateLimit-Limit"] = result.Limit.ToString();
        context.Response.Headers["X-RateLimit-Remaining"] = 
            Math.Max(0, result.Limit - result.CurrentCount).ToString();

        if (!result.IsAllowed)
        {
            context.Response.StatusCode = 429; // Too Many Requests
            return;
        }

        await _next(context);
    }
}
```

### Configuration

```json
{
  "RateLimiting": {
    "EnableDistributed": true,
    "DefaultRequestsPerMinute": 100,
    "AuthRequestsPerMinute": 10,
    "FileUploadRequestsPerMinute": 20,
    "EnablePerUserLimiting": true,
    "EnablePerIpLimiting": true,
    "WhitelistedIps": []
  }
}
```

---

## ?? RabbitMQ Messaging

Async messaging infrastructure for decoupled, scalable event processing.

### Message Bus Interface

```csharp
// Location: src/BuildingBlocks/Messaging/IMessageBus.cs
public interface IMessageBus
{
    Task PublishAsync<T>(T message, CancellationToken ct = default) where T : class;
    Task PublishAsync<T>(T message, string routingKey, CancellationToken ct = default) where T : class;
}

// Location: src/BuildingBlocks/Messaging/IMessageConsumer.cs
public interface IMessageConsumer<TMessage> where TMessage : class
{
    Task HandleAsync(TMessage message, CancellationToken ct = default);
}
```

### RabbitMQ Message Bus

```csharp
// Location: src/Infrastructure/Messaging/RabbitMqMessageBus.cs
public sealed class RabbitMqMessageBus : IMessageBus
{
    private const string ExchangeName = "workhub.events";

    public async Task PublishAsync<T>(T message, string routingKey, CancellationToken ct)
    {
        var json = JsonSerializer.Serialize(message);
        var body = Encoding.UTF8.GetBytes(json);

        var properties = new BasicProperties
        {
            DeliveryMode = DeliveryModes.Persistent,
            ContentType = "application/json",
            MessageId = Guid.NewGuid().ToString()
        };

        await _channel.BasicPublishAsync(
            exchange: ExchangeName,
            routingKey: routingKey,
            basicProperties: properties,
            body: body,
            cancellationToken: ct);
    }
}
```

### Consumer Service

```csharp
// Location: src/Infrastructure/Messaging/RabbitMqConsumerService.cs
public sealed class RabbitMqConsumerService<TMessage> : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await _channel.QueueDeclareAsync(_queueName, durable: true, ...);
        await _channel.QueueBindAsync(_queueName, "workhub.events", typeof(TMessage).Name);

        var consumer = new AsyncEventingBasicConsumer(_channel);
        consumer.ReceivedAsync += async (model, ea) =>
        {
            var message = JsonSerializer.Deserialize<TMessage>(ea.Body.ToArray());
            
            using var scope = _scopeFactory.CreateScope();
            var handler = scope.ServiceProvider.GetRequiredService<IMessageConsumer<TMessage>>();
            
            await handler.HandleAsync(message, stoppingToken);
            await _channel.BasicAckAsync(ea.DeliveryTag, false, stoppingToken);
        };

        await _channel.BasicConsumeAsync(_queueName, autoAck: false, consumer: consumer);
    }
}
```

### Configuration

```json
{
  "RabbitMQ": {
    "HostName": "localhost",
    "Port": 5672,
    "UserName": "workhub",
    "Password": "workhub_secret",
    "VirtualHost": "/",
    "EventsExchange": "workhub.events",
    "PrefetchCount": 10
  }
}
```

---

## ??? Read Replica Support

Database read/write splitting for improved read scalability.

### Connection Router

```csharp
// Location: src/Infrastructure/Persistence/ConnectionRouter.cs
public interface IConnectionRouter
{
    string GetReadConnectionString();   // Routes to replica
    string GetWriteConnectionString();  // Routes to primary
    bool IsReadReplicaAvailable();
}

public sealed class ConnectionRouter : IConnectionRouter
{
    public string GetReadConnectionString()
    {
        if (!_options.EnableReadReplica || _readConnections.Count == 0)
            return GetWriteConnectionString();

        // Percentage-based routing for gradual rollout
        if (_options.ReadReplicaPercentage < 100)
        {
            var roll = _random.Next(100);
            if (roll >= _options.ReadReplicaPercentage)
                return GetWriteConnectionString();
        }

        // Round-robin load balancing
        return GetNextReplicaConnection();
    }
}
```

### Read-Only DbContext Base

```csharp
// Location: src/Infrastructure/Persistence/ReadWriteDbContextBase.cs
public abstract class ReadOnlyDbContextBase : DbContext, IReadOnlyDbContext
{
    protected ReadOnlyDbContextBase(DbContextOptions options) : base(options)
    {
        ChangeTracker.QueryTrackingBehavior = QueryTrackingBehavior.NoTracking;
        ChangeTracker.AutoDetectChangesEnabled = false;
    }

    public virtual IQueryable<T> Query<T>() where T : class
        => Set<T>().AsNoTracking();

    public override Task<int> SaveChangesAsync(CancellationToken ct = default)
        => throw new InvalidOperationException("Read-only context");
}
```

### Configuration

```json
{
  "Database": {
    "PrimaryConnection": "Server=primary;Database=WorkHub;...",
    "ReadReplicaConnection": "Server=replica;Database=WorkHub;...;ApplicationIntent=ReadOnly",
    "EnableReadReplica": true,
    "ReadReplicaPercentage": 100,
    "MaxReplicationLagSeconds": 5
  }
}
```

---

## ??? Tag-Based Cache Invalidation

Efficiently invalidate related cache entries using tags.

### Tagged Cache Service

```csharp
// Location: src/Infrastructure/Caching/ITaggedCacheService.cs
public interface ITaggedCacheService
{
    Task<T?> GetAsync<T>(string key, CancellationToken ct = default);
    
    Task SetAsync<T>(
        string key, 
        T value, 
        TimeSpan? expiration = null,
        string[]? tags = null,
        CancellationToken ct = default);
    
    Task InvalidateByTagAsync(string tag, CancellationToken ct = default);
}
```

### Usage

```csharp
// Cache with tags
await _taggedCache.SetAsync(
    $"user:{userId}:profile",
    userProfile,
    TimeSpan.FromMinutes(30),
    tags: new[] { CacheKeys.Tags.UserTag(userId), CacheKeys.Tags.OrganizationTag(orgId) });

// Invalidate all entries for a user
await _taggedCache.InvalidateByTagAsync(CacheKeys.Tags.UserTag(userId));
```

### Tag Key Conventions

```csharp
// Location: src/SharedKernel/Caching/CacheKeys.cs
public static class Tags
{
    public static string UserTag(Guid userId) => $"tag:user:{userId}";
    public static string OrganizationTag(Guid orgId) => $"tag:org:{orgId}";
    public static string TeamTag(Guid teamId) => $"tag:team:{teamId}";
    public static string TaskTag(Guid taskId) => $"tag:task:{taskId}";
}
```

---

## ?? Redis Session Store (Optional)

Redis-backed session state for scenarios requiring server-side session storage.

### Configuration

```json
{
  "Session": {
    "Enabled": false,
    "IdleTimeoutMinutes": 20,
    "CookieName": ".WorkHub.Session"
  }
}
```

### Program Registration

```csharp
// Location: src/WebApi/Program.cs
var sessionSection = builder.Configuration.GetSection("Session");
var sessionEnabled = sessionSection.GetValue<bool>("Enabled");
if (sessionEnabled)
{
    builder.Services.AddSession(options =>
    {
        options.IdleTimeout = TimeSpan.FromMinutes(sessionSection.GetValue<int>("IdleTimeoutMinutes", 20));
        options.Cookie.HttpOnly = true;
        options.Cookie.IsEssential = true;
        options.Cookie.Name = sessionSection.GetValue<string>("CookieName") ?? ".WorkHub.Session";
    });
}
```

### Middleware

```csharp
if (sessionEnabled)
{
    app.UseSession();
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

## ?? Feature Implementation Status

| Feature | Status | Location |
|---------|--------|----------|
| **Outbox Pattern** | ? Implemented | `BuildingBlocks/Outbox/` |
| **Scheduled Jobs** | ? Implemented | `BuildingBlocks/ScheduledJobs/` |
| **Redis Session Store** | ? Implemented (Optional) | `WebApi/Program.cs` |
| **Elasticsearch Search** | ? Implemented (Optional) | `Infrastructure/Search/` |
| **Distributed Rate Limiting** | ? Implemented | `Infrastructure/RateLimiting/` |
| **RabbitMQ Messaging** | ? Implemented | `Infrastructure/Messaging/` |
| **SignalR Redis Backplane** | ? Implemented | `WebApi/Program.cs` |
| **Tag-Based Caching** | ? Implemented | `Infrastructure/Caching/` |
| **Read Replica Support** | ? Implemented | `Infrastructure/Persistence/` |
| **Idempotency Store** | ? Implemented | `BuildingBlocks/Idempotency/` |
| **Cache Invalidation** | ? Implemented | `Infrastructure/Caching/` |

---

*Last Updated: February 2026*
