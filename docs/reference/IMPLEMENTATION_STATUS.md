# WorkHub Backend - Complete Business Logic & API Reference

---

## 1. System Overview

### 1.1 Modules Summary

| # | Module | Schema | Aggregate Roots | Endpoints | Status |
|---|--------|--------|-----------------|-----------|--------|
| 1 | **Auth** | `auth` | RefreshToken | 8 | ✅ Complete |
| 2 | **Users** | `users` | User | 5 | ✅ Complete |
| 3 | **Organization** | `organization` | Organization | 9 | ⚠️ Missing Transfer Ownership |
| 4 | **Teams** | `teams` | Team | 9 | ✅ Complete |
| 5 | **Tasks** | `tasks` | Task | 11 | ⚠️ Missing Checklist, Reminder |
| 6 | **Calendar** | `calendar` | CalendarEvent | 9 | ⚠️ Missing RSVP |
| 7 | **Meetings** | `meetings` | Meeting | 9 | ⚠️ Missing Cancel, Respond |
| 8 | **Chat** | `chat` | ChatRoom, Message | 7 | ⚠️ Missing Member Mgmt |
| 9 | **Notifications** | `notifications` | Notification | 6 | ✅ Complete |
| 10 | **FileStorage** | `filestorage` | FileRecord | 6 | ✅ Complete |
| 11 | **AuditLog** | `auditlog` | AuditLogEntry | 4 | ✅ Complete |
| | **TOTAL** | | | **83** | |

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
| 1 | GET | `/{id}` | Get user profile | ✅ |
| 2 | PUT | `/{id}/profile` | Update profile | ✅ |
| 3 | DELETE | `/{id}` | Deactivate user | ✅ |
| 4 | PUT | `/{id}/activate` | Activate user (Admin) | ✅ |
| 5 | GET | `/` | List users (paginated) | ✅ |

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
| 🔴 | PUT | `/{id}/transfer-ownership` | Transfer ownership | **NOT IMPL** |

---

### 2.4 Teams Module
**Base Route:** `/api/v1/teams`

| # | Method | Endpoint | Description | Auth |
|---|--------|----------|-------------|------|
| 1 | POST | `/` | Create team | ✅ |
| 2 | GET | `/{id}` | Get team details | ✅ |
| 3 | PUT | `/{id}` | Update team | ✅ |
| 4 | GET | `/` | List teams (filter by org) | ✅ |
| 5 | POST | `/{id}/members` | Add member | ✅ |
| 6 | DELETE | `/{id}/members/{userId}` | Remove member | ✅ |
| 7 | PUT | `/{id}/lead` | Transfer lead | ✅ |
| 8 | GET | `/{id}/members` | Get team members | ✅ |
| 9 | DELETE | `/{id}` | Archive team | ✅ |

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
| 6 | PUT | `/{id}/status` | Change status | ✅ |
| 7 | POST | `/{id}/complete` | Complete task | ✅ |
| 8 | POST | `/{id}/comments` | Add comment | ✅ |
| 9 | GET | `/{id}/comments` | Get comments | ✅ |
| 10 | GET | `/` | List tasks | ✅ |
| 11 | GET | `/my` | List my tasks | ✅ |
| 🔴 | PUT | `/{id}/comments/{commentId}` | Update comment | **NOT IMPL** |
| 🔴 | DELETE | `/{id}/comments/{commentId}` | Delete comment | **NOT IMPL** |
| 🔴 | POST | `/{id}/checklist` | Add checklist item | **NOT IMPL** |
| 🔴 | PUT | `/{id}/checklist/{itemId}/toggle` | Toggle checklist | **NOT IMPL** |
| 🔴 | DELETE | `/{id}/checklist/{itemId}` | Delete checklist | **NOT IMPL** |
| 🔴 | POST | `/{id}/reminder` | Set reminder | **NOT IMPL** |
| 🔴 | DELETE | `/{id}/reminder` | Remove reminder | **NOT IMPL** |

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
| 7 | GET | `/` | Get calendar | ✅ |
| 8 | GET | `/suggest-times` | Suggest meeting times | ✅ |
| 9 | POST | `/leave` | Mark leave | ✅ |
| 🔴 | PUT | `/events/{id}/respond` | Respond to event (RSVP) | **NOT IMPL** |
| 🔴 | GET | `/events/{id}/attendees` | Get event attendees | **NOT IMPL** |

---

### 2.7 Meetings Module
**Base Route:** `/api/v1/meetings`

| # | Method | Endpoint | Description | Auth |
|---|--------|----------|-------------|------|
| 1 | POST | `/` | Create meeting | ✅ |
| 2 | GET | `/{id}` | Get meeting details | ✅ |
| 3 | PUT | `/{id}/reschedule` | Reschedule meeting | ✅ |
| 4 | POST | `/{id}/start` | Start meeting | ✅ |
| 5 | POST | `/{id}/end` | End meeting | ✅ |
| 6 | POST | `/{id}/attendees` | Add attendee | ✅ |
| 7 | POST | `/{id}/agenda` | Add agenda item | ✅ |
| 8 | POST | `/{id}/minutes` | Add minutes | ✅ |
| 9 | GET | `/` | List meetings | ✅ |
| 🔴 | POST | `/{id}/cancel` | Cancel meeting | **NOT IMPL** |
| 🔴 | DELETE | `/{id}/attendees/{userId}` | Remove attendee | **NOT IMPL** |
| 🔴 | PUT | `/{id}/respond` | Respond to meeting | **NOT IMPL** |
| 🔴 | PUT | `/{id}/agenda/{itemId}` | Update agenda item | **NOT IMPL** |
| 🔴 | DELETE | `/{id}/agenda/{itemId}` | Delete agenda item | **NOT IMPL** |
| 🔴 | GET | `/my` | Get my meetings (today) | **NOT IMPL** |

---

### 2.8 Chat Module
**Base Route:** `/api/v1/chat`

| # | Method | Endpoint | Description | Auth |
|---|--------|----------|-------------|------|
| 1 | POST | `/rooms` | Create room | ✅ |
| 2 | POST | `/rooms/{roomId}/messages` | Send message | ✅ |
| 3 | PUT | `/messages/{id}` | Edit message | ✅ |
| 4 | DELETE | `/messages/{id}` | Delete message | ✅ |
| 5 | POST | `/messages/{id}/react` | React to message | ✅ |
| 6 | GET | `/rooms/{roomId}/messages` | Get history | ✅ |
| 7 | GET | `/rooms` | Get rooms | ✅ |
| 🔴 | POST | `/rooms/{id}/members` | Add member | **NOT IMPL** |
| 🔴 | DELETE | `/rooms/{id}/members/{userId}` | Remove member | **NOT IMPL** |
| 🔴 | POST | `/rooms/{id}/leave` | Leave room | **NOT IMPL** |
| 🔴 | PUT | `/rooms/{id}/read` | Mark as read | **NOT IMPL** |
| 🔴 | GET | `/rooms/{roomId}/search` | Search messages | **NOT IMPL** |
| 🔴 | PUT | `/rooms/{id}/transfer-creator` | Transfer creator | **NOT IMPL** |

---

### 2.9 Notifications Module
**Base Route:** `/api/v1/notifications`

| # | Method | Endpoint | Description | Auth |
|---|--------|----------|-------------|------|
| 1 | POST | `/send` | Send notification | ✅ |
| 2 | GET | `/` | Get notifications | ✅ |
| 3 | PUT | `/{id}/read` | Mark as read | ✅ |
| 4 | PUT | `/read-all` | Mark all as read | ✅ |
| 5 | DELETE | `/{id}` | Delete notification | ✅ |
| 6 | GET | `/unread-count` | Get unread count | ✅ |

---

### 2.10 FileStorage Module
**Base Route:** `/api/v1/files`

| # | Method | Endpoint | Description | Auth |
|---|--------|----------|-------------|------|
| 1 | POST | `/upload` | Upload file (50MB max) | ✅ |
| 2 | GET | `/{id}/download` | Download file | ✅ |
| 3 | GET | `/{id}` | Get file metadata | ✅ |
| 4 | GET | `/` | List files | ✅ |
| 5 | DELETE | `/{id}` | Delete file | ✅ |
| 6 | GET | `/entity/{type}/{id}` | Get files by entity | ✅ |

---

### 2.11 AuditLog Module
**Base Route:** `/api/v1/audit`

| # | Method | Endpoint | Description | Auth |
|---|--------|----------|-------------|------|
| 1 | POST | `/` | Log action | ✅ |
| 2 | GET | `/entities/{type}/{id}` | Get entity audit | ✅ |
| 3 | GET | `/users/{userId}/activity` | Get user activity | ✅ |
| 4 | GET | `/search` | Search audit logs | ✅ |

---

## 3. Gap Summary: Documented vs Implemented

| Module | Endpoint | Priority | Description |
|--------|----------|----------|-------------|
| **Tasks** | `POST /{id}/checklist` | High | Add checklist item |
| **Tasks** | `PUT /{id}/checklist/{itemId}/toggle` | High | Toggle item |
| **Tasks** | `PUT /{id}/comments/{cid}` | Medium | Edit comment |
| **Tasks** | `DELETE /{id}/comments/{cid}` | Medium | Delete comment |
| **Calendar** | `PUT /events/{id}/respond` | High | Accept/decline |
| **Meetings** | `POST /{id}/cancel` | High | Cancel meeting |
| **Meetings** | `PUT /{id}/respond` | High | RSVP |
| **Chat** | `POST /rooms/{id}/members` | Medium | Add member |
| **Chat** | `DELETE /rooms/{id}/members/{userId}` | Medium | Remove member |
| **Chat** | `PUT /rooms/{id}/read` | Medium | Mark as read |
| **Organization** | `PUT /{id}/transfer-ownership` | Low | Transfer owner |

---

## 4. Roles & Permissions

### 4.1 System Roles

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

### 4.2 Operations by Role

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

## 5. SignalR Real-Time Hubs

| Hub | Route | Purpose |
|-----|-------|---------|
| ChatHub | `/hubs/chat` | Real-time messaging |
| NotificationHub | `/hubs/notifications` | Push notifications |

---

## 6. Statistics

| Category | Count |
|----------|-------|
| Total Modules | 11 |
| Implemented Endpoints | 83 |
| Not Implemented | 17 |
| SignalR Hubs | 2 |

---

**Last Updated:** January 2026  
**Status:** Complete Reference
