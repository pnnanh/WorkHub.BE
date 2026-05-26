# WorkHub.BE — Scalability Analysis

## 1. Executive Summary

WorkHub.BE is architecturally ready for moderate horizontal scaling. Redis-backed distributed rate limiting, a SignalR Redis backplane, and schema-level DB isolation provide reasonable multi-instance support. The main scaling constraints are: a single SQL Server database, sequential Outbox processing in a single-instance worker, synchronous cross-module integration service calls on the hot path, and the reflection-based CQRS dispatcher.

---

## 2. Scaling Architecture Assessment

| Dimension | Current State | Scaling Capability |
|-----------|--------------|-------------------|
| WebApi instances | Stateless HTTP host | ✅ Horizontally scalable |
| SignalR state | Redis backplane | ✅ Multi-instance safe |
| Rate limiting | Redis distributed | ✅ Multi-instance safe |
| Session state | Redis (optional) | ✅ Multi-instance safe |
| Auth token blacklist | Redis | ✅ Multi-instance safe |
| Outbox worker | Single instance | ⚠️ Single-instance only (no leader election) |
| Scheduled jobs | Single instance | ⚠️ Single-instance only |
| SQL Server | Single DB (per-schema) | ⚠️ Vertical scaling + read replica |
| File storage | Cloud (S3/Azure) | ✅ Inherently scalable |
| Elasticsearch | Cluster (external) | ✅ Inherently scalable |

---

## 3. Identified Bottlenecks

### 3.1 Sequential Outbox Processing

**Severity:** Medium  
**Location:** `WorkHub.OutboxWorker/BackgroundServices/OutboxBackgroundService.cs`

The OutboxBackgroundService processes one batch at a time, and within the batch, handlers are executed **sequentially**:

```
for each OutboxMessage:
  for each IEventHandler:
    await handler.HandleAsync(...)  // sequential
```

Under high load (e.g., bulk team operations generating hundreds of events), this creates a processing backlog. There is no parallel handler execution, no per-aggregate partitioning, and no support for multiple worker instances competing on the same outbox table.

**Improvement opportunity:** Partition outbox by `AggregateType` or use a distributed lock (Redis) to allow multiple worker instances to claim disjoint message ranges.

---

### 3.2 Synchronous Cross-Module Integration Calls on Hot Path

**Severity:** Medium  
**Location:** All command handlers that call `IOrganizationMembershipIntegrationService` etc.

Every command that requires membership validation makes a synchronous call to an integration service, which in turn queries the database. Even with caching (`IMembershipCache`), on cache miss this becomes a synchronous DB call:

```
CreateTaskCommandHandler
  └─ IOrganizationMembershipIntegrationService.IsMemberAsync(orgId, userId)
      └─ IMembershipCache.GetAsync(...)  ← cache miss
          └─ OrganizationReadStore.GetMembershipAsync(...)  ← DB query
```

Under high concurrency, these "membership check" queries can add up, especially for organizations with many concurrent active users.

**Improvement opportunity:** Ensure membership cache hit rates are high; pre-warm on user login; increase TTLs for stable membership data.

---

### 3.3 Single SQL Server Instance

**Severity:** Medium  
**Location:** All modules' DbContexts

All 11 module schemas share a single SQL Server connection string. There is no horizontal sharding. Read replica support exists (`ReadReplica:Enabled`) but is optional.

**Bottleneck scenarios:**
- High-volume task list queries (especially with org-wide filters)
- Concurrent task status updates with optimistic concurrency conflicts
- Notification insert volume during large event fan-out

**Improvement opportunity:**
1. Enable read replica and route all QueryHandlers to it
2. Add covering indexes for high-volume query patterns
3. Consider partitioning `notifications.Notifications` by date for cleanup performance

---

### 3.4 Reflection-Based CQRS Dispatch

**Severity:** Low-Medium  
**Location:** `BuildingBlocks/Cqrs/CustomRequestSender.cs`

`CustomRequestSender` resolves and invokes handlers through `IServiceProvider` + reflection on every request:

```csharp
var handlerType = typeof(ICommandHandler<,>).MakeGenericType(commandType, resultType);
var handler = _serviceProvider.GetRequiredService(handlerType);
var method = handlerType.GetMethod("HandleAsync");
await method.InvokeAsync(handler, command, ct);
```

Reflection adds ~microseconds overhead per call. At thousands of requests/second, this becomes measurable. More critically, there are no compile-time checks that a handler exists for a given command — missing handlers fail at runtime.

**Improvement opportunity:** Source-generated dispatch (compile-time) or switching to a well-established mediator library (e.g., MediatR, Wolverine).

---

### 3.5 Chat Message Sequence Numbers via Redis

**Severity:** Medium  
**Location:** `Chat.Infrastructure/Repositories/MessageRepository.cs`

Chat message ordering uses Redis INCR (`chat:sequence:{roomId}`). This:
- Is correct under normal operations
- Creates a **hard dependency on Redis availability** for chat to function
- Under high-volume chat, each send requires an additional Redis round-trip

**Failure scenario:** If Redis is unavailable, new messages cannot get sequence numbers → chat send fails. No fallback is defined.

**Improvement opportunity:** Use a DB sequence or IDENTITY column on `Messages.SequenceNumber` as a Redis-down fallback.

---

### 3.6 N+1 Risk in GraphQL

**Severity:** Low (mitigated)  
**Location:** `WebApi/GraphQL/`

GraphQL DataLoaders are registered for Users, Teams, Meetings, Tasks, and Organizations. However, any new resolver that doesn't use a DataLoader may introduce N+1 queries. There is no automated N+1 detection in the current setup.

**Mitigation in place:** Cost analysis (`MaxFieldCost: 200`) limits deeply nested query abuse. DataLoaders batch per-type queries.

---

### 3.7 Large Organization Event Fan-Out

**Severity:** Low-Medium  
**Location:** Outbox + Notification handlers

When an organization with 500+ members is archived, `OrganizationArchivedIntegrationEvent` is raised once, but downstream handlers may need to notify each member individually. If each member notification is a separate DB write, a single event can trigger 500+ synchronous DB operations in the notification handler.

**Improvement opportunity:** Batch notification inserts (`INSERT INTO ... SELECT ...` or bulk EF operations).

---

## 4. Cache Architecture Assessment

### 4.1 Cache Strategy Summary

| Data | Cache Key | TTL | Invalidation |
|------|----------|-----|-------------|
| Auth permissions | `auth:permissions:{userId}` | 2 min | On role change (async, via Outbox) |
| Org membership | `org:membership:{orgId}:{userId}` | 15 min | On member add/remove |
| User profile | `users:profile:{userId}` | 15 min | On profile update |
| Team membership | `teams:membership:{teamId}:{userId}` | 15 min | On team change |
| Feature flags | `features:{name}` | 5 min | On flag change |

### 4.2 Cache Stampede Prevention

`RedisCacheService` uses a `SemaphoreSlim` per cache key to prevent cache stampedes on high-traffic keys under a miss:

```csharp
await _semaphore.WaitAsync(ct);
try {
    // double-check after acquiring
    var cached = await GetAsync(key, ct);
    if (cached != null) return cached;
    var value = await factory();
    await SetAsync(key, value, ttl, ct);
    return value;
} finally { _semaphore.Release(); }
```

### 4.3 Tag-Based Invalidation

`RedisTaggedCacheService` supports bulk invalidation by tag:
- Tag sets: `cache:tag:{tag}` → set of cache keys
- On invalidation: `SMEMBERS cache:tag:{tag}` → delete each key

This allows efficient invalidation of all user-related cache entries on deactivation, for example.

---

## 5. Scaling Recommendations (Priority Order)

| Priority | Recommendation | Impact |
|----------|---------------|--------|
| 1 | Enable read replica for all QueryHandlers | High read load reduction |
| 2 | Parallelize Outbox handler execution (with isolation) | High event throughput |
| 3 | Add distributed lock / leader election for OutboxWorker | Safe multi-instance workers |
| 4 | Batch notification inserts for large fan-out events | Avoid sequential 500× DB writes |
| 5 | Replace reflection-based CQRS with source-generated dispatch | CPU savings at scale |
| 6 | Add DB fallback for chat sequence numbers | Redis-resilient chat |
| 7 | Add index on `tasks.Tasks (OrgId, Status, DueDate)` | Task list query performance |
| 8 | Partition `notifications.Notifications` by date | Cleanup and query performance |
