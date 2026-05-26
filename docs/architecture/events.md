# WorkHub.BE — Event & Queue Architecture

## 1. Overview

WorkHub.BE uses a **Transactional Outbox Pattern** as the primary reliability mechanism for domain event propagation. Optionally, **RabbitMQ** is used for cross-process messaging (email, notifications). All event handlers are idempotent.

---

## 2. Domain Event Capture (Outbox)

### 2.1 How Domain Events Are Captured

```
AggregateRoot.SomeStateChange()
  └─ this._domainEvents.Add(new SomeDomainEvent(this.Id))

DbContext.SaveChangesAsync()
  └─ OutboxInterceptor.SavingChangesAsync() [EF SaveChanges interceptor]
      ├─ Scans all tracked AggregateRoot instances for domain events
      ├─ Serializes each event to JSON
      ├─ Creates OutboxMessage { Id, OccurredOn, Type (fully-qualified name), Content }
      ├─ Inserts OutboxMessage rows in the SAME transaction as the business data
      └─ Clears domain events from aggregates
```

**Key property:** The outbox insert is **atomic** with the business state change. If the application crashes after `COMMIT`, no events are lost — they are in the DB.

### 2.2 Outbox Message Schema

```
outbox.OutboxMessages
├─ Id           (GUID)
├─ OccurredOn   (datetime2)
├─ Type         (e.g., "Tasks.Domain.Events.TaskCreatedDomainEvent")
├─ Content      (JSON payload)
├─ ProcessedAt  (NULL = pending)
├─ Error        (last processing error, for debugging)
├─ Priority     (int, higher = processed first)
└─ RetryCount   (incremented on each failure)
```

---

## 3. Outbox Processing (WorkHub.OutboxWorker)

### 3.1 OutboxBackgroundService

```
OutboxBackgroundService (BackgroundService)
  ├─ Polls: outbox.OutboxMessages WHERE ProcessedAt IS NULL ORDER BY Priority DESC, OccurredOn ASC
  ├─ Batch size: configurable (default: 20 per iteration)
  ├─ Poll interval: configurable (e.g., 5 seconds)
  ├─ Concurrency: processes batch items sequentially (no parallel handler invocation)
  ├─ CancellationToken: propagated to all handlers
  │
  └─ For each message:
      OutboxProcessor.ProcessAsync(message, ct)
        ├─ Deserializes: event from JSON (System.Text.Json, type from "Type" field)
        ├─ Resolves: all IEventHandler<TEvent> from DI
        ├─ Executes: each handler sequentially
        │   ├─ Handler wraps in try/catch
        │   │   ├─ Success: mark message ProcessedAt = UtcNow
        │   │   └─ Failure: increment RetryCount, log Error, schedule retry
        │   └─ No handler = mark processed (no-op)
        └─ On max retries exceeded: message stays unprocessed (manual intervention via admin API)
```

### 3.2 Idempotency in Outbox Processing

Each integration event handler extends `IdempotentDomainEventHandler<TEvent>`:

```
IdempotentDomainEventHandler<TEvent>.HandleAsync(event, ct)
  ├─ IIdempotencyStore.HasProcessedAsync(messageId, handlerType)
  │   → Checks: outbox.ProcessedMessages WHERE Id = messageId AND HandlerType = handlerType
  │   → If found: SKIP (already processed — safe replay)
  ├─ Execute: handler business logic
  └─ IIdempotencyStore.MarkAsProcessedAsync(messageId, handlerType)
      → Inserts: outbox.ProcessedMessages
```

### 3.3 CleanupBackgroundService

```
CleanupBackgroundService (BackgroundService)
  ├─ Runs: on schedule (e.g., daily)
  ├─ Deletes: processed OutboxMessages older than retention period (e.g., 7 days)
  ├─ Deletes: ProcessedMessages older than retention period
  └─ Deletes: old/read Notifications older than retention period
```

---

## 4. Integration Event Catalog

### 4.1 Events Published

| Event | Publisher Module | Handler Modules |
|-------|-----------------|----------------|
| `UserRegisteredIntegrationEvent` | Users | Notifications (welcome email) |
| `UserProfileUpdatedIntegrationEvent` | Users | Cache invalidation handlers |
| `UserDeactivatedIntegrationEvent` | Users | Organization, Teams, Tasks, Meetings |
| `OrganizationCreatedIntegrationEvent` | Organization | AuditLog |
| `OrganizationArchivedIntegrationEvent` | Organization | Teams (archive all), AuditLog |
| `MemberAddedToOrganizationIntegrationEvent` | Organization | Cache invalidation, AuditLog |
| `MemberRemovedFromOrganizationIntegrationEvent` | Organization | Teams (remove from all), Tasks (unassign), Cache, AuditLog |
| `TeamMemberAddedIntegrationEvent` | Teams | AuditLog |
| `TeamMemberRemovedIntegrationEvent` | Teams | Tasks (reassign or unassign), AuditLog |
| `TeamArchivedIntegrationEvent` | Teams | Tasks (archive team-linked tasks), AuditLog |
| `TaskCreatedIntegrationEvent` | Tasks | Notifications, AuditLog |
| `TaskAssignedIntegrationEvent` | Tasks | Notifications (assignee alert), AuditLog |
| `TaskCompletedIntegrationEvent` | Tasks | Notifications (creator alert), AuditLog |
| `TaskOverdueDomainEvent` | Tasks (scheduled job) | Notifications (overdue alert), AuditLog |
| `CalendarEventCreatedDomainEvent` | Calendar | Notifications (participant alerts), AuditLog |
| `CalendarEventCancelledDomainEvent` | Calendar | Notifications, AuditLog |
| `MeetingCreatedIntegrationEvent` | Meetings | Notifications (attendee alerts), AuditLog |
| `MessageSentIntegrationEvent` | Chat | Notifications (offline user alerts), AuditLog |

### 4.2 Event Flow Diagram (Simplified)

```
User Action (HTTP)
  │
  ▼ (atomic)
[Domain Aggregate State Change + Domain Event]
  │ SaveChanges
  ▼ (atomic)
[outbox.OutboxMessages row inserted]
  │ poll (5s)
  ▼
[OutboxBackgroundService / OutboxProcessor]
  │ dispatch to handlers
  ├──► [IdempotentHandler A: Notifications Module]
  │      └─ Create Notification → Save → Realtime push (SignalR)
  ├──► [IdempotentHandler B: AuditLog Module]
  │      └─ Create AuditEntry → Save
  ├──► [IdempotentHandler C: Cache Invalidation]
  │      └─ Redis.DeleteAsync(cacheKey)
  └──► [IdempotentHandler D: Teams/Tasks cross-module]
         └─ Remove member from team / Unassign tasks → Save
```

---

## 5. RabbitMQ Messaging (Optional)

### 5.1 Configuration

```json
{
  "RabbitMQ": {
    "Enabled": true,
    "Host": "localhost",
    "Port": 5672,
    "Username": "workhub",
    "Password": "...",
    "VirtualHost": "/"
  }
}
```

Feature-flagged: if `RabbitMQ:Enabled = false`, messaging via RabbitMQ is skipped.

### 5.2 Exchanges

| Exchange | Type | Purpose |
|----------|------|---------|
| `workhub.events` | Topic | Domain event fan-out |
| `workhub.commands` | Direct | Targeted point-to-point commands |
| `workhub.delayed` | Headers | Time-delayed message delivery |

### 5.3 Producers and Consumers

**Producers** (via `IMessageBus.PublishAsync<TMessage>`):
- Any module can publish via the `IMessageBus` abstraction in Infrastructure

**Registered Consumers** (handled by `RabbitMqConsumerService<T>`):
| Consumer | Message | Action |
|----------|---------|--------|
| `SendEmailMessageConsumer` | `SendEmailEvent` | SMTP/SendGrid single email send |
| `SendTemplatedEmailMessageConsumer` | `SendTemplatedEmailEvent` | Templated email (SendGrid templates) |
| `SendBulkEmailMessageConsumer` | `SendBulkEmailEvent` | Bulk email dispatch |
| `SendNotificationMessageConsumer` | `SendNotificationEvent` | Single notification delivery |
| `SendBatchNotificationMessageConsumer` | `SendBatchNotificationEvent` | Bulk notification delivery |

### 5.4 Retry Mechanism

```
Message Processing Failure
  ├─ Attempt 1-3: RetryDelay = 5 seconds (exponential: 5s, 10s, 20s)
  ├─ After 3 failures: publish to dead-letter queue
  └─ Dead-letter queue: manual inspection + re-queue via admin API
```

PrefetchCount = 10 (flow control).

---

## 6. Scheduled Jobs (OutboxWorker)

`ScheduledJobProcessor` discovers all `IScheduledJobHandler` implementations via DI and executes them on schedule.

| Job | Schedule | Purpose |
|-----|----------|---------|
| `MarkOverdueTasksJob` | Every 15 minutes | Set `IsOverdue = true` on past-deadline tasks, raise `TaskOverdueDomainEvent` |
| `ProcessRemindersJob` | Every 5 minutes | Find due task/meeting reminders, dispatch notification events |
| `CleanupExpiredInvitationsJob` | Daily | Expire pending invitations past their expiry date |
| `CleanupExpiredTokensJob` | Daily | Remove expired RefreshTokens from DB |
| `NotificationCleanupJob` | Daily | Purge read notifications older than retention window |

Each job:
- Implements `IScheduledJobHandler`
- Is idempotent (safe to run multiple times — uses DB state as truth)
- Propagates `CancellationToken`
- Catches and logs errors without crashing the process

---

## 7. Realtime Event Push (SignalR)

After async processing, `IRealtimeEventPublisher` pushes to connected clients:

```
IdempotentHandler creates notification
  └─ IRealtimeEventPublisher.PublishAsync("NotificationReceived", userId, payload)
      └─ RedisNotificationPushService
          └─ IHubContext<NotificationHub>.Clients.User(userId)
              .SendAsync("NotificationReceived", notificationDto)
```

Redis backplane ensures delivery across multiple WebApi instances.

---

## 8. Event Ordering and Guarantees

| Guarantee | Implementation |
|-----------|---------------|
| At-least-once delivery | Outbox + retry (no message is dropped permanently) |
| No duplicate business effect | `IdempotentDomainEventHandler<T>` + `IIdempotencyStore` |
| Within-transaction consistency | Outbox interceptor inserts atomically with business state |
| Ordered within aggregate | Outbox rows ordered by `OccurredOn` + `Priority` |
| Cross-aggregate ordering | **Not guaranteed** — eventual consistency model |

### Known Limitations
- **No dead-letter API** (Outbox) — messages stuck on max retries require manual DB intervention
- **Sequential handler execution** — a slow handler delays all subsequent handlers in the batch
- **No backpressure** — high event volume can build up Outbox backlog; no circuit breaker on handlers
