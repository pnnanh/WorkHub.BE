using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Notifications.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddPerformanceIndexes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Index for user notifications (most critical)
            migrationBuilder.Sql(
                """
                IF NOT EXISTS (
                    SELECT 1 FROM sys.indexes
                    WHERE name = 'IX_Notifications_UserId_IsRead_CreatedAt'
                      AND object_id = OBJECT_ID('[notifications].[Notifications]'))
                BEGIN
                    CREATE NONCLUSTERED INDEX [IX_Notifications_UserId_IsRead_CreatedAt]
                    ON [notifications].[Notifications] ([UserId], [IsRead], [CreatedAt] DESC)
                    WHERE [IsDeleted] = 0
                    INCLUDE ([Id], [Title], [Type], [Message], [RelatedEntityId], [RelatedEntityType])
                    WITH (FILLFACTOR = 80);
                END
                """);

            // Index for unread count queries
            migrationBuilder.Sql(
                """
                IF NOT EXISTS (
                    SELECT 1 FROM sys.indexes
                    WHERE name = 'IX_Notifications_UserId_IsRead'
                      AND object_id = OBJECT_ID('[notifications].[Notifications]'))
                BEGIN
                    CREATE NONCLUSTERED INDEX [IX_Notifications_UserId_IsRead]
                    ON [notifications].[Notifications] ([UserId], [IsRead])
                    WHERE [IsRead] = 0
                    WITH (FILLFACTOR = 80);
                END
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Notifications_UserId_IsRead_CreatedAt' AND object_id = OBJECT_ID('[notifications].[Notifications]')) DROP INDEX [IX_Notifications_UserId_IsRead_CreatedAt] ON [notifications].[Notifications];");
            migrationBuilder.Sql("IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Notifications_UserId_IsRead' AND object_id = OBJECT_ID('[notifications].[Notifications]')) DROP INDEX [IX_Notifications_UserId_IsRead] ON [notifications].[Notifications];");
        }
    }
}
