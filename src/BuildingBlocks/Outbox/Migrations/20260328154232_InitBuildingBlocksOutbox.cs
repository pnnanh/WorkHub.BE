using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BuildingBlocks.Outbox.Migrations
{
    /// <inheritdoc />
    public partial class InitBuildingBlocksOutbox : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                "IF SCHEMA_ID(N'buildingblocks') IS NULL EXEC(N'CREATE SCHEMA [buildingblocks];');");

            migrationBuilder.Sql(
                @"IF OBJECT_ID(N'[buildingblocks].[OutboxMessages]', N'U') IS NULL
BEGIN
    CREATE TABLE [buildingblocks].[OutboxMessages] (
        [Id] bigint NOT NULL IDENTITY,
        [MessageId] uniqueidentifier NOT NULL,
        [AggregateType] nvarchar(300) NOT NULL,
        [AggregateId] uniqueidentifier NOT NULL,
        [EventType] nvarchar(500) NOT NULL,
        [EventData] nvarchar(max) NOT NULL,
        [CorrelationId] uniqueidentifier NULL,
        [CausationId] uniqueidentifier NULL,
        [CreatedOnUtc] datetime2 NOT NULL,
        [ProcessedOnUtc] datetime2 NULL,
        [Error] nvarchar(max) NULL,
        [RetryCount] int NOT NULL,
        CONSTRAINT [PK_OutboxMessages] PRIMARY KEY ([Id])
    );
END");

            migrationBuilder.Sql(
                @"IF OBJECT_ID(N'[buildingblocks].[ScheduledJobs]', N'U') IS NULL
BEGIN
    CREATE TABLE [buildingblocks].[ScheduledJobs] (
        [Id] uniqueidentifier NOT NULL,
        [JobType] nvarchar(200) NOT NULL,
        [Payload] nvarchar(max) NOT NULL,
        [ScheduledAt] datetime2 NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        [StartedAt] datetime2 NULL,
        [CompletedAt] datetime2 NULL,
        [Status] int NOT NULL,
        [RetryCount] int NOT NULL,
        [MaxRetries] int NOT NULL,
        [ErrorMessage] nvarchar(max) NULL,
        [Priority] int NOT NULL,
        [CorrelationId] uniqueidentifier NULL,
        [EntityId] uniqueidentifier NULL,
        [EntityType] nvarchar(200) NULL,
        CONSTRAINT [PK_ScheduledJobs] PRIMARY KEY ([Id])
    );
END");

            migrationBuilder.Sql(
                @"IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_OutboxMessages_AggregateId_CreatedOnUtc' AND object_id = OBJECT_ID(N'[buildingblocks].[OutboxMessages]'))
BEGIN
    CREATE INDEX [IX_OutboxMessages_AggregateId_CreatedOnUtc]
    ON [buildingblocks].[OutboxMessages]([AggregateId], [CreatedOnUtc]);
END");

            migrationBuilder.Sql(
                @"IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_OutboxMessages_MessageId' AND object_id = OBJECT_ID(N'[buildingblocks].[OutboxMessages]'))
BEGIN
    CREATE UNIQUE INDEX [IX_OutboxMessages_MessageId]
    ON [buildingblocks].[OutboxMessages]([MessageId]);
END");

            migrationBuilder.Sql(
                @"IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_OutboxMessages_ProcessedOnUtc_CreatedOnUtc' AND object_id = OBJECT_ID(N'[buildingblocks].[OutboxMessages]'))
BEGIN
    CREATE INDEX [IX_OutboxMessages_ProcessedOnUtc_CreatedOnUtc]
    ON [buildingblocks].[OutboxMessages]([ProcessedOnUtc], [CreatedOnUtc]);
END");

            migrationBuilder.Sql(
                @"IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_ScheduledJobs_EntityType_EntityId' AND object_id = OBJECT_ID(N'[buildingblocks].[ScheduledJobs]'))
BEGIN
    CREATE INDEX [IX_ScheduledJobs_EntityType_EntityId]
    ON [buildingblocks].[ScheduledJobs]([EntityType], [EntityId]);
END");

            migrationBuilder.Sql(
                @"IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_ScheduledJobs_Status_ScheduledAt_Priority' AND object_id = OBJECT_ID(N'[buildingblocks].[ScheduledJobs]'))
BEGIN
    CREATE INDEX [IX_ScheduledJobs_Status_ScheduledAt_Priority]
    ON [buildingblocks].[ScheduledJobs]([Status], [ScheduledAt], [Priority]);
END");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                "IF OBJECT_ID(N'[buildingblocks].[OutboxMessages]', N'U') IS NOT NULL DROP TABLE [buildingblocks].[OutboxMessages];");

            migrationBuilder.Sql(
                "IF OBJECT_ID(N'[buildingblocks].[ScheduledJobs]', N'U') IS NOT NULL DROP TABLE [buildingblocks].[ScheduledJobs];");
        }
    }
}
