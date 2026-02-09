# Architecture Decisions & Guidelines

**Complete architectural decision records (ADRs) and implementation guidelines for WorkHub Backend**

**Version:** 3.2.0  
**Last Updated:** February 2026

---

## ?? Table of Contents

1. [Architecture Decision Records (ADRs)](#architecture-decision-records)
2. [Vertical Slice vs Layered Guide](#vertical-slice-vs-layered-guide)
3. [Module Classification](#module-classification)

---

# Part 1: Architecture Decision Records

## ADR-001: Modular Monolith Architecture

**Status:** ? Accepted

**Decision:** Use a Modular Monolith instead of Microservices.

**Rationale:**
- Lower operational complexity
- Easier refactoring and debugging  
- Clear bounded contexts without distributed overhead

**Consequences:**
- Strict module boundaries required
- No direct module-to-module references

---

## ADR-002: Clean Architecture with DDD

**Status:** ? Accepted

**Decision:** Adopt Clean Architecture layered with lightweight DDD.

**Rationale:**
- Clear separation of concerns
- Business rules protected from frameworks

**Consequences:**
- More files per feature
- Higher discipline required

---

## ADR-003: Vertical Slice per Use Case

**Status:** ? Accepted

**Decision:** Organize Application layer by use case (Command/Query folders).

**Rationale:**
- Features are easier to reason about
- Reduces cross-feature coupling

**Consequences:**
- Some folder duplication
- Handlers folders deprecated

---

## ADR-004: MediatR as Application Boundary

**Status:** ? Accepted

**Decision:** Controllers communicate with Application via MediatR only.

**Rationale:**
- Enforces CQRS
- Decouples API from business logic

**Consequences:**
- Controllers become thin adapters
- All use cases go through pipeline behaviors

---

## ADR-005: Single DbContext per Module

**Status:** ? Accepted

**Decision:** Each module owns its persistence and schema.

**Rationale:**
- Clear data ownership
- Enables future extraction to microservice

**Consequences:**
- Cross-module queries require domain events or read models
- Transaction boundaries limited to single module

---

## ADR-006: Module Registration Pattern

**Status:** ? Accepted

**Decision:** Each module exposes a single DI entry point.

**Rationale:**
- Program.cs remains clean
- Modules are plug-and-play

**Consequences:**
- Module registration class must be updated when adding services
- Circular dependencies easier to detect

---

## ADR-009: Result Pattern for Error Handling

**Status:** ? Accepted

**Decision:** Use Result<T> pattern instead of exceptions for expected errors.

**Implementation:**
```csharp
// Success
return Result<User>.Success(user);

// Failure
return Result<User>.Failure(Error.NotFound("User.NotFound", "User not found"));
```

---

## ADR-010: FluentValidation for Input Validation

**Status:** ? Accepted

**Decision:** Use FluentValidation library with MediatR pipeline behavior.

**Consequences:**
- Every Command/Query should have a validator
- Validation errors return 400 Bad Request automatically

---

## ADR-013: Domain Events for Cross-Module Communication

**Status:** ? Accepted

**Decision:** Modules communicate exclusively via Domain Events.

**Implementation:**
- Events raised in Domain entities
- Published during SaveChangesAsync
- Handlers live in Application layer

---

## ADR-016: Pagination for List Queries

**Status:** ? Accepted

**Decision:** All list queries must support pagination by default.

**Implementation:**
```csharp
public record GetUsersQuery : IQuery<PagedList<UserDto>>
{
    public int PageNumber { get; init; } = 1;
    public int PageSize { get; init; } = 20;
}
```

---

## ADR-018: Soft Delete by Default

**Status:** ? Accepted

**Decision:** Implement soft delete for all aggregate roots.

**Consequences:**
- Global query filter in DbContext
- IsDeleted property in base entity
- Hard delete requires explicit flag

---

# Part 2: Vertical Slice vs Layered Guide

## Quick Decision Tree

```
Is this module...
?? Core business domain? (Tasks, Teams, Orgs)
?   ?? YES ? Vertical Slice ?
?? > 10 use cases expected?
?   ?? YES ? Vertical Slice ?
?? Complex business rules?
?   ?? YES ? Vertical Slice ?
?? Simple CRUD/utility?
?   ?? YES ? Layered (acceptable) ??
?? Unclear complexity?
    ?? Start Vertical Slice (safer default) ?
```

---

## Module Classification

### ? Vertical Slice Modules

| Module | Use Cases | Complexity | Reason |
|--------|-----------|------------|--------|
| **Tasks** | 17+ | Very High | Complex lifecycle, attachments, comments |
| **Teams** | 12+ | High | Membership, roles, hierarchy |
| **Organizations** | 12+ | High | Multi-tenant, invitations |
| **Meetings** | 20+ | Very High | Scheduling, attendees, agenda |
| **Calendar** | 12+ | High | Events, recurrence, conflicts |
| **Users** | 10+ | Medium | Profiles, preferences |
| **Chat** | 13+ | High | Real-time messaging |
| **Notifications** | 10+ | Medium | Event-driven system |
| **Auth** | 8 | Medium | Security critical |

### ?? Layered Modules

| Module | Use Cases | Complexity | Reason |
|--------|-----------|------------|--------|
| **AuditLog** | 5 | Low | Simple logging |
| **FileStorage** | 11 | Low | CRUD over storage |

---

## Architecture Comparison

### Vertical Slice Structure

```
Tasks.Application/
??? Commands/
    ??? CreateTask/
    ?   ??? CreateTaskCommand.cs
    ?   ??? CreateTaskCommandHandler.cs
    ?   ??? CreateTaskCommandValidator.cs
    ?   ??? CreateTaskResponse.cs
    ??? CompleteTask/
        ??? CompleteTaskCommand.cs
        ??? CompleteTaskCommandHandler.cs
        ??? CompleteTaskCommandValidator.cs
```

**Pros:** Features self-contained, easy navigation, scalable  
**Cons:** More folders

### Layered Structure

```
AuditLog.Application/
??? Commands/LogActionCommand.cs
??? Queries/SearchAuditLogsQuery.cs
??? Handlers/
?   ??? LogActionCommandHandler.cs
?   ??? SearchAuditLogsQueryHandler.cs
??? DTOs/AuditLogDto.cs
```

**Pros:** Simpler structure, shared DTOs  
**Cons:** Harder to navigate for complex modules

---

## Guidelines

### When to Use Vertical Slice

? **DO use when:**
- Module has 10+ use cases
- Rich domain logic
- Feature-specific DTOs
- Core business domain

### When to Use Layered

? **DO use when:**
- Module has < 10 use cases
- Simple CRUD operations
- Truly shared DTOs
- Utility/infrastructure purpose

---

## Final Recommendation

**Default to Vertical Slice unless you're certain the module will stay simple.**

**Why?**
- Easier to delete code than refactor structure
- Vertical Slice doesn't hurt simple modules
- Future-proof for growth
- Better for microservices migration

---

*Last Updated: February 2026 | Version 3.2.0*

