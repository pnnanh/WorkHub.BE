using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BuildingBlocks.Outbox.Migrations
{
    /// <inheritdoc />
    public partial class Phase2_OutboxPriority : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_OutboxMessages_ProcessedOnUtc_CreatedOnUtc",
                schema: "buildingblocks",
                table: "OutboxMessages");

            migrationBuilder.AddColumn<int>(
                name: "Priority",
                schema: "buildingblocks",
                table: "OutboxMessages",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateIndex(
                name: "IX_OutboxMessages_ProcessedOnUtc_Priority_CreatedOnUtc",
                schema: "buildingblocks",
                table: "OutboxMessages",
                columns: new[] { "ProcessedOnUtc", "Priority", "CreatedOnUtc" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_OutboxMessages_ProcessedOnUtc_Priority_CreatedOnUtc",
                schema: "buildingblocks",
                table: "OutboxMessages");

            migrationBuilder.DropColumn(
                name: "Priority",
                schema: "buildingblocks",
                table: "OutboxMessages");

            migrationBuilder.CreateIndex(
                name: "IX_OutboxMessages_ProcessedOnUtc_CreatedOnUtc",
                schema: "buildingblocks",
                table: "OutboxMessages",
                columns: new[] { "ProcessedOnUtc", "CreatedOnUtc" });
        }
    }
}
