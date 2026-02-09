# API Reference

This document provides a comprehensive reference for all API endpoints in the WorkHub Backend.

**Version:** 3.2.0  
**Last Updated:** February 2026

---

## ?? Implementation Status

### Module Summary

| Module | Schema | Aggregate Roots | Endpoints | Status |
|--------|--------|-----------------|-----------|--------|
| **Auth** | `auth` | RefreshToken | 8 | ? Complete |
| **Users** | `users` | User | 10 | ? Complete |
| **Organization** | `organization` | Organization | 12 | ?? Missing: Transfer Ownership |
| **Teams** | `teams` | Team | 12 | ? Complete |
| **Tasks** | `tasks` | Task | 25 | ?? Missing: 8 endpoints |
| **Calendar** | `calendar` | CalendarEvent | 12 | ?? Missing: RSVP |
| **Meetings** | `meetings` | Meeting | 20 | ?? Missing: 6 endpoints |
| **Chat** | `chat` | ChatRoom, Message | 13 | ?? Missing: 6 endpoints |
| **Notifications** | `notifications` | Notification | 10 | ? Complete |
| **FileStorage** | `files` | FileMetadata | 11 | ? Complete |
| **AuditLog** | `audit` | AuditLogEntry | 5 | ? Complete |
| **TOTAL** | | | **138** | **~85% Complete** |

### Implementation Gaps

**High Priority (Missing Core Features):**
- Tasks: Checklist items, Reminder management, Comment edit/delete, Attachments
- Calendar: RSVP to events, Get attendees
- Meetings: Cancel meeting, RSVP, Attendee management, Agenda CRUD
- Chat: Room member management, Mark as read

**Medium Priority:**
- Organization: Transfer ownership
- Tasks: Duplicate task, Task history
- Meetings: Update/delete agenda items

**Low Priority:**
- Chat: Search messages, Transfer creator

---

## ?? Roles & Permissions

### System Roles

| Role | Scope | Description |
|------|-------|-------------|
| **Guest** | Public | Auth endpoints only |
| **Authenticated User** | Personal | Access to joined organizations |
| **Organization Owner** | Organization | Full control over organization |
| **Organization Admin** | Organization | Manage members, teams, settings |
| **Organization Member** | Organization | Read-only access, create tasks/meetings |
| **Team Lead** | Team | Full control over team |
| **Team Member** | Team | Team tasks, chat, meetings |
| **System Admin** | System | Audit logs, user management |

### Permission Matrix

| Operation | Guest | User | Org Member | Org Admin | Org Owner | Team Lead |
|-----------|:-----:|:----:|:----------:|:---------:|:---------:|:---------:|
| Register/Login | ? | ? | ? | ? | ? | ? |
| View Profile | ? | ? | ? | ? | ? | ? |
| Create Organization | ? | ? | ? | ? | ? | ? |
| Add Org Member | ? | ? | ? | ? | ? | ? |
| Archive Organization | ? | ? | ? | ? | ? | ? |
| Create Team | ? | ? | ? | ? | ? | ? |
| Add Team Member | ? | ? | ? | ? | ? | ? |
| Create Task | ? | ? | ? | ? | ? | ? |
| Assign Task | ? | ? | ? | ? | ? | ? |
| View Tasks | ? | ? | ? | ? | ? | ? |
| Create Meeting | ? | ? | ? | ? | ? | ? |
| Cancel Meeting | ? | ? | ? | ? | ? | ? (own) |

---

## ?? Overview

| Base URL | `https://localhost:7117/api/v1` |
|----------|--------------------------------|
| Authentication | JWT Bearer Token |
| Content-Type | `application/json` |
| API Versioning | URL path (`/api/v1/`) |

### Response Format

**Success Response:**
```json
{
  "data": { ... },
  "message": "Operation successful"
}
```

**Error Response (ProblemDetails):**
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

## ?? Authentication Module

Base path: `/api/v1/auth`

### Endpoints

| Method | Endpoint | Description | Auth Required |
|--------|----------|-------------|---------------|
| POST | `/register` | Register new user | No |
| POST | `/login` | User login | No |
| POST | `/verify-email` | Verify email address | No |
| POST | `/refresh` | Refresh access token | No |
| PUT | `/change-password` | Change password | Yes |
| POST | `/logout` | Logout user | Yes |
| POST | `/forgot-password` | Request password reset | No |
| POST | `/reset-password` | Reset password with token | No |

### Register User
```http
POST /api/v1/auth/register
Content-Type: application/json

{
  "email": "user@example.com",
  "password": "SecurePass123!",
  "firstName": "John",
  "lastName": "Doe"
}
```

**Response (200 OK):**
```json
{
  "userId": "3fa85f64-5717-4562-b3fc-2c963f66afa6"
}
```

### Login
```http
POST /api/v1/auth/login
Content-Type: application/json

{
  "email": "user@example.com",
  "password": "SecurePass123!"
}
```

**Response (200 OK):**
```json
{
  "accessToken": "eyJhbGciOiJIUzI1NiIs...",
  "refreshToken": "dGhpcyBpcyBhIHJlZnJlc2ggdG9rZW4...",
  "expiresAt": "2025-03-15T12:30:00Z"
}
```

### Refresh Token
```http
POST /api/v1/auth/refresh
Content-Type: application/json

{
  "refreshToken": "dGhpcyBpcyBhIHJlZnJlc2ggdG9rZW4..."
}
```

---

## ?? System & Observability

### Health Checks

| Method | Endpoint | Description | Auth Required |
|--------|----------|-------------|---------------|
| GET | `/health` | Aggregated health status | No |
| GET | `/health/live` | Liveness probe | No |
| GET | `/health/ready` | Readiness probe | No |

**Example:**
```http
GET /health
```

### Metrics

Base path: `/api/v1/metrics`

| Method | Endpoint | Description | Auth Required |
|--------|----------|-------------|---------------|
| GET | `/` | Metrics summary | Yes |

**Example:**
```http
GET /api/v1/metrics
Authorization: Bearer {accessToken}
```

---

## ?? Users Module

Base path: `/api/v1/users`

### Endpoints

| Method | Endpoint | Description | Auth Required |
|--------|----------|-------------|---------------|
| GET | `/me` | Get current user profile | Yes |
| GET | `/{id}` | Get user by ID | Yes |
| PUT | `/{id}/profile` | Update user profile | Yes |
| GET | `/search` | Search users | Yes |
| PUT | `/preferences` | Update preferences | Yes |
| GET | `/{id}/preferences` | Get user preferences | Yes |
| PUT | `/{id}/activate` | Activate user (Admin) | Yes |
| DELETE | `/{id}` | Deactivate user | Yes |
| PUT | `/{id}/suspend` | Suspend user (Admin) | Yes |
| GET | `/` | List users (paginated) | Yes |

### Get Current User
```http
GET /api/v1/users/me
Authorization: Bearer {accessToken}
```

**Response (200 OK):**
```json
{
  "id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "email": "user@example.com",
  "firstName": "John",
  "lastName": "Doe",
  "status": "Active",
  "phoneNumber": "+1234567890",
  "avatar": "https://example.com/avatar.jpg",
  "bio": "Software developer",
  "createdAt": "2025-01-15T10:00:00Z"
}
```

### Update Profile
```http
PUT /api/v1/users/{id}/profile
Authorization: Bearer {accessToken}
Content-Type: application/json

{
  "firstName": "John",
  "lastName": "Smith",
  "phoneNumber": "+1234567890",
  "avatar": "https://example.com/new-avatar.jpg",
  "bio": "Senior developer"
}
```

---

## ?? Organization Module

Base path: `/api/v1/organizations`

### Endpoints

| Method | Endpoint | Description | Auth Required |
|--------|----------|-------------|---------------|
| POST | `/` | Create organization | Yes |
| GET | `/{id}` | Get organization details | Yes |
| PUT | `/{id}` | Update organization | Yes |
| DELETE | `/{id}` | Archive organization | Yes |
| GET | `/` | List user's organizations | Yes |
| POST | `/{id}/members` | Add member | Yes |
| DELETE | `/{id}/members/{userId}` | Remove member | Yes |
| PUT | `/{id}/members/{userId}/role` | Change member role | Yes |
| GET | `/{id}/members` | List members | Yes |
| POST | `/{id}/invite` | Bulk invite members | Yes |
| GET | `/{id}/statistics` | Get statistics | Yes |
| PUT | `/{id}/transfer-ownership` | Transfer ownership | Yes |
| GET | `/{id}/invitations` | List pending invitations | Yes |
| DELETE | `/{id}/invitations/{inviteId}` | Cancel invitation | Yes |
| POST | `/{id}/invitations/{inviteId}/resend` | Resend invitation | Yes |

### Create Organization
```http
POST /api/v1/organizations
Authorization: Bearer {accessToken}
Content-Type: application/json

{
  "name": "Acme Corporation",
  "description": "Leading technology company",
  "industry": "Technology",
  "logoUrl": "https://example.com/logo.png"
}
```

**Response (201 Created):**
```json
{
  "organizationId": "3fa85f64-5717-4562-b3fc-2c963f66afa6"
}
```

### Add Member
```http
POST /api/v1/organizations/{id}/members
Authorization: Bearer {accessToken}
Content-Type: application/json

{
  "userId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "role": "Member"
}
```

---

## ?? Teams Module

Base path: `/api/v1/teams`

### Endpoints

| Method | Endpoint | Description | Auth Required |
|--------|----------|-------------|---------------|
| POST | `/` | Create team | Yes |
| GET | `/{id}` | Get team details | Yes |
| PUT | `/{id}` | Update team | Yes |
| DELETE | `/{id}` | Archive team | Yes |
| GET | `/` | List teams | Yes |
| POST | `/{id}/members` | Add member | Yes |
| DELETE | `/{id}/members/{userId}` | Remove member | Yes |
| PUT | `/{id}/transfer-lead` | Transfer leadership | Yes |
| GET | `/{id}/members` | List members | Yes |
| GET | `/{id}/statistics` | Get statistics | Yes |
| GET | `/search` | Search teams | Yes |
| PUT | `/{id}/unarchive` | Unarchive team | Yes |

### Create Team
```http
POST /api/v1/teams
Authorization: Bearer {accessToken}
Content-Type: application/json

{
  "organizationId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "name": "Development Team",
  "description": "Backend development team",
  "leadId": "3fa85f64-5717-4562-b3fc-2c963f66afa6"
}
```

---

## ? Tasks Module

Base path: `/api/v1/tasks`

### Endpoints

| Method | Endpoint | Description | Auth Required |
|--------|----------|-------------|---------------|
| POST | `/` | Create task | Yes |
| GET | `/{id}` | Get task details | Yes |
| PUT | `/{id}` | Update task | Yes |
| DELETE | `/{id}` | Cancel task | Yes |
| PUT | `/{id}/assign` | Assign task | Yes |
| PUT | `/{id}/unassign` | Unassign task | Yes |
| PUT | `/{id}/status` | Change status | Yes |
| POST | `/{id}/complete` | Mark complete | Yes |
| GET | `/` | List tasks | Yes |
| GET | `/search` | Search tasks | Yes |
| GET | `/overdue` | Get overdue tasks | Yes |
| GET | `/statistics` | Get statistics | Yes |
| POST | `/{id}/comments` | Add comment | Yes |
| PUT | `/{id}/comments/{commentId}` | Update comment | Yes |
| DELETE | `/{id}/comments/{commentId}` | Delete comment | Yes |
| GET | `/{id}/comments` | Get comments | Yes |
| POST | `/{id}/checklist` | Add checklist item | Yes |
| PUT | `/{id}/checklist/{itemId}/toggle` | Toggle item | Yes |
| DELETE | `/{id}/checklist/{itemId}` | Delete item | Yes |
| POST | `/{id}/reminder` | Set reminder | Yes |
| DELETE | `/{id}/reminder` | Remove reminder | Yes |
| GET | `/{id}/history` | Get task history | Yes |
| POST | `/{id}/duplicate` | Duplicate task | Yes |
| GET | `/{id}/attachments` | Get attachments | Yes |
| POST | `/{id}/attachments` | Add attachment | Yes |

### Create Task
```http
POST /api/v1/tasks
Authorization: Bearer {accessToken}
Content-Type: application/json

{
  "organizationId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "teamId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "title": "Implement user authentication",
  "description": "Add JWT authentication to the API",
  "priority": "High",
  "dueDate": "2025-03-20T17:00:00Z"
}
```

**Response (201 Created):**
```json
{
  "taskId": "3fa85f64-5717-4562-b3fc-2c963f66afa6"
}
```

### List Tasks with Filters
```http
GET /api/v1/tasks?organizationId={orgId}&teamId={teamId}&status=InProgress&priority=High&pageNumber=1&pageSize=20
Authorization: Bearer {accessToken}
```

**Response (200 OK):**
```json
{
  "items": [
    {
      "id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
      "title": "Implement user authentication",
      "status": "InProgress",
      "priority": "High",
      "assigneeId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
      "dueDate": "2025-03-20T17:00:00Z"
    }
  ],
  "pageNumber": 1,
  "pageSize": 20,
  "totalCount": 1,
  "totalPages": 1
}
```

### Change Task Status
```http
PUT /api/v1/tasks/{id}/status
Authorization: Bearer {accessToken}
Content-Type: application/json

{
  "newStatus": "InReview"
}
```

**Status Workflow:** `Todo` ? `InProgress` ? `InReview` ? `Done`

---

## ?? Calendar Module

Base path: `/api/v1/calendar`

### Endpoints

| Method | Endpoint | Description | Auth Required |
|--------|----------|-------------|---------------|
| POST | `/events` | Create event | Yes |
| GET | `/events/{id}` | Get event details | Yes |
| PUT | `/events/{id}` | Update event | Yes |
| DELETE | `/events/{id}` | Delete event | Yes |
| GET | `/` | List events | Yes |
| POST | `/events/{id}/attendees` | Add attendee | Yes |
| DELETE | `/events/{id}/attendees/{userId}` | Remove attendee | Yes |
| PUT | `/events/{id}/respond` | RSVP to event | Yes |
| GET | `/events/{id}/attendees` | Get attendees | Yes |
| GET | `/conflict-check` | Check for conflicts | Yes |
| GET | `/availability` | Get user availability | Yes |
| GET | `/suggest-times` | Suggest meeting times | Yes |
| POST | `/leave` | Mark leave/vacation | Yes |

### Create Event
```http
POST /api/v1/calendar/events
Authorization: Bearer {accessToken}
Content-Type: application/json

{
  "title": "Sprint Planning",
  "description": "Q1 sprint planning meeting",
  "startTime": "2025-03-18T09:00:00Z",
  "endTime": "2025-03-18T10:00:00Z",
  "location": "Conference Room A",
  "eventType": "Meeting",
  "isAllDay": false
}
```

### Check Conflicts
```http
GET /api/v1/calendar/conflict-check?startTime=2025-03-18T09:00:00Z&endTime=2025-03-18T10:00:00Z
Authorization: Bearer {accessToken}
```

---

## ?? Meetings Module

Base path: `/api/v1/meetings`

### Endpoints

| Method | Endpoint | Description | Auth Required |
|--------|----------|-------------|---------------|
| POST | `/` | Create meeting | Yes |
| GET | `/{id}` | Get meeting details | Yes |
| PUT | `/{id}` | Update meeting | Yes |
| DELETE | `/{id}` | Cancel meeting | Yes |
| GET | `/` | List meetings | Yes |
| GET | `/search` | Search meetings | Yes |
| GET | `/upcoming` | Get upcoming | Yes |
| POST | `/{id}/attendees` | Add attendee | Yes |
| DELETE | `/{id}/attendees/{userId}` | Remove attendee | Yes |
| GET | `/{id}/attendees` | Get attendees | Yes |
| PUT | `/{id}/respond` | RSVP to meeting | Yes |
| POST | `/{id}/agenda` | Add agenda item | Yes |
| PUT | `/{id}/agenda/{itemId}` | Update agenda item | Yes |
| DELETE | `/{id}/agenda/{itemId}` | Remove agenda item | Yes |
| GET | `/{id}/agenda` | Get agenda items | Yes |
| POST | `/{id}/start` | Start meeting | Yes |
| POST | `/{id}/end` | End meeting | Yes |
| POST | `/{id}/notes` | Add meeting notes | Yes |
| POST | `/{id}/minutes` | Add minutes | Yes |
| PUT | `/{id}/minutes` | Update minutes | Yes |
| PUT | `/{id}/reschedule` | Reschedule meeting | Yes |

### Create Meeting
```http
POST /api/v1/meetings
Authorization: Bearer {accessToken}
Content-Type: application/json

{
  "organizationId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "title": "Weekly Standup",
  "description": "Weekly team sync meeting",
  "scheduledStart": "2025-03-18T09:00:00Z",
  "scheduledEnd": "2025-03-18T09:30:00Z",
  "location": "Zoom",
  "meetingLink": "https://zoom.us/j/123456789"
}
```

---

## ?? Chat Module

Base path: `/api/v1/chat`

### Endpoints

| Method | Endpoint | Description | Auth Required |
|--------|----------|-------------|---------------|
| POST | `/rooms` | Create room | Yes |
| GET | `/rooms` | List user's rooms | Yes |
| PUT | `/rooms/{id}` | Update room | Yes |
| POST | `/rooms/{id}/members` | Add member | Yes |
| DELETE | `/rooms/{id}/members/{userId}` | Remove member | Yes |
| GET | `/rooms/{id}/members` | Get room members | Yes |
| PUT | `/rooms/{id}/members/{userId}/role` | Change member role | Yes |
| PUT | `/rooms/{id}/transfer-creator` | Transfer room creator | Yes |
| POST | `/rooms/{id}/messages` | Send message | Yes |
| PUT | `/messages/{id}` | Edit message | Yes |
| DELETE | `/messages/{id}` | Delete message | Yes |
| GET | `/rooms/{id}/messages` | Get history | Yes |
| GET | `/rooms/{id}/search` | Search messages | Yes |
| POST | `/messages/{id}/react` | Add reaction | Yes |
| POST | `/rooms/{id}/leave` | Leave room | Yes |
| PUT | `/rooms/{id}/read` | Mark as read | Yes |

### Send Message
```http
POST /api/v1/chat/rooms/{roomId}/messages
Authorization: Bearer {accessToken}
Content-Type: application/json

{
  "content": "Hello team!",
  "mentions": ["3fa85f64-5717-4562-b3fc-2c963f66afa6"]
}
```

---

## ?? Notifications Module

Base path: `/api/v1/notifications`

### Endpoints

| Method | Endpoint | Description | Auth Required |
|--------|----------|-------------|---------------|
| GET | `/` | List notifications | Yes |
| POST | `/send` | Send notification | Yes |
| PUT | `/{id}/read` | Mark as read | Yes |
| PUT | `/read-all` | Mark all as read | Yes |
| DELETE | `/{id}` | Delete notification | Yes |
| DELETE | `/clear` | Clear old notifications | Yes |
| GET | `/unread-count` | Get unread count | Yes |
| PUT | `/settings` | Update preferences | Yes |
| GET | `/settings/{userId}` | Get notification settings | Yes |
| GET | `/statistics` | Get statistics | Yes |

### List Notifications
```http
GET /api/v1/notifications?pageNumber=1&pageSize=20&unreadOnly=true
Authorization: Bearer {accessToken}
```

---

## ?? FileStorage Module

Base path: `/api/v1/files`

### Endpoints

| Method | Endpoint | Description | Auth Required |
|--------|----------|-------------|---------------|
| POST | `/upload` | Upload file | Yes |
| GET | `/{id}` | Get file metadata | Yes |
| GET | `/{id}/download` | Download file | Yes |
| GET | `/{id}/url` | Get temporary URL | Yes |
| PUT | `/{id}` | Update file metadata | Yes |
| DELETE | `/{id}` | Delete file | Yes |
| GET | `/` | List files | Yes |
| GET | `/recent` | Get recent files | Yes |
| POST | `/{id}/share` | Share file | Yes |
| GET | `/entity/{type}/{id}` | Get files by entity | Yes |
| GET | `/statistics` | Storage statistics | Yes |

### Upload File
```http
POST /api/v1/files/upload
Authorization: Bearer {accessToken}
Content-Type: multipart/form-data

file: [binary data]
organizationId: 3fa85f64-5717-4562-b3fc-2c963f66afa6
accessControl: Private
```

---

## ?? AuditLog Module

Base path: `/api/v1/audit`

### Endpoints

| Method | Endpoint | Description | Auth Required |
|--------|----------|-------------|---------------|
| POST | `/` | Log action | Yes |
| GET | `/entities/{type}/{id}` | Get entity history | Yes |
| GET | `/users/{userId}/activity` | Get user activity | Yes (Admin) |
| GET | `/search` | Search audit logs | Yes (Admin) |
| GET | `/export` | Export logs (CSV/JSON) | Yes (Admin) |

### Query Audit Logs
```http
GET /api/v1/audit?entityType=Task&action=Created&startDate=2025-03-01&endDate=2025-03-31&pageNumber=1&pageSize=50
Authorization: Bearer {accessToken}
```

---

## ?? SignalR Hubs

### Chat Hub
- **URL:** `/hubs/chat`
- **Events:**
  - `ReceiveMessage` - New message received
  - `MessageEdited` - Message was edited
  - `MessageDeleted` - Message was deleted
  - `UserTyping` - User is typing

### Notifications Hub
- **URL:** `/hubs/notifications`
- **Events:**
  - `ReceiveNotification` - New notification
  - `NotificationRead` - Notification marked as read

### Connection
```javascript
const connection = new signalR.HubConnectionBuilder()
    .withUrl("/hubs/chat?access_token=" + accessToken)
    .build();

connection.on("ReceiveMessage", (message) => {
    console.log("New message:", message);
});

await connection.start();
```

---

## ?? Missing Endpoints (Gap Analysis)

The following endpoints are documented in module business logic but **not yet implemented**:

### Tasks Module (8 missing)

| Priority | Method | Endpoint | Description |
|----------|--------|----------|-------------|
| ?? High | PUT | `/{id}/comments/{commentId}` | Update comment |
| ?? High | DELETE | `/{id}/comments/{commentId}` | Delete comment |
| ?? High | POST | `/{id}/checklist` | Add checklist item |
| ?? High | PUT | `/{id}/checklist/{itemId}/toggle` | Toggle checklist item |
| ?? High | DELETE | `/{id}/checklist/{itemId}` | Delete checklist item |
| ?? High | POST | `/{id}/reminder` | Set reminder |
| ?? High | DELETE | `/{id}/reminder` | Remove reminder |
| ?? Medium | GET | `/{id}/history` | Get task history |

### Calendar Module (2 missing)

| Priority | Method | Endpoint | Description |
|----------|--------|----------|-------------|
| ?? High | PUT | `/events/{id}/respond` | Respond to event (Accept/Decline) |
| ?? Medium | GET | `/events/{id}/attendees` | Get event attendees |

### Meetings Module (6 missing)

| Priority | Method | Endpoint | Description |
|----------|--------|----------|-------------|
| ?? High | POST | `/{id}/cancel` | Cancel meeting |
| ?? High | PUT | `/{id}/respond` | RSVP to meeting |
| ?? High | DELETE | `/{id}/attendees/{userId}` | Remove attendee |
| ?? Medium | PUT | `/{id}/agenda/{itemId}` | Update agenda item |
| ?? Medium | DELETE | `/{id}/agenda/{itemId}` | Delete agenda item |
| ?? Medium | GET | `/my` | Get my meetings (today) |

### Chat Module (6 missing)

| Priority | Method | Endpoint | Description |
|----------|--------|----------|-------------|
| ?? Medium | POST | `/rooms/{id}/members` | Add room member |
| ?? Medium | DELETE | `/rooms/{id}/members/{userId}` | Remove room member |
| ?? Medium | POST | `/rooms/{id}/leave` | Leave room |
| ?? Medium | PUT | `/rooms/{id}/read` | Mark room as read |
| ?? Low | GET | `/rooms/{roomId}/search` | Search messages |
| ?? Low | PUT | `/rooms/{id}/transfer-creator` | Transfer room creator |

### Organization Module (1 missing)

| Priority | Method | Endpoint | Description |
|----------|--------|----------|-------------|
| ?? Low | PUT | `/{id}/transfer-ownership` | Transfer organization ownership |

**Total Missing:** 23 endpoints (~15% of planned API)

---

## ?? Error Codes

| Code | Description |
|------|-------------|
| `Auth.InvalidCredentials` | Invalid email or password |
| `Auth.UserNotFound` | User does not exist |
| `Auth.UserSuspended` | User account is suspended |
| `Auth.TokenExpired` | JWT token has expired |
| `Validation.Failed` | Request validation failed |
| `Task.NotFound` | Task does not exist |
| `Team.MemberNotFound` | Team member not found |
| `Organization.NameTaken` | Organization name already exists |
| `Permission.Denied` | User lacks required permission |

---

*Last Updated: February 2026 | Version 3.2.0*
