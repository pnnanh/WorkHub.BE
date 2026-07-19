---
description: "Use when editing C# backend source files in src/, especially commands, queries, controllers, domain models, repositories, or DI wiring. Covers WorkHub modular-monolith boundaries, vertical slice placement, Result/CQRS patterns, naming/style, and validation before finishing a change."
name: "WorkHub Backend C# Rules"
applyTo: "src/**/*.cs"
---
# WorkHub Backend C# Rules

**Rule priority tiers — if rules conflict, higher-tier rules take precedence:**
1. **Architecture & isolation** [must never violate]: dependency direction, module boundaries, layer responsibilities.
2. **Pattern & naming** [always apply]: CQRS/Result patterns, vertical slices, naming conventions, abstraction reuse.
3. **Formatting & hygiene** [apply unless conflicting with tier 1–2]: style preservation, whitespace, using-order.

- Preserve `API -> Application -> Domain`. Infrastructure may implement inner-layer contracts but must not pull business rules outward.
- Keep modules isolated under `src/Modules/<Module>`. Cross-module coordination must use outbox/domain events, integration handlers, or `SharedKernel` integration service interfaces. Cross-module read access must go through a SharedKernel integration service interface returning a DTO; a query handler must never reference another module's DbContext or repository directly.
- Place new use cases in vertical slices: `Commands/<UseCase>/` or `Queries/<UseCase>/`, with request, handler, and validator grouped together.
- Keep controllers thin. Build the command or query, call `IRequestSender`, and map results with `ToActionResult()`. Do not access repositories or `DbContext` directly from API code.
- Commands return `Result` or `Result<T>`. Queries return DTOs or read models. Expected business failures use `Result.Failure(...)`, not exceptions.
- Keep the domain model rich: enforce state changes in aggregate methods, raise meaningful domain events, and keep repositories focused on aggregate roots.
- Place EF Core entity configurations in the module's Infrastructure layer. Do not add or modify migrations manually; note where a migration is needed in a `TODO` comment instead.
- Match local conventions: `sealed` controllers/handlers/validators, file-scoped namespaces, `PascalCase` public types and members, `_camelCase` private fields.
- Reuse abstractions from `src/BuildingBlocks` and `src/SharedKernel` before introducing new wrappers, helper layers, or base classes. If no existing abstraction covers the need without modification, note why in a code comment before introducing a new one. Do not modify existing BuildingBlocks/SharedKernel types to fit a single use case.
- Preserve surrounding formatting. There is no repo-wide `.editorconfig`, so avoid unrelated whitespace, using-order, or style churn.
- Before finishing any change that adds or modifies a handler, controller, domain method, validator, or DI registration, build the affected host project(s) and run targeted tests. If a referenced file (such as AGENTS.md or an example controller) is unavailable, apply the rules stated in this document and flag the gap with a comment rather than guessing at undocumented conventions. See [AGENTS.md](../../AGENTS.md), [docs/DEVELOPMENT.md](../../docs/DEVELOPMENT.md), and [docs/ARCHITECTURE.md](../../docs/ARCHITECTURE.md) for commands and deeper rules.
- Follow local examples when unsure, especially [TasksController](../../src/Modules/Tasks/Tasks.API/Controllers/TasksController.cs), [ActivateUserCommandHandler](../../src/Modules/Users/Users.Application/Commands/ActivateUser/ActivateUserCommandHandler.cs), and [ModuleExtensions](../../src/WebApi/Extensions/ModuleExtensions.cs).