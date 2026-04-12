using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Meetings.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddMeetingOwnershipFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "OrganizationId",
                schema: "meetings",
                table: "Meetings",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "TeamId",
                schema: "meetings",
                table: "Meetings",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Meetings_OrganizationId",
                schema: "meetings",
                table: "Meetings",
                column: "OrganizationId");

            migrationBuilder.CreateIndex(
                name: "IX_Meetings_TeamId",
                schema: "meetings",
                table: "Meetings",
                column: "TeamId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Meetings_OrganizationId",
                schema: "meetings",
                table: "Meetings");

            migrationBuilder.DropIndex(
                name: "IX_Meetings_TeamId",
                schema: "meetings",
                table: "Meetings");

            migrationBuilder.DropColumn(
                name: "OrganizationId",
                schema: "meetings",
                table: "Meetings");

            migrationBuilder.DropColumn(
                name: "TeamId",
                schema: "meetings",
                table: "Meetings");
        }
    }
}
