using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Calendar.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddPerformanceIndexes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Index for calendar conflict detection
            migrationBuilder.Sql(
                """
                IF NOT EXISTS (
                    SELECT 1 FROM sys.indexes
                    WHERE name = 'IX_CalendarEvents_UserTime'
                      AND object_id = OBJECT_ID('[calendar].[CalendarEvents]'))
                BEGIN
                    CREATE NONCLUSTERED INDEX [IX_CalendarEvents_UserTime]
                    ON [calendar].[CalendarEvents] ([CreatorId], [StartTime], [EndTime])
                    WHERE [IsDeleted] = 0
                    INCLUDE ([Id], [Title], [EventType], [Description], [Location])
                    WITH (FILLFACTOR = 80);
                END
                """);

            // Index for user calendar events with sorting
            migrationBuilder.Sql(
                """
                IF NOT EXISTS (
                    SELECT 1 FROM sys.indexes
                    WHERE name = 'IX_CalendarEvents_CreatorId_StartTime'
                      AND object_id = OBJECT_ID('[calendar].[CalendarEvents]'))
                BEGIN
                    CREATE NONCLUSTERED INDEX [IX_CalendarEvents_CreatorId_StartTime]
                    ON [calendar].[CalendarEvents] ([CreatorId], [StartTime] DESC)
                    INCLUDE ([Title], [EndTime], [IsAllDay])
                    WITH (FILLFACTOR = 90);
                END
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_CalendarEvents_UserTime' AND object_id = OBJECT_ID('[calendar].[CalendarEvents]')) DROP INDEX [IX_CalendarEvents_UserTime] ON [calendar].[CalendarEvents];");
            migrationBuilder.Sql("IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_CalendarEvents_CreatorId_StartTime' AND object_id = OBJECT_ID('[calendar].[CalendarEvents]')) DROP INDEX [IX_CalendarEvents_CreatorId_StartTime] ON [calendar].[CalendarEvents];");
        }
    }
}
