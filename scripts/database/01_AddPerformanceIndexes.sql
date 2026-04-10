-- ============================================
-- Performance Indexes Migration
-- Priority: P0 - CRITICAL
-- Estimated Impact: 5-10x faster queries
-- Created: 26/01/2025
-- Updated: 07/02/2025 - Fixed column names to match EF schema
-- Compatible: SQL Server Standard/Express/Enterprise
-- ============================================

USE WorkHub;
GO

-- ============================================
-- TASKS MODULE INDEXES
-- ============================================

-- Index for filtering by assignee and status (most common query)
IF NOT EXISTS (
        SELECT 1
        FROM sys.indexes
        WHERE object_id = OBJECT_ID('tasks.Tasks')
            AND name = 'IX_Tasks_AssigneeId_Status'
)
AND NOT EXISTS (
        SELECT 1
        FROM sys.stats
        WHERE object_id = OBJECT_ID('tasks.Tasks')
            AND name = 'IX_Tasks_AssigneeId_Status'
)
BEGIN
    CREATE NONCLUSTERED INDEX IX_Tasks_AssigneeId_Status
    ON tasks.Tasks(AssigneeId, Status)
    INCLUDE (Title, DueDate, Priority, CreatedAt)
    WITH (FILLFACTOR = 90);
    
    PRINT 'Created index: IX_Tasks_AssigneeId_Status';
END
GO

-- Index for organization queries with sorting
IF NOT EXISTS (
        SELECT 1
        FROM sys.indexes
        WHERE object_id = OBJECT_ID('tasks.Tasks')
            AND name = 'IX_Tasks_OrganizationId_CreatedAt'
)
AND NOT EXISTS (
        SELECT 1
        FROM sys.stats
        WHERE object_id = OBJECT_ID('tasks.Tasks')
            AND name = 'IX_Tasks_OrganizationId_CreatedAt'
)
BEGIN
    CREATE NONCLUSTERED INDEX IX_Tasks_OrganizationId_CreatedAt
    ON tasks.Tasks(OrganizationId, CreatedAt DESC)
    INCLUDE (Title, Status, Priority, AssigneeId)
    WITH (FILLFACTOR = 90);
    
    PRINT 'Created index: IX_Tasks_OrganizationId_CreatedAt';
END
GO

-- Index for team tasks
IF NOT EXISTS (
        SELECT 1
        FROM sys.indexes
        WHERE object_id = OBJECT_ID('tasks.Tasks')
            AND name = 'IX_Tasks_TeamId_Status'
)
AND NOT EXISTS (
        SELECT 1
        FROM sys.stats
        WHERE object_id = OBJECT_ID('tasks.Tasks')
            AND name = 'IX_Tasks_TeamId_Status'
)
BEGIN
    CREATE NONCLUSTERED INDEX IX_Tasks_TeamId_Status
    ON tasks.Tasks(TeamId, Status)
    INCLUDE (Title, DueDate, Priority, AssigneeId)
    WHERE TeamId IS NOT NULL
    WITH (FILLFACTOR = 90);
    
    PRINT 'Created index: IX_Tasks_TeamId_Status';
END
GO

-- Index for due date queries (overdue tasks)
-- Note: Removed filtered index due to Status conversion; using regular index
IF NOT EXISTS (
        SELECT 1
        FROM sys.indexes
        WHERE object_id = OBJECT_ID('tasks.Tasks')
            AND name = 'IX_Tasks_DueDate_Status'
)
AND NOT EXISTS (
        SELECT 1
        FROM sys.stats
        WHERE object_id = OBJECT_ID('tasks.Tasks')
            AND name = 'IX_Tasks_DueDate_Status'
)
BEGIN
    CREATE NONCLUSTERED INDEX IX_Tasks_DueDate_Status
    ON tasks.Tasks(DueDate, Status)
    INCLUDE (Title, AssigneeId, OrganizationId)
    WITH (FILLFACTOR = 90);
    
    PRINT 'Created index: IX_Tasks_DueDate_Status';
END
GO

-- ============================================
-- NOTIFICATIONS MODULE INDEXES
-- ============================================

-- Index for user notifications (most critical)
IF NOT EXISTS (
        SELECT 1
        FROM sys.indexes
        WHERE object_id = OBJECT_ID('notifications.Notifications')
            AND name = 'IX_Notifications_UserId_IsRead_CreatedAt'
)
AND NOT EXISTS (
        SELECT 1
        FROM sys.stats
        WHERE object_id = OBJECT_ID('notifications.Notifications')
            AND name = 'IX_Notifications_UserId_IsRead_CreatedAt'
)
BEGIN
    CREATE NONCLUSTERED INDEX IX_Notifications_UserId_IsRead_CreatedAt
    ON notifications.Notifications(UserId, IsRead, CreatedAt DESC)
    INCLUDE (Type, Title, Message)
    WITH (FILLFACTOR = 80);
    
    PRINT 'Created index: IX_Notifications_UserId_IsRead_CreatedAt';
END
GO

-- Index for unread count queries
IF NOT EXISTS (
        SELECT 1
        FROM sys.indexes
        WHERE object_id = OBJECT_ID('notifications.Notifications')
            AND name = 'IX_Notifications_UserId_IsRead'
)
AND NOT EXISTS (
        SELECT 1
        FROM sys.stats
        WHERE object_id = OBJECT_ID('notifications.Notifications')
            AND name = 'IX_Notifications_UserId_IsRead'
)
BEGIN
    CREATE NONCLUSTERED INDEX IX_Notifications_UserId_IsRead
    ON notifications.Notifications(UserId, IsRead)
    WHERE IsRead = 0
    WITH (FILLFACTOR = 80);
    
    PRINT 'Created index: IX_Notifications_UserId_IsRead';
END
GO

-- ============================================
-- CHAT MODULE INDEXES
-- ============================================

-- Index for room messages with ordering (using ChatRoomId instead of RoomId)
IF NOT EXISTS (
        SELECT 1
        FROM sys.indexes
        WHERE object_id = OBJECT_ID('chat.Messages')
            AND name = 'IX_ChatMessages_ChatRoomId_CreatedAt'
)
AND NOT EXISTS (
        SELECT 1
        FROM sys.stats
        WHERE object_id = OBJECT_ID('chat.Messages')
            AND name = 'IX_ChatMessages_ChatRoomId_CreatedAt'
)
BEGIN
    CREATE NONCLUSTERED INDEX IX_ChatMessages_ChatRoomId_CreatedAt
    ON chat.Messages(ChatRoomId, CreatedAt DESC)
    INCLUDE (SenderId, Content)
    WITH (FILLFACTOR = 85);
    
    PRINT 'Created index: IX_ChatMessages_ChatRoomId_CreatedAt';
END
GO

-- Index for user's chat rooms (using ChatRoomId_FK)
IF NOT EXISTS (
        SELECT 1
        FROM sys.indexes
        WHERE object_id = OBJECT_ID('chat.RoomMembers')
            AND name = 'IX_RoomMembers_UserId'
)
AND NOT EXISTS (
        SELECT 1
        FROM sys.stats
        WHERE object_id = OBJECT_ID('chat.RoomMembers')
            AND name = 'IX_RoomMembers_UserId'
)
BEGIN
    CREATE NONCLUSTERED INDEX IX_RoomMembers_UserId
    ON chat.RoomMembers(UserId)
    INCLUDE (JoinedAt, Role)
    WITH (FILLFACTOR = 90);
    
    PRINT 'Created index: IX_RoomMembers_UserId';
END
GO

-- ============================================
-- MEETINGS MODULE INDEXES
-- ============================================

-- Index for upcoming meetings (removed filter due to Status conversion)
IF NOT EXISTS (
        SELECT 1
        FROM sys.indexes
        WHERE object_id = OBJECT_ID('meetings.Meetings')
            AND name = 'IX_Meetings_StartTime_Status'
)
AND NOT EXISTS (
        SELECT 1
        FROM sys.stats
        WHERE object_id = OBJECT_ID('meetings.Meetings')
            AND name = 'IX_Meetings_StartTime_Status'
)
BEGIN
    CREATE NONCLUSTERED INDEX IX_Meetings_StartTime_Status
    ON meetings.Meetings(StartTime, Status)
    INCLUDE (Title, EndTime, OrganizerId)
    WITH (FILLFACTOR = 90);
    
    PRINT 'Created index: IX_Meetings_StartTime_Status';
END
GO

-- Index for organizer meetings (using OrganizerId instead of OrganizationId)
IF NOT EXISTS (
        SELECT 1
        FROM sys.indexes
        WHERE object_id = OBJECT_ID('meetings.Meetings')
            AND name = 'IX_Meetings_OrganizerId_StartTime'
)
AND NOT EXISTS (
        SELECT 1
        FROM sys.stats
        WHERE object_id = OBJECT_ID('meetings.Meetings')
            AND name = 'IX_Meetings_OrganizerId_StartTime'
)
BEGIN
    CREATE NONCLUSTERED INDEX IX_Meetings_OrganizerId_StartTime
    ON meetings.Meetings(OrganizerId, StartTime DESC)
    INCLUDE (Title, Status, EndTime)
    WITH (FILLFACTOR = 90);
    
    PRINT 'Created index: IX_Meetings_OrganizerId_StartTime';
END
GO

-- ============================================
-- USERS MODULE INDEXES
-- ============================================

-- Note: IX_Users_Email may already exist from EF migrations
-- Index for organization members (using correct schema)
IF NOT EXISTS (
        SELECT 1
        FROM sys.indexes
        WHERE object_id = OBJECT_ID('organization.OrganizationMembers')
            AND name = 'IX_OrganizationMembers_UserId'
)
AND NOT EXISTS (
        SELECT 1
        FROM sys.stats
        WHERE object_id = OBJECT_ID('organization.OrganizationMembers')
            AND name = 'IX_OrganizationMembers_UserId'
)
BEGIN
    CREATE NONCLUSTERED INDEX IX_OrganizationMembers_UserId
    ON organization.OrganizationMembers(UserId)
    INCLUDE (Role, JoinedAt)
    WITH (FILLFACTOR = 90);
    
    PRINT 'Created index: IX_OrganizationMembers_UserId';
END
GO

-- ============================================
-- CALENDAR MODULE INDEXES
-- ============================================

-- Index for user calendar events (using CreatorId instead of UserId)
IF NOT EXISTS (
        SELECT 1
        FROM sys.indexes
        WHERE object_id = OBJECT_ID('calendar.CalendarEvents')
            AND name = 'IX_CalendarEvents_CreatorId_StartTime'
)
AND NOT EXISTS (
        SELECT 1
        FROM sys.stats
        WHERE object_id = OBJECT_ID('calendar.CalendarEvents')
            AND name = 'IX_CalendarEvents_CreatorId_StartTime'
)
BEGIN
    CREATE NONCLUSTERED INDEX IX_CalendarEvents_CreatorId_StartTime
    ON calendar.CalendarEvents(CreatorId, StartTime DESC)
    INCLUDE (Title, EndTime, IsAllDay)
    WITH (FILLFACTOR = 90);
    
    PRINT 'Created index: IX_CalendarEvents_CreatorId_StartTime';
END
GO

-- ============================================
-- AUDIT LOG INDEXES
-- ============================================

-- Index for entity audit trail
IF NOT EXISTS (
        SELECT 1
        FROM sys.indexes
        WHERE object_id = OBJECT_ID('auditlog.AuditLogs')
            AND name = 'IX_AuditLogs_EntityId_Timestamp'
)
AND NOT EXISTS (
        SELECT 1
        FROM sys.stats
        WHERE object_id = OBJECT_ID('auditlog.AuditLogs')
            AND name = 'IX_AuditLogs_EntityId_Timestamp'
)
BEGIN
    CREATE NONCLUSTERED INDEX IX_AuditLogs_EntityId_Timestamp
    ON auditlog.AuditLogs(EntityId, Timestamp DESC)
    INCLUDE (Action, EntityType, UserId)
    WHERE EntityId IS NOT NULL
    WITH (FILLFACTOR = 80);
    
    PRINT 'Created index: IX_AuditLogs_EntityId_Timestamp';
END
GO

-- Index for user activity
IF NOT EXISTS (
        SELECT 1
        FROM sys.indexes
        WHERE object_id = OBJECT_ID('auditlog.AuditLogs')
            AND name = 'IX_AuditLogs_UserId_Timestamp'
)
AND NOT EXISTS (
        SELECT 1
        FROM sys.stats
        WHERE object_id = OBJECT_ID('auditlog.AuditLogs')
            AND name = 'IX_AuditLogs_UserId_Timestamp'
)
BEGIN
    CREATE NONCLUSTERED INDEX IX_AuditLogs_UserId_Timestamp
    ON auditlog.AuditLogs(UserId, Timestamp DESC)
    INCLUDE (Action, EntityType, EntityId)
    WITH (FILLFACTOR = 80);
    
    PRINT 'Created index: IX_AuditLogs_UserId_Timestamp';
END
GO

-- ============================================
-- STATISTICS UPDATE
-- ============================================

-- Update statistics on tables with new indexes
UPDATE STATISTICS tasks.Tasks;
UPDATE STATISTICS notifications.Notifications;
UPDATE STATISTICS chat.Messages;
UPDATE STATISTICS chat.RoomMembers;
UPDATE STATISTICS meetings.Meetings;
UPDATE STATISTICS organization.OrganizationMembers;
UPDATE STATISTICS calendar.CalendarEvents;
UPDATE STATISTICS auditlog.AuditLogs;

PRINT '============================================';
PRINT 'All performance indexes created successfully!';
PRINT 'Estimated query performance improvement: 5-10x';
PRINT '============================================';
GO
