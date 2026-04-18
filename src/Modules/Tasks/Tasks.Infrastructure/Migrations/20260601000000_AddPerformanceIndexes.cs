using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Tasks.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddPerformanceIndexes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Index for filtering by assignee and status (most common query)
            migrationBuilder.Sql(
                """
                IF NOT EXISTS (
                    SELECT 1 FROM sys.indexes
                    WHERE name = 'IX_Tasks_AssigneeId_Status'
                      AND object_id = OBJECT_ID('[tasks].[Tasks]'))
                BEGIN
                    CREATE NONCLUSTERED INDEX [IX_Tasks_AssigneeId_Status]
                    ON [tasks].[Tasks] ([AssigneeId], [Status])
                    INCLUDE ([Title], [DueDate], [Priority], [CreatedAt])
                    WITH (FILLFACTOR = 90);
                END
                """);

            // Index for organization queries with sorting
            migrationBuilder.Sql(
                """
                IF NOT EXISTS (
                    SELECT 1 FROM sys.indexes
                    WHERE name = 'IX_Tasks_OrganizationId_CreatedAt'
                      AND object_id = OBJECT_ID('[tasks].[Tasks]'))
                BEGIN
                    CREATE NONCLUSTERED INDEX [IX_Tasks_OrganizationId_CreatedAt]
                    ON [tasks].[Tasks] ([OrganizationId], [CreatedAt] DESC)
                    INCLUDE ([Title], [Status], [Priority], [AssigneeId])
                    WITH (FILLFACTOR = 90);
                END
                """);

            // Index for team tasks with status filtering
            migrationBuilder.Sql(
                """
                IF NOT EXISTS (
                    SELECT 1 FROM sys.indexes
                    WHERE name = 'IX_Tasks_TeamId_Status'
                      AND object_id = OBJECT_ID('[tasks].[Tasks]'))
                BEGIN
                    CREATE NONCLUSTERED INDEX [IX_Tasks_TeamId_Status]
                    ON [tasks].[Tasks] ([TeamId], [Status])
                    INCLUDE ([Title], [DueDate], [Priority], [AssigneeId])
                    WHERE [TeamId] IS NOT NULL
                    WITH (FILLFACTOR = 90);
                END
                """);

            // Index for due date queries (overdue tasks)
            migrationBuilder.Sql(
                """
                IF NOT EXISTS (
                    SELECT 1 FROM sys.indexes
                    WHERE name = 'IX_Tasks_DueDate_Status'
                      AND object_id = OBJECT_ID('[tasks].[Tasks]'))
                BEGIN
                    CREATE NONCLUSTERED INDEX [IX_Tasks_DueDate_Status]
                    ON [tasks].[Tasks] ([DueDate], [Status])
                    INCLUDE ([Title], [AssigneeId], [OrganizationId])
                    WITH (FILLFACTOR = 90);
                END
                """);

            // Index for assignee and due date (reminders and overdue queries)
            migrationBuilder.Sql(
                """
                IF NOT EXISTS (
                    SELECT 1 FROM sys.indexes
                    WHERE name = 'IX_Tasks_AssigneeIdDueDate'
                      AND object_id = OBJECT_ID('[tasks].[Tasks]'))
                BEGIN
                    CREATE NONCLUSTERED INDEX [IX_Tasks_AssigneeIdDueDate]
                    ON [tasks].[Tasks] ([AssigneeId], [DueDate])
                    WHERE [IsDeleted] = 0
                    INCLUDE ([Id], [Title], [Status], [ReminderAt], [CreatedAt])
                    WITH (FILLFACTOR = 80);
                END
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Tasks_AssigneeId_Status' AND object_id = OBJECT_ID('[tasks].[Tasks]')) DROP INDEX [IX_Tasks_AssigneeId_Status] ON [tasks].[Tasks];");
            migrationBuilder.Sql("IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Tasks_OrganizationId_CreatedAt' AND object_id = OBJECT_ID('[tasks].[Tasks]')) DROP INDEX [IX_Tasks_OrganizationId_CreatedAt] ON [tasks].[Tasks];");
            migrationBuilder.Sql("IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Tasks_TeamId_Status' AND object_id = OBJECT_ID('[tasks].[Tasks]')) DROP INDEX [IX_Tasks_TeamId_Status] ON [tasks].[Tasks];");
            migrationBuilder.Sql("IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Tasks_DueDate_Status' AND object_id = OBJECT_ID('[tasks].[Tasks]')) DROP INDEX [IX_Tasks_DueDate_Status] ON [tasks].[Tasks];");
            migrationBuilder.Sql("IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Tasks_AssigneeIdDueDate' AND object_id = OBJECT_ID('[tasks].[Tasks]')) DROP INDEX [IX_Tasks_AssigneeIdDueDate] ON [tasks].[Tasks];");
        }
    }
}
