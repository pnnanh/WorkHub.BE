# WorkHub. BE — Deep Architecture Audit & Redesign Analysis V2

> **Reviewer Role:** Principal Backend Engineer + System Architect + Product-minded Engineer + Staff QA Reviewer  
> **Input Document:** `UNIFIED_SYSTEM_SPECIFICATION.md` v1.0  
> **Date:** 2026-04-17  
> **Target Scale:** 10k–100k concurrent users

---

## 1. SYSTEM UNDERSTANDING

**What is this:** A workplace collaboration platform (task management, meetings, chat, calendar, file storage) built as a . NET 10 modular monolith.

**Core Domains:** Identity & Access (Auth/Users), Organization Structure (Org/Teams), Work Management (Tasks), Scheduling (Calendar/Meetings), Communication (Chat), Content (FileStorage), Observability (Notifications/AuditLog).

**Architectural Style:** DDD + CQRS + Modular Monolith with Outbox-based eventual consistency. Clean Architecture layering per module. Single deployable unit + separate OutboxWorker process.

**Codebase Metrics (verified against actual source):**

| Metric                                       | Count                                       |
| -------------------------------------------- | ------------------------------------------- |
| Modules                                      | 11                                          |
| REST Endpoints                               | 145                                         |
| GraphQL Operations                           | 30 (11Q + 10M + 9S)                         |
| SignalR Hubs                                 | 2 (ChatHub + NotificationHub)               |
| FluentValidation Validators                  | 87                                          |
| Domain Events                                | 102                                         |
| IdempotentDomainEventHandler implementations | 41                                          |
| Scheduled Background Services                | 4 (Outbox, ScheduledJob, Reminder, Cleanup) |
| Error Codes                                  | 272+ (structured, machine-readable)         |
| Permissions                                  | 54 across 5 roles                           |
| DB Entities                                  | 25 across 11 DbContexts                     |
| Tests                                        | 333 (220 unit + 100 integration + 13 E2E)   |

**Strongest Parts:**

- **Module isolation is pristine.** Zero cross-module FK constraints. All cross-module references use Guid identifiers only. Verified clean — no navigation properties between DbContexts.
- **Tasks and Chat modules at 100% business rule implementation** — production-grade with complete state machines, XSS sanitization, capacity limits, and time-window enforcement.
- **The domain event cascade model is well-designed.** Outbox + `IdempotentDomainEventHandler<T>` with automatic deduplication via `IIdempotencyStore` prevents duplicate side effects across all 41 cross-module handlers.
- **54-permission RBAC matrix with 5-role hierarchy** is thorough. Owner (all 54) → Admin (47) → Manager (18) → Member (13) → Guest (8 read-only). Enforced via `[Authorize(Policy = ...)]` + `PermissionAuthorizationHandler`.
- **XSS sanitization at the domain layer** (not API) — correct placement. Covers Task titles, Chat content, Meeting descriptions, Calendar locations, User bio, Notification title/message via `TextSanitizer.SanitizePlainText()`.
- **IDOR protection in 20+ handlers** is comprehensive with consistent `ICurrentUserService` validation pattern.
- **Token revocation is fully implemented.** Redis-backed `TokenBlacklistService` with dual pattern (individual token SHA256 hash + user-wide revocation timestamp). `TokenValidationMiddleware` checks status on EVERY request — including user active status.
- **Scheduling race condition is solved.** `IUserScheduleLockService` with Redis-backed distributed lock (Lua atomic compare-and-delete) prevents Calendar+Meeting double-booking. Both modules acquire lock before conflict check + save.
- **Error codes are structured.** 272+ machine-readable dot-notation codes (e.g., `Auth.InvalidCredentials`, `Task.TitleEmpty`) returned via ProblemDetails RFC 7807.

**Bottom line:** The skeleton is strong. The problems are in what's missing, what's ambiguous, and what won't survive at 50k users. Several critical issues from the previous audit (token revocation, scheduling locks) have been addressed. The remaining gaps concentrate on file storage security, cascade handler coverage, and missing product features.

---

## 2. UNCLEAR / AMBIGUOUS AREAS

### AMB-1: Organization vs Team Responsibility Boundary

**What is unclear:** Tasks have `OrganizationId` (required) and `TeamId` (optional). API routes are flat: `/api/v1/tasks` , not `/api/v1/organizations/{orgId}/tasks` . Who "owns" a task? How does a multi-org user scope their queries?

**Why it matters:** At scale with multi-org users, `GET /api/v1/tasks` is ambiguous. Which org context? A frontend developer cannot build a task list page without knowing the scoping rules.

**Failure scenario:** User belongs to Org A and Org B. They call `GET /api/v1/tasks` . Do they see tasks from both orgs? That's a data leak across org boundaries. If filtered by org, where does the org context come from?

**Verified code behavior:** `ListTasksQueryHandler` explicitly checks org membership before querying the read store. Org filtering happens at the repository layer via query parameters. However, there is **NO `X-Organization-Id` middleware** — org context is passed as a query parameter, which means the client must always supply it. There is no enforcement that prevents forgetting this parameter.

**Proposed rule:**

- All resource queries MUST be scoped to an `organizationId` — either via route parameter, query parameter, or a mandatory `X-Organization-Id` request header
- Add `OrganizationContextMiddleware` that: (a) extracts `organizationId` from header/query, (b) validates user has membership, (c) injects `IOrganizationContext` for downstream handlers
- Tasks without `TeamId` = "org-level tasks" — visible to all org members with `task:read`
- Tasks with `TeamId` = "team tasks" — visible only to team members

---

### AMB-2: Calendar vs Meetings — Source of Truth for Scheduling

**What is unclear:** Both Calendar and Meetings independently check for scheduling conflicts using each other's integration services.

**Current state (verified — RESOLVED):** `IUserScheduleLockService` provides a Redis-backed distributed lock per user. Both `CreateCalendarEventCommandHandler` and `CreateMeetingCommandHandler` acquire the lock before conflict check + save. Lock TTL is 10 seconds. Implementation uses Lua atomic compare-and-delete with `SemaphoreSlim` fallback for local environments. Both modules DO use each other's integration services for cross-module conflict detection.

**Remaining improvement:** Consider a unified `UserSchedule` read model (Elasticsearch) that both modules project into. This would reduce cross-module query latency and simplify conflict detection to a single data source. Not blocking — current implementation is correct.

---

### AMB-3: Whether Tasks Must Belong to Teams

**What is unclear:** `TeamId` is nullable on Tasks. The spec shows tasks can exist at the org level without a team. But "Task assignment requires team membership." If a task has no team, who can be assigned?

**Why it matters:** The assignment validation logic changes entirely based on whether `TeamId` is null.

**Failure scenario:** Admin creates an org-level task (no team) and assigns a member. `AssignTaskCommandHandler` calls `ITeamMembershipIntegrationService` with null `TeamId` . What happens?

**Proposed rule:**

- `TeamId == null` → assignment allowed for ANY active org member (validate via `IOrganizationMembershipIntegrationService`)
- `TeamId != null` → assignment restricted to team members (current behavior via `ITeamMembershipIntegrationService`)
- Document this dual-path explicitly and enforce in `AssignTaskCommandHandler`

---

### AMB-4: Cross-Module Permission Rules — No Frontend Introspection

**What is unclear:** 54 permissions × 5 roles are defined, but the frontend has **no way to discover** a user's effective permissions at runtime.

**Verified code state:**

- `Permissions.cs`: 54 permissions across 8 resource categories
- `Roles.cs`: Hardcoded `RolePermissions` dictionary — Owner gets all, Guest gets 8 read-only
- `PermissionAuthorizationHandler` evaluates policies against JWT claims
- **No `GET /api/v1/auth/permissions` endpoint exists.** AuthController only exposes: register, login, logout, verify-email, refresh, change-password, forgot-password, reset-password, resend-verification, verification-status

**Why it matters:** Frontend must hardcode the role→permission matrix (brittle, out-of-sync risk) or discover permissions by triggering 403s. Neither is acceptable.

**Proposed fix:**

1. Add `GET /api/v1/auth/permissions` → `{ role, permissions[], organizationRoles: { orgId: role } }`
2. Include `requiredPermission` in 403 error responses: `{ requiredPermission: "task:assign", userRole: "Member" }`
3. Publish role→permission matrix in API docs (auto-generate from `Roles.RolePermissions`)

---

### AMB-5: Notification Delivery Guarantees

**What is unclear:** What happens when a user is offline?

**Verified behavior:** Notifications ARE persisted to DB first, then pushed via SignalR ( `RedisNotificationPushService` using Redis Pub/Sub with per-server local subscriptions via `ConcurrentDictionary` ). Offline users don't receive real-time push. Users must poll `GET /api/v1/notifications` on reconnect.

**Delivery model (should be documented):**

- **At-least-once persistent storage** (DB)
- **Best-effort real-time push** (SignalR)
- On reconnect: client calls `GET /api/v1/notifications/unread-count` and pulls missed notifications
- Consider cursor-based sync (`lastSeenNotificationId`) to avoid full re-fetch

---

### AMB-6: File Storage Architecture — CRITICAL SECURITY GAP

**What is unclear:** How file access control is enforced on download.

**Verified code state (CRITICAL):**

1. **`DownloadFileQueryHandler` performs NO access control checks.** Any authenticated user who knows a file ID can download ANY file, regardless of `AccessControl` setting (Public/Private/Restricted). The handler loads `FileMetadata` and streams the file without checking `UploadedBy`, `AccessControl`, or entity membership.

2. **`LocalFileStorageService.GetTemporaryUrlAsync()` generates UNSIGNED URLs.** URL: `/api/v1/files/{storagePath}/download?expires={expiresAt:O}` — plain parameter with no HMAC signature. Anyone can modify the expiration.

3. **Files are HARD-DELETED** despite `FileMetadata` having `IsDeleted` and `DeletedAt` fields. `DeleteFileCommandHandler` calls `DeleteFileAsync()` on storage + `DeleteAsync()` on repository — permanent removal.

**This is OWASP A01:2021 (Broken Access Control).** PRE-LAUNCH BLOCKER.

**Fix:**

1. `DownloadFileQueryHandler` MUST check: `Public` → allow org members; `Private` → `UploadedBy == currentUser` only; `Restricted` → validate entity-based membership
2. Generate HMAC-signed download tokens: `token = HMAC-SHA256(fileId + userId + expires, serverSecret)`
3. Validate token before serving file content
4. Change `DeleteFileCommandHandler` to soft-delete
5. Wire `CleanupBackgroundService` for 7-day retention purge

---

### AMB-7: Organization Context Scoping

**What is unclear:** How multi-org data isolation is enforced systemically.

**Verified code state:** Org scoping enforced at handler level via `IOrganizationMembershipIntegrationService` , NOT via middleware. Each query handler manually validates membership.

**Risk:** Fragile pattern. A new developer forgetting the check → cross-org data leak.

**Proposed design:**

1. Add `OrganizationContextMiddleware` with `X-Organization-Id` header
2. Required for all endpoints except: auth, user profile, notifications, admin
3. Middleware validates membership + injects `IOrganizationContext`
4. **Keep handler-level checks as defense-in-depth**

---

## 3. SYSTEM-LEVEL GAPS

### GAP-1: Cascade Handler Coverage Is Incomplete

**Problem:** Verified handler coverage shows significant gaps:

| Event                    | Has Handler (count)                            | Missing Handler                   |
| ------------------------ | ---------------------------------------------- | --------------------------------- |
| **UserDeactivated**      | Org, Teams, Tasks, Meetings, Notifications (5) | Calendar, Chat, FileStorage (3)   |
| **OrganizationArchived** | Teams, Tasks, Meetings, Notifications (4)      | Calendar, Chat, FileStorage (3)   |
| **TeamArchived**         | Tasks (1)                                      | Meetings, Chat, Notifications (3) |

**Impact:** Deactivated users remain in chat rooms and retain calendar events. Archived teams' meetings and chat rooms stay active. Orphaned file permissions.

**Proposed 9 new handlers:**

| Module        | Handler                                      | Action                                                      |
| ------------- | -------------------------------------------- | ----------------------------------------------------------- |
| Chat          | `UserDeactivatedRemoveChatMembershipHandler` | Remove from Group/Channel rooms; mark Direct as "user_left" |
| Chat          | `OrgArchivedArchiveChatRoomsHandler`         | Archive org-scoped Group/Channel rooms                      |
| Chat          | `TeamArchivedArchiveChatRoomsHandler`        | Archive team-scoped rooms                                   |
| Calendar      | `UserDeactivatedCancelEventsHandler`         | Cancel created events; remove as attendee from others       |
| FileStorage   | `UserDeactivatedRevokeFileAccessHandler`     | Restrict Private files                                      |
| FileStorage   | `OrgArchivedRestrictFilesHandler`            | Mark org-scoped files as Restricted                         |
| Meetings      | `TeamArchivedCancelMeetingsHandler`          | Cancel scheduled team meetings                              |
| Notifications | `TeamArchivedNotificationHandler`            | Notify team members                                         |

---

### GAP-2: No Consistency Model Documentation

**Problem:** Eventual consistency via Outbox is undocumented. No SLAs for cascade propagation.

**Verified:** OutboxProcessor polls every 5-10 seconds. `CleanupBackgroundService` runs daily at 2 AM UTC. Dead letter after `MaxRetryAttempts` exceeded. **NO admin API for dead letters. NO health check for dead letter queue depth.**

**Proposed consistency SLAs:**

| Operation Type           | Consistency                 | Latency SLA                  |
| ------------------------ | --------------------------- | ---------------------------- |
| Single-module command    | Strong (single transaction) | < 100ms P95                  |
| Cross-module cascade     | Eventual (outbox)           | < 60s (99th percentile)      |
| Real-time push (SignalR) | Best-effort                 | < 200ms                      |
| Read model refresh       | Eventual                    | < 5s                         |
| Scheduled jobs           | Eventual                    | Depends on interval (30-60s) |

**Required:** Dead letter admin API + health check + Prometheus metrics (see CORR-2).

---

### GAP-3: Data Ownership Not Formalized

**Proposed Data Ownership Matrix:**

| Data                | Owner Module  | Can Read (via Integration Service)                    | Can Write                    |
| ------------------- | ------------- | ----------------------------------------------------- | ---------------------------- |
| User profile/status | Users         | All modules                                           | Users only                   |
| Authentication      | Auth          | Users (status lookup)                                 | Auth only                    |
| Org membership      | Organization  | Teams, Tasks, Chat, Notifications, Calendar, Meetings | Organization only            |
| Team membership     | Teams         | Tasks, Meetings, Organization                         | Teams only                   |
| Task state          | Tasks         | Notifications (via events)                            | Tasks only                   |
| Calendar events     | Calendar      | Meetings (conflict)                                   | Calendar only                |
| Meeting schedule    | Meetings      | Calendar (conflict)                                   | Meetings only                |
| Chat messages       | Chat          | Notifications (via events)                            | Chat only                    |
| Files               | FileStorage   | All modules (via URL)                                 | FileStorage only             |
| Notifications       | Notifications | None                                                  | Notifications only           |
| Audit log           | AuditLog      | Admin queries                                         | AuditLog only (auto-capture) |

---

### GAP-4: No Cross-Module Validation Pipeline

**Problem:** Cross-module validations (membership checks) are done ad-hoc in each handler. No standard pipeline behavior.

**Proposed strategy:**

1. Define `CrossModuleValidationBehavior<T, TResponse>` MediatR pipeline
2. Marker interfaces: `IRequiresOrgMembership`, `IRequiresTeamMembership`
3. Auto-validate membership before handler execution
4. Cached lookups (60s TTL) via `ICacheService`
5. Keep domain-level checks as invariant enforcement (defense-in-depth)

---

### GAP-5: Cascade Event Storm Risk

**Problem:** Org with 20 teams and 500 tasks generates 674+ outbox messages on archive. All share same priority queue.

**Proposed mitigations:**

1. Add `Priority` column to `OutboxMessage`: `High` (notifications), `Normal` (cascades), `Low` (cleanup)
2. OutboxProcessor processes priority-ordered within each batch
3. Add Prometheus gauge: `workhub_outbox_queue_depth`
4. Circuit breaker: queue > 1000 → increase parallelism dynamically
5. Consider bulk cascade events: `BulkTasksCancelled { TaskIds[] }` instead of N individual events

---

### GAP-6: Soft Delete Inconsistency

**Problem:** Only Notifications has `HasQueryFilter(n => !n.IsDeleted)` . Other modules with `IsDeleted` fields (Chat, Tasks, FileStorage, Teams, Calendar, Meetings) lack global query filters.

**Fix:**

1. Add `ISoftDeletable` interface in BuildingBlocks
2. Apply `HasQueryFilter(e => !e.IsDeleted)` via `ModelBuilderExtensions` on all implementing entities
3. Add `IgnoreQueryFilters()` for admin/recovery endpoints

---

## 4. DESIGN CORRECTIONS

### CORR-1: File Download Security (CRITICAL — PRE-LAUNCH BLOCKER)

**Problem:** `DownloadFileQueryHandler` serves files without checking `FileAccessControl` . Any authenticated user can download any file by ID.

**Risk:** OWASP A01:2021. User can enumerate file IDs and exfiltrate private HR documents, financial data, restricted content.

**Fix:**

```plaintext
In DownloadFileQueryHandler:
- Public   → allow all authenticated users in same org
- Private  → UploadedBy == currentUser only
- Restricted → validate entity membership (org/team)
- Generate HMAC-signed URLs: HMAC-SHA256(fileId + userId + expires, serverSecret)
- Validate HMAC + expiry before serving
- Log all access attempts to audit
```

**Effort:** 4-6 hours. **Architecture impact:** Isolated to FileStorage module.

---

### CORR-2: Outbox Dead Letter Has No Recovery Path

**Problem:** Dead-lettered messages are logged as CRITICAL but have no admin API, no health monitoring, no retry mechanism. These represent lost business events — cascades that never complete.

**Fix:**

1. Admin endpoints (protected by `system:admin`):
   - `GET /api/v1/admin/outbox/dead-letters` — paginated list
   - `POST /api/v1/admin/outbox/dead-letters/{id}/retry` — requeue
   - `DELETE /api/v1/admin/outbox/dead-letters/{id}` — acknowledge
2. `OutboxDeadLetterHealthCheck`: count > 0 → Degraded, > 10 → Unhealthy
3. Prometheus metric: `workhub_outbox_dead_letter_total`
4. **Effort:** 1 day.

---

### CORR-3: Audit Log Sensitive Data Redaction

**Problem:** `DomainEventAuditHandler` serializes entire event payloads into `OldValues` / `NewValues` . Password hashes, tokens, secrets can appear in audit trail.

**Fix:**

1. `SensitiveFieldRedactor` utility in BuildingBlocks
2. Blocklist: `Password`, `PasswordHash`, `Token`, `RefreshToken`, `Secret`, `ApiKey`, `ConnectionString`
3. Apply in `DomainEventAuditHandler` before persisting: replace values with `"[REDACTED]"`
4. **Effort:** 2-3 hours.

---

### CORR-4: File Soft-Delete Implementation

**Problem:** `DeleteFileCommandHandler` performs hard deletion despite `FileMetadata` having `IsDeleted` / `DeletedAt` fields. No recovery window.

**Fix:**

1. Change handler to set `IsDeleted = true, DeletedAt = utcNow` (soft-delete)
2. Do NOT delete physical file immediately
3. `CleanupBackgroundService` (already runs daily at 2 AM UTC) purges: `IsDeleted && DeletedAt < now - 7 days` → delete physical file → hard-delete DB record
4. Add `POST /api/v1/files/{id}/restore` endpoint (within 7-day window)
5. Add global query filter for `FileMetadata`
6. **Effort:** 3-4 hours.

---

### CORR-5: TeamArchived Cascade Incomplete

**Problem:** Team archive only triggers `TasksCancelled` . Missing: meetings not cancelled, chat rooms not archived, team members not notified.

**Fix:** 3 new `IdempotentDomainEventHandler` implementations (see GAP-1).

---

## 5. MISSING FEATURES

### A. Core Product Features

#### A1: Task Dependencies (Blockers/DAG)

**Problem:** Tasks exist in isolation. No way to express "Task B is blocked by Task A." Critical for sprint planning and project management.

**Design:**

- `TaskDependency` entity: `{ DependentTaskId, DependsOnTaskId, Type: BlockedBy|RelatedTo }`
- Domain rule: cannot move to `InProgress` while blocking tasks aren't `Done`
- Cycle detection via DFS on `AddDependency()` — reject cycles
- API: `POST/GET/DELETE /api/v1/tasks/{id}/dependencies` + `GET /api/v1/tasks/dependency-graph?teamId=...`
- **Integration:** Tasks module only. **Priority:** HIGH

#### A2: Recurring Tasks

**Problem:** No repeating tasks. Users manually recreate weekly/monthly tasks.

**Design:**

- `RecurrenceRule` value object: `{ Frequency, Interval, DaysOfWeek, EndDate? }`
- `Task.HasRecurrence` + `RecurrenceRule` + `NextOccurrenceAt`
- `RecurringTaskGenerator` as `IScheduledJobHandler` — creates next instance on completion or schedule
- **Priority:** MEDIUM

#### A3: Global Search

**Problem:** Elasticsearch IS wired in `InfrastructureModule.cs` but NOT actively used. All searches use SQL LIKE. `ElasticSearchService` returns empty results when unconfigured.

**Design:**

- Activate existing ES infrastructure
- Create index projections per module via domain event handlers
- `GET /api/v1/search?q=budget+report&type=task,message,file&orgId=...`
- **Priority:** HIGH — infrastructure is partially built, activate it

#### A4: Cross-System Mentions

**Problem:** Mentions ( `@user` ) only work in Chat. Tasks, calendar, meetings don't support mentions.

**Design:**

- Extract `MentionExtractor` from Chat into BuildingBlocks
- Apply in Task comments, Calendar descriptions, Meeting minutes
- All mentions → `SendNotificationCommand`
- **Priority:** MEDIUM

#### A5: Unified Activity Timeline

**Problem:** No cross-module activity feed.

**Design:**

- `GET /api/v1/activity?orgId=...&scope=team|user&since=...`
- Leverage existing AuditLog as data source, transform to human-readable format
- **Priority:** MEDIUM

---

### B. Collaboration Features

#### B1: Presence System (Online/Idle/DND)

**Problem:** Only basic online/offline tracking via `RedisConnectionTracker` (binary connection count). No idle detection, no DND, no status change events.

**Design:**

- Extend Redis: `presence:{userId}` → `{ status, lastSeen, deviceCount, statusMessage? }`
- Heartbeat (30s) → idle after 5 min → offline after 15 min
- DND suppresses real-time push; persists to DB
- API: `GET/PUT /api/v1/users/me/presence`, batch `GET /api/v1/users/presence?ids=...`
- GraphQL subscription: `onPresenceChanged`
- **Priority:** HIGH

#### B2: Read Receipts (Chat)

**Problem:** No read tracking. `MessagesReadEventHandler` exists (partially implemented).

**Design:**

- Watermark pattern: `POST /api/v1/chat/rooms/{id}/messages/read { lastReadMessageId }`
- `ChatRoomMember.LastReadMessageId` field
- Unread count: `totalMessages - messagesBeforeWatermark`
- SignalR: `OnReadReceipt` to other members
- **Priority:** MEDIUM

#### B3: File Attachments in Chat and Tasks

**Problem:** No file sharing in chat or task comments. Table-stakes for collaboration.

**Design:**

- Add `AttachmentId` (nullable) to `Message` and `TaskComment`
- Upload via existing `POST /api/v1/files/upload` with `entityType` context
- Display inline with `{ id, fileName, contentType, sizeBytes, downloadUrl }`
- Access inherits room/task access level
- **Priority:** HIGH

#### B4: Shared Calendars (Team View)

**Problem:** Calendar events are user-scoped. No team calendar view.

**Design:**

- `GET /api/v1/calendar/team/{teamId}?start=...&end=...` aggregates team member events
- Respects visibility (all-day markers for private events)
- **Priority:** MEDIUM

#### B5: Team Dashboard

**Problem:** No consolidated team view.

**Design:**

- `GET /api/v1/teams/{teamId}/dashboard` → tasks summary, upcoming meetings, recent activity, member status
- Aggregated read model, cached 60s via `ICachedQuery`
- **Priority:** MEDIUM

---

### C. Real-Time Communication

The Meetings module is a **scheduling system**, not a communication system. Evolution path for real-time meetings:

#### C1: Meeting Session State (Phase 1 — Signaling Only)

**Problem:** No concept of "who is currently in the meeting" or live participant state.

**Design:**

- `MeetingSession` aggregate: `{ MeetingId, StartedAt, Participants: [{ UserId, JoinedAt, LeftAt?, IsMuted, IsVideoOn }] }`
- New `MeetingHub`: `JoinMeeting`, `LeaveMeeting`, `ToggleMute`, `ToggleVideo`
- Events: `OnParticipantJoined/Left/StateChanged`
- Redis for volatile session state
- **Infrastructure:** New SignalR hub, Redis keys. No media transport.
- **Priority:** HIGH if Meetings is core

#### C2: Voice/Video (Phase 2 — WebRTC)

**Design:**

- WebRTC SFU integration: LiveKit (recommended — open-source, . NET SDK)
- Backend = signaling server: SDP offer/answer exchange via MeetingHub
- **Infrastructure required:**
  - SFU server (containerized, separate deployment)
  - TURN/STUN (coturn or cloud: Twilio, Xirsys)
  - Recording → FileStorage module
- **Cost:** $200-2000/month for SFU infrastructure
- **Priority:** MEDIUM

#### C3: Screen Sharing

**Design:**

- WebRTC `getDisplayMedia()` track → SFU session
- Backend: no special support beyond signaling
- **Priority:** MEDIUM — follows from C2

#### C4: In-Meeting Chat

**Design:**

- Auto-create `ChatRoom` (type: `Meeting`) on meeting start
- Reuse existing Chat module features
- Messages persist as meeting discussion log
- **Priority:** LOW — depends on C1/C2

---

### D. Calendar & Availability System

#### D1: Out-of-Office / Leave Status

**Problem:** No OOO/vacation/sick leave indication. Users schedule meetings during leave.

**Design:**

- `UserAvailability` entity: `{ UserId, Type, StartDate, EndDate, Message? }`
- Calendar conflict detection surfaces soft warning (not hard block) for OOO users
- OOO badge on user profile
- API: `POST/GET /api/v1/users/me/availability`
- **Priority:** HIGH

#### D2: Smart Scheduling Enhancement

**Problem:** `SuggestMeetingTimesQuery` only checks overlaps. Doesn't consider working hours, OOO, meeting density.

**Design:**

- Multi-factor ranking: no overlaps (mandatory), within working hours, not during OOO, meeting density limit, preferred times
- Return scored suggestions
- **Priority:** MEDIUM

#### D3: Calendar Timezone Support

**Problem:** All times stored/displayed as UTC. Users see wrong times.

**Design:**

- Add `TimeZoneId` (IANA, e.g., `America/New_York`) to `CalendarEvent`, `Meeting`, `User.PreferredTimezone`
- Store UTC (correct), display conversion in DTO: both `utcTime` and `localTime`
- Reminders convert to user timezone
- **Priority:** HIGH — correctness issue for distributed teams

#### D4: Recurring Calendar Events

**Problem:** Marked as HIGH severity gap. No recurrence support.

**Design:**

- `RecurrenceRule` value object (simplified iCalendar RRULE)
- On-the-fly expansion for date range queries (don't materialize all instances)
- Exception handling: modify/cancel individual occurrences
- **Priority:** HIGH — major feature gap

---

### E. Productivity & Intelligence

#### E1: Overdue Task Detection & Escalation

**Problem:** Tasks past `DueDate` have no system response. Invisible overdue.

**Design:**

- `OverdueTaskDetectionHandler` as `IScheduledJobHandler`, runs hourly
- Finds: `DueDate < utcNow && Status not in (Done, Cancelled)`
- Actions: notify assignee + team lead; optionally auto-escalate priority after N days
- `GET /api/v1/tasks?isOverdue=true` filter
- **Priority:** HIGH

#### E2: Workload Balancing

**Problem:** No visibility into team member workload distribution.

**Design:**

- `GET /api/v1/teams/{teamId}/workload` → per-member task counts, in-progress, overdue, completed-this-week
- Optional: `StoryPoints` field on Task
- **Priority:** MEDIUM

#### E3: Personal Dashboard

**Problem:** No "my day" consolidated view. Users navigate 5+ separate sections.

**Design:**

- `GET /api/v1/dashboard/me` → today's tasks, upcoming meetings, unread notifications, recent chat, calendar today
- Cached aggregation from all modules
- **Priority:** MEDIUM — high UX impact

#### E4: Smart Reminders

**Problem:** Basic single-trigger reminders only.

**Design:**

- "Due tomorrow" auto-reminder, "Overdue" daily reminder, "Idle task" (untouched 7 days), "Meeting in 15 min" for calendar events
- Configurable via existing notification settings suppression
- **Priority:** MEDIUM

---

### F. Workflow Automation

#### F1: Rule-Based Triggers

**Problem:** Every workflow step is manual. No automation.

**Design:**

- `AutomationRule` aggregate: `{ OrganizationId, TriggerEvent, Conditions[], Actions[], IsActive }`
- Examples: TaskCompleted + Priority=High → notify team lead; TaskOverdue(3d) → escalate + notify manager
- Engine: domain event listener evaluates rules, dispatches actions
- Admin CRUD endpoints
- **Priority:** LOW (post-launch) — powerful but complex

#### F2: Scheduled Automation

**Design:**

- `ScheduledRule` with CRON expression; leverages existing `ScheduledJobProcessor`
- **Priority:** LOW

---

### G. System Features (Technical)

#### G1: System-Wide Soft Delete & Recovery

**Problem:** Inconsistent soft delete. Only Notifications has query filter.

**Design:**

- `ISoftDeletable` in BuildingBlocks: `{ IsDeleted, DeletedAt, DeletedBy }`
- `HasQueryFilter` via `ModelBuilderExtensions` on all implementing entities
- `POST /api/v1/{resource}/{id}/restore` within retention window
- `CleanupBackgroundService` purges beyond retention
- **Priority:** MEDIUM

#### G2: Entity Versioning / History

**Problem:** No entity snapshots. AuditLog captures events, not state.

**Design:**

- `EntityVersion` table: `{ EntityType, EntityId, Version, Snapshot(JSON), ChangedBy, ChangedAt }`
- `EntityVersioningInterceptor` in EF Core SaveChanges hook
- `GET /api/v1/tasks/{id}/history` → versions with diffs
- Consider interval-based snapshots for high-frequency entities
- **Priority:** LOW

#### G3: Bulk Operations

**Problem:** No bulk task creation/assignment/status changes. 500 tasks = 500 API calls.

**Design:**

- `POST /api/v1/tasks/bulk` (max 100), `PATCH /api/v1/tasks/bulk-status`, `POST /api/v1/tasks/bulk-assign`
- Partial success: per-item results. Single transaction per batch.
- Existing bulk invite pattern provides reference
- **Priority:** MEDIUM

#### G4: Import/Export

**Problem:** No data migration from/to other tools.

**Design:**

- Export: `GET /api/v1/tasks/export?format=csv|json` → async job → file download
- Import: `POST /api/v1/tasks/import` → validate → bulk create
- Background via `IScheduledJobHandler`
- **Priority:** LOW

#### G5: Webhooks

**Problem:** No outbound integration capability.

**Design:**

- `Webhook` aggregate: `{ OrganizationId, Url, Events[], Secret, IsActive }`
- HMAC-signed payloads (`X-WorkHub-Signature`)
- Retry: 3 attempts exponential backoff (1s, 5s, 25s)
- `GET /api/v1/webhooks/{id}/deliveries` for delivery log
- **Priority:** MEDIUM — critical for enterprise

---

### H. Enterprise Features

#### H1: Custom Permissions

**Current:** Static 5-role × 54-permission matrix. Sufficient for launch.

**Post-launch:** Allow org owners to create custom roles ( `OrganizationRole` entity per org).

**Priority:** LOW

#### H2: Audit Log Advanced Queries

**Design:**

- Full-text search on payload (leverage ES when active)
- `GET /api/v1/audit-logs/summary?period=...` for compliance reports
- `GET /api/v1/audit-logs/export?format=csv` for auditors
- **Priority:** MEDIUM

#### H3: Multi-Tenant Isolation Strategy

| Scale   | Strategy                       | Details                                   |
| ------- | ------------------------------ | ----------------------------------------- |
| 1-10k   | Row-level filtering (current)  | Handler-level checks                      |
| 10-50k  | PostgreSQL RLS                 | Database-enforced, `org_id` session param |
| 50-100k | Schema-per-tenant (large orgs) | Dedicated schema for heavy orgs           |
| 100k+   | Database-per-tenant            | Full isolation                            |

**Priority:** MEDIUM at 50k users

#### H4: Rate Limiting Enhancements

**Current:** Redis-backed distributed rate limiting + SignalR `HubRateLimitingFilter` . Verified.

**Gaps:** No per-org limits, no `X-RateLimit-*` response headers, no adaptive limiting.

**Proposed:** Add response headers + per-org limits. **Priority:** MEDIUM

#### H5: Feature Flags

**Design:**

- `IFeatureFlagService` in SharedKernel: `IsEnabledAsync(feature, context)`
- DB-backed: `FeatureFlag { Name, IsGloballyEnabled, EnabledOrganizations[], Percentage }`
- Replaceable with LaunchDarkly later
- **Priority:** MEDIUM

---

### I. New Modules

#### I1: Time Tracking

- `TimeEntry` aggregate: `{ UserId, TaskId?, StartTime, EndTime, Duration, IsBillable }`
- Timer feature: start/stop API
- Reports: `GET /api/v1/time-entries/summary?teamId=...&period=week|month`
- **Priority:** MEDIUM

#### I2: Leave Management

- `LeaveRequest` aggregate with approval workflow
- Auto-creates `UserAvailability` on approval
- Auto-blocks calendar during approved leave
- Leave balance tracking
- **Priority:** LOW

#### I3: Organization Analytics

- Dashboard: active users, tasks velocity, meeting hours, chat activity
- `GET /api/v1/analytics/org/{orgId}/summary?period=week|month|quarter`
- Read model from cross-module events
- **Priority:** MEDIUM

#### I4: Billing

- `Subscription` aggregate with plan limits (members, storage, features)
- Payment: Stripe/Paddle integration
- Enforcement: middleware checks plan limits
- **Priority:** LOW (monetization)

---

### J. AI-Assisted Features

#### J1: Meeting Summarization

- LLM-powered: recording → transcription → key decisions + action items
- Auto-create tasks from action items
- Depends on recording (C2)
- **Priority:** LOW

#### J2: Task Extraction from Chat

- LLM classification → detect task intent → suggest creation
- Opt-in per room (privacy)
- **Priority:** LOW

#### J3: Smart Notification Prioritization

- Score-based: overdue task (100) > meeting in 15 min (90) > direct mention (60) > team notification (30)
- Decay: -10% per hour
- `GET /api/v1/notifications?sort=priority`
- **Priority:** MEDIUM — high impact with simple heuristics

---

## 6. DATABASE & DATA ARCHITECTURE

### 6.1 Data Classification

| Data Type          | Volume                 | Access Pattern        | Recommended Storage                   |
| ------------------ | ---------------------- | --------------------- | ------------------------------------- |
| Users, orgs, teams | Low, high read         | CRUD, relational      | **PostgreSQL** ✅                     |
| Tasks, calendar    | Medium, mixed          | Complex queries       | **PostgreSQL** ✅                     |
| Chat messages      | High, append-heavy     | Sequential, real-time | **PostgreSQL → MongoDB at 50k**       |
| Notifications      | High, ephemeral        | Write-heavy, TTL      | **PostgreSQL + Redis** ✅             |
| Presence/typing    | Very high, volatile    | Key-value, ephemeral  | **Redis** ✅                          |
| Search             | Derived                | Full-text, faceted    | **Elasticsearch** (wired, activate)   |
| Audit log          | Append-only, very high | Time-series           | **PostgreSQL → TimescaleDB at scale** |
| File blobs         | Variable, large        | Random read           | **Local FS → S3/MinIO**               |
| Session/cache      | Volatile               | Key-value, TTL        | **Redis** ✅                          |

### 6.2 Current Database Map (Verified)

| Module         | Tables | Entity Count                              |
| -------------- | ------ | ----------------------------------------- |
| Users          | 1      | User                                      |
| Auth           | 2      | LoginAttempt, RefreshToken                |
| Organization   | 3      | Organization, Member, Invitation          |
| Teams          | 2      | Team, TeamMember                          |
| Tasks          | 4      | Task, ChecklistItem, Comment, Label       |
| Calendar       | 2      | CalendarEvent, Attendee                   |
| Meetings       | 4      | Meeting, Attendee, AgendaItem, ActionItem |
| Chat           | 4      | ChatRoom, Message, RoomMember, Reaction   |
| FileStorage    | 1      | FileMetadata                              |
| Notifications  | 1      | Notification                              |
| AuditLog       | 1      | AuditLogEntry                             |
| BuildingBlocks | 3      | OutboxMessage, ScheduledJob, DeadLetter   |
| **Total**      | **28** | **Single PostgreSQL instance**            |

### 6.3 Anti-Pattern Detection

| Anti-Pattern                                 | Present? | Severity            | Recommendation                                                                                             |
| -------------------------------------------- | -------- | ------------------- | ---------------------------------------------------------------------------------------------------------- |
| Chat messages in relational DB               | ✅       | **HIGH at scale**   | Acceptable <10k. At 50k+: table partition by month → extract to MongoDB/Cassandra                          |
| Audit log co-located with transactional data | ✅       | **MEDIUM**          | Move to append-optimized table with BRIN index. Consider TimescaleDB or separate DB.                       |
| File blobs on local filesystem               | ✅       | **HIGH**            | Must migrate to S3/MinIO before horizontal scaling. Blocking.                                              |
| Read replicas disabled                       | ✅       | **MEDIUM**          | `ConnectionRouter` feature-complete but `EnableReadReplica=false` . Enable for Tasks, Chat, Notifications. |
| No table partitioning                        | ✅       | **MEDIUM at scale** | Partition OutboxMessages, AuditLog, Chat Messages, Notifications by date.                                  |
| Polling notifications                        | ❌       | N/A                 | Correctly uses SignalR push + Redis pub/sub                                                                |
| Cross-database joins                         | ❌       | N/A                 | Module isolation prevents this                                                                             |

### 6.4 Target State Architecture

```text
┌──────────────────────────────────────────────────────┐
│               PostgreSQL Primary                     │
│  11 module schemas + BuildingBlocks schema           │
│  28 tables, per-module isolation                     │
└─────────────────────┬────────────────────────────────┘
                      │ WAL replication
                      ▼
┌──────────────────────────────┐
│   PostgreSQL Read Replica    │  ← Enable ConnectionRouter!
└──────────────────────────────┘

┌───────────────────────────────┐
│           Redis               │
│  • Session cache              │  ┌─────────────────────────┐
│  • Rate limiting              │  │      Elasticsearch      │
│  • Token blacklist            │  │  • Task search index    │
│  • Presence store             │  │  • Chat message index   │
│  • Schedule locks (Lua)       │  │  • File metadata index  │
│  • SignalR backplane          │  │  • Audit log search     │
│  • Cache invalidation pub/sub │  └─────────────────────────┘
│  • Connection tracker         │
└───────────────────────────────┘  ┌──────────────────────────┐
                                   │       RabbitMQ           │
┌──────────────────────────────┐   │  • EventsExchange (topic)│
│     S3 / MinIO               │   │  • CommandsExchange      │
│  • File blobs (replace local)│   └──────────────────────────┘
│  • Pre-signed URLs           │
└──────────────────────────────┘
```

### 6.5 Real-Time Architecture

```plaintext
Client ── WebSocket ──→ SignalR Hub (Chat / Notification / Meeting*)
                             │
                             ├──→ Redis Pub/Sub (backplane, multi-instance)
                             ├──→ Redis Connection Tracker (online status)
                             └──→ Domain Events → Outbox → Async Handlers
```

### 6.6 Trade-offs

| Decision                    | Trade-off                                          | Justification                                                           |
| --------------------------- | -------------------------------------------------- | ----------------------------------------------------------------------- |
| Chat in PostgreSQL          | Write throughput limited vs operational simplicity | Simpler for <10k. Extract at 50k.                                       |
| Single PostgreSQL           | Resource contention vs fewer moving parts          | Module schemas provide logical isolation. Physical split at bottleneck. |
| Redis for all volatile data | SPF for cache/presence/locks vs simplicity         | Redis Cluster for HA. Graceful degradation verified.                    |
| ES optional                 | SQL LIKE for search vs operational overhead        | Acceptable <10k. Activate for full-text at scale.                       |

---

## 7. DEEP INFRA & SYSTEM ANALYSIS

### 7.1 Security

| Aspect                   | Status         | Notes                                                 |
| ------------------------ | -------------- | ----------------------------------------------------- |
| File download auth       | 🔴 **MISSING** | Any authenticated user can download any file          |
| File signed URLs         | 🔴 **MISSING** | Plain `expires` param, no HMAC                        |
| Upload validation        | ✅             | Extension whitelist, 50MB limit                       |
| Token blacklist          | ✅             | Redis-backed, dual pattern (token + user-wide)        |
| Per-request status check | ✅             | `TokenValidationMiddleware` checks user active status |
| Deactivation revocation  | ✅             | `RevokeAllUserSessionsAsync` on deactivate            |
| Multi-tenant isolation   | ⚠️             | Handler-level checks, no DB-level enforcement         |
| IDOR protection          | ✅             | 20+ handlers with `ICurrentUserService`               |
| XSS prevention           | ✅             | Domain-layer `TextSanitizer` on all user content      |
| RBAC enforcement         | ✅             | 54 permissions, `[Authorize(Policy)]` on endpoints    |

### 7.2 Event System

| Aspect                 | Status                  | Notes                                                         |
| ---------------------- | ----------------------- | ------------------------------------------------------------- |
| Ordering               | ✅                      | FIFO per aggregate (BIGINT ID ordering)                       |
| Idempotency            | ✅                      | All 41 handlers use `IdempotentDomainEventHandler<T>`         |
| Retry                  | ✅                      | Exponential backoff, `MaxRetryAttempts`                       |
| Dead letter            | ✅ Storage, ❌ Recovery | Messages stored in `OutboxMessages_DeadLetter` , no admin API |
| Backpressure           | ❌                      | No priority queues, no queue depth monitoring                 |
| Event storm mitigation | ❌                      | All messages equal priority                                   |

### 7.3 Real-Time System

| Aspect              | Status | Notes                                                       |
| ------------------- | ------ | ----------------------------------------------------------- |
| WebSocket scaling   | ✅     | Redis backplane for multi-instance                          |
| Connection tracking | ✅     | Redis sets per user, 24h TTL                                |
| Presence (idle/DND) | ❌     | Binary online/offline only                                  |
| Fanout              | ✅     | Efficient: group-based (chat rooms), direct (notifications) |
| Typing indicators   | ⚠️     | High frequency — needs debounce documentation               |

### 7.4 Search System

| Aspect              | Status                                                                           |
| ------------------- | -------------------------------------------------------------------------------- |
| ES wired            | ✅ In `InfrastructureModule.cs`                                                  |
| ES active           | ❌ Returns empty when unconfigured                                               |
| Index definitions   | ❌ Not created                                                                   |
| Projection handlers | ❌ Not implemented                                                               |
| Activation plan     | Configure ES → define indices → create event projections → switch query handlers |

### 7.5 Permission System

| Aspect                  | Status                     |
| ----------------------- | -------------------------- |
| 54 permissions defined  | ✅                         |
| 5-role hierarchy        | ✅                         |
| Policy enforcement      | ✅                         |
| JWT-based claims        | ✅                         |
| Frontend introspection  | ❌ No permissions endpoint |
| Per-org role resolution | ✅                         |
| Custom roles            | ❌ Static matrix only      |

---

## 8. FEATURE INTERACTION ANALYSIS

### 8.1 Leave → Calendar → Meeting Chain (Future)

```plaintext
Leave approved → Calendar: auto-block dates → Meeting: SuggestTimes factors in OOO
```

**Race condition:** Leave approved while organizer schedules meeting for same time. `IUserScheduleLockService` doesn't cover leave approval. Leave approval should also acquire schedule lock.

**Data inconsistency window:** Leave approved but calendar event creation delayed by outbox. Users can schedule during approved leave.

### 8.2 Task → Notification → Chat

```plaintext
Task assigned → Notification → SignalR push → (Future) auto-message to team chat
```

**Current:** Works correctly. Idempotent handling prevents duplicates.

**Gap:** Task completion doesn't notify the original creator (only assignee).

### 8.3 Meeting → Recording → File Storage (Future)

```plaintext
Meeting ends → Recording uploads to FileStorage → Notification to attendees
```

**Critical gap:** File size limit (50MB) too small for recordings (can be 500MB+). Need configurable limit per entity type.

### 8.4 Org Archive → Cascade Storm

For org with 20 teams, 500 tasks, 100 meetings, 50 members:

- **~674+ outbox messages** generated
- Processing at polling interval: could take minutes
- **Mitigation needed:** Priority queues, batch cascade events, progress feedback

---

## 9. NON-FUNCTIONAL GAPS

### NF-1: Performance SLAs

| Operation                       | Target P95 | Risk                          |
| ------------------------------- | ---------- | ----------------------------- |
| Simple CRUD                     | < 100ms    | Low                           |
| List queries (paginated)        | < 200ms    | Low                           |
| Complex queries (suggest-times) | < 500ms    | Medium (N cross-module calls) |
| File upload (50MB)              | < 5s       | High (local FS, no streaming) |
| Real-time message delivery      | < 200ms    | Low                           |
| Outbox cascade propagation      | < 60s      | Medium (queue depth)          |
| Search (ES active)              | < 100ms    | Low                           |

### NF-2: Scalability Strategy

| Phase       | Users   | Key Change                                           |
| ----------- | ------- | ---------------------------------------------------- |
| 1 (current) | 1-10k   | Single instance, vertical scaling                    |
| 2           | 10-30k  | Multiple API instances, read replicas, Redis Cluster |
| 3           | 30-50k  | Elasticsearch active, table partitioning             |
| 4           | 50-100k | Chat extraction to MongoDB, S3 file storage          |
| 5           | 100k+   | Full microservice extraction                         |

### NF-3: Observability Gaps

| Aspect                  | Status                                                                |
| ----------------------- | --------------------------------------------------------------------- |
| Structured logging      | ✅ Serilog                                                            |
| Correlation IDs         | ⚠️ Partial (OutboxMessage has CorrelationId, end-to-end not verified) |
| Custom business metrics | ❌ Missing                                                            |
| Outbox metrics          | ❌ Missing                                                            |
| Grafana dashboards      | ❌ Missing                                                            |
| Alerting rules          | ✅ `prometheus-rules.yaml` exists                                     |

### NF-4: Error Taxonomy

**Current:** 272+ structured codes — solid. But undocumented for FE consumption.

**Proposed:** Auto-generate error code docs from `ErrorCodes.cs` .

### NF-5: API Versioning

**Current:** `/api/v1/...` prefix exists. No versioning strategy documented.

**Proposed:** URL-based versions, 6-month deprecation notice, `Sunset` header.

---

## 10. PRIORITIZED ACTION PLAN

### 🔴 MUST FIX (Pre-Launch)

| #   | Problem                             | Solution                                                    | Impact                                 | Effort   |
| --- | ----------------------------------- | ----------------------------------------------------------- | -------------------------------------- | -------- |
| 1   | File download has no access control | AccessControl check + HMAC URLs in DownloadFileQueryHandler | OWASP A01 — any user accesses any file | S (4-6h) |
| 2   | Audit log captures sensitive data   | SensitiveFieldRedactor in DomainEventAuditHandler           | Credential exposure in logs            | S (2-3h) |
| 3   | File hard-delete vs soft-delete     | Change to IsDeleted=true; wire CleanupBackgroundService     | GDPR data recovery                     | S (3-4h) |

### 🟠 HIGH PRIORITY (Post-Launch Sprint 1-2)

| #   | Problem                      | Solution                                                                                        | Impact                              | Effort |
| --- | ---------------------------- | ----------------------------------------------------------------------------------------------- | ----------------------------------- | ------ |
| 4   | 9 missing cascade handlers   | Implement IdempotentDomainEventHandlers (Chat×3, Calendar×1, FS×2, Meetings×1, Notifications×1) | Data consistency                    | M      |
| 5   | Dead letter admin/monitoring | Admin endpoints + health check + Prometheus                                                     | Silent data loss                    | S      |
| 6   | No presence system           | Redis presence + status API + heartbeat                                                         | Core collaboration feature          | M      |
| 7   | No file attachments in chat  | AttachmentId on Message + FileStorage reuse                                                     | Table-stakes for chat               | S      |
| 8   | No task dependencies         | TaskDependency entity + cycle detection                                                         | Sprint planning                     | M      |
| 9   | Calendar timezone support    | TimeZoneId + User. PreferredTimezone                                                            | Wrong times for distributed teams   | M      |
| 10  | No overdue task detection    | OverdueTaskDetectionHandler scheduled job                                                       | Invisible overdue tasks             | S      |
| 11  | No permissions endpoint      | GET /api/v1/auth/permissions                                                                    | FE cannot build role-aware UI       | S      |
| 12  | No org-context middleware    | OrganizationContextMiddleware + X-Organization-Id                                               | Defense-in-depth multi-org          | S      |
| 13  | Search not activated         | Enable ES, create projections, switch handlers                                                  | Core feature, infra partially built | L      |
| 14  | Soft-delete inconsistency    | ISoftDeletable + global query filters                                                           | Deleted records in queries          | M      |

### 🟡 IMPROVEMENTS (Post-Launch Sprint 3+)

| #   | Problem                     | Solution                            | Effort |
| --- | --------------------------- | ----------------------------------- | ------ |
| 15  | Calendar recurring events   | RRULE + expansion engine            | L      |
| 16  | No read receipts            | Watermark-based tracking            | M      |
| 17  | No bulk operations          | Bulk endpoints (max 100)            | M      |
| 18  | Local file storage          | S3 behind existing interface        | M      |
| 19  | No feature flags            | IFeatureFlagService + DB flags      | M      |
| 20  | No webhooks                 | Webhook module + HMAC + retry       | L      |
| 21  | Read replicas disabled      | Enable ConnectionRouter             | S      |
| 22  | Meeting sessions            | MeetingHub + session aggregate      | L      |
| 23  | Chat in PostgreSQL          | Partition → MongoDB extraction      | L      |
| 24  | Time tracking               | TimeEntry module                    | M      |
| 25  | Workflow automation         | Automation rule engine              | L      |
| 26  | OOO / leave status          | UserAvailability entity             | M      |
| 27  | Personal dashboard          | Aggregated GET /api/v1/dashboard/me | M      |
| 28  | Smart notification priority | Score-based ranking                 | M      |

---

## 11. IMPROVED ARCHITECTURE

### 11.1 Refined Module Architecture

**Current 11 → Proposed 14:**

```plaintext
Core Identity:       Auth, Users (+Presence, +Availability)
Organization:        Organization, Teams
Work Management:     Tasks (+Dependencies, +Recurring)
Scheduling:          Calendar (+Timezone, +Recurring), Meetings (+Sessions)
Communication:       Chat (+Attachments, +ReadReceipts)
Content:             FileStorage (+S3, +SignedURLs, +SoftDelete)
Observability:       Notifications (+Priority), AuditLog (+Redaction)
New:                 Search (ES-backed), Analytics, Webhooks
```

### 11.2 Event Flow Improvement

1. Priority column on OutboxMessage: High/Normal/Low
2. Priority-ordered processing within batches
3. Bulk cascade events (e.g., `BulkTasksCancelled { TaskIds[] }`)
4. Prometheus metrics for queue depth monitoring
5. Dead letter admin API + health check

### 11.3 Consistency Model (Formalized)

| Operation             | Consistency | SLA     |
| --------------------- | ----------- | ------- |
| Single-module command | Strong      | < 100ms |
| Cross-module cascade  | Eventual    | < 60s   |
| Real-time push        | Best-effort | < 200ms |
| Search index update   | Eventual    | < 10s   |
| Cache invalidation    | Eventual    | < 1s    |

---

## 12. FUTURE EVOLUTION

### 12.1 Scale Path

| Phase   | Users   | Key Changes                                  |
| ------- | ------- | -------------------------------------------- |
| 1 (now) | 1-10k   | Vertical scaling, single DB                  |
| 2       | 10-30k  | Horizontal API, read replicas, Redis Cluster |
| 3       | 30-50k  | Elasticsearch active, table partitioning     |
| 4       | 50-100k | Chat → MongoDB, FileStorage → S3             |
| 5       | 100k+   | Full service mesh extraction                 |

### 12.2 Module Extraction Readiness

| Module             | Readiness | Risk    | Notes                                 |
| ------------------ | --------- | ------- | ------------------------------------- |
| Chat               | HIGH      | HIGHEST | Highest write volume, first candidate |
| Notifications      | HIGH      | Medium  | Fire-and-forget, easily separable     |
| AuditLog           | HIGH      | Medium  | Append-only, dedicated store          |
| FileStorage        | HIGH      | Medium  | Stateless + object storage            |
| Auth               | MEDIUM    | Low     | Stateless JWT, Redis sessions         |
| Tasks              | MEDIUM    | Medium  | Complex domain, many integrations     |
| Calendar/Meetings  | LOW       | Low     | Tightly coupled via scheduling lock   |
| Organization/Teams | LOW       | Low     | Core reference data, many consumers   |

### 12.3 Migration Risks

| Risk                                  | Mitigation                                          |
| ------------------------------------- | --------------------------------------------------- |
| Module extraction breaks transactions | Already eventual consistency via outbox — no change |
| Integration services → network calls  | Replace DI with gRPC; interfaces remain same        |
| Database sharding                     | Org-based key (all data has OrgId)                  |
| Outbox bottleneck                     | Migrate to dedicated RabbitMQ (infra exists)        |

---

## 13. INFRASTRUCTURE & COST

### 13.1 Current Cost

| Component               | Monthly Cost |
| ----------------------- | ------------ |
| PostgreSQL (1 instance) | $50-200      |
| Redis (1 instance)      | $30-100      |
| RabbitMQ (1 instance)   | $30-50       |
| Application Server      | $50-200      |
| **Total**               | **$160-550** |

### 13.2 Scaled Cost (10k-50k users)

| Component                    | Monthly Cost    |
| ---------------------------- | --------------- |
| PostgreSQL Primary + Replica | $200-600        |
| Redis Cluster (3 nodes)      | $100-300        |
| RabbitMQ Cluster (3 nodes)   | $100-200        |
| App Servers (3-5 instances)  | $200-800        |
| Elasticsearch (3 nodes)      | $200-500        |
| S3/MinIO                     | $50-200         |
| Load Balancer + Monitoring   | $80-150         |
| **Total**                    | **$930-2, 750** |

### 13.3 Scaling Bottlenecks (Ordered)

1. **Local file storage** → Single-server. Must migrate to S3/MinIO before scaling. BLOCKING.
2. **Chat in PostgreSQL** → Write throughput at 50k+. Partition → extract.
3. **Single PostgreSQL** → Enable read replicas (feature-complete, just disabled).
4. **Outbox processing** → Event storms. Priority queues + parallelism.
5. **SignalR** → ~5k connections/server. Redis backplane handles horizontal scaling.

---

## FINAL QUESTION: Would I Approve for Production?

**No. Not yet. One blocking issue remains.**

### Blocking Issue

**File download endpoint lacks access control.** `DownloadFileQueryHandler` serves files to any authenticated user regardless of `FileAccessControl` settings. This is OWASP A01:2021 (Broken Access Control). Any user who knows a file ID can download private HR documents, financial data, or restricted content. The `LocalFileStorageService` generates unsigned URLs with tamperable expiration. **Fix: 4-6 hours. Non-negotiable.**

### Previously Blocking — Now Resolved ✅

| Issue                                 | Resolution                                                                         |
| ------------------------------------- | ---------------------------------------------------------------------------------- |
| User deactivation 15-min token window | ✅ `TokenBlacklistService` + `TokenValidationMiddleware` + deactivation revocation |
| Calendar-Meeting scheduling race      | ✅ `IUserScheduleLockService` with Redis distributed lock                          |
| Multi-org data isolation              | ⚠️ Handler-level checks mitigate. Middleware adds defense-in-depth (not blocking). |

### Pre-Launch Fixes Required

| #         | Fix                                      | Effort           |
| --------- | ---------------------------------------- | ---------------- |
| 1         | File download access control + HMAC URLs | 4-6 hours        |
| 2         | Audit log sensitive data redaction       | 2-3 hours        |
| 3         | File soft-delete (change hard-delete)    | 3-4 hours        |
| **Total** |                                          | **~10-13 hours** |

### After Fixing These 3 → CONDITIONAL GO ✅

**Launch with documented known gaps:**

- **Sprint 1:** Cascade handlers (9 missing), dead letter monitoring, presence, chat attachments
- **Sprint 2:** Search activation, timezone, task dependencies, overdue detection
- **Sprint 3:** Recurring events, read receipts, bulk ops, S3 migration

### Confidence Assessment

| Category       | Score      | Notes                                                                            |
| -------------- | ---------- | -------------------------------------------------------------------------------- |
| Security       | 8/10       | Strong auth/XSS/IDOR. File access control is the one critical gap.               |
| Architecture   | 9/10       | Pristine module isolation, excellent CQRS+Outbox, zero boundary violations       |
| Business Logic | 8/10       | Tasks+Chat 100%. Calendar missing timezone+recurring.                            |
| Event System   | 9/10       | Idempotent handlers, distributed locks, outbox with retry. DLQ monitoring gap.   |
| Testing        | 8/10       | 333 tests, architecture guards. Missing file access + cascade integration tests. |
| Infrastructure | 7/10       | Local FS, read replicas off, ES inactive. Solid foundation with clear path.      |
| Scalability    | 7/10       | Good for 10k. Clear path to 100k. Chat in PG and local FS are blockers.          |
| **Overall**    | **8.0/10** |                                                                                  |

**The skeleton is sound. The domain model is rich. The event system is well-designed. The security posture is strong with one critical exception. This system, with 3 pre-launch fixes (~2 days of work), is ready for controlled production deployment. The 50+ improvements identified represent a 4-6 month roadmap to competitive feature parity at scale.**
