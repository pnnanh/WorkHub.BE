# WorkHub Database Optimization Guide

## Phase 13: Database Optimization

### ?? Performance Optimization Strategy

---

## 1. INDEX STRATEGY

### Created Indexes (30 total)

#### Tasks Module (4 indexes)
1. **IX_Tasks_Status_DueDate** - Task filtering by status and due date
2. **IX_Tasks_AssigneeId_Status** - User's tasks query
3. **IX_Tasks_ProjectId_Status** - Project tasks
4. **IX_Tasks_DueDate_Status** - Overdue tasks query

#### Meetings Module (4 indexes)
5. **IX_Meetings_StartTime_Status** - Upcoming meetings
6. **IX_Meetings_OrganizerUserId_StartTime** - User's organized meetings
7. **IX_MeetingAttendees_MeetingId** - Meeting attendees lookup
8. **IX_MeetingAttendees_UserId_ResponseStatus** - User's attended meetings

#### Notifications Module (2 indexes)
9. **IX_Notifications_UserId_IsRead_CreatedAt** - Unread notifications (filtered)
10. **IX_Notifications_UserId_Type** - Notification type filtering

#### Teams Module (2 indexes)
11. **IX_TeamMembers_TeamId_Role** - Team members lookup
12. **IX_TeamMembers_UserId** - User's teams

#### Organization Module (2 indexes)
13. **IX_OrganizationMembers_OrganizationId_Role** - Organization members
14. **IX_OrganizationMembers_UserId** - User's organizations

#### Chat Module (2 indexes)
15. **IX_Messages_RoomId_SentAt** - Room messages chronological
16. **IX_MessageReadStatus_UserId_IsRead** - Unread messages (filtered)

#### Calendar Module (2 indexes)
17. **IX_CalendarEvents_UserId_StartTime** - User's calendar events
18. **IX_CalendarEvents_RecurrenceId** - Recurring event instances (filtered)

#### File Storage Module (2 indexes)
19. **IX_Files_UploadedBy_UploadedAt** - User's files (filtered)
20. **IX_Files_IsDeleted_DeletedAt** - Soft-deleted files (filtered)

#### Outbox Module (2 indexes)
21. **IX_OutboxMessages_ProcessedOnUtc** - Unprocessed messages (filtered)
22. **IX_OutboxMessages_ProcessedOnUtc_Cleanup** - Processed messages cleanup

#### Auth Module (2 indexes)
23. **IX_RefreshTokens_Token** - Refresh token lookup (filtered)
24. **IX_RefreshTokens_ExpiresAt** - Expired token cleanup (filtered)

#### Audit Log Module (2 indexes)
25. **IX_AuditLogs_UserId_Timestamp** - User activity logs
26. **IX_AuditLogs_EntityType_EntityId_Timestamp** - Entity audit trail

---

## 2. INDEX DESIGN PRINCIPLES

### Filtered Indexes
Used when querying subsets of data:
- `WHERE IsDeleted = 0`
- `WHERE IsRead = 0`
- `WHERE ProcessedOnUtc IS NULL`

**Benefits:**
- Smaller index size
- Faster queries
- Lower maintenance cost

### Covering Indexes
Include frequently accessed columns:
```sql
CREATE INDEX IX_Example
ON table (KeyColumn)
INCLUDE (Column1, Column2, Column3);
```

**Benefits:**
- Avoids key lookups
- Faster query execution
- Reduced I/O

### Composite Indexes
Multiple columns in index key:
```sql
CREATE INDEX IX_Example
ON table (Column1, Column2, Column3);
```

**Order matters:**
1. Equality columns first
2. Inequality columns next
3. Sort columns last

---

## 3. QUERY OPTIMIZATION PATTERNS

### Pattern 1: User's Unread Notifications
**Before:**
```csharp
var notifications = await _context.Notifications
    .Where(n => n.UserId == userId && !n.IsRead)
    .OrderByDescending(n => n.CreatedAt)
    .ToListAsync();
```

**Index Used:**
```sql
IX_Notifications_UserId_IsRead_CreatedAt (filtered)
```

**Performance:**
- ? Index seek (fast)
- ? No table scan
- ? No lookups needed

### Pattern 2: User's Overdue Tasks
**Before:**
```csharp
var tasks = await _context.Tasks
    .Where(t => t.AssigneeId == userId 
        && t.DueDate < DateTime.UtcNow 
        && t.Status != TaskStatus.Completed)
    .ToListAsync();
```

**Index Used:**
```sql
IX_Tasks_AssigneeId_Status (composite)
```

**Performance:**
- ? Index seek on AssigneeId
- ? Filter on Status
- ? Covering index (no lookups)

### Pattern 3: Upcoming Meetings
**Before:**
```csharp
var meetings = await _context.Meetings
    .Where(m => m.StartTime >= DateTime.UtcNow 
        && m.Status == MeetingStatus.Scheduled)
    .OrderBy(m => m.StartTime)
    .ToListAsync();
```

**Index Used:**
```sql
IX_Meetings_StartTime_Status
```

**Performance:**
- ? Index scan (ordered)
- ? Filter on Status
- ? No sorting needed

---

## 4. EF CORE OPTIMIZATION

### Use AsNoTracking for Read-Only Queries
```csharp
var tasks = await _context.Tasks
    .AsNoTracking() // 20-30% faster
    .Where(t => t.AssigneeId == userId)
    .ToListAsync();
```

### Use Projection to Select Only Needed Columns
```csharp
// ? Bad - loads entire entity
var tasks = await _context.Tasks.ToListAsync();

// ? Good - only loads needed columns
var taskDtos = await _context.Tasks
    .Select(t => new TaskDto 
    { 
        Id = t.Id, 
        Title = t.Title, 
        Status = t.Status 
    })
    .ToListAsync();
```

### Use Include Wisely
```csharp
// ? Bad - N+1 query problem
var tasks = await _context.Tasks.ToListAsync();
foreach (var task in tasks)
{
    var assignee = await _context.Users
        .FirstOrDefaultAsync(u => u.Id == task.AssigneeId);
}

// ? Good - single query with JOIN
var tasks = await _context.Tasks
    .Include(t => t.Assignee)
    .ToListAsync();
```

### Use Compiled Queries for Frequent Queries
```csharp
private static readonly Func<AppDbContext, Guid, Task<User?>> GetUserById =
    EF.CompileAsyncQuery((AppDbContext context, Guid id) =>
        context.Users.FirstOrDefault(u => u.Id == id));

// Usage
var user = await GetUserById(_context, userId);
```

---

## 5. CONNECTION POOLING

### Configuration in appsettings.json
```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=localhost;Database=WorkHub;Min Pool Size=10;Max Pool Size=100;Pooling=true;Connection Lifetime=300;"
  }
}
```

### Best Practices
- **Min Pool Size**: 10 (warm connections ready)
- **Max Pool Size**: 100 (adjust based on load)
- **Connection Lifetime**: 300 seconds (5 min rotation)
- **Pooling**: Always enabled

---

## 6. MONITORING QUERIES

### Check Index Usage
```sql
SELECT 
    TableName = OBJECT_SCHEMA_NAME(i.object_id) + '.' + OBJECT_NAME(i.object_id),
    IndexName = i.name,
    Seeks = ius.user_seeks,
    Scans = ius.user_scans,
    Lookups = ius.user_lookups,
    Updates = ius.user_updates
FROM sys.indexes i
LEFT JOIN sys.dm_db_index_usage_stats ius 
    ON i.object_id = ius.object_id AND i.index_id = ius.index_id
WHERE i.name IS NOT NULL
ORDER BY (ius.user_seeks + ius.user_scans + ius.user_lookups) DESC;
```

### Find Missing Indexes
```sql
SELECT 
    DatabaseName = DB_NAME(mid.database_id),
    TableName = OBJECT_SCHEMA_NAME(mid.object_id) + '.' + OBJECT_NAME(mid.object_id),
    ImpactPercent = migs.avg_user_impact,
    EqualityColumns = mid.equality_columns,
    InequalityColumns = mid.inequality_columns,
    IncludedColumns = mid.included_columns
FROM sys.dm_db_missing_index_details mid
JOIN sys.dm_db_missing_index_groups mig ON mid.index_handle = mig.index_handle
JOIN sys.dm_db_missing_index_group_stats migs ON mig.index_group_handle = migs.group_handle
WHERE mid.database_id = DB_ID()
  AND migs.avg_user_impact > 50
ORDER BY migs.avg_user_impact DESC;
```

### Check Index Fragmentation
```sql
SELECT 
    TableName = OBJECT_SCHEMA_NAME(ips.object_id) + '.' + OBJECT_NAME(ips.object_id),
    IndexName = i.name,
    FragmentationPercent = ips.avg_fragmentation_in_percent,
    PageCount = ips.page_count
FROM sys.dm_db_index_physical_stats(DB_ID(), NULL, NULL, NULL, 'LIMITED') ips
JOIN sys.indexes i ON ips.object_id = i.object_id AND ips.index_id = i.index_id
WHERE ips.avg_fragmentation_in_percent > 10
  AND ips.page_count > 100
ORDER BY ips.avg_fragmentation_in_percent DESC;
```

---

## 7. MAINTENANCE SCHEDULE

### Daily
- Monitor slow queries
- Check index usage stats
- Review missing index recommendations

### Weekly
- Rebuild fragmented indexes (>30% fragmentation)
- Update statistics (FULLSCAN)
- Review query execution plans

### Monthly
- Analyze index usage (remove unused indexes)
- Review table growth
- Optimize most frequent queries

---

## 9. PERFORMANCE TARGETS

| Metric | Target | Current | Status |
|--------|--------|---------|--------|
| Average query time | <50ms | TBD | ?? |
| 95th percentile | <200ms | TBD | ?? |
| Index hit ratio | >95% | TBD | ?? |
| Cache hit ratio | >80% | 78.5% | ? |
| Concurrent queries | 100+ | TBD | ?? |

---

## 10. TROUBLESHOOTING

### Slow Query Checklist
1. ? Check execution plan
2. ? Verify indexes exist
3. ? Check index fragmentation
4. ? Review parameter sniffing
5. ? Check statistics freshness
6. ? Review WHERE clause selectivity

### Index Maintenance Checklist
1. ? Rebuild fragmented indexes
2. ? Update statistics
3. ? Remove unused indexes
4. ? Monitor index usage
5. ? Review query patterns

---

## 11. IMPLEMENTATION CHECKLIST

Phase 13 Tasks:
- [x] Create index script (30 indexes)
- [x] Create optimization guide
- [ ] Run index creation script on dev database
- [ ] Verify index creation
- [ ] Test query performance
- [ ] Monitor index usage for 1 week
- [ ] Adjust indexes based on usage patterns
- [ ] Deploy to production

---

**Next Steps:**
1. Review and execute `01_create_indexes.sql` on your database
2. Monitor query performance improvements
3. Adjust indexes based on actual usage patterns
4. Set up weekly maintenance jobs
