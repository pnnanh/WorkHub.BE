# Copilot Instructions

## Language Rule

* Documentation and generated explanations inside markdown files must be written in **English only**.

---

# Project Context

## Platform

* Backend platform: `ASP.NET Core`
* Runtime: `.NET 10`
* Architecture: **Modular Monolith + Clean Architecture + DDD + CQRS**

## API Styles

* REST: `/api/v1/...`
* GraphQL: `/graphql`

## Background Processing

* `WorkHub.OutboxWorker`
* Hosted services for asynchronous workflows.

---

# Core Architecture Principles

## Clean Architecture Dependency Flow

Dependencies must follow this direction:

```
API -> Application -> Domain
Infrastructure -> (implements contracts from Application/Domain)
```

Never invert this dependency flow.

---

# Module Boundaries

* Modules must remain isolated.
* No direct domain dependency between modules.
* Cross-module communication must use:

  * **Domain Events**
  * **Outbox Pattern**
  * **Integration Event Handlers**

---

# Layer Responsibilities

## Domain (`<Module>.Domain`)

Contains:

* Aggregates
* Entities
* Value Objects
* Domain Events
* Repository Interfaces

Rules:

* Must not depend on EF Core, ASP.NET Core, or infrastructure.
* All invariants must be enforced inside aggregates.

---

## Application (`<Module>.Application`)

Contains:

* Commands
* Queries
* Handlers
* Validators
* DTOs
* Domain Event Handlers
* Read Store Interfaces

Rules:

* Orchestrates use cases.
* Must not directly access `DbContext`.

---

## Infrastructure (`<Module>.Infrastructure`)

Contains:

* EF Core DbContext
* Repository implementations
* Read stores
* External integrations

Rules:

* No business rules allowed.

---

## API (`WebApi`, `<Module>.API`)

Rules:

* Controllers must remain thin.
* Use `IRequestSender` for commands/queries and `IEventPublisher` for domain events.
* Controllers must not access repositories or DbContext.

---

# Domain Modeling Rules

* Aggregates enforce invariants.
* State changes must occur through aggregate methods.
* Avoid public setters on domain entities.
* Prefer rich domain models over anemic models.

Example:

```
order.AddItem(productId, quantity)
```

instead of

```
order.Items.Add(...)
```

---

# Repository Rules

* Repositories operate on **aggregate roots only**.
* Do not create repositories for child entities.
* Use repositories only for transactional state modifications.

---

# CQRS Rules

Write operations:

```
Command -> CommandHandler -> Domain -> Repository
```

Read operations:

```
Query -> QueryHandler -> Read Model -> DTO
```

Guidelines:

* Commands return `Result` or `Result<T>`.
* Queries return DTOs.
* Do not use exceptions for business rule failures.

---

# Domain Event Rules

* Aggregates raise domain events for meaningful business changes.
* Domain events must be persisted through the **Outbox Pattern**.
* Event handlers must be **idempotent**.

---

# Transaction Rules

* One command handler defines one transaction boundary.
* Avoid distributed transactions.
* Persist domain state and outbox events atomically.

---

# Query Model Rules

* Queries return DTOs only.
* Never expose domain entities through APIs.
* Query models may be optimized for read performance.

---

# Observability Rules

* Use structured logging for important operations.
* Include correlation IDs across requests.
* Do not log sensitive information.

---

# Performance Rules

* Avoid N+1 queries.
* Prefer batching operations.
* Use async APIs for I/O.

---

# API Design Rules

REST:

```
/api/v1/{module}/{resource}
```

Guidelines:

* Use proper HTTP status codes.
* Return ProblemDetails-compatible errors.

GraphQL:

* Expose DTOs only.
* Use DataLoader to prevent N+1 queries.

---

# Background Worker Rules

Workers must:

* Use `BackgroundService`.
* Be cancellation-aware.
* Be resilient to retries.
* Support idempotent processing.

---

# Security Rules

* Never hardcode secrets.
* Validate all external input.
* Do not leak internal exception details.
* Enforce authorization rules.

---

# Database Migration Rules

* Migrations must be backward compatible.
* Prefer additive schema changes.
* Avoid destructive schema modifications.

---

# Coding Standards

Naming conventions:

* Classes: `PascalCase`
* Interfaces: `IInterfaceName`
* Private fields: `_camelCase`
* Parameters/locals: `camelCase`

Guidelines:

* Prefer small, focused methods.
* Avoid magic values.
* Use constants and enums.

---

# Required Project Structure

```
src/
  BuildingBlocks/
  SharedKernel/
  Infrastructure/
  WebApi/
  WorkHub.OutboxWorker/
  Modules/
```

Each module must contain:

```
<Module>.API
<Module>.Application
<Module>.Domain
<Module>.Infrastructure
```

---

# Vertical Slice Structure

Application layer should follow vertical slices:

```
Commands/<UseCase>/
Queries/<UseCase>/
```

Example:

```
Commands/CreateOrder
Queries/GetOrder
```

---

# Git Rules

Follow Conventional Commits:

```
type(scope): subject
```

Examples:

```
feat(order): add create order command
fix(auth): correct token validation
```

---

# AI Usage Rules

When generating code:

* Prefer existing abstractions in `BuildingBlocks`and `SharedKernel`.
* Do not introduce unnecessary base classes.
* Keep changes minimal and focused.
* Ensure code follows the architecture rules defined above.

## Quick Do / Don't
- Do: reuse existing abstractions in `BuildingBlocks` and `SharedKernel`.
- Do: keep controllers thin and logic in domain/application.
- Do: use IRequestSender/IEventPublisher + FluentValidation + Result pattern consistently.
- Don't: bypass architecture layers.
- Don't: introduce cross-module tight coupling.
- Don't: create alternative base abstractions when existing ones already exist.