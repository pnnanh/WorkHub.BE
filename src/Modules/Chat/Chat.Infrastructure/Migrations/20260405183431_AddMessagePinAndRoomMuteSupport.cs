using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Chat.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddMessagePinAndRoomMuteSupport : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsMuted",
                schema: "chat",
                table: "RoomMembers",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTime>(
                name: "MutedUntil",
                schema: "chat",
                table: "RoomMembers",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsPinned",
                schema: "chat",
                table: "Messages",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<Guid>(
                name: "ParentMessageId",
                schema: "chat",
                table: "Messages",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "PinnedAt",
                schema: "chat",
                table: "Messages",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "PinnedById",
                schema: "chat",
                table: "Messages",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ReplyCount",
                schema: "chat",
                table: "Messages",
                type: "int",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IsMuted",
                schema: "chat",
                table: "RoomMembers");

            migrationBuilder.DropColumn(
                name: "MutedUntil",
                schema: "chat",
                table: "RoomMembers");

            migrationBuilder.DropColumn(
                name: "IsPinned",
                schema: "chat",
                table: "Messages");

            migrationBuilder.DropColumn(
                name: "ParentMessageId",
                schema: "chat",
                table: "Messages");

            migrationBuilder.DropColumn(
                name: "PinnedAt",
                schema: "chat",
                table: "Messages");

            migrationBuilder.DropColumn(
                name: "PinnedById",
                schema: "chat",
                table: "Messages");

            migrationBuilder.DropColumn(
                name: "ReplyCount",
                schema: "chat",
                table: "Messages");
        }
    }
}
