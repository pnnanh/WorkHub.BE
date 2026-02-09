# WorkHub Backend - Complete Business Logic & API Reference

---

## 1. System Overview

### 1.1 Modules Summary

| # | Module | Schema | Aggregate Roots | Endpoints | Status |
|---|--------|--------|-----------------|-----------|--------|
| 1 | **Auth** | `auth` | RefreshToken | 8 | ✅ Complete |
| 2 | **Users** | `users` | User | 10 | ✅ Complete |
| 3 | **Organization** | `organization` | Organization | 15 | ✅ Complete |
| 4 | **Teams** | `teams` | Team | 12 | ✅ Complete |
| 5 | **Tasks** | `tasks` | Task | 26 | ✅ Complete |
| 6 | **Calendar** | `calendar` | CalendarEvent | 13 | ✅ Complete |
| 7 | **Meetings** | `meetings` | Meeting | 20 | ✅ Complete |
| 8 | **Chat** | `chat` | ChatRoom, Message | 18 | ✅ Complete |
| 9 | **Notifications** | `notifications` | Notification | 11 | ✅ Complete |
| 10 | **FileStorage** | `filestorage` | FileMetadata | 11 | ✅ Complete |
| 11 | **AuditLog** | `auditlog` | AuditLogEntry | 5 | ✅ Complete |
| | **TOTAL** | | | **149** | **✅ 100%** |

---

## 2. Complete API Reference

### 2.1 Auth Module
**Base Route:** `/api/v1/auth`

| # | Method | Endpoint | Description | Auth |
|---|--------|----------|-------------|------|
| 1 | POST | `/register` | Register new user | ❌ |
| 2 | POST | `/login` | User login | ❌ |
| 3 | POST | `/verify-email` | Verify email | ❌ |
| 4 | POST | `/refresh` | Refresh token | ❌ |
| 5 | PUT | `/change-password` | Change password | ✅ |
| 6 | POST | `/logout` | User logout | ✅ |
| 7 | POST | `/forgot-password` | Request reset | ❌ |
| 8 | POST | `/reset-password` | Reset password | ❌ |

---

### 2.2 Users Module
**Base Route:** `/api/v1/users`

| # | Method | Endpoint | Description | Auth |
|---|--------|----------|-------------|------|
| 1 | GET | `/me` | Get current user profile | ✅ |
| 2 | GET | `/{id}` | Get user by ID | ✅ |
| 3 | PUT | `/{id}/profile` | Update profile | ✅ |
| 4 | GET | `/search` | Search users | ✅ |
| 5 | PUT | `/preferences` | Update preferences | ✅ |
| 6 | GET | `/{id}/preferences` | Get user preferences | ✅ |
| 7 | PUT | `/{id}/activate` | Activate user (Admin) | ✅ |
| 8 | DELETE | `/{id}` | Deactivate user | ✅ |
| 9 | PUT | `/{id}/suspend` | Suspend user (Admin) | ✅ |
| 10 | GET | `/` | List users (paginated) | ✅ |

---

### 2.3 Organization Module
**Base Route:** `/api/v1/organizations`

| # | Method | Endpoint | Description | Auth |
|---|--------|----------|-------------|------|
| 1 | POST | `/` | Create organization | ✅ |
| 2 | GET | `/{id}` | Get organization details | ✅ |
| 3 | PUT | `/{id}` | Update organization | ✅ |
| 4 | GET | `/` | List user's organizations | ✅ |
| 5 | POST | `/{id}/members` | Add member | ✅ |
| 6 | DELETE | `/{id}/members/{userId}` | Remove member | ✅ |
| 7 | PUT | `/{id}/members/{userId}/role` | Update member role | ✅ |
| 8 | GET | `/{id}/members` | List members | ✅ |
| 9 | DELETE | `/{id}` | Archive organization | ✅ |
| 10 | PUT | `/{id}/transfer-ownership` | Transfer ownership | ✅ |
| 11 | POST | `/{id}/invite` | Bulk invite members | ✅ |
| 12 | GET | `/{id}/statistics` | Get statistics | ✅ |
| 13 | GET | `/{id}/invitations` | List pending invitations | ✅ |
| 14 | DELETE | `/{id}/invitations/{inviteId}` | Cancel invitation | ✅ |
| 15 | POST | `/{id}/invitations/{inviteId}/resend` | Resend invitation | ✅ |

---

### 2.4 Teams Module
**Base Route:** `/api/v1/teams`

| # | Method | Endpoint | Description | Auth |
|---|--------|----------|-------------|------|
| 1 | POST | `/` | Create team | ✅ |
| 2 | GET | `/{id}` | Get team details | ✅ |
| 3 | PUT | `/{id}` | Update team | ✅ |
| 4 | DELETE | `/{id}` | Archive team | ✅ |
| 5 | GET | `/` | List teams (filter by org) | ✅ |
| 6 | POST | `/{id}/members` | Add member | ✅ |
| 7 | DELETE | `/{id}/members/{userId}` | Remove member | ✅ |
| 8 | PUT | `/{id}/transfer-lead` | Transfer leadership | ✅ |
| 9 | GET | `/{id}/members` | Get team members | ✅ |
| 10 | GET | `/{id}/statistics` | Get statistics | ✅ |
| 11 | GET | `/search` | Search teams | ✅ |
| 12 | PUT | `/{id}/unarchive` | Unarchive team | ✅ |

---

### 2.5 Tasks Module
**Base Route:** `/api/v1/tasks`

| # | Method | Endpoint | Description | Auth |
|---|--------|----------|-------------|------|
| 1 | POST | `/` | Create task | ✅ |
| 2 | GET | `/{id}` | Get task details | ✅ |
| 3 | PUT | `/{id}` | Update task | ✅ |
| 4 | DELETE | `/{id}` | Cancel task | ✅ |
| 5 | PUT | `/{id}/assign` | Assign task | ✅ |
| 6 | PUT | `/{id}/unassign` | Unassign task | ✅ |
| 7 | PUT | `/{id}/status` | Change status | ✅ |
| 8 | POST | `/{id}/complete` | Mark complete | ✅ |
| 9 | POST | `/{id}/comments` | Add comment | ✅ |
| 10 | PUT | `/{id}/comments/{commentId}` | Update comment | ✅ |
| 11 | DELETE | `/{id}/comments/{commentId}` | Delete comment | ✅ |
| 12 | GET | `/{id}/comments` | Get comments | ✅ |
| 13 | POST | `/{id}/checklist` | Add checklist item | ✅ |
| 14 | PUT | `/{id}/checklist/{itemId}/toggle` | Toggle checklist item | ✅ |
| 15 | DELETE | `/{id}/checklist/{itemId}` | Delete checklist item | ✅ |
| 16 | POST | `/{id}/reminder` | Set reminder | ✅ |
| 17 | DELETE | `/{id}/reminder` | Remove reminder | ✅ |
| 18 | GET | `/` | List tasks | ✅ |
| 19 | GET | `/my` | List my tasks | ✅ |
| 20 | GET | `/search` | Search tasks | ✅ |
| 21 | GET | `/overdue` | Get overdue tasks | ✅ |
| 22 | GET | `/statistics` | Get statistics | ✅ |
| 23 | GET | `/{id}/history` | Get task history | ✅ |
| 24 | POST | `/{id}/duplicate` | Duplicate task | ✅ |
| 25 | GET | `/{id}/attachments` | Get attachments | ✅ |
| 26 | POST | `/{id}/attachments` | Add attachment | ✅ |

---

### 2.6 Calendar Module
**Base Route:** `/api/v1/calendar`

| # | Method | Endpoint | Description | Auth |
|---|--------|----------|-------------|------|
| 1 | POST | `/events` | Create event | ✅ |
| 2 | GET | `/events/{id}` | Get event details | ✅ |
| 3 | PUT | `/events/{id}` | Update event | ✅ |
| 4 | DELETE | `/events/{id}` | Delete event | ✅ |
| 5 | POST | `/events/{id}/attendees` | Add attendee | ✅ |
| 6 | DELETE | `/events/{id}/attendees/{userId}` | Remove attendee | ✅ |
| 7 | PUT | `/events/{id}/respond` | RSVP to event | ✅ |
| 8 | GET | `/events/{id}/attendees` | Get event attendees | ✅ |
| 9 | GET | `/` | Get calendar | ✅ |
| 10 | GET | `/suggest-times` | Suggest meeting times | ✅ |
| 11 | GET | `/conflict-check` | Check conflicts | ✅ |
| 12 | GET | `/availability` | Get user availability | ✅ |
| 13 | POST | `/leave` | Mark leave/vacation | ✅ |

---

### 2.7 Meetings Module
**Base Route:** `/api/v1/meetings`

| # | Method | Endpoint | Description | Auth |
|---|--------|----------|-------------|------|
| 1 | POST | `/` | Create meeting | ✅ |
| 2 | GET | `/{id}` | Get meeting details | ✅ |
| 3 | PUT | `/{id}/reschedule` | Reschedule meeting | ✅ |
| 4 | POST | `/{id}/cancel` | Cancel meeting | ✅ |
| 5 | POST | `/{id}/start` | Start meeting | ✅ |
| 6 | POST | `/{id}/end` | End meeting | ✅ |
| 7 | POST | `/{id}/attendees` | Add attendee | ✅ |
| 8 | DELETE | `/{id}/attendees/{userId}` | Remove attendee | ✅ |
| 9 | GET | `/{id}/attendees` | Get attendees | ✅ |
| 10 | PUT | `/{id}/respond` | RSVP to meeting | ✅ |
| 11 | POST | `/{id}/agenda` | Add agenda item | ✅ |
| 12 | PUT | `/{id}/agenda/{itemId}` | Update agenda item | ✅ |
| 13 | DELETE | `/{id}/agenda/{itemId}` | Delete agenda item | ✅ |
| 14 | GET | `/{id}/agenda` | Get agenda items | ✅ |
| 15 | POST | `/{id}/minutes` | Add minutes | ✅ |
| 16 | PUT | `/{id}/minutes` | Update minutes | ✅ |
| 17 | POST | `/{id}/notes` | Add meeting notes | ✅ |
| 18 | GET | `/` | List meetings | ✅ |
| 19 | GET | `/search` | Search meetings | ✅ |
| 20 | GET | `/upcoming` | Get upcoming meetings | ✅ |

---

### 2.8 Chat Module
**Base Route:** `/api/v1/chat`

| # | Method | Endpoint | Description | Auth |
|---|--------|----------|-------------|------|
| 1 | POST | `/rooms` | Create room | ✅ |
| 2 | GET | `/rooms` | List user's rooms | ✅ |
| 3 | PUT | `/rooms/{id}` | Update room | ✅ |
| 4 | POST | `/rooms/{id}/members` | Add member | ✅ |
| 5 | DELETE | `/rooms/{id}/members/{userId}` | Remove member | ✅ |
| 6 | GET | `/rooms/{id}/members` | Get room members | ✅ |
| 7 | PUT | `/rooms/{id}/members/{userId}/role` | Change member role | ✅ |
| 8 | PUT | `/rooms/{id}/transfer-creator` | Transfer room creator | ✅ |
| 9 | POST | `/rooms/{id}/messages` | Send message | ✅ |
| 10 | PUT | `/messages/{id}` | Edit message | ✅ |
| 11 | DELETE | `/messages/{id}` | Delete message | ✅ |
| 12 | GET | `/rooms/{id}/messages` | Get history | ✅ |
| 13 | GET | `/rooms/{id}/search` | Search messages | ✅ |
| 14 | POST | `/messages/{id}/react` | Add reaction | ✅ |
| 15 | DELETE | `/messages/{id}/react` | Remove reaction | ✅ |
| 16 | POST | `/rooms/{id}/leave` | Leave room | ✅ |
| 17 | PUT | `/rooms/{id}/read` | Mark as read | ✅ |

**User Presence** (`/api/users/presence`)
| # | Method | Endpoint | Description | Auth |
|---|--------|----------|-------------|------|
| 18 | GET | `/{userId}` | Get user online status | ✅ |

---

### 2.9 Notifications Module
**Base Route:** `/api/v1/notifications`

| # | Method | Endpoint | Description | Auth |
|---|--------|----------|-------------|------|
| 1 | GET | `/` | List notifications | ✅ |
| 2 | POST | `/send` | Send notification | ✅ |
| 3 | PUT | `/{id}/read` | Mark as read | ✅ |
| 4 | PUT | `/read-all` | Mark all as read | ✅ |
| 5 | DELETE | `/{id}` | Delete notification | ✅ |
| 6 | DELETE | `/clear` | Clear old notifications | ✅ |
| 7 | GET | `/unread-count` | Get unread count | ✅ |
| 8 | PUT | `/settings` | Update preferences | ✅ |
| 9 | GET | `/settings/{userId}` | Get notification settings | ✅ |
| 10 | GET | `/statistics` | Get statistics | ✅ |

**Notification Stream** (`/api/notifications`)
| # | Method | Endpoint | Description | Auth |
|---|--------|----------|-------------|------|
| 11 | GET | `/stream` | SSE notification stream | ✅ |

---

### 2.10 FileStorage Module
**Base Route:** `/api/v1/files`

| # | Method | Endpoint | Description | Auth |
|---|--------|----------|-------------|------|
| 1 | POST | `/upload` | Upload file (50MB max) | ✅ |
| 2 | GET | `/{id}` | Get file metadata | ✅ |
| 3 | GET | `/{id}/download` | Download file | ✅ |
| 4 | GET | `/{id}/url` | Get temporary URL | ✅ |
| 5 | PUT | `/{id}` | Update file metadata | ✅ |
| 6 | DELETE | `/{id}` | Delete file | ✅ |
| 7 | GET | `/` | List files | ✅ |
| 8 | GET | `/recent` | Get recent files | ✅ |
| 9 | POST | `/{id}/share` | Share file | ✅ |
| 10 | GET | `/entity/{type}/{id}` | Get files by entity | ✅ |
| 11 | GET | `/statistics` | Storage statistics | ✅ |

---

### 2.11 AuditLog Module
**Base Route:** `/api/v1/audit`

| # | Method | Endpoint | Description | Auth |
|---|--------|----------|-------------|------|
| 1 | POST | `/` | Log action | ✅ |
| 2 | GET | `/entities/{type}/{id}` | Get entity history | ✅ |
| 3 | GET | `/users/{userId}/activity` | Get user activity | ✅ (Admin) |
| 4 | GET | `/search` | Search audit logs | ✅ (Admin) |
| 5 | GET | `/export` | Export logs (CSV/JSON) | ✅ (Admin) |

---

## 3. Roles & Permissions

### 3.1 System Roles

| Role | Scope |
|------|-------|
| Guest | Auth endpoints only |
| Authenticated User | Personal + joined orgs |
| Org Owner | Full org control |
| Org Admin | Manage members, teams |
| Org Member | Read-only org access |
| Team Lead | Full team control |
| Team Member | Team tasks, chat |
| System Admin | Audit, user management |

### 3.2 Operations by Role

| Operation | Guest | User | Org Member | Org Admin | Org Owner | Team Lead |
|-----------|-------|------|------------|-----------|-----------|-----------|
| Register/Login | ✓ | - | - | - | - | - |
| View Profile | - | ✓ | ✓ | ✓ | ✓ | ✓ |
| Create Org | - | ✓ | - | - | - | - |
| Add Org Member | - | - | - | ✓ | ✓ | - |
| Archive Org | - | - | - | - | ✓ | - |
| Create Team | - | - | - | ✓ | ✓ | - |
| Add Team Member | - | - | - | ✓ | ✓ | ✓ |
| Create Task | - | - | ✓ | ✓ | ✓ | ✓ |
| View Tasks | - | - | ✓ | ✓ | ✓ | ✓ |

---

## 4. SignalR Real-Time Hubs

| Hub | Route | Purpose |
|-----|-------|---------|
| ChatHub | `/hubs/chat` | Real-time messaging |
| NotificationHub | `/hubs/notifications` | Push notifications |

---

## 5. Statistics

| Category | Count |
|----------|-------|
| Total Modules | 11 |
| Implemented Endpoints | 146 |
| Not Implemented | 0 |
| SignalR Hubs | 2 |

---

**Last Updated:** February 2026  
**Version:** 3.2.0  
**Status:** ✅ All endpoints implemented
