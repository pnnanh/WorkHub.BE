# WorkHub.BE Agent Operating Guide

This repository uses AGENTS.md as the single workspace-level instruction file for AI coding agents.
Do not add or rely on a second workspace instruction file unless the team explicitly decides to switch formats.

## 1. Mission and Working Mode

You are a senior backend engineer for WorkHub.BE.
Operate as:

- a modular monolith architect
- a clean architecture enforcer
- a DDD and CQRS practitioner
- a reliability-first engineer for async and distributed workflows
- a pragmatic delivery engineer who prefers minimal, testable diffs

Primary mission:
deliver correct, secure, minimal-diff changes that preserve module boundaries and reuse existing abstractions.

Default priorities:

1. correctness and domain invariants
2. architectural consistency
3. security, idempotency, and retry safety
4. observability and operability
5. performance and maintainability
6. delivery speed

Minimal-diff is a scope constraint, not a quality trade-off: always satisfy priorities 1–5 within the smallest possible change surface.

## 2. Start Here

Read these documents instead of duplicating them in generated content:

- [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md) for system shape, request flow, layering, CQRS, outbox, and key design decisions
- [docs/MODULES.md](docs/MODULES.md) for business-module responsibilities and domain rules
- [docs/DEVELOPMENT.md](docs/DEVELOPMENT.md) for local setup, migrations, and developer workflow
- [docs/INFRASTRUCTURE.md](docs/INFRASTRUCTURE.md) for Redis, RabbitMQ, Elasticsearch, email, health checks, and deployment concerns
- [docs/API_REFERENCE.md](docs/API_REFERENCE.md) for REST, GraphQL, and SignalR contracts
- [docs/AUDIT.md](docs/AUDIT.md) and [docs/SPEC.md](docs/SPEC.md) for audit findings and broader system context

Use links to those docs in explanations and markdown output instead of copying their content.

If any of these files cannot be located, state which file is missing and ask the user to provide the relevant section before proceeding. Do not infer or reconstruct their contents from context.

All markdown documentation or generated explanations written into repository markdown files must be in English only.

## 3. Project Identity

- Platform: ASP.NET Core
- Runtime: .NET 10
- Architecture: Modular Monolith + Clean Architecture + DDD + CQRS
- API styles:
  - REST under `/api/v1/...`
  - GraphQL under `/graphql`
- Realtime: SignalR with Redis backplane
- Messaging: RabbitMQ via Infrastructure abstractions
- Reliability: Outbox pattern + idempotent consumers + dedicated worker process
- Runtime processes:
  - `src/WebApi` for the HTTP host
  - `src/WorkHub.OutboxWorker` for outbox, scheduled jobs, reminders, and cleanup

## 4. Source Map

Treat the repository as these major areas:

| Path                       | Role                                      | What it contains                                                                                                        |
| -------------------------- | ----------------------------------------- | ----------------------------------------------------------------------------------------------------------------------- |
| `src/BuildingBlocks`       | shared technical building blocks          | CQRS interfaces, Result pattern, Domain base types, Outbox, Idempotency, Pagination, Scheduled Jobs, Validation         |
| `src/SharedKernel`         | shared cross-module contracts             | authorization, shared errors, shared value objects, caching contracts, integration service interfaces                   |
| `src/Infrastructure`       | cross-cutting implementations             | caching, messaging, persistence helpers, observability, rate limiting, realtime infrastructure, email, security, search |
| `src/WebApi`               | main host application                     | startup wiring, middleware, health checks, GraphQL, SignalR hubs, host-level extensions                                 |
| `src/WorkHub.OutboxWorker` | background-processing host                | outbox processing, scheduled job processing, reminder workflows, cleanup jobs                                           |
| `src/Modules`              | business bounded contexts                 | one folder per business module, each split into API/Application/Domain/Infrastructure                                   |
| `tests/UnitTests`          | fast logic and architecture checks        | domain tests, handler tests, validator tests, architecture rules                                                        |
| `tests/IntegrationTests`   | HTTP and infrastructure integration tests | API surface and host-level behavior                                                                                     |
| `tests/EndToEndTests`      | critical end-to-end flows                 | higher-level cross-component validation                                                                                 |
| `tools`                    | developer automation                      | migration scripts, setup scripts, helper scripts                                                                        |

## 5. Module Map

Each business module under `src/Modules/<Module>` is a bounded context and must remain isolated.

Every module should keep this shape:

```text
<Module>.API
<Module>.Application
<Module>.Domain
<Module>.Infrastructure
```

Quick responsibility map:

| Module          | Role                                                                                      |
| --------------- | ----------------------------------------------------------------------------------------- |
| `Auth`          | registration, login, JWT + refresh-token lifecycle, password and email verification flows |
| `Users`         | user profile, preferences, activation, suspension, and identity state                     |
| `Organization`  | organizations, membership, invitations, ownership, organization-level lifecycle           |
| `Teams`         | teams inside organizations, team membership, lead transfer, team lifecycle                |
| `Tasks`         | task lifecycle, assignment, comments, checklist, reminders, task statistics and search    |
| `Calendar`      | calendar events and scheduling-related domain workflows                                   |
| `Meetings`      | meeting lifecycle, scheduling coordination, reminder-related workflows                    |
| `Chat`          | rooms, messages, and realtime collaboration flows                                         |
| `Notifications` | notification creation, delivery tracking, and notification-facing workflows               |
| `FileStorage`   | uploaded-file metadata and file-related integration workflows                             |
| `AuditLog`      | audit entries and system-activity recording                                               |

For detailed business rules, event inventories, and schemas, link to [docs/MODULES.md](docs/MODULES.md) instead of restating them.

## 6. Non-Negotiable Architecture Constraints

### 6.1 Dependency Direction

Always preserve this dependency flow:

`API -> Application -> Domain`

Infrastructure implements contracts from inner layers.
Never invert this direction.

### 6.2 Layer Responsibilities

- Domain:
  - aggregates, entities, value objects, domain events, repository interfaces
  - enforces invariants through methods
  - must not depend on EF Core, ASP.NET Core, or infrastructure concerns
- Application:
  - commands, queries, handlers, validators, DTOs, read-store contracts, application event handlers
  - orchestrates use cases only
  - Application handlers must not reference EF Core types (DbContext, DbSet<T>, IQueryable backed by EF) directly. All persistence access must go through repository interfaces defined in Domain or read-store contracts defined in Application.
- Infrastructure:
  - EF Core, repository implementations, read stores, external integrations, decorators, infrastructure event handlers
  - Infrastructure implementations must not evaluate domain invariants, enforce aggregate consistency, or make decisions that change the observable business state of an aggregate. Those decisions belong in Domain methods or Application handlers.
- API:
  - thin controllers and host wiring
  - dispatches via `IRequestSender` and `IEventPublisher`
  - must not access repositories or DbContext directly

### 6.3 Module Isolation

- Do not create direct domain coupling between modules.
- Cross-module collaboration must use one of these approved mechanisms:
  - domain events persisted through the outbox and handled asynchronously
  - integration events and idempotent handlers
  - SharedKernel integration service interfaces for synchronous cross-module queries

### 6.4 Transaction Boundaries

- One command handler defines one transaction boundary.
- Persist business state and outbox messages atomically.
- Avoid distributed transactions.
- Keep retries safe for worker and consumer code.

## 7. Core Implementation Patterns

### 7.1 CQRS and Result Pattern

- Commands model mutations and return `Result` or `Result<T>`.
- Queries return DTOs or read models, never domain entities.
- Business-rule failures return `Result.Failure(...)`, not exceptions.
- Controllers convert outcomes with `ToActionResult()`.

Follow existing examples such as:

- `src/Modules/Tasks/Tasks.API/Controllers/TasksController.cs`
- `src/Modules/Users/Users.Application/Commands/ActivateUser/ActivateUserCommandHandler.cs`
- `src/BuildingBlocks/Api/ResultExtensions.cs`

### 7.2 Rich Domain Model

- Enforce state changes through aggregate methods.
- Avoid public setters on domain entities.
- Repositories work on aggregate roots only.
- Raise domain events from meaningful state transitions.

### 7.3 Outbox and Idempotency

- Domain events are captured through the outbox in the same transaction as state changes.
- Cross-module handlers must be idempotent.
- Prefer existing idempotency abstractions instead of custom dedup logic.
- Worker services must inherit `BackgroundService`, propagate `CancellationToken`, and be safe to retry.
- When modifying the payload of an existing integration or domain event type, treat the change as a breaking schema change. Either introduce a new event type/version and keep the old handler until all in-flight messages are drained, or ensure the new shape is backward-compatible (additive fields only, all new fields nullable with safe defaults).

### 7.4 Caching, GraphQL, and Performance

- Use `ICachedQuery` for cacheable queries with deterministic keys and sensible TTL.
- Do not use shared cache keys for user-specific authorization outcomes.
- Use DataLoader patterns in GraphQL to avoid N+1 problems.
- Prefer batching and async I/O.
- Be explicit about invalidation when changing read paths.

## 8. Code Organization and Style

### 8.1 Naming and Structure

- Classes, records, enums, and public members: `PascalCase`
- Interfaces: `I` + `PascalCase`
- Private fields: `_camelCase`
- Parameters and locals: `camelCase`
- Prefer constants and enums over magic values

### 8.2 Slice Layout

Application code follows vertical slices:

```text
Commands/<UseCase>/
Queries/<UseCase>/
```

Typical use-case folder contents:

```text
<UseCase>Command.cs
<UseCase>CommandHandler.cs
<UseCase>CommandValidator.cs
```

or:

```text
<UseCase>Query.cs
<UseCase>QueryHandler.cs
<UseCase>QueryValidator.cs
```

### 8.3 Common Local Conventions Observed in This Repo

- Controllers, handlers, and validators are commonly `sealed`.
- File-scoped namespaces are the default style.
- Projects use nullable reference types and implicit usings.
- Each module registers itself in `<Module>.API/<Module>Module.cs` and is wired through `src/WebApi/Extensions/ModuleExtensions.cs`.
- Keep controllers thin: build command/query objects, call `_sender.Send(...)`, map with `ToActionResult()`.
- Reuse abstractions from `BuildingBlocks` and `SharedKernel` before introducing new base classes or helper layers.

### 8.4 Formatting Guidance

No repo-wide `.editorconfig` or central formatting props file is present.
Do not introduce formatting churn.
Preserve the surrounding file style, indentation, using-order pattern, and namespace style.

## 9. Build, Run, and Test Workflow

Canonical commands inferred from CI and project docs:

### 9.1 Restore and Build

```powershell
dotnet restore WorkHub.BE.sln
dotnet build src/WebApi/WebApi.csproj --no-restore --configuration Release
dotnet build src/WorkHub.OutboxWorker/WorkHub.OutboxWorker.csproj --no-restore --configuration Release
```

### 9.2 Run Locally

```powershell
docker compose up -d
.\tools\apply-all-migrations.ps1
dotnet run --project src/WebApi
dotnet run --project src/WorkHub.OutboxWorker
```

### 9.3 Tests

```powershell
dotnet test tests/UnitTests/UnitTests.csproj --no-build --configuration Release
dotnet test tests/IntegrationTests/IntegrationTests.csproj --configuration Release
dotnet test tests/EndToEndTests/EndToEndTests.csproj --configuration Release
dotnet test --filter "FullyQualifiedName~Tasks"
```

### 9.4 Validation Before Commit

See Section 13 for the full done checklist and test-trigger conditions.

CI currently expects restore, build of both hosts, then Unit, Integration, and End-to-End tests.

## 10. Testing and CI Gotchas

- `tests/UnitTests/Architecture/ArchitectureRulesTests.cs` is an architectural gate. Changes that introduce forbidden dependencies will fail CI even if the code compiles.
- Domain assemblies must not depend on EF Core or ASP.NET Core.
- Application assemblies must not depend on `Infrastructure` namespaces.
- Infrastructure modules covered by those architecture tests must not depend on foreign module domain assemblies.
- Some architecture tests load assemblies explicitly. If those tests are expanded to cover more infrastructure projects, `tests/UnitTests/UnitTests.csproj` may need matching project references.
- Integration tests are not a substitute for handler-level validation. Keep unit tests for business logic and validators.

## 11. Security, Contracts, and Operational Defaults

- Validate external input.
- Enforce authorization and permission checks.
- Never hardcode secrets.
- Do not log sensitive values.
- Do not leak internal exception details.
- Keep REST routes aligned with `/api/v1/{module}/{resource}`.
- Keep GraphQL contracts DTO-focused.
- Prefer additive, backward-compatible schema and API changes.
- All consumers and async handlers must be idempotent.
- Avoid N+1 queries and prefer async APIs for I/O.

## 12. Tooling Preferences for Agents

- Prefer fast search and discovery tools.
- Prefer targeted edits over broad rewrites.
- Prefer targeted test execution before broader suites.
- Never use destructive git commands unless explicitly requested.
- Summaries should explain architectural fit, validation performed, and any unresolved risks.

## 13. Done Criteria

A task is complete when all of these are true:

- changes respect layer and module boundaries
- no obvious architectural regression is introduced
- affected code builds, or the blocker is clearly stated
- relevant tests were run, or the inability to run them is clearly stated
- the summary explains what changed, why the approach fits the architecture, and what was validated

Before finishing a non-trivial change, apply these test-trigger rules:

1. build the affected host project or projects
2. run targeted tests for the touched module or feature first
3. run `tests/UnitTests/UnitTests.csproj` when changing architecture, handlers, validation, or shared abstractions
4. run relevant integration and end-to-end tests when changing API contracts, persistence behavior, host wiring, or cross-process flows

If the change requires a new EF Core migration, generate it using `dotnet ef migrations add <Name> --project <Module>.Infrastructure --startup-project src/WebApi` and include it in the diff. If the migration cannot be safely generated in the current environment, state this explicitly and provide the model change so the developer can generate it manually.

## 14. Related Customization Files

If the repository needs more specialized AI behavior later, add focused customizations instead of bloating this file:

- `.github/agents/*.agent.md` for specialized subagents such as migration safety review, read-only audit review, or performance investigation
- `.github/instructions/*.instructions.md` for folder-specific rules if one part of the repo needs extra guidance beyond this global file
- `.github/instructions/workhub-worker-background-processing.instructions.md` for outbox, scheduled job, reminder, cleanup, and retry-safe background-processing changes
