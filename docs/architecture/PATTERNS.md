# Architectural Patterns

**Advanced architectural patterns and implementation details for WorkHub Backend**

**Version:** 3.2.0  
**Last Updated:** February 2026

---

## ?? Table of Contents

1. [CQRS Pattern](#cqrs-pattern)
2. [Repository Pattern](#repository-pattern)
3. [Unit of Work Pattern](#unit-of-work-pattern)
4. [Domain Events Pattern](#domain-events-pattern)
5. [Outbox Pattern](#outbox-pattern)
6. [Result Pattern](#result-pattern)
7. [Specification Pattern](#specification-pattern)
8. [Decorator Pattern](#decorator-pattern)
9. [Strategy Pattern](#strategy-pattern)

---

## 1. CQRS Pattern

**Command Query Responsibility Segregation** - Separate read and write operations.

### Implementation

**Command (Write):**
```csharp
public sealed record CreateTaskCommand(
    string Title,
    string Description,
    Guid AssigneeId
) : ICommand<Result<Guid>>;

public sealed class CreateTaskCommandHandler : ICommandHandler<CreateTaskCommand, Result<Guid>>
{
    public async Task<Result<Guid>> Handle(CreateTaskCommand request, CancellationToken ct)
    {
        var task = TaskEntity.Create(request.Title, request.Description);
        await _repository.AddAsync(task, ct);
        await _unitOfWork.SaveChangesAsync(ct);
        return Result.Success(task.Id);
    }
}
```

**Query (Read):**
```csharp
public sealed record GetTaskDetailsQuery(Guid TaskId) : IQuery<Result<TaskDetailsDto>>;

public sealed class GetTaskDetailsQueryHandler : IQueryHandler<GetTaskDetailsQuery, Result<TaskDetailsDto>>
{
    public async Task<Result<TaskDetailsDto>> Handle(GetTaskDetailsQuery request, CancellationToken ct)
    {
        var task = await _readStore.GetTaskDetailsAsync(request.TaskId, ct);
        return task is null 
            ? Result.Failure<TaskDetailsDto>(Error.NotFound("Task.NotFound", "Task not found"))
            : Result.Success(task);
    }
}
```

### Benefits
- ? Clear separation of concerns
- ? Optimized read models
- ? Scalable (can scale reads/writes independently)

---

## 2. Repository Pattern

**Abstraction over data access** - Isolates domain from persistence.

### Implementation

**Interface (in Domain):**
```csharp
public interface ITaskRepository
{
    Task<TaskEntity?> GetByIdAsync(Guid id, CancellationToken ct);
    Task AddAsync(TaskEntity task, CancellationToken ct);
    Task UpdateAsync(TaskEntity task, CancellationToken ct);
    Task DeleteAsync(TaskEntity task, CancellationToken ct);
}
```

**Implementation (in Infrastructure):**
```csharp
public sealed class TaskRepository : ITaskRepository
{
    private readonly TasksDbContext _context;

    public async Task<TaskEntity?> GetByIdAsync(Guid id, CancellationToken ct)
    {
        return await _context.Tasks
            .Include(t => t.Comments)
            .FirstOrDefaultAsync(t => t.Id == id, ct);
    }

    public async Task AddAsync(TaskEntity task, CancellationToken ct)
    {
        await _context.Tasks.AddAsync(task, ct);
    }
}
```

### Benefits
- ? Domain doesn't depend on EF Core
- ? Testable (can mock repository)
- ? Can swap persistence technology

---

## 3. Unit of Work Pattern

**Maintains a list of objects affected by a business transaction** - Coordinates writing changes.

### Implementation

```csharp
// Interface
public interface IUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken ct = default);
}

// Implementation (DbContext IS the Unit of Work)
public sealed class TasksDbContext : DbContext, IUnitOfWork
{
    public DbSet<TaskEntity> Tasks { get; set; }

    public override async Task<int> SaveChangesAsync(CancellationToken ct = default)
    {
        // Publish domain events before saving
        await PublishDomainEventsAsync(ct);
        return await base.SaveChangesAsync(ct);
    }
}
```

### Usage in Handler

```csharp
public sealed class CreateTaskCommandHandler : ICommandHandler<CreateTaskCommand, Result<Guid>>
{
    private readonly ITaskRepository _repository;
    private readonly IUnitOfWork _unitOfWork;

    public async Task<Result<Guid>> Handle(CreateTaskCommand request, CancellationToken ct)
    {
        var task = TaskEntity.Create(request.Title, request.Description);
        await _repository.AddAsync(task, ct);
        
        // Single transaction - all or nothing
        await _unitOfWork.SaveChangesAsync(ct);
        
        return Result.Success(task.Id);
    }
}
```

### Benefits
- ? Atomic transactions
- ? All changes committed together
- ? No partial updates

---

## 4. Domain Events Pattern

**Decouple modules** - Communicate via events instead of direct calls.

### Implementation

**Raising Event (in Domain):**
```csharp
public sealed class TaskEntity : AggregateRoot<Guid>
{
    public void Complete()
    {
        if (Status == TaskStatus.Cancelled)
            throw new InvalidOperationException("Cannot complete cancelled task");
        
        Status = TaskStatus.Done;
        CompletedAt = DateTime.UtcNow;
        
        // Raise domain event
        RaiseDomainEvent(new TaskCompletedDomainEvent(Id, AssigneeId));
    }
}
```

**Handling Event (in Application):**
```csharp
// In Notifications module
public sealed class TaskCompletedNotificationHandler 
    : INotificationHandler<TaskCompletedDomainEvent>
{
    public async Task Handle(TaskCompletedDomainEvent notification, CancellationToken ct)
    {
        // Check idempotency
        if (await _idempotency.HasProcessedAsync(notification.EventId, nameof(TaskCompletedNotificationHandler), ct))
            return;

        // Create notification
        var notif = Notification.Create(
            notification.AssigneeId, 
            "Task Completed", 
            $"Task {notification.TaskId} has been completed");
        
        await _repository.AddAsync(notif, ct);
        await _idempotency.MarkAsProcessedAsync(notification.EventId, nameof(TaskCompletedNotificationHandler), ct);
    }
}
```

### Benefits
- ? Loose coupling between modules
- ? Easy to add new handlers
- ? Supports async processing

---

## 5. Outbox Pattern

**Reliable event publishing** - Ensures events are published even if system fails.

### Flow

```
1. Business logic executes
2. Domain events raised
3. Transaction commits (business data + outbox messages saved together)
4. Background worker polls outbox
5. Events published to handlers
6. Outbox messages marked as processed
```

### Implementation

**OutboxMessage Entity:**
```csharp
public sealed class OutboxMessage
{
    public Guid Id { get; set; }
    public string Type { get; set; }
    public string Content { get; set; }
    public DateTime OccurredOnUtc { get; set; }
    public DateTime? ProcessedOnUtc { get; set; }
    public string? Error { get; set; }
}
```

**Interceptor (saves to outbox):**
```csharp
public sealed class OutboxInterceptor : SaveChangesInterceptor
{
    public override async ValueTask<int> SavedChangesAsync(
        SaveChangesCompletedEventData eventData,
        int result,
        CancellationToken ct = default)
    {
        var dbContext = eventData.Context;
        var domainEvents = /* collect from aggregates */;
        
        foreach (var domainEvent in domainEvents)
        {
            var outboxMessage = new OutboxMessage
            {
                Id = Guid.NewGuid(),
                Type = domainEvent.GetType().Name,
                Content = JsonSerializer.Serialize(domainEvent),
                OccurredOnUtc = DateTime.UtcNow
            };
            
            await dbContext.Set<OutboxMessage>().AddAsync(outboxMessage, ct);
        }
        
        return await base.SavedChangesAsync(eventData, result, ct);
    }
}
```

**Background Worker:**
```csharp
public sealed class OutboxBackgroundService : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            var messages = await _repository.GetUnprocessedMessagesAsync(stoppingToken);
            
            foreach (var message in messages)
            {
                try
                {
                    var domainEvent = DeserializeEvent(message);
                    await _publisher.Publish(domainEvent, stoppingToken);
                    
                    message.ProcessedOnUtc = DateTime.UtcNow;
                }
                catch (Exception ex)
                {
                    message.Error = ex.Message;
                }
            }
            
            await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
        }
    }
}
```

### Benefits
- ? Guaranteed event delivery
- ? Atomic with business transaction
- ? Retry mechanism
- ? No lost events

---

## 6. Result Pattern

**Explicit error handling** - No exceptions for expected errors.

### Implementation

```csharp
public sealed class Result<T>
{
    public bool IsSuccess { get; }
    public bool IsFailure => !IsSuccess;
    public T Value { get; }
    public Error Error { get; }

    public static Result<T> Success(T value) => new(true, value, Error.None);
    public static Result<T> Failure(Error error) => new(false, default, error);
}

public sealed record Error(string Code, string Message, ErrorType Type);

public enum ErrorType
{
    Validation,
    NotFound,
    Conflict,
    Unauthorized,
    Forbidden
}
```

### Usage

```csharp
// In Handler
public async Task<Result<TaskDetailsDto>> Handle(GetTaskQuery request, CancellationToken ct)
{
    var task = await _repository.GetByIdAsync(request.TaskId, ct);
    
    if (task is null)
        return Result.Failure<TaskDetailsDto>(
            Error.NotFound("Task.NotFound", "Task not found"));
    
    var dto = _mapper.Map<TaskDetailsDto>(task);
    return Result.Success(dto);
}

// In Controller
[HttpGet("{id}")]
public async Task<IActionResult> GetTask(Guid id)
{
    var result = await _sender.Send(new GetTaskQuery(id));
    
    return result.IsSuccess 
        ? Ok(result.Value) 
        : NotFound(result.Error);
}
```

### Benefits
- ? Explicit error handling
- ? Type-safe
- ? Forces error consideration
- ? Better performance (no exceptions)

---

## 7. Specification Pattern

**Encapsulate query logic** - Reusable, composable query specifications.

### Implementation

```csharp
public abstract class Specification<T>
{
    public abstract Expression<Func<T, bool>> ToExpression();
    
    public bool IsSatisfiedBy(T entity)
    {
        var predicate = ToExpression().Compile();
        return predicate(entity);
    }
}

// Concrete specification
public sealed class ActiveTasksSpecification : Specification<TaskEntity>
{
    public override Expression<Func<TaskEntity, bool>> ToExpression()
    {
        return task => task.Status != TaskStatus.Cancelled 
                    && task.Status != TaskStatus.Done
                    && !task.IsDeleted;
    }
}

// Usage
var spec = new ActiveTasksSpecification();
var activeTasks = await _repository.FindAsync(spec);
```

### Benefits
- ? Reusable query logic
- ? Testable in isolation
- ? Composable (AND, OR, NOT)

---

## 8. Decorator Pattern

**Add behavior dynamically** - Wrap handlers with cross-cutting concerns.

### Implementation

```csharp
// Caching decorator
public sealed class CachedQueryDecorator<TQuery, TResponse> 
    : IQueryHandler<TQuery, TResponse>
    where TQuery : ICachedQuery
{
    private readonly IQueryHandler<TQuery, TResponse> _inner;
    private readonly ICacheService _cache;

    public async Task<TResponse> Handle(TQuery request, CancellationToken ct)
    {
        var cacheKey = request.CacheKey;
        
        var cached = await _cache.GetAsync<TResponse>(cacheKey, ct);
        if (cached is not null)
            return cached;
        
        var result = await _inner.Handle(request, ct);
        
        await _cache.SetAsync(cacheKey, result, request.CacheDuration, ct);
        
        return result;
    }
}
```

### Benefits
- ? Single Responsibility Principle
- ? Open/Closed Principle
- ? Composable

---

## 9. Strategy Pattern

**Encapsulate algorithms** - Select algorithm at runtime.

### Implementation

```csharp
// Strategy interface
public interface INotificationStrategy
{
    Task SendAsync(Notification notification, CancellationToken ct);
}

// Concrete strategies
public sealed class EmailNotificationStrategy : INotificationStrategy
{
    public async Task SendAsync(Notification notification, CancellationToken ct)
    {
        await _emailService.SendAsync(notification.UserId, notification.Message, ct);
    }
}

public sealed class PushNotificationStrategy : INotificationStrategy
{
    public async Task SendAsync(Notification notification, CancellationToken ct)
    {
        await _pushService.SendAsync(notification.UserId, notification.Message, ct);
    }
}

// Context
public sealed class NotificationService
{
    private readonly Dictionary<NotificationType, INotificationStrategy> _strategies;

    public async Task SendAsync(Notification notification, CancellationToken ct)
    {
        var strategy = _strategies[notification.Type];
        await strategy.SendAsync(notification, ct);
    }
}
```

### Benefits
- ? Easy to add new strategies
- ? Runtime algorithm selection
- ? Testable

---

## ?? Pattern Summary

| Pattern | Purpose | When to Use |
|---------|---------|-------------|
| **CQRS** | Separate reads/writes | Always in WorkHub |
| **Repository** | Abstract data access | All aggregates |
| **Unit of Work** | Transaction management | With repositories |
| **Domain Events** | Decouple modules | Cross-module communication |
| **Outbox** | Reliable events | With domain events |
| **Result** | Explicit errors | All handlers |
| **Specification** | Reusable queries | Complex filtering |
| **Decorator** | Add behavior | Cross-cutting concerns |
| **Strategy** | Algorithm selection | Runtime behavior changes |

---

## ?? Related Documentation

- [Architecture Overview](./OVERVIEW.md)
- [Architecture Decisions](./DECISIONS.md)
- [Advanced Features](../reference/ADVANCED_FEATURES.md)
- [Development Guidelines](../guides/DEVELOPMENT.md)

---

*Last Updated: February 2026 | Version 3.2.0*
