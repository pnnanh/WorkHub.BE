# API Design

**Version:** 1.0  
**Scope:** WorkHub Backend REST + GraphQL

---

## 1. Design Goals

- Keep API contracts consistent across 11 modules.
- Preserve module boundaries in a modular monolith architecture.
- Support both REST and GraphQL for different client needs.
- Provide predictable error handling and observability.

---

## 2. API Styles

### REST API
- **Base URL:** `https://localhost:7117/api/v1`
- Resource-oriented endpoints per module (`/auth`, `/users`, `/tasks`, ...)
- JSON request/response payloads
- JWT Bearer authentication

### GraphQL API
- **Endpoint:** `/graphql`
- Query/Mutation/Subscription model
- DataLoader usage to prevent N+1 query issues
- DTO exposure only (no direct domain entity exposure)

---

## 3. URL & Versioning Standards

- Versioning via path segment: `/api/v1/...`
- Route naming follows plural resource convention: `/api/v1/tasks`
- Action routes only when required by business behavior (example: `/api/v1/auth/login`)
- New breaking changes require new version prefix (`/api/v2`)

---

## 4. Authentication & Authorization

- Authentication: JWT Bearer token
- Authorization:
  - Policy-based (`[Authorize(Policy = ...)]`) for permission checks
  - Role + membership context (organization/team scope)
- Public endpoints only for onboarding/auth flows (register/login/refresh/forgot-password)

---

## 5. Request/Response Contract

### Request Principles
- Request DTOs live in `Module.API/Requests`
- Input validation split into:
  - Basic HTTP shape validation in API layer
  - Business rule validation in Application layer (FluentValidation)

### Success Response
- Return suitable HTTP status (`200`, `201`, `204`)
- Created resources return `201 Created` + resource identifier and/or location

### Error Response
- Use ProblemDetails-compatible shape:

```json
{
  "type": "https://tools.ietf.org/html/rfc7231#section-6.5.1",
  "title": "Validation Error",
  "status": 400,
  "detail": "One or more validation errors occurred.",
  "instance": "/api/v1/tasks",
  "traceId": "00-abc123...",
  "errorCode": "Validation.Failed"
}
```

---

## 6. Domain-to-API Mapping

- Controllers send commands/queries via MediatR (`ISender`)
- Application handlers coordinate use cases
- Domain layer enforces invariants and raises domain events
- Infrastructure persists state and publishes integration work through Outbox

This preserves Clean Architecture dependencies:

`API -> Application -> Domain <- Infrastructure`

---

## 7. Cross-Cutting API Rules

### Pagination
- List endpoints should support paging (`page`, `pageSize`) and optional filtering/sorting
- Response metadata should be consistent across modules

### Idempotency
- Write endpoints handling retries should use idempotency keys where required by business criticality
- Background/outbox processing must be safe for reprocessing

### Observability
- Include correlation/trace identifiers
- Expose health checks (`/health`, `/health/live`, `/health/ready`)
- Expose metrics endpoint for monitoring

### Security
- Validate ownership/scope for organization/team resources
- Never expose internal domain models directly
- Sanitize file upload and user-provided content

---

## 8. Module Endpoint Design Template

Each module should follow:

1. `POST /api/v1/{module}` for create
2. `GET /api/v1/{module}/{id}` for details
3. `GET /api/v1/{module}` for list/search
4. `PUT/PATCH /api/v1/{module}/{id}` for update
5. `DELETE /api/v1/{module}/{id}` for archive/deactivate/delete as business rules allow

For behavior-heavy operations, use explicit sub-resources/actions:
- `/api/v1/tasks/{id}/assign`
- `/api/v1/meetings/{id}/cancel`

---

## 9. Non-Functional Targets

- Contract consistency across all modules
- Backward compatibility within the same API version
- Reliable async processing via Outbox + worker
- Client-friendly API documentation through Swagger + module docs

---

## 10. References

- `docs/API_REFERENCE.md`
- `docs/architecture/OVERVIEW.md`
- `docs/guides/DEVELOPMENT.md`
- `docs/reference/GRAPHQL.md`
