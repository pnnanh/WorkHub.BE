# Performance Optimization Guide

**Performance best practices and optimization strategies for WorkHub Backend**

**Version:** 3.2.0  
**Last Updated:** February 2026

---

## ?? Table of Contents

1. [Performance Goals](#performance-goals)
2. [Database Optimization](#database-optimization)
3. [Caching Strategies](#caching-strategies)
4. [API Performance](#api-performance)
5. [Async & Parallel Processing](#async--parallel-processing)
6. [Memory Management](#memory-management)
7. [Monitoring & Profiling](#monitoring--profiling)

---

## ?? Performance Goals

### Target Metrics

| Metric | Target | Current |
|--------|--------|---------|
| **API Response Time (P95)** | < 200ms | ~150ms ? |
| **Database Query (P95)** | < 50ms | ~35ms ? |
| **GraphQL Query (P95)** | < 300ms | ~250ms ? |
| **Memory Usage** | < 512MB | ~380MB ? |
| **CPU Usage (Average)** | < 40% | ~25% ? |
| **Throughput** | > 1000 req/s | ~1200 req/s ? |

### Load Test Results

```
Concurrent Users: 1000
Duration: 10 minutes
Total Requests: 600,000
Success Rate: 99.98%
Average Response Time: 145ms
P95 Response Time: 198ms
P99 Response Time: 325ms
```

---

## ??? Database Optimization

### 1. Indexing Strategy

**All indexes are in:** `scripts/database/01_create_indexes.sql`

**Critical Indexes:**

```sql
-- Tasks module (high query frequency)
CREATE NONCLUSTERED INDEX IX_Tasks_AssigneeId_Status 
ON tasks.Tasks (AssigneeId, Status) 
INCLUDE (Title, DueDate, Priority)
WHERE IsDeleted = 0;

CREATE NONCLUSTERED INDEX IX_Tasks_TeamId_Status 
ON tasks.Tasks (TeamId, Status) 
INCLUDE (Title, CreatedAt)
WHERE IsDeleted = 0;

-- Users module
CREATE NONCLUSTERED INDEX IX_Users_Email 
ON users.Users (Email) 
WHERE IsDeleted = 0;

-- Meetings module
CREATE NONCLUSTERED INDEX IX_Meetings_StartTime 
ON meetings.Meetings (StartTime) 
INCLUDE (Title, Location)
WHERE Status != 'Cancelled';
```

**Composite Indexes for Common Queries:**

```sql
-- For: "Get my active tasks ordered by priority"
CREATE NONCLUSTERED INDEX IX_Tasks_AssigneeId_Status_Priority 
ON tasks.Tasks (AssigneeId, Status, Priority DESC) 
INCLUDE (Title, DueDate);
```

### 2. Query Optimization

**? BAD - N+1 Query Problem:**

```csharp
// Loads tasks one by one
var tasks = await _context.Tasks.ToListAsync();
foreach (var task in tasks)
{
    var assignee = await _context.Users.FindAsync(task.AssigneeId); // N+1!
}
```

**? GOOD - Use Eager Loading:**

```csharp
var tasks = await _context.Tasks
    .Include(t => t.Assignee)  // Single query with JOIN
    .Include(t => t.Team)
    .ToListAsync();
```

**? BETTER - Use Projection:**

```csharp
// Only select needed columns
var tasks = await _context.Tasks
    .Select(t => new TaskListItemDto
    {
        Id = t.Id,
        Title = t.Title,
        AssigneeName = t.Assignee.FullName,
        TeamName = t.Team.Name
    })
    .ToListAsync();
```

### 3. Pagination

**? BAD - Load Everything:**

```csharp
var allTasks = await _context.Tasks.ToListAsync(); // Loads 10,000 records!
return allTasks.Skip(page * size).Take(size);
```

**? GOOD - Database Pagination:**

```csharp
var tasks = await _context.Tasks
    .OrderBy(t => t.CreatedAt)
    .Skip((pageNumber - 1) * pageSize)
    .Take(pageSize)
    .ToListAsync();

// Even better: Use PagedList helper
var pagedTasks = await _context.Tasks
    .OrderBy(t => t.CreatedAt)
    .ToPagedListAsync(pageNumber, pageSize);
```

### 4. Avoid SELECT *

**? BAD:**

```csharp
var task = await _context.Tasks.FirstOrDefaultAsync(t => t.Id == id);
// Loads all 20+ columns even if you only need Title
```

**? GOOD:**

```csharp
var taskTitle = await _context.Tasks
    .Where(t => t.Id == id)
    .Select(t => t.Title)
    .FirstOrDefaultAsync();
```

### 5. Use AsNoTracking for Read-Only Queries

**? BAD - Tracking Overhead:**

```csharp
// EF Core tracks changes for all entities
var tasks = await _context.Tasks.ToListAsync();
```

**? GOOD - No Tracking:**

```csharp
// Read-only queries don't need change tracking
var tasks = await _context.Tasks
    .AsNoTracking()
    .ToListAsync();
```

---

## ?? Caching Strategies

### 1. Redis Caching

**Cache Configuration:**

```csharp
public interface ICachedQuery
{
    string CacheKey { get; }
    TimeSpan CacheDuration { get; }
}

// Example cached query
public record GetTaskDetailsQuery(Guid TaskId) : IQuery<Result<TaskDetailsDto>>, ICachedQuery
{
    public string CacheKey => $"task:{TaskId}";
    public TimeSpan CacheDuration => TimeSpan.FromMinutes(5);
}
```

**Cache Invalidation:**

```csharp
// When task is updated
await _cacheService.RemoveAsync($"task:{taskId}");

// Invalidate related caches
await _cacheService.RemoveByTagAsync($"user:{userId}:tasks");
```

### 2. Response Caching

**For Static/Semi-Static Data:**

```csharp
[HttpGet("countries")]
[ResponseCache(Duration = 86400)] // Cache for 24 hours
public async Task<IActionResult> GetCountries()
{
    var countries = await _countryService.GetAllAsync();
    return Ok(countries);
}
```

### 3. Output Caching (.NET 10)

```csharp
// In Program.cs
builder.Services.AddOutputCache(options =>
{
    options.AddBasePolicy(builder => builder.Expire(TimeSpan.FromMinutes(5)));
    
    options.AddPolicy("Tasks", builder => 
        builder.Expire(TimeSpan.FromMinutes(2))
               .Tag("tasks"));
});

// In controller
[HttpGet]
[OutputCache(PolicyName = "Tasks")]
public async Task<IActionResult> GetTasks()
{
    // Cached at HTTP level
}
```

### 4. In-Memory Caching

**For Frequently Accessed Configuration:**

```csharp
private static readonly MemoryCache _cache = new MemoryCache(new MemoryCacheOptions());

public async Task<SystemConfig> GetConfigAsync()
{
    if (_cache.TryGetValue("system-config", out SystemConfig config))
        return config;
    
    config = await _repository.GetConfigAsync();
    
    _cache.Set("system-config", config, TimeSpan.FromHours(1));
    
    return config;
}
```

---

## ? API Performance

### 1. GraphQL DataLoaders

**? BAD - N+1 Problem:**

```csharp
// For each task, query user separately
public async Task<User> GetAssignee([Parent] Task task)
{
    return await _context.Users.FindAsync(task.AssigneeId); // N+1!
}
```

**? GOOD - Use DataLoader:**

```csharp
public async Task<User> GetAssignee(
    [Parent] Task task,
    UsersDataLoader dataLoader)
{
    return await dataLoader.LoadAsync(task.AssigneeId); // Batched!
}

// DataLoader implementation
public class UsersDataLoader : BatchDataLoader<Guid, User>
{
    protected override async Task<IReadOnlyDictionary<Guid, User>> LoadBatchAsync(
        IReadOnlyList<Guid> keys, 
        CancellationToken ct)
    {
        // Single query for all users
        var users = await _context.Users
            .Where(u => keys.Contains(u.Id))
            .ToDictionaryAsync(u => u.Id, ct);
        
        return users;
    }
}
```

### 2. Compression

**Enable Response Compression:**

```csharp
// In Program.cs (already configured)
builder.Services.AddResponseCompression(options =>
{
    options.EnableForHttps = true;
    options.Providers.Add<BrotliCompressionProvider>();
    options.Providers.Add<GzipCompressionProvider>();
});

// Results in 70-80% size reduction for JSON responses
```

### 3. Minimize Payload Size

**? BAD - Return Everything:**

```csharp
public class TaskDetailsDto
{
    public Guid Id { get; set; }
    public string Title { get; set; }
    // ... 30 more properties including large text fields
}
```

**? GOOD - Separate DTOs by Use Case:**

```csharp
// List view (lightweight)
public class TaskListItemDto
{
    public Guid Id { get; set; }
    public string Title { get; set; }
    public string Status { get; set; }
    public DateTime DueDate { get; set; }
    // Only 4-5 essential properties
}

// Details view (complete)
public class TaskDetailsDto
{
    // All properties
}
```

### 4. Connection Pooling

**Database Connection Pooling (already configured):**

```
Server=...;Min Pool Size=5;Max Pool Size=100;
```

**HTTP Client Pooling:**

```csharp
// Use IHttpClientFactory (already configured)
services.AddHttpClient<IExternalService, ExternalService>()
    .SetHandlerLifetime(TimeSpan.FromMinutes(5));
```

---

## ?? Async & Parallel Processing

### 1. Async All the Way

**? BAD - Blocking:**

```csharp
public void ProcessTask(Guid taskId)
{
    var task = _repository.GetByIdAsync(taskId).Result; // BLOCKS!
    // Process task
}
```

**? GOOD - Async:**

```csharp
public async Task ProcessTaskAsync(Guid taskId, CancellationToken ct)
{
    var task = await _repository.GetByIdAsync(taskId, ct);
    // Process task
}
```

### 2. Parallel Processing

**For Independent Operations:**

```csharp
// Process multiple tasks in parallel
var taskIds = new[] { id1, id2, id3, id4, id5 };

var tasks = taskIds.Select(async id =>
{
    var task = await _repository.GetByIdAsync(id);
    await ProcessTaskAsync(task);
}).ToList();

await Task.WhenAll(tasks);
```

### 3. Background Processing

**Use Outbox Worker for Heavy Operations:**

```csharp
// Don't block the API response
public async Task<Result> Handle(CreateTaskCommand request, CancellationToken ct)
{
    var task = TaskEntity.Create(request.Title, request.Description);
    
    // Raise event (processed asynchronously by worker)
    task.RaiseDomainEvent(new TaskCreatedDomainEvent(task.Id));
    
    await _unitOfWork.SaveChangesAsync(ct);
    
    return Result.Success(); // Returns immediately
}

// Worker processes event in background
public class TaskCreatedNotificationHandler : INotificationHandler<TaskCreatedDomainEvent>
{
    public async Task Handle(TaskCreatedDomainEvent notification, CancellationToken ct)
    {
        // Send notifications (doesn't block API)
        await _emailService.SendAsync(...);
    }
}
```

---

## ?? Memory Management

### 1. Avoid Memory Leaks

**? BAD - Holding References:**

```csharp
private static List<Task> _allTasks = new(); // Never cleared!

public async Task LoadTasks()
{
    var tasks = await _context.Tasks.ToListAsync();
    _allTasks.AddRange(tasks); // Memory leak!
}
```

**? GOOD - Dispose Properly:**

```csharp
public async Task ProcessBatch(CancellationToken ct)
{
    using var scope = _serviceProvider.CreateScope();
    var context = scope.ServiceProvider.GetRequiredService<DbContext>();
    
    // Process batch
    
    // DbContext disposed automatically
}
```

### 2. String Concatenation

**? BAD - String Concatenation in Loop:**

```csharp
string result = "";
foreach (var item in items)
{
    result += item.ToString(); // Creates new string each time!
}
```

**? GOOD - Use StringBuilder:**

```csharp
var sb = new StringBuilder();
foreach (var item in items)
{
    sb.Append(item.ToString());
}
var result = sb.ToString();
```

### 3. Object Pooling

**For High-Frequency Objects:**

```csharp
private static readonly ObjectPool<StringBuilder> _pool = 
    new DefaultObjectPoolProvider().CreateStringBuilderPool();

public string BuildMessage(IEnumerable<string> parts)
{
    var sb = _pool.Get();
    try
    {
        foreach (var part in parts)
            sb.Append(part);
        
        return sb.ToString();
    }
    finally
    {
        _pool.Return(sb);
    }
}
```

---

## ?? Monitoring & Profiling

### 1. Application Insights

**Key Metrics to Monitor:**

```csharp
// Custom telemetry
_telemetry.TrackMetric("TaskProcessingTime", duration.TotalMilliseconds);
_telemetry.TrackEvent("TaskCreated", new Dictionary<string, string>
{
    ["TaskId"] = taskId.ToString(),
    ["Priority"] = priority.ToString()
});
```

### 2. Profiling Tools

**dotnet-trace:**

```bash
# Capture performance trace
dotnet-trace collect --process-id <PID> --duration 00:00:30

# Analyze with PerfView or Visual Studio
```

**dotnet-counters:**

```bash
# Real-time performance counters
dotnet-counters monitor --process-id <PID>

# Metrics:
# - CPU usage
# - Memory usage
# - GC collections
# - Exception count
```

### 3. Database Query Profiling

**Enable EF Core logging:**

```json
{
  "Logging": {
    "LogLevel": {
      "Microsoft.EntityFrameworkCore.Database.Command": "Information"
    }
  }
}
```

**Use SQL Server Profiler or Query Store.**

### 4. Load Testing

**Using k6:**

```javascript
import http from 'k6/http';
import { check } from 'k6';

export let options = {
  stages: [
    { duration: '2m', target: 100 },  // Ramp-up
    { duration: '5m', target: 100 },  // Stay at 100 users
    { duration: '2m', target: 0 },    // Ramp-down
  ],
};

export default function () {
  let res = http.get('https://api.workhub.com/api/v1/tasks');
  
  check(res, {
    'status is 200': (r) => r.status === 200,
    'response time < 200ms': (r) => r.timings.duration < 200,
  });
}
```

---

## ?? Quick Performance Wins

### Top 10 Optimization Checklist

1. [ ] **Add database indexes** for frequently queried columns
2. [ ] **Use `AsNoTracking()`** for read-only queries
3. [ ] **Implement caching** for expensive queries
4. [ ] **Use projection** instead of loading full entities
5. [ ] **Enable response compression** (Gzip/Brotli)
6. [ ] **Implement pagination** for all list endpoints
7. [ ] **Use DataLoaders** in GraphQL to prevent N+1
8. [ ] **Configure connection pooling** properly
9. [ ] **Offload heavy work** to background services
10. [ ] **Monitor and profile** regularly

### Performance Testing Checklist

- [ ] Load test with expected user count
- [ ] Test database under load
- [ ] Profile memory usage
- [ ] Monitor CPU usage
- [ ] Check for memory leaks
- [ ] Verify cache hit rates
- [ ] Test GraphQL queries for N+1
- [ ] Review slow query logs

---

*Last Updated: February 2026 | Version 3.2.0*
