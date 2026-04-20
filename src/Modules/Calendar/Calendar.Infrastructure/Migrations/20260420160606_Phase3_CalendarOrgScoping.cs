using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Calendar.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class Phase3_CalendarOrgScoping : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "OrganizationId",
                schema: "calendar",
                table: "CalendarEvents",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.CreateIndex(
                name: "IX_CalendarEvents_OrganizationId",
                schema: "calendar",
                table: "CalendarEvents",
                column: "OrganizationId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_CalendarEvents_OrganizationId",
                schema: "calendar",
                table: "CalendarEvents");

            migrationBuilder.DropColumn(
                name: "OrganizationId",
                schema: "calendar",
                table: "CalendarEvents");
        }
    }
}
