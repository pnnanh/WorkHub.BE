using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Organization.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddPerformanceIndexes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Index for organization members lookups
            migrationBuilder.Sql(
                """
                IF NOT EXISTS (
                    SELECT 1 FROM sys.indexes
                    WHERE name = 'IX_OrganizationMembers_UserId'
                      AND object_id = OBJECT_ID('[organization].[OrganizationMembers]'))
                BEGIN
                    CREATE NONCLUSTERED INDEX [IX_OrganizationMembers_UserId]
                    ON [organization].[OrganizationMembers] ([UserId])
                    INCLUDE ([Role], [JoinedAt])
                    WITH (FILLFACTOR = 90);
                END
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_OrganizationMembers_UserId' AND object_id = OBJECT_ID('[organization].[OrganizationMembers]')) DROP INDEX [IX_OrganizationMembers_UserId] ON [organization].[OrganizationMembers];");
        }
    }
}
