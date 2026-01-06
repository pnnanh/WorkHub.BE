# BACKEND FEATURE ANALYSIS  
## Company Management System (WorkHub)

> **Purpose**  
This document provides a comprehensive breakdown of all features to be implemented across all modules,
following the architecture defined in `ai_backend_autocoding_guide.md` and `architecture_decisions.md`.

---

## 1. MODULES OVERVIEW

Based on the AI Backend Auto-Coding Guide and the solution structure, the system is organized into **11 modules**:

| Module        | Purpose                                | Status | Priority | Dependencies |
|--------------|----------------------------------------|--------|----------|--------------|
| Auth         | User authentication & authorization    | NEW    | P0       | Users        |
| Users        | User management                         | NEW    | P0       | -            |
| Organization | Company/organization structure          | NEW    | P1       | Users        |
| Teams        | Team management                         | NEW    | P1       | Organization, Users |
| Tasks        | Task/work item management               | NEW    | P2       | Teams, Users |
| Calendar     | Calendar & scheduling                  | NEW    | P2       | Users        |
| Meetings     | Meeting management                      | NEW    | P3       | Calendar, Users |
| Notifications| User notifications                     | NEW    | P3       | All modules  |
| FileStorage  | File upload/download                   | NEW    | P3       | Users        |
| Chat         | Messaging & collaboration              | NEW    | P3       | Teams, Users |
| AuditLog     | Activity tracking                      | NEW    | P3       | All modules  |

**Priority Legend:**
- P0: Foundation (must implement first)
- P1: Structure (core business entities)
- P2: Core functionality
- P3: Supporting features

---

## 2. FEATURE LIST BY MODULE

---

## AUTH MODULE

**Aggregate Root:** RefreshToken (Auth), User (cross-reference from Users)

| Feature | Type | Command/Query | Return Type | Key Properties | Business Rules | Domain Events | HTTP Endpoint |
|---------|------|--------------|-------------|----------------|----------------|---------------|---------------|
| Register User | NEW | Command | Result\<Guid\> | Email, Password, FirstName, LastName | Email unique, strong password (min 8 chars, uppercase, lowercase, digit), status = PENDING, generate verification token | UserRegisteredDomainEvent | POST /api/v1/auth/register |
| Login User | NEW | Command | Result\<LoginResponse\> | Email, Password | User ACTIVE, valid password hash, generate JWT (15min), generate refresh token (7 days), prevent brute-force (5 attempts) | UserLoggedInDomainEvent | POST /api/v1/auth/login |
| Refresh Token | NEW | Command | Result\<RefreshTokenResponse\> | RefreshToken | Token valid & not expired, rotate token (one-time use), invalidate old token | TokenRefreshedDomainEvent | POST /api/v1/auth/refresh |
| Verify Email | NEW | Command | Result | UserId, VerificationToken | Token valid & not expired (24h), status PENDING → ACTIVE | EmailVerifiedDomainEvent | POST /api/v1/auth/verify-email |
| Change Password | NEW | Command | Result | UserId, OldPassword, NewPassword | Old password valid, new ≠ old, same strength rules | PasswordChangedDomainEvent | PUT /api/v1/auth/change-password |
| Logout | NEW | Command | Result | UserId, RefreshToken | Invalidate refresh token, add to blacklist (Redis, optional) | UserLoggedOutDomainEvent | POST /api/v1/auth/logout |
| Forgot Password | NEW | Command | Result | Email | User exists, generate reset token (1h expiry), send email | PasswordResetRequestedDomainEvent | POST /api/v1/auth/forgot-password |
| Reset Password | NEW | Command | Result | ResetToken, NewPassword | Token valid & not expired, hash new password | PasswordResetDomainEvent | POST /api/v1/auth/reset-password |

**Strongly-Typed IDs:**
- RefreshTokenId
- UserId (from Users module)

**Value Objects:**
- Email (SharedKernel)
- PasswordHash (Auth.Domain)
- VerificationToken (Auth.Domain)
- ResetToken (Auth.Domain)

**Infrastructure Services:**
- IJwtTokenGenerator
- IPasswordHasher
- IRefreshTokenRepository
- IEmailService (from global Infrastructure)

---

## USERS MODULE

**Aggregate Root:** User

| Feature | Type | Command/Query | Return Type | Key Properties | Business Rules | Domain Events | HTTP Endpoint |
|---------|------|--------------|-------------|----------------|----------------|---------------|---------------|
| Get User Profile | NEW | Query | Result\<UserProfileDto\> | UserId | Only ACTIVE users, return full profile | - | GET /api/v1/users/{id} |
| Update Profile | NEW | Command | Result | FirstName, LastName, Phone, Avatar, Bio | Only self or admin, email immutable, phone validation | UserProfileUpdatedDomainEvent | PUT /api/v1/users/{id}/profile |
| Deactivate User | NEW | Command | Result | UserId, Reason | Admin or self only, status → INACTIVE, soft delete, cascade to org/teams | UserDeactivatedDomainEvent | DELETE /api/v1/users/{id} |
| Activate User | NEW | Command | Result | UserId | Admin only, status INACTIVE → ACTIVE | UserActivatedDomainEvent | PUT /api/v1/users/{id}/activate |
| Assign Role | NEW | Command | Result | UserId, RoleId | Admin only, validate role exists, user not already have role | RoleAssignedDomainEvent | POST /api/v1/users/{id}/roles |
| Remove Role | NEW | Command | Result | UserId, RoleId | Admin only, cannot remove last role | RoleRemovedDomainEvent | DELETE /api/v1/users/{id}/roles/{roleId} |
| List Users | NEW | Query | PagedList\<UserListItemDto\> | PageNumber, PageSize, SearchTerm, RoleFilter, StatusFilter, OrganizationId | Pagination mandatory, filter by role/team/org, search by name/email | - | GET /api/v1/users |
| Get User By Email | NEW | Query | Result\<UserDto\> | Email | Internal use (for auth) | - | - |

**Strongly-Typed IDs:**
- UserId
- RoleId

**Value Objects:**
- Email (SharedKernel)
- PhoneNumber (SharedKernel)
- UserStatus (enum: Pending, Active, Inactive, Suspended)

**Child Entities:**
- UserRole (many-to-many with Role)

**Repository Methods:**
- GetByIdAsync
- GetByEmailAsync
- ExistsAsync
- AddAsync
- UpdateAsync
- GetPagedAsync

---

## ORGANIZATION MODULE

**Aggregate Root:** Organization

| Feature | Type | Command/Query | Return Type | Key Properties | Business Rules | Domain Events | HTTP Endpoint |
|---------|------|--------------|-------------|----------------|----------------|---------------|---------------|
| Create Organization | NEW | Command | Result\<Guid\> | Name, Description, Industry, LogoUrl | Name unique globally, creator automatically becomes owner, initial member count = 1 | OrganizationCreatedDomainEvent | POST /api/v1/organizations |
| Update Organization | NEW | Command | Result | OrganizationId, Name, Description, Industry, LogoUrl | Owner or admin only, name unique if changed | OrganizationUpdatedDomainEvent | PUT /api/v1/organizations/{id} |
| Get Organization Details | NEW | Query | Result\<OrganizationDetailsDto\> | OrganizationId | Include members count, teams count, created date | - | GET /api/v1/organizations/{id} |
| Add Member | NEW | Command | Result | OrganizationId, UserId, Role | User exists & ACTIVE, not already member, validate role (Member, Admin, Owner) | MemberAddedDomainEvent | POST /api/v1/organizations/{id}/members |
| Remove Member | NEW | Command | Result | OrganizationId, UserId | Cannot remove owner, owner/admin only, cascade remove from teams | MemberRemovedDomainEvent | DELETE /api/v1/organizations/{id}/members/{userId} |
| Update Member Role | NEW | Command | Result | OrganizationId, UserId, NewRole | Owner/admin only, cannot demote owner, validate new role | MemberRoleUpdatedDomainEvent | PUT /api/v1/organizations/{id}/members/{userId}/role |
| List Members | NEW | Query | PagedList\<OrganizationMemberDto\> | OrganizationId, PageNumber, PageSize, RoleFilter | Pagination mandatory, filter by role | - | GET /api/v1/organizations/{id}/members |
| Archive Organization | NEW | Command | Result | OrganizationId | Owner only, status → ARCHIVED, soft delete, cascade to teams/tasks | OrganizationArchivedDomainEvent | DELETE /api/v1/organizations/{id} |
| List Organizations | NEW | Query | PagedList\<OrganizationListItemDto\> | UserId, PageNumber, PageSize | Only orgs where user is member | - | GET /api/v1/organizations |

**Strongly-Typed IDs:**
- OrganizationId
- UserId

**Value Objects:**
- OrganizationName (max 100 chars, unique)
- Industry (enum or string)

**Child Entities:**
- OrganizationMember (UserId, Role, JoinedAt)

**Enums:**
- OrganizationMemberRole (Owner, Admin, Member)
- OrganizationStatus (Active, Archived)

---

## TEAMS MODULE

**Aggregate Root:** Team

| Feature | Type | Command/Query | Return Type | Key Properties | Business Rules | Domain Events | HTTP Endpoint |
|---------|------|--------------|-------------|----------------|----------------|---------------|---------------|
| Create Team | NEW | Command | Result\<Guid\> | OrganizationId, Name, Description, LeadId | Name unique per organization, creator or LeadId becomes lead, lead must be org member | TeamCreatedDomainEvent | POST /api/v1/teams |
| Update Team | NEW | Command | Result | TeamId, Name, Description, LeadId | Lead or org admin only, name unique in org if changed | TeamUpdatedDomainEvent | PUT /api/v1/teams/{id} |
| Add Member | NEW | Command | Result | TeamId, UserId, Role | User must be org member, not already team member, validate role (Lead, Member) | TeamMemberAddedDomainEvent | POST /api/v1/teams/{id}/members |
| Remove Member | NEW | Command | Result | TeamId, UserId | Cannot remove lead (must transfer first), lead/admin only | TeamMemberRemovedDomainEvent | DELETE /api/v1/teams/{id}/members/{userId} |
| Transfer Lead | NEW | Command | Result | TeamId, NewLeadId | Current lead or org admin only, new lead must be team member | TeamLeadTransferredDomainEvent | PUT /api/v1/teams/{id}/transfer-lead |
| Archive Team | NEW | Command | Result | TeamId | Lead or org admin only, archive all child tasks, status → ARCHIVED | TeamArchivedDomainEvent | DELETE /api/v1/teams/{id} |
| Get Team Details | NEW | Query | Result\<TeamDetailsDto\> | TeamId | Include member count, active tasks count | - | GET /api/v1/teams/{id} |
| List Teams | NEW | Query | PagedList\<TeamListItemDto\> | OrganizationId, PageNumber, PageSize, SearchTerm | Pagination mandatory, filter by organization | - | GET /api/v1/teams |
| Get Team Members | NEW | Query | PagedList\<TeamMemberDto\> | TeamId, PageNumber, PageSize | List all team members with roles | - | GET /api/v1/teams/{id}/members |

**Strongly-Typed IDs:**
- TeamId
- OrganizationId
- UserId

**Value Objects:**
- TeamName (max 100 chars, unique per org)

**Child Entities:**
- TeamMember (UserId, Role, JoinedAt)

**Enums:**
- TeamMemberRole (Lead, Member)
- TeamStatus (Active, Archived)

---

## TASKS MODULE

**Aggregate Root:** Task

| Feature | Type | Command/Query | Return Type | Key Properties | Business Rules | Domain Events | HTTP Endpoint |
|---------|------|--------------|-------------|----------------|----------------|---------------|---------------|
| Create Task | NEW | Command | Result\<Guid\> | Title, Description, TeamId, AssignedToId, DueDate, Priority, Status | DueDate ≥ today, assignee must be team member, default status = TODO | TaskCreatedDomainEvent | POST /api/v1/tasks |
| Update Task | NEW | Command | Result | TaskId, Title, Description, DueDate, Priority | Creator or assignee only, validate business rules | TaskUpdatedDomainEvent | PUT /api/v1/tasks/{id} |
| Assign Task | NEW | Command | Result | TaskId, UserId | Team member only, notify assignee | TaskAssignedDomainEvent | PUT /api/v1/tasks/{id}/assign |
| Update Status | NEW | Command | Result | TaskId, NewStatus, Comment | Valid workflow (TODO → IN_PROGRESS → DONE, or TODO → CANCELLED), comment required for CANCELLED | TaskStatusChangedDomainEvent | PUT /api/v1/tasks/{id}/status |
| Add Comment | NEW | Command | Result\<Guid\> | TaskId, Comment, AttachmentUrls | Team members only, min 1 char, max 2000 chars | CommentAddedDomainEvent | POST /api/v1/tasks/{id}/comments |
| Update Comment | NEW | Command | Result | TaskId, CommentId, NewComment | Comment author only, within 24h | CommentUpdatedDomainEvent | PUT /api/v1/tasks/{id}/comments/{commentId} |
| Delete Comment | NEW | Command | Result | TaskId, CommentId | Comment author or task creator only, soft delete | CommentDeletedDomainEvent | DELETE /api/v1/tasks/{id}/comments/{commentId} |
| Add Checklist Item | NEW | Command | Result\<Guid\> | TaskId, Description | Team members only | ChecklistItemAddedDomainEvent | POST /api/v1/tasks/{id}/checklist |
| Toggle Checklist Item | NEW | Command | Result | TaskId, ChecklistItemId, IsCompleted | Team members only | ChecklistItemToggledDomainEvent | PUT /api/v1/tasks/{id}/checklist/{itemId}/toggle |
| Set Due Date Reminder | NEW | Command | Result | TaskId, ReminderTime | ReminderTime < DueDate, assignee only | ReminderSetDomainEvent | POST /api/v1/tasks/{id}/reminder |
| Get Task Details | NEW | Query | Result\<TaskDetailsDto\> | TaskId | Access control (team members only), include comments, checklist | - | GET /api/v1/tasks/{id} |
| List Tasks | NEW | Query | PagedList\<TaskListItemDto\> | TeamId, AssignedToId, Status, Priority, DueDateRange, PageNumber, PageSize | Pagination mandatory, filter by team/assignee/status/priority/date | - | GET /api/v1/tasks |
| Get My Tasks | NEW | Query | PagedList\<TaskListItemDto\> | UserId, Status, PageNumber, PageSize | Current user's assigned tasks | - | GET /api/v1/tasks/my-tasks |

**Strongly-Typed IDs:**
- TaskId
- TeamId
- UserId
- CommentId
- ChecklistItemId

**Value Objects:**
- TaskTitle (max 200 chars)
- TaskDescription (max 5000 chars)

**Child Entities:**
- Comment (CommentId, AuthorId, Content, CreatedAt, UpdatedAt)
- ChecklistItem (ChecklistItemId, Description, IsCompleted)

**Enums:**
- TaskStatus (TODO, IN_PROGRESS, IN_REVIEW, DONE, CANCELLED)
- TaskPriority (LOW, MEDIUM, HIGH, URGENT)

---

## CALENDAR MODULE

**Aggregate Root:** CalendarEvent

| Feature | Type | Command/Query | Return Type | Key Properties | Business Rules | Domain Events | HTTP Endpoint |
|---------|------|--------------|-------------|----------------|----------------|---------------|---------------|
| Create Event | NEW | Command | Result\<Guid\> | Title, Description, StartTime, EndTime, EventType, AttendeeIds | No overlap for same user, EndTime > StartTime, validate attendees exist | CalendarEventCreatedDomainEvent | POST /api/v1/calendar/events |
| Update Event | NEW | Command | Result | EventId, Title, Description, StartTime, EndTime | Creator only, check overlap, notify attendees of changes | CalendarEventUpdatedDomainEvent | PUT /api/v1/calendar/events/{id} |
| Delete Event | NEW | Command | Result | EventId | Creator only, soft delete, notify attendees | CalendarEventDeletedDomainEvent | DELETE /api/v1/calendar/events/{id} |
| Add Attendee | NEW | Command | Result | EventId, UserId | Before event start, user not already attendee | AttendeeAddedDomainEvent | POST /api/v1/calendar/events/{id}/attendees |
| Remove Attendee | NEW | Command | Result | EventId, UserId | Creator only, before event start | AttendeeRemovedDomainEvent | DELETE /api/v1/calendar/events/{id}/attendees/{userId} |
| Get Calendar | NEW | Query | Result\<List\<CalendarEventDto\>\> | UserId, StartDate, EndDate | Date range max 3 months, return user's events | - | GET /api/v1/calendar |
| Get Event Details | NEW | Query | Result\<CalendarEventDetailsDto\> | EventId | Include attendees list | - | GET /api/v1/calendar/events/{id} |
| Suggest Meeting Times | NEW | Query | Result\<List\<TimeSlot\>\> | AttendeeIds, Duration, DateRange | Find free slots where all attendees available | - | GET /api/v1/calendar/suggest-times |
| Mark Leave | NEW | Command | Result\<Guid\> | UserId, StartDate, EndDate, LeaveType | Block calendar, validate leave balance (future) | LeaveMarkedDomainEvent | POST /api/v1/calendar/leave |

**Strongly-Typed IDs:**
- CalendarEventId
- UserId

**Value Objects:**
- EventTitle (max 200 chars)
- DateTimeRange (StartTime, EndTime with validation)

**Child Entities:**
- EventAttendee (UserId, ResponseStatus)

**Enums:**
- EventType (MEETING, PERSONAL, LEAVE, TASK_DEADLINE)
- AttendeeResponseStatus (PENDING, ACCEPTED, DECLINED, TENTATIVE)
- LeaveType (ANNUAL, SICK, UNPAID)

---

## MEETINGS MODULE

**Aggregate Root:** Meeting

| Feature | Type | Command/Query | Return Type | Key Properties | Business Rules | Domain Events | HTTP Endpoint |
|---------|------|--------------|-------------|----------------|----------------|---------------|---------------|
| Create Meeting | NEW | Command | Result\<Guid\> | Title, Description, StartTime, EndTime, OrganizerID, AttendeeIds, AgendaItems | ≥1 attendee, EndTime > StartTime, sync with Calendar module | MeetingCreatedDomainEvent | POST /api/v1/meetings |
| Add Attendee | NEW | Command | Result | MeetingId, UserId, IsRequired | Before start time, notify attendee | AttendeeAddedDomainEvent | POST /api/v1/meetings/{id}/attendees |
| Remove Attendee | NEW | Command | Result | MeetingId, UserId | Organizer only, before start, notify attendee | AttendeeRemovedDomainEvent | DELETE /api/v1/meetings/{id}/attendees/{userId} |
| Reschedule | NEW | Command | Result | MeetingId, NewStartTime, NewEndTime | Check conflicts with attendees, notify all, update calendar | MeetingRescheduledDomainEvent | PUT /api/v1/meetings/{id}/reschedule |
| Add Agenda Item | NEW | Command | Result\<Guid\> | MeetingId, Title, Description, Duration | Organizer only, before start | AgendaItemAddedDomainEvent | POST /api/v1/meetings/{id}/agenda |
| Update Agenda Item | NEW | Command | Result | MeetingId, AgendaItemId, Title, Description | Organizer only, before or during meeting | AgendaItemUpdatedDomainEvent | PUT /api/v1/meetings/{id}/agenda/{itemId} |
| Start Meeting | NEW | Command | Result | MeetingId | ±5 minutes window, organizer only, status → IN_PROGRESS | MeetingStartedDomainEvent | POST /api/v1/meetings/{id}/start |
| End Meeting | NEW | Command | Result | MeetingId | Organizer only, save ActualEndTime, status → COMPLETED | MeetingEndedDomainEvent | POST /api/v1/meetings/{id}/end |
| Add Minutes | NEW | Command | Result | MeetingId, MinutesContent, ActionItems | During or after meeting, organizer/designated note-taker | MinutesAddedDomainEvent | POST /api/v1/meetings/{id}/minutes |
| Update Minutes | NEW | Command | Result | MeetingId, MinutesContent | After meeting, within 24h | MinutesUpdatedDomainEvent | PUT /api/v1/meetings/{id}/minutes |
| Get Details | NEW | Query | Result\<MeetingDetailsDto\> | MeetingId | Access control (attendees only), include agenda, attendees, minutes | - | GET /api/v1/meetings/{id} |
| List Meetings | NEW | Query | PagedList\<MeetingListItemDto\> | UserId, StartDateRange, Status, PageNumber, PageSize | Pagination mandatory, filter by date/status | - | GET /api/v1/meetings |
| Get My Meetings | NEW | Query | Result\<List\<MeetingDto\>\> | UserId, Date | Today's meetings for user | - | GET /api/v1/meetings/my-meetings |

**Strongly-Typed IDs:**
- MeetingId
- UserId
- AgendaItemId

**Value Objects:**
- MeetingTitle (max 200 chars)
- DateTimeRange

**Child Entities:**
- MeetingAttendee (UserId, IsRequired, ResponseStatus, JoinedAt, LeftAt)
- AgendaItem (AgendaItemId, Title, Description, Duration, Order)
- ActionItem (ActionItemId, Description, AssignedToId, DueDate, Status)

**Enums:**
- MeetingStatus (SCHEDULED, IN_PROGRESS, COMPLETED, CANCELLED)
- AttendeeResponseStatus (PENDING, ACCEPTED, DECLINED, TENTATIVE)
- ActionItemStatus (OPEN, IN_PROGRESS, COMPLETED)

---

## NOTIFICATIONS MODULE

**Aggregate Root:** Notification

| Feature | Type | Command/Query | Return Type | Key Properties | Business Rules | Domain Events | HTTP Endpoint |
|---------|------|--------------|-------------|----------------|----------------|---------------|---------------|
| Send Notification | NEW | Command | Result\<Guid\> | UserId, Title, Message, Type, SourceEntityId, Priority | Triggered by domain events, store in DB, send via SignalR | NotificationSentDomainEvent | - (internal only) |
| Mark Read | NEW | Command | Result | NotificationId, UserId | User is recipient, set ReadAt timestamp | NotificationReadDomainEvent | PUT /api/v1/notifications/{id}/read |
| Mark All Read | NEW | Command | Result | UserId | Mark all unread for user | AllNotificationsReadDomainEvent | PUT /api/v1/notifications/read-all |
| Delete | NEW | Command | Result | NotificationId, UserId | User is recipient, soft delete | NotificationDeletedDomainEvent | DELETE /api/v1/notifications/{id} |
| Clear All | NEW | Command | Result | UserId | Delete all read notifications older than 30 days | NotificationsClearedDomainEvent | DELETE /api/v1/notifications/clear |
| Get User Notifications | NEW | Query | PagedList\<NotificationDto\> | UserId, IsRead, Type, PageNumber, PageSize | Pagination mandatory, filter by read status/type | - | GET /api/v1/notifications |
| Get Unread Count | NEW | Query | Result\<int\> | UserId | Count of unread notifications | - | GET /api/v1/notifications/unread-count |

**Strongly-Typed IDs:**
- NotificationId
- UserId

**Enums:**
- NotificationType (TASK_ASSIGNED, TASK_STATUS_CHANGED, MEETING_SCHEDULED, MEETING_REMINDER, MENTION, TEAM_INVITATION, etc.)
- NotificationPriority (LOW, MEDIUM, HIGH, URGENT)

**Domain Event Handlers:**
This module subscribes to events from ALL other modules:
- UserRegisteredDomainEvent → Send welcome notification
- TaskAssignedDomainEvent → Notify assignee
- MeetingCreatedDomainEvent → Notify attendees
- TeamMemberAddedDomainEvent → Notify new member
- etc.

---

## FILE STORAGE MODULE

**Aggregate Root:** FileRecord

| Feature | Type | Command/Query | Return Type | Key Properties | Business Rules | Domain Events | HTTP Endpoint |
|---------|------|--------------|-------------|----------------|----------------|---------------|---------------|
| Upload File | NEW | Command | Result\<Guid\> | FileName, ContentType, Size, EntityType, EntityId, UploadedById | Max 50MB, validate content type (whitelist), generate unique storage path, virus scan | FileUploadedDomainEvent | POST /api/v1/files |
| Download File | NEW | Query | Result\<FileStream\> | FileId | Access control (owner or related entity member), generate signed URL (Azure Blob/S3) | - | GET /api/v1/files/{id}/download |
| Get File Metadata | NEW | Query | Result\<FileMetadataDto\> | FileId | Return metadata only (no content) | - | GET /api/v1/files/{id} |
| Delete File | NEW | Command | Result | FileId | Owner or admin only, soft delete metadata, schedule physical deletion (7 days) | FileDeletedDomainEvent | DELETE /api/v1/files/{id} |
| List Files | NEW | Query | PagedList\<FileListItemDto\> | EntityType, EntityId, PageNumber, PageSize | Pagination mandatory, filter by entity (task/comment/etc.) | - | GET /api/v1/files |
| Get File URL | NEW | Query | Result\<string\> | FileId, ExpirationMinutes | Generate temporary signed URL (default 60min) | - | GET /api/v1/files/{id}/url |

**Strongly-Typed IDs:**
- FileId
- UserId

**Value Objects:**
- FileName
- FilePath
- ContentType

**Enums:**
- FileEntityType (TASK_ATTACHMENT, COMMENT_ATTACHMENT, USER_AVATAR, ORGANIZATION_LOGO, etc.)
- FileStatus (UPLOADING, AVAILABLE, DELETED, QUARANTINED)

**Infrastructure Services:**
- IFileStorageService (Azure Blob / AWS S3 / Local)
- IVirusScanService (optional)

---

## CHAT MODULE

**Aggregate Root:** ChatRoom, Message

| Feature | Type | Command/Query | Return Type | Key Properties | Business Rules | Domain Events | HTTP Endpoint |
|---------|------|--------------|-------------|----------------|----------------|---------------|---------------|
| Create Room | NEW | Command | Result\<Guid\> | Name, Type, CreatorId, MemberIds | ≥2 members for GROUP, exactly 2 for DIRECT, name required for GROUP | ChatRoomCreatedDomainEvent | POST /api/v1/chat/rooms |
| Send Message | NEW | Command | Result\<Guid\> | RoomId, SenderId, Content, AttachmentIds | Sender is room member, content or attachment required, max 5000 chars | MessageSentDomainEvent | POST /api/v1/chat/rooms/{roomId}/messages |
| Edit Message | NEW | Command | Result | MessageId, NewContent | Sender only, within 1 hour, mark as edited | MessageEditedDomainEvent | PUT /api/v1/chat/messages/{id} |
| Delete Message | NEW | Command | Result | MessageId | Sender only, within 24h, soft delete, show "deleted" placeholder | MessageDeletedDomainEvent | DELETE /api/v1/chat/messages/{id} |
| React to Message | NEW | Command | Result | MessageId, Reaction | Room member only, toggle reaction (add/remove) | MessageReactedDomainEvent | POST /api/v1/chat/messages/{id}/react |
| Add Member | NEW | Command | Result | RoomId, UserId | GROUP room only, admin or creator only, user not already member | RoomMemberAddedDomainEvent | POST /api/v1/chat/rooms/{id}/members |
| Remove Member | NEW | Command | Result | RoomId, UserId | GROUP room only, admin/creator only, cannot remove creator | RoomMemberRemovedDomainEvent | DELETE /api/v1/chat/rooms/{id}/members/{userId} |
| Leave Room | NEW | Command | Result | RoomId, UserId | User is member, cannot leave if creator (must transfer first) | MemberLeftRoomDomainEvent | POST /api/v1/chat/rooms/{id}/leave |
| Get History | NEW | Query | PagedList\<MessageDto\> | RoomId, BeforeMessageId, PageSize | Member only, reverse chronological, pagination (cursor-based) | - | GET /api/v1/chat/rooms/{roomId}/messages |
| Get Rooms | NEW | Query | PagedList\<ChatRoomDto\> | UserId, PageNumber, PageSize | User's rooms only, include last message, unread count | - | GET /api/v1/chat/rooms |
| Search Messages | NEW | Query | PagedList\<MessageDto\> | RoomId, SearchTerm, PageNumber, PageSize | Full-text search in room | - | GET /api/v1/chat/rooms/{roomId}/search |
| Mark Read | NEW | Command | Result | RoomId, LastReadMessageId | Update user's read position in room | MessagesReadDomainEvent | PUT /api/v1/chat/rooms/{id}/read |

**Strongly-Typed IDs:**
- ChatRoomId
- MessageId
- UserId

**Value Objects:**
- MessageContent (max 5000 chars)

**Child Entities:**
- RoomMember (UserId, Role, JoinedAt, LastReadMessageId)
- MessageReaction (UserId, Reaction, CreatedAt)

**Enums:**
- ChatRoomType (DIRECT, GROUP, CHANNEL)
- RoomMemberRole (CREATOR, ADMIN, MEMBER)
- Reaction (THUMBS_UP, HEART, LAUGH, etc.)

**Real-time:**
- SignalR Hub for instant message delivery
- Online presence tracking

---

## AUDIT LOG MODULE

**Aggregate Root:** AuditLog

| Feature | Type | Command/Query | Return Type | Key Properties | Business Rules | Domain Events | HTTP Endpoint |
|---------|------|--------------|-------------|----------------|----------------|---------------|---------------|
| Log Action | NEW | Command | Result\<Guid\> | UserId, Action, EntityType, EntityId, OldValue, NewValue, IpAddress, UserAgent | Auto-triggered by domain events, immutable | - | - (internal only) |
| Get Entity Audit | NEW | Query | PagedList\<AuditLogDto\> | EntityType, EntityId, PageNumber, PageSize | Show change history for entity | - | GET /api/v1/audit/entities/{type}/{id} |
| Get User Activity | NEW | Query | PagedList\<AuditLogDto\> | UserId, StartDate, EndDate, PageNumber, PageSize | Admin only, track user actions | - | GET /api/v1/audit/users/{userId}/activity |
| Org Audit Report | NEW | Query | Result\<AuditReportDto\> | OrganizationId, StartDate, EndDate | Admin only, export capability (CSV) | - | GET /api/v1/audit/organizations/{id}/report |
| Search Audit Logs | NEW | Query | PagedList\<AuditLogDto\> | SearchCriteria, PageNumber, PageSize | Admin only, advanced filtering | - | GET /api/v1/audit/search |

**Strongly-Typed IDs:**
- AuditLogId
- UserId

**Enums:**
- AuditAction (CREATE, UPDATE, DELETE, LOGIN, LOGOUT, ASSIGN, REMOVE, etc.)
- EntityType (USER, ORGANIZATION, TEAM, TASK, MEETING, etc.)

**Domain Event Handlers:**
Subscribe to ALL domain events for audit trail:
- UserRegisteredDomainEvent
- TaskCreatedDomainEvent
- OrganizationUpdatedDomainEvent
- etc.

---

## 3. CROSS-MODULE COMMUNICATION

### 3.1 Critical Domain Events (Must Implement)

| Priority | Event | Source Module | Target Modules | Purpose |
|----------|-------|---------------|----------------|---------|
| HIGH | UserRegisteredDomainEvent | Auth | Notifications, AuditLog | Send welcome email, log registration |
| HIGH | UserDeactivatedDomainEvent | Users | Organization, Teams, Tasks, AuditLog | Cascade deactivation, log action |
| HIGH | EmailVerifiedDomainEvent | Auth | Users, Notifications | Activate user, send confirmation |
| MEDIUM | TaskCreatedDomainEvent | Tasks | Notifications, Calendar, AuditLog | Notify assignee, create calendar reminder |
| MEDIUM | TaskAssignedDomainEvent | Tasks | Notifications, AuditLog | Notify new assignee |
| MEDIUM | TaskStatusChangedDomainEvent | Tasks | Notifications, AuditLog | Notify stakeholders |
| MEDIUM | MeetingCreatedDomainEvent | Meetings | Calendar, Notifications, AuditLog | Create calendar event, notify attendees |
| MEDIUM | MeetingRescheduledDomainEvent | Meetings | Calendar, Notifications, AuditLog | Update calendar, notify changes |
| MEDIUM | TeamArchivedDomainEvent | Teams | Tasks, Notifications, AuditLog | Archive tasks, notify members |
| MEDIUM | OrganizationArchivedDomainEvent | Organization | Teams, Tasks, Notifications, AuditLog | Cascade archiving |
| LOW | CommentAddedDomainEvent | Tasks | Notifications, AuditLog | Notify mentioned users |
| LOW | MessageSentDomainEvent | Chat | Notifications (if mentioned) | Push notification |

### 3.2 Integration Event Patterns

**Pattern:** Domain Event → Integration Event → Handler

Example:
```csharp
// 1. Tasks.Domain raises event
public record TaskAssignedDomainEvent(TaskId TaskId, UserId AssignedToId) : DomainEvent;

// 2. Tasks.Infrastructure publishes integration event
public record TaskAssignedIntegrationEvent(Guid TaskId, Guid AssignedToId);

// 3. Notifications.Application handles integration event
public class TaskAssignedIntegrationEventHandler 
    : IIntegrationEventHandler<TaskAssignedIntegrationEvent>
{
    public async Task Handle(TaskAssignedIntegrationEvent @event, CancellationToken ct)
    {
        await _sender.Send(new SendNotificationCommand(
            @event.AssignedToId,
            "Task Assigned",
            $"You have been assigned a new task",
            NotificationType.TASK_ASSIGNED,
            @event.TaskId
        ), ct);
    }
}
```

### 3.3 Reference Rules (Strict Enforcement)

**✅ Allowed:**
- Module → BuildingBlocks
- Module → SharedKernel
- Module.Application → Module.Domain
- Module.Infrastructure → Module.Domain
- Module.API → Module.Application

**⛔ Forbidden:**
- Module → Module (direct reference)
- Module.Domain → Module.Infrastructure
- Module.Application → Module.Infrastructure
- Module.Domain → Module.Application

**Communication:**
- ✅ Via Domain Events (async, eventual consistency)
- ✅ Via Integration Events (cross-module)
- ✅ Via Read Models (query side, eventual consistency acceptable)
- ⛔ Direct method calls across modules
- ⛔ Shared database queries across modules

---

## 4. IMPLEMENTATION PHASES

### Phase 0: Infrastructure Setup (Week 1)
**Goal:** Foundational infrastructure ready

**Tasks:**
1. Implement BuildingBlocks
   - ICommand, IQuery, ICommandHandler, IQueryHandler
   - Entity, AggregateRoot, ValueObject, DomainEvent
   - Result<T>, Error, ErrorType
   - PagedList<T>, PaginationExtensions
   - ValidationBehavior
2. Implement SharedKernel
   - Email, PhoneNumber, Address value objects
   - SystemRoles constants
   - IDateTimeProvider, DateTimeProvider
   - UserStatus enum
3. Setup WebApi
   - GlobalExceptionHandler middleware
   - CorrelationIdMiddleware
   - ValidationFilter
   - Swagger configuration
4. Setup Infrastructure (global)
   - ICacheService, RedisCacheService
   - IEmailService, SmtpEmailService
   - Database connection setup
   - Serilog configuration

**Deliverables:**
- All BuildingBlocks interfaces implemented
- SharedKernel value objects ready
- WebApi project configured
- Database schema created
- Logging and caching operational

---

### Phase 1: Foundation - Auth & Users (Week 2-3)
**Goal:** User registration, login, and profile management

**Modules:** Auth, Users

**Features:**
- Auth: Register, Login, Refresh Token, Verify Email, Change Password, Logout
- Users: Get Profile, Update Profile, List Users

**Domain Events:**
- UserRegisteredDomainEvent
- EmailVerifiedDomainEvent
- UserLoggedInDomainEvent
- PasswordChangedDomainEvent
- UserProfileUpdatedDomainEvent

**Database Tables:**
- Users (users schema)
- RefreshTokens (auth schema)
- Roles (users schema)
- UserRoles (users schema)

**Tests:**
- Unit tests for User aggregate
- Unit tests for RefreshToken aggregate
- Integration tests for Auth endpoints
- Integration tests for Users endpoints

**Deliverables:**
- Users can register and verify email
- Users can login and get JWT tokens
- Token refresh working
- User profile CRUD operational
- All tests passing

---

### Phase 2: Structure - Organization & Teams (Week 4-5)
**Goal:** Organizational structure and team management

**Modules:** Organization, Teams

**Features:**
- Organization: Create, Update, Get Details, Add/Remove Member, Archive
- Teams: Create, Update, Add/Remove Member, Archive, List

**Domain Events:**
- OrganizationCreatedDomainEvent
- MemberAddedDomainEvent (Organization)
- OrganizationArchivedDomainEvent
- TeamCreatedDomainEvent
- TeamMemberAddedDomainEvent
- TeamArchivedDomainEvent

**Cross-Module:**
- TeamArchivedDomainEvent → Notifications (notify members)
- MemberAddedDomainEvent → Notifications (welcome to org)

**Database Tables:**
- Organizations (organization schema)
- OrganizationMembers (organization schema)
- Teams (teams schema)
- TeamMembers (teams schema)

**Tests:**
- Unit tests for Organization aggregate
- Unit tests for Team aggregate
- Integration tests for Organization endpoints
- Integration tests for Teams endpoints
- Cross-module event handling tests

**Deliverables:**
- Organizations can be created and managed
- Teams can be created within organizations
- Member management operational
- Cross-module events working

---

### Phase 3: Core Work - Tasks & Calendar (Week 6-7)
**Goal:** Task management and calendar functionality

**Modules:** Tasks, Calendar

**Features:**
- Tasks: Create, Update, Assign, Update Status, Add Comment, Checklist
- Calendar: Create Event, Update, Delete, Get Calendar, Suggest Meeting Times

**Domain Events:**
- TaskCreatedDomainEvent
- TaskAssignedDomainEvent
- TaskStatusChangedDomainEvent
- CommentAddedDomainEvent
- CalendarEventCreatedDomainEvent
- CalendarEventUpdatedDomainEvent

**Cross-Module:**
- TaskCreatedDomainEvent → Calendar (optional deadline reminder)
- TaskCreatedDomainEvent → Notifications (notify assignee)
- TaskStatusChangedDomainEvent → Notifications (notify watchers)
- CalendarEventCreatedDomainEvent → Notifications (notify attendees)

**Database Tables:**
- Tasks (tasks schema)
- Comments (tasks schema)
- ChecklistItems (tasks schema)
- CalendarEvents (calendar schema)
- EventAttendees (calendar schema)

**Tests:**
- Unit tests for Task aggregate
- Unit tests for CalendarEvent aggregate
- Integration tests for Tasks endpoints
- Integration tests for Calendar endpoints
- Task-to-Calendar event integration tests

**Deliverables:**
- Tasks can be created and assigned
- Task workflow functional (status changes)
- Comments and checklist working
- Calendar events operational
- Cross-module integration working

---

### Phase 4: Collaboration - Meetings & Chat (Week 8-9)
**Goal:** Meeting management and real-time chat

**Modules:** Meetings, Chat

**Features:**
- Meetings: Create, Reschedule, Add Attendee, Start/End, Add Minutes
- Chat: Create Room, Send Message, Edit/Delete Message, Get History

**Domain Events:**
- MeetingCreatedDomainEvent
- MeetingRescheduledDomainEvent
- MeetingStartedDomainEvent
- MessageSentDomainEvent
- MessageEditedDomainEvent

**Cross-Module:**
- MeetingCreatedDomainEvent → Calendar (create event)
- MeetingCreatedDomainEvent → Notifications (notify attendees)
- MeetingRescheduledDomainEvent → Calendar (update event)
- MessageSentDomainEvent → Notifications (if mentioned)

**Real-time:**
- SignalR Hub for Chat
- Online presence tracking

**Database Tables:**
- Meetings (meetings schema)
- MeetingAttendees (meetings schema)
- AgendaItems (meetings schema)
- ActionItems (meetings schema)
- ChatRooms (chat schema)
- Messages (chat schema)
- RoomMembers (chat schema)

**Tests:**
- Unit tests for Meeting aggregate
- Unit tests for ChatRoom aggregate
- Integration tests for Meetings endpoints
- Integration tests for Chat endpoints
- SignalR hub tests

**Deliverables:**
- Meetings can be scheduled and managed
- Meeting-Calendar sync working
- Real-time chat operational
- Message history and search working

---

### Phase 5: Support - Notifications, FileStorage, AuditLog (Week 10-11)
**Goal:** Supporting features for complete system

**Modules:** Notifications, FileStorage, AuditLog

**Features:**
- Notifications: Send, Mark Read, Get Notifications, Unread Count
- FileStorage: Upload, Download, Delete, Get URL
- AuditLog: Log Action, Get Entity Audit, User Activity Report

**Domain Events:**
- NotificationSentDomainEvent
- FileUploadedDomainEvent
- FileDeletedDomainEvent

**Cross-Module:**
- Subscribe to ALL events for Notifications
- Subscribe to ALL events for AuditLog

**Infrastructure:**
- SignalR for real-time notifications
- Azure Blob Storage / AWS S3 / Local file storage
- Background jobs for cleanup (deleted files, old notifications)

**Database Tables:**
- Notifications (notifications schema)
- FileRecords (filestorage schema)
- AuditLogs (auditlog schema)

**Tests:**
- Unit tests for Notification aggregate
- Integration tests for file upload/download
- Event subscription tests
- Audit log accuracy tests

**Deliverables:**
- Real-time notifications working
- File upload/download operational
- Audit trail comprehensive
- All cross-module events logged

---

## 5. TECHNICAL SPECIFICATIONS

### 5.1 Database Schema Design

**Schema per Module:**
- `auth` - RefreshTokens
- `users` - Users, Roles, UserRoles
- `organization` - Organizations, OrganizationMembers
- `teams` - Teams, TeamMembers
- `tasks` - Tasks, Comments, ChecklistItems
- `calendar` - CalendarEvents, EventAttendees
- `meetings` - Meetings, MeetingAttendees, AgendaItems, ActionItems
- `notifications` - Notifications
- `filestorage` - FileRecords
- `chat` - ChatRooms, Messages, RoomMembers
- `auditlog` - AuditLogs

**Indexes (Critical):**
```sql
-- Users
CREATE INDEX IX_Users_Email ON users.Users(Email);
CREATE INDEX IX_Users_Status ON users.Users(Status);

-- Tasks
CREATE INDEX IX_Tasks_TeamId ON tasks.Tasks(TeamId);
CREATE INDEX IX_Tasks_AssignedToId ON tasks.Tasks(AssignedToId);
CREATE INDEX IX_Tasks_Status ON tasks.Tasks(Status);
CREATE INDEX IX_Tasks_DueDate ON tasks.Tasks(DueDate);

-- Notifications
CREATE INDEX IX_Notifications_UserId_IsRead ON notifications.Notifications(UserId, IsRead);
CREATE INDEX IX_Notifications_CreatedAt ON notifications.Notifications(CreatedAt);

-- AuditLogs
CREATE INDEX IX_AuditLogs_EntityType_EntityId ON auditlog.AuditLogs(EntityType, EntityId);
CREATE INDEX IX_AuditLogs_UserId ON auditlog.AuditLogs(UserId);
CREATE INDEX IX_AuditLogs_Timestamp ON auditlog.AuditLogs(Timestamp);
```

### 5.2 Caching Strategy

**Redis Caching:**
```csharp
// User sessions
Key: "user:session:{userId}"
TTL: 15 minutes (match JWT expiry)

// User permissions
Key: "user:permissions:{userId}"
TTL: 1 hour

// Organization structure
Key: "org:structure:{orgId}"
TTL: 30 minutes

// Unread notification count
Key: "notifications:unread:{userId}"
TTL: 5 minutes

// Calendar events (daily cache)
Key: "calendar:events:{userId}:{date}"
TTL: 1 hour
```

### 5.3 API Versioning

**URL-based versioning:**
- `/api/v1/users`
- `/api/v1/tasks`
- `/api/v2/...` (future)

**Response Headers:**
```
X-API-Version: 1.0
X-Correlation-Id: {guid}
X-Request-Id: {guid}
```

### 5.4 Error Response Format

```json
{
  "type": "Validation",
  "code": "User.InvalidEmail",
  "message": "Email format is invalid",
  "details": {
    "field": "Email",
    "value": "invalid-email"
  },
  "traceId": "00-4bf92f3577b34da6a3ce929d0e0e4736-00"
}
```

### 5.5 Pagination Response Format

```json
{
  "items": [...],
  "pageNumber": 1,
  "pageSize": 20,
  "totalCount": 150,
  "totalPages": 8,
  "hasPreviousPage": false,
  "hasNextPage": true
}
```

---

## 6. FEATURE COUNT SUMMARY

| Module | Commands | Queries | Events | Total |
|--------|----------|---------|--------|-------|
| Auth | 8 | 0 | 8 | 16 |
| Users | 6 | 3 | 7 | 16 |
| Organization | 7 | 2 | 7 | 16 |
| Teams | 7 | 3 | 7 | 17 |
| Tasks | 10 | 3 | 10 | 23 |
| Calendar | 6 | 3 | 6 | 15 |
| Meetings | 11 | 3 | 11 | 25 |
| Notifications | 5 | 2 | 2 | 9 |
| FileStorage | 4 | 3 | 2 | 9 |
| Chat | 9 | 3 | 9 | 21 |
| AuditLog | 1 | 4 | 0 | 5 |
| **TOTAL** | **74** | **29** | **69** | **172** |

---

## 7. QUALITY GATES

### 7.1 Per Feature Checklist

Before marking a feature as complete:

- [ ] Domain model implemented (Aggregate, Entities, Value Objects)
- [ ] Business rules in Domain layer (not Application)
- [ ] Command/Query with Handler and Validator
- [ ] Result<T> pattern used for error handling
- [ ] Repository interface in Domain, implementation in Infrastructure
- [ ] EF Core entity configuration (Fluent API)
- [ ] API Controller endpoint (thin, delegates to MediatR)
- [ ] FluentValidation rules complete
- [ ] Domain events raised and handled
- [ ] Cross-module integration events working
- [ ] Unit tests for domain logic (90%+ coverage)
- [ ] Integration tests for API endpoints
- [ ] Swagger documentation generated
- [ ] No architecture violations (verified by ArchUnit tests)

### 7.2 Per Module Checklist

Before marking a module as complete:

- [ ] All features implemented
- [ ] Module registration class created
- [ ] Program.cs updated (single line)
- [ ] Database migrations created and applied
- [ ] All indexes created
- [ ] Repository tests passing
- [ ] API documentation complete
- [ ] Performance tested (list queries < 200ms)
- [ ] Security tested (authorization working)
- [ ] Cross-module event handling tested

### 7.3 Per Phase Checklist

Before moving to next phase:

- [ ] All modules in phase complete
- [ ] Integration between modules working
- [ ] End-to-end tests passing
- [ ] Performance benchmarks met
- [ ] Security audit passed
- [ ] Documentation updated
- [ ] Demo prepared for stakeholders

---

## 8. NEXT STEPS

### Immediate Actions

1. **Review and Approve Plan**
   - Stakeholder review of feature breakdown
   - Confirm priorities and timelines
   - Approve technical approach

2. **Implement Phase 0 (Infrastructure)**
   - Follow prompt templates from `ai_backend_prompt_templates.md`
   - Use `ai_backend_autocoding_guide.md` as reference
   - Complete BuildingBlocks implementation
   - Setup SharedKernel
   - Configure WebApi and Infrastructure

3. **Start Phase 1 (Auth & Users)**
   - Generate code using AI prompts
   - Implement Auth module features
   - Implement Users module features
   - Write tests
   - Review and refactor

### Development Workflow

**For each feature:**

```bash
# 1. Read feature specification from this document
# 2. Use AI prompt template
Use AI_BACKEND_AUTOCODING_GUIDE.md as the single source of truth.

Generate backend code for **<FeatureName>**.

Module: <ModuleName>
Scope: Domain + Application + Infrastructure + API

[Follow specific template from ai_backend_prompt_templates.md]

# 3. Review generated code
# 4. Run tests
dotnet test

# 5. Check for violations
# Run architecture tests

# 6. Commit
git commit -m "feat(<module>): implement <feature>"
```

### Monitoring Progress

**Metrics to track:**
- Features completed per week
- Test coverage percentage
- Code review turnaround time
- API response time (p95, p99)
- Bug count per module
- Architecture violations count (should be 0)

---

**END OF DOCUMENT**
