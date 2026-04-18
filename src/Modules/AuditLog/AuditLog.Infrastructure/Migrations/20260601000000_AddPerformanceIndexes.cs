using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AuditLog.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddPerformanceIndexes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Index for entity audit trail
            migrationBuilder.Sql(
                """
                IF NOT EXISTS (
                    SELECT 1 FROM sys.indexes
                    WHERE name = 'IX_AuditLogs_EntityId_Timestamp'
                      AND object_id = OBJECT_ID('[auditlog].[AuditLogs]'))
                BEGIN
                    CREATE NONCLUSTERED INDEX [IX_AuditLogs_EntityId_Timestamp]
                    ON [auditlog].[AuditLogs] ([EntityId], [Timestamp] DESC)
                    INCLUDE ([Action], [EntityType], [UserId])
                    WHERE [EntityId] IS NOT NULL
                    WITH (FILLFACTOR = 80);
                END
                """);

            // Index for user activity
            migrationBuilder.Sql(
                """
                IF NOT EXISTS (
                    SELECT 1 FROM sys.indexes
                    WHERE name = 'IX_AuditLogs_UserId_Timestamp'
                      AND object_id = OBJECT_ID('[auditlog].[AuditLogs]'))
                BEGIN
                    CREATE NONCLUSTERED INDEX [IX_AuditLogs_UserId_Timestamp]
                    ON [auditlog].[AuditLogs] ([UserId], [Timestamp] DESC)
                    INCLUDE ([Action], [EntityType], [EntityId])
                    WITH (FILLFACTOR = 80);
                END
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_AuditLogs_EntityId_Timestamp' AND object_id = OBJECT_ID('[auditlog].[AuditLogs]')) DROP INDEX [IX_AuditLogs_EntityId_Timestamp] ON [auditlog].[AuditLogs];");
            migrationBuilder.Sql("IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_AuditLogs_UserId_Timestamp' AND object_id = OBJECT_ID('[auditlog].[AuditLogs]')) DROP INDEX [IX_AuditLogs_UserId_Timestamp] ON [auditlog].[AuditLogs];");
        }
    }
}
