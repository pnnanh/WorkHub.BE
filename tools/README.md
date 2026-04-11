# Database Migration Scripts

This directory contains scripts to manage Entity Framework Core migrations for the WorkHub backend.

## ?? Available Scripts

### 1. Apply All Migrations

Applies all pending migrations across all 11 modules to the database.

**Windows (PowerShell):**

```powershell
.\scripts\apply-all-migrations.ps1
```

**Linux/Mac (Bash):**

```bash
chmod +x scripts/apply-all-migrations.sh
./scripts/apply-all-migrations.sh
```

**What it does:**

- Applies migrations for all 11 modules in order:
  1. Auth
  2. Users
  3. Organization
  4. Teams
  5. Tasks
  6. Calendar
  7. Meetings
  8. Chat
  9. Notifications
  10. FileStorage
  11. AuditLog
- Shows progress for each module
- Displays summary with success/failure counts
- Exits with error code if any migration fails

---

### 2. Check Migration Status

Checks which migrations have been applied and which are pending.

**Windows (PowerShell):**

```powershell
.\scripts\check-migration-status.ps1
```

**What it does:**

- Lists all modules with their migration status
- Shows which migrations are:
  - ? Applied
  - ? Pending
  - ? Error
- Displays summary table
- Provides recommendations

**Example Output:**

```text
Module         Schema        Context              Status
------         ------        -------              ------
Auth           auth          AuthDbContext        APPLIED
Users          users         UsersDbContext       APPLIED
Organization   organization  OrganizationDbContext PENDING
...
```

---

### 3. Rollback All Migrations

**?? WARNING: This will DELETE ALL DATA from the database!**

Removes all migrations and reverts the database to initial state.

**Windows (PowerShell):**

```powershell
.\scripts\rollback-all-migrations.ps1
```

**What it does:**

- Prompts for confirmation (type "yes" to proceed)
- Rolls back migrations in reverse order
- Removes all schemas and tables
- Useful for development/testing environments only

**? DO NOT RUN IN PRODUCTION!**

---

## ?? Prerequisites

Before running these scripts, ensure you have:

1. **.NET 10 SDK installed**

   ```bash
   dotnet --version
   # Should show 10.x.x
   ```

2. **Entity Framework Core tools installed**

   ```bash
   dotnet tool install --global dotnet-ef
   # Or update existing:
   dotnet tool update --global dotnet-ef
   ```

3. **SQL Server accessible**
   - Update connection string in `src/WebApi/appsettings.json`
   - Ensure SQL Server is running
   - Database will be created if it doesn't exist

4. **Build the solution first**

   ```bash
   dotnet build
   ```

---

## ?? Configuration

### Connection String

Update the connection string in `src/WebApi/appsettings.json`:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=localhost;Database=WorkHub;Trusted_Connection=true;TrustServerCertificate=true"
  }
}
```

**For SQL Server Authentication:**

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=localhost;Database=WorkHub;User Id=sa;Password=YourPassword;TrustServerCertificate=true"
  }
}
```

**For Azure SQL:**

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=tcp:yourserver.database.windows.net,1433;Database=WorkHub;User Id=admin;Password=YourPassword;Encrypt=true"
  }
}
```

---

## ??? Database Schemas

After applying all migrations, your database will have these schemas:

| Schema | Tables | Description |
| -------- | -------- | ------------- |
| auth | 1 | Authentication & refresh tokens |
| users | 3 | Users, roles, user roles |
| organization | 2 | Organizations & members |
| teams | 2 | Teams & team members |
| tasks | 3 | Tasks, comments, checklist items |
| calendar | 2 | Calendar events & attendees |
| meetings | 4 | Meetings, attendees, agenda, action items |
| chat | 4 | Chat rooms, messages, members, reactions |
| notifications | 1 | User notifications |
| filestorage | 1 | File metadata |
| auditlog | 1 | Audit log entries |

**Total Tables:** 25  
**Total Schemas:** 11

---

## ?? Troubleshooting

### Error: "Build failed"

**Solution:**

```bash
# Build the solution first
dotnet build

# Then run migrations
.\scripts\apply-all-migrations.ps1
```

### Error: "Unable to connect to database"

**Solutions:**

1. Check SQL Server is running
2. Verify connection string in appsettings.json
3. Test connection:

   ```bash
   sqlcmd -S localhost -U sa -P YourPassword
   ```

### Error: "A migration has already been applied"

**Solution:**
This means migrations are already applied. Check status:

```powershell
.\scripts\check-migration-status.ps1
```

### Error: "Context not found"

**Solution:**
Ensure you've built the solution:

```bash
dotnet build
```

### Specific Module Failed

**Solution:**
Apply migrations manually for that module:

```bash
dotnet ef database update --project src/Modules/Auth/Auth.Infrastructure --startup-project src/WebApi --context AuthDbContext
```

---

## ?? Manual Migration Commands

If you need to run migrations manually for specific modules:

### Auth Module

```bash
dotnet ef database update --project src/Modules/Auth/Auth.Infrastructure --startup-project src/WebApi --context AuthDbContext
```

### Users Module

```bash
dotnet ef database update --project src/Modules/Users/Users.Infrastructure --startup-project src/WebApi --context UsersDbContext
```

### Organization Module

```bash
dotnet ef database update --project src/Modules/Organization/Organization.Infrastructure --startup-project src/WebApi --context OrganizationDbContext
```

### Teams Module

```bash
dotnet ef database update --project src/Modules/Teams/Teams.Infrastructure --startup-project src/WebApi --context TeamsDbContext
```

### Tasks Module

```bash
dotnet ef database update --project src/Modules/Tasks/Tasks.Infrastructure --startup-project src/WebApi --context TasksDbContext
```

### Calendar Module

```bash
dotnet ef database update --project src/Modules/Calendar/Calendar.Infrastructure --startup-project src/WebApi --context CalendarDbContext
```

### Meetings Module

```bash
dotnet ef database update --project src/Modules/Meetings/Meetings.Infrastructure --startup-project src/WebApi --context MeetingsDbContext
```

### Chat Module

```bash
dotnet ef database update --project src/Modules/Chat/Chat.Infrastructure --startup-project src/WebApi --context ChatDbContext
```

### Notifications Module

```bash
dotnet ef database update --project src/Modules/Notifications/Notifications.Infrastructure --startup-project src/WebApi --context NotificationsDbContext
```

### FileStorage Module

```bash
dotnet ef database update --project src/Modules/FileStorage/FileStorage.Infrastructure --startup-project src/WebApi --context FileStorageDbContext
```

### AuditLog Module

```bash
dotnet ef database update --project src/Modules/AuditLog/AuditLog.Infrastructure --startup-project src/WebApi --context AuditLogDbContext
```

---

## ?? Verify Migrations

After applying migrations, verify in SQL Server:

```sql
-- Check all schemas
SELECT DISTINCT TABLE_SCHEMA 
FROM INFORMATION_SCHEMA.TABLES 
WHERE TABLE_SCHEMA NOT IN ('dbo', 'sys')
ORDER BY TABLE_SCHEMA;

-- Check all tables
SELECT TABLE_SCHEMA, TABLE_NAME, TABLE_TYPE
FROM INFORMATION_SCHEMA.TABLES 
WHERE TABLE_SCHEMA NOT IN ('dbo', 'sys')
ORDER BY TABLE_SCHEMA, TABLE_NAME;

-- Count tables per schema
SELECT 
    TABLE_SCHEMA,
    COUNT(*) as TableCount
FROM INFORMATION_SCHEMA.TABLES 
WHERE TABLE_SCHEMA NOT IN ('dbo', 'sys')
GROUP BY TABLE_SCHEMA
ORDER BY TABLE_SCHEMA;
```

---

## ?? Quick Start

For first-time setup:

1. **Update connection string** in `appsettings.json`
2. **Build the solution:**

   ```bash
   dotnet build
   ```

3. **Apply all migrations:**

   ```powershell
   .\scripts\apply-all-migrations.ps1
   ```

4. **Verify:**

   ```powershell
   .\scripts\check-migration-status.ps1
   ```

5. **Run the application:**

   ```bash
   dotnet run --project src/WebApi
   ```

---

## ?? Additional Resources

- [EF Core Migrations Documentation](https://learn.microsoft.com/en-us/ef/core/managing-schemas/migrations/)
- [WorkHub Architecture Guide](../docs/architecture_decisions.md)
- [Backend Feature Analysis](../docs/backend-feature-analysis.md)

---

**Last Updated:** January 2026  
**Version:** 1.0.0  
**Author:** WorkHub Development Team
