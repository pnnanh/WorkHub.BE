# WorkHub.BE — Advanced Features Development Plan

> Generated: 2026-05-05
> Status: All immediate gap fixes completed. Codebase ready for advanced feature development.
> Build: ✅ 0 errors | Tests: ✅ 222/222 passing

---

## Table of Contents

1. [Current State Summary](#1-current-state-summary)
2. [Immediate Gaps — Completed](#2-immediate-gaps--completed)
3. [Advanced Features Roadmap](#3-advanced-features-roadmap)
4. [Feature F1 — Voice/Video Calls (WebRTC Signaling)](#4-feature-f1--voicevideo-calls-webrtc-signaling)
5. [Feature F2 — Two-Factor Authentication (2FA/TOTP)](#5-feature-f2--two-factor-authentication-2fatotp)
6. [Feature F3 — Presence Enhancements](#6-feature-f3--presence-enhancements)
7. [Feature F4 — Leave Management](#7-feature-f4--leave-management)
8. [Feature F5 — Personal Dashboard](#8-feature-f5--personal-dashboard)
9. [Feature F6 — Outbound Webhooks](#9-feature-f6--outbound-webhooks)
10. [Feature F7 — Personal API Keys](#10-feature-f7--personal-api-keys)
11. [Feature F8 — Task Templates](#11-feature-f8--task-templates)
12. [Feature F9 — Mobile Push Notifications](#12-feature-f9--mobile-push-notifications)
13. [Feature F10 — Organisation Analytics](#13-feature-f10--organisation-analytics)
14. [Feature F11 — AI Meeting Summaries & Action Items](#14-feature-f11--ai-meeting-summaries--action-items)
15. [Feature F12 — Focus Mode & Smart Notification Digest](#15-feature-f12--focus-mode--smart-notification-digest)
16. [Feature F14 — Async Video Messages (Basic Upload)](#16-feature-f14--async-video-messages-basic-upload)
17. [Feature F15 — Capacity Planning & Team Workload](#17-feature-f15--capacity-planning--team-workload)
18. [Feature F16 — No-Code Rule Engine](#18-feature-f16--no-code-rule-engine)
19. [Feature F17 — AI Organizational Brain (Knowledge Graph)](#19-feature-f17--ai-organizational-brain-knowledge-graph)
20. [Feature F18 — Collaborative Documents / Wiki](#20-feature-f18--collaborative-documents--wiki)
21. [Feature F19 — Smart Employee Onboarding Flow](#21-feature-f19--smart-employee-onboarding-flow)
22. [Feature F20 — Built-in Time Tracking](#22-feature-f20--built-in-time-tracking)
23. [Feature F21 — Client / Guest Portal](#23-feature-f21--client--guest-portal)
24. [Feature F22 — OKR & Goals Framework](#24-feature-f22--okr--goals-framework)
25. [Feature F23 — Migration Importer (Slack / Teams / Jira)](#25-feature-f23--migration-importer-slack--teams--jira)
26. [Feature F24 — Marketplace & Native Integrations](#26-feature-f24--marketplace--native-integrations)
27. [Feature F25 — Freemium Design & Viral Mechanics](#27-feature-f25--freemium-design--viral-mechanics)
28. [Feature F26 — Async Video Messages (Full)](#28-feature-f26--async-video-messages-full)
29. [Feature F27 — AI Automation Builder](#29-feature-f27--ai-automation-builder)
30. [Feature F28 — Meeting Intelligence (Live AI)](#30-feature-f28--meeting-intelligence-live-ai)
31. [Feature F29 — Internal Email & Unified Inbox](#31-feature-f29--internal-email--unified-inbox)
32. [Feature F30 — Gmail External Integration](#32-feature-f30--gmail-external-integration)
33. [Feature F31 — Outlook / Microsoft 365 Integration](#33-feature-f31--outlook--microsoft-365-integration)
34. [Execution Order & Dependencies](#34-execution-order--dependencies)
35. [Architecture Constraints Reminder](#35-architecture-constraints-reminder)

---

## 1. Current State Summary

### Sprint 1 / Pre-Launch — All Done ✅

| #          | Item                                    | Status                                                                              |
| ---------- | --------------------------------------- | ----------------------------------------------------------------------------------- |
| PL-1–PL-13 | All pre-launch items                    | ✅ Confirmed done                                                                   |
| S1-1–S1-8  | Sprint 1 core items                     | ✅ Confirmed done                                                                   |
| S1-9       | Dead letter health check + OTel metrics | ✅ Done — `OutboxHealthCheck`, `OutboxTelemetryState`                               |
| S1-10      | `ISoftDeletable` + global query filters | ✅ Done                                                                             |
| S1-11      | Permission introspection endpoint       | ✅ Done — `GET /api/v1/users/me/permissions`                                        |
| S1-12      | SystemGuardBehavior                     | ✅ Done — inline in `CustomRequestSender.TryBuildSystemGuardFailureResponse()`      |
| S1-14      | Membership cache layer                  | ✅ Done — `IMembershipCache`, `MembershipCache`                                     |
| S1-16      | System-wide idempotency                 | ✅ Done — inline in `CustomRequestSender.TryBuildIdempotencyFailureResponseAsync()` |
| S1-17      | Dead Letter Queue infrastructure        | ✅ Done                                                                             |
| S1-18      | `RetentionCleanupOrchestrator`          | ✅ Done (implemented this session)                                                  |
| S1-19      | Feature flags service                   | ✅ Done                                                                             |

### Large Items (L-1 through L-14) — All Done ✅

| #    | Item                                 | Status                                                                                     |
| ---- | ------------------------------------ | ------------------------------------------------------------------------------------------ |
| L-1  | Chat sequence numbers                | ✅ Done                                                                                    |
| L-2  | Chat client idempotency keys         | ✅ Done                                                                                    |
| L-3  | Elasticsearch event-driven indexing  | ✅ Done — `TaskCreated/Updated/DeletedSearchIndexHandler`, `MessageSentSearchIndexHandler` |
| L-4  | Task dependencies (blockers/DAG)     | ✅ Done                                                                                    |
| L-5  | Calendar timezone support            | ✅ Done                                                                                    |
| L-6  | Recurring calendar events            | ✅ Done — `RecurrenceRule` value object, EF config                                         |
| L-7  | Overdue task detection scheduled job | ✅ Done                                                                                    |
| L-8  | Bulk task operations                 | ✅ Done — `BulkAssignTask`, `BulkUpdateTaskStatus`                                         |
| L-9  | `IResourcePermissionService`         | ✅ Done                                                                                    |
| L-10 | Presence system                      | ✅ Done                                                                                    |
| L-11 | Chat read receipts                   | ✅ Done — `MarkAsReadCommand`, REST endpoint, `MessagesReadEventHandler`                   |
| L-12 | Outbox priority column               | ✅ Done — `OutboxPriority` enum + migration                                                |
| L-13 | Search alias versioning              | ✅ Done — `RebuildIndexWithAliasAsync` in `ElasticSearchIndexService`                      |
| L-14 | Search partial failure recovery      | ✅ Done — `ISearchIndexFailureStore`                                                       |

### Immediate Gaps — Fixed This Session ✅

| Gap                                                                        | Fix Applied                                                                                          |
| -------------------------------------------------------------------------- | ---------------------------------------------------------------------------------------------------- |
| `ChatHub.SenderName` broadcast used email instead of display name          | `GetSenderDisplayName()` reads `GivenName`+`FamilyName` JWT claims                                   |
| `ProcessedMessage` idempotency table never pruned                          | New `CleanupOldIdempotencyRecordsAsync` step in `RetentionCleanupOrchestrator` (30-day default)      |
| `OrganizationsDataLoader` N+1 loop                                         | Replaced with `GetOrganizationsByIdsQuery` batch handler                                             |
| `CleanupOldAuditLogsAsync` used cross-schema raw SQL via `OutboxDbContext` | Now uses `AuditLogDbContext.Set<AuditLogEntry>().ExecuteDeleteAsync()` with proper project reference |

---

## 2. Immediate Gaps — Completed

> All gaps documented here have been implemented and verified. This section is for historical reference.

### Gap 1 — ChatHub SenderName (Fixed)

**Files changed:**

- `src/Modules/Chat/Chat.API/Hubs/ChatHub.cs` — added `GetSenderDisplayName()` private helper; replaced two `Identity.Name` usages

### Gap 2 — ProcessedMessage Retention (Fixed)

**Files changed:**

- `src/WorkHub.OutboxWorker/Services/DataRetentionOptions.cs` — added `IdempotencyRetentionDays = 30`
- `src/WorkHub.OutboxWorker/Services/ICleanupService.cs` — added `CleanupOldIdempotencyRecordsAsync`
- `src/WorkHub.OutboxWorker/Services/CleanupService.cs` — implemented using `ExecuteDeleteAsync` on `ProcessedMessage`
- `src/WorkHub.OutboxWorker/Services/RetentionCleanupOrchestrator.cs` — added step 6

### Gap 3 — OrganizationsDataLoader N+1 (Fixed)

**Files changed/created:**

- `src/Modules/Organization/Organization.Domain/Repositories/IOrganizationRepository.cs` — added `GetByIdsAsync`
- `src/Modules/Organization/Organization.Infrastructure/Repositories/OrganizationRepository.cs` — implemented
- `src/Modules/Organization/Organization.Application/Queries/GetOrganizationsByIds/GetOrganizationsByIdsQuery.cs` — NEW
- `src/Modules/Organization/Organization.Application/Queries/GetOrganizationsByIds/GetOrganizationsByIdsQueryHandler.cs` — NEW
- `src/WebApi/GraphQL/DataLoaders/OrganizationsDataLoader.cs` — replaced loop with single batch call

### Gap 4 — AuditLog Cross-Schema Access (Fixed)

**Files changed:**

- `src/WorkHub.OutboxWorker/WorkHub.OutboxWorker.csproj` — added `AuditLog.Infrastructure` project reference
- `src/WorkHub.OutboxWorker/Program.cs` — registered `AuditLogDbContext` with retry-on-failure
- `src/WorkHub.OutboxWorker/Services/CleanupService.cs` — injected `AuditLogDbContext`, replaced raw SQL with `_auditLogContext.Set<AuditLogEntry>().ExecuteDeleteAsync()`

---

## 3. Advanced Features Roadmap

### Priority Tiers

| Tier | Label                                 | Rationale                                                                                               |
| ---- | ------------------------------------- | ------------------------------------------------------------------------------------------------------- |
| P1   | Must-have for competitive product     | Voice/Video (F1), 2FA (F2)                                                                              |
| P2   | High business value, independent      | Presence (F3), Leave (F4), Dashboard (F5)                                                               |
| P3   | Integration & extensibility           | Webhooks (F6), API Keys (F7), Push (F9)                                                                 |
| P4   | Analytics & intelligence              | Org analytics (F10), Task templates (F8)                                                                |
| P4   | Competitive edge                      | Meeting AI (F11), Focus Mode (F12), Async Video Basic (F14), Capacity Planning (F15), Rule Engine (F16) |
| P5   | Market-ready / competitive moat       | AI Brain (F17), Wiki/Docs (F18), Onboarding (F19), Time Tracking (F20), Client Portal (F21), OKR (F22)  |
| P6   | Growth engine                         | Migration Importer (F23), Marketplace (F24), Freemium mechanics (F25)                                   |
| P7   | 2026 differentiators                  | Async Video Full (F26), AI Automation (F27), Meeting Intelligence (F28)                                 |
| P3   | Cost-elimination baseline             | Internal Email (F29) — replaces Outlook/Gmail for internal communication                                |
| P4   | Enterprise integrations (conditional) | Gmail Integration (F30), Outlook/M365 Integration (F31) — only if external mail demand exists           |

### Recommended Execution Order

```text
Wave 1 — Foundation
  F2 (2FA)  →  F1 (Voice/Video)  →  F3 (Presence)  →  F4 (Leave)  →  F5 (Dashboard)
       ↓
  F7 (API Keys)  →  F6 (Webhooks)  →  F9 (Push)  →  F8 (Templates)  →  F10 (Analytics)

Wave 2 — Competitive Edge
  F11 (Meeting AI)  →  F12 (Focus Mode)  →  F14 (Async Video Basic)
       ↓
  F15 (Capacity Planning)  →  F16 (Rule Engine)

Wave 3 — Competitive Moat
  F18 (Wiki/Docs)  →  F17 (AI Brain)*  →  F22 (OKR)  →  F19 (Onboarding)
       ↓
  F20 (Time Tracking)  →  F21 (Client Portal)

Wave 4 — Growth Engine
  F23 (Migration Importer)  →  F25 (Freemium)  →  F24 (Marketplace)

Wave 5 — 2026 Differentiators
  F26 (Async Video Full)**  →  F28 (Meeting Intelligence)*  →  F27 (AI Automation)***

Wave 6 — Unified Inbox & External Mail (conditional on business decision)
  F29 (Internal Email)  →  F30 (Gmail Integration)****  →  F31 (Outlook/M365)****
```

> `*` F17 (AI Brain) requires F18 (Wiki) content to be indexed. F28 (Meeting Intelligence) requires F1 (Voice/Video) call infrastructure.
> `**` F26 extends F14 — implement F14 first.
> `***` F27 extends F16 — implement F16 first.
> `****` F30 and F31 are **conditional** on a business decision. F29 (Internal Mail) is self-contained and can ship independently. F30 and F31 both depend on F29's `ExternalMailAccount` entity and `MailDbContext`.

**Rationale:**

- F2 (2FA) first — security prerequisite, self-contained in Auth module, unblocks enterprise sales
- F1 (Voice/Video) second — most structurally impactful (new module + SignalR hub + domain aggregate)
- F3–F5 are independent of each other and can be parallelised once F1/F2 land
- F7 (API Keys) must precede F6 (Webhooks) — machine-to-machine auth is required for webhook consumers
- F11 (Meeting AI) is a natural follow-on after F10 (Analytics) — same module extended
- F14 (Async Video Basic) must precede F26 (Async Video Full) — shares `VideoAttachment` entity
- F16 (Rule Engine) must precede F27 (AI Automation) — F27 is an enhancement layer on the same module
- F18 (Wiki) must precede F17 (AI Brain) — Wiki content is one of the primary knowledge sources
- F23 (Migration) is a standalone growth tool that can be developed in parallel with Wave 3
- F28 (Meeting Intelligence) depends on F1 (Voice/Video) for audio stream access
- F29 (Internal Mail) can be scheduled any time after Wave 1 — it has no prerequisite features; the new `Mail` module is fully independent
- F30 must precede F31 — F31 reuses the `ExternalMailAccount` entity and table introduced in F30; no additional migration is needed for F31

### Module Strategy — When to Create New Module vs Extend Existing

This plan follows a strict decision rule to avoid over-splitting and accidental coupling.

**Create a new module only when all conditions are true:**

1. The feature has a clear bounded context with its own ubiquitous language and lifecycle.
2. The feature needs independent data ownership (separate schema/DbContext) and has aggregate roots that do not belong naturally to an existing module.
3. The feature has at least one independent use case path (commands/queries) that can evolve without changing another module's domain model every sprint.

**Extend an existing module when one or more conditions are true:**

1. The new behavior is a direct extension of existing aggregates/entities in that module.
2. Data ownership is naturally inside an existing schema and does not require separate transaction boundaries.
3. The feature can be implemented by adding vertical slices without introducing cross-module domain references.

**Applied to this roadmap:**

- New modules: F1 (`RealTimeCommunication`), F4 (`LeaveManagement`), F6 (`Webhooks`), F16 (`Automation`), F17 (`KnowledgeGraph`), F18 (`Wiki`), F20 (`TimeTracking`), F21 (`ClientPortal`), F22 (`Goals`), F23 (`DataImport`), F29 (`Mail`)
- Extend existing modules: F2, F3, F5, F7, F8, F9, F10, F11, F12, F14, F15, F19, F24, F25, F26, F27, F28, F30, F31

**Hard guardrails:**

- Never split an existing module only for technical preference.
- Never create a "shared domain" module that centralizes business rules from multiple bounded contexts.
- Cross-module interactions must stay via outbox integration events or SharedKernel interfaces.

### AI Strategy — Integrated First, Proprietary AI as Long-Term Path

The roadmap now explicitly uses a two-track AI strategy.

#### Track A – 2026 Delivery: Integrated AI Providers

- Use external models (OpenAI/Azure OpenAI and speech/transcription providers) for F11/F17/F19/F26/F27/F28.
- Keep AI usage behind internal interfaces (`IMeetingAiService`, `IKnowledgeSearchService`, `IMeetingIntelligenceService`, etc.) so providers are swappable.
- Store prompts, model names, temperatures, and safety settings in configuration and version them.

#### Track B – Long-Term: WorkHub Proprietary AI

- Goal: Own a WorkHub-specific assistant tuned to organization workflows and terminology.
- Practical path: start with RAG + domain adapters, then domain-specific fine-tuning, then optional self-hosted model serving for selected workloads.
- Data sources for tuning/evaluation: tasks, meetings, wiki pages, chat summaries, automation outcomes, user feedback signals (accepted vs rejected AI suggestions).

#### Governance for both tracks

- Do not train on customer data without explicit tenant-level opt-in.
- Isolate tenant data in embedding/index pipelines.
- Add offline evaluation sets per AI feature before model/provider changes.
- Keep a fallback behavior per feature (manual mode) when AI provider is unavailable.

### Feature Delivery Breakdown (Mandatory for Each Feature)

Every feature in this plan should be executed using the same implementation checklist. This is the required decomposition level before coding starts.

1. **Scope and boundaries:**
   - Define in-scope/out-of-scope.
   - Decide module placement (new module or extension) using the module strategy above.

2. **Domain design:**
   - Identify aggregate roots, entities, value objects, invariants, and domain events.

3. **Application slices:**
   - List commands, queries, validators, handlers, DTOs, and integration service contracts.

4. **Infrastructure:**
   - Define DbContext/schema/migration, repository/read-store changes, external provider adapters.

5. **API contracts:**
   - Define REST/GraphQL/SignalR endpoints, auth/permissions, idempotency requirements.

6. **Background and integration flows:**
   - Define scheduled jobs, outbox handlers, retry behavior, and idempotency keys.

7. **Observability and security:**
   - Add logs, metrics, correlation IDs, rate limits, and sensitive data protections.

8. **Validation and rollout:**
   - Build + targeted tests + integration tests.
   - Feature flag strategy, migration rollout, rollback notes.

**Minimum implementation artifact before development:**

- One short execution checklist per feature (8 items above) added under that feature section.
- Estimated file list and migration impact.
- Explicit dependency note (which feature/module must land first).

---

## 4. Feature F1 — Voice/Video Calls (WebRTC Signaling)

### F1 — Overview

New bounded context `RealTimeCommunication`. The server only relays WebRTC signaling messages (offer, answer, ICE candidates) between participants — no media passes through the backend. `CallSession` aggregate owns call state and lifecycle.

### F1 — New Module Structure

```text
src/Modules/RealTimeCommunication/
  RealTimeCommunication.API/
  RealTimeCommunication.Application/
  RealTimeCommunication.Domain/
  RealTimeCommunication.Infrastructure/
```

### F1 — Domain Layer

**File:** `src/Modules/RealTimeCommunication/RealTimeCommunication.Domain/Aggregates/CallSession.cs`

```csharp
CallSession (aggregate root)
  Fields:
    CallSessionId Id
    Guid InitiatorId
    Guid OrganizationId
    Guid? RoomId          // optional — tied to chat room or standalone
    CallSessionType Type  // OneOnOne | Group
    CallStatus Status     // Ringing | Active | Ended | Missed
    DateTime StartedAt
    DateTime? EndedAt
    IReadOnlyCollection<CallParticipant> Participants
    int MaxParticipants   // 2 for OneOnOne, up to 50 for Group

  Methods:
    static Result<CallSession> Create(initiatorId, type, organizationId, roomId?)
    Result Join(userId, utcNow)
    Result Leave(userId, utcNow)
    Result End(requestingUserId, utcNow)
    Result Decline(userId, utcNow)     // for ringing calls
```

**File:** `src/Modules/RealTimeCommunication/RealTimeCommunication.Domain/Entities/CallParticipant.cs`

```csharp
CallParticipant
  Fields:
    Guid UserId
    CallParticipantStatus Status  // Invited | Joined | Left | Declined
    DateTime JoinedAt?
    DateTime LeftAt?
```

**File:** `src/Modules/RealTimeCommunication/RealTimeCommunication.Domain/Events/`

```csharp
CallSessionStartedDomainEvent(CallSessionId, InitiatorId, OrganizationId)
CallSessionEndedDomainEvent(CallSessionId, Duration)
CallParticipantJoinedDomainEvent(CallSessionId, UserId)
CallParticipantLeftDomainEvent(CallSessionId, UserId)
```

**File:** `src/Modules/RealTimeCommunication/RealTimeCommunication.Domain/Repositories/ICallSessionRepository.cs`

```csharp
Task<CallSession?> GetByIdAsync(CallSessionId id, CancellationToken ct = default);
Task<CallSession?> GetActiveByRoomIdAsync(Guid roomId, CancellationToken ct = default);
Task AddAsync(CallSession session, CancellationToken ct = default);
Task UpdateAsync(CallSession session, CancellationToken ct = default);
```

### F1 — Application Layer

**Commands:**

| File                                                | Purpose                                                                                |
| --------------------------------------------------- | -------------------------------------------------------------------------------------- |
| `Commands/StartCall/StartCallCommand.cs`            | `record StartCallCommand(Guid? RoomId, CallSessionType Type) : ICommand<Result<Guid>>` |
| `Commands/StartCall/StartCallCommandHandler.cs`     | Creates `CallSession`, saves, raises `CallSessionStartedDomainEvent`                   |
| `Commands/StartCall/StartCallCommandValidator.cs`   | Validates type enum, room membership if RoomId provided                                |
| `Commands/JoinCall/JoinCallCommand.cs`              | `record JoinCallCommand(Guid CallSessionId) : ICommand<Result>`                        |
| `Commands/JoinCall/JoinCallCommandHandler.cs`       | Loads session, calls `session.Join(userId)`, saves                                     |
| `Commands/LeaveCall/LeaveCallCommand.cs`            | `record LeaveCallCommand(Guid CallSessionId) : ICommand<Result>`                       |
| `Commands/LeaveCall/LeaveCallCommandHandler.cs`     | Loads session, calls `session.Leave(userId)`, ends call if last participant            |
| `Commands/EndCall/EndCallCommand.cs`                | `record EndCallCommand(Guid CallSessionId) : ICommand<Result>`                         |
| `Commands/EndCall/EndCallCommandHandler.cs`         | Only initiator or admin can end; calls `session.End(userId)`                           |
| `Commands/DeclineCall/DeclineCallCommand.cs`        | `record DeclineCallCommand(Guid CallSessionId) : ICommand<Result>`                     |
| `Commands/DeclineCall/DeclineCallCommandHandler.cs` | Calls `session.Decline(userId)`                                                        |

**Queries:**

| File                                                 | Purpose                                                                                                                            |
| ---------------------------------------------------- | ---------------------------------------------------------------------------------------------------------------------------------- |
| `Queries/GetActiveCall/GetActiveCallQuery.cs`        | `record GetActiveCallQuery(Guid? RoomId) : IQuery<Result<CallSessionDto?>>`                                                        |
| `Queries/GetActiveCall/GetActiveCallQueryHandler.cs` | Returns active session for room or current user                                                                                    |
| `Queries/GetCallHistory/GetCallHistoryQuery.cs`      | `record GetCallHistoryQuery(PaginationRequest) : IQuery<Result<PagedList<CallSessionDto>>>`                                        |
| `DTOs/CallSessionDto.cs`                             | `record CallSessionDto(Guid Id, CallStatus Status, DateTime StartedAt, TimeSpan? Duration, List<CallParticipantDto> Participants)` |

### F1 — Infrastructure Layer

**Files:**

- `src/Modules/RealTimeCommunication/RealTimeCommunication.Infrastructure/EF/RtcDbContext.cs` — schema `"rtc"`, `DbSet<CallSession>`
- `src/Modules/RealTimeCommunication/RealTimeCommunication.Infrastructure/Configurations/CallSessionConfiguration.cs` — table `CallSessions`, owned `CallParticipant` collection as separate table `CallParticipants`
- `src/Modules/RealTimeCommunication/RealTimeCommunication.Infrastructure/Repositories/CallSessionRepository.cs`
- `src/Modules/RealTimeCommunication/RealTimeCommunication.Infrastructure/Migrations/` — EF migration

### F1 — API Layer

**REST Controller:** `src/Modules/RealTimeCommunication/RealTimeCommunication.API/Controllers/CallsController.cs`

```text
POST   /api/v1/rtc/calls              → StartCallCommand
GET    /api/v1/rtc/calls/active       → GetActiveCallQuery
POST   /api/v1/rtc/calls/{id}/join    → JoinCallCommand
POST   /api/v1/rtc/calls/{id}/leave   → LeaveCallCommand
POST   /api/v1/rtc/calls/{id}/end     → EndCallCommand
POST   /api/v1/rtc/calls/{id}/decline → DeclineCallCommand
GET    /api/v1/rtc/calls/history      → GetCallHistoryQuery
```

**SignalR Hub:** `src/Modules/RealTimeCommunication/RealTimeCommunication.API/Hubs/RtcHub.cs`

```csharp
[Authorize]
public sealed class RtcHub : Hub
{
    // Client → Server: relay WebRTC signaling
    Task SendOffer(string targetUserId, string sdpOffer);
    Task SendAnswer(string targetUserId, string sdpAnswer);
    Task SendIceCandidate(string targetUserId, string candidate);

    // Server → Client events (via IHubContext from handlers):
    //   "IncomingCall"   → { callSessionId, initiatorId, initiatorName, type }
    //   "CallAccepted"   → { callSessionId, userId }
    //   "CallDeclined"   → { callSessionId, userId }
    //   "CallEnded"      → { callSessionId }
    //   "ParticipantJoined" → { callSessionId, userId }
    //   "ParticipantLeft"   → { callSessionId, userId }
    //   "ReceiveOffer"   → { fromUserId, sdpOffer }
    //   "ReceiveAnswer"  → { fromUserId, sdpAnswer }
    //   "ReceiveIceCandidate" → { fromUserId, candidate }
}
```

**Module wiring:** `src/Modules/RealTimeCommunication/RealTimeCommunication.API/RtcModule.cs`

```csharp
// Registers: DbContext, Repository, CQRS handlers, maps hub at /hubs/rtc
```

**Event handlers in API layer:**

| File                                        | Event                           | Action                                                                               |
| ------------------------------------------- | ------------------------------- | ------------------------------------------------------------------------------------ |
| `EventHandlers/CallStartedNotifyHandler.cs` | `CallSessionStartedDomainEvent` | Notifies all invited participants via `IHubContext<RtcHub>` — sends `"IncomingCall"` |
| `EventHandlers/CallEndedNotifyHandler.cs`   | `CallSessionEndedDomainEvent`   | Sends `"CallEnded"` to all participants still in group                               |

### WebApi Wiring

- Register `RtcModule` in `src/WebApi/Extensions/ModuleExtensions.cs`
- Map `RtcHub` in `src/WebApi/Program.cs`: `app.MapHub<RtcHub>("/hubs/rtc")`
- Add `HubRateLimitingFilter` to `RtcHub` — max 20 signaling messages/second per connection
- Add `RtcModule` project reference to `WebApi.csproj`

### F1 — Migration

```powershell
.\tools\add-migration.ps1 -Module RealTimeCommunication -Name "AddCallSessionTables"
```

### F1 — Delivery Breakdown

1. **Scope:** New `RealTimeCommunication` module. In-scope: call session lifecycle (create, join, leave, end, decline), WebRTC signaling relay, call history. Out-of-scope: TURN/STUN server provisioning, media recording, PSTN gateway.
2. **Domain:** `CallSession` aggregate root with `CallParticipant` owned collection, `CallSessionType`/`CallStatus`/`CallParticipantStatus` enums, 4 domain events (`CallSessionStarted`, `CallSessionEnded`, `ParticipantJoined`, `ParticipantLeft`).
3. **Application slices:** 5 commands (StartCall, JoinCall, LeaveCall, EndCall, DeclineCall), 2 queries (GetActiveCall, GetCallHistory), `CallSessionDto`/`CallParticipantDto` DTOs.
4. **Infrastructure:** `RtcDbContext` schema `rtc`, `CallSessionConfiguration` (owned `CallParticipants` as separate table), `CallSessionRepository`. EF migration `AddCallSessionTables`.
5. **API contracts:** 7 REST endpoints on `CallsController`, `RtcHub` SignalR hub at `/hubs/rtc`. JWT auth on all surfaces. `HubRateLimitingFilter` max 20 signaling messages/sec per connection.
6. **Background & integration:** `CallStartedNotifyHandler` → sends `IncomingCall` to invited participants via `IHubContext<RtcHub>`; `CallEndedNotifyHandler` → broadcasts `CallEnded`. Both are domain event handlers in the API layer.
7. **Observability & security:** Structured log on call start/end with `CallSessionId` and `DurationSeconds`. Never log participant `UserId` arrays at INFO level. All hub methods require JWT. Rate-limit hub.
8. **Rollout:** `add-migration.ps1 -Module RealTimeCommunication -Name AddCallSessionTables`. Feature flag `rtc.calls.enabled`. Register `RtcModule` in `ModuleExtensions.cs`. Smoke tests: `POST /api/v1/rtc/calls` → 201, `GET /api/v1/rtc/calls/active` → 200.

---

## 5. Feature F2 — Two-Factor Authentication (2FA/TOTP)

### 2FA/TOTP Overview

TOTP-based 2FA entirely within the `Auth` module. No new module. Uses RFC 6238 time-based OTP. Backup codes provide account recovery. Org admins can mandate 2FA for all members.

### Domain Changes

**File:** `src/Modules/Auth/Auth.Domain/Entities/UserMfaSettings.cs` (new owned entity on `UserAuth`)

```csharp
UserMfaSettings
  bool IsEnabled
  string? TotpSecretEncrypted   // AES-256, key from secrets
  DateTime? EnabledAt
  IReadOnlyList<string> BackupCodeHashes  // 8 × SHA-256 hashed single-use codes
```

**Changes to** `src/Modules/Auth/Auth.Domain/Aggregates/UserAuth.cs`:

```csharp
// New methods:
Result EnableMfa(string totpSecret, IReadOnlyList<string> backupCodeHashes, DateTime utcNow)
Result DisableMfa(DateTime utcNow)
Result<bool> VerifyTotp(string code, DateTime utcNow)         // validates TOTP window
Result<bool> UseBackupCode(string code, DateTime utcNow)      // single-use, hashed lookup
Result RegenerateBackupCodes(IReadOnlyList<string> newHashes, DateTime utcNow)
bool IsMfaRequired => MfaSettings.IsEnabled
```

**New Domain Events:**

- `MfaEnabledDomainEvent(UserId)`
- `MfaDisabledDomainEvent(UserId)`

### F2 — Application Layer

**Commands:**

| File                                                                    | Purpose                                                                                          |
| ----------------------------------------------------------------------- | ------------------------------------------------------------------------------------------------ |
| `Commands/EnableMfa/EnableMfaCommand.cs`                                | Returns TOTP secret and QR code provisioning URI to show user once                               |
| `Commands/EnableMfa/EnableMfaCommandHandler.cs`                         | Generates TOTP secret via `ITotpService`, hashes 8 backup codes, calls `userAuth.EnableMfa(...)` |
| `Commands/VerifyMfaEnrollment/VerifyMfaEnrollmentCommand.cs`            | User submits first TOTP code to confirm device is configured                                     |
| `Commands/VerifyMfaEnrollment/VerifyMfaEnrollmentCommandHandler.cs`     | Validates code, marks enrollment verified                                                        |
| `Commands/DisableMfa/DisableMfaCommand.cs`                              | Requires current TOTP or backup code                                                             |
| `Commands/DisableMfa/DisableMfaCommandHandler.cs`                       | Calls `userAuth.DisableMfa()`                                                                    |
| `Commands/RegenerateBackupCodes/RegenerateBackupCodesCommand.cs`        | Returns new 8 plaintext backup codes (shown once)                                                |
| `Commands/RegenerateBackupCodes/RegenerateBackupCodesCommandHandler.cs` | Generates new codes, stores hashes                                                               |

**Login flow change** in `Commands/Login/LoginCommandHandler.cs`:

```text
1. Validate credentials (existing)
2. If MFA enabled → return Result with MfaRequired = true + short-lived MFA challenge token
3. Client submits TOTP via VerifyMfaLoginCommand
4. On success → issue full JWT + refresh token (existing flow)
```

New command: `Commands/VerifyMfaLogin/VerifyMfaLoginCommand.cs` — takes challenge token + TOTP code, returns full auth tokens.

**Services:**

`src/Modules/Auth/Auth.Application/Services/ITotpService.cs`

```csharp
string GenerateSecret();
string GetProvisioningUri(string secret, string email, string issuer);
bool ValidateCode(string secret, string code, DateTime utcNow);
IReadOnlyList<string> GenerateBackupCodes(int count = 8);
```

**DTOs:**

- `MfaSetupDto(string TotpSecret, string ProvisioningUri, IReadOnlyList<string> BackupCodes)` — returned once during setup
- `MfaChallengeDto(string ChallengeToken, DateTime ExpiresAt)` — returned from login when MFA required

### F2 — Infrastructure Layer

- `src/Modules/Auth/Auth.Infrastructure/Services/TotpService.cs` — implements `ITotpService` using `OtpNet` NuGet package
- EF config update for `UserMfaSettings` owned entity on `auth.UserAuths` table — add columns: `MfaEnabled`, `TotpSecretEncrypted`, `MfaEnabledAt`, plus separate table `auth.MfaBackupCodes`

```powershell
.\tools\add-migration.ps1 -Module Auth -Name "AddMfaSettings"
```

### F2 — API Layer

**Controller additions** in `src/Modules/Auth/Auth.API/Controllers/AuthController.cs`:

```text
POST /api/v1/auth/mfa/setup           → EnableMfaCommand        → MfaSetupDto (secret + QR URI + backup codes)
POST /api/v1/auth/mfa/verify-setup    → VerifyMfaEnrollmentCommand
DELETE /api/v1/auth/mfa               → DisableMfaCommand
POST /api/v1/auth/mfa/backup-codes    → RegenerateBackupCodesCommand
POST /api/v1/auth/mfa/verify-login    → VerifyMfaLoginCommand    → AuthTokenDto
```

**Security notes:**

- TOTP secret stored AES-256 encrypted at rest — key from `IDataProtectionProvider`
- Backup codes hashed with SHA-256 — plaintext shown only once
- MFA challenge tokens are short-lived (5 minutes), single-use, stored in Redis
- Rate-limit TOTP verification: max 5 attempts per 15 minutes per user

### F2 — Delivery Breakdown

1. **Scope:** TOTP-based 2FA entirely within `Auth` module. In-scope: device setup, first-code enrollment verification, login challenge flow, backup codes (8 × SHA-256), disable MFA, org-mandate enforcement. Out-of-scope: FIDO2/WebAuthn, SMS OTP, hardware tokens.
2. **Domain:** `UserMfaSettings` owned entity on `UserAuth` with methods `EnableMfa`, `DisableMfa`, `VerifyTotp`, `UseBackupCode`, `RegenerateBackupCodes`. Domain events `MfaEnabledDomainEvent`, `MfaDisabledDomainEvent`.
3. **Application slices:** 5 commands (EnableMfa, VerifyMfaEnrollment, DisableMfa, RegenerateBackupCodes, VerifyMfaLogin), `ITotpService` interface, `MfaSetupDto`, `MfaChallengeDto`. Modify `LoginCommandHandler` to emit challenge when `IsMfaRequired`.
4. **Infrastructure:** `TotpService` using `OtpNet` NuGet; TOTP secret encrypted AES-256 via `IDataProtectionProvider`; backup codes SHA-256 hashed; MFA challenge tokens stored in Redis with 5-min TTL (single-use). EF adds `auth.MfaBackupCodes` table and columns to `auth.UserAuths`.
5. **API contracts:** 5 new endpoints on `AuthController` (`/mfa/setup`, `/mfa/verify-setup`, `/mfa` DELETE, `/mfa/backup-codes`, `/mfa/verify-login`). Login flow returns `MfaChallengeDto` when MFA required — client must follow up with `/mfa/verify-login`.
6. **Background & integration:** None. Redis TTL on challenge tokens handles cleanup automatically.
7. **Observability & security:** Rate-limit `/mfa/verify-login` and `/mfa/verify-setup` to 5 attempts per 15 min per user. Never log TOTP secrets, backup codes, or plaintext challenge tokens. Audit log `MfaEnabled`/`MfaDisabled` events.
8. **Rollout:** `add-migration.ps1 -Module Auth -Name AddMfaSettings`. Feature flag `auth.mfa.totp.enabled`. Smoke tests: full setup→enroll→login flow end-to-end.

---

## 6. Feature F3 — Presence Enhancements

### F3 — Overview

Extends existing `IUserPresenceService` and `IConnectionTracker`. No new module. Adds manual status setting, automatic `InMeeting` status from calendar, and away-after-idle detection.

### New Status Values

Extend `UserStatus` enum (in `SharedKernel` or `Infrastructure`):

```text
Online | Away | Busy | DoNotDisturb | InMeeting | Offline
```

### Application Changes

**New commands/queries** in `src/Modules/Users/Users.Application/`:

| File                                                            | Purpose                                                                                                                  |
| --------------------------------------------------------------- | ------------------------------------------------------------------------------------------------------------------------ |
| `Commands/SetPresenceStatus/SetPresenceStatusCommand.cs`        | `record SetPresenceStatusCommand(UserStatus Status, string? StatusMessage, DateTime? ClearAt) : ICommand<Result>`        |
| `Commands/SetPresenceStatus/SetPresenceStatusCommandHandler.cs` | Writes to Redis via `IUserPresenceService.SetStatusAsync(userId, status, message, clearAt)`                              |
| `Queries/GetUsersPresence/GetUsersPresenceQuery.cs`             | `record GetUsersPresenceQuery(IReadOnlyList<Guid> UserIds) : IQuery<Result<List<UserPresenceDto>>>`                      |
| `Queries/GetUsersPresence/GetUsersPresenceQueryHandler.cs`      | Batch loads presence from Redis                                                                                          |
| `DTOs/UserPresenceDto.cs`                                       | `record UserPresenceDto(Guid UserId, UserStatus Status, string? StatusMessage, DateTime? LastSeenAt, DateTime? ClearAt)` |

### F3 — Infrastructure Changes

**Extend** `src/Infrastructure/Presence/RedisPresenceService.cs`:

```csharp
// New methods on IUserPresenceService:
Task SetStatusAsync(Guid userId, UserStatus status, string? message, DateTime? clearAt, CancellationToken ct);
Task<UserPresenceDto> GetStatusAsync(Guid userId, CancellationToken ct);
Task<IReadOnlyList<UserPresenceDto>> GetStatusBatchAsync(IReadOnlyList<Guid> userIds, CancellationToken ct);

// Redis key schema:
//   presence:{userId}:status   → JSON { Status, Message, ClearAt, UpdatedAt }
//   presence:{userId}:lastseen → Unix timestamp
//   presence:{userId}:idle     → set on last activity; checked by cleanup job
```

**New ScheduledJob** `src/WorkHub.OutboxWorker/Handlers/PresenceIdleDetectionHandler.cs`:

```text
Implements IScheduledJobHandler
Schedule: every 2 minutes
Logic: scan Redis keys with idle timestamp older than 10 minutes → set status to Away
```

**Integration with Calendar** — `src/Modules/Calendar/Calendar.Application/Events/CalendarEventStartedHandler.cs` (new):

```text
Listens for CalendarEventStartedIntegrationEvent (dispatched via outbox)
Sets attendee presence to InMeeting for event duration via IUserPresenceService
On CalendarEventEndedIntegrationEvent → revert to previous status or Online
```

### F3 — API Layer

**Add to** `src/Modules/Users/Users.API/Controllers/UsersController.cs`:

```text
PUT  /api/v1/users/me/presence      → SetPresenceStatusCommand
GET  /api/v1/users/presence         → GetUsersPresenceQuery (query param: ?userIds=...)
```

**SignalR broadcast** — when status changes, `IRealtimeEventPublisher.PublishAsync("presence.changed", { userId, status })` notifies connected clients watching that user's presence.

### F3 — Delivery Breakdown

1. **Scope:** Extends existing `IUserPresenceService` and `IConnectionTracker`. No new module. In-scope: manual status + optional message + clear-at time, `InMeeting` auto-status from Calendar, away-after-idle detection. Out-of-scope: custom emoji status, Slack-style status expiry UI.
2. **Domain:** No new aggregates. Extend `UserStatus` enum with `Away | Busy | DoNotDisturb | InMeeting`. Status is stored in Redis only — no DB entity.
3. **Application slices:** `SetPresenceStatusCommand` + handler, `GetUsersPresenceQuery` + handler (batch load), `UserPresenceDto`. `IFocusModeService` interface in `SharedKernel`.
4. **Infrastructure:** Extend `RedisPresenceService` — `SetStatusAsync` (hash-set per user), `GetStatusBatchAsync` (Redis pipeline). New `PresenceIdleDetectionHandler` `IScheduledJobHandler` every 2 min.
5. **API contracts:** `PUT /api/v1/users/me/presence`, `GET /api/v1/users/presence?userIds=...`. JWT auth required. Rate-limit status updates to prevent status-spam.
6. **Background & integration:** `PresenceIdleDetectionHandler` (every 2 min, sets `Away` for users idle > 10 min). `CalendarEventStartedHandler` integration event handler → sets `InMeeting` for attendees for event duration via `IUserPresenceService`.
7. **Observability & security:** Presence data is ephemeral (Redis only) — never logs PII in presence keys. Log status transitions at DEBUG. No sensitive data stored.
8. **Rollout:** No DB migration required (Redis-only). Feature flag `presence.manual_status.enabled`. Smoke tests: `PUT /api/v1/users/me/presence` → 204, `GET /api/v1/users/presence?userIds={id}` → 200.

---

## 7. Feature F4 — Leave Management

### F4 — Overview

New module `LeaveManagement`. Covers leave request submission, manager approval/rejection, leave balance tracking, and automatic out-of-office calendar event creation on approval.

### F4 — New Module Structure

```text
src/Modules/LeaveManagement/
  LeaveManagement.API/
  LeaveManagement.Application/
  LeaveManagement.Domain/
  LeaveManagement.Infrastructure/
```

### F4 — Domain Layer

**File:** `src/Modules/LeaveManagement/LeaveManagement.Domain/Aggregates/LeaveRequest.cs`

```csharp
LeaveRequest (aggregate root)
  LeaveRequestId Id
  Guid EmployeeId
  Guid OrganizationId
  LeaveType Type              // Annual | Sick | Unpaid | Compassionate | Maternity | Paternity
  DateOnly StartDate
  DateOnly EndDate
  string? Reason
  LeaveRequestStatus Status   // Pending | Approved | Rejected | Cancelled
  Guid? ApproverId
  string? ApproverNote
  DateTime SubmittedAt
  DateTime? DecidedAt

  Methods:
    static Result<LeaveRequest> Create(employeeId, orgId, type, startDate, endDate, reason?, utcNow)
    Result Approve(approverId, note?, utcNow)
    Result Reject(approverId, note, utcNow)
    Result Cancel(requestingUserId, utcNow)
```

**File:** `src/Modules/LeaveManagement/LeaveManagement.Domain/Entities/LeaveBalance.cs`

```csharp
LeaveBalance
  Guid EmployeeId
  Guid OrganizationId
  int Year
  LeaveType Type
  decimal Allocated    // days
  decimal Used         // days (updated on approval)
  decimal Pending      // days (updated on submission, reversed on rejection)
  decimal Available => Allocated - Used - Pending
```

**Domain Events:**

- `LeaveRequestSubmittedDomainEvent(LeaveRequestId, EmployeeId, OrganizationId, StartDate, EndDate)`
- `LeaveRequestApprovedDomainEvent(LeaveRequestId, EmployeeId, ApproverId, StartDate, EndDate)`
- `LeaveRequestRejectedDomainEvent(LeaveRequestId, EmployeeId, ApproverId)`
- `LeaveRequestCancelledDomainEvent(LeaveRequestId, EmployeeId)`

### F4 — Application Layer

**Commands:**

| File                                                                | Purpose                                                                                                                           |
| ------------------------------------------------------------------- | --------------------------------------------------------------------------------------------------------------------------------- |
| `Commands/SubmitLeaveRequest/SubmitLeaveRequestCommand.cs`          | `record SubmitLeaveRequestCommand(LeaveType Type, DateOnly StartDate, DateOnly EndDate, string? Reason) : ICommand<Result<Guid>>` |
| `Commands/SubmitLeaveRequest/SubmitLeaveRequestCommandHandler.cs`   | Validates balance, creates aggregate, saves                                                                                       |
| `Commands/SubmitLeaveRequest/SubmitLeaveRequestCommandValidator.cs` | StartDate < EndDate, not in the past, max 30 days per request                                                                     |
| `Commands/ApproveLeaveRequest/ApproveLeaveRequestCommand.cs`        | `record ApproveLeaveRequestCommand(Guid LeaveRequestId, string? Note) : ICommand<Result>`                                         |
| `Commands/ApproveLeaveRequest/ApproveLeaveRequestCommandHandler.cs` | Calls `request.Approve(...)`, updates balance                                                                                     |
| `Commands/RejectLeaveRequest/RejectLeaveRequestCommand.cs`          | Requires rejection note                                                                                                           |
| `Commands/RejectLeaveRequest/RejectLeaveRequestCommandHandler.cs`   | Calls `request.Reject(...)`, reverses pending balance                                                                             |
| `Commands/CancelLeaveRequest/CancelLeaveRequestCommand.cs`          | Employee can cancel pending requests                                                                                              |
| `Commands/CancelLeaveRequest/CancelLeaveRequestCommandHandler.cs`   | Validates requester is owner or admin                                                                                             |

**Queries:**

| File                                                       | Purpose                                                                          |
| ---------------------------------------------------------- | -------------------------------------------------------------------------------- |
| `Queries/GetLeaveRequests/GetLeaveRequestsQuery.cs`        | Paginated list with filters (status, year, employeeId)                           |
| `Queries/GetLeaveRequests/GetLeaveRequestsQueryHandler.cs` | Uses `ILeaveReadStore`                                                           |
| `Queries/GetLeaveBalance/GetLeaveBalanceQuery.cs`          | `record GetLeaveBalanceQuery(int? Year) : IQuery<Result<List<LeaveBalanceDto>>>` |
| `Queries/GetLeaveBalance/GetLeaveBalanceQueryHandler.cs`   | Loads balances for current user by year                                          |

**Integration Event Handlers:**

`src/Modules/Calendar/Calendar.Application/Events/LeaveRequestApprovedCalendarHandler.cs`

- Listens for `LeaveRequestApprovedDomainEvent` (via outbox)
- Creates an all-day calendar event of type `OutOfOffice` for the employee covering `StartDate` to `EndDate`
- Uses `ICreateCalendarEventService` (SharedKernel integration service)

`src/Modules/Notifications/Notifications.Application/Events/LeaveRequestDecidedNotificationHandler.cs`

- Listens for `LeaveRequestApprovedDomainEvent` and `LeaveRequestRejectedDomainEvent`
- Sends in-app notification to employee

### F4 — Infrastructure Layer

- `src/Modules/LeaveManagement/LeaveManagement.Infrastructure/EF/LeaveDbContext.cs` — schema `"leave"`, `DbSet<LeaveRequest>`, `DbSet<LeaveBalance>`
- `src/Modules/LeaveManagement/LeaveManagement.Infrastructure/Configurations/LeaveRequestConfiguration.cs`
- `src/Modules/LeaveManagement/LeaveManagement.Infrastructure/Repositories/LeaveRequestRepository.cs`
- `src/Modules/LeaveManagement/LeaveManagement.Infrastructure/ReadStores/LeaveReadStore.cs` — implements `ILeaveReadStore`
- EF migration

```powershell
.\tools\add-migration.ps1 -Module LeaveManagement -Name "AddLeaveManagementTables"
```

### F4 — API Layer

**Controller:** `src/Modules/LeaveManagement/LeaveManagement.API/Controllers/LeaveController.cs`

```text
POST   /api/v1/leave/requests              → SubmitLeaveRequestCommand
GET    /api/v1/leave/requests              → GetLeaveRequestsQuery
GET    /api/v1/leave/requests/{id}         → GetLeaveRequestByIdQuery
PUT    /api/v1/leave/requests/{id}/approve → ApproveLeaveRequestCommand
PUT    /api/v1/leave/requests/{id}/reject  → RejectLeaveRequestCommand
DELETE /api/v1/leave/requests/{id}         → CancelLeaveRequestCommand
GET    /api/v1/leave/balance               → GetLeaveBalanceQuery
```

**Module wiring:** `src/Modules/LeaveManagement/LeaveManagement.API/LeaveManagementModule.cs`

### F4 — Delivery Breakdown

1. **Scope:** New `LeaveManagement` module. In-scope: leave request submit/approve/reject/cancel, balance tracking (allocated/used/pending), OOO calendar event on approval, in-app notification to employee. Out-of-scope: payroll integration, country-specific public holiday calendars, half-day requests (MVP).
2. **Domain:** `LeaveRequest` aggregate root with `Approve/Reject/Cancel` methods; `LeaveBalance` entity; 4 domain events (`Submitted`, `Approved`, `Rejected`, `Cancelled`). `LeaveType` and `LeaveRequestStatus` enums.
3. **Application slices:** 4 commands (SubmitLeaveRequest, ApproveLeaveRequest, RejectLeaveRequest, CancelLeaveRequest), 2 queries (GetLeaveRequests paginated, GetLeaveBalance), validators with date overlap check. Cross-module: `LeaveRequestApprovedCalendarHandler`, `LeaveRequestDecidedNotificationHandler`.
4. **Infrastructure:** `LeaveDbContext` schema `leave`, `LeaveRequestConfiguration`, `LeaveRequestRepository`, `LeaveReadStore` (implements `ILeaveReadStore`).
5. **API contracts:** 7 REST endpoints on `LeaveController`. Approve/reject guards: `Permissions.LeaveApprove` (manager role). Require `Idempotency-Key` header on submit.
6. **Background & integration:** `LeaveRequestApprovedCalendarHandler` (creates `OutOfOffice` calendar event via `ICreateCalendarEventService`); `LeaveRequestDecidedNotificationHandler` (in-app push to employee). Both extend `IdempotentDomainEventHandler<T>`.
7. **Observability & security:** Audit log approve/reject with `ApproverId` and note. Protect `Reason` field — do not log in structured output. Guard cancel: only owner or admin.
8. **Rollout:** `add-migration.ps1 -Module LeaveManagement -Name AddLeaveManagementTables`. Register `LeaveManagementModule` in `ModuleExtensions.cs`. Feature flag `leave.management.enabled`. Smoke tests: submit → approve flow end-to-end.

---

## 8. Feature F5 — Personal Dashboard

### F5 — Overview

No new module. Aggregates read data from existing modules into a single `DashboardSummaryDto` in the Users module. Exposed via REST and GraphQL. All reads run in parallel using `Task.WhenAll`. No cross-domain writes.

### F5 — Application Layer

**File:** `src/Modules/Users/Users.Application/Queries/GetDashboardSummary/GetDashboardSummaryQuery.cs`

```csharp
public sealed record GetDashboardSummaryQuery() : IQuery<Result<DashboardSummaryDto>>;
```

**File:** `src/Modules/Users/Users.Application/Queries/GetDashboardSummary/GetDashboardSummaryQueryHandler.cs`

```csharp
// Uses:
//   ITasksReadStore        → overdue tasks count, tasks due today
//   IMeetingReadStore      → upcoming meetings (next 7 days)
//   INotificationReadStore → unread notifications count
//   IChatReadStore         → unread chat rooms count
//   ILeaveReadStore        → pending leave requests (once F4 exists)
//
// Pattern: all 4-5 queries run via Task.WhenAll, then merged into DashboardSummaryDto
```

**File:** `src/Modules/Users/Users.Application/Queries/GetDashboardSummary/DashboardSummaryDto.cs`

```csharp
public sealed record DashboardSummaryDto(
    int OverdueTasksCount,
    int TasksDueTodayCount,
    int UnreadNotificationsCount,
    int UnreadChatRoomsCount,
    IReadOnlyList<UpcomingMeetingDto> UpcomingMeetings,   // next 7 days, max 5
    int? PendingLeaveRequestsCount);                       // null until F4 lands
```

### F5 — API Layer

**Add to** `src/Modules/Users/Users.API/Controllers/UsersController.cs`:

```text
GET /api/v1/users/me/dashboard → GetDashboardSummaryQuery
```

### GraphQL Layer

**File:** `src/WebApi/GraphQL/Types/DashboardType.cs` — `ObjectType<DashboardSummaryDto>`

**File:** `src/WebApi/GraphQL/Queries/DashboardQuery.cs`

```csharp
public class DashboardQuery : ObjectTypeExtension<Query>
{
    protected override void Configure(IObjectTypeDescriptor<Query> descriptor)
    {
        descriptor
            .Field("myDashboard")
            .Type<DashboardType>()
            .ResolveWith<DashboardResolver>(r => r.GetDashboardAsync(default!, default!));
    }
}
```

**Note:** The dashboard query is user-specific — must NOT be cached under a shared key.  
Mark handler with `[BypassCache]` attribute or ensure `GetDashboardSummaryQuery` does not implement `ICachedQuery`.

### F5 — Delivery Breakdown

1. **Scope:** No new module. Dashboard aggregation query in `Users.Application`. In-scope: overdue task count, tasks due today, upcoming meetings (next 7 days, max 5), unread notifications count, unread chat room count, pending leave requests (once F4 is live). Out-of-scope: configurable widget layout, custom KPI metrics.
2. **Domain:** No new aggregates. Read-only cross-module aggregation.
3. **Application slices:** `GetDashboardSummaryQuery` + handler (parallel `Task.WhenAll` across 4–5 read stores), `DashboardSummaryDto`, `UpcomingMeetingDto`. Handler reads via `ITasksReadStore`, `IMeetingReadStore`, `INotificationReadStore`, `IChatReadStore`, `ILeaveReadStore`.
4. **Infrastructure:** No new tables. Reads against existing read stores of each module. All stores injected from their respective modules via DI.
5. **API contracts:** `GET /api/v1/users/me/dashboard` (REST), `myDashboard` GraphQL field via `DashboardQuery`/`DashboardResolver`. Response is user-specific — **must not** implement `ICachedQuery`.
6. **Background & integration:** None. All data fetched on demand.
7. **Observability & security:** Log slow dashboard responses (> 200 ms threshold). Authorized to current user only — no shared cache key. Each constituent store handles its own read authorization.
8. **Rollout:** No DB migration. Feature flag `dashboard.enabled`. Smoke test: `GET /api/v1/users/me/dashboard` → 200 with all fields populated.

---

## 9. Feature F6 — Outbound Webhooks

### F6 — Overview

New module `Webhooks`. Org admins subscribe to domain event types with a target URL and secret. Deliveries are signed with HMAC-SHA256 and retried via the existing outbox infrastructure.

### F6 — New Module Structure

```text
src/Modules/Webhooks/
  Webhooks.API/
  Webhooks.Application/
  Webhooks.Domain/
  Webhooks.Infrastructure/
```

### F6 — Domain Layer

**File:** `src/Modules/Webhooks/Webhooks.Domain/Aggregates/WebhookSubscription.cs`

```csharp
WebhookSubscription (aggregate root)
  WebhookSubscriptionId Id
  Guid OrganizationId
  string Url              // HTTPS required
  string SecretHash       // HMAC signing key stored SHA-256 hashed (plaintext only at creation)
  IReadOnlyList<string> EventTypes  // e.g. ["task.created", "meeting.started"]
  bool IsActive
  DateTime CreatedAt
  DateTime? UpdatedAt

  Methods:
    static Result<WebhookSubscription> Create(orgId, url, secret, eventTypes, utcNow)
    Result Deactivate()
    Result Reactivate()
    Result Update(url?, eventTypes?, utcNow)
```

**File:** `src/Modules/Webhooks/Webhooks.Domain/Entities/WebhookDelivery.cs`

```csharp
WebhookDelivery
  Guid Id
  WebhookSubscriptionId SubscriptionId
  string EventType
  string Payload           // JSON
  int AttemptCount
  DateTime LastAttemptAt?
  WebhookDeliveryStatus Status  // Pending | Delivered | Failed | Abandoned
  int? ResponseStatusCode
  string? ResponseBody
```

### F6 — Application Layer

**Commands:**

| File                                                      | Purpose                                                                                                             |
| --------------------------------------------------------- | ------------------------------------------------------------------------------------------------------------------- |
| `Commands/CreateWebhook/CreateWebhookCommand.cs`          | `record CreateWebhookCommand(string Url, string Secret, IReadOnlyList<string> EventTypes) : ICommand<Result<Guid>>` |
| `Commands/CreateWebhook/CreateWebhookCommandHandler.cs`   | Creates subscription, returns ID (secret not stored in plain)                                                       |
| `Commands/CreateWebhook/CreateWebhookCommandValidator.cs` | URL must be HTTPS, event types must be from allowed list, max 20 subscriptions per org                              |
| `Commands/DeleteWebhook/DeleteWebhookCommand.cs`          | Only creator or org admin                                                                                           |
| `Commands/UpdateWebhook/UpdateWebhookCommand.cs`          | Update URL and/or event types                                                                                       |

**Queries:**

| File                                                        | Purpose                                |
| ----------------------------------------------------------- | -------------------------------------- |
| `Queries/GetWebhooks/GetWebhooksQuery.cs`                   | List all subscriptions for current org |
| `Queries/GetWebhookDeliveries/GetWebhookDeliveriesQuery.cs` | Delivery history for a subscription    |

**Interface:** `src/Modules/Webhooks/Webhooks.Application/Services/IWebhookDispatcher.cs`

```csharp
Task DispatchAsync(Guid subscriptionId, string eventType, object payload, CancellationToken ct);
```

**Domain Event Router:** `src/Modules/Webhooks/Webhooks.Application/Events/WebhookDomainEventRouter.cs`

- Implements `INotificationHandler` for all publishable integration events
- Looks up active subscriptions matching the event type
- For each match → calls `IWebhookDispatcher.DispatchAsync(...)`

### F6 — Infrastructure Layer

- `src/Modules/Webhooks/Webhooks.Infrastructure/EF/WebhooksDbContext.cs` — schema `"webhooks"`
- `src/Modules/Webhooks/Webhooks.Infrastructure/Services/WebhookDispatcher.cs`:

  ```text
  1. Load subscription from repository
  2. Serialize payload to JSON
  3. Compute HMAC-SHA256 signature: HMAC(secret, "{timestamp}.{payload}")
  4. POST to subscription URL with headers:
       X-WorkHub-Signature: sha256={signature}
       X-WorkHub-Event: {eventType}
       X-WorkHub-Delivery: {deliveryId}
  5. Record WebhookDelivery row with response code
  6. On failure → increment attempt count, reschedule via outbox (exponential backoff: 1m, 5m, 30m, 2h, 24h)
  7. After 5 failures → mark as Abandoned, deactivate subscription
  ```

- `src/Modules/Webhooks/Webhooks.Infrastructure/Repositories/WebhookSubscriptionRepository.cs`
- EF migration

```powershell
.\tools\add-migration.ps1 -Module Webhooks -Name "AddWebhookTables"
```

### F6 — API Layer

**Controller:** `src/Modules/Webhooks/Webhooks.API/Controllers/WebhooksController.cs`

```text
POST   /api/v1/webhooks              → CreateWebhookCommand  (returns { id, url, eventTypes })
GET    /api/v1/webhooks              → GetWebhooksQuery
PUT    /api/v1/webhooks/{id}         → UpdateWebhookCommand
DELETE /api/v1/webhooks/{id}         → DeleteWebhookCommand
GET    /api/v1/webhooks/{id}/deliveries → GetWebhookDeliveriesQuery
POST   /api/v1/webhooks/{id}/test    → DispatchTestEventCommand (sends test ping)
```

**Idempotency:** All POST endpoints use `IdempotencyFilter` via `Idempotency-Key` header.

### Publishable Event Type Registry

Allowed `EventTypes` values (enforced by validator):

```text
task.created | task.updated | task.completed | task.deleted
meeting.created | meeting.started | meeting.ended
user.joined_org | user.left_org
chat.message_sent
leave.request_approved | leave.request_rejected
```

### F6 — Delivery Breakdown

1. **Scope:** New `Webhooks` module. In-scope: create/update/delete subscriptions, HMAC-signed delivery, retry with exponential backoff, delivery history, test-ping endpoint. Out-of-scope: inbound webhooks (handled in F24), webhook templates.
2. **Domain:** `WebhookSubscription` aggregate root (URL, secret hash, event types, active flag); `WebhookDelivery` entity (attempt count, response code, status: Pending|Delivered|Failed|Abandoned).
3. **Application slices:** 3 commands (CreateWebhook, UpdateWebhook, DeleteWebhook), 2 queries (GetWebhooks, GetWebhookDeliveries), `IWebhookDispatcher` interface, `WebhookDomainEventRouter` handles all publishable integration events.
4. **Infrastructure:** `WebhooksDbContext` schema `webhooks`, `WebhookDispatcher` (HMAC-SHA256 signing, HTTP POST, retry scheduling via outbox). 5 exponential backoff levels: 1m, 5m, 30m, 2h, 24h. After 5 failures → Abandoned + deactivate subscription.
5. **API contracts:** 6 endpoints on `WebhooksController`. Max 20 subscriptions per org (free tier, enforced in validator). URL must be HTTPS. `IdempotencyFilter` on POST.
6. **Background & integration:** Failed deliveries rescheduled via outbox messages. `WebhookDomainEventRouter` is the integration glue — it must extend `IdempotentDomainEventHandler<T>` per event type.
7. **Observability & security:** Log every delivery attempt with `SubscriptionId`, HTTP response code, attempt count. Secret stored as SHA-256 hash only — never returned in API. Validate HTTPS-only URLs at creation.
8. **Rollout:** `add-migration.ps1 -Module Webhooks -Name AddWebhookTables`. Register `WebhooksModule`. Feature flag `webhooks.enabled`. Smoke test: create subscription → trigger event → delivery appears in `/webhooks/{id}/deliveries`.

---

## 10. Feature F7 — Personal API Keys

### F7 — Overview

Machine-to-machine access for integrations. Extends Auth module. API keys are hashed at rest; plaintext shown only at creation. Scoped to the creating user's permissions.

### Domain Changes (Auth module)

**File:** `src/Modules/Auth/Auth.Domain/Entities/PersonalAccessToken.cs`

```text
PersonalAccessToken
  Guid Id
  Guid UserId
  string Name              // human-readable label
  string TokenHash         // SHA-256 of plaintext key
  string TokenPrefix       // first 8 chars of plaintext (for display)
  IReadOnlyList<string> Scopes  // subset of user's permissions
  DateTime CreatedAt
  DateTime? ExpiresAt      // null = never expires
  DateTime? LastUsedAt
  bool IsRevoked
```

### F7 — Application Layer

**Commands:**

| File                                                                     | Purpose                                                                                                                                                     |
| ------------------------------------------------------------------------ | ----------------------------------------------------------------------------------------------------------------------------------------------------------- |
| `Commands/CreatePersonalAccessToken/CreatePersonalAccessTokenCommand.cs` | `record CreatePersonalAccessTokenCommand(string Name, IReadOnlyList<string> Scopes, DateTime? ExpiresAt) : ICommand<Result<PersonalAccessTokenCreatedDto>>` |
| `Commands/CreatePersonalAccessTokenHandler.cs`                           | Generates 32-byte random key (`Convert.ToBase64String`), returns `{prefix}.{randomPart}` as format, stores SHA-256 hash                                     |
| `Commands/RevokePersonalAccessToken/RevokePersonalAccessTokenCommand.cs` | Marks `IsRevoked = true`                                                                                                                                    |

**Queries:**

| File                                                              | Purpose                                                       |
| ----------------------------------------------------------------- | ------------------------------------------------------------- |
| `Queries/GetPersonalAccessTokens/GetPersonalAccessTokensQuery.cs` | List tokens for current user (prefix + name only, never hash) |

**DTO:** `PersonalAccessTokenCreatedDto(Guid Id, string Token, string Prefix, DateTime? ExpiresAt)` — `Token` field returned only once

### F7 — Infrastructure Layer

- EF entity config on `auth.PersonalAccessTokens` table
- Index on `TokenHash` for fast lookup
- `src/Modules/Auth/Auth.Infrastructure/Services/ApiKeyHasher.cs` — SHA-256 + base64

### Middleware

**File:** `src/Infrastructure/Security/ApiKeyAuthenticationMiddleware.cs` (or `src/Infrastructure/Security/ApiKeyAuthenticationHandler.cs` as a custom `AuthenticationHandler`)

```csharp
// Reads X-Api-Key header
// 1. Split into prefix + hash-key components
// 2. Lookup by SHA-256(key) in repository
// 3. If found and not revoked and not expired:
//    a. Update LastUsedAt
//    b. Build ClaimsPrincipal with user's UserId and granted scopes
//    c. Set authentication result
// 4. Fall through to JWT authentication if header absent
```

Register as additional authentication scheme alongside JWT in `src/WebApi/Extensions/`.

### F7 — API Layer

**Add to** `src/Modules/Auth/Auth.API/Controllers/AuthController.cs`:

```text
POST   /api/v1/auth/api-keys         → CreatePersonalAccessTokenCommand  (returns token once)
GET    /api/v1/auth/api-keys         → GetPersonalAccessTokensQuery
DELETE /api/v1/auth/api-keys/{id}    → RevokePersonalAccessTokenCommand
```

### F7 — Delivery Breakdown

1. **Scope:** Extends `Auth` module. No new module. In-scope: generate API keys, list keys (prefix + name only), revoke, `X-Api-Key` header authentication scheme. Out-of-scope: org-level service accounts, key rotation, key scopes beyond user permissions.
2. **Domain:** `PersonalAccessToken` entity on `UserAuth` aggregate (TokenHash SHA-256, TokenPrefix 8-char display, Scopes list, ExpiresAt, LastUsedAt, IsRevoked). Methods on `UserAuth` aggregate: `CreateApiKey`, `RevokeApiKey`.
3. **Application slices:** 2 commands (CreatePersonalAccessToken → returns plaintext once, RevokePersonalAccessToken), 1 query (GetPersonalAccessTokens — returns prefix + name, never hash). `PersonalAccessTokenCreatedDto`.
4. **Infrastructure:** EF config `auth.PersonalAccessTokens` table; index on `TokenHash`. `ApiKeyHasher` service (SHA-256). `ApiKeyAuthenticationHandler` custom ASP.NET Core auth scheme: reads `X-Api-Key`, hashes, looks up, builds `ClaimsPrincipal`, updates `LastUsedAt`.
5. **API contracts:** 3 endpoints on `AuthController`. Token plaintext returned once in creation response only — never retrievable again. Auth handler registered as additional scheme alongside JWT.
6. **Background & integration:** None. Key expiry checked inline in `ApiKeyAuthenticationHandler`.
7. **Observability & security:** Never log token hash or plaintext. Rate-limit creation to 10 keys per user. Revoked/expired keys return 401. Audit log creation and revocation with `UserId` and key prefix.
8. **Rollout:** `add-migration.ps1 -Module Auth -Name AddPersonalAccessTokens`. Register `ApiKeyAuthenticationHandler` in `WebApi` auth builder. Feature flag `auth.api_keys.enabled`. Smoke test: create key → use key in `X-Api-Key` header → get 200.

---

## 11. Feature F8 — Task Templates

### F8 — Overview

Extends the Tasks module only. No new module. Templates allow org members to create a set of tasks from a predefined structure in one operation.

### Domain Changes (Tasks module)

**File:** `src/Modules/Tasks/Tasks.Domain/Aggregates/TaskTemplate.cs`

```csharp
TaskTemplate (aggregate root)
  TaskTemplateId Id
  Guid OrganizationId
  string Name              // max 100 chars
  string? Description
  IReadOnlyList<TaskTemplateItem> Items
  bool IsActive
  DateTime CreatedAt

  Methods:
    static Result<TaskTemplate> Create(orgId, name, description?, items, utcNow)
    Result AddItem(name, description?, priority, estimatedHours?)
    Result RemoveItem(itemId)
    Result Deactivate()
```

**File:** `src/Modules/Tasks/Tasks.Domain/Entities/TaskTemplateItem.cs`

```csharp
TaskTemplateItem
  Guid Id
  string Name
  string? Description
  TaskPriority DefaultPriority
  int? EstimatedHours
  int Order
  IReadOnlyList<Guid> DependsOnItemIds  // relative ordering within template
```

### F8 — Application Layer

**Commands:**

| File                                                                 | Purpose                                                                                                                                   |
| -------------------------------------------------------------------- | ----------------------------------------------------------------------------------------------------------------------------------------- |
| `Commands/CreateTaskTemplate/CreateTaskTemplateCommand.cs`           | Define template with items                                                                                                                |
| `Commands/CreateTasksFromTemplate/CreateTasksFromTemplateCommand.cs` | `record CreateTasksFromTemplateCommand(Guid TemplateId, Guid? AssigneeId, DateTime? DueDateBase) : ICommand<Result<IReadOnlyList<Guid>>>` |
| `Commands/CreateTasksFromTemplateHandler.cs`                         | Loads template, bulk-creates tasks in a single transaction, returns all task IDs                                                          |

**Queries:**

| File                                                            | Purpose                        |
| --------------------------------------------------------------- | ------------------------------ |
| `Queries/GetTaskTemplates/GetTaskTemplatesQuery.cs`             | List templates for current org |
| `Queries/GetTaskTemplateDetails/GetTaskTemplateDetailsQuery.cs` | Template + items               |

### F8 — Infrastructure Layer

- EF config: `tasks.TaskTemplates` and `tasks.TaskTemplateItems` tables
- Repository: `ITaskTemplateRepository`, implementation in `Tasks.Infrastructure`
- Migration

```powershell
.\tools\add-migration.ps1 -Module Tasks -Name "AddTaskTemplates"
```

### F8 — API Layer

**Add to** `src/Modules/Tasks/Tasks.API/Controllers/TasksController.cs` or new `TaskTemplatesController.cs`:

```text
POST /api/v1/tasks/templates               → CreateTaskTemplateCommand
GET  /api/v1/tasks/templates               → GetTaskTemplatesQuery
GET  /api/v1/tasks/templates/{id}          → GetTaskTemplateDetailsQuery
POST /api/v1/tasks/templates/{id}/apply    → CreateTasksFromTemplateCommand
```

### F8 — Delivery Breakdown

1. **Scope:** Extends `Tasks` module. No new module. In-scope: create/deactivate templates with ordered items, apply template to create a batch of tasks, relative dependencies between template items. Out-of-scope: template versioning, public template marketplace.
2. **Domain:** `TaskTemplate` aggregate root (orgId, name, items list, IsActive); `TaskTemplateItem` entity (name, priority, estimatedHours, order, DependsOnItemIds). Methods: `Create`, `AddItem`, `RemoveItem`, `Deactivate`.
3. **Application slices:** 3 commands (CreateTaskTemplate, UpdateTaskTemplate, CreateTasksFromTemplate → bulk create, returns list of task IDs), 2 queries (GetTaskTemplates, GetTaskTemplateDetails), `ITaskTemplateRepository`.
4. **Infrastructure:** EF config `tasks.TaskTemplates` + `tasks.TaskTemplateItems` tables in existing `TasksDbContext`. `TaskTemplateRepository`. `CreateTasksFromTemplateHandler` inserts tasks in a single transaction — no domain events raised per item (bulk performance).
5. **API contracts:** 4 endpoints on `TaskTemplatesController`. Org-member can create/apply. Only creator or admin can deactivate.
6. **Background & integration:** None (synchronous bulk create).
7. **Observability & security:** Log template application with `TemplateId`, task count created. Guard org membership. No PII in template content.
8. **Rollout:** `add-migration.ps1 -Module Tasks -Name AddTaskTemplates`. Feature flag `tasks.templates.enabled`. Smoke test: create template → `POST /api/v1/tasks/templates/{id}/apply` → returns task ID list.

---

## 12. Feature F9 — Mobile Push Notifications

### F9 — Overview

Extends the existing `Notifications` module. No new module. Adds device token registration and FCM/APNs delivery alongside in-app notifications.

### Domain Changes (Notifications module)

**File:** `src/Modules/Notifications/Notifications.Domain/Entities/DeviceToken.cs`

```csharp
DeviceToken
  Guid Id
  Guid UserId
  string Token             // FCM registration token or APNs device token
  DevicePlatform Platform  // Android | iOS | Web
  string? DeviceName
  DateTime RegisteredAt
  DateTime? LastUsedAt
  bool IsActive
```

**Changes to** `src/Modules/Notifications/Notifications.Domain/Aggregates/UserNotificationSettings.cs`:

- Add `IReadOnlyList<DeviceToken> DeviceTokens`
- Methods: `RegisterDevice(token, platform, deviceName, utcNow)`, `UnregisterDevice(token, utcNow)`

### F9 — Application Layer

**Commands:**

| File                                                             | Purpose                                                                                                           |
| ---------------------------------------------------------------- | ----------------------------------------------------------------------------------------------------------------- |
| `Commands/RegisterDeviceToken/RegisterDeviceTokenCommand.cs`     | `record RegisterDeviceTokenCommand(string Token, DevicePlatform Platform, string? DeviceName) : ICommand<Result>` |
| `Commands/UnregisterDeviceToken/UnregisterDeviceTokenCommand.cs` | Remove token on logout                                                                                            |

**Service interface:** `src/Modules/Notifications/Notifications.Application/Services/IPushNotificationService.cs`

```csharp
Task SendAsync(IReadOnlyList<string> deviceTokens, string title, string body, IDictionary<string, string>? data, CancellationToken ct);
```

**Event handler extension** — modify existing notification handlers to also call `IPushNotificationService.SendAsync(...)` after creating in-app notification.

### F9 — Infrastructure Layer

- **NuGet:** `FirebaseAdmin` for FCM; `dotAPNs` for APNs
- `src/Modules/Notifications/Notifications.Infrastructure/Services/FcmPushNotificationService.cs` — implements `IPushNotificationService` for Android/Web
- `src/Modules/Notifications/Notifications.Infrastructure/Services/ApnsPushNotificationService.cs` — implements for iOS
- `src/Modules/Notifications/Notifications.Infrastructure/Services/PushNotificationDispatcher.cs` — composite, routes by platform
- EF config: `notifications.DeviceTokens` table

```powershell
.\tools\add-migration.ps1 -Module Notifications -Name "AddDeviceTokens"
```

### F9 — API Layer

**Add to** `src/Modules/Notifications/Notifications.API/Controllers/NotificationsController.cs`:

```text
POST   /api/v1/notifications/device-tokens         → RegisterDeviceTokenCommand
DELETE /api/v1/notifications/device-tokens/{token} → UnregisterDeviceTokenCommand
```

### F9 — Delivery Breakdown

1. **Scope:** Extends `Notifications` module. No new module. In-scope: FCM (Android/Web) + APNs (iOS) token registration, push delivery alongside in-app notifications, token cleanup on logout. Out-of-scope: web push (VAPID), badge count management, notification grouping.
2. **Domain:** `DeviceToken` entity on `UserNotificationSettings` aggregate (token, platform, deviceName, IsActive). Methods: `RegisterDevice`, `UnregisterDevice`.
3. **Application slices:** 2 commands (RegisterDeviceToken, UnregisterDeviceToken), `IPushNotificationService` interface, `PushNotificationDispatcher` composite. Modify existing notification event handlers to also call `IPushNotificationService.SendAsync(...)` after in-app notification.
4. **Infrastructure:** `FcmPushNotificationService` (uses `FirebaseAdmin` NuGet), `ApnsPushNotificationService` (uses `dotAPNs` NuGet), `PushNotificationDispatcher` routes by `DevicePlatform`. EF config `notifications.DeviceTokens` table.
5. **API contracts:** 2 endpoints on `NotificationsController`. Token is device-specific — not a secret, but treat as opaque identifier. Delete on logout via `UnregisterDeviceToken`.
6. **Background & integration:** Stale token cleanup: remove inactive tokens after 90 days (via `RetentionCleanupOrchestrator` or new scheduled step). FCM/APNs may return `NotRegistered` → auto-revoke token.
7. **Observability & security:** Log failed push deliveries with platform and error code. Never log full device token strings at INFO. Silently skip if token is stale rather than failing the notification flow.
8. **Rollout:** `add-migration.ps1 -Module Notifications -Name AddDeviceTokens`. NuGet: `FirebaseAdmin`, `dotAPNs`. Feature flag `notifications.push.enabled`. Smoke test: register token → trigger a notification event → confirm FCM/APNs call is made.

---

## 13. Feature F10 — Organisation Analytics

### F10 — Overview

No new module. Materialised read-model aggregations in the Tasks and Meetings modules. Pre-computed daily snapshots; exposed via GraphQL and REST. No cross-domain writes.

### Read Store Design

**File:** `src/Modules/Tasks/Tasks.Application/ReadStores/ITaskAnalyticsReadStore.cs`

```csharp
Task<TaskCompletionStatsDto> GetCompletionStatsAsync(Guid orgId, DateRange range, CancellationToken ct);
Task<IReadOnlyList<MemberActivityDto>> GetMemberActivityAsync(Guid orgId, DateRange range, CancellationToken ct);
```

**File:** `src/Modules/Meetings/Meetings.Application/ReadStores/IMeetingAnalyticsReadStore.cs`

```csharp
Task<MeetingAttendanceStatsDto> GetAttendanceStatsAsync(Guid orgId, DateRange range, CancellationToken ct);
```

### Scheduled Snapshots

**File:** `src/WorkHub.OutboxWorker/Handlers/DailyAnalyticsSnapshotHandler.cs` — implements `IScheduledJobHandler`

```text
Schedule: 00:30 UTC daily
Actions:
  1. Compute task completion ratio by org for yesterday
  2. Compute meeting attendance rates for yesterday
  3. Upsert into analytics.DailyTaskSnapshots and analytics.DailyMeetingSnapshots tables
```

### DTOs

```text
TaskCompletionStatsDto(int Total, int Completed, int Overdue, double CompletionRate, DateRange Period)
MemberActivityDto(Guid UserId, int TasksCompleted, int TasksAssigned, double CompletionRate)
MeetingAttendanceStatsDto(int TotalMeetings, double AverageAttendanceRate, DateRange Period)
```

### F10 — API Layer

**Add to** `src/Modules/Organization/Organization.API/Controllers/OrganizationController.cs`:

```text
GET /api/v1/organizations/{id}/analytics/tasks    → GetTaskAnalyticsQuery
GET /api/v1/organizations/{id}/analytics/meetings → GetMeetingAnalyticsQuery
```

Query params: `?from=2026-01-01&to=2026-05-01`

Requires `Permissions.AnalyticsRead` — granted to Owner and Admin roles only.

### F10 — Delivery Breakdown

1. **Scope:** No new module. Extends `Tasks` and `Meetings` modules read models. In-scope: task completion rate, overdue counts, member activity, meeting attendance rate — pre-computed daily snapshots. Out-of-scope: real-time metrics, individual performance scoring, export to CSV.
2. **Domain:** No new aggregates. Pre-computed read models: `analytics.DailyTaskSnapshots`, `analytics.DailyMeetingSnapshots`. No domain events from this feature.
3. **Application slices:** `ITaskAnalyticsReadStore`, `IMeetingAnalyticsReadStore` interfaces; `GetTaskAnalyticsQuery`, `GetMeetingAnalyticsQuery` handlers; `TaskCompletionStatsDto`, `MemberActivityDto`, `MeetingAttendanceStatsDto`.
4. **Infrastructure:** `DailyAnalyticsSnapshotHandler` (`IScheduledJobHandler`, 00:30 UTC daily) — upserts snapshot tables. `CapacityReadStore` (cross-ref `tasks.Tasks` + `org.MemberCapacityOverrides`). No separate DbContext — snapshots use existing schema or analytics sub-schema.
5. **API contracts:** 2 REST endpoints on `OrganizationController`. GraphQL analytics fields. `Permissions.AnalyticsRead` required (Owner + Admin only). Support `?from=&to=` date range filter.
6. **Background & integration:** `DailyAnalyticsSnapshotHandler` scheduled at 00:30 UTC. Must be idempotent — upsert by `(OrgId, Date)` key. No cross-module writes.
7. **Observability & security:** Log snapshot job duration and row counts. Never expose individual user activity data without analytics permission. Aggregate-only output — no per-message or per-task drill-down.
8. **Rollout:** `add-migration.ps1 -Module Tasks -Name AddAnalyticsSnapshotTables`. Feature flag `analytics.organisation.enabled`. Smoke test: run snapshot handler manually → `GET /api/v1/organizations/{id}/analytics/tasks` returns data.

---

## 14. Feature F11 — AI Meeting Summaries & Action Items

### F11 — Overview

Extends the `Meetings` module. No new module. After a meeting is completed, the organiser submits meeting notes (or a transcript arrives from F1/F28). AI generates a structured executive summary, key decisions, and action items with suggested assignees and due dates inferred from the text. Action items can be converted to Tasks with one click. Works standalone with manual notes; F28 enhances this with live transcript input.

### F11 — Domain Changes (Meetings module)

**Extend** `src/Modules/Meetings/Meetings.Domain/Aggregates/Meeting.cs`:

```csharp
// Add fields:
string? RawNotes                          // manually submitted meeting notes
MeetingAiReportStatus AiStatus            // None | Processing | Ready | Failed
```

**New entity:** `src/Modules/Meetings/Meetings.Domain/Entities/MeetingAiReport.cs`

```text
MeetingAiReport
  Guid Id
  MeetingId MeetingId
  string ExecutiveSummary               // 3-5 bullet points
  IReadOnlyList<string> Decisions
  IReadOnlyList<MeetingActionItem> ActionItems
  DateTime GeneratedAt
```

**New entity:** `src/Modules/Meetings/Meetings.Domain/Entities/MeetingActionItem.cs`

```text
MeetingActionItem
  Guid Id
  string Text
  Guid? SuggestedAssigneeUserId         // AI-inferred from name mention in notes
  DateOnly? SuggestedDueDate            // AI-inferred from "by Friday" etc.
  bool ConvertedToTask
  Guid? LinkedTaskId
```

**New Domain Events:**

- `MeetingNotesSubmittedDomainEvent(MeetingId, SubmittedByUserId)`
- `MeetingAiReportReadyDomainEvent(MeetingId, ActionItemCount)`

### F11 — Application Layer

**Commands:**

| File                                                                        | Purpose                                                                                                                       |
| --------------------------------------------------------------------------- | ----------------------------------------------------------------------------------------------------------------------------- |
| `Commands/SubmitMeetingNotes/SubmitMeetingNotesCommand.cs`                  | `record SubmitMeetingNotesCommand(Guid MeetingId, string Notes) : ICommand<Result>`                                           |
| `Commands/SubmitMeetingNotes/SubmitMeetingNotesCommandHandler.cs`           | Saves notes on aggregate, publishes `MeetingNotesSubmittedDomainEvent` via outbox                                             |
| `Commands/ConvertActionItemToTask/ConvertActionItemToTaskCommand.cs`        | `record ConvertActionItemToTaskCommand(Guid MeetingId, Guid ActionItemId, Guid? OverrideAssigneeId) : ICommand<Result<Guid>>` |
| `Commands/ConvertActionItemToTask/ConvertActionItemToTaskCommandHandler.cs` | Creates Task via `ITaskIntegrationService`; marks `ActionItem.ConvertedToTask = true`                                         |

**Queries:**

| File                                                           | Purpose                                                                               |
| -------------------------------------------------------------- | ------------------------------------------------------------------------------------- |
| `Queries/GetMeetingAiReport/GetMeetingAiReportQuery.cs`        | `record GetMeetingAiReportQuery(Guid MeetingId) : IQuery<Result<MeetingAiReportDto>>` |
| `Queries/GetMeetingAiReport/GetMeetingAiReportQueryHandler.cs` | Returns report if ready; returns processing-status hint if `AiStatus = Processing`    |

**Service:** `src/Modules/Meetings/Meetings.Application/Services/IMeetingAiService.cs`

```csharp
Task<MeetingAiReportResult> GenerateReportAsync(Guid meetingId, string content, CancellationToken ct);
```

**Integration Event Handler:** `src/Modules/Meetings/Meetings.Application/Events/MeetingNotesSubmittedAiHandler.cs`

- Listens for `MeetingNotesSubmittedDomainEvent` (via outbox)
- Calls `IMeetingAiService.GenerateReportAsync(...)` — async, non-blocking
- Saves `MeetingAiReport` entity, publishes `MeetingAiReportReadyDomainEvent`
- Extends `IdempotentDomainEventHandler<MeetingNotesSubmittedDomainEvent>`

### F11 — Infrastructure Layer

- `src/Modules/Meetings/Meetings.Infrastructure/Services/MeetingAiService.cs`:

  ```text
  1. Send notes/transcript to GPT-4o-mini with structured JSON output schema
  2. Schema: { summary: string, decisions: string[], actionItems: [{ text, assigneeName, dueDateHint }] }
  3. Resolve assigneeName → UserId via IUserIdentityIntegrationService
  4. Parse dueDateHint → DateOnly (relative: "Friday" → next Friday from meeting date)
  5. Return MeetingAiReportResult
  ```
  
- EF config: `meetings.MeetingAiReports` and `meetings.MeetingActionItems` tables within existing `MeetingsDbContext`
- **NuGet:** `OpenAI` or `Azure.AI.OpenAI`

### F11 — API Layer

**Add to** `src/Modules/Meetings/Meetings.API/Controllers/MeetingsController.cs`:

```text
POST /api/v1/meetings/{id}/notes                                    → SubmitMeetingNotesCommand
GET  /api/v1/meetings/{id}/ai-report                               → GetMeetingAiReportQuery
POST /api/v1/meetings/{id}/ai-report/action-items/{itemId}/convert → ConvertActionItemToTaskCommand
```

**SignalR push** when report is ready: `IRealtimeEventPublisher.PublishAsync("meeting.ai_report_ready", { meetingId })` — organiser's client reloads automatically.

### F11 — Migration

```powershell
.\tools\add-migration.ps1 -Module Meetings -Name "AddMeetingAiReportTables"
```

### F11 — Delivery Breakdown

1. **Scope:** Extends `Meetings` module. No new module. In-scope: submit meeting notes, AI-generated executive summary + decisions + action items, convert action item to task, SignalR push when report is ready. Out-of-scope: live transcription during call (that is F28), multi-language notes.
2. **Domain:** Extend `Meeting` aggregate with `RawNotes`, `MeetingAiReportStatus` fields; new `MeetingAiReport` entity; new `MeetingActionItem` entity (suggestedAssigneeUserId, suggestedDueDate, ConvertedToTask). Domain events `MeetingNotesSubmittedDomainEvent`, `MeetingAiReportReadyDomainEvent`.
3. **Application slices:** 2 commands (SubmitMeetingNotes, ConvertActionItemToTask), 1 query (GetMeetingAiReport), `IMeetingAiService` interface; `MeetingNotesSubmittedAiHandler` (extends `IdempotentDomainEventHandler<MeetingNotesSubmittedDomainEvent>`).
4. **Infrastructure:** `MeetingAiService` using OpenAI/Azure.AI.OpenAI SDK with structured JSON output schema. EF config: `meetings.MeetingAiReports`, `meetings.MeetingActionItems` tables in existing `MeetingsDbContext`. NuGet: `OpenAI` or `Azure.AI.OpenAI`.
5. **API contracts:** 3 endpoints on `MeetingsController` (`/notes` POST, `/ai-report` GET, `/ai-report/action-items/{itemId}/convert` POST). Only meeting organiser or admin can submit notes.
6. **Background & integration:** `MeetingNotesSubmittedAiHandler` calls AI asynchronously via outbox — non-blocking. On completion, `IRealtimeEventPublisher.PublishAsync("meeting.ai_report_ready", ...)` pushes to organiser client.
7. **Observability & security:** Log AI generation latency and token usage. Never log meeting note content at INFO level. Rate-limit AI calls per org to prevent cost overrun (configurable via `appsettings.json`).
8. **Rollout:** `add-migration.ps1 -Module Meetings -Name AddMeetingAiReportTables`. Feature flag `meetings.ai_summary.enabled`. Smoke test: submit notes → poll `/ai-report` until `AiStatus = Ready`.

---

## 15. Feature F12 — Focus Mode & Smart Notification Digest

### F12 — Overview

Extends `Users` and `Notifications` modules. No new module. Users define Focus Blocks (recurring or one-off deep-work windows). During focus, notifications are buffered rather than pushed in real-time. A scheduled digest job groups buffered notifications by priority and delivers one summary message per digest cycle. Working Hours Guard automatically buffers notifications outside configured work hours. Presence is set to `DoNotDisturb` during active focus.

### Domain Changes (Users module)

**New entity:** `src/Modules/Users/Users.Domain/Entities/FocusSchedule.cs`

```csharp
FocusSchedule
  Guid Id
  Guid UserId
  string Name                            // e.g. "Deep Work Block"
  FocusScheduleType Type                 // OneOff | Recurring
  TimeOnly StartTime                     // in user's local timezone
  TimeOnly EndTime
  IReadOnlyList<DayOfWeek> DaysOfWeek    // for Recurring; empty for OneOff
  DateOnly? OneOffDate                   // for OneOff
  bool IsActive
```

**New value object:** `src/Modules/Users/Users.Domain/ValueObjects/WorkingHoursConfig.cs`

```csharp
WorkingHoursConfig
  TimeOnly StartTime
  TimeOnly EndTime
  IReadOnlyList<DayOfWeek> WorkDays
  string TimeZoneId
```

Add `WorkingHoursConfig? WorkingHours` to the existing `UserProfile` aggregate or `UserPreferences` entity.

**Domain Events:**

- `FocusBlockStartedDomainEvent(UserId, EndTime)`
- `FocusBlockEndedDomainEvent(UserId)`

### F12 — Application Layer

**Commands:**

| File                                                                  | Purpose                                                                                                                                                                              |
| --------------------------------------------------------------------- | ------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------ |
| `Commands/CreateFocusSchedule/CreateFocusScheduleCommand.cs`          | `record CreateFocusScheduleCommand(string Name, FocusScheduleType Type, TimeOnly Start, TimeOnly End, IReadOnlyList<DayOfWeek> Days, DateOnly? OneOffDate) : ICommand<Result<Guid>>` |
| `Commands/CreateFocusSchedule/CreateFocusScheduleCommandValidator.cs` | EndTime > StartTime, max 5 active schedules per user                                                                                                                                 |
| `Commands/DeleteFocusSchedule/DeleteFocusScheduleCommand.cs`          | Deactivates schedule                                                                                                                                                                 |
| `Commands/SetWorkingHours/SetWorkingHoursCommand.cs`                  | `record SetWorkingHoursCommand(TimeOnly Start, TimeOnly End, IReadOnlyList<DayOfWeek> WorkDays, string TimeZoneId) : ICommand<Result>`                                               |

**Queries:**

| File                                                  | Purpose                                                                                                                |
| ----------------------------------------------------- | ---------------------------------------------------------------------------------------------------------------------- |
| `Queries/GetFocusSchedules/GetFocusSchedulesQuery.cs` | List all schedules for current user                                                                                    |
| `Queries/GetFocusStatus/GetFocusStatusQuery.cs`       | `record GetFocusStatusQuery() : IQuery<Result<FocusStatusDto>>` — is user currently in focus or outside working hours? |

**New shared contract:** `src/SharedKernel/Focus/IFocusModeService.cs`

```csharp
Task<bool> IsInFocusModeAsync(Guid userId, CancellationToken ct);
Task<bool> IsInWorkingHoursAsync(Guid userId, CancellationToken ct);
```

### F12 — Infrastructure Changes

**Extend** `src/Infrastructure/Presence/RedisPresenceService.cs`:

```csharp
// New methods (also added to IUserPresenceService):
Task SetFocusModeAsync(Guid userId, DateTime until, CancellationToken ct);
  // Writes Redis key "focus:{userId}" with TTL = block duration
Task<bool> IsInFocusModeAsync(Guid userId, CancellationToken ct);
  // Checks key existence
```

**Modify notification delivery** in `src/Modules/Notifications/Notifications.Application/`:

```text
Before dispatching real-time push for any notification:
  1. Check IFocusModeService.IsInFocusModeAsync(recipientId)
  2. Check IFocusModeService.IsInWorkingHoursAsync(recipientId)
  3. If either = true → store notification with DeliveryStatus = Buffered, skip SignalR push
  4. Otherwise → deliver normally
```

**New ScheduledJob:** `src/WorkHub.OutboxWorker/Handlers/FocusBlockActivationHandler.cs`

```text
Implements IScheduledJobHandler
Schedule: every 5 minutes
Logic:
  1. Load FocusSchedule records matching current UTC time (join with user timezone)
  2. Users entering focus block → call IUserPresenceService.SetFocusModeAsync(until=blockEnd)
  3. Users exiting focus block  → clear focus Redis key, revert presence to Online
```

**New ScheduledJob:** `src/WorkHub.OutboxWorker/Handlers/NotificationDigestHandler.cs`

```text
Implements IScheduledJobHandler
Schedule: every 30 minutes
Logic:
  1. Find users with active focus flag in Redis
  2. Load DeliveryStatus=Buffered notifications created since last digest
  3. Group: Critical (send immediately), High, Medium, Low (group into single digest)
  4. Compose digest message per user
  5. Publish via IRealtimeEventPublisher "notification.digest" → client shows digest modal
  6. Mark notifications as Delivered
```

### F12 — API Layer

**Add to** `src/Modules/Users/Users.API/Controllers/UsersController.cs`:

```text
POST   /api/v1/users/me/focus-schedules       → CreateFocusScheduleCommand
GET    /api/v1/users/me/focus-schedules       → GetFocusSchedulesQuery
DELETE /api/v1/users/me/focus-schedules/{id}  → DeleteFocusScheduleCommand
GET    /api/v1/users/me/focus-status          → GetFocusStatusQuery
PUT    /api/v1/users/me/working-hours         → SetWorkingHoursCommand
```

### F12 — Migration

```powershell
.\tools\add-migration.ps1 -Module Users -Name "AddFocusScheduleTables"
```

### F12 — Delivery Breakdown

1. **Scope:** Extends `Users` + `Notifications` modules. No new module. In-scope: focus schedule CRUD (one-off and recurring), working hours config, notification buffering during focus/outside hours, digest delivery every 30 min, presence set to `DoNotDisturb` during focus. Out-of-scope: calendar integration for focus blocks, AI-scheduled focus suggestions.
2. **Domain:** `FocusSchedule` entity on `UserProfile` aggregate; `WorkingHoursConfig` value object. Domain events `FocusBlockStartedDomainEvent`, `FocusBlockEndedDomainEvent`. `IFocusModeService` interface in SharedKernel.
3. **Application slices:** 3 commands (CreateFocusSchedule, DeleteFocusSchedule, SetWorkingHours), 2 queries (GetFocusSchedules, GetFocusStatus). Modify notification dispatch pipeline in `Notifications.Application` to check `IFocusModeService` before pushing.
4. **Infrastructure:** Extend `RedisPresenceService` with `SetFocusModeAsync` + `IsInFocusModeAsync`. Two new `IScheduledJobHandler` implementations: `FocusBlockActivationHandler` (every 5 min — activates/deactivates focus) and `NotificationDigestHandler` (every 30 min — flushes buffered notifications). EF: `users.FocusSchedules` table.
5. **API contracts:** 5 endpoints on `UsersController` (`/me/focus-schedules` CRUD, `/me/focus-status` GET, `/me/working-hours` PUT). All scoped to current user.
6. **Background & integration:** Both scheduled handlers must be idempotent and cancellation-aware. Digest handler groups by notification priority; sends `notification.digest` event via `IRealtimeEventPublisher`.
7. **Observability & security:** Log focus activation/deactivation with `UserId` and block duration. Log digest cycle with buffered count. Do not log notification content in digest processing.
8. **Rollout:** `add-migration.ps1 -Module Users -Name AddFocusScheduleTables`. Feature flag `users.focus_mode.enabled`. Smoke test: create schedule → trigger notification during focus window → confirm buffered + delivered at digest time.

---

## 16. Feature F14 — Async Video Messages (Basic Upload)

### F14 — Overview

Extends the `Chat` module. No new module. This is the **MVP layer** of async video messaging: users upload a pre-recorded video clip (max 5 minutes / 500 MB) from within a chat room. The backend issues a pre-signed blob storage URL for direct client-to-storage upload, then creates a `VideoMessage` in the chat room upon finalization. Playback uses pre-signed download URLs — the raw blob key is never exposed to clients. No AI transcription at this stage; that is added in **F26** which extends this same entity.

> **Relationship to F26:** F14 = MVP (upload + share + playback). F26 = enhancement (transcription + AI summary + timestamp comments). Plan the `VideoAttachment` schema now to accommodate the F26 columns.

### F14 — Domain Changes (Chat module)

**New entity:** `src/Modules/Chat/Chat.Domain/Entities/VideoAttachment.cs`

```csharp
VideoAttachment
  Guid Id
  Guid MessageId
  string BlobKey                    // internal path — never returned to client directly
  string? ThumbnailBlobKey
  int DurationSeconds
  long FileSizeBytes
  string MimeType                   // video/mp4 | video/webm
  VideoProcessingStatus Status      // Uploading | Ready | Failed
  DateTime CreatedAt
  // Reserved for F26:
  string? TranscriptText
  string? AiSummary
```

**Extend** `MessageType` enum in `src/Modules/Chat/Chat.Domain/Enums/MessageType.cs`: add `VideoMessage`.

### F14 — Application Layer

**Commands:**

| File                                                                  | Purpose                                                                                                                                          |
| --------------------------------------------------------------------- | ------------------------------------------------------------------------------------------------------------------------------------------------ |
| `Commands/InitiateVideoUpload/InitiateVideoUploadCommand.cs`          | `record InitiateVideoUploadCommand(Guid RoomId, string FileName, string MimeType, long FileSizeBytes) : ICommand<Result<VideoUploadSessionDto>>` |
| `Commands/InitiateVideoUpload/InitiateVideoUploadCommandHandler.cs`   | Validates size + MIME type, calls `IVideoBlobStorageService.GenerateUploadUrlAsync(...)`, stores pending `VideoAttachment` row                   |
| `Commands/InitiateVideoUpload/InitiateVideoUploadCommandValidator.cs` | Max 500 MB; allowed MIME: video/mp4, video/webm; max 5 min estimate                                                                              |
| `Commands/FinalizeVideoMessage/FinalizeVideoMessageCommand.cs`        | `record FinalizeVideoMessageCommand(Guid RoomId, Guid UploadSessionId, int ActualDurationSeconds) : ICommand<Result<Guid>>`                      |
| `Commands/FinalizeVideoMessage/FinalizeVideoMessageCommandHandler.cs` | Verifies blob exists via storage service, sets `Status = Ready`, creates `VideoMessage` in room                                                  |

**Service:** `src/Modules/Chat/Chat.Application/Services/IVideoBlobStorageService.cs`

```csharp
Task<VideoUploadSessionDto> GenerateUploadUrlAsync(Guid orgId, string fileName, CancellationToken ct);
Task<string> GenerateDownloadUrlAsync(string blobKey, TimeSpan expiry, CancellationToken ct);
Task<bool> BlobExistsAsync(string blobKey, CancellationToken ct);
Task DeleteAsync(string blobKey, CancellationToken ct);
```

**DTO:** `VideoUploadSessionDto(Guid SessionId, string UploadUrl, DateTime UploadExpiresAt)`

### F14 — Infrastructure Layer

- `src/Modules/Chat/Chat.Infrastructure/Services/VideoBlobStorageService.cs` — implements `IVideoBlobStorageService` using Azure Blob Storage SAS tokens (`Azure.Storage.Blobs`) or AWS S3 pre-signed URLs (`AWSSDK.S3`)
- EF config: `chat.VideoAttachments` table within existing `ChatDbContext`; include `TranscriptText` and `AiSummary` columns as nullable now so F26 migration is additive
- **NuGet:** `Azure.Storage.Blobs` or `AWSSDK.S3`

### F14 — API Layer

**Add to** `src/Modules/Chat/Chat.API/Controllers/ChatController.cs`:

```text
POST /api/v1/chat/rooms/{roomId}/video-upload    → InitiateVideoUploadCommand  (returns pre-signed upload URL)
POST /api/v1/chat/rooms/{roomId}/video-finalize  → FinalizeVideoMessageCommand (creates VideoMessage)
```

### F14 — Migration

```powershell
.\tools\add-migration.ps1 -Module Chat -Name "AddVideoAttachments"
```

### F14 — Delivery Breakdown

1. **Scope:** Extends `Chat` module. No new module. **MVP only**: upload pre-recorded video clip (max 5 min / 500 MB), generate pre-signed download URL for playback. Out-of-scope: in-browser recording, transcription (F26), AI summary (F26), timestamp comments (F26).
2. **Domain:** `VideoAttachment` entity linked to `Message` (include `TranscriptText`/`AiSummary` columns as nullable now so F26 is additive). Extend `MessageType` enum with `VideoMessage`. `VideoProcessingStatus` enum: Uploading|Ready|Failed.
3. **Application slices:** 2 commands (InitiateVideoUpload → returns pre-signed URL, FinalizeVideoMessage → creates message after client uploads), `IVideoBlobStorageService` interface, `VideoUploadSessionDto`.
4. **Infrastructure:** `VideoBlobStorageService` (Azure Blob SAS tokens or AWS S3 pre-signed URLs). EF config `chat.VideoAttachments` in existing `ChatDbContext`. NuGet: `Azure.Storage.Blobs` or `AWSSDK.S3`.
5. **API contracts:** 2 endpoints on `ChatController` (`/rooms/{roomId}/video-upload` POST, `/rooms/{roomId}/video-finalize` POST). Raw `BlobKey` is **never** returned to clients — only pre-signed download URLs. Max file size enforced in validator.
6. **Background & integration:** Stale upload session cleanup: `VideoAttachment` records with `Status = Uploading` older than 24h should be purged by `RetentionCleanupOrchestrator`.
7. **Observability & security:** Log upload initiations and finalizations with `RoomId`, `FileSizeBytes`, `MimeType`. Never return BlobKey in API. Validate MIME type server-side (whitelist `video/mp4`, `video/webm`). Signed URL expiry: 15 min for upload, 1 hour for download.
8. **Rollout:** `add-migration.ps1 -Module Chat -Name AddVideoAttachments`. Configure blob storage settings in `appsettings.json`. Feature flag `chat.video_messages.enabled`. Smoke test: initiate upload → PUT to pre-signed URL → finalize → message appears in room.

---

## 17. Feature F15 — Capacity Planning & Team Workload

### F15 — Overview

Extends `Tasks` and `Organization` modules. No new module. Managers see a workload matrix: each team member's assigned tasks with estimated hours for a given sprint window. Overload is highlighted when estimated hours exceed configured capacity. Integrates naturally with task time estimates defined in templates (F8). Extends the read model infrastructure from F10.

### F15 — Application Layer

**New read store contract:** `src/Modules/Tasks/Tasks.Application/ReadStores/ICapacityReadStore.cs`

```csharp
Task<TeamCapacityDto> GetTeamCapacityAsync(Guid orgId, Guid? teamId, DateRange sprintRange, CancellationToken ct);
Task<MemberWorkloadDto> GetMemberWorkloadAsync(Guid userId, Guid orgId, DateRange sprintRange, CancellationToken ct);
```

**Queries:**

| File                                                         | Purpose                                                                                                                       |
| ------------------------------------------------------------ | ----------------------------------------------------------------------------------------------------------------------------- |
| `Queries/GetTeamCapacity/GetTeamCapacityQuery.cs`            | `record GetTeamCapacityQuery(Guid? TeamId, DateOnly From, DateOnly To) : IQuery<Result<TeamCapacityDto>>`                     |
| `Queries/GetTeamCapacity/GetTeamCapacityQueryHandler.cs`     | Aggregates `EstimatedHours` per assignee in date range; compares against `HoursPerWeek` from capacity override or 40h default |
| `Queries/GetMemberWorkload/GetMemberWorkloadQuery.cs`        | `record GetMemberWorkloadQuery(Guid UserId, DateOnly From, DateOnly To) : IQuery<Result<MemberWorkloadDto>>`                  |
| `Queries/GetMemberWorkload/GetMemberWorkloadQueryHandler.cs` | Per-day allocated hours breakdown for a specific member                                                                       |

**Command (admin):** `src/Modules/Organization/Organization.Application/Commands/SetMemberCapacity/SetMemberCapacityCommand.cs`

```csharp
record SetMemberCapacityCommand(Guid MemberId, int HoursPerWeek) : ICommand<Result>
// Upserts org.MemberCapacityOverrides; defaults to 40h/week if not set
```

**DTOs:**

```text
TeamCapacityDto(DateRange Period, IReadOnlyList<MemberCapacitySummary> Members)

MemberCapacitySummary(
  Guid UserId,
  int AvailableHours,
  int AllocatedHours,
  int OverloadHours,         // max(0, Allocated - Available)
  CapacityStatus Status,     // UnderUtilized | Normal | AtRisk | Overloaded
  IReadOnlyList<TaskSummaryDto> AssignedTasks)

MemberWorkloadDto(Guid UserId, IReadOnlyList<DailyWorkload> DailyBreakdown)
DailyWorkload(DateOnly Date, int AllocatedHours, IReadOnlyList<TaskSummaryDto> Tasks)
```

### F15 — Infrastructure Layer

- `src/Modules/Tasks/Tasks.Infrastructure/ReadStores/CapacityReadStore.cs` — implements `ICapacityReadStore`
  - Queries `tasks.Tasks` WHERE `DueDate` in range AND `AssignedUserId IS NOT NULL`
  - LEFT JOIN `org.MemberCapacityOverrides` for custom capacity hours
  - Returns aggregated `TeamCapacityDto`
- EF config: `org.MemberCapacityOverrides(MemberId PK, OrgId, HoursPerWeek)` — small table added to existing `OrganizationDbContext`

### F15 — API Layer

**Add to** `src/Modules/Tasks/Tasks.API/Controllers/TasksController.cs` or new `CapacityController.cs`:

```text
GET /api/v1/tasks/capacity              → GetTeamCapacityQuery  (?teamId=&from=&to=)
GET /api/v1/tasks/capacity/me           → GetMemberWorkloadQuery (?from=&to=)
PUT /api/v1/organizations/{id}/members/{userId}/capacity → SetMemberCapacityCommand
```

Requires `Permissions.TeamRead` for GET; `Permissions.OrganizationManage` for PUT.

### F15 — Migration

```powershell
.\tools\add-migration.ps1 -Module Organization -Name "AddMemberCapacityOverrides"
```

### F15 — Delivery Breakdown

1. **Scope:** Extends `Tasks` + `Organization` modules. No new module. In-scope: workload matrix per team/sprint, overload highlighting, per-member capacity override (hours/week), daily breakdown. Out-of-scope: leave time deduction from capacity (requires F4 integration), billable vs non-billable split.
2. **Domain:** No new aggregates. `MemberCapacityOverride` entity in Organization module (MemberId, OrgId, HoursPerWeek). Read models only for workload data.
3. **Application slices:** `ICapacityReadStore` interface; 2 queries (GetTeamCapacity, GetMemberWorkload); 1 command (SetMemberCapacity → admin only, upserts override). DTOs: `TeamCapacityDto`, `MemberCapacitySummary`, `MemberWorkloadDto`, `DailyWorkload`.
4. **Infrastructure:** `CapacityReadStore` (SQL query on `tasks.Tasks` WHERE DueDate in range, LEFT JOIN `org.MemberCapacityOverrides`). EF adds `org.MemberCapacityOverrides` table to existing `OrganizationDbContext`.
5. **API contracts:** 3 endpoints (`GET /api/v1/tasks/capacity`, `GET /api/v1/tasks/capacity/me`, `PUT /api/v1/organizations/{id}/members/{userId}/capacity`). `Permissions.TeamRead` for GET, `Permissions.OrganizationManage` for PUT.
6. **Background & integration:** None. Queries are on-demand against live task data.
7. **Observability & security:** Log slow capacity queries (> 500ms). Guard: managers only see team members in their org. Protect member HoursPerWeek value — not a public field.
8. **Rollout:** `add-migration.ps1 -Module Organization -Name AddMemberCapacityOverrides`. Feature flag `tasks.capacity_planning.enabled`. Smoke test: `GET /api/v1/tasks/capacity?from=2026-06-01&to=2026-06-14` → returns `TeamCapacityDto`.

---

## 18. Feature F16 — No-Code Rule Engine

### F16 — Overview

Provides the **core rule execution engine** as the `Automation` module MVP. F16 covers basic Trigger → Condition → Action workflows targeting task and notification scenarios, with a limited but practical set of trigger and action types. **F27 (AI Automation Builder)** extends this same module with AI-suggested rules, natural language rule creation, webhook actions, and a wider set of cross-module triggers.

> **Relationship to F27:** F16 builds the `Automation` module (domain, infrastructure engine, REST API). F27 is an incremental enhancement layer on top — no separate module needed. Implement F16 first; the same `AutomationRule` aggregate and database schema are extended in F27.

### F16 — New Module Structure

```text
src/Modules/Automation/
  Automation.API/
  Automation.Application/
  Automation.Domain/
  Automation.Infrastructure/
```

### F16 — Domain Layer

**File:** `src/Modules/Automation/Automation.Domain/Aggregates/AutomationRule.cs`

```text
AutomationRule (aggregate root)
  AutomationRuleId Id
  Guid OrganizationId
  string Name
  bool IsEnabled
  AutomationTrigger Trigger           // value object
  IReadOnlyList<AutomationCondition> Conditions
  IReadOnlyList<AutomationAction> Actions
  int RunCount
  DateTime? LastRunAt
  DateTime CreatedAt

  Methods:
    static Result<AutomationRule> Create(orgId, name, trigger, conditions, actions, utcNow)
    Result Enable()
    Result Disable()
    Result RecordRun(utcNow)
```

**F16 Trigger types (MVP — enforced by validator):**

```text
TaskStatusChanged | TaskAssigned | TaskDueDateApproaching | MeetingCreated | LeaveRequestSubmitted
```

**F16 Condition types (MVP):**

```text
TaskPriorityEquals | TaskAssigneeEquals | TaskProjectEquals | TimeOfDay | DayOfWeek
```

**F16 Action types (MVP):**

```text
SendNotification | UpdateTaskStatus | AssignTask | PostChatMessage | CreateTask
```

> F27 adds: `CallWebhook`, `UpdateOkrProgress`, AI-suggested conditions, NLP-to-rule parser, and broader module triggers.

### F16 — Application Layer

**Commands:**

| File                                                                    | Purpose                                                                                                                                                |
| ----------------------------------------------------------------------- | ------------------------------------------------------------------------------------------------------------------------------------------------------ |
| `Commands/CreateAutomationRule/CreateAutomationRuleCommand.cs`          | `record CreateAutomationRuleCommand(string Name, TriggerDto Trigger, List<ConditionDto> Conditions, List<ActionDto> Actions) : ICommand<Result<Guid>>` |
| `Commands/CreateAutomationRule/CreateAutomationRuleCommandValidator.cs` | Max 20 rules per org (free tier); trigger/action types must be from F16 allowed list                                                                   |
| `Commands/ToggleAutomationRule/ToggleAutomationRuleCommand.cs`          | Enable/disable                                                                                                                                         |
| `Commands/DeleteAutomationRule/DeleteAutomationRuleCommand.cs`          | Soft delete                                                                                                                                            |

**Service:** `src/Modules/Automation/Automation.Application/Services/IAutomationEngine.cs`

```csharp
Task EvaluateAsync(string triggerType, Guid orgId, IDictionary<string, object> triggerContext, CancellationToken ct);
```

**Integration Event Handlers** for each F16 trigger type (all extend `IdempotentDomainEventHandler<T>`):

| File                                           | Trigger                            |
| ---------------------------------------------- | ---------------------------------- |
| `Events/TaskStatusChangedAutomationHandler.cs` | `TaskStatusChangedDomainEvent`     |
| `Events/TaskAssignedAutomationHandler.cs`      | `TaskAssignedDomainEvent`          |
| `Events/MeetingCreatedAutomationHandler.cs`    | `MeetingCreatedDomainEvent`        |
| `Events/LeaveSubmittedAutomationHandler.cs`    | `LeaveRequestSubmittedDomainEvent` |

**Scheduled Job:** `src/WorkHub.OutboxWorker/Handlers/DueDateApproachingAutomationHandler.cs`

```text
Implements IScheduledJobHandler
Schedule: every 1 hour
Logic: Find tasks with DueDate = tomorrow → call IAutomationEngine.EvaluateAsync("TaskDueDateApproaching", orgId, context)
```

### F16 — Infrastructure Layer

- `src/Modules/Automation/Automation.Infrastructure/EF/AutomationDbContext.cs` — schema `"automation"`, `DbSet<AutomationRule>`
- `src/Modules/Automation/Automation.Infrastructure/Services/AutomationEngine.cs`:

  ```text
  1. Load enabled rules for triggerType + orgId (indexed query)
  2. Deserialize each condition from ConfigJson → typed condition evaluator
  3. Evaluate all conditions against triggerContext dictionary
  4. If all pass → execute actions in declared order
     Fast (inline): SendNotification, UpdateTaskStatus, AssignTask
     Async (via outbox message): PostChatMessage, CreateTask
  5. Call rule.RecordRun(utcNow) → save
  ```

- `src/Modules/Automation/Automation.Infrastructure/Services/ActionExecutors/` — one class per action type, registered via DI factory

### F16 — API Layer

**Controller:** `src/Modules/Automation/Automation.API/Controllers/AutomationController.cs`

```text
POST   /api/v1/automation/rules              → CreateAutomationRuleCommand
GET    /api/v1/automation/rules              → GetAutomationRulesQuery
PUT    /api/v1/automation/rules/{id}/toggle  → ToggleAutomationRuleCommand
DELETE /api/v1/automation/rules/{id}         → DeleteAutomationRuleCommand
GET    /api/v1/automation/triggers           → GetAvailableTriggersQuery  (returns F16 trigger list for UI builder)
GET    /api/v1/automation/actions            → GetAvailableActionsQuery   (returns F16 action list for UI builder)
```

**Module wiring:** `src/Modules/Automation/Automation.API/AutomationModule.cs`

### F16 — Migration

```powershell
.\tools\add-migration.ps1 -Module Automation -Name "AddAutomationRuleTables"
```

### F16 — Delivery Breakdown

1. **Scope:** New `Automation` module (MVP core engine). In-scope: Trigger → Condition → Action rules for F16 MVP trigger/action set (5 triggers, 5 condition types, 5 action types). Out-of-scope: AI-suggested rules (F27), webhook action type (F27), natural language rule creation (F27), cross-module triggers beyond F16 set.
2. **Domain:** `AutomationRule` aggregate root (trigger, conditions list, actions list, IsEnabled, RunCount); `AutomationTrigger`/`AutomationCondition`/`AutomationAction` value objects storing typed config as JSON. Methods: Create, Enable, Disable, RecordRun.
3. **Application slices:** 3 commands (CreateAutomationRule, ToggleAutomationRule, DeleteAutomationRule), 2 queries (GetAutomationRules, GetAvailableTriggersActions), `IAutomationEngine` interface, 4 integration event handlers (one per trigger type, extend `IdempotentDomainEventHandler<T>`).
4. **Infrastructure:** `AutomationDbContext` schema `automation`, `AutomationEngine` (load matching rules → evaluate conditions → execute actions). Action executors registered via DI factory (`/Services/ActionExecutors/`). DueDateApproaching handler → scheduled job every 1 hour.
5. **API contracts:** 6 endpoints on `AutomationController`. Max 20 rules per org (free tier enforced in validator). Trigger/action type values validated against F16 allowed list.
6. **Background & integration:** `DueDateApproachingAutomationHandler` `IScheduledJobHandler` every 1 hour. All integration event handlers are idempotent. Slow actions (PostChatMessage, CreateTask) enqueued via outbox.
7. **Observability & security:** Log every rule evaluation with `RuleId`, `TriggerType`, `OrgId`, condition result, actions executed. Never allow `CallWebhook` in F16 (F27 adds it) to prevent SSRF risk at MVP stage. Validate action targets are within same org.
8. **Rollout:** `add-migration.ps1 -Module Automation -Name AddAutomationRuleTables`. Register `AutomationModule`. Feature flag `automation.rules.enabled`. Smoke test: create rule on `TaskStatusChanged` trigger → update a task → verify action fired.

---

## 19. Feature F17 — AI Organizational Brain (Knowledge Graph)

### F17 — Overview

New bounded context `KnowledgeGraph`. Every chat message, task, meeting note, and wiki document is vectorised and stored in a semantic index. Users query the AI to retrieve institutional knowledge across all contexts — replacing tribal knowledge with searchable organisational memory.

### F17 — New Module Structure

```text
src/Modules/KnowledgeGraph/
  KnowledgeGraph.API/
  KnowledgeGraph.Application/
  KnowledgeGraph.Domain/
  KnowledgeGraph.Infrastructure/
```

### F17 — Domain Layer

**File:** `src/Modules/KnowledgeGraph/KnowledgeGraph.Domain/Entities/KnowledgeEntry.cs`

```csharp
KnowledgeEntry
  Guid Id
  Guid OrganizationId
  KnowledgeSourceType SourceType   // ChatMessage | Task | MeetingNote | WikiDocument
  Guid SourceId                    // FK to source entity in its own module
  string ContentHash               // SHA-256 — detect stale entries
  DateTime IndexedAt
  DateTime? UpdatedAt
  bool IsActive
```

**File:** `src/Modules/KnowledgeGraph/KnowledgeGraph.Domain/Repositories/IKnowledgeEntryRepository.cs`

```csharp
Task<KnowledgeEntry?> GetBySourceAsync(KnowledgeSourceType type, Guid sourceId, CancellationToken ct);
Task UpsertAsync(KnowledgeEntry entry, CancellationToken ct);
Task DeactivateBySourceAsync(KnowledgeSourceType type, Guid sourceId, CancellationToken ct);
```

### F17 — Application Layer

**Queries:**

| File                                                     | Purpose                                                                                                       |
| -------------------------------------------------------- | ------------------------------------------------------------------------------------------------------------- |
| `Queries/SearchKnowledge/SearchKnowledgeQuery.cs`        | `record SearchKnowledgeQuery(string Question, int MaxResults = 5) : IQuery<Result<KnowledgeSearchResultDto>>` |
| `Queries/SearchKnowledge/SearchKnowledgeQueryHandler.cs` | Calls `IKnowledgeSearchService.SearchAsync` → returns top-N results with AI-generated summary                 |

**Service:** `src/Modules/KnowledgeGraph/KnowledgeGraph.Application/Services/IKnowledgeSearchService.cs`

```csharp
Task<KnowledgeSearchResultDto> SearchAsync(Guid orgId, string question, int maxResults, CancellationToken ct);
Task IndexAsync(KnowledgeIndexRequest request, CancellationToken ct);
Task RemoveAsync(KnowledgeSourceType type, Guid sourceId, CancellationToken ct);
```

**DTOs:**

```text
KnowledgeSearchResultDto(string AiSummary, IReadOnlyList<KnowledgeSnippetDto> Sources)
KnowledgeSnippetDto(KnowledgeSourceType SourceType, Guid SourceId, string Excerpt, double RelevanceScore)
KnowledgeIndexRequest(Guid OrgId, KnowledgeSourceType SourceType, Guid SourceId, string Content, DateTime ContentDate)
```

**Integration Event Handlers** (all extend `IdempotentDomainEventHandler<TEvent>`):

| File                                              | Trigger                                                   |
| ------------------------------------------------- | --------------------------------------------------------- |
| `Events/TaskCreatedKnowledgeIndexHandler.cs`      | `TaskCreatedDomainEvent` → index task title + description |
| `Events/MessageSentKnowledgeIndexHandler.cs`      | `MessageSentDomainEvent` → index message content          |
| `Events/WikiPageUpdatedKnowledgeIndexHandler.cs`  | `WikiPageUpdatedDomainEvent` → re-index page content      |
| `Events/MeetingNoteSavedKnowledgeIndexHandler.cs` | `MeetingNotesSavedIntegrationEvent` → index meeting notes |

### F17 — Infrastructure Layer

- `src/Modules/KnowledgeGraph/KnowledgeGraph.Infrastructure/EF/KnowledgeGraphDbContext.cs` — schema `"knowledge"`, `DbSet<KnowledgeEntry>`
- `src/Modules/KnowledgeGraph/KnowledgeGraph.Infrastructure/Services/KnowledgeSearchService.cs`:

  ```text
  1. Generate embedding for question via OpenAI text-embedding-3-small (1536 dims)
  2. kNN vector search in Elasticsearch (k=20 candidates per org)
  3. Re-rank by recency + cosine similarity score
  4. Take top N, fetch source excerpts
  5. Compose prompt with context snippets → GPT-4o-mini → AiSummary
  6. Return AiSummary + source references
  ```

- `src/Modules/KnowledgeGraph/KnowledgeGraph.Infrastructure/Services/EmbeddingService.cs` — wraps `OpenAI` official SDK or `Azure.AI.OpenAI`
- **NuGet:** `OpenAI` or `Azure.AI.OpenAI`; `NEST` already present

**Elasticsearch index mapping (dense_vector):**

```json
{
  "mappings": {
    "properties": {
      "orgId": { "type": "keyword" },
      "content": { "type": "text" },
      "embedding": {
        "type": "dense_vector",
        "dims": 1536,
        "index": true,
        "similarity": "cosine"
      },
      "sourceType": { "type": "keyword" },
      "sourceId": { "type": "keyword" },
      "contentDate": { "type": "date" }
    }
  }
}
```

### F17 — API Layer

**Controller:** `src/Modules/KnowledgeGraph/KnowledgeGraph.API/Controllers/KnowledgeController.cs`

```text
POST /api/v1/knowledge/search   → SearchKnowledgeQuery
GET  /api/v1/knowledge/queries  → GetKnowledgeQueryHistoryQuery
```

**Module wiring:** `src/Modules/KnowledgeGraph/KnowledgeGraph.API/KnowledgeGraphModule.cs`

### F17 — Migration

```powershell
.\tools\add-migration.ps1 -Module KnowledgeGraph -Name "AddKnowledgeEntryTables"
```

### F17 — Delivery Breakdown

1. **Scope:** New `KnowledgeGraph` module. In-scope: vector indexing of chat messages, tasks, meeting notes, wiki documents; semantic search with AI-generated summary; content hash dedup for stale detection. Out-of-scope: access-control per-source (inherits org-boundary), real-time indexing latency SLA < 1s.
2. **Domain:** `KnowledgeEntry` entity (sourceType, sourceId, contentHash, IndexedAt, IsActive), `IKnowledgeEntryRepository`. No aggregate required — entries are managed via repository directly.
3. **Application slices:** 1 query (SearchKnowledgeQuery → `KnowledgeSearchResultDto`), `IKnowledgeSearchService` interface, 4 integration event handlers (TaskCreated, MessageSent, WikiPageUpdated, MeetingNotesSaved — all extend `IdempotentDomainEventHandler<T>`).
4. **Infrastructure:** `KnowledgeGraphDbContext` schema `knowledge`, `KnowledgeSearchService` (OpenAI embeddings → Elasticsearch kNN vector search → GPT-4o-mini summary), `EmbeddingService`. ES index mapping with `dense_vector` (1536 dims, cosine). NuGet: `OpenAI`/`Azure.AI.OpenAI`.
5. **API contracts:** 2 endpoints (`POST /api/v1/knowledge/search`, `GET /api/v1/knowledge/queries`). Org-scoped: results only from requester's org. Rate-limit AI search calls per org.
6. **Background & integration:** All 4 event handlers triggered via outbox (async, idempotent). `RemoveAsync` called on delete events to deactivate stale entries.
7. **Observability & security:** Log AI search latency, embedding token count, kNN match count. Never index BCC recipients or private message content without consent flag. Org boundary strictly enforced in kNN query filter.
8. **Rollout:** `add-migration.ps1 -Module KnowledgeGraph -Name AddKnowledgeEntryTables`. Create ES index `knowledge-{orgId}` on first org query. Feature flag `knowledge.search.enabled`. Smoke test: index a task → `POST /api/v1/knowledge/search` with related question → returns non-empty sources.

---

## 20. Feature F18 — Collaborative Documents / Wiki

### F18 — Overview

New bounded context `Wiki`. Block-based document model persisted server-side; real-time collaborative editing via operational transform deltas relayed through SignalR. Replaces Notion for internal documentation. Documents support embedded task links, @mentions, and code blocks.

### F18 — New Module Structure

```text
src/Modules/Wiki/
  Wiki.API/
  Wiki.Application/
  Wiki.Domain/
  Wiki.Infrastructure/
```

### F18 — Domain Layer

**File:** `src/Modules/Wiki/Wiki.Domain/Aggregates/WikiPage.cs`

```csharp
WikiPage (aggregate root)
  WikiPageId Id
  Guid OrganizationId
  Guid? ParentPageId       // tree structure
  string Title             // max 200 chars
  string Slug              // URL-friendly, unique per org
  WikiPageStatus Status    // Draft | Published | Archived
  Guid CreatedByUserId
  Guid LastEditedByUserId
  DateTime CreatedAt
  DateTime UpdatedAt
  int Version              // optimistic concurrency

  Methods:
    static Result<WikiPage> Create(orgId, title, createdByUserId, parentPageId?, utcNow)
    Result Update(title, lastEditedByUserId, utcNow)
    Result Publish(utcNow)
    Result Archive(utcNow)
```

**File:** `src/Modules/Wiki/Wiki.Domain/Entities/WikiPageBlock.cs`

```csharp
WikiPageBlock
  Guid Id
  WikiPageId PageId
  WikiBlockType Type   // Paragraph | Heading1-3 | BulletList | NumberedList |
                       // CodeBlock | Quote | Divider | Image | TaskEmbed | Callout
  string Content       // JSON — block-specific content
  int Order
  DateTime UpdatedAt
```

**File:** `src/Modules/Wiki/Wiki.Domain/Entities/WikiPageVersion.cs`

```csharp
WikiPageVersion
  Guid Id
  WikiPageId PageId
  int Version
  string SnapshotJson     // full block content at this version
  Guid EditedByUserId
  DateTime SavedAt
```

**Domain Events:**

- `WikiPageCreatedDomainEvent(WikiPageId, OrganizationId, Title)`
- `WikiPageUpdatedDomainEvent(WikiPageId, OrganizationId, EditorUserId, Version)`
- `WikiPagePublishedDomainEvent(WikiPageId, OrganizationId)`

### F18 — Application Layer

**Commands:**

| File                                                                  | Purpose                                                                                                                            |
| --------------------------------------------------------------------- | ---------------------------------------------------------------------------------------------------------------------------------- |
| `Commands/CreateWikiPage/CreateWikiPageCommand.cs`                    | `record CreateWikiPageCommand(string Title, Guid? ParentPageId) : ICommand<Result<Guid>>`                                          |
| `Commands/CreateWikiPage/CreateWikiPageCommandHandler.cs`             | Creates `WikiPage` aggregate + empty initial block; saves                                                                          |
| `Commands/UpdateWikiPageBlocks/UpdateWikiPageBlocksCommand.cs`        | `record UpdateWikiPageBlocksCommand(Guid PageId, IReadOnlyList<WikiBlockDto> Blocks, int ExpectedVersion) : ICommand<Result<int>>` |
| `Commands/UpdateWikiPageBlocks/UpdateWikiPageBlocksCommandHandler.cs` | Validates version (optimistic concurrency), saves blocks, increments version, snapshots every 10 versions                          |
| `Commands/PublishWikiPage/PublishWikiPageCommand.cs`                  | Draft → Published                                                                                                                  |
| `Commands/ArchiveWikiPage/ArchiveWikiPageCommand.cs`                  | Archives page                                                                                                                      |
| `Commands/MoveWikiPage/MoveWikiPageCommand.cs`                        | Changes `ParentPageId`                                                                                                             |

**Queries:**

| File                                                    | Purpose                                                                        |
| ------------------------------------------------------- | ------------------------------------------------------------------------------ |
| `Queries/GetWikiPage/GetWikiPageQuery.cs`               | `record GetWikiPageQuery(string SlugOrId) : IQuery<Result<WikiPageDetailDto>>` |
| `Queries/GetWikiTree/GetWikiTreeQuery.cs`               | Page hierarchy for org (`ICachedQuery`, TTL 5 min)                             |
| `Queries/SearchWikiPages/SearchWikiPagesQuery.cs`       | Full-text search via Elasticsearch                                             |
| `Queries/GetWikiPageHistory/GetWikiPageHistoryQuery.cs` | List versions for a page                                                       |

### F18 — Infrastructure Layer

- `src/Modules/Wiki/Wiki.Infrastructure/EF/WikiDbContext.cs` — schema `"wiki"`, `DbSet<WikiPage>`, `DbSet<WikiPageBlock>`, `DbSet<WikiPageVersion>`
- `src/Modules/Wiki/Wiki.Infrastructure/Repositories/WikiPageRepository.cs`
- `src/Modules/Wiki/Wiki.Infrastructure/ReadStores/WikiReadStore.cs` — implements `IWikiReadStore`

### F18 — API Layer

**REST Controller:** `src/Modules/Wiki/Wiki.API/Controllers/WikiController.cs`

```text
POST   /api/v1/wiki/pages              → CreateWikiPageCommand
GET    /api/v1/wiki/pages              → GetWikiTreeQuery
GET    /api/v1/wiki/pages/{slugOrId}   → GetWikiPageQuery
PUT    /api/v1/wiki/pages/{id}/blocks  → UpdateWikiPageBlocksCommand
POST   /api/v1/wiki/pages/{id}/publish → PublishWikiPageCommand
DELETE /api/v1/wiki/pages/{id}         → ArchiveWikiPageCommand
GET    /api/v1/wiki/pages/{id}/history → GetWikiPageHistoryQuery
GET    /api/v1/wiki/search             → SearchWikiPagesQuery
```

**SignalR Hub:** `src/Modules/Wiki/Wiki.API/Hubs/WikiCollaborationHub.cs`

```csharp
[Authorize]
public sealed class WikiCollaborationHub : Hub
{
    Task JoinPage(string pageId);    // join editing session → sends "UserJoined" to others
    Task LeavePage(string pageId);   // "UserLeft"
    Task BroadcastOperation(string pageId, string operationJson);  // OT delta relay → "OperationApplied"
}
```

Apply `HubRateLimitingFilter` — max 30 operations/second per connection.

**Module wiring:** `src/Modules/Wiki/Wiki.API/WikiModule.cs`

### F18 — Migration

```powershell
.\tools\add-migration.ps1 -Module Wiki -Name "AddWikiTables"
```

### F18 — Delivery Breakdown

1. **Scope:** New `Wiki` module. In-scope: block-based document model (paragraph, headings, code, task-embed, callout), tree hierarchy, optimistic concurrency versioning, version snapshots every 10 edits, full-text search via Elasticsearch, real-time collaborative editing relay via SignalR OT deltas. Out-of-scope: offline editing, comment threads on blocks, file embeds (use F14 for that).
2. **Domain:** `WikiPage` aggregate root (title, slug, status, version); `WikiPageBlock` entity (typed content JSON, order); `WikiPageVersion` entity (full snapshot). 3 domain events (Created, Updated, Published).
3. **Application slices:** 7 commands (CreateWikiPage, UpdateWikiPageBlocks, PublishWikiPage, ArchiveWikiPage, MoveWikiPage + validators), 4 queries (GetWikiPage, GetWikiTree with `ICachedQuery` TTL 5 min, SearchWikiPages, GetWikiPageHistory).
4. **Infrastructure:** `WikiDbContext` schema `wiki`, `WikiPageRepository`, `WikiReadStore`. `WikiCollaborationHub` SignalR hub (OT delta relay). `HubRateLimitingFilter` 30 ops/sec per connection.
5. **API contracts:** 8 REST endpoints + `WikiCollaborationHub` at `/hubs/wiki`. Optimistic concurrency: `ExpectedVersion` in `UpdateWikiPageBlocks` request. Auth: org member to read, creator/admin to archive.
6. **Background & integration:** `WikiPageUpdatedDomainEvent` → `WikiPageUpdatedKnowledgeIndexHandler` (if F17 is live) re-indexes content. No other background jobs.
7. **Observability & security:** Log page publish and archive with `EditorUserId`. Validate block `Content` JSON schema. Sanitize HTML in paragraph blocks to prevent XSS. Never expose raw block storage keys.
8. **Rollout:** `add-migration.ps1 -Module Wiki -Name AddWikiTables`. Register `WikiModule` + map `WikiCollaborationHub` in `WebApi/Program.cs`. Feature flag `wiki.enabled`. Smoke test: create page → update blocks → publish → `GET /api/v1/wiki/pages/{slug}`.

---

## 21. Feature F19 — Smart Employee Onboarding Flow

### F19 — Overview

Extends the `Organization` module. No new module. When a new member is added, an AI-generated onboarding plan is created: task checklist from templates (F8), suggested meetings, and a 30-day progress tracker. Managers see all active onboarding plans.

### F19 — Domain Changes (Organization module)

**File:** `src/Modules/Organization/Organization.Domain/Entities/OnboardingPlan.cs`

```csharp
OnboardingPlan
  Guid Id
  Guid OrganizationId
  Guid EmployeeUserId
  Guid? AssignedManagerId
  OnboardingStatus Status   // InProgress | Completed | Skipped
  DateTime StartDate
  DateTime? CompletedAt
  IReadOnlyList<OnboardingStep> Steps
```

**File:** `src/Modules/Organization/Organization.Domain/Entities/OnboardingStep.cs`

```csharp
OnboardingStep
  Guid Id
  string Title
  string? Description
  OnboardingStepType Type   // TaskAssignment | MeetingSchedule | DocumentRead | Quiz
  Guid? LinkedEntityId      // task ID, wiki page ID, etc.
  bool IsCompleted
  DateTime? CompletedAt
  int DayNumber             // target completion day (1–30)
```

**Domain Events:**

- `OnboardingPlanCreatedDomainEvent(OnboardingPlanId, EmployeeUserId, OrgId)`
- `OnboardingStepCompletedDomainEvent(OnboardingPlanId, StepId, EmployeeUserId)`

### F19 — Application Layer

**Commands:**

| File                                                                  | Purpose                                                                                                                                             |
| --------------------------------------------------------------------- | --------------------------------------------------------------------------------------------------------------------------------------------------- |
| `Commands/CreateOnboardingPlan/CreateOnboardingPlanCommand.cs`        | `record CreateOnboardingPlanCommand(Guid EmployeeUserId, Guid? TemplateId) : ICommand<Result<Guid>>`                                                |
| `Commands/CreateOnboardingPlan/CreateOnboardingPlanCommandHandler.cs` | If `TemplateId` provided → load task template (F8); else → call `IOnboardingPlanGenerator` (AI); creates tasks via `CreateTasksFromTemplateCommand` |
| `Commands/CompleteOnboardingStep/CompleteOnboardingStepCommand.cs`    | Mark step done; check if plan fully complete                                                                                                        |

**Queries:**

| File                                                            | Purpose                                                                                   |
| --------------------------------------------------------------- | ----------------------------------------------------------------------------------------- |
| `Queries/GetOnboardingPlan/GetOnboardingPlanQuery.cs`           | `record GetOnboardingPlanQuery(Guid? EmployeeUserId) : IQuery<Result<OnboardingPlanDto>>` |
| `Queries/GetOnboardingDashboard/GetOnboardingDashboardQuery.cs` | Manager view — all active plans in org                                                    |

**Service:** `src/Modules/Organization/Organization.Application/Services/IOnboardingPlanGenerator.cs`

```csharp
Task<IReadOnlyList<OnboardingStepSpec>> GeneratePlanAsync(Guid orgId, string roleName, CancellationToken ct);
// Uses OpenAI with org context to generate role-specific 30-day onboarding steps
```

**Integration Event Handler:** `src/Modules/Organization/Organization.Application/Events/MemberJoinedOnboardingHandler.cs`

- Listens for `MemberAddedToOrganizationDomainEvent`
- If org has onboarding enabled (via feature flag) → auto-calls `CreateOnboardingPlanCommand`
- Extends `IdempotentDomainEventHandler<MemberAddedToOrganizationDomainEvent>`

### F19 — Infrastructure Layer

- EF config: `org.OnboardingPlans`, `org.OnboardingSteps` tables within existing `OrganizationDbContext`
- `src/Modules/Organization/Organization.Infrastructure/Services/AiOnboardingPlanGenerator.cs` — implements `IOnboardingPlanGenerator` using OpenAI structured output

### F19 — API Layer

**Add to** `src/Modules/Organization/Organization.API/Controllers/OrganizationController.cs`:

```text
POST /api/v1/organizations/{id}/onboarding-plans                                      → CreateOnboardingPlanCommand
GET  /api/v1/organizations/{id}/onboarding-plans                                      → GetOnboardingDashboardQuery
GET  /api/v1/organizations/{id}/onboarding-plans/my                                   → GetOnboardingPlanQuery
PUT  /api/v1/organizations/{id}/onboarding-plans/{planId}/steps/{stepId}/complete     → CompleteOnboardingStepCommand
```

### F19 — Migration

```powershell
.\tools\add-migration.ps1 -Module Organization -Name "AddOnboardingPlanTables"
```

### F19 — Delivery Breakdown

1. **Scope:** Extends `Organization` module. No new module. In-scope: auto-create onboarding plan on member join, 30-day step tracker, AI-generated or template-based steps, manager dashboard of active plans, step completion. Out-of-scope: quiz steps, automated scheduling of suggested meetings (manual for MVP).
2. **Domain:** `OnboardingPlan` entity (orgId, employeeUserId, status, steps); `OnboardingStep` entity (type, linkedEntityId, dayNumber, IsCompleted). Domain events `OnboardingPlanCreatedDomainEvent`, `OnboardingStepCompletedDomainEvent`.
3. **Application slices:** 2 commands (CreateOnboardingPlan, CompleteOnboardingStep), 2 queries (GetOnboardingPlan, GetOnboardingDashboard for managers), `IOnboardingPlanGenerator` interface. `MemberJoinedOnboardingHandler` (extends `IdempotentDomainEventHandler<MemberAddedToOrganizationDomainEvent>`).
4. **Infrastructure:** EF config `org.OnboardingPlans` + `org.OnboardingSteps` in existing `OrganizationDbContext`. `AiOnboardingPlanGenerator` uses OpenAI structured output with org role context.
5. **API contracts:** 4 endpoints on `OrganizationController`. Manager/admin only for dashboard. Employee can only view their own plan and mark steps complete. Auto-creation gated by feature flag `org.onboarding.auto_create`.
6. **Background & integration:** `MemberJoinedOnboardingHandler` auto-triggers `CreateOnboardingPlanCommand` via outbox. When plan uses F8 task template, calls `CreateTasksFromTemplateCommand` cross-command.
7. **Observability & security:** Log plan creation with `EmployeeUserId` and `OrgId`. Never expose role/position info from AI plan generation in API responses beyond the step text. Guard: employees see only their own plan.
8. **Rollout:** `add-migration.ps1 -Module Organization -Name AddOnboardingPlanTables`. Feature flag `org.onboarding.enabled`. Smoke test: add member to org → `GET /api/v1/organizations/{id}/onboarding-plans/my` → plan created with steps.

---

## 22. Feature F20 — Built-in Time Tracking

### F20 — Overview

New module `TimeTracking`. Users start/stop a timer against a task or log time manually. Managers view team-level timesheets. Replaces Toggl/Clockify. Particularly valuable for agencies and client-billable work.

### F20 — New Module Structure

```text
src/Modules/TimeTracking/
  TimeTracking.API/
  TimeTracking.Application/
  TimeTracking.Domain/
  TimeTracking.Infrastructure/
```

### F20 — Domain Layer

**File:** `src/Modules/TimeTracking/TimeTracking.Domain/Aggregates/TimeEntry.cs`

```csharp
TimeEntry (aggregate root)
  TimeEntryId Id
  Guid UserId
  Guid OrganizationId
  Guid? TaskId             // optional — can track without linking
  string? Description
  DateTime StartedAt
  DateTime? StoppedAt      // null = timer running
  TimeSpan? ManualDuration // set when logging without timer
  bool IsBillable
  TimeEntryStatus Status   // Running | Stopped | Deleted

  Methods:
    static Result<TimeEntry> StartTimer(userId, orgId, taskId?, description?, utcNow)
    static Result<TimeEntry> LogManual(userId, orgId, taskId?, description, startedAt, duration, isBillable, utcNow)
    Result Stop(utcNow)
    Result Edit(description?, isBillable, utcNow)
    Result Delete(utcNow)
    TimeSpan Duration => StoppedAt.HasValue ? StoppedAt.Value - StartedAt : ManualDuration!.Value
```

**File:** `src/Modules/TimeTracking/TimeTracking.Domain/Repositories/ITimeEntryRepository.cs`

```csharp
Task<TimeEntry?> GetRunningByUserAsync(Guid userId, CancellationToken ct);
Task<IReadOnlyList<TimeEntry>> GetByUserAndDateRangeAsync(Guid userId, DateOnly from, DateOnly to, CancellationToken ct);
Task AddAsync(TimeEntry entry, CancellationToken ct);
Task UpdateAsync(TimeEntry entry, CancellationToken ct);
```

### F20 — Application Layer

**Commands:**

| File                                                 | Purpose                                                                                                                                             |
| ---------------------------------------------------- | --------------------------------------------------------------------------------------------------------------------------------------------------- |
| `Commands/StartTimer/StartTimerCommand.cs`           | `record StartTimerCommand(Guid? TaskId, string? Description) : ICommand<Result<Guid>>`                                                              |
| `Commands/StartTimer/StartTimerCommandHandler.cs`    | Stops any currently running timer first, then starts new                                                                                            |
| `Commands/StopTimer/StopTimerCommand.cs`             | `record StopTimerCommand(Guid TimeEntryId) : ICommand<Result<TimeSpan>>` — returns duration                                                         |
| `Commands/LogTimeManually/LogTimeManuallyCommand.cs` | `record LogTimeManuallyCommand(Guid? TaskId, string? Description, DateTime StartedAt, TimeSpan Duration, bool IsBillable) : ICommand<Result<Guid>>` |
| `Commands/DeleteTimeEntry/DeleteTimeEntryCommand.cs` | Soft delete — own entries only                                                                                                                      |

**Queries:**

| File                                                | Purpose                                                                                 |
| --------------------------------------------------- | --------------------------------------------------------------------------------------- |
| `Queries/GetMyTimesheet/GetMyTimesheetQuery.cs`     | `record GetMyTimesheetQuery(DateOnly From, DateOnly To) : IQuery<Result<TimesheetDto>>` |
| `Queries/GetTeamTimesheet/GetTeamTimesheetQuery.cs` | Manager view — all team members, filterable                                             |
| `Queries/GetRunningTimer/GetRunningTimerQuery.cs`   | Current running timer for user (for header display)                                     |

**DTO:** `TimesheetDto(IReadOnlyList<TimeEntryDto> Entries, TimeSpan TotalDuration, TimeSpan BillableDuration)`

### F20 — Infrastructure Layer

- `src/Modules/TimeTracking/TimeTracking.Infrastructure/EF/TimeTrackingDbContext.cs` — schema `"timetracking"`, `DbSet<TimeEntry>`
- `src/Modules/TimeTracking/TimeTracking.Infrastructure/Repositories/TimeEntryRepository.cs`

### F20 — API Layer

**Controller:** `src/Modules/TimeTracking/TimeTracking.API/Controllers/TimeTrackingController.cs`

```text
POST   /api/v1/time/start         → StartTimerCommand
POST   /api/v1/time/{id}/stop     → StopTimerCommand
POST   /api/v1/time/log           → LogTimeManuallyCommand
DELETE /api/v1/time/{id}          → DeleteTimeEntryCommand
GET    /api/v1/time/my            → GetMyTimesheetQuery  (?from=&to=)
GET    /api/v1/time/running       → GetRunningTimerQuery
GET    /api/v1/time/team          → GetTeamTimesheetQuery  (Manager/Admin only)
```

**Module wiring:** `src/Modules/TimeTracking/TimeTracking.API/TimeTrackingModule.cs`

### F20 — Migration

```powershell
.\tools\add-migration.ps1 -Module TimeTracking -Name "AddTimeTrackingTables"
```

### F20 — Delivery Breakdown

1. **Scope:** New `TimeTracking` module. In-scope: start/stop timer, manual log, delete entry, personal timesheet, team timesheet (manager view), running timer indicator, billable flag. Out-of-scope: invoice generation, client billing export, Toggl/Harvest import (use F23 for import).
2. **Domain:** `TimeEntry` aggregate root (userId, orgId, taskId?, startedAt, stoppedAt, manualDuration, isBillable, status). Methods: `StartTimer`, `LogManual`, `Stop`, `Edit`, `Delete`. Computed property `Duration`.
3. **Application slices:** 4 commands (StartTimer — auto-stops any running timer first, StopTimer, LogTimeManually, DeleteTimeEntry), 3 queries (GetMyTimesheet, GetTeamTimesheet, GetRunningTimer), `ITimeEntryRepository`.
4. **Infrastructure:** `TimeTrackingDbContext` schema `timetracking`, `TimeEntryRepository` (with `GetRunningByUserAsync`). No external services.
5. **API contracts:** 7 REST endpoints on `TimeTrackingController`. Guard: only owner can delete own entries. Manager/admin required for `GetTeamTimesheet`. Return `Duration` as `TimeSpan` in DTO.
6. **Background & integration:** `RetentionCleanupOrchestrator` should prune soft-deleted entries older than configurable retention period. No integration events for MVP.
7. **Observability & security:** Log timer start/stop with `UserId`, `TaskId`, `Duration`. Do not allow negative duration entries (enforced in domain). Guard team timesheet to org members only.
8. **Rollout:** `add-migration.ps1 -Module TimeTracking -Name AddTimeTrackingTables`. Register `TimeTrackingModule`. Feature flag `timetracking.enabled`. Smoke test: `POST /api/v1/time/start` → `GET /api/v1/time/running` → `POST /api/v1/time/{id}/stop`.

---

## 23. Feature F21 — Client / Guest Portal

### F21 — Overview

New module `ClientPortal`. Organisations share a scoped, read-mostly view of project progress with external clients. Guests access via a signed invitation link — no full WorkHub account required. Guest actions are restricted to viewing, commenting, and approving deliverables. Viral mechanic: "Powered by WorkHub" badge on free tier.

### F21 — New Module Structure

```text
src/Modules/ClientPortal/
  ClientPortal.API/
  ClientPortal.Application/
  ClientPortal.Domain/
  ClientPortal.Infrastructure/
```

### F21 — Domain Layer

**File:** `src/Modules/ClientPortal/ClientPortal.Domain/Aggregates/ClientPortalProject.cs`

```csharp
ClientPortalProject (aggregate root)
  ClientPortalProjectId Id
  Guid OrganizationId
  string Name
  string Slug                           // unique per org: /portal/{orgSlug}/{slug}
  IReadOnlyList<Guid> LinkedTaskProjectIds
  IReadOnlyList<Guid> LinkedWikiPageIds
  ClientPortalStatus Status             // Active | Archived
  DateTime CreatedAt

  Methods:
    static Result<ClientPortalProject> Create(orgId, name, slug, utcNow)
    Result AddLinkedProject(taskProjectId)
    Result ShareWikiPage(wikiPageId)
    Result Archive()
```

**File:** `src/Modules/ClientPortal/ClientPortal.Domain/Entities/GuestInvite.cs`

```csharp
GuestInvite
  Guid Id
  ClientPortalProjectId PortalProjectId
  string Email
  string InviteTokenHash   // SHA-256 of signed invite token
  GuestRole Role           // Viewer | Commenter | Approver
  DateTime ExpiresAt
  DateTime? AcceptedAt
  bool IsRevoked
```

**Domain Events:**

- `GuestInvitedDomainEvent(PortalProjectId, Email, GuestRole)`
- `GuestAccessRevokedDomainEvent(PortalProjectId, GuestId)`

### F21 — Application Layer

**Commands:**

| File                                                         | Purpose                                                                                                                         |
| ------------------------------------------------------------ | ------------------------------------------------------------------------------------------------------------------------------- |
| `Commands/CreatePortalProject/CreatePortalProjectCommand.cs` | `record CreatePortalProjectCommand(string Name, string Slug) : ICommand<Result<Guid>>`                                          |
| `Commands/InviteGuest/InviteGuestCommand.cs`                 | `record InviteGuestCommand(Guid PortalProjectId, string Email, GuestRole Role) : ICommand<Result<string>>` — returns invite URL |
| `Commands/RevokeGuestAccess/RevokeGuestAccessCommand.cs`     | Invalidates invite token hash                                                                                                   |
| `Commands/GuestAddComment/GuestAddCommentCommand.cs`         | Guest comment on a task — no internal note access                                                                               |

**Queries:**

| File                                                  | Purpose                                                 |
| ----------------------------------------------------- | ------------------------------------------------------- |
| `Queries/GetPortalView/GetPortalViewQuery.cs`         | Scoped project view — only guest-visible tasks and docs |
| `Queries/GetPortalProjects/GetPortalProjectsQuery.cs` | All portal projects for an org                          |

**Auth:** Guest JWT issued from `GuestTokenService` — short-lived (7 days), scoped to portal only, separate from WorkHub user JWTs.

### F21 — Infrastructure Layer

- `src/Modules/ClientPortal/ClientPortal.Infrastructure/EF/ClientPortalDbContext.cs` — schema `"portal"`
- `src/Modules/ClientPortal/ClientPortal.Infrastructure/Services/GuestTokenService.cs` — issues/validates guest JWTs using `IDataProtectionProvider`

### F21 — API Layer

**Internal (org members):** `src/Modules/ClientPortal/ClientPortal.API/Controllers/PortalManagementController.cs`

```text
POST   /api/v1/portal/projects                        → CreatePortalProjectCommand
GET    /api/v1/portal/projects                        → GetPortalProjectsQuery
POST   /api/v1/portal/projects/{id}/invite            → InviteGuestCommand
DELETE /api/v1/portal/projects/{id}/guests/{guestId}  → RevokeGuestAccessCommand
```

**Guest (external):** `src/Modules/ClientPortal/ClientPortal.API/Controllers/GuestPortalController.cs`

```text
GET  /api/v1/portal/view/{slug}                         → GetPortalViewQuery         [GuestAuth]
POST /api/v1/portal/view/{slug}/tasks/{id}/comment      → GuestAddCommentCommand     [GuestAuth]
```

**Module wiring:** `src/Modules/ClientPortal/ClientPortal.API/ClientPortalModule.cs`

### F21 — Migration

```powershell
.\tools\add-migration.ps1 -Module ClientPortal -Name "AddClientPortalTables"
```

### F21 — Delivery Breakdown

1. **Scope:** New `ClientPortal` module. In-scope: create portal project, link tasks/wiki pages, invite guests via signed link (Viewer/Commenter/Approver roles), guest JWT, guest comment on tasks. Out-of-scope: guest file upload, guest meeting join, two-way task editing by guests.
2. **Domain:** `ClientPortalProject` aggregate root (slug, linkedTaskProjectIds, linkedWikiPageIds, status); `GuestInvite` entity (email, tokenHash, role, expiresAt, IsRevoked). Domain events `GuestInvitedDomainEvent`, `GuestAccessRevokedDomainEvent`.
3. **Application slices:** 4 commands (CreatePortalProject, InviteGuest → returns invite URL, RevokeGuestAccess, GuestAddComment), 2 queries (GetPortalView — scoped read-only, GetPortalProjects). `GuestTokenService` for issue/validate guest JWTs.
4. **Infrastructure:** `ClientPortalDbContext` schema `portal`, `GuestTokenService` (short-lived JWT, 7-day, portal-scoped, via `IDataProtectionProvider`). Invite token: SHA-256 hash stored; plaintext only in emailed URL.
5. **API contracts:** Internal (`/api/v1/portal/projects` CRUD, invite/revoke). Guest (`/api/v1/portal/view/{slug}` GET, `/tasks/{id}/comment` POST) — separate controller, `[GuestAuth]` policy. Viral: free-tier response includes `ShowPoweredByBadge = true`.
6. **Background & integration:** Expired `GuestInvite` tokens auto-expired by TTL check in `GuestTokenService`. No outbox events required for MVP.
7. **Observability & security:** Log guest access with `GuestEmail`, `PortalSlug`, `Role`. Guest JWT scoped to portal only — cannot access WorkHub user APIs. Validate invite token expiry on every guest request. Rate-limit guest comment endpoint.
8. **Rollout:** `add-migration.ps1 -Module ClientPortal -Name AddClientPortalTables`. Register `ClientPortalModule`. Feature flag `portal.enabled`. Smoke test: create portal → generate invite → access `/api/v1/portal/view/{slug}` with guest JWT → 200.

---

## 24. Feature F22 — OKR & Goals Framework

### F22 — Overview

New module `Goals`. Organisations define Objectives with measurable Key Results. Tasks contribute to Key Result progress automatically when completed. Replaces Lattice/Weekdone for teams already using WorkHub.

### F22 — New Module Structure

```text
src/Modules/Goals/
  Goals.API/
  Goals.Application/
  Goals.Domain/
  Goals.Infrastructure/
```

### F22 — Domain Layer

**File:** `src/Modules/Goals/Goals.Domain/Aggregates/Objective.cs`

```csharp
Objective (aggregate root)
  ObjectiveId Id
  Guid OrganizationId
  Guid? TeamId             // null = org-level objective
  Guid OwnerUserId
  string Title             // max 200 chars
  string? Description
  ObjectivePeriod Period   // Q1-2026 | H1-2026 | FY-2026
  ObjectiveStatus Status   // OnTrack | AtRisk | OffTrack | Completed | Cancelled
  IReadOnlyList<KeyResult> KeyResults
  DateTime CreatedAt

  Methods:
    static Result<Objective> Create(orgId, teamId?, ownerUserId, title, period, utcNow)
    Result AddKeyResult(title, targetValue, unit, type)
    Result UpdateKeyResultProgress(keyResultId, currentValue, utcNow)
    Result Complete(utcNow)
    double OverallProgress  // average of KR progress %
```

**File:** `src/Modules/Goals/Goals.Domain/Entities/KeyResult.cs`

```csharp
KeyResult
  KeyResultId Id
  ObjectiveId ObjectiveId
  string Title
  KeyResultType Type         // Numeric | Percentage | Binary | Milestone
  double TargetValue
  double CurrentValue
  string Unit                // "users", "%", "tasks", "$"
  IReadOnlyList<Guid> LinkedTaskIds
  double ProgressPercentage  // CurrentValue / TargetValue * 100 (capped at 100)
```

**Domain Events:**

- `ObjectiveCreatedDomainEvent(ObjectiveId, OrganizationId, TeamId?)`
- `KeyResultProgressUpdatedDomainEvent(ObjectiveId, KeyResultId, OldValue, NewValue)`
- `ObjectiveCompletedDomainEvent(ObjectiveId)`

### F22 — Application Layer

**Commands:**

| File                                                                 | Purpose                                                                                                      |
| -------------------------------------------------------------------- | ------------------------------------------------------------------------------------------------------------ |
| `Commands/CreateObjective/CreateObjectiveCommand.cs`                 | `record CreateObjectiveCommand(Guid? TeamId, string Title, ObjectivePeriod Period) : ICommand<Result<Guid>>` |
| `Commands/AddKeyResult/AddKeyResultCommand.cs`                       | Add KR to existing objective                                                                                 |
| `Commands/UpdateKeyResultProgress/UpdateKeyResultProgressCommand.cs` | Manual progress update                                                                                       |
| `Commands/LinkTaskToKeyResult/LinkTaskToKeyResultCommand.cs`         | Connect task to KR                                                                                           |

**Queries:**

| File                                                      | Purpose                                                                   |
| --------------------------------------------------------- | ------------------------------------------------------------------------- |
| `Queries/GetOkrDashboard/GetOkrDashboardQuery.cs`         | Org/team OKR overview with health indicators (`ICachedQuery`, TTL 10 min) |
| `Queries/GetObjectiveDetails/GetObjectiveDetailsQuery.cs` | Full objective with KRs and linked tasks                                  |

**Integration Event Handler:** `src/Modules/Goals/Goals.Application/Events/TaskCompletedOkrProgressHandler.cs`

- Listens for `TaskStatusChangedDomainEvent` where new status = `Done`
- If task is linked to a `KeyResult` → calls `UpdateKeyResultProgressCommand` automatically
- Extends `IdempotentDomainEventHandler<TaskStatusChangedDomainEvent>`

### F22 — Infrastructure Layer

- `src/Modules/Goals/Goals.Infrastructure/EF/GoalsDbContext.cs` — schema `"goals"`, `DbSet<Objective>`, `DbSet<KeyResult>`
- `src/Modules/Goals/Goals.Infrastructure/Repositories/ObjectiveRepository.cs`

### F22 — API Layer

**Controller:** `src/Modules/Goals/Goals.API/Controllers/GoalsController.cs`

```text
POST /api/v1/goals/objectives                                        → CreateObjectiveCommand
GET  /api/v1/goals/objectives                                        → GetOkrDashboardQuery  (?period=Q2-2026)
GET  /api/v1/goals/objectives/{id}                                   → GetObjectiveDetailsQuery
POST /api/v1/goals/objectives/{id}/key-results                       → AddKeyResultCommand
PUT  /api/v1/goals/objectives/{id}/key-results/{krId}/progress       → UpdateKeyResultProgressCommand
POST /api/v1/goals/objectives/{id}/key-results/{krId}/link-task      → LinkTaskToKeyResultCommand
```

**Module wiring:** `src/Modules/Goals/Goals.API/GoalsModule.cs`

### F22 — Migration

```powershell
.\tools\add-migration.ps1 -Module Goals -Name "AddOkrTables"
```

### F22 — Delivery Breakdown

1. **Scope:** New `Goals` module. In-scope: create objectives, add key results (Numeric/Percentage/Binary/Milestone), link tasks to KRs, manual progress update, auto-progress when linked task completes, OKR dashboard with health indicators. Out-of-scope: 1:1 check-ins, performance review integration, KR cascading (child KRs).
2. **Domain:** `Objective` aggregate root (teamId?, ownerUserId, period, status, keyResults list); `KeyResult` entity (type, targetValue, currentValue, linkedTaskIds, progressPercentage). Domain events `ObjectiveCreatedDomainEvent`, `KeyResultProgressUpdatedDomainEvent`, `ObjectiveCompletedDomainEvent`.
3. **Application slices:** 4 commands (CreateObjective, AddKeyResult, UpdateKeyResultProgress, LinkTaskToKeyResult), 2 queries (GetOkrDashboard with `ICachedQuery` TTL 10 min, GetObjectiveDetails). `TaskCompletedOkrProgressHandler` (extends `IdempotentDomainEventHandler<TaskStatusChangedDomainEvent>`).
4. **Infrastructure:** `GoalsDbContext` schema `goals`, `ObjectiveRepository`.
5. **API contracts:** 6 endpoints on `GoalsController`. Period filter via `?period=Q2-2026`. Org member can view; owner or admin can create/modify. KR progress capped at 100% in domain.
6. **Background & integration:** `TaskCompletedOkrProgressHandler` auto-updates linked KR progress via outbox when task status changes to Done. Idempotent via `IdempotentDomainEventHandler`.
7. **Observability & security:** Log objective creation and completion with `OrgId`, `TeamId`, `Period`. Invalidate OKR dashboard cache on `KeyResultProgressUpdatedDomainEvent`. Guard: users only see objectives for their own org.
8. **Rollout:** `add-migration.ps1 -Module Goals -Name AddOkrTables`. Register `GoalsModule`. Feature flag `goals.okr.enabled`. Smoke test: create objective → add KR → complete linked task → `GET /api/v1/goals/objectives/{id}` shows updated progress.

---

## 25. Feature F23 — Migration Importer (Slack / Teams / Jira)

### F23 — Overview

New module `DataImport`. Enables teams to migrate historical data from existing platforms. Import runs as a long-running background job with progress tracking. One-time migration — no live sync. Lowers the switching cost from competing products.

### F23 — New Module Structure

```text
src/Modules/DataImport/
  DataImport.API/
  DataImport.Application/
  DataImport.Domain/
  DataImport.Infrastructure/
```

### F23 — Domain Layer

**File:** `src/Modules/DataImport/DataImport.Domain/Aggregates/ImportJob.cs`

```csharp
ImportJob (aggregate root)
  ImportJobId Id
  Guid OrganizationId
  Guid RequestedByUserId
  ImportSourceType Source      // Slack | MicrosoftTeams | Jira | Asana | Trello | CSV
  ImportJobStatus Status       // Pending | Processing | Completed | PartiallyCompleted | Failed
  string OptionsJson           // source-specific config
  int TotalItems
  int ProcessedItems
  int FailedItems
  string? ErrorSummary
  DateTime CreatedAt
  DateTime? CompletedAt

  Methods:
    static Result<ImportJob> Create(orgId, requestedBy, source, optionsJson, utcNow)
    Result Start(totalItems, utcNow)
    Result RecordProgress(processedItems, failedItems)
    Result Complete(utcNow)
    Result Fail(errorSummary, utcNow)
```

### F23 — Application Layer

**Commands:**

| File                                                      | Purpose                                                                                                               |
| --------------------------------------------------------- | --------------------------------------------------------------------------------------------------------------------- |
| `Commands/StartImportJob/StartImportJobCommand.cs`        | `record StartImportJobCommand(ImportSourceType Source, string OptionsJson) : ICommand<Result<Guid>>` — Org Owner only |
| `Commands/StartImportJob/StartImportJobCommandHandler.cs` | Creates `ImportJob`, enqueues background processing via outbox event                                                  |
| `Commands/CancelImportJob/CancelImportJobCommand.cs`      | Cancel pending job                                                                                                    |

**Queries:**

| File                                                    | Purpose                   |
| ------------------------------------------------------- | ------------------------- |
| `Queries/GetImportJobStatus/GetImportJobStatusQuery.cs` | Poll import progress      |
| `Queries/GetImportHistory/GetImportHistoryQuery.cs`     | List past imports for org |

**Strategy pattern:**

```csharp
// src/Modules/DataImport/DataImport.Application/Services/IImportStrategy.cs
Task<ImportResult> ImportAsync(ImportJob job, Stream dataStream, CancellationToken ct);

// src/Modules/DataImport/DataImport.Application/Services/IImportStrategyFactory.cs
IImportStrategy GetStrategy(ImportSourceType source);
```

### F23 — Infrastructure Layer

Per-platform strategy implementations:

| File                               | Platform        | Input Format                |
| ---------------------------------- | --------------- | --------------------------- |
| `Services/SlackImportStrategy.cs`  | Slack           | JSON export ZIP             |
| `Services/TeamsImportStrategy.cs`  | Microsoft Teams | Teams export JSON           |
| `Services/JiraImportStrategy.cs`   | Jira Cloud      | Jira Cloud JSON export      |
| `Services/TrelloImportStrategy.cs` | Trello          | Trello JSON export          |
| `Services/CsvImportStrategy.cs`    | Generic CSV     | Configurable column mapping |

Each strategy: parse source format → map to WorkHub entities → batch insert bypassing domain events for speed → record progress every 1000 items.

**Background Worker:** `src/WorkHub.OutboxWorker/Handlers/ImportJobProcessor.cs` — implements `IScheduledJobHandler`, polls for pending `ImportJob` records.

### F23 — API Layer

**Controller:** `src/Modules/DataImport/DataImport.API/Controllers/ImportController.cs`

```text
POST   /api/v1/import              → StartImportJobCommand  (multipart/form-data: source + file, max 500 MB)
GET    /api/v1/import/{id}/status  → GetImportJobStatusQuery
GET    /api/v1/import/history      → GetImportHistoryQuery
DELETE /api/v1/import/{id}         → CancelImportJobCommand
```

**Module wiring:** `src/Modules/DataImport/DataImport.API/DataImportModule.cs`

### F23 — Migration

```powershell
.\tools\add-migration.ps1 -Module DataImport -Name "AddImportJobTables"
```

### F23 — Delivery Breakdown

1. **Scope:** New `DataImport` module. In-scope: one-time migration from Slack/Teams/Jira/Trello/CSV, background job with progress tracking, strategy pattern per platform. Out-of-scope: live bi-directional sync, delta imports after initial migration, data validation/mapping UI.
2. **Domain:** `ImportJob` aggregate root (source, status, totalItems, processedItems, failedItems, errorSummary). Methods: Create, Start, RecordProgress, Complete, Fail.
3. **Application slices:** 2 commands (StartImportJob, CancelImportJob), 2 queries (GetImportJobStatus, GetImportHistory), `IImportStrategy` interface, `IImportStrategyFactory`. 5 strategies (Slack, Teams, Jira, Trello, CSV).
4. **Infrastructure:** `DataImportDbContext` schema `dataimport`. 5 strategy implementations. `ImportJobProcessor` `IScheduledJobHandler` polls for pending jobs. Batch inserts bypass domain events for performance (bulk insert via EF).
5. **API contracts:** 4 endpoints on `ImportController`. Max file size 500 MB (multipart/form-data). Org Owner only can start an import. SSE or polling via `GetImportJobStatus` for progress.
6. **Background & integration:** `ImportJobProcessor` scheduled job polls for Pending jobs, processes one at a time per org to avoid overload. Progress recorded every 1000 items. On failure: partial import marked `PartiallyCompleted` with error summary.
7. **Observability & security:** Log job start/completion with source type, item counts, duration. Validate uploaded file format before processing (reject non-ZIP for Slack, non-JSON for Jira). Sanitize imported content (strip HTML tags from descriptions). Never import passwords or tokens from source.
8. **Rollout:** `add-migration.ps1 -Module DataImport -Name AddImportJobTables`. Register `DataImportModule`. Feature flag `dataimport.enabled`. Smoke test: upload small Slack JSON export → `GET /api/v1/import/{id}/status` transitions through Processing → Completed.

---

## 26. Feature F24 — Marketplace & Native Integrations

### F24 — Overview

Extends the existing `Webhooks` module (F6). Adds a first-party integration registry and a GitHub/GitLab native integration using OAuth + inbound webhooks. Enables PR-to-task automation and CI failure notifications without external tools.

### Domain Changes (Webhooks module)

**File:** `src/Modules/Webhooks/Webhooks.Domain/Entities/IntegrationConnection.cs`

```csharp
IntegrationConnection
  Guid Id
  Guid OrganizationId
  IntegrationType Type          // GitHub | GitLab | Jira | Figma | Sentry | Zoom
  string AccessTokenEncrypted   // AES-256 via IDataProtectionProvider
  string? RefreshTokenEncrypted
  string ExternalAccountId      // installation ID / org ID on provider
  string ExternalAccountName
  DateTime ConnectedAt
  DateTime? TokenExpiresAt
  bool IsActive
```

### F24 — Application Layer

**Commands:**

| File                                                             | Purpose                                                                  |
| ---------------------------------------------------------------- | ------------------------------------------------------------------------ |
| `Commands/ConnectIntegration/ConnectIntegrationCommand.cs`       | OAuth callback — exchange code for tokens, store `IntegrationConnection` |
| `Commands/DisconnectIntegration/DisconnectIntegrationCommand.cs` | Revoke tokens, deactivate connection                                     |
| `Commands/ProcessGitHubWebhook/ProcessGitHubWebhookCommand.cs`   | Handle inbound GitHub webhook events                                     |

**`ProcessGitHubWebhookCommandHandler.cs` logic:**

```text
"pull_request.closed" + merged = true
  → Find tasks with PR URL in description → set status Done

"check_run.completed" + conclusion = "failure"
  → Find linked task → add automated comment "CI failed: {workflow} on {branch}"

"pull_request.review_requested"
  → Find linked task → notify assignee via IRealtimeEventPublisher
```

**Queries:**

| File                                                                | Purpose                          |
| ------------------------------------------------------------------- | -------------------------------- |
| `Queries/GetConnectedIntegrations/GetConnectedIntegrationsQuery.cs` | List active integrations for org |

### F24 — Infrastructure Layer

- EF config: extend existing `webhooks` schema with `IntegrationConnections` table
- `src/Modules/Webhooks/Webhooks.Infrastructure/Services/GitHubWebhookVerifier.cs` — validates `X-Hub-Signature-256` HMAC on inbound webhooks

### F24 — API Layer

**New controller:** `src/Modules/Webhooks/Webhooks.API/Controllers/IntegrationsController.cs`

```text
GET    /api/v1/integrations                         → GetConnectedIntegrationsQuery
GET    /api/v1/integrations/github/connect          → Redirect to GitHub OAuth app installation
GET    /api/v1/integrations/github/callback         → ConnectIntegrationCommand (OAuth callback)
DELETE /api/v1/integrations/{id}                    → DisconnectIntegrationCommand
POST   /api/v1/integrations/github/webhook          → ProcessGitHubWebhookCommand [no auth, HMAC verified]
```

### F24 — Migration

```powershell
.\tools\add-migration.ps1 -Module Webhooks -Name "AddIntegrationConnections"
```

### F24 — Delivery Breakdown

1. **Scope:** Extends `Webhooks` module. No new module. In-scope: first-party integration registry (`IntegrationConnection` entity), GitHub OAuth installation + callback, inbound GitHub webhook processing (PR merged → task done, CI failed → task comment, review requested → notify). Out-of-scope: GitLab (follow-up), Jira live sync, Figma/Zoom connectors (future).
2. **Domain:** `IntegrationConnection` entity (type, encryptedAccessToken, externalAccountId, IsActive). Added to `Webhooks` module domain. Domain events optional at this stage.
3. **Application slices:** 3 commands (ConnectIntegration, DisconnectIntegration, ProcessGitHubWebhook), 1 query (GetConnectedIntegrations). `GitHubWebhookVerifier` validates inbound `X-Hub-Signature-256`.
4. **Infrastructure:** EF config `webhooks.IntegrationConnections` table (extend existing `WebhooksDbContext`). `GitHubWebhookVerifier` HMAC-SHA256 verification. Tokens encrypted via `IDataProtectionProvider`.
5. **API contracts:** 5 endpoints on `IntegrationsController`. GitHub OAuth callback at `/api/v1/integrations/github/callback`. Inbound webhook `POST /api/v1/integrations/github/webhook` — no JWT, HMAC verified only. Strict input validation on webhook payload.
6. **Background & integration:** `ProcessGitHubWebhookCommandHandler` performs task lookups and raises in-app notifications via `IRealtimeEventPublisher`. No separate background job needed.
7. **Observability & security:** Log every inbound webhook with `X-GitHub-Delivery` header ID. Reject payloads with invalid HMAC immediately (403). Never log `AccessTokenEncrypted`. Alert on repeated HMAC failures (possible key mismatch).
8. **Rollout:** `add-migration.ps1 -Module Webhooks -Name AddIntegrationConnections`. Register GitHub OAuth app in `appsettings.json`. Feature flag `integrations.github.enabled`. Smoke test: install GitHub app → open and merge a PR referencing task ID → task status changes to Done.

---

## 27. Feature F25 — Freemium Design & Viral Mechanics

### F25 — Overview

No new module. Extends the existing `FeatureFlags` service. Adds plan management, usage metering, and viral growth mechanics tied to the Client Portal (F21) and Migration Importer (F23).

### F25 — Application Layer

**New shared contract:** `src/SharedKernel/Plans/IOrganizationPlanService.cs`

```csharp
Task<PlanDto> GetCurrentPlanAsync(Guid orgId, CancellationToken ct);
Task<bool> IsFeatureEnabledAsync(Guid orgId, string featureKey, CancellationToken ct);
Task<UsageMetricsDto> GetUsageMetricsAsync(Guid orgId, CancellationToken ct);
```

**Plan definitions:** `src/SharedKernel/Plans/PlanDefinitions.cs`

```csharp
public static class Plans
{
    public const string Free       = "free";
    public const string Pro        = "pro";
    public const string Business   = "business";
    public const string Enterprise = "enterprise";
}

public static class PlanLimits
{
    public static readonly Dictionary<string, PlanLimit> Limits = new()
    {
        [Plans.Free]     = new(MaxUsers: 5,  StorageGb: 10,  ChatHistoryDays: 90,  AiQueriesPerMonth: 20),
        [Plans.Pro]      = new(MaxUsers: 50, StorageGb: 100, ChatHistoryDays: -1,  AiQueriesPerMonth: 500),
        [Plans.Business] = new(MaxUsers: -1, StorageGb: 500, ChatHistoryDays: -1,  AiQueriesPerMonth: -1),
    };
}
```

**`PlanGuardBehavior`** — `src/BuildingBlocks/Cqrs/PlanGuardBehavior.cs`:

```csharp
// Intercepts commands decorated with [RequiresPlan("pro")]
// Calls IOrganizationPlanService.IsFeatureEnabledAsync
// Returns Result.Failure(PlanErrors.UpgradeRequired) if on insufficient plan
```

### F25 — Domain Changes (Organization module)

Add to `OrganizationAggregate`: `CurrentPlan`, `PlanExpiresAt` fields. Check plan limits via `IOrganizationPlanService` in relevant command handlers (e.g., member invite limit, storage quota).

### Viral Mechanics

| Mechanic              | Implementation                                                                                                     |
| --------------------- | ------------------------------------------------------------------------------------------------------------------ |
| Client Portal badge   | Free tier: `ClientPortalProject` returns `ShowPoweredByBadge = true` in `GetPortalViewQuery` response              |
| Guest-to-signup flow  | After guest views portal → return `SignupCta { Url, ReferralCode }` in portal view DTO                             |
| Migration invite flow | After successful import → return pre-filled invite list from imported user roster in `ImportJob.CompletedMetadata` |
| Public status page    | `GET /status/{orgSlug}` — shows org's uptime/status; branded with WorkHub                                          |

### F25 — API Layer

**Add to** `src/Modules/Organization/Organization.API/Controllers/OrganizationController.cs`:

```text
GET /api/v1/organizations/{id}/plan          → GetCurrentPlanQuery
GET /api/v1/organizations/{id}/plan/usage    → GetUsageMetricsQuery
```

### F25 — Delivery Breakdown

1. **Scope:** No new module. Extends `Organization` + `FeatureFlags` modules + `BuildingBlocks` pipeline. In-scope: plan definitions (Free/Pro/Business/Enterprise), usage metering, plan limit enforcement via `PlanGuardBehavior`, viral mechanics (portal badge, guest-to-signup CTA, import roster invite, public status page). Out-of-scope: payment processing/billing API, plan upgrades within app (handled externally).
2. **Domain:** Extend `OrganizationAggregate` with `CurrentPlan` and `PlanExpiresAt` fields. `PlanLimits` static dictionary. No new aggregate.
3. **Application slices:** `IOrganizationPlanService` in SharedKernel; `PlanGuardBehavior` in BuildingBlocks (intercepts commands decorated with `[RequiresPlan("pro")]`); `GetCurrentPlanQuery`, `GetUsageMetricsQuery`.
4. **Infrastructure:** `OrganizationPlanService` implementation reads `CurrentPlan` from `OrganizationDbContext`. Usage metrics aggregated via existing read stores (member count, storage bytes). No new tables for MVP (plan stored on `Organizations` row).
5. **API contracts:** 2 endpoints on `OrganizationController` (`/plan` GET, `/plan/usage` GET). Org member can view. Plan enforcement: `PlanGuardBehavior` returns `Result.Failure(PlanErrors.UpgradeRequired)` when limit exceeded.
6. **Background & integration:** None. Plan enforcement is inline in command pipeline.
7. **Observability & security:** Log plan limit rejections with `OrgId`, feature key, current plan. Free-tier portal badge `ShowPoweredByBadge = true` in `GetPortalViewQuery` response. Never expose competitor plan pricing in logs.
8. **Rollout:** EF migration to add `CurrentPlan`/`PlanExpiresAt` columns to `org.Organizations`. Feature flag `plans.enforcement.enabled`. Smoke test: set org to Free plan → attempt to create 6th member → get `UpgradeRequired` error.

---

## 28. Feature F26 — Async Video Messages (Full)

### F26 — Overview

Extends the `Chat` module. Users record a short video or screen capture (max 5 minutes) directly in the chat UI, upload it to blob storage, and share it as a message. Backend auto-generates a transcript and AI summary. Replaces Loom for internal async communication.

### F26 — Domain Changes (Chat module)

**New entity:** `src/Modules/Chat/Chat.Domain/Entities/VideoAttachment.cs`

```csharp
VideoAttachment
  Guid Id
  Guid MessageId
  string BlobKey              // blob storage path
  string? ThumbnailBlobKey
  int DurationSeconds
  long FileSizeBytes
  VideoProcessingStatus Status  // Uploading | Processing | Ready | Failed
  string? TranscriptText        // populated by background job
  string? AiSummary             // 1-sentence AI summary
```

**Extend message type enum:** add `VideoMessage` to existing `MessageType` in `Chat.Domain`.

### F26 — Application Layer

**Commands:**

| File                                                           | Purpose                                                                                                                                                  |
| -------------------------------------------------------------- | -------------------------------------------------------------------------------------------------------------------------------------------------------- |
| `Commands/InitiateVideoUpload/InitiateVideoUploadCommand.cs`   | `record InitiateVideoUploadCommand(Guid RoomId, int EstimatedDurationSeconds) : ICommand<Result<VideoUploadSessionDto>>` — returns pre-signed upload URL |
| `Commands/FinalizeVideoMessage/FinalizeVideoMessageCommand.cs` | Called after client uploads — creates chat message + triggers transcription job                                                                          |
| `Commands/DeleteVideoMessage/DeleteVideoMessageCommand.cs`     | Deletes blob + soft-deletes message                                                                                                                      |

**DTO:** `VideoUploadSessionDto(Guid SessionId, string UploadUrl, DateTime ExpiresAt)`

**Background processing:** `src/WorkHub.OutboxWorker/Handlers/VideoTranscriptionHandler.cs`

- Implements `IScheduledJobHandler`
- Picks up `VideoAttachment` records with `Status = Processing`
- Calls Azure AI Speech / AssemblyAI API for transcription
- Generates `AiSummary` via GPT-4o-mini prompt
- Sets `Status = Ready`, publishes `VideoTranscriptReadyDomainEvent` → SignalR push to room

### F26 — Infrastructure Layer

- `src/Modules/Chat/Chat.Infrastructure/Services/VideoBlobStorageService.cs` — wraps Azure Blob Storage or AWS S3; generates pre-signed upload/download URLs
- EF config: `chat.VideoAttachments` table within existing `ChatDbContext`

### F26 — API Layer

**Add to** `src/Modules/Chat/Chat.API/Controllers/ChatController.cs`:

```text
POST /api/v1/chat/rooms/{roomId}/video-upload   → InitiateVideoUploadCommand
POST /api/v1/chat/rooms/{roomId}/video-finalize → FinalizeVideoMessageCommand
```

### F26 — Migration

```powershell
.\tools\add-migration.ps1 -Module Chat -Name "AddVideoAttachments"
```

### F26 — Delivery Breakdown

1. **Scope:** Extends `Chat` module (builds on F14 schema). No new module. In-scope: auto-transcription via speech API, AI 1-sentence summary, SignalR push when ready, `VideoTranscriptReadyDomainEvent`. Out-of-scope: timestamp-linked comments, speaker diarization, export transcript to file.
2. **Domain:** Same `VideoAttachment` entity from F14. F26 activates the already-present `TranscriptText` and `AiSummary` columns. `VideoProcessingStatus` gains `Processing` intermediate state. `VideoTranscriptReadyDomainEvent` added.
3. **Application slices:** `FinalizeVideoMessageCommandHandler` extended to set `Status = Processing` and publish event. `VideoTranscriptionHandler` scheduled job picks up `Processing` records. `GetVideoMessageQuery` returns transcript + summary once ready.
4. **Infrastructure:** `VideoTranscriptionHandler` `IScheduledJobHandler` calls Azure AI Speech or AssemblyAI API; then GPT-4o-mini for `AiSummary`. Existing `VideoBlobStorageService` already present from F14. NuGet additions per speech provider chosen.
5. **API contracts:** No new endpoints needed beyond F14. `VideoMessageDto` extended with `TranscriptText` and `AiSummary` (nullable until ready). SignalR push `VideoTranscriptReady` to room participants.
6. **Background & integration:** `VideoTranscriptionHandler` must be idempotent: check `Status = Processing` and skip `Ready`/`Failed`. Retry up to 3 times; after 3 failures → `Status = Failed`. Report failure via SignalR.
7. **Observability & security:** Log transcription latency and word count. Never store audio binary in the database — only BlobKey. AI summary billed per org; log token usage. Transcription results are accessible only to room members.
8. **Rollout:** No new migration needed (F14 migration already includes `TranscriptText`/`AiSummary` columns). Feature flag `chat.video_transcription.enabled` (independent of `chat.video_messages.enabled`). Smoke test: finalize video → wait for transcription job → `VideoTranscriptReady` SignalR event received.

---

## 29. Feature F27 — AI Automation Builder

### F27 — Overview

New module `Automation`. A no-code rule engine: users define triggers, optional conditions, and actions. Visual builder on the frontend; typed rule store on the backend. Replaces Zapier for internal WorkHub workflows. Integrates with the existing outbox/event infrastructure.

### F27 — New Module Structure

```text
src/Modules/Automation/
  Automation.API/
  Automation.Application/
  Automation.Domain/
  Automation.Infrastructure/
```

### F27 — Domain Layer

**File:** `src/Modules/Automation/Automation.Domain/Aggregates/AutomationRule.cs`

```text
AutomationRule (aggregate root)
  AutomationRuleId Id
  Guid OrganizationId
  string Name
  bool IsEnabled
  AutomationTrigger Trigger       // typed value object
  IReadOnlyList<AutomationCondition> Conditions
  IReadOnlyList<AutomationAction> Actions
  int RunCount
  DateTime? LastRunAt
  DateTime CreatedAt

  Methods:
    static Result<AutomationRule> Create(orgId, name, trigger, conditions, actions, utcNow)
    Result Enable()
    Result Disable()
    Result RecordRun(utcNow)
```

**File:** `src/Modules/Automation/Automation.Domain/ValueObjects/AutomationTrigger.cs`

```csharp
AutomationTrigger
  TriggerType Type      // TaskStatusChanged | TaskAssigned | MessagePosted |
                        // MeetingStarted | LeaveRequestSubmitted | TimeScheduled
  string ConfigJson     // type-specific config e.g. { "toStatus": "Done" }
```

**File:** `src/Modules/Automation/Automation.Domain/ValueObjects/AutomationAction.cs`

```csharp
AutomationAction
  ActionType Type       // CreateTask | SendNotification | UpdateTaskStatus |
                        // PostChatMessage | CallWebhook | UpdateOkrProgress
  string ConfigJson     // type-specific config
  int Order
```

### F27 — Application Layer

**Commands:**

| File                                                                    | Purpose                                                                                                                                                |
| ----------------------------------------------------------------------- | ------------------------------------------------------------------------------------------------------------------------------------------------------ |
| `Commands/CreateAutomationRule/CreateAutomationRuleCommand.cs`          | `record CreateAutomationRuleCommand(string Name, TriggerDto Trigger, List<ConditionDto> Conditions, List<ActionDto> Actions) : ICommand<Result<Guid>>` |
| `Commands/CreateAutomationRule/CreateAutomationRuleCommandValidator.cs` | Max 50 rules per org; trigger/action types from allowed list                                                                                           |
| `Commands/ToggleAutomationRule/ToggleAutomationRuleCommand.cs`          | Enable/disable                                                                                                                                         |
| `Commands/DeleteAutomationRule/DeleteAutomationRuleCommand.cs`          |                                                                                                                                                        |

**Service:** `src/Modules/Automation/Automation.Application/Services/IAutomationEngine.cs`

```csharp
Task EvaluateAsync(string triggerType, Guid orgId, IDictionary<string, object> triggerContext, CancellationToken ct);
```

**Event Router:** `src/Modules/Automation/Automation.Application/Events/AutomationTriggerRouter.cs`

- Handles all trigger event types
- For each event → calls `IAutomationEngine.EvaluateAsync(...)` with event context
- Extends `IdempotentDomainEventHandler<T>` per trigger type

### F27 — Infrastructure Layer

- `src/Modules/Automation/Automation.Infrastructure/EF/AutomationDbContext.cs` — schema `"automation"`, `DbSet<AutomationRule>`
- `src/Modules/Automation/Automation.Infrastructure/Services/AutomationEngine.cs`:

  ```text
  1. Load enabled rules matching triggerType for orgId
  2. For each rule: evaluate conditions against triggerContext
  3. If all conditions pass → execute actions in order
  4. Fast actions (SendNotification, UpdateTaskStatus) → inline execution
     Slow actions (CallWebhook) → enqueue via outbox
  5. RecordRun on AutomationRule
  ```

### F27 — API Layer

**Controller:** `src/Modules/Automation/Automation.API/Controllers/AutomationController.cs`

```text
POST   /api/v1/automation/rules              → CreateAutomationRuleCommand
GET    /api/v1/automation/rules              → GetAutomationRulesQuery
GET    /api/v1/automation/rules/{id}         → GetAutomationRuleDetailsQuery
PUT    /api/v1/automation/rules/{id}/toggle  → ToggleAutomationRuleCommand
DELETE /api/v1/automation/rules/{id}         → DeleteAutomationRuleCommand
GET    /api/v1/automation/triggers           → GetAvailableTriggersQuery   (for UI builder)
GET    /api/v1/automation/actions            → GetAvailableActionsQuery    (for UI builder)
```

**Module wiring:** `src/Modules/Automation/Automation.API/AutomationModule.cs`

### F27 — Migration

```powershell
.\tools\add-migration.ps1 -Module Automation -Name "AddAutomationRuleTables"
```

### F27 — Delivery Breakdown

1. **Scope:** Extends existing `Automation` module built in F16. No new module. F27 adds: full trigger set (adds `MessagePosted`, `TimeScheduled`), `CallWebhook` + `UpdateOkrProgress` action types, AI-suggested rules via NLP, rule limit raised from 20 → 50 per org. Out-of-scope: cross-org rules, custom code actions, runtime debugger.
2. **Domain:** Same `AutomationRule` aggregate from F16. `AutomationTrigger` value object gains 2 new `TriggerType` enum values. `AutomationAction` gains `CallWebhook` and `UpdateOkrProgress` types.
3. **Application slices:** Extend `CreateAutomationRuleCommandValidator` to allow F27 trigger/action types. Add `SuggestAutomationRulesQuery` (AI NLP rule suggestion from natural language description). Extend `AutomationTriggerRouter` with 2 new event handler registrations.
4. **Infrastructure:** Extend `AutomationEngine` `ActionExecutors` factory with `CallWebhookActionExecutor` (async via outbox, HMAC-signed) and `UpdateOkrProgressActionExecutor`. Add `AiRuleSuggestionService` (OpenAI structured output).
5. **API contracts:** Add `POST /api/v1/automation/rules/suggest` → `SuggestAutomationRulesQuery` (returns 3 candidate rules from NL description). Existing endpoints unchanged. `CallWebhook` action requires HTTPS URL validation in validator (SSRF guard).
6. **Background & integration:** `CallWebhookActionExecutor` enqueues via outbox — same retry + HMAC pattern as F6 webhooks. `TimeScheduled` trigger: extend `DueDateApproachingAutomationHandler` or add new cron-based handler.
7. **Observability & security:** SSRF guard: `CallWebhook` URL must pass HTTPS + private-range IP block check. Log AI suggestion calls with token count. Alert on repeated webhook delivery failures to same URL.
8. **Rollout:** Migration already applied in F16 (same table, schema is additive). Feature flag `automation.ai_suggestions.enabled` and `automation.webhook_action.enabled` separately. Smoke test: create NLP rule → `POST /suggest` returns 3 candidates → save one → trigger fires webhook.

---

## 30. Feature F28 — Meeting Intelligence (Live AI)

### F28 — Overview

Extends the `Meetings` module and integrates with `RealTimeCommunication` (F1). During a WorkHub video call, the backend transcribes speech, detects action items and decisions, auto-populates a Wiki page (F18), and optionally converts action items to tasks. Replaces Teams Premium Intelligent Recap.

### F28 — Domain Changes (Meetings module)

**Extend** `src/Modules/Meetings/Meetings.Domain/Aggregates/Meeting.cs`:

```csharp
// Add fields:
bool IsAiEnabled
Guid? TranscriptWikiPageId       // auto-created Wiki page for meeting notes
IReadOnlyList<ActionItemExtract> ExtractedActionItems
```

**New entity:** `src/Modules/Meetings/Meetings.Domain/Entities/ActionItemExtract.cs`

```text
ActionItemExtract
  Guid Id
  MeetingId MeetingId
  string Text                    // e.g. "John will send the report by Friday"
  Guid? AssignedToUserId         // AI-inferred from speaker/name mention
  DateOnly? DueDateSuggested     // AI-inferred from text
  bool ConvertedToTask
  Guid? CreatedTaskId
```

**New Domain Events:**

- `MeetingTranscriptReadyDomainEvent(MeetingId, WikiPageId)`
- `ActionItemsExtractedDomainEvent(MeetingId, IReadOnlyList<ActionItemExtract>)`

### F28 — Application Layer

**Commands:**

| File                                                                          | Purpose                                                                                        |
| ----------------------------------------------------------------------------- | ---------------------------------------------------------------------------------------------- |
| `Commands/EnableMeetingAi/EnableMeetingAiCommand.cs`                          | `record EnableMeetingAiCommand(Guid MeetingId) : ICommand<Result>` — opt-in before call starts |
| `Commands/ProcessMeetingTranscript/ProcessMeetingTranscriptCommand.cs`        | Called by background job after call ends — full transcript text → AI extraction                |
| `Commands/ProcessMeetingTranscript/ProcessMeetingTranscriptCommandHandler.cs` | Calls `IMeetingIntelligenceService.ProcessAsync(...)` → saves action items, creates Wiki page  |
| `Commands/ConvertActionItemToTask/ConvertActionItemToTaskCommand.cs`          | Human confirms AI-suggested item → creates Task via integration service                        |

**Service:** `src/Modules/Meetings/Meetings.Application/Services/IMeetingIntelligenceService.cs`

```csharp
Task<MeetingIntelligenceResult> ProcessAsync(Guid meetingId, string transcriptText, CancellationToken ct);
```

```text
MeetingIntelligenceResult
  string Summary                   // 3-5 bullet executive summary
  IReadOnlyList<string> Decisions
  IReadOnlyList<ActionItemExtract> ActionItems
  string FormattedNotesMarkdown    // ready to save to Wiki
```

### F28 — Infrastructure Layer

- `src/Modules/Meetings/Meetings.Infrastructure/Services/MeetingIntelligenceService.cs`:

  ```text
  1. Send transcript to OpenAI GPT-4o with structured output schema
  2. Parse JSON → MeetingIntelligenceResult
  3. Create Wiki page via IWikiIntegrationService (SharedKernel integration service)
  4. Return result to handler
  ```

- `src/Modules/Meetings/Meetings.Infrastructure/Services/MeetingTranscriptionService.cs`:
  - Receives audio stream segments from `RtcHub` (F1) via `IMessageBus`
  - Sends to Azure AI Speech (real-time WebSocket) or batches for post-processing
  - Publishes `TranscriptSegmentAvailable` for live display

### F28 — API Layer

**Add to** `src/Modules/Meetings/Meetings.API/Controllers/MeetingsController.cs`:

```text
POST /api/v1/meetings/{id}/ai/enable                          → EnableMeetingAiCommand
GET  /api/v1/meetings/{id}/ai/transcript                      → GetMeetingTranscriptQuery
GET  /api/v1/meetings/{id}/ai/action-items                    → GetMeetingActionItemsQuery
POST /api/v1/meetings/{id}/ai/action-items/{itemId}/convert   → ConvertActionItemToTaskCommand
```

**SignalR hub additions** in `src/Modules/Meetings/Meetings.API/Hubs/MeetingIntelligenceHub.cs`:

```csharp
// Server → Client events:
//   "TranscriptSegment"   → { speaker, text, timestamp }  (streamed live during call)
//   "ActionItemDetected"  → { text, suggestedAssignee, suggestedDueDate }
//   "MeetingSummaryReady" → { wikiPageId, summaryMarkdown }
```

### F28 — Migration

```powershell
.\tools\add-migration.ps1 -Module Meetings -Name "AddMeetingIntelligenceFields"
```

### F28 — Delivery Breakdown

1. **Scope:** Extends `Meetings` module + integrates with `RealTimeCommunication` (F1). In-scope: opt-in AI during call, post-call transcript processing, AI summary + decisions + action items, auto-create Wiki page, convert action item to task, live transcript stream to clients. Out-of-scope: speaker diarization, real-time action item detection mid-call (post-call processing only for MVP), recording storage.
2. **Domain:** Extend `Meeting` aggregate with `IsAiEnabled`, `TranscriptWikiPageId`, `ExtractedActionItems` list. New `ActionItemExtract` entity (text, suggestedAssigneeUserId, DueDateSuggested, ConvertedToTask). Domain events `MeetingTranscriptReadyDomainEvent`, `ActionItemsExtractedDomainEvent`.
3. **Application slices:** 3 commands (EnableMeetingAi, ProcessMeetingTranscript, ConvertActionItemToTask), 2 queries (GetMeetingTranscript, GetMeetingActionItems). `IMeetingIntelligenceService` interface, `IMeetingTranscriptionService` interface. `IWikiIntegrationService` in SharedKernel for creating wiki page cross-module.
4. **Infrastructure:** `MeetingIntelligenceService` (OpenAI GPT-4o structured output). `MeetingTranscriptionService` (Azure AI Speech WebSocket or AssemblyAI). Integration: audio stream segments routed from `RtcHub` via `IMessageBus` (RabbitMQ). EF migration adds fields to `meetings.Meetings` and new `meetings.ActionItemExtracts` table.
5. **API contracts:** 4 endpoints on `MeetingsController`. `EnableMeetingAiCommand` must be called before call starts. `MeetingIntelligenceHub` SignalR hub streams `TranscriptSegment`, `ActionItemDetected`, `MeetingSummaryReady` events to participants.
6. **Background & integration:** `ProcessMeetingTranscriptCommandHandler` triggered post-call via outbox event. Creates wiki page via `IWikiIntegrationService`. All processing idempotent. `IMessageBus` consumer for audio segments must be cancellation-aware.
7. **Observability & security:** Log transcript processing duration and action item count. Audio data never persisted in DB — streamed through only. Rate-limit `MeetingIntelligenceHub`. Require explicit user consent (`IsAiEnabled`) before transcription begins.
8. **Rollout:** `add-migration.ps1 -Module Meetings -Name AddMeetingIntelligenceFields`. Requires F1 (RTC) and F18 (Wiki) to be live for full feature. Feature flag `meetings.ai_intelligence.enabled`. Smoke test: enable AI on meeting → end call → `GET /meetings/{id}/ai/action-items` returns extracted items.

---

## 31. Feature F29 — Internal Email & Unified Inbox

### F29 — Overview

**Business rationale:** Organizations currently pay a per-seat fee for Outlook or Gmail to support internal communication. WorkHub Internal Mail eliminates that cost for in-org messaging. Users get a virtual address (`firstname.lastname@{orgSlug}.internal`) and a full-featured inbox within WorkHub — no SMTP, no DNS configuration, no external MX records required. All messages are routed through the database directly. File attachments reuse the existing FileStorage module.

External email (receiving messages from and sending to outside the org) is **not required at this tier** — that is covered by F30 and F31, which are conditional on the business decision to invest in external mail integration. F29 alone already eliminates the need for Gmail/Outlook for internal team communication.

**Outbound external mail** (sending to addresses outside the org like `client@gmail.com`) is included in F29 via a transactional email provider (SendGrid or AWS SES). This is a lightweight addition — the compose UI simply accepts free-text external email addresses alongside internal recipients. **Receiving** external inbound email (strangers emailing your org domain) is out of scope for F29 — that requires DNS/MX setup and is part of F30/F31.

> **Boundary with existing `Infrastructure.Email`:** The existing `IEmailService` in `src/Infrastructure/Email/` handles only system transactional emails (account verification, password reset, invite emails). It is not a mailbox and is never shown to end users. The new `Mail` module is a separate bounded context for user-to-user communication — do not merge them.

### Module Boundary Analysis

Before building, confirm no existing module needs to be split. The answer is **no split required** — but these boundaries must stay clean:

| Concern                                                   | Owned by                                 | Notes                                                                       |
| --------------------------------------------------------- | ---------------------------------------- | --------------------------------------------------------------------------- |
| System transactional emails (verification, reset, invite) | `Infrastructure.Email` (`IEmailService`) | Keep as-is. Never exposed in UI.                                            |
| In-app push notifications (bell icon, mobile push)        | `Notifications` module                   | No overlap with Mail. Notifications ≠ email.                                |
| Real-time chat (rooms, DMs)                               | `Chat` module                            | Real-time ephemeral. Mail = async threaded with subject. Separate concerns. |
| User-to-user email (threaded inbox, internal + outbound)  | **`Mail` module (new)**                  | This feature.                                                               |
| External Gmail/Outlook account sync + inbound             | `Mail` module — Infrastructure layer     | F30/F31 extend the same module; no new module.                              |

**No existing module needs to be split.** The `Mail` module is the only new module needed across F29–F31.

### F29 — New Module Structure

```text
src/Modules/Mail/
  Mail.API/
  Mail.Application/
  Mail.Domain/
  Mail.Infrastructure/
```

### F29 — Domain Layer

**Aggregate:** `src/Modules/Mail/Mail.Domain/Aggregates/MailMessage.cs`

```csharp
MailMessage (aggregate root)
  MailMessageId Id
  Guid ThreadId
  Guid FromUserId
  IReadOnlyList<Guid> ToUserIds
  IReadOnlyList<Guid> CcUserIds
  IReadOnlyList<Guid> BccUserIds           // hidden from non-sender
  IReadOnlyList<string> ExternalToEmails   // external addresses e.g. "client@gmail.com"
  string? ExternalFromAddress              // org verified sender e.g. "team@acme.com"; null = internal only
  string Subject
  string Body                              // HTML-safe content
  IReadOnlyList<MailAttachmentRef> Attachments
  MailFolder SenderFolder                  // Sent | Drafts
  bool IsRead                              // per-recipient row in MailRecipients
  DateTime? StarredAt
  DateTime? SentAt
  DateTime CreatedAt

  Methods:
    static Result<MailMessage> Draft(from, to, cc, bcc, externalTo, subject, body, attachments, utcNow)
    static Result<MailMessage> Send(from, to, cc, bcc, externalTo, subject, body, attachments, utcNow)
    Result MarkAsRead(utcNow)
    Result Star(utcNow)
    Result Unstar()
    Result MoveToFolder(MailFolder newFolder)
```

**Entity:** `src/Modules/Mail/Mail.Domain/Entities/MailThread.cs`

```csharp
MailThread
  Guid Id
  Guid OrgId
  string Subject
  IReadOnlyList<Guid> ParticipantUserIds
  DateTime LastMessageAt
  int MessageCount
```

**Entity:** `src/Modules/Mail/Mail.Domain/Entities/OrgMailSettings.cs`

```csharp
OrgMailSettings
  Guid OrgId (PK)
  ExternalMailProvider Provider           // SendGrid | AwsSes | None
  string? SenderDomain                    // "acme.com" — DNS-verified by org admin
  string? SenderEmail                     // "team@acme.com"
  string? EncryptedApiKey                 // AES-256 via IDataProtectionProvider; never logged
  bool IsVerified
  DateTime? VerifiedAt
```

**Value Object:** `src/Modules/Mail/Mail.Domain/ValueObjects/MailAttachmentRef.cs`

```csharp
MailAttachmentRef(Guid FileStorageFileId, string FileName, long FileSizeBytes, string MimeType)
```

**Enum:** `src/Modules/Mail/Mail.Domain/Enums/MailFolder.cs`

```csharp
Inbox | Sent | Drafts | Trash | Archive | Spam
```

**Enum:** `src/Modules/Mail/Mail.Domain/Enums/ExternalMailProvider.cs`

```csharp
None | SendGrid | AwsSes
```

**Domain Events:**

- `MailSentDomainEvent(MailMessageId, ThreadId, FromUserId, IReadOnlyList<Guid> InternalRecipientUserIds, IReadOnlyList<string> ExternalRecipientEmails)`
- `MailReceivedDomainEvent(MailMessageId, RecipientUserId)`

### F29 — Application Layer

**Commands:**

| File                                                                   | Purpose                                                                                                                                                                                                                             |
| ---------------------------------------------------------------------- | ----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| `Commands/ComposeMail/ComposeMailCommand.cs`                           | `record ComposeMailCommand(string Subject, string Body, List<Guid> ToUserIds, List<Guid> CcUserIds, List<Guid> BccUserIds, List<string> ExternalToEmails, List<Guid> AttachmentFileIds, bool SaveAsDraft) : ICommand<Result<Guid>>` |
| `Commands/ComposeMail/ComposeMailCommandHandler.cs`                    | Creates `MailMessage`; raises `MailSentDomainEvent` — internal delivery and external dispatch handled by separate idempotent event handlers via outbox                                                                              |
| `Commands/ComposeMail/ComposeMailCommandValidator.cs`                  | At least one recipient (internal or external); Subject non-empty; max 50 recipients total; external emails must be valid format; if external recipients present, org must have `OrgMailSettings.IsVerified = true`                  |
| `Commands/ReplyToThread/ReplyToThreadCommand.cs`                       | `record ReplyToThreadCommand(Guid ThreadId, string Body, List<Guid> AttachmentFileIds) : ICommand<Result<Guid>>`                                                                                                                    |
| `Commands/ReplyToThread/ReplyToThreadCommandHandler.cs`                | Appends message to thread; raises `MailSentDomainEvent` to all thread participants                                                                                                                                                  |
| `Commands/ForwardMail/ForwardMailCommand.cs`                           | `record ForwardMailCommand(Guid OriginalMessageId, List<Guid> ToUserIds, List<string> ExternalToEmails, string? PrefixBody) : ICommand<Result<Guid>>`                                                                               |
| `Commands/MoveToFolder/MoveToFolderCommand.cs`                         | `record MoveToFolderCommand(Guid MessageId, MailFolder Target) : ICommand<Result>`                                                                                                                                                  |
| `Commands/MarkAsRead/MarkAsReadCommand.cs`                             | `record MarkAsReadCommand(IReadOnlyList<Guid> MessageIds) : ICommand<Result>`                                                                                                                                                       |
| `Commands/DeleteMail/DeleteMailCommand.cs`                             | Moves to Trash; if already in Trash → permanent delete                                                                                                                                                                              |
| `Commands/ConfigureOrgMailSettings/ConfigureOrgMailSettingsCommand.cs` | `record ConfigureOrgMailSettingsCommand(ExternalMailProvider Provider, string SenderDomain, string SenderEmail, string ApiKey) : ICommand<Result>` — org admin only                                                                 |
| `Commands/VerifyOrgMailDomain/VerifyOrgMailDomainCommand.cs`           | Calls provider API to confirm domain DNS records are valid; sets `IsVerified = true`                                                                                                                                                |

**Event Handler — internal delivery:** `src/Modules/Mail/Mail.Application/Events/MailSentDeliveryHandler.cs`

```text
Extends IdempotentDomainEventHandler<MailSentDomainEvent>
Logic: For each InternalRecipientUserId:
         Insert MailRecipients row (Folder=Inbox, IsRead=false)
         Raise MailReceivedDomainEvent
       Persisted via outbox for guaranteed delivery
```

**Event Handler — outbound external dispatch:** `src/Modules/Mail/Mail.Application/Events/MailSentExternalDispatchHandler.cs`

```text
Extends IdempotentDomainEventHandler<MailSentDomainEvent>
Logic: If ExternalRecipientEmails is empty → skip
       Load OrgMailSettings for sender's org
       If not IsVerified → log warning, skip (validator prevents this; idempotency as safety net)
       Call IExternalMailSender.SendAsync(fromAddress, externalTo, subject, body, attachments)
       Idempotency key prevents duplicate sends on outbox retry
```

**Service:** `src/Modules/Mail/Mail.Application/Services/IExternalMailSender.cs`

```csharp
Task SendAsync(string fromAddress, IReadOnlyList<string> toEmails,
               string subject, string htmlBody,
               IReadOnlyList<MailAttachmentRef> attachments,
               CancellationToken ct);
```

**Queries:**

| File                                                    | Purpose                                                                                                                              |
| ------------------------------------------------------- | ------------------------------------------------------------------------------------------------------------------------------------ |
| `Queries/GetMailThreads/GetMailThreadsQuery.cs`         | `record GetMailThreadsQuery(MailFolder Folder, int Page, int PageSize) : IQuery<Result<PagedList<MailThreadSummaryDto>>>`            |
| `Queries/GetMailThread/GetMailThreadQuery.cs`           | `record GetMailThreadQuery(Guid ThreadId) : IQuery<Result<MailThreadDto>>` — loads all messages in thread                            |
| `Queries/GetUnreadCount/GetUnreadCountQuery.cs`         | `record GetUnreadCountQuery() : IQuery<Result<MailUnreadCountDto>>` — cached per user (TTL 30 s) via `ICachedQuery`                  |
| `Queries/SearchMail/SearchMailQuery.cs`                 | `record SearchMailQuery(string Query, MailFolder? Folder, int Page, int PageSize) : IQuery<Result<PagedList<MailThreadSummaryDto>>>` |
| `Queries/GetOrgMailSettings/GetOrgMailSettingsQuery.cs` | Admin view of current provider config and domain verification status                                                                 |

**DTOs:**

```text
MailThreadSummaryDto(Guid ThreadId, string Subject, string LastMessagePreview,
  int UnreadCount, DateTime LastMessageAt, IReadOnlyList<Guid> ParticipantUserIds)

MailThreadDto(Guid ThreadId, string Subject, IReadOnlyList<MailMessageDto> Messages)

MailMessageDto(Guid Id, Guid FromUserId, string Subject, string Body,
  IReadOnlyList<MailAttachmentRefDto> Attachments, bool IsRead, DateTime SentAt,
  IReadOnlyList<string> ExternalToEmails)

MailUnreadCountDto(int TotalUnread, int InboxUnread)
```

### F29 — Infrastructure Layer

- `src/Modules/Mail/Mail.Infrastructure/EF/MailDbContext.cs` — schema `"mail"`, tables: `mail.MailThreads`, `mail.MailMessages`, `mail.MailRecipients`, `mail.OrgMailSettings`
- `mail.MailRecipients` join table: `(MessageId, RecipientUserId, Folder, IsRead, StarredAt)` — one row per internal recipient per message; external recipients stored as `ExternalToEmails` JSON column on `MailMessages`
- `src/Modules/Mail/Mail.Infrastructure/ReadStores/MailReadStore.cs` — implements `IMailReadStore`
- `src/Modules/Mail/Mail.Infrastructure/Search/MailSearchIndexer.cs` — Elasticsearch indexing; MVP can use SQL `LIKE` and swap later
- **External senders (pick one per deployment via `appsettings.json`):**
  - `src/Modules/Mail/Mail.Infrastructure/Services/SendGridMailSender.cs` — implements `IExternalMailSender` using `SendGrid` NuGet; calls `POST /v3/mail/send`
  - `src/Modules/Mail/Mail.Infrastructure/Services/AwsSesMailSender.cs` — implements `IExternalMailSender` using `AWSSDK.SimpleEmail`
  - Registered via DI factory based on `OrgMailSettings.Provider` at runtime
- `OrgMailSettings.EncryptedApiKey` stored via `IDataProtectionProvider` — **never logged, never returned in API responses**
- **NuGet:** `SendGrid` or `AWSSDK.SimpleEmail`

### F29 — API Layer

**Controller:** `src/Modules/Mail/Mail.API/Controllers/MailController.cs`

```text
POST   /api/v1/mail/compose                      → ComposeMailCommand
POST   /api/v1/mail/threads/{threadId}/reply     → ReplyToThreadCommand
POST   /api/v1/mail/messages/{id}/forward        → ForwardMailCommand
GET    /api/v1/mail/threads?folder={folder}      → GetMailThreadsQuery
GET    /api/v1/mail/threads/{threadId}           → GetMailThreadQuery
GET    /api/v1/mail/unread-count                 → GetUnreadCountQuery
GET    /api/v1/mail/search?q={query}             → SearchMailQuery
PUT    /api/v1/mail/messages/{id}/folder         → MoveToFolderCommand
PATCH  /api/v1/mail/messages/mark-read           → MarkAsReadCommand
DELETE /api/v1/mail/messages/{id}                → DeleteMailCommand
```

**Controller:** `src/Modules/Mail/Mail.API/Controllers/MailAdminController.cs`

```text
GET    /api/v1/mail/settings                   → GetOrgMailSettingsQuery        (org admin)
PUT    /api/v1/mail/settings                   → ConfigureOrgMailSettingsCommand (org admin)
POST   /api/v1/mail/settings/verify-domain     → VerifyOrgMailDomainCommand      (org admin)
```

**SignalR push:** `IRealtimeEventPublisher` — on `MailReceivedDomainEvent` push `mail.new_message` to recipient. Client auto-refreshes inbox badge and thread list.

**Module wiring:** `src/Modules/Mail/Mail.API/MailModule.cs`

### F29 — Migration

```powershell
.\tools\add-migration.ps1 -Module Mail -Name "AddMailTables"
```

### F29 — Delivery Breakdown

1. **Scope:** New `Mail` module. In-scope: compose (internal + outbound external via SendGrid/SES), reply, forward, thread view, folder management (Inbox/Sent/Drafts/Trash/Archive), mark-read, search, SignalR new-message push, org-admin external mail provider config + domain verify. Out-of-scope: inbound external receiving (F30/F31), email aliases, mailing lists, calendar-invite-in-email.
2. **Domain:** `MailMessage` aggregate root (threadId, toUserIds, externalToEmails, subject, body, attachments, MailFolder); `MailThread` entity; `OrgMailSettings` entity (provider, senderDomain, encryptedApiKey, IsVerified); `MailAttachmentRef` value object; `MailFolder`/`ExternalMailProvider` enums. 2 domain events (`MailSentDomainEvent`, `MailReceivedDomainEvent`).
3. **Application slices:** 8 commands (ComposeMail, ReplyToThread, ForwardMail, MoveToFolder, MarkAsRead, DeleteMail, ConfigureOrgMailSettings, VerifyOrgMailDomain), 5 queries (GetMailThreads paginated, GetMailThread, GetUnreadCount `ICachedQuery` 30s, SearchMail, GetOrgMailSettings). `IExternalMailSender` interface. 2 idempotent event handlers (internal delivery + external dispatch).
4. **Infrastructure:** `MailDbContext` schema `mail` — tables: `mail.MailThreads`, `mail.MailMessages`, `mail.MailRecipients`, `mail.OrgMailSettings`. `SendGridMailSender` + `AwsSesMailSender` both implement `IExternalMailSender`; registered by DI factory from `OrgMailSettings.Provider`. `MailReadStore`. `OrgMailSettings.EncryptedApiKey` via `IDataProtectionProvider` — never logged, never returned in API.
5. **API contracts:** 10 endpoints on `MailController` (compose/reply/forward/folder/mark-read/delete/search/thread list/thread detail/unread-count). 3 endpoints on `MailAdminController` (settings GET/PUT, verify-domain POST). `IdempotencyFilter` on compose/reply/forward.
6. **Background & integration:** `MailSentDeliveryHandler` (per-recipient inbox row via outbox). `MailSentExternalDispatchHandler` (calls `IExternalMailSender` only when `ExternalToEmails` non-empty and `IsVerified = true`). Both extend `IdempotentDomainEventHandler<MailSentDomainEvent>`. SignalR push `mail.new_message` on `MailReceivedDomainEvent`.
7. **Observability & security:** Never log `EncryptedApiKey`, `Body` content, or BCC recipients. Log send events with message ID and recipient count only. Validate external email address format. Require `IsVerified = true` before external dispatch (validator + idempotency safety net). Rate-limit compose to prevent spam.
8. **Rollout:** `add-migration.ps1 -Module Mail -Name AddMailTables`. Configure SendGrid/SES credentials in `appsettings.json` (secrets manager in prod). Register `MailModule`. Feature flag `mail.internal.enabled`. Smoke tests: compose to internal user → recipient sees message in inbox; compose with external recipient + verified domain → external email dispatched.

---

## 32. Feature F30 — Gmail External Integration

### F30 — Overview

**Business rationale:** Once F29 (Internal Mail) is live, teams can optionally connect a personal or shared Gmail account to bring **external** emails into the same WorkHub inbox. No more switching apps to handle client or partner communication. Emails from Gmail appear in a `Gmail` source folder. Emails composed in WorkHub can optionally be sent via the connected Gmail SMTP identity (so the reply-from address matches the user's real Gmail address). This feature is **conditional** — the engineering investment should only be made once F29 is stable and there is clear demand.

> This feature extends the `Mail` module (Infrastructure + Application layers). No new module is created.

### Domain Changes (Mail module)

**New entity:** `src/Modules/Mail/Mail.Domain/Entities/ExternalMailAccount.cs`

```csharp
ExternalMailAccount
  Guid Id
  Guid UserId
  ExternalMailProvider Provider          // Gmail | Outlook
  string Email                           // connected external email address
  string EncryptedAccessToken            // AES-256 via IDataProtectionProvider
  string EncryptedRefreshToken
  DateTime TokenExpiresAt
  string? GmailHistoryId                 // for Gmail incremental sync (F30)
  string? OutlookDeltaToken              // for Outlook delta sync (F31)
  DateTime LastSyncAt
  bool IsActive

  Methods:
    static ExternalMailAccount Connect(userId, provider, email, accessToken, refreshToken, expiresAt, utcNow)
    void UpdateTokens(newAccessToken, newRefreshToken, newExpiresAt)
    void RecordSync(historyId, utcNow)
    void Deactivate()
```

**Domain Events:**

- `ExternalMailAccountConnectedDomainEvent(UserId, Provider, Email)`
- `ExternalMailAccountDisconnectedDomainEvent(UserId, Provider)`

### F30 — Application Layer

**Commands:**

| File                                                      | Purpose                                                                                               |
| --------------------------------------------------------- | ----------------------------------------------------------------------------------------------------- |
| `Commands/ConnectGmail/ConnectGmailCommand.cs`            | `record ConnectGmailCommand(string AuthorizationCode) : ICommand<Result>`                             |
| `Commands/ConnectGmail/ConnectGmailCommandHandler.cs`     | Exchanges OAuth code via `IGmailOAuthService`; stores encrypted tokens in `ExternalMailAccount`       |
| `Commands/DisconnectGmail/DisconnectGmailCommand.cs`      | Revokes token via Google API; soft-deletes integration                                                |
| `Commands/SyncGmailInbox/SyncGmailInboxCommand.cs`        | `record SyncGmailInboxCommand(Guid UserId) : ICommand<Result>` — internal; triggered by scheduled job |
| `Commands/SyncGmailInbox/SyncGmailInboxCommandHandler.cs` | Calls `IGmailSyncService.SyncAsync(...)`, creates `MailMessage` entries sourced from Gmail            |

**Queries:**

| File                                                                | Purpose                                                      |
| ------------------------------------------------------------------- | ------------------------------------------------------------ |
| `Queries/GetConnectedMailAccounts/GetConnectedMailAccountsQuery.cs` | Returns list of connected external accounts for current user |

**New SharedKernel service:** `src/SharedKernel/Mail/IExternalMailSyncService.cs`

```csharp
Task SyncAsync(Guid userId, CancellationToken ct);
Task<string> GetOAuthRedirectUrlAsync(ExternalMailProvider provider);
```

**Scheduled Job:** `src/WorkHub.OutboxWorker/Handlers/GmailInboxSyncHandler.cs`

```text
Implements IScheduledJobHandler
Schedule: every 5 minutes
Logic:
  1. Load all active ExternalMailAccounts WHERE Provider = Gmail
  2. For each → dispatch SyncGmailInboxCommand (per-user, via IRequestSender)
  3. On 401/token expiry → refresh token automatically; on persistent failure → Deactivate, push SignalR mail.integration_error
  4. Uses Gmail History API (incremental from historyId) — NOT a full re-fetch
```

### F30 — Infrastructure Layer

- `src/Modules/Mail/Mail.Infrastructure/Services/GmailOAuthService.cs` implements `IGmailOAuthService`:
  - Generates OAuth redirect URL with scopes `gmail.readonly`, `gmail.send`, `gmail.labels`
  - Exchanges authorization code for access + refresh tokens
  - Token refresh on 401 responses
- `src/Modules/Mail/Mail.Infrastructure/Services/GmailSyncService.cs` implements `IGmailSyncService`:
  - Uses Gmail History API (`users.history.list`) from stored `historyId` — only fetches changes, not full inbox
  - Maps Gmail message → `MailMessage` domain entity with `SourceFolder = Gmail`
  - Pushes `MailReceivedDomainEvent` per new message; SignalR client auto-refreshes
  - Updates `GmailHistoryId` after successful sync
- Token storage: all tokens encrypted via `IDataProtectionProvider` (ASP.NET Core Data Protection) — keys stored in Redis; **never logged**
- **NuGet:** `Google.Apis.Gmail.v1`, `Google.Apis.Auth`
- EF migration adds `ExternalMailAccounts` table to `MailDbContext`

### F30 — API Layer

**Add to** `src/Modules/Mail/Mail.API/Controllers/MailIntegrationsController.cs`:

```text
GET  /api/v1/mail/integrations                    → GetConnectedMailAccountsQuery
GET  /api/v1/mail/integrations/gmail/connect      → returns Google OAuth redirect URL
GET  /api/v1/mail/integrations/gmail/callback     → ConnectGmailCommand (OAuth code exchange)
DELETE /api/v1/mail/integrations/gmail            → DisconnectGmailCommand
```

### F30 — Migration

```powershell
.\tools\add-migration.ps1 -Module Mail -Name "AddExternalMailAccounts"
```

### F30 — Delivery Breakdown

1. **Scope:** Extends `Mail` module. No new module. In-scope: Gmail OAuth connect/disconnect, incremental inbox sync via History API, map Gmail messages to `MailMessage` entities with `SourceFolder = Gmail`, token refresh on 401, SignalR error push on persistent failure. Out-of-scope: Gmail label sync beyond Inbox, Gmail SMTP send (use internal outbound from F29), Calendar sync (separate concern).
2. **Domain:** `ExternalMailAccount` entity (provider, email, encryptedTokens, GmailHistoryId, LastSyncAt, IsActive). Added to `Mail` module domain. Domain events `ExternalMailAccountConnectedDomainEvent`, `ExternalMailAccountDisconnectedDomainEvent`.
3. **Application slices:** 3 commands (ConnectGmail, DisconnectGmail, SyncGmailInbox), 1 query (GetConnectedMailAccounts). `IGmailOAuthService` + `IGmailSyncService` interfaces. `GmailInboxSyncHandler` `IScheduledJobHandler` every 5 min.
4. **Infrastructure:** `GmailOAuthService` (Google OAuth token exchange, scopes: `gmail.readonly`/`gmail.send`/`gmail.labels`). `GmailSyncService` (Gmail History API incremental from `historyId`, maps to `MailMessage`). All tokens encrypted via `IDataProtectionProvider`. EF migration adds `mail.ExternalMailAccounts` table. NuGet: `Google.Apis.Gmail.v1`, `Google.Apis.Auth`.
5. **API contracts:** 4 endpoints on `MailIntegrationsController` (list integrations, `/gmail/connect` redirect, `/gmail/callback` OAuth exchange, DELETE disconnect). OAuth callback must be HTTPS; state parameter validated to prevent CSRF.
6. **Background & integration:** `GmailInboxSyncHandler` scheduled every 5 min — per-user dispatch via `IRequestSender`. On 401 → MSAL-style silent token refresh; on persistent failure → `Deactivate()` + push `mail.integration_error` via `IRealtimeEventPublisher`. Each sync is idempotent (History API from stored `historyId`).
7. **Observability & security:** Never log access or refresh tokens. Log sync events with account ID (not email address at INFO). Validate OAuth state parameter to prevent CSRF. Alert on consecutive sync failures for same account.
8. **Rollout:** `add-migration.ps1 -Module Mail -Name AddExternalMailAccounts`. Configure Google OAuth client ID/secret in secrets manager. Feature flag `mail.gmail_integration.enabled` (requires F29 live). Smoke test: connect Gmail → sync job runs → Gmail messages appear in WorkHub inbox under Gmail source folder.

---

## 33. Feature F31 — Outlook / Microsoft 365 Integration

### F31 — Overview

Mirror of F30 for the Microsoft ecosystem. Critical for enterprise customers running M365. Uses the Microsoft Graph API (`/me/messages`) with delta-link change tracking (analogous to Gmail's historyId). Because Microsoft Identity supports multi-tenant and single-tenant app registrations, this integration also unlocks future Microsoft 365 calendar sync and Teams meeting joins for F28. **Conditional** — implement after F30 is proven and there is enterprise demand.

> Extends the `Mail` module via the same `ExternalMailAccount` entity introduced in F30. **No new DB migration required** — the `Provider = Outlook` discriminator reuses the same table; only the `OutlookDeltaToken` column (nullable, already defined in F30 entity) is activated.

### F31 — Application Layer

**Commands:**

| File                                                          | Purpose                                                                                                                    |
| ------------------------------------------------------------- | -------------------------------------------------------------------------------------------------------------------------- |
| `Commands/ConnectOutlook/ConnectOutlookCommand.cs`            | `record ConnectOutlookCommand(string AuthorizationCode, string? TenantId) : ICommand<Result>`                              |
| `Commands/ConnectOutlook/ConnectOutlookCommandHandler.cs`     | MSAL token exchange via `IOutlookOAuthService`; stores encrypted tokens in `ExternalMailAccount` with `Provider = Outlook` |
| `Commands/DisconnectOutlook/DisconnectOutlookCommand.cs`      | Revokes token via Microsoft identity endpoint; deactivates integration                                                     |
| `Commands/SyncOutlookInbox/SyncOutlookInboxCommand.cs`        | `record SyncOutlookInboxCommand(Guid UserId) : ICommand<Result>` — triggered by scheduled job                              |
| `Commands/SyncOutlookInbox/SyncOutlookInboxCommandHandler.cs` | Calls `IOutlookSyncService.SyncAsync(...)`                                                                                 |

**Scheduled Job:** `src/WorkHub.OutboxWorker/Handlers/OutlookInboxSyncHandler.cs`

```text
Implements IScheduledJobHandler
Schedule: every 5 minutes
Logic:
  1. Load active ExternalMailAccounts WHERE Provider = Outlook
  2. For each → dispatch SyncOutlookInboxCommand
  3. On token expiry → MSAL silent token refresh; on persistent failure → Deactivate, push SignalR mail.integration_error
  4. Uses Graph delta link (stored in OutlookDeltaToken) — incremental, not full re-fetch
```

### F31 — Infrastructure Layer

- `src/Modules/Mail/Mail.Infrastructure/Services/OutlookOAuthService.cs` implements `IOutlookOAuthService`:
  - Generates OAuth redirect URL for Microsoft Identity Platform (v2.0 endpoint)
  - Scopes: `Mail.Read`, `Mail.Send`, `offline_access`
  - Supports both personal Microsoft accounts and M365 tenant accounts (common or tenant-specific)
  - MSAL `ConfidentialClientApplication` for server-side token exchange
- `src/Modules/Mail/Mail.Infrastructure/Services/OutlookSyncService.cs` implements `IOutlookSyncService`:
  - Microsoft Graph `/me/mailFolders/inbox/messages/delta` — stores `@odata.deltaLink` as `OutlookDeltaToken`
  - Maps Graph `Message` → `MailMessage` domain entity with `SourceFolder = Outlook`
  - Pushes `MailReceivedDomainEvent` per new message
  - Updates `OutlookDeltaToken` after sync
- Token storage: same `IDataProtectionProvider` pattern as F30 — **never logged**
- **NuGet:** `Microsoft.Graph`, `Microsoft.Identity.Client`

### F31 — API Layer

**Add to** `src/Modules/Mail/Mail.API/Controllers/MailIntegrationsController.cs`:

```text
GET    /api/v1/mail/integrations/outlook/connect    → returns Microsoft OAuth redirect URL
GET    /api/v1/mail/integrations/outlook/callback   → ConnectOutlookCommand
DELETE /api/v1/mail/integrations/outlook            → DisconnectOutlookCommand
```

### F31 — Migration

No new migration — reuses `mail.ExternalMailAccounts` table added in F30.

### F31 — Delivery Breakdown

1. **Scope:** Extends `Mail` module. No new module. In-scope: Microsoft 365/Outlook OAuth connect/disconnect via MSAL (supports personal + M365 tenant accounts), incremental inbox sync via Graph delta link, token refresh via MSAL silent flow, SignalR error push on failure. Out-of-scope: Teams chat sync, M365 Calendar sync (separate feature), Shared Mailbox support (tenant admin required).
2. **Domain:** Same `ExternalMailAccount` entity from F30 with `Provider = Outlook`. Uses `OutlookDeltaToken` column (already defined as nullable in F30 entity — no schema change needed). Domain events reuse F30's `ExternalMailAccountConnectedDomainEvent`/`ExternalMailAccountDisconnectedDomainEvent`.
3. **Application slices:** 3 commands (ConnectOutlook, DisconnectOutlook, SyncOutlookInbox), no new queries (reuses `GetConnectedMailAccounts`). `IOutlookOAuthService` + `IOutlookSyncService` interfaces. `OutlookInboxSyncHandler` `IScheduledJobHandler` every 5 min.
4. **Infrastructure:** `OutlookOAuthService` (MSAL `ConfidentialClientApplication`, v2.0 endpoint, scopes: `Mail.Read`/`Mail.Send`/`offline_access`, supports common + tenant). `OutlookSyncService` (Microsoft Graph `/me/mailFolders/inbox/messages/delta`, stores `@odata.deltaLink` as `OutlookDeltaToken`). All tokens encrypted via `IDataProtectionProvider`. NuGet: `Microsoft.Graph`, `Microsoft.Identity.Client`.
5. **API contracts:** 3 new endpoints on `MailIntegrationsController` (`/outlook/connect` redirect, `/outlook/callback` OAuth exchange, DELETE disconnect). OAuth state parameter validated. Multi-tenant: accept optional `tenantId` in `ConnectOutlookCommand`.
6. **Background & integration:** `OutlookInboxSyncHandler` scheduled every 5 min, same pattern as F30. MSAL silent token refresh on expiry. On persistent failure → `Deactivate()` + push `mail.integration_error`. Delta link sync is idempotent.
7. **Observability & security:** Same security posture as F30. Never log tokens. `tenantId` stored but not logged at INFO. Validate redirect URI is registered in Azure AD app. Alert on consecutive sync failures.
8. **Rollout:** No new migration (reuses F30 `mail.ExternalMailAccounts` table). Configure Azure AD app client ID/secret in secrets manager. Feature flag `mail.outlook_integration.enabled` (requires F29 + F30 live). Smoke test: connect Outlook account → sync job runs → inbox messages appear in WorkHub with `SourceFolder = Outlook`.

---

## 34. Execution Order & Dependencies

```text
Wave 1 — Foundation (F1–F10)
  F2 (2FA)  →  F1 (Voice/Video)  →  F3 (Presence)  →  F4 (Leave)  →  F5 (Dashboard)
       ↓
  F7 (API Keys)  →  F6 (Webhooks)  →  F9 (Push)  →  F8 (Templates)  →  F10 (Analytics)

Wave 2 — Competitive Edge (F11–F16)
  F11 (Meeting AI)  →  F12 (Focus Mode)  →  F14 (Async Video Basic)
       ↓
  F15 (Capacity Planning)  →  F16 (Rule Engine)

Wave 3 — Competitive Moat (F17–F22)
  F18 (Wiki/Docs)  →  F17 (AI Brain)*  →  F22 (OKR)
       ↓
  F19 (Onboarding)  →  F20 (Time Tracking)  →  F21 (Client Portal)

Wave 4 — Growth Engine (F23–F25)
  F23 (Migration Importer)  →  F25 (Freemium)  →  F24 (Marketplace/GitHub)

Wave 5 — 2026 Differentiators (F26–F28)
  F26 (Async Video Full)**  →  F28 (Meeting Intelligence)*  →  F27 (AI Automation)***

Wave 6 — Unified Inbox & External Mail (F29–F31, conditional)
  F29 (Internal Email)  →  F30 (Gmail)****  →  F31 (Outlook/M365)****
```

> `*` F17 (AI Brain) requires F18 (Wiki) content to be indexed first.
> `*` F28 (Meeting Intelligence) requires F1 (Voice/Video) call infrastructure.
> `**` F26 extends F14 — implement F14 first; F26 adds transcription and AI summary columns.
> `***` F27 extends F16 — implement F16 first; F27 adds AI suggestion layer on same module.
> `****` F30 and F31 are conditional. F29 can ship independently at any wave. F31 requires F30 (shared `ExternalMailAccount` table).

### Effort Estimates

| Feature                                                          | New Module?                         | New DB Tables   | Est. Files | Relative Effort |
| ---------------------------------------------------------------- | ----------------------------------- | --------------- | ---------- | --------------- |
| F2 — 2FA/TOTP                                                    | No                                  | 2               | ~18        | Medium          |
| F1 — Voice/Video                                                 | Yes                                 | 2               | ~25        | Large           |
| F3 — Presence                                                    | No                                  | 0 (Redis)       | ~10        | Small           |
| F4 — Leave                                                       | Yes                                 | 3               | ~28        | Large           |
| F5 — Dashboard                                                   | No                                  | 0               | ~6         | Small           |
| F6 — Webhooks                                                    | Yes                                 | 2               | ~22        | Large           |
| F7 — API Keys                                                    | No                                  | 1               | ~10        | Small           |
| F8 — Task Templates                                              | No                                  | 2               | ~14        | Medium          |
| F9 — Push Notifications                                          | No                                  | 1               | ~12        | Medium          |
| F10 — Analytics                                                  | No                                  | 2               | ~14        | Medium          |
| F11 — AI Meeting Summaries                                       | No (extends Meetings)               | 2               | ~12        | Medium          |
| F12 — Focus Mode & Digest                                        | No (extends Users + Notifs)         | 1               | ~10        | Small           |
| F14 — Async Video Basic                                          | No (extends Chat)                   | 1               | ~8         | Small           |
| F15 — Capacity Planning                                          | No (extends Tasks + Org)            | 1               | ~10        | Small-Medium    |
| F16 — No-Code Rule Engine                                        | Yes (Automation module)             | 1               | ~18        | Medium          |
| F17 — AI Organizational Brain                                    | Yes                                 | 1               | ~20        | Large           |
| F18 — Wiki / Collaborative Docs                                  | Yes                                 | 3               | ~28        | Large           |
| F19 — Smart Onboarding                                           | No                                  | 2               | ~12        | Medium          |
| F20 — Time Tracking                                              | Yes                                 | 1               | ~18        | Medium          |
| F21 — Client / Guest Portal                                      | Yes                                 | 2               | ~22        | Large           |
| F22 — OKR & Goals                                                | Yes                                 | 2               | ~20        | Large           |
| F23 — Migration Importer                                         | Yes                                 | 1               | ~20        | Large           |
| F24 — Marketplace / GitHub Integration                           | No (extends Webhooks)               | 1               | ~14        | Medium          |
| F25 — Freemium & Viral Mechanics                                 | No                                  | 0               | ~10        | Small           |
| F26 — Async Video Full (extends F14)                             | No (extends Chat)                   | 0 additive cols | ~10        | Medium          |
| F27 — AI Automation Builder (extends F16)                        | No (extends Automation)             | 0               | ~14        | Medium          |
| F28 — Meeting Intelligence                                       | No (extends Meetings)               | 1               | ~16        | Medium          |
| F29 — Internal Email & Unified Inbox + outbound via SendGrid/SES | Yes (Mail module)                   | 4               | ~35        | Large           |
| F30 — Gmail Integration (conditional)                            | No (extends Mail)                   | 1               | ~12        | Medium          |
| F31 — Outlook/M365 Integration (conditional)                     | No (extends Mail, reuses F30 table) | 0               | ~10        | Small-Medium    |

---

## 35. Architecture Constraints Reminder

All features must comply with these non-negotiables:

### Dependency Direction

```text
API → Application → Domain
Infrastructure implements contracts from Application/Domain
```

### Module Isolation

- No direct domain references between modules
- Cross-module communication: domain events via outbox **or** SharedKernel integration service interfaces
- Integration event handlers must extend `IdempotentDomainEventHandler<TEvent>`

### Naming

- New modules follow `<Module>.API / .Application / .Domain / .Infrastructure`
- Vertical slice layout: `Commands/<UseCase>/` and `Queries/<UseCase>/`
- Controllers are thin: build command/query → `_sender.Send(...)` → `ToActionResult()`

### Database

- Each new module gets its own `DbContext` with its own schema
- Migrations per module via `.\tools\add-migration.ps1`
- All schema changes must be additive and backward-compatible

### Security

- All new controllers require `[Authorize]`
- Org-scoped resources implement `IOrganizationScoped` for automatic EF query filter
- No plaintext secrets at rest (TOTP: AES-256 encrypted; API keys: SHA-256 hashed; webhook secrets: HMAC key hashed)
- New SignalR hubs: apply `HubRateLimitingFilter`

### Testing

Before marking any feature complete:

1. `dotnet build src/WebApi/WebApi.csproj --configuration Release` → 0 errors
2. `dotnet build src/WorkHub.OutboxWorker/WorkHub.OutboxWorker.csproj --configuration Release` → 0 errors
3. `dotnet test tests/UnitTests/UnitTests.csproj --no-build --configuration Release` → all tests pass
4. Architecture tests in `tests/UnitTests/Architecture/ArchitectureRulesTests.cs` must not fail
