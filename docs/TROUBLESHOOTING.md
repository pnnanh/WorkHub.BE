# Troubleshooting Guide

This guide helps you diagnose and resolve common issues encountered during development and deployment of the WorkHub Backend.

---

## ?? Table of Contents

1. [Build & Compilation Issues](#build--compilation-issues)
2. [Database Issues](#database-issues)
3. [Authentication Issues](#authentication-issues)
4. [API Issues](#api-issues)
5. [Background Services Issues](#background-services-issues)
6. [Caching Issues](#caching-issues)
7. [Performance Issues](#performance-issues)
8. [Logging & Debugging](#logging--debugging)

---

## ?? Build & Compilation Issues

### Issue: "The type or namespace name could not be found"

**Symptoms:**
```
error CS0246: The type or namespace name 'XXX' could not be found
```

**Solutions:**
1. Restore NuGet packages:
   ```bash
   dotnet restore
   ```

2. Check project references in `.csproj` file

3. Verify the correct namespace is imported:
   ```csharp
   using Tasks.Domain.Aggregates;
   ```

4. Clean and rebuild:
   ```bash
   dotnet clean
   dotnet build
   ```

---

### Issue: "Ambiguous reference" between types

**Symptoms:**
```
error CS0104: 'TaskStatus' is an ambiguous reference between 'SharedKernel.Domain.Enums.TaskStatus' and 'System.Threading.Tasks.TaskStatus'
```

**Solution:**
Use a type alias at the top of the file:
```csharp
using TaskStatusEnum = SharedKernel.Domain.Enums.TaskStatus;
```

---

### Issue: Package version conflicts

**Symptoms:**
```
error NU1107: Version conflict detected for Microsoft.Extensions.DependencyInjection
```

**Solution:**
1. Check `Directory.Build.props` for centralized package versions
2. Use explicit version in the project file:
   ```xml
   <PackageReference Include="PackageName" Version="X.Y.Z" />
   ```

---

## ??? Database Issues

### Issue: "Login failed for user"

**Symptoms:**
```
SqlException: Login failed for user 'XXX'
```

**Solutions:**
1. Verify connection string in `appsettings.json`:
   ```json
   {
     "ConnectionStrings": {
       "DefaultConnection": "Server=.;Database=WorkHub;Trusted_Connection=True;TrustServerCertificate=True"
     }
   }
   ```

2. Check SQL Server is running:
   ```powershell
   Get-Service MSSQLSERVER
   ```

3. For LocalDB:
   ```bash
   sqllocaldb info MSSQLLocalDB
   sqllocaldb start MSSQLLocalDB
   ```

---

### Issue: "Cannot open database" or database doesn't exist

**Symptoms:**
```
SqlException: Cannot open database "WorkHub" requested by the login
```

**Solution:**
Apply migrations:
```bash
# Apply all module migrations
dotnet ef database update --project src/Modules/Auth/Auth.Infrastructure --startup-project src/WebApi
dotnet ef database update --project src/Modules/Users/Users.Infrastructure --startup-project src/WebApi
# ... repeat for all modules
```

---

### Issue: Migrations fail with "There is already an object named"

**Symptoms:**
```
SqlException: There is already an object named 'Tasks' in the database
```

**Solutions:**
1. Check if you're applying migrations to the correct database
2. Reset migrations (development only):
   ```bash
   dotnet ef database drop --project src/WebApi
   dotnet ef database update --project src/Modules/Tasks/Tasks.Infrastructure --startup-project src/WebApi
   ```

3. Check schema names - each module uses its own schema:
   - Tasks: `tasks.Tasks`
   - Users: `users.Users`
   - etc.

---

### Issue: "Timeout expired" on database operations

**Solutions:**
1. Increase command timeout in connection string:
   ```
   Server=.;Database=WorkHub;Command Timeout=120;...
   ```

2. Check for blocking queries:
   ```sql
   SELECT * FROM sys.dm_exec_requests WHERE blocking_session_id > 0;
   ```

3. Add indexes (see `scripts/database/01_create_indexes.sql`)

---

## ?? Authentication Issues

### Issue: "401 Unauthorized" on all requests

**Possible Causes & Solutions:**

1. **Missing or invalid token:**
   ```http
   Authorization: Bearer eyJhbGciOiJIUzI1NiIs...
   ```

2. **Token expired:**
   - Check `exp` claim in token
   - Use refresh token to get new access token

3. **JWT configuration mismatch:**
   Verify `appsettings.json`:
   ```json
   {
     "Jwt": {
       "SecretKey": "must-be-at-least-32-characters-long",
       "Issuer": "WorkHub",
       "Audience": "WorkHub.Users"
     }
   }
   ```

4. **Clock skew:**
   - Check server time is synchronized
   - `ClockSkew = TimeSpan.Zero` in configuration

---

### Issue: "403 Forbidden" despite valid token

**Possible Causes & Solutions:**

1. **Missing required permission:**
   Check endpoint permission requirement:
   ```csharp
   [Authorize(Policy = Permissions.TaskCreate)]
   ```

2. **User role doesn't have permission:**
   Verify user's role and assigned permissions

3. **Token doesn't contain required claims:**
   Check JWT payload for role/permission claims

---

### Issue: Refresh token not working

**Checklist:**
1. Token hasn't expired (7 days default)
2. Token hasn't been revoked
3. Token exists in database
4. Token hasn't been used (one-time use policy)

**Debug query:**
```sql
SELECT * FROM auth.RefreshTokens 
WHERE UserId = 'your-user-id'
ORDER BY CreatedAt DESC;
```

---

## ?? API Issues

### Issue: "The request could not be matched to a route"

**Solutions:**
1. Verify route exists in controller:
   ```csharp
   [Route("api/v1/tasks")]
   ```

2. Check HTTP method matches:
   ```csharp
   [HttpPost]  // Not [HttpGet]
   ```

3. Check route parameters:
   ```csharp
   [HttpGet("{id:guid}")]  // Requires GUID format
   ```

---

### Issue: Model binding fails / validation errors

**Symptoms:**
```json
{
  "title": "Validation Error",
  "detail": "Title is required; Priority must be a valid value"
}
```

**Solutions:**
1. Check request content-type: `Content-Type: application/json`
2. Verify JSON property names match (case-sensitive by default)
3. Check FluentValidation rules in `*Validator.cs`

---

### Issue: "415 Unsupported Media Type"

**Solution:**
Add correct Content-Type header:
```http
Content-Type: application/json
```

---

### Issue: CORS errors in browser

**Symptoms:**
```
Access to XMLHttpRequest has been blocked by CORS policy
```

**Solutions:**
1. Check CORS configuration in `Program.cs`
2. For development, verify origin is allowed:
   ```csharp
   policy.WithOrigins("http://localhost:3000")
   ```

3. Check credentials:
   ```csharp
   policy.AllowCredentials()
   ```

---

## ?? Background Services Issues

### Issue: Outbox messages not being processed

**Diagnostic Steps:**

1. **Check OutboxWorker is running:**
   ```bash
   dotnet run --project src/WorkHub.OutboxWorker
   ```

2. **Check for unprocessed messages:**
   ```sql
   SELECT TOP 10 * FROM outbox.OutboxMessages 
   WHERE ProcessedOnUtc IS NULL
   ORDER BY OccurredOnUtc DESC;
   ```

3. **Check for poison messages (exceeded retries):**
   ```sql
   SELECT * FROM outbox.OutboxMessages 
   WHERE RetryCount >= 5 AND ProcessedOnUtc IS NULL;
   ```

4. **Check error messages:**
   ```sql
   SELECT MessageId, Error, RetryCount 
   FROM outbox.OutboxMessages 
   WHERE Error IS NOT NULL;
   ```

---

### Issue: Events being processed multiple times

**Cause:** Idempotency not working

**Solutions:**
1. Verify handler implements idempotency check:
   ```csharp
   if (await _idempotency.HasProcessedAsync(messageId, handlerType, ct))
       return;
   ```

2. Check ProcessedMessages table:
   ```sql
   SELECT * FROM outbox.ProcessedMessages 
   WHERE MessageId = 'your-message-id';
   ```

---

### Issue: Reminders not being sent

**Diagnostic Steps:**

1. Check ReminderBackgroundService is running
2. Verify tasks have ReminderAt set:
   ```sql
   SELECT Id, Title, ReminderAt 
   FROM tasks.Tasks 
   WHERE ReminderAt IS NOT NULL AND ReminderAt <= GETUTCDATE();
   ```

3. Check logs for reminder processing

---

## ?? Caching Issues

### Issue: Redis connection fails

**Symptoms:**
```
RedisConnectionException: It was not possible to connect to the redis server(s)
```

**Solutions:**

1. **Check Redis is running:**
   ```bash
   redis-cli ping
   # Should return: PONG
   ```

2. **Start Redis (Windows):**
   ```bash
   redis-server
   ```

3. **Verify connection string:**
   ```json
   {
     "Redis": {
       "ConnectionString": "localhost:6379"
     }
   }
   ```

4. **Check firewall isn't blocking port 6379**

---

### Issue: Stale data being returned

**Cause:** Cache not invalidated after update

**Solutions:**
1. Verify cache invalidation is called:
   ```csharp
   await _cacheInvalidationService.InvalidateTaskAsync(taskId, ct);
   ```

2. Check cache key pattern matches:
   ```csharp
   public static string Task(Guid id) => $"task:{id}";
   ```

3. Manually clear cache:
   ```bash
   redis-cli FLUSHDB
   ```

---

## ?? Performance Issues

### Issue: Slow API responses

**Diagnostic Steps:**

1. **Enable detailed logging:**
   ```json
   {
     "Serilog": {
       "MinimumLevel": {
         "Default": "Debug"
       }
     }
   }
   ```

2. **Check for N+1 queries:**
   Look for multiple similar queries in logs

3. **Analyze slow queries:**
   ```sql
   SELECT TOP 10
       qs.total_elapsed_time / qs.execution_count AS avg_elapsed_time,
       SUBSTRING(qt.text, 1, 100) AS query_text
   FROM sys.dm_exec_query_stats qs
   CROSS APPLY sys.dm_exec_sql_text(qs.sql_handle) qt
   ORDER BY avg_elapsed_time DESC;
   ```

4. **Check missing indexes:**
   ```sql
   SELECT * FROM sys.dm_db_missing_index_details
   WHERE database_id = DB_ID();
   ```

---

### Issue: High memory usage

**Solutions:**
1. Check for memory leaks (disposable objects not disposed)
2. Enable garbage collection logging
3. Use memory profiler
4. Review caching policies (items may be cached indefinitely)

---

## ?? Logging & Debugging

### Enable detailed logging

```json
{
  "Serilog": {
    "MinimumLevel": {
      "Default": "Debug",
      "Override": {
        "Microsoft.EntityFrameworkCore.Database.Command": "Information",
        "Microsoft.AspNetCore": "Warning"
      }
    }
  }
}
```

### View EF Core SQL queries

```json
{
  "Serilog": {
    "MinimumLevel": {
      "Override": {
        "Microsoft.EntityFrameworkCore.Database.Command": "Information"
      }
    }
  }
}
```

### Check correlation ID for request tracing

All logs include `CorrelationId` for tracing requests across services:
```
[Information] CorrelationId: abc-123 | Processing CreateTaskCommand
```

### Useful log queries (if using Seq or similar)

```
# Find all errors for a correlation ID
CorrelationId = "abc-123" and @Level = "Error"

# Find slow requests (>1s)
Elapsed > 1000

# Find all failed outbox messages
SourceContext = "OutboxProcessor" and @Level = "Error"
```

---

## ?? Getting Help

If you can't resolve an issue:

1. **Check existing documentation:**
   - [Architecture Overview](./ARCHITECTURE_OVERVIEW.md)
   - [Development Guidelines](./DEVELOPMENT_GUIDELINES.md)

2. **Search codebase for similar patterns**

3. **Check GitHub issues**

4. **Contact the team** with:
   - Error message/stack trace
   - Steps to reproduce
   - Environment details
   - Relevant logs (with correlation ID)

---

*Last Updated: 2025*
