# WorkHub.BE — Executive Summary

> **Audit Type:** Architecture Reconstruction & Production Readiness Review  
> **Date:** 2026-05-26  
> **Scope:** Entire backend source code (`src/`, `tests/`)  
> **Methodology:** Code-first reverse engineering — all findings are evidence-based

---

## 1. System Overview

WorkHub.BE is a **Modular Monolith** built on **.NET 10 / ASP.NET Core** that implements a comprehensive team-collaboration platform. The system exposes three API surfaces: a versioned REST API (`/api/v1/...`), a GraphQL endpoint (`/graphql` — HotChocolate), and real-time WebSockets via **SignalR** (`/hubs/chat`, `/hubs/notifications`).

The runtime is split across **two hosted processes**:

| Process                    | Role                                                         |
| -------------------------- | ------------------------------------------------------------ |
| `src/WebApi`               | HTTP host — serves REST, GraphQL, SignalR                    |
| `src/WorkHub.OutboxWorker` | Background worker — outbox dispatch, scheduled jobs, cleanup |

The codebase contains **11 bounded-context modules**, each strictly following a four-layer layout (`Domain → Application → Infrastructure → API`). A shared `BuildingBlocks` project provides the CQRS skeleton, Result pattern, Outbox, Pagination, Idempotency, and Domain-event abstractions. `SharedKernel` provides cross-module contracts, permissions, caching keys, and integration service interfaces.

---

## 2. Architecture Style

| Dimension                | Decision                                                          |
| ------------------------ | ----------------------------------------------------------------- |
| **Overall style**        | Modular Monolith (single deployable binary, isolated modules)     |
| **Intra-module pattern** | Clean Architecture (Domain → Application ← Infrastructure ← API)  |
| **Business pattern**     | Domain-Driven Design with rich aggregates                         |
| **API handling**         | CQRS via custom `IRequestSender` (no MediatR)                     |
| **Async reliability**    | Transactional Outbox (SQL Server-backed)                          |
| **Cross-module sync**    | Integration service interfaces in SharedKernel                    |
| **Cross-module async**   | Integration events via Outbox → `IdempotentDomainEventHandler<T>` |
| **Realtime**             | SignalR with optional Redis backplane                             |
| **Messaging**            | RabbitMQ (optional, feature-flagged)                              |
| **Database**             | SQL Server with per-module schema isolation                       |
| **Caching**              | Redis (tag-based invalidation) with in-memory fallback            |
| **Search**               | Elasticsearch (optional)                                          |
| **Auth**                 | JWT Bearer (HS256), refresh-token rotation, token blacklisting    |
| **Observability**        | OpenTelemetry (tracing + metrics) + Serilog + Sentry              |

---

## 3. Module Inventory

| Module          | Bounded Context   | Schema          | Key Aggregates                                   |
| --------------- | ----------------- | --------------- | ------------------------------------------------ |
| `Auth`          | Authentication    | `auth`          | `RefreshToken`, `LoginAttempt`                   |
| `Users`         | User Identity     | `users`         | `User`                                           |
| `Organization`  | Org Management    | `organization`  | `Organization` (+ Member, Invitation)            |
| `Teams`         | Team Structure    | `teams`         | `Team` (+ TeamMember)                            |
| `Tasks`         | Work Items        | `tasks`         | `Task` (+ Comment, Checklist, Label, Dependency) |
| `Calendar`      | Scheduling        | `calendar`      | `CalendarEvent` (+ Participant)                  |
| `Meetings`      | Meeting Lifecycle | `meetings`      | `Meeting` (+ Attendee, AgendaItem, ActionItem)   |
| `Chat`          | Messaging         | `chat`          | `ChatRoom` (+ Message, RoomMember, Reaction)     |
| `Notifications` | Alert Delivery    | `notifications` | `Notification`                                   |
| `FileStorage`   | File Metadata     | `filestorage`   | `StoredFile`                                     |
| `AuditLog`      | Activity Audit    | `auditlog`      | `AuditEntry`                                     |

---

## 4. Key Findings

### 4.1 Strengths

- **Excellent module isolation**: No direct aggregate-level cross-dependencies; all cross-module calls flow through `SharedKernel` integration service interfaces or domain events.
- **Robust reliability design**: Outbox pattern ensures domain events are never lost on application crash. Idempotent handlers prevent duplicate processing on replay.
- **Rich domain model**: Aggregates enforce invariants internally; no anemic models observed.
- **Layered caching strategy**: Tag-based Redis cache with per-resource TTLs avoids stale data in membership, profile, and task queries.
- **Security-first middleware**: `SecurityHeadersMiddleware`, `TokenValidationMiddleware`, and `OrganizationContextMiddleware` form a solid perimeter.
- **Optimistic concurrency**: All aggregates carry SQL Server `RowVersion` tokens; concurrent updates fail-fast rather than silently overwriting.
- **Observability ready**: OpenTelemetry + Sentry + structured Serilog, with correlation IDs on every request.

### 4.2 Risks

| Risk                                                                                                    | Severity   | Area                                            |
| ------------------------------------------------------------------------------------------------------- | ---------- | ----------------------------------------------- |
| Custom mediator uses **reflection-based dispatch**                                                      | Medium     | `BuildingBlocks/Cqrs/CustomRequestSender.cs`    |
| **Sequential** domain event handler execution                                                           | Medium     | `BuildingBlocks/Domain/CustomEventPublisher.cs` |
| `Chat` messages paginated with cursor but **no global ordering guarantee** on write path                | Medium     | `Chat.Infrastructure/MessageRepository`         |
| `GetPermissionsQuery` has **45-second TTL** on auth claims — stale permissions window after role change | Medium     | `Auth.Application/Queries/GetPermissionsQuery`  |
| No **circuit breaker** around integration service calls in most modules                                 | Medium     | `SharedKernel/Interfaces/`                      |
| RabbitMQ is **feature-flagged off by default** — async cross-process messaging is opt-in                | Low-Medium | `WebApi/Program.cs`                             |
| `IIdempotencyRequest.IdempotencyKey` is **nullable Guid** — nulls bypass dedup check                    | Low-Medium | `BuildingBlocks/Idempotency`                    |
| Elasticsearch is **optional** — search degrades silently to DB-backed full-text                         | Low        | `Infrastructure/Search`                         |
| No **EF migration lock** mechanism for concurrent startup                                               | Low        | All module DbContexts                           |
| `OrganizationFilterAuditInterceptor` adds EF query overhead on every query                              | Low        | `Infrastructure/Database`                       |

---

## 5. High-Risk Areas

1. **Permission cache staleness** (`auth:permissions:{userId}` — 45 s TTL + 2 min `CacheKeys.AuthPermissions`). A role change in Organization module does not immediately invalidate an active user's JWT permission set in the Auth cache. Cache invalidation handlers exist (`MemberAddedInvalidatePermissionCacheHandler`, `MemberRemovedInvalidatePermissionCacheHandler`) but fire asynchronously through the Outbox; there is a window of up to `OutboxPollingInterval + TTL` where a removed member retains elevated permissions.

2. **Sequential event handler execution** — `CustomEventPublisher` iterates handlers in a `foreach` loop. A slow or failing handler delays all subsequent handlers. There is no timeout or isolation per handler.

3. **Reflection-based CQRS dispatch** — `CustomRequestSender` resolves and invokes handlers via `IServiceProvider` + reflection. While functional, it bypasses compile-time handler existence checks and adds minor overhead per request compared to source-generated approaches.

4. **Message sequence numbers in Chat** use Redis INCR (`chat:sequence:{roomId}`). If Redis is unavailable, the fallback is not defined — message ordering may break under Redis outage scenarios.

5. **No pagination on domain event handler fan-out** — Large organizations (e.g., 1000 members) may generate thousands of notification or cache-invalidation events atomically, stressing the Outbox and downstream handlers.

---

## 6. Production Readiness Assessment

| Category                     | Rating    | Notes                                                                 |
| ---------------------------- | --------- | --------------------------------------------------------------------- |
| **Architecture correctness** | ✅ High   | Module boundaries well-enforced, DDD applied consistently             |
| **Data reliability**         | ✅ High   | Outbox + optimistic concurrency + idempotency                         |
| **Security**                 | ✅ High   | JWT rotation, token blacklisting, permission guards                   |
| **Observability**            | ✅ High   | OTel + Sentry + correlation IDs + health checks                       |
| **Scalability (horizontal)** | ⚠️ Medium | Redis backplane + distributed rate limiting in place; RabbitMQ opt-in |
| **Performance**              | ⚠️ Medium | Good caching; reflection dispatch; sequential event handlers          |
| **Operational tooling**      | ✅ High   | Admin outbox management, feature flags, dead-letter retry API         |
| **Test coverage**            | ⚠️ Medium | Unit + Integration + E2E test projects exist; coverage unknown        |
| **Deployment readiness**     | ✅ High   | Docker Compose, health probes, migration scripts                      |

**Overall:** The system is architecturally sound and production-capable. The outstanding risks are manageable with targeted improvements (see `10_TECHNICAL_DEBT.md`).
