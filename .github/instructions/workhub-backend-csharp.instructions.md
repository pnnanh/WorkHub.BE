---
description: "Use when editing C# backend source files in src/, especially commands, queries, controllers, domain models, repositories, or DI wiring. Covers WorkHub modular-monolith boundaries, vertical slice placement, Result/CQRS patterns, naming/style, and validation before finishing a change."
name: "WorkHub Backend C# Rules"
applyTo: "src/**/*.cs"
---
# WorkHub Backend C# Rules

- Preserve `API -> Application -> Domain`. Infrastructure may implement inner-layer contracts but must not pull business rules outward.
- Keep modules isolated under `src/Modules/<Module>`. Cross-module coordination must use outbox/domain events, integration handlers, or `SharedKernel` integration service interfaces.
- Place new use cases in vertical slices: `Commands/<UseCase>/` or `Queries/<UseCase>/`, with request, handler, and validator grouped together.
- Keep controllers thin. Build the command or query, call `IRequestSender`, and map results with `ToActionResult()`. Do not access repositories or `DbContext` directly from API code.
- Commands return `Result` or `Result<T>`. Queries return DTOs or read models. Expected business failures use `Result.Failure(...)`, not exceptions.
- Keep the domain model rich: enforce state changes in aggregate methods, raise meaningful domain events, and keep repositories focused on aggregate roots.
- Match local conventions: `sealed` controllers/handlers/validators, file-scoped namespaces, `PascalCase` public types and members, `_camelCase` private fields.
- Reuse abstractions from `src/BuildingBlocks` and `src/SharedKernel` before introducing new wrappers, helper layers, or base classes.
- Preserve surrounding formatting. There is no repo-wide `.editorconfig`, so avoid unrelated whitespace, using-order, or style churn.
- Before finishing non-trivial code changes, build the affected host project(s) and run targeted tests first. See [AGENTS.md](../../AGENTS.md), [docs/DEVELOPMENT.md](../../docs/DEVELOPMENT.md), and [docs/ARCHITECTURE.md](../../docs/ARCHITECTURE.md) for commands and deeper rules.
- Follow local examples when unsure, especially [TasksController](../../src/Modules/Tasks/Tasks.API/Controllers/TasksController.cs), [ActivateUserCommandHandler](../../src/Modules/Users/Users.Application/Commands/ActivateUser/ActivateUserCommandHandler.cs), and [ModuleExtensions](../../src/WebApi/Extensions/ModuleExtensions.cs).