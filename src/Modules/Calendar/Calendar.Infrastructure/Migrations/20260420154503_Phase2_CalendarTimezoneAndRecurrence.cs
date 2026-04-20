using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Calendar.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class Phase2_CalendarTimezoneAndRecurrence : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "CancelledOccurrences",
                schema: "calendar",
                table: "CalendarEvents",
                type: "nvarchar(4000)",
                maxLength: 4000,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<int>(
                name: "Recurrence_Count",
                schema: "calendar",
                table: "CalendarEvents",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Recurrence_DaysOfWeek",
                schema: "calendar",
                table: "CalendarEvents",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "Recurrence_EndDate",
                schema: "calendar",
                table: "CalendarEvents",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Recurrence_Frequency",
                schema: "calendar",
                table: "CalendarEvents",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Recurrence_Interval",
                schema: "calendar",
                table: "CalendarEvents",
                type: "int",
                nullable: true,
                defaultValue: 1);

            migrationBuilder.AddColumn<string>(
                name: "TimeZoneId",
                schema: "calendar",
                table: "CalendarEvents",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CancelledOccurrences",
                schema: "calendar",
                table: "CalendarEvents");

            migrationBuilder.DropColumn(
                name: "Recurrence_Count",
                schema: "calendar",
                table: "CalendarEvents");

            migrationBuilder.DropColumn(
                name: "Recurrence_DaysOfWeek",
                schema: "calendar",
                table: "CalendarEvents");

            migrationBuilder.DropColumn(
                name: "Recurrence_EndDate",
                schema: "calendar",
                table: "CalendarEvents");

            migrationBuilder.DropColumn(
                name: "Recurrence_Frequency",
                schema: "calendar",
                table: "CalendarEvents");

            migrationBuilder.DropColumn(
                name: "Recurrence_Interval",
                schema: "calendar",
                table: "CalendarEvents");

            migrationBuilder.DropColumn(
                name: "TimeZoneId",
                schema: "calendar",
                table: "CalendarEvents");
        }
    }
}
