# Architecture Quick Reference

## ?? Decision in 30 Seconds

### Use **Vertical Slice** if ANY of these:
- [ ] Core business domain
- [ ] 10+ use cases
- [ ] Complex business rules
- [ ] Will become microservice
- [ ] Feature-specific DTOs

### Use **Layered** if ALL of these:
- [ ] < 10 use cases
- [ ] Simple CRUD
- [ ] Shared DTOs
- [ ] Utility module
- [ ] Won't scale independently

### When in doubt ? **Vertical Slice** (safer default)

---

## ?? Structure Templates

### Vertical Slice
```
Module.Application/
??? Commands/
?   ??? CreateEntity/
?       ??? CreateEntityCommand.cs
?       ??? CreateEntityCommandHandler.cs
?       ??? CreateEntityCommandValidator.cs
?       ??? CreateEntityDto.cs (optional)
??? Queries/
    ??? GetEntity/
        ??? GetEntityQuery.cs
        ??? GetEntityQueryHandler.cs
        ??? EntityDto.cs
```

### Layered
```
Module.Application/
??? Commands/
?   ??? CreateEntityCommand.cs
?   ??? UpdateEntityCommand.cs
??? Queries/
?   ??? GetEntityQuery.cs
?   ??? ListEntitiesQuery.cs
??? Handlers/
?   ??? CreateEntityCommandHandler.cs
?   ??? GetEntityQueryHandler.cs
??? DTOs/
    ??? EntityDto.cs
```

---

## ?? WorkHub Module Map

| Module | Architecture | Reason |
|--------|--------------|--------|
| Tasks | Vertical Slice | Complex, 15+ use cases |
| Teams | Vertical Slice | Complex, 10+ use cases |
| Organizations | Vertical Slice | Core domain |
| Meetings | Vertical Slice | Complex scheduling |
| Calendar | Vertical Slice | Event management |
| Users | Vertical Slice | User management |
| AuditLog | Layered | Simple logging |
| Notifications | Layered | Message routing |
| FileStorage | Layered | Simple CRUD |
| Auth | Layered* | *Can migrate to VS if adding MFA/OAuth |
| Chat | TBD | Depends on requirements |

---

## ?? For AI Agents

**Default Prompt:**
```
Use AI_BACKEND_AUTO_CODING_GUIDE.md
Module: <MODULE>
Use Case: <USE_CASE>
```

**AI will:**
1. Check existing module structure
2. Match existing pattern OR assess complexity
3. Generate code accordingly

**Override:**
```
Use Vertical Slice for <MODULE>
```
or
```
Use Layered for <MODULE>
```

---

## ?? Key Rules

1. **Never mix** architectures in same module
2. **Match existing** pattern if module exists
3. **Document** choice in comments
4. **Default to Vertical Slice** when unsure
5. **Layered is OK** for utilities (AuditLog, Notifications, FileStorage)

---

## ?? Migration

**Layered ? Vertical Slice:** When module grows complex

**Vertical Slice ? Layered:** Rarely needed

**Cost:** Medium (but worth it for scalability)

---

**See:** `docs/architecture-decision-guide.md` for detailed guidance
