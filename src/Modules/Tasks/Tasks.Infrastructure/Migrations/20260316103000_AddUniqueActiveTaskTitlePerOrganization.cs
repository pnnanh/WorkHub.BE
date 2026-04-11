using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Tasks.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddUniqueActiveTaskTitlePerOrganization : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
                IF NOT EXISTS (
                    SELECT 1
                    FROM sys.indexes
                    WHERE name = 'UX_Tasks_OrganizationId_Title_Active'
                      AND object_id = OBJECT_ID('[tasks].[Tasks]'))
                BEGIN
                    CREATE UNIQUE INDEX [UX_Tasks_OrganizationId_Title_Active]
                    ON [tasks].[Tasks] ([OrganizationId], [Title])
                    WHERE [IsDeleted] = 0;
                END
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
                IF EXISTS (
                    SELECT 1
                    FROM sys.indexes
                    WHERE name = 'UX_Tasks_OrganizationId_Title_Active'
                      AND object_id = OBJECT_ID('[tasks].[Tasks]'))
                BEGIN
                    DROP INDEX [UX_Tasks_OrganizationId_Title_Active] ON [tasks].[Tasks];
                END
                """);
        }
    }
}
