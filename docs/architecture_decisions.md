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

---

## ADR-005: Single DbContext per Module

**Status:** Accepted

**Decision:**
Each module owns its persistence and schema.

**Rationale:**
- Clear data ownership
- Enables future extraction to microservice

---

## ADR-006: Module Registration Pattern

**Status:** Accepted

**Decision:**
Each module exposes a single DI entry point.

**Rationale:**
- Program.cs remains clean
- Modules are plug-and-play

---

## ADR-007: Reserved Folders Policy

**Status:** Accepted

**Decision:**
Certain folders exist for scalability but are not used by default.

**Rationale:**
- Prevents overengineering
- Allows future expansion

---

## ADR-008: No Shared Business Logic Outside Domain

**Status:** Accepted

**Decision:**
Business rules must live in Domain only.

**Rationale:**
- Prevents anemic domain models

---

**END OF DOCUMENT**

