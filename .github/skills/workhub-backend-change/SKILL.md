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

## Workflow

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
3. Reuse existing examples before introducing a new pattern:
   - [src/Modules/Tasks/Tasks.API/Controllers/TasksController.cs](../../../src/Modules/Tasks/Tasks.API/Controllers/TasksController.cs)
   - [src/Modules/Users/Users.Application/Commands/ActivateUser/ActivateUserCommandHandler.cs](../../../src/Modules/Users/Users.Application/Commands/ActivateUser/ActivateUserCommandHandler.cs)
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

Use the smallest relevant validation set first, then expand only if the change touches broader surfaces.

```powershell
dotnet restore WorkHub.BE.sln
dotnet build src/WebApi/WebApi.csproj --no-restore --configuration Release
dotnet build src/WorkHub.OutboxWorker/WorkHub.OutboxWorker.csproj --no-restore --configuration Release
dotnet test tests/UnitTests/UnitTests.csproj --no-build --configuration Release
dotnet test tests/IntegrationTests/IntegrationTests.csproj --configuration Release
dotnet test tests/EndToEndTests/EndToEndTests.csproj --configuration Release
```

Prefer targeted checks when possible:

- Run module-specific or handler-specific tests first.
- Run `tests/UnitTests/UnitTests.csproj` when touching architecture boundaries, validators, handlers, or shared abstractions.
- Run integration or end-to-end tests when changing API contracts, persistence behavior, host wiring, or cross-process flows.

## Common Failure Modes

- Architecture tests can fail even when the solution builds if a change introduces forbidden dependencies.
- Direct `Infrastructure` references from application code violate repo rules.
- Cross-module business behavior should use outbox-backed events, integration handlers, or approved shared contracts instead of direct domain references.
- Broad formatting churn is risky because the repo does not enforce a single central formatting file.