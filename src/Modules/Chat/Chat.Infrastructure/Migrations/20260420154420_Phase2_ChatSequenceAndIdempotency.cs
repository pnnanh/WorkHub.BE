using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Chat.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class Phase2_ChatSequenceAndIdempotency : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "ClientMessageId",
                schema: "chat",
                table: "Messages",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "SequenceNumber",
                schema: "chat",
                table: "Messages",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);

            migrationBuilder.CreateIndex(
                name: "IX_Messages_ChatRoomId_SequenceNumber",
                schema: "chat",
                table: "Messages",
                columns: new[] { "ChatRoomId", "SequenceNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Messages_ClientMessageId",
                schema: "chat",
                table: "Messages",
                column: "ClientMessageId",
                filter: "[ClientMessageId] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Messages_ChatRoomId_SequenceNumber",
                schema: "chat",
                table: "Messages");

            migrationBuilder.DropIndex(
                name: "IX_Messages_ClientMessageId",
                schema: "chat",
                table: "Messages");

            migrationBuilder.DropColumn(
                name: "ClientMessageId",
                schema: "chat",
                table: "Messages");

            migrationBuilder.DropColumn(
                name: "SequenceNumber",
                schema: "chat",
                table: "Messages");
        }
    }
}
