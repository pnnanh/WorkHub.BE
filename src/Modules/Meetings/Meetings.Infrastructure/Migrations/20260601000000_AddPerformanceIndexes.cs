using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Meetings.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddPerformanceIndexes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Index for upcoming meetings
            migrationBuilder.Sql(
                """
                IF NOT EXISTS (
                    SELECT 1 FROM sys.indexes
                    WHERE name = 'IX_Meetings_StartTime_Status'
                      AND object_id = OBJECT_ID('[meetings].[Meetings]'))
                BEGIN
                    CREATE NONCLUSTERED INDEX [IX_Meetings_StartTime_Status]
                    ON [meetings].[Meetings] ([StartTime], [Status])
                    INCLUDE ([Title], [EndTime], [OrganizerId])
                    WITH (FILLFACTOR = 90);
                END
                """);

            // Index for organizer meetings
            migrationBuilder.Sql(
                """
                IF NOT EXISTS (
                    SELECT 1 FROM sys.indexes
                    WHERE name = 'IX_Meetings_OrganizerId_StartTime'
                      AND object_id = OBJECT_ID('[meetings].[Meetings]'))
                BEGIN
                    CREATE NONCLUSTERED INDEX [IX_Meetings_OrganizerId_StartTime]
                    ON [meetings].[Meetings] ([OrganizerId], [StartTime] DESC)
                    INCLUDE ([Title], [Status], [EndTime])
                    WITH (FILLFACTOR = 90);
                END
                """);

            // Index for organizer and time range queries
            migrationBuilder.Sql(
                """
                IF NOT EXISTS (
                    SELECT 1 FROM sys.indexes
                    WHERE name = 'IX_Meetings_OrganizerTime'
                      AND object_id = OBJECT_ID('[meetings].[Meetings]'))
                BEGIN
                    CREATE NONCLUSTERED INDEX [IX_Meetings_OrganizerTime]
                    ON [meetings].[Meetings] ([OrganizerId], [StartTime], [EndTime])
                    WHERE [IsDeleted] = 0
                    INCLUDE ([Id], [Title], [Location], [Status], [UpdatedAt])
                    WITH (FILLFACTOR = 80);
                END
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Meetings_StartTime_Status' AND object_id = OBJECT_ID('[meetings].[Meetings]')) DROP INDEX [IX_Meetings_StartTime_Status] ON [meetings].[Meetings];");
            migrationBuilder.Sql("IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Meetings_OrganizerId_StartTime' AND object_id = OBJECT_ID('[meetings].[Meetings]')) DROP INDEX [IX_Meetings_OrganizerId_StartTime] ON [meetings].[Meetings];");
            migrationBuilder.Sql("IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Meetings_OrganizerTime' AND object_id = OBJECT_ID('[meetings].[Meetings]')) DROP INDEX [IX_Meetings_OrganizerTime] ON [meetings].[Meetings];");
        }
    }
}
