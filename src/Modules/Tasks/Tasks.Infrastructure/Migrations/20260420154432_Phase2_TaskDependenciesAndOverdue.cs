using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Tasks.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class Phase2_TaskDependenciesAndOverdue : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsOverdue",
                schema: "tasks",
                table: "Tasks",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateTable(
                name: "TaskDependencies",
                schema: "tasks",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BlockedTaskId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BlockerTaskId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    DeletedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TaskDependencies", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TaskDependencies_Tasks_BlockedTaskId",
                        column: x => x.BlockedTaskId,
                        principalSchema: "tasks",
                        principalTable: "Tasks",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Tasks_DueDate_IsOverdue_Status",
                schema: "tasks",
                table: "Tasks",
                columns: new[] { "DueDate", "IsOverdue", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_TaskDependencies_BlockedTaskId",
                schema: "tasks",
                table: "TaskDependencies",
                column: "BlockedTaskId");

            migrationBuilder.CreateIndex(
                name: "IX_TaskDependencies_BlockedTaskId_BlockerTaskId",
                schema: "tasks",
                table: "TaskDependencies",
                columns: new[] { "BlockedTaskId", "BlockerTaskId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TaskDependencies_BlockerTaskId",
                schema: "tasks",
                table: "TaskDependencies",
                column: "BlockerTaskId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "TaskDependencies",
                schema: "tasks");

            migrationBuilder.DropIndex(
                name: "IX_Tasks_DueDate_IsOverdue_Status",
                schema: "tasks",
                table: "Tasks");

            migrationBuilder.DropColumn(
                name: "IsOverdue",
                schema: "tasks",
                table: "Tasks");
        }
    }
}
