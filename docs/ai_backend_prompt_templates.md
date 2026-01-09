# AI BACKEND PROMPT TEMPLATES

> **Purpose**  
This document provides **ready-to-use AI prompt templates** for common backend use cases.  
All prompts **MUST be used together with** `AI_BACKEND_AUTOCODING_GUIDE.md`.

---

## 0. HOW TO USE (MANDATORY)

Before using any template below, ALWAYS prepend this line:

```
Use AI_BACKEND_AUTOCODING_GUIDE.md as the single source of truth.
```

If the AI violates architecture, STOP and regenerate.

---

## 1. AUTH USE CASE PROMPTS

### 1.1 Register User

```
Use AI_BACKEND_AUTOCODING_GUIDE.md as the single source of truth.

Generate backend code for **Register User**.

Scope:
- Auth module (Application layer)
- User module (Domain + Infrastructure)

Requirements:
- Create RegisterCommand, RegisterCommandHandler, RegisterCommandValidator
- Use MediatR
- Password hashing must be inside Domain
- Persist user via repository interface
- No Infrastructure access from Application
- Follow namespace and reference rules strictly

Output:
- Only generate files related to Register User
- Code must compile
- No TODO comments
```

---

### 1.2 Login User (JWT)

```
Use AI_BACKEND_AUTOCODING_GUIDE.md as the single source of truth.

Generate backend code for **Login User**.

Scope:
- Auth module only

Requirements:
- Create LoginCommand, LoginCommandHandler, LoginCommandValidator
- Validate credentials via UserRepository
- Generate JWT access token
- Do NOT generate Refresh Token logic
- No database access in Controller

Output:
- Generate Application + API layer only
- Code must compile
```

---

### 1.3 Refresh Token

```
Use AI_BACKEND_AUTOCODING_GUIDE.md as the single source of truth.

Generate backend code for **Refresh Token**.

Scope:
- Auth module

Requirements:
- Create RefreshTokenCommand and handler
- Validate refresh token
- Rotate refresh token
- Re-issue access token
- Do not store secrets in code

Output:
- Application + Infrastructure only
```

---

## 2. CRUD USE CASE PROMPTS

### 2.1 Create Entity (Aggregate Root)

```
Use AI_BACKEND_AUTOCODING_GUIDE.md as the single source of truth.

Generate backend code for **Create <EntityName>**.

Scope:
- <Module>.Domain
- <Module>.Application
- <Module>.Infrastructure

Requirements:
- Create AggregateRoot if not exists
- Create Create<Entity>Command, Handler, Validator
- Enforce business rules in Domain
- Persist using repository pattern

Output:
- Only files related to Create use case
- Code must compile
```

---

### 2.2 Update Entity

```
Use AI_BACKEND_AUTOCODING_GUIDE.md as the single source of truth.

Generate backend code for **Update <EntityName>**.

Scope:
- <Module>.Application
- <Module>.Domain

Requirements:
- Use existing AggregateRoot
- Validate ownership and state
- No direct DbContext usage

Output:
- Command + Handler + Validator only
```

---

### 2.3 Delete Entity (Soft Delete)

```
Use AI_BACKEND_AUTOCODING_GUIDE.md as the single source of truth.

Generate backend code for **Delete <EntityName> (Soft Delete)**.

Requirements:
- Implement IsDeleted flag
- Prevent hard delete
- Raise Domain Event

Output:
- Domain + Application changes only
```

---

### 2.4 Query / Read Model

```
Use AI_BACKEND_AUTOCODING_GUIDE.md as the single source of truth.

Generate backend code for **Get <EntityName> By Id**.

Requirements:
- Use Query pattern
- Return DTO, not Domain entity
- No business logic

Output:
- Query + Handler + DTO
```

---

## 3. EVENT-DRIVEN USE CASE PROMPTS

### 3.1 Domain Event Creation

```
Use AI_BACKEND_AUTOCODING_GUIDE.md as the single source of truth.

Generate a Domain Event for **<EventName>**.

Requirements:
- Event must be immutable
- Located in Domain layer
- Raised from AggregateRoot

Output:
- Domain Event class only
```

---

### 3.2 Domain Event Handler (Cross-module)

```
Use AI_BACKEND_AUTOCODING_GUIDE.md as the single source of truth.

Generate Domain Event Handler for **<EventName>**.

Scope:
- Application layer only

Requirements:
- Handler must be idempotent
- Must not call other modules directly
- Can publish notifications

Output:
- EventHandler class only
```

---

## 4. INFRASTRUCTURE PROMPTS

### 4.1 Repository Implementation

```
Use AI_BACKEND_AUTOCODING_GUIDE.md as the single source of truth.

Generate EF Core repository implementation for **<AggregateName>**.

Requirements:
- Implement repository interface
- Use DbContext
- No business logic

Output:
- Repository + DbContext mapping
```

---

### 4.2 Migration Prompt

```
Use AI_BACKEND_AUTOCODING_GUIDE.md as the single source of truth.

Generate EF Core configuration for **<AggregateName>**.

Requirements:
- Fluent API mapping
- No annotations in Domain

Output:
- EntityTypeConfiguration only
```

---

## 5. API PROMPTS

### 5.1 Controller Generation

```
Use AI_BACKEND_AUTOCODING_GUIDE.md as the single source of truth.

Generate API Controller for **<UseCase>**.

Requirements:
- Thin controller
- No business logic
- Delegate to MediatR

Output:
- Controller class only
```

---

## 6. SAFETY CHECK PROMPT

Use this prompt after generation:

```
Review the generated code against AI_BACKEND_AUTOCODING_GUIDE.md.
List any architecture or reference violations.
Do not rewrite code.
```

---

## 7. GOLDEN RULE

> If the AI generates code faster than you can review,
> you are using it correctly.

---

### 8. Module Registration Integration

Use AI_BACKEND_AUTOCODING_GUIDE.md as the single source of truth.

Generate or update Module Registration for <ModuleName>.

Requirements:
- Create or update <ModuleName>Module.cs
- Register:
  - Application services
  - Infrastructure services
  - API controllers
- Program.cs modification:
  - ONLY add or update the Add<ModuleName>Module call
  - Do not refactor existing code

Output:
- Module registration class
- Program.cs added lines only


**END OF DOCUMENT**

