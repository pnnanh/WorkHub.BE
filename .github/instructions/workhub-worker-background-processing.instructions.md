---
description: "Use when editing outbox, scheduled job, reminder, cleanup, or hosted background-service code in WorkHub.BE. Covers per-iteration scopes, cancellation, exponential backoff, idempotent skip-vs-retry decisions, worker DI wiring, and retry-safe background processing."
name: "WorkHub Worker Background Processing Rules"
applyTo:
  - "src/WorkHub.OutboxWorker/**/*.cs"
  - "src/BuildingBlocks/Outbox/**/*.cs"
  - "src/BuildingBlocks/ScheduledJobs/**/*.cs"
---

# WorkHub Worker Background Processing Rules

- Use this alongside [AGENTS.md](../../AGENTS.md), [docs/ARCHITECTURE.md](../../docs/ARCHITECTURE.md), and [docs/INFRASTRUCTURE.md](../../docs/INFRASTRUCTURE.md). Follow the existing patterns in [src/WorkHub.OutboxWorker/Program.cs](../../src/WorkHub.OutboxWorker/Program.cs), [src/WorkHub.OutboxWorker/BackgroundServices/OutboxBackgroundService.cs](../../src/WorkHub.OutboxWorker/BackgroundServices/OutboxBackgroundService.cs), [src/WorkHub.OutboxWorker/Handlers/TaskReminderPushNotificationHandler.cs](../../src/WorkHub.OutboxWorker/Handlers/TaskReminderPushNotificationHandler.cs), [src/BuildingBlocks/Outbox/OutboxProcessor.cs](../../src/BuildingBlocks/Outbox/OutboxProcessor.cs), and [src/BuildingBlocks/ScheduledJobs/ScheduledJobProcessor.cs](../../src/BuildingBlocks/ScheduledJobs/ScheduledJobProcessor.cs).
- Keep `BackgroundService` types orchestration-only. Resolve scoped processors and services inside each loop iteration or shutdown drain via `IServiceScopeFactory`; do not inject scoped `DbContext`, repositories, or handlers directly into hosted services. If scope resolution throws an `InvalidOperationException` for a missing registration, log as Fatal and stop the hosted service rather than continuing the polling loop.
- Reuse existing primitives before adding a new abstraction: `OutboxProcessor`, `ScheduledJobProcessor`, `IScheduledJobHandler`, `IReminderService`, `ICleanupService`, `IOutboxRepository`, and `IScheduledJobRepository`.
- Pass the provided `CancellationToken` through every async call. Let `OperationCanceledException` end shutdown paths cleanly; only catch non-cancellation exceptions for logging and backoff.
- Preserve the current retry model using this layer-ownership table:
  1. Entity no longer needs work (missing, completed, cancelled, reassigned) → log the state and return (idempotent skip; handler's responsibility).
  2. Transient or unexpected failure that should be retried → throw from the handler (processor retries and owns persisted status/retry transitions).
  3. Exponential backoff timing → loop-level service only.
  Processors must enforce a maximum retry count (use the configured `MaxRetryCount` option). Messages or jobs exceeding this limit must be transitioned to a Dead/Poisoned status and excluded from future processing scans.
- Keep polling and cleanup bounded: respect configured batch sizes and intervals, prefer filtered queries with `AsNoTracking()` for scans, and use `ExecuteUpdateAsync`, `ExecuteDeleteAsync`, or targeted SQL for bulk maintenance. Wrap bulk `ExecuteUpdateAsync`/`ExecuteDeleteAsync` calls in a transaction when partial application would leave data inconsistent, and ensure the transaction is rolled back on cancellation.
- Avoid cross-module shortcut logic in the worker. If a flow needs module data, use an existing repository, read store, or module `DbContext` pattern already accepted in the codebase, and keep business-rule decisions in module domain or application layers.
- Preserve observability with structured logs that include message or job ids, entity ids, retry counts, scheduled times, and durations. Do not log sensitive payload data or secrets.
- Keep startup and shutdown behavior deliberate: staggered startup delays must not exceed 5 seconds and should default to 1–2 seconds unless configured otherwise. Final drain work in `StopAsync` must complete within the host shutdown timeout (default 5 s) and must exit immediately when the cancellation token is signalled.
- When adding new worker behavior, wire options, handlers, repositories, and hosted services through [src/WorkHub.OutboxWorker/Program.cs](../../src/WorkHub.OutboxWorker/Program.cs) instead of ad hoc service locators or static state.
- Validate proportionately: build `src/WorkHub.OutboxWorker/WorkHub.OutboxWorker.csproj` first, then run relevant unit or integration tests if shared processors, messaging contracts, or module boundaries changed.
