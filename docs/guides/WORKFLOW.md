# Workflow

**Version:** 1.0  
**Scope:** Runtime request workflow + development workflow

---

## 1. Runtime Workflow (Request to Persistence)

### 1.1 REST Request Workflow

1. Client sends HTTP request to `WebApi` (`/api/v1/...`).
2. Middleware pipeline applies auth, logging, exception handling, and tracing.
3. Controller maps request DTO -> Command/Query.
4. MediatR dispatches to Application handler.
5. Validator(s) execute FluentValidation rules.
6. Handler calls Domain model methods (business invariants enforced).
7. Repository + Unit of Work persist changes.
8. Domain events are captured for Outbox.
9. API returns response (`200/201/204` or ProblemDetails on failure).

### 1.2 Query Workflow

1. Controller sends query through MediatR.
2. Query handler uses read store/repository optimized for reads.
3. DTO response returned without mutating domain state.

---

## 2. Event Workflow (Outbox Pattern)

1. Domain event raised inside aggregate (e.g., task created/assigned).
2. Transaction commit stores domain data + outbox message atomically.
3. `WorkHub.OutboxWorker` polls unpublished outbox messages.
4. Worker publishes messages to internal handlers/integration channel.
5. Subscribers execute side effects (notifications, analytics, cache updates).
6. Outbox message marked as processed.

This workflow ensures reliability and retry safety for cross-module communication.

---

## 3. Real-Time Workflow

### 3.1 Notifications (SSE/SignalR)

1. Business action raises event.
2. Notification application service builds notification payload.
3. Event propagated via Redis Pub/Sub / hub pipeline.
4. Connected clients receive SSE event or SignalR push.

### 3.2 GraphQL Subscriptions

1. Client subscribes to topic via `/graphql` subscription.
2. Domain/application event triggers topic publish.
3. Matching subscribers receive near real-time updates.

---

## 4. Development Workflow (Git + PR)

### 4.1 Branching

- Feature: `feature/{ticket-id}-{short-description}`
- Bugfix: `bugfix/{ticket-id}-{short-description}`
- Hotfix: `hotfix/{ticket-id}-{short-description}`
- Release: `release/{version}`

### 4.2 Daily Flow

1. Pull latest `dev`.
2. Create feature branch.
3. Implement change with module boundary rules.
4. Add/update tests.
5. Run local build and test suite.
6. Commit using conventional commit format.
7. Push and open Pull Request.
8. Address review comments and merge.

### 4.3 Commit Convention

`type(scope): subject`

Examples:
- `feat(tasks): add task reminder endpoint`
- `fix(auth): handle expired refresh token`
- `docs(api): update API design document`

---

## 5. Release Workflow (High-Level)

1. Prepare release branch.
2. Run full regression tests and smoke tests.
3. Validate DB migrations and backward compatibility.
4. Deploy to target environment.
5. Monitor health checks, metrics, and logs.
6. Publish release notes and tag version.

---

## 6. Workflow Guardrails

- Keep module coupling low; communicate via events, not direct domain references.
- Keep controllers thin; business logic belongs to Application/Domain.
- Ensure every write use case is validated and transactional.
- Ensure background processing is idempotent.
- Update documentation when API contract or workflow changes.

---

## 7. References

- `docs/guides/DEVELOPMENT.md`
- `docs/architecture/OVERVIEW.md`
- `docs/reference/ADVANCED_FEATURES.md`
- `docs/API_REFERENCE.md`
