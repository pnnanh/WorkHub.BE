using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BuildingBlocks.Outbox.Migrations
{
    public partial class AddOutboxDeadLetter : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                @"IF OBJECT_ID(N'[buildingblocks].[OutboxMessages_DeadLetter]', N'U') IS NULL
BEGIN
    CREATE TABLE [buildingblocks].[OutboxMessages_DeadLetter] (
        [Id] bigint NOT NULL IDENTITY,
        [OriginalMessageId] uniqueidentifier NOT NULL,
        [AggregateType] nvarchar(300) NOT NULL,
        [AggregateId] uniqueidentifier NOT NULL,
        [EventType] nvarchar(500) NOT NULL,
        [EventData] nvarchar(max) NOT NULL,
        [CorrelationId] uniqueidentifier NULL,
        [CausationId] uniqueidentifier NULL,
        [CreatedOnUtc] datetime2 NOT NULL,
        [FailedOnUtc] datetime2 NOT NULL,
        [Error] nvarchar(max) NOT NULL,
        [RetryCount] int NOT NULL,
        CONSTRAINT [PK_OutboxMessages_DeadLetter] PRIMARY KEY ([Id])
    );
END");

            migrationBuilder.Sql(
                @"IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_OutboxMessages_DeadLetter_OriginalMessageId' AND object_id = OBJECT_ID(N'[buildingblocks].[OutboxMessages_DeadLetter]'))
BEGIN
    CREATE UNIQUE INDEX [IX_OutboxMessages_DeadLetter_OriginalMessageId]
    ON [buildingblocks].[OutboxMessages_DeadLetter]([OriginalMessageId]);
END");

            migrationBuilder.Sql(
                @"IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_OutboxMessages_DeadLetter_FailedOnUtc' AND object_id = OBJECT_ID(N'[buildingblocks].[OutboxMessages_DeadLetter]'))
BEGIN
    CREATE INDEX [IX_OutboxMessages_DeadLetter_FailedOnUtc]
    ON [buildingblocks].[OutboxMessages_DeadLetter]([FailedOnUtc]);
END");

            migrationBuilder.Sql(
                @"IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_OutboxMessages_DeadLetter_AggregateId_FailedOnUtc' AND object_id = OBJECT_ID(N'[buildingblocks].[OutboxMessages_DeadLetter]'))
BEGIN
    CREATE INDEX [IX_OutboxMessages_DeadLetter_AggregateId_FailedOnUtc]
    ON [buildingblocks].[OutboxMessages_DeadLetter]([AggregateId], [FailedOnUtc]);
END");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                "IF OBJECT_ID(N'[buildingblocks].[OutboxMessages_DeadLetter]', N'U') IS NOT NULL DROP TABLE [buildingblocks].[OutboxMessages_DeadLetter];");
        }
    }
}
