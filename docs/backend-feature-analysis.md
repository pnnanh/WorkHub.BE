# BACKEND FEATURE ANALYSIS  
## Company Management System

---

## 1. MODULES OVERVIEW

Based on the AI Backend Auto-Coding Guide and the solution structure, the system is organized into **11 modules**:

| Module        | Purpose                                | Status |
|--------------|----------------------------------------|--------|
| Auth         | User authentication & authorization    | NEW    |
| Users        | User management                         | NEW    |
| Organization | Company/organization structure          | NEW    |
| Teams        | Team management                         | NEW    |
| Tasks        | Task/work item management               | NEW    |
| Calendar     | Calendar & scheduling                  | NEW    |
| Meetings     | Meeting management                      | NEW    |
| Notifications| User notifications                     | NEW    |
| FileStorage  | File upload/download                   | NEW    |
| Chat         | Messaging & collaboration              | NEW    |
| AuditLog     | Activity tracking                      | NEW    |

---

## 2. FEATURE LIST BY MODULE

---

## AUTH MODULE

| Feature | Type | Kind | Aggregate | Key Properties | Business Rules |
|-------|------|------|-----------|----------------|----------------|
| Register User | NEW | Command | User | Email, Password, FirstName, LastName | Email unique, strong password, status = PENDING, generate verification token |
| Login User | NEW | Command | User | Email, Password | User ACTIVE, valid password, generate JWT, prevent brute-force |
| Refresh Token | NEW | Command | User | RefreshToken | Token valid & not expired, rotate token |
| Verify Email | NEW | Command | User | UserId, VerificationToken | Token valid → status ACTIVE |
| Change Password | NEW | Command | User | UserId, OldPassword, NewPassword | Old password valid, new ≠ old |
| Logout | NEW | Command | User | UserId | Invalidate refresh token |

---

## USERS MODULE

| Feature | Type | Kind | Aggregate | Key Properties | Business Rules |
|-------|------|------|-----------|----------------|----------------|
| Get User Profile | NEW | Query | User | UserId | Only ACTIVE users |
| Update Profile | NEW | Command | User | FirstName, LastName, Phone, Avatar | Only self, email immutable |
| Deactivate User | NEW | Command | User | UserId | Admin/self only, status → INACTIVE |
| Assign Role | NEW | Command | User | UserId, RoleId | Admin only |
| List Users | NEW | Query | User | Skip, Take, Filters | Pagination, filter by role/team |

---

## ORGANIZATION MODULE

| Feature | Type | Kind | Aggregate | Key Properties | Business Rules |
|-------|------|------|-----------|----------------|----------------|
| Create Organization | NEW | Command | Organization | Name, Description, Industry | Name unique, creator = owner |
| Update Organization | NEW | Command | Organization | Name, Description, Industry, Logo | Owner only |
| Get Organization Details | NEW | Query | Organization | OrganizationId | Include members & teams count |
| Add Member | NEW | Command | Organization | UserId, Role | Raise MemberAdded event |
| Remove Member | NEW | Command | Organization | UserId | Cannot remove owner |
| Archive Organization | NEW | Command | Organization | OrganizationId | Status → ARCHIVED |

---

## TEAMS MODULE

| Feature | Type | Kind | Aggregate | Key Properties | Business Rules |
|-------|------|------|-----------|----------------|----------------|
| Create Team | NEW | Command | Team | OrganizationId, Name, Lead | Unique per org |
| Update Team | NEW | Command | Team | TeamId, Name, Lead | Lead/admin only |
| Add Member | NEW | Command | Team | TeamId, UserId | Org member only |
| Remove Member | NEW | Command | Team | TeamId, UserId | Cannot remove lead |
| Archive Team | NEW | Command | Team | TeamId | Archive child tasks |
| List Teams | NEW | Query | Team | OrganizationId | Include member count |

---

## TASKS MODULE

| Feature | Type | Kind | Aggregate | Key Properties | Business Rules |
|-------|------|------|-----------|----------------|----------------|
| Create Task | NEW | Command | Task | Title, AssignedTo, DueDate | DueDate ≥ today |
| Assign Task | NEW | Command | Task | TaskId, UserId | Team member only |
| Update Status | NEW | Command | Task | TaskId, Status | Valid workflow |
| Add Comment | NEW | Command | Task | TaskId, Comment | Team members only |
| Get Task Details | NEW | Query | Task | TaskId | Access control |
| List Tasks | NEW | Query | Task | Filters | Pagination |

---

## CALENDAR MODULE

| Feature | Type | Kind | Aggregate | Business Rules |
|-------|------|------|-----------|----------------|
| Create Event | NEW | Command | CalendarEvent | No overlap |
| Update Event | NEW | Command | CalendarEvent | Creator only |
| Delete Event | NEW | Command | CalendarEvent | Creator only |
| Get Calendar | NEW | Query | CalendarEvent | Date range |
| Suggest Meeting Times | NEW | Query | CalendarEvent | Find free slots |

---

## MEETINGS MODULE

| Feature | Type | Kind | Aggregate | Business Rules |
|-------|------|------|-----------|----------------|
| Create Meeting | NEW | Command | Meeting | ≥1 attendee |
| Add Attendee | NEW | Command | Meeting | Before start time |
| Remove Attendee | NEW | Command | Meeting | Organizer only |
| Reschedule | NEW | Command | Meeting | Check conflicts |
| Start Meeting | NEW | Command | Meeting | ±5 minutes |
| End Meeting | NEW | Command | Meeting | Save end time |
| Get Details | NEW | Query | Meeting | Access control |
| List Meetings | NEW | Query | Meeting | Pagination |

---

## NOTIFICATIONS MODULE

| Feature | Type | Kind | Aggregate |
|-------|------|------|-----------|
| Send Notification | NEW | Command | Notification |
| Mark Read | NEW | Command | Notification |
| Delete | NEW | Command | Notification |
| Get User Notifications | NEW | Query | Notification |
| Clear All | NEW | Command | Notification |

---

## FILE STORAGE MODULE

| Feature | Type | Kind | Aggregate |
|-------|------|------|-----------|
| Upload File | NEW | Command | FileRecord |
| Download File | NEW | Query | FileRecord |
| Delete File | NEW | Command | FileRecord |
| List Files | NEW | Query | FileRecord |

---

## CHAT MODULE

| Feature | Type | Kind | Aggregate |
|-------|------|------|-----------|
| Create Room | NEW | Command | ChatRoom |
| Send Message | NEW | Command | Message |
| Edit Message | NEW | Command | Message |
| Delete Message | NEW | Command | Message |
| Get History | NEW | Query | Message |
| Add Member | NEW | Command | ChatRoom |
| Remove Member | NEW | Command | ChatRoom |

---

## AUDIT LOG MODULE

| Feature | Type | Kind | Aggregate |
|-------|------|------|-----------|
| Log Action | NEW | Command | AuditLog |
| Get Entity Audit | NEW | Query | AuditLog |
| Get User Activity | NEW | Query | AuditLog |
| Org Audit Report | NEW | Query | AuditLog |

---

## 3. CROSS-MODULE ANALYSIS & WARNINGS

### Critical Domain Events
- UserRegistered (HIGH)
- UserDeactivated (HIGH)
- TaskCreated, TaskAssigned, TaskStatusChanged (MEDIUM)
- MeetingCreated, MeetingRescheduled (MEDIUM)

### Reference Rules
❌ Modules must not call each other directly  
✅ Communicate via Domain Events & DTOs  

---

## 4. IMPLEMENTATION PHASES

1. **Foundation**: Auth, Users  
2. **Structure**: Organization, Teams  
3. **Core Work**: Tasks, Calendar  
4. **Collaboration**: Meetings, Chat  
5. **Support**: Notifications, FileStorage, AuditLog  

---

## 5. KEY ARCHITECTURE DECISIONS

- Eventual consistency via async handlers
- Strong consistency for critical validations
- MediatR for Commands / Queries / Events
- Pagination mandatory for all list APIs

---

## 6. FEATURE COUNT SUMMARY

| Module | Commands | Queries | Total |
|------|----------|---------|-------|
| Auth | 6 | 0 | 6 |
| Users | 3 | 2 | 5 |
| Organization | 5 | 2 | 7 |
| Teams | 6 | 1 | 7 |
| Tasks | 5 | 2 | 7 |
| Calendar | 5 | 2 | 7 |
| Meetings | 8 | 2 | 10 |
| Notifications | 5 | 1 | 6 |
| FileStorage | 3 | 2 | 5 |
| Chat | 7 | 1 | 8 |
| AuditLog | 1 | 3 | 4 |
| **TOTAL** | **54** | **18** | **72** |

---

## 7. NEXT STEPS

- Generate backend code using:
  - `ai_backend_autocoding_guide.md`
  - `ai_backend_prompt_templates.md`
- Implement theo từng phase
- Test cross-module sau mỗi phase
