using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Chat.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddPerformanceIndexes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Index for room messages with ordering
            migrationBuilder.Sql(
                """
                IF NOT EXISTS (
                    SELECT 1 FROM sys.indexes
                    WHERE name = 'IX_Messages_ChatRoomId_SentAt'
                      AND object_id = OBJECT_ID('[chat].[Messages]'))
                BEGIN
                    CREATE NONCLUSTERED INDEX [IX_Messages_ChatRoomId_SentAt]
                    ON [chat].[Messages] ([ChatRoomId], [SentAt] DESC)
                    WHERE [IsDeleted] = 0
                    INCLUDE ([SenderId], [Content], [UpdatedAt])
                    WITH (FILLFACTOR = 80);
                END
                """);

            // Index for message reactions
            migrationBuilder.Sql(
                """
                IF NOT EXISTS (
                    SELECT 1 FROM sys.indexes
                    WHERE name = 'IX_MessageReactions_MessageId'
                      AND object_id = OBJECT_ID('[chat].[MessageReactions]'))
                BEGIN
                    CREATE NONCLUSTERED INDEX [IX_MessageReactions_MessageId]
                    ON [chat].[MessageReactions] ([MessageId_FK])
                    WHERE [IsDeleted] = 0
                    INCLUDE ([UserId], [Reaction])
                    WITH (FILLFACTOR = 90);
                END
                """);

            // Index for user's chat rooms
            migrationBuilder.Sql(
                """
                IF NOT EXISTS (
                    SELECT 1 FROM sys.indexes
                    WHERE name = 'IX_RoomMembers_UserId'
                      AND object_id = OBJECT_ID('[chat].[RoomMembers]'))
                BEGIN
                    CREATE NONCLUSTERED INDEX [IX_RoomMembers_UserId]
                    ON [chat].[RoomMembers] ([UserId])
                    INCLUDE ([JoinedAt], [Role])
                    WITH (FILLFACTOR = 90);
                END
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Messages_ChatRoomId_SentAt' AND object_id = OBJECT_ID('[chat].[Messages]')) DROP INDEX [IX_Messages_ChatRoomId_SentAt] ON [chat].[Messages];");
            migrationBuilder.Sql("IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_MessageReactions_MessageId' AND object_id = OBJECT_ID('[chat].[MessageReactions]')) DROP INDEX [IX_MessageReactions_MessageId] ON [chat].[MessageReactions];");
            migrationBuilder.Sql("IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_RoomMembers_UserId' AND object_id = OBJECT_ID('[chat].[RoomMembers]')) DROP INDEX [IX_RoomMembers_UserId] ON [chat].[RoomMembers];");
        }
    }
}
