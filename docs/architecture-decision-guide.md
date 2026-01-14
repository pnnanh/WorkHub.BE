# Architecture Decision Guide: Vertical Slice vs Layered

## Quick Decision Tree

```
Is this module...
??? Core business domain? (Tasks, Teams, Orgs)
?   ??? YES ? Vertical Slice ?
??? > 10 use cases expected?
?   ??? YES ? Vertical Slice ?
??? Complex business rules?
?   ??? YES ? Vertical Slice ?
??? Likely to become microservice?
?   ??? YES ? Vertical Slice ?
??? Simple CRUD/utility?
?   ??? YES ? Layered (acceptable) ??
??? Unclear complexity?
    ??? Start Vertical Slice (safer default) ?
```

---

## WorkHub Module Classifications

### ? Vertical Slice (Confirmed)

**Tasks**
- Complexity: High
- Use Cases: 15+
- Reason: Complex task lifecycle, assignments, comments, status transitions
- Microservice Potential: High

**Teams**
- Complexity: High
- Use Cases: 10+
- Reason: Membership management, role validation, team hierarchy
- Microservice Potential: High

**Organizations**
- Complexity: High
- Use Cases: 10+
- Reason: Multi-tenant core domain, member management
- Microservice Potential: High

**Meetings**
- Complexity: High
- Use Cases: 12+
- Reason: Complex scheduling, attendee management, integrations
- Microservice Potential: High

**Calendar**
- Complexity: High
- Use Cases: 10+
- Reason: Event management, recurrence rules, timezone handling
- Microservice Potential: Medium-High

**Users**
- Complexity: Medium-High
- Use Cases: 8+
- Reason: User profiles, authentication integration, activity tracking
- Microservice Potential: Medium

---

### ?? Layered (Acceptable - Can Start Simple)

**AuditLog**
- Complexity: Low
- Use Cases: 4
- Reason: Simple event recording, no business logic
- Microservice Potential: Low
- **Recommendation:** Layered OK, shared `AuditLogDto`

**Notifications**
- Complexity: Low
- Use Cases: 5
- Reason: Message routing, thin wrapper over messaging infrastructure
- Microservice Potential: Medium (for scaling, not domain complexity)
- **Recommendation:** Layered OK, can migrate later if needed

**FileStorage**
- Complexity: Low
- Use Cases: 6
- Reason: Simple CRUD over blob storage
- Microservice Potential: Low
- **Recommendation:** Layered OK

**Auth**
- Complexity: Medium
- Use Cases: 8
- Reason: Token management, session handling
- Microservice Potential: High (security isolation)
- **Recommendation:** Start Layered, migrate to Vertical Slice if adding complex features (MFA, OAuth, etc.)

**Chat**
- Complexity: Unknown (depends on features)
- Use Cases: 5-15 (depends on requirements)
- Reason: Can be simple (just messages) or complex (threads, reactions, typing indicators)
- Microservice Potential: Medium-High
- **Recommendation:** 
  - Simple chat ? Layered
  - Rich chat features ? Vertical Slice

---

## Migration Examples

### Example 1: AuditLog (Staying Layered)

**Current Structure (Good):**
```
AuditLog.Application/
??? Commands/
?   ??? LogAction/
?       ??? LogActionCommand.cs
?       ??? LogActionCommandHandler.cs
??? Queries/
?   ??? Common/
?       ??? AuditLogDto.cs         ? Shared
??? Queries/
    ??? SearchAuditLogs/
    ??? GetEntityAudit/
    ??? GetUserActivity/
```

**Could Simplify To (Acceptable):**
```
AuditLog.Application/
??? Commands/
?   ??? LogActionCommand.cs
??? Queries/
?   ??? SearchAuditLogsQuery.cs
?   ??? GetEntityAuditQuery.cs
?   ??? GetUserActivityQuery.cs
??? Handlers/
?   ??? LogActionCommandHandler.cs
?   ??? SearchAuditLogsQueryHandler.cs
?   ??? GetEntityAuditQueryHandler.cs
?   ??? GetUserActivityQueryHandler.cs
??? DTOs/
    ??? AuditLogDto.cs             ? Shared across all queries
```

**Reasoning:** 
- Simple module, shared DTOs
- No complex business logic
- Layered approach reduces folder depth
- Easy to maintain

---

### Example 2: Tasks (Staying Vertical Slice)

**Current Structure (Correct):**
```
Tasks.Application/
??? Commands/
?   ??? CreateTask/
?   ??? AssignTask/
?   ??? UpdateTask/
?   ??? CompleteTask/
?   ??? CancelTask/
?   ??? AddComment/
?   ??? ChangeTaskStatus/
??? Queries/
    ??? GetTaskDetails/
    ??? ListTasks/
    ??? GetTaskComments/
```

**Why Not Layered:**
- 10+ use cases
- Complex domain logic
- Feature-specific DTOs
- High microservice potential
- Multiple developers

---

### Example 3: Chat (Decision Needed)

**Option A: Simple Chat (Layered)**
```
Chat.Application/
??? Commands/
?   ??? SendMessageCommand.cs
?   ??? DeleteMessageCommand.cs
??? Queries/
?   ??? GetConversationQuery.cs
?   ??? GetMessagesQuery.cs
??? Handlers/
?   ??? ... (4 handlers)
??? DTOs/
    ??? MessageDto.cs
    ??? ConversationDto.cs
```

**Option B: Rich Chat (Vertical Slice)**
```
Chat.Application/
??? Commands/
?   ??? SendMessage/
?   ??? EditMessage/
?   ??? DeleteMessage/
?   ??? ReactToMessage/
?   ??? CreateThread/
?   ??? PinMessage/
?   ??? StartTyping/
??? Queries/
    ??? GetConversation/
    ??? GetMessages/
    ??? SearchMessages/
    ??? GetThreads/
```

**Decision:** Ask product owner about chat complexity

---

## Practical Guidelines

### When to Use Layered

? **DO use Layered when:**
- Module has < 10 use cases
- No complex business rules
- DTOs are truly shared across all features
- Unlikely to become microservice
- Single team maintains module
- Want simpler folder structure

? **DON'T use Layered when:**
- Module will grow beyond 10 use cases
- Complex domain logic exists
- Each feature has unique DTOs
- Microservice extraction is likely
- Multiple teams work on module

---

### When to Use Vertical Slice

? **DO use Vertical Slice when:**
- Module has 10+ use cases
- Rich domain logic
- Each feature has specific DTOs
- Microservice potential exists
- Multiple teams collaborate
- Core business domain

? **DON'T use Vertical Slice when:**
- Simple CRUD with shared DTOs
- Over-engineering for 3-5 use cases
- Team prefers simpler structure (for utilities)

---

## Refactoring Strategy

### From Layered ? Vertical Slice

**When:** Module grows beyond 10 use cases or adds complex logic

**Steps:**
1. Create feature folders under Commands/Queries
2. Move handlers into feature folders
3. Extract feature-specific DTOs from shared DTOs folder
4. Keep truly shared DTOs in Common/ folder (if needed)
5. Update references
6. Test thoroughly

**Example Script:**
```powershell
# Move handler into feature folder
Move-Item "Handlers/CreateEntityHandler.cs" "Commands/CreateEntity/"

# Extract feature-specific DTO
Move-Item "DTOs/CreateEntityResponseDto.cs" "Commands/CreateEntity/"
```

---

### From Vertical Slice ? Layered

**When:** Rarely needed, but possible if module complexity was overestimated

**Recommendation:** Usually not worth it. Vertical Slice doesn't hurt simple modules.

---

## Consistency Rules

### Within a Module

**MUST maintain consistency:**
- ? Never mix Vertical Slice and Layered in same module
- ? Choose one approach and stick to it
- ? Document choice in module README

### Across Modules

**Different approaches OK:**
- ? Tasks uses Vertical Slice
- ? AuditLog uses Layered
- ? Each module can choose based on its needs

---

## AI Agent Behavior

### Default Decision Process

```
1. Check existing module structure
   ??? Structure exists ? Match existing pattern
   ??? New module ? Assess complexity

2. Assess complexity (if new)
   ??? Complex indicators present ? Vertical Slice
   ??? Simple indicators present ? Layered
   ??? Unclear ? Ask user or default to Vertical Slice

3. Generate code with chosen pattern

4. Document decision in comments
```

### Override Commands

User can force architecture choice:

```
"Use Vertical Slice architecture for AuditLog module"
? AI uses Vertical Slice even if Layered would be acceptable

"Use Layered architecture for Chat module"
? AI uses Layered even if Vertical Slice might be better
```

---

## Summary Table

| Module | Use Cases | Complexity | Recommendation | Reason |
|--------|-----------|------------|----------------|--------|
| Tasks | 15+ | High | Vertical Slice | Complex domain, scaling needs |
| Teams | 10+ | High | Vertical Slice | Complex domain, scaling needs |
| Organizations | 10+ | High | Vertical Slice | Core domain, multi-tenant |
| Meetings | 12+ | High | Vertical Slice | Complex scheduling logic |
| Calendar | 10+ | High | Vertical Slice | Event management complexity |
| Users | 8+ | Medium | Vertical Slice | User management complexity |
| Auth | 8 | Medium | Layered ? VS | Start simple, migrate if adding MFA/OAuth |
| AuditLog | 4 | Low | Layered | Simple logging, shared DTOs |
| Notifications | 5 | Low | Layered | Message routing, can migrate later |
| FileStorage | 6 | Low | Layered | Simple CRUD over storage |
| Chat | 5-15 | ? | Depends | Simple ? Layered, Rich ? VS |

---

## Final Recommendation

**Default to Vertical Slice unless you're certain the module will stay simple.**

Why?
- Easier to delete code than refactor structure
- Vertical Slice doesn't hurt simple modules
- Future-proof for growth
- Better for microservices migration

**Exception:** Infrastructure/utility modules (AuditLog, Notifications, FileStorage) can use Layered for simplicity.

---

**Document Version:** 1.0  
**Last Updated:** 2024  
**Maintained By:** Architecture Team
