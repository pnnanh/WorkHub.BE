# WorkHub.BE — Technical Debt

## 1. Overview

This document catalogs identified technical debt, architecture smells, and refactoring opportunities across the WorkHub.BE codebase. Items are prioritized by impact and effort.

---

## 2. High Priority

### 2.1 Custom Mediator with Reflection Dispatch

**Location:** `src/BuildingBlocks/Cqrs/CustomRequestSender.cs`  
**Debt Type:** Architecture / Performance / Maintainability

`CustomRequestSender` uses runtime reflection to resolve and invoke command/query handlers:

```csharp
// Inferred from behavior
var handlerType = typeof(ICommandHandler<,>).MakeGenericType(commandType, resultType);
var handler = _serviceProvider.GetRequiredService(handlerType);
```

**Problems:**
- Missing handlers fail at runtime, not compile time
- Reflection overhead at scale
- No source-level traceability (IDE can't navigate "Find Usages" for handler dispatch)
- Pipeline behaviors (validation, idempotency, guard) are wired manually without compile-time verification

**Recommended fix:** Either:
1. Adopt MediatR or Wolverine (well-tested, source-safe mediator libraries)
2. Add source generation for handler dispatch (compile-time safety, zero reflection)

**Effort:** Medium | **Impact:** High

---

### 2.2 Sequential Domain Event Handler Execution

**Location:** `src/BuildingBlocks/Domain/CustomEventPublisher.cs` (inferred)  
**Debt Type:** Performance / Reliability

All domain event handlers execute in a `foreach` loop. A slow or failing handler:
- Delays all subsequent handlers in the same batch
- If a handler throws and is not caught, it can abort processing of remaining events
- No timeout per handler

**Recommended fix:**
1. Execute independent handlers concurrently (e.g., `Task.WhenAll`)
2. Wrap each handler in individual try/catch with structured error logging
3. Consider adding per-handler timeout via `CancellationTokenSource.CancelAfter`

**Effort:** Medium | **Impact:** Medium-High

---

### 2.3 No Dead-Letter Admin API for Outbox

**Location:** `src/WorkHub.OutboxWorker/`  
**Debt Type:** Operability

Failed outbox messages (after max retries) remain in the `outbox.OutboxMessages` table with `Error` populated and `ProcessedAt = NULL`. There is no built-in admin API to:
- List failed/stuck messages
- Manually retry a specific message
- Discard a poisoned message

**Recommended fix:** Add admin endpoints (behind `[RequirePermission("admin:outbox-manage")]`):
- `GET /api/v1/admin/outbox/failed` — list failed messages
- `POST /api/v1/admin/outbox/{id}/retry` — re-queue a message
- `DELETE /api/v1/admin/outbox/{id}` — discard poison message

**Effort:** Low | **Impact:** High (operational)

---

### 2.4 Single OutboxWorker Instance — No Leader Election

**Location:** `src/WorkHub.OutboxWorker/`  
**Debt Type:** Scalability / Reliability

`OutboxBackgroundService` polls the same table without any distributed lock or leader election. If two OutboxWorker instances run simultaneously (e.g., during rolling deployment), both will claim the same outbox messages → duplicate handler execution. Idempotency stores prevent duplicate business effects, but double-processing still wastes resources.

**Recommended fix:** Acquire a distributed Redis lock (`SET NX PX`) before each polling iteration. Only the lock-holder processes the batch. Other instances skip their turn.

**Effort:** Low | **Impact:** High

---

## 3. Medium Priority

### 3.1 Permission Cache Invalidation Is Async-Only

**Location:** `src/Modules/Organization/` + `src/Modules/Auth/`  
**Debt Type:** Security / Correctness

When a user's role is changed, the permission cache is invalidated **asynchronously** through the Outbox (5+ second delay). A just-demoted user retains elevated permissions during this window.

**Recommended fix:** In the role-change command handler, also call `ITokenRevocationService.RevokeUserTokensAsync(userId)` synchronously. This immediately invalidates the user's JWT claims on their next request (via `TokenValidationMiddleware`'s revoke-before check). The next login will have the correct role.

**Effort:** Low | **Impact:** Medium (security)

---

### 3.2 Nullable Idempotency Key Bypasses Dedup

**Location:** `src/BuildingBlocks/Idempotency/`  
**Debt Type:** Correctness / Reliability

`IIdempotencyRequest.IdempotencyKey` is `Guid?` (nullable). The `IdempotencyBehavior` presumably checks `if (key == null) skip dedup check`. This means any command that doesn't provide a key (or sets it null) gets no idempotency protection.

**Recommended fix:** Consider making `IdempotencyKey` non-nullable for all mutation commands where idempotency matters. The controller sets it from the `Idempotency-Key` header, which defaults to a new GUID if absent.

**Effort:** Low | **Impact:** Medium (reliability)

---

### 3.3 Chat Sequence Numbers Have No Redis-Down Fallback

**Location:** `src/Modules/Chat/Chat.Infrastructure/`  
**Debt Type:** Reliability

Chat message sequence numbers rely on Redis INCR. If Redis is unavailable:
- Message send fails entirely
- Chat is fully unavailable (even DB-only fallback path is blocked)

**Recommended fix:** Fall back to a DB sequence (SQL Server SEQUENCE object or IDENTITY) when Redis is unavailable. The sequence would be slightly less efficient but maintains availability.

**Effort:** Medium | **Impact:** Medium (resilience)

---

### 3.4 Login Lockout Race Condition in Multi-Instance Deployments

**Location:** `src/Modules/Auth/Auth.Application/`  
**Debt Type:** Security

Login failure counting uses DB reads and writes without an atomic counter. Two concurrent failed attempts can both read "4 failures" and both write "5 failures" independently — preventing the lockout if handled differently. Under low concurrency (typical), this is not an issue.

**Recommended fix:** Use Redis INCR for the failure counter with a sliding window TTL. Atomically increment on failure, check value, lock if ≥ 5.

**Effort:** Low | **Impact:** Low-Medium (security)

---

### 3.5 Refresh Token Plaintext Storage (Unverified)

**Location:** `src/Modules/Auth/Auth.Infrastructure/`  
**Debt Type:** Security

Based on schema analysis, `RefreshTokens.Token` is `nvarchar(500)`. If stored as plaintext, DB read access = ability to hijack any session.

**Recommended fix:** Store SHA-256 hash of the refresh token. Only compare hashes on validation. Original token value returned once at generation time and never stored in plaintext.

**Effort:** Low | **Impact:** High (if unmitigated)

---

### 3.6 No File Upload Virus Scanning

**Location:** `src/Modules/FileStorage/`  
**Debt Type:** Security

No malware scanning is integrated in the file upload path.

**Recommended fix:** Add a `IFileScanService` abstraction with a ClamAV or cloud-provider implementation. Scan files asynchronously post-upload; set file status to `Scanning → Available / Quarantined`.

**Effort:** Medium | **Impact:** Medium (security)

---

## 4. Low Priority / Informational

### 4.1 Missing Global Query Timeout Configuration

**Finding:** EF Core queries do not have a global timeout configured. A slow query (e.g., full table scan) can hold a DB connection indefinitely.

**Fix:** Set `DbContext.Database.SetCommandTimeout(30)` in `WriteDbContextBase` and `ReadOnlyDbContextBase`.

---

### 4.2 No Explicit Cancellation in Some Query Handlers

**Finding:** Some `IQueryHandler` implementations may not propagate `CancellationToken` to all DB calls. Client disconnection does not cancel in-flight DB queries.

**Fix:** Ensure all `_dbContext.XYZ.ToListAsync(ct)` calls pass the `CancellationToken`.

---

### 4.3 Large Aggregate: Task

**Finding:** The `Task` aggregate has 5 navigation collections (comments, checklist items, labels, dependencies, reminders). Loading a heavily-used task with many comments may load thousands of rows. There is no lazy loading (EF Core tracking mode) — all collections are typically loaded with `Include()`.

**Fix:** Consider bounded aggregate design — move `TaskComment` and `ChecklistItem` to separate aggregates that reference `TaskId`. Implement paging for comments at the query layer.

---

### 4.4 Inconsistent Use of `sealed` on Classes

**Finding:** Some handlers and validators are `sealed`, others are not. Convention is inconsistent.

**Fix:** Adopt a team standard and apply uniformly (prefer `sealed` for all handlers/validators that are not intended to be subclassed).

---

### 4.5 Missing Retry Policies on Integration Service Calls

**Finding:** `IOrganizationMembershipIntegrationService`, `IUserIdentityIntegrationService`, and other in-process integration services query the DB directly. Under transient DB failures, these calls fail immediately without retry.

**Fix:** Wrap the EF Core contexts with Polly retry policies (already configured at EF level via `EnableRetryOnFailure`, but integration service calls may bypass this).

---

### 4.6 GraphQL Subscription Authentication

**Finding:** GraphQL Subscription endpoints (WebSocket) need to re-validate JWT on subscribe. Confirm that `TokenValidationMiddleware` runs for WebSocket upgrades on `/graphql`.

---

### 4.7 Potential Request Body Logging of Sensitive Data

**Finding:** `RequestResponseLoggingMiddleware` logs request bodies. POST `/api/v1/auth/login` body contains `{ email, password }`. Password should be scrubbed before logging.

**Fix:** Add a middleware or Serilog destructuring policy that masks `password`, `refreshToken`, `token`, and similar fields.

---

## 5. Architecture Debt Summary

| Item | Priority | Effort | Impact |
|------|----------|--------|--------|
| No dead-letter admin API | High | Low | High (ops) |
| Single OutboxWorker (no leader election) | High | Low | High (reliability) |
| Reflection-based CQRS dispatch | High | Medium | High (perf/safety) |
| Sequential event handler execution | High | Medium | Medium-High (perf) |
| Refresh token plaintext storage | High | Low | High (security) |
| Permission cache async invalidation | Medium | Low | Medium (security) |
| Nullable idempotency key bypass | Medium | Low | Medium (reliability) |
| Chat sequence Redis-only dependency | Medium | Medium | Medium (resilience) |
| No file upload virus scanning | Medium | Medium | Medium (security) |
| Login lockout race condition | Medium | Low | Low-Medium (security) |
| No EF global query timeout | Low | Low | Low |
| Task aggregate size | Low | High | Low |
| Request body logging sanitization | Low | Low | Low |
