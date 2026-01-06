# ARCHITECTURE DECISIONS (ADR)

This document records **key architectural decisions** for the Company Management System.

---

## ADR-001: Modular Monolith Architecture

**Status:** Accepted

**Decision:**
Use a Modular Monolith instead of Microservices.

**Rationale:**
- Lower operational complexity
- Easier refactoring and debugging
- Clear bounded contexts without distributed overhead

**Consequences:**
- Strict module boundaries required
- No direct module-to-module references

---

## ADR-002: Clean Architecture with DDD (Lightweight)

**Status:** Accepted

**Decision:**
Adopt Clean Architecture layered with lightweight DDD.

**Rationale:**
- Clear separation of concerns
- Business rules protected from frameworks

**Consequences:**
- More files per feature
- Higher discipline required

---

## ADR-003: Vertical Slice per Use Case

**Status:** Accepted

**Decision:**
Organize Application layer by use case (Command/Query folders).

**Rationale:**
- Features are easier to reason about
- Reduces cross-feature coupling

**Consequences:**
- Some folder duplication
- Handlers folders deprecated

---

## ADR-004: MediatR as Application Boundary

**Status:** Accepted

**Decision:**
Controllers communicate with Application via MediatR only.

**Rationale:**
- Enforces CQRS
- Decouples API from business logic

**Consequences:**
- Controllers become thin adapters
- All use cases go through pipeline behaviors

---

## ADR-005: Single DbContext per Module

**Status:** Accepted

**Decision:**
Each module owns its persistence and schema.

**Rationale:**
- Clear data ownership
- Enables future extraction to microservice

**Consequences:**
- Cross-module queries require domain events or read models
- Transaction boundaries limited to single module

---

## ADR-006: Module Registration Pattern

**Status:** Accepted

**Decision:**
Each module exposes a single DI entry point.

**Rationale:**
- Program.cs remains clean
- Modules are plug-and-play

**Consequences:**
- Module registration class must be updated when adding services
- Circular dependencies easier to detect

---

## ADR-007: Reserved Folders Policy

**Status:** Deprecated ? See ADR-003

**Decision:**
~~Certain folders exist for scalability but are not used by default.~~

**Updated Decision:**
Use vertical slice architecture exclusively. Create folders only when needed for specific use case.

**Rationale:**
- Prevents overengineering
- Clearer code organization
- Easier navigation

---

## ADR-008: No Shared Business Logic Outside Domain

**Status:** Accepted

**Decision:**
Business rules must live in Domain only.

**Rationale:**
- Prevents anemic domain models
- Single source of truth for business rules
- Testable in isolation

**Consequences:**
- Application layer becomes orchestration only
- Richer domain models

---

## ADR-009: Result Pattern for Error Handling

**Status:** Accepted

**Decision:**
Use Result<T> pattern instead of exceptions for expected errors.

**Rationale:**
- Explicit error handling
- Better performance (no exception throwing)
- Forces error consideration at compile time

**Consequences:**
- More verbose error handling
- Exceptions reserved for unexpected errors only
- Controllers map Result<T> to HTTP status codes

**Implementation:**
```csharp
// Success
return Result<User>.Success(user);

// Failure
return Result<User>.Failure(Error.NotFound("User.NotFound", "User not found"));
```

---

## ADR-010: FluentValidation for Input Validation

**Status:** Accepted

**Decision:**
Use FluentValidation library with MediatR pipeline behavior.

**Rationale:**
- Validation logic decoupled from domain
- Automatic validation before handler execution
- Testable validators

**Consequences:**
- Every Command/Query should have a validator
- Validation errors return 400 Bad Request automatically

---

## ADR-011: DTOs Placement Strategy

**Status:** Accepted

**Decision:**
Place DTOs next to their use case, not in shared DTOs folder.

**Rationale:**
- Vertical slice architecture alignment
- DTOs are use case specific
- Reduces coupling

**Consequences:**
- Shared DTOs folder reserved for truly shared models only
- Some DTO duplication acceptable if shapes differ

**Exception:**
Common response DTOs (e.g., PagedResult<T>) live in BuildingBlocks.

---

## ADR-012: Unit of Work Pattern via DbContext

**Status:** Accepted

**Decision:**
Use EF Core DbContext as Unit of Work. No additional abstraction.

**Rationale:**
- EF Core already implements UoW pattern
- SaveChangesAsync provides transaction boundary
- Reduces unnecessary abstraction

**Consequences:**
- Infrastructure layer calls SaveChangesAsync
- Application layer handlers remain transaction-unaware
- Cross-module transactions require saga pattern

---

## ADR-013: Domain Events for Cross-Module Communication

**Status:** Accepted

**Decision:**
Modules communicate exclusively via Domain Events.

**Rationale:**
- Maintains module independence
- Enables async processing
- Supports future microservice extraction

**Consequences:**
- Eventual consistency between modules
- Event handlers must be idempotent
- Outbox pattern required for reliability

**Implementation:**
- Events raised in Domain entities
- Published during SaveChangesAsync
- Handlers live in Application layer

---

## ADR-014: Structured Logging with Serilog

**Status:** Accepted

**Decision:**
Use Serilog for structured logging with correlation IDs.

**Rationale:**
- Rich structured data
- Multiple sinks support
- Correlation across requests

**Consequences:**
- Log statements use structured properties
- Global middleware injects correlation ID
- Sensitive data must be filtered

**Example:**
```csharp
_logger.LogInformation("User {UserId} performed {Action}", userId, action);
```

---

## ADR-015: API Versioning Strategy

**Status:** Accepted

**Decision:**
Use URL-based versioning (e.g., /api/v1/users).

**Rationale:**
- Clear and explicit
- Easy to route
- Compatible with API gateways

**Consequences:**
- Controllers organized by version
- Breaking changes require new version
- Deprecation policy needed

---

## ADR-016: Pagination for List Queries

**Status:** Accepted

**Decision:**
All list queries must support pagination by default.

**Rationale:**
- Prevents performance issues
- Predictable response sizes
- Better user experience

**Consequences:**
- PagedList<T> wrapper in BuildingBlocks
- Default page size enforced
- Total count optional for performance

**Implementation:**
```csharp
public record GetUsersQuery : IQuery<PagedList<UserDto>>
{
    public int PageNumber { get; init; } = 1;
    public int PageSize { get; init; } = 20;
}
```

---

## ADR-017: Entity ID Strategy

**Status:** Accepted

**Decision:**
Use strongly-typed IDs (UserId, TeamId) wrapping Guid.

**Rationale:**
- Type safety
- Prevents ID confusion
- Self-documenting

**Consequences:**
- More types to manage
- Value object pattern for IDs
- JSON serialization configuration needed

**Example:**
```csharp
public record UserId(Guid Value);
```

---

## ADR-018: Soft Delete by Default

**Status:** Accepted

**Decision:**
Implement soft delete for all aggregate roots.

**Rationale:**
- Data recovery capability
- Audit trail preservation
- Regulatory compliance

**Consequences:**
- Global query filter in DbContext
- IsDeleted property in base entity
- Hard delete requires explicit flag

---

**END OF DOCUMENT**

