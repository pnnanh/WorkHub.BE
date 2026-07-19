---
name: workhub-backend-change
description: "Implement or review WorkHub.BE backend changes. Use when touching CQRS handlers, controllers, validators, domain aggregates, outbox or integration events, module boundaries, or targeted .NET validation commands."
argument-hint: "Describe the module or slice to change, for example: Tasks command handler, Auth login flow, or outbox consumer."
---

# WorkHub Backend Change

Use this skill for repeatable backend work inside WorkHub.BE modules. This skill complements [AGENTS.md](../../../AGENTS.md); it should not replace the always-on repository instructions.

## When to Use

- Add or fix a command, query, validator, controller, aggregate method, or repository implementation.
- Change behavior that affects outbox processing, integration events, caching, GraphQL, SignalR, or idempotent consumers.
- Review whether a change fits the repository's Clean Architecture, DDD, and CQRS boundaries.
- Decide which build and test commands are proportionate for a backend change.

## Start Here

Open the repo guidance before editing code:

- [AGENTS.md](../../../AGENTS.md)
- [docs/ARCHITECTURE.md](../../../docs/ARCHITECTURE.md)
- [docs/MODULES.md](../../../docs/MODULES.md)
- [docs/DEVELOPMENT.md](../../../docs/DEVELOPMENT.md)
- [docs/API_REFERENCE.md](../../../docs/API_REFERENCE.md)
- [docs/INFRASTRUCTURE.md](../../../docs/INFRASTRUCTURE.md)

If any linked document is inaccessible, stop and notify the user before proceeding. Do not infer architectural rules from the change request alone.

## Workflow

When rules conflict, apply them in this order: (1) hard architectural boundaries, (2) reliability/idempotency, (3) coding conventions.

1. Identify the affected bounded context and stay inside its slice first:
   - `src/Modules/<Module>/<Module>.API`
   - `src/Modules/<Module>/<Module>.Application`
   - `src/Modules/<Module>/<Module>.Domain`
   - `src/Modules/<Module>/<Module>.Infrastructure`
2. Preserve the repository's hard boundaries:
   - Keep the dependency direction `API -> Application -> Domain`.
   - Do not create direct domain coupling between modules.
   - Controllers stay thin and dispatch through `IRequestSender` or `IEventPublisher`.
   - Commands return `Result` or `Result<T>`; queries return DTOs or read models.
   - Use `Result.Failure(...)` for business-rule failures instead of exceptions.
   - Query handlers return a DTO or read model directly (not wrapped in Result); place DTOs in the Application layer under `Queries/<QueryName>/`.
3. Reuse existing examples before introducing a new pattern:
   - [src/Modules/Tasks/Tasks.API/Controllers/TasksController.cs](../../../src/Modules/Tasks/Tasks.API/Controllers/TasksController.cs)
   - [src/Modules/Users/Users.Application/Commands/ActivateUser/ActivateUserCommandHandler.cs](../../../src/Modules/Users/Users.Application/Commands/ActivateUser/ActivateUserCommandHandler.cs)
   - [src/Modules/Tasks/Tasks.Application/Queries/GetTaskById/GetTaskByIdQueryHandler.cs](../../../src/Modules/Tasks/Tasks.Application/Queries/GetTaskById/GetTaskByIdQueryHandler.cs)
   - [src/BuildingBlocks/Api/ResultExtensions.cs](../../../src/BuildingBlocks/Api/ResultExtensions.cs)
   - [src/WebApi/Extensions/ModuleExtensions.cs](../../../src/WebApi/Extensions/ModuleExtensions.cs)
4. Treat reliability concerns as first-class behavior:
   - Keep outbox writes atomic with state changes.
   - Make consumer and worker code safe to retry.
   - Preserve idempotency when handling integration or domain-event driven workflows.
5. Preserve local coding conventions:
   - File-scoped namespaces, nullable reference types, implicit usings.
   - `sealed` controllers, handlers, and validators are common.
   - Reuse `BuildingBlocks` and `SharedKernel` abstractions before adding new helpers.

## Validation

Stop at the first failing command, report the failure output to the user, and do not proceed to subsequent build or test steps until the failure is resolved.

Run only `tests/UnitTests/UnitTests.csproj` unless the change touches:
- an API controller or route → also run `tests/IntegrationTests/IntegrationTests.csproj`
- host wiring, outbox worker, or cross-process flows → also run `tests/EndToEndTests/EndToEndTests.csproj`

```powershell
dotnet restore WorkHub.BE.sln
dotnet build src/WebApi/WebApi.csproj --no-restore --configuration Release
dotnet build src/WorkHub.OutboxWorker/WorkHub.OutboxWorker.csproj --no-restore --configuration Release
dotnet test tests/UnitTests/UnitTests.csproj --no-build --configuration Release
dotnet test tests/IntegrationTests/IntegrationTests.csproj --configuration Release
dotnet test tests/EndToEndTests/EndToEndTests.csproj --configuration Release
```

Prefer targeted checks when possible: run module-specific or handler-specific tests before the full suite.

## Common Failure Modes

- Architecture tests can fail even when the solution builds if a change introduces forbidden dependencies.
- Direct `Infrastructure` references from application code violate repo rules.
- Cross-module business behavior should use outbox-backed events, integration handlers, or approved shared contracts instead of direct domain references.
- Broad formatting churn is risky because the repo does not enforce a single central formatting file.