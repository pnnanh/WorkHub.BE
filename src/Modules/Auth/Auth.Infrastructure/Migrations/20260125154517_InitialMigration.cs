using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Auth.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class InitialMigration : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "auth");

            migrationBuilder.Sql("""
                IF OBJECT_ID(N'[auth].[RefreshTokens]', N'U') IS NULL
                BEGIN
                    CREATE TABLE [auth].[RefreshTokens] (
                        [Id] uniqueidentifier NOT NULL,
                        [UserId] uniqueidentifier NOT NULL,
                        [Token] nvarchar(500) NOT NULL,
                        [ExpiresAt] datetime2 NOT NULL,
                        [CreatedAt] datetime2 NOT NULL,
                        [IsRevoked] bit NOT NULL CONSTRAINT [DF_RefreshTokens_IsRevoked] DEFAULT (0),
                        [RevokedAt] datetime2 NULL,
                        [IsDeleted] bit NOT NULL,
                        [DeletedAt] datetime2 NULL,
                        [UpdatedAt] datetime2 NULL,
                        CONSTRAINT [PK_RefreshTokens] PRIMARY KEY ([Id])
                    );
                END
                """);

            migrationBuilder.Sql("""
                IF OBJECT_ID(N'[auth].[RefreshTokens]', N'U') IS NOT NULL
                   AND NOT EXISTS (
                       SELECT 1
                       FROM sys.indexes
                       WHERE name = N'IX_RefreshTokens_Token'
                         AND object_id = OBJECT_ID(N'[auth].[RefreshTokens]'))
                BEGIN
                    CREATE UNIQUE INDEX [IX_RefreshTokens_Token]
                    ON [auth].[RefreshTokens]([Token]);
                END
                """);

            migrationBuilder.Sql("""
                IF OBJECT_ID(N'[auth].[RefreshTokens]', N'U') IS NOT NULL
                   AND NOT EXISTS (
                       SELECT 1
                       FROM sys.indexes
                       WHERE name = N'IX_RefreshTokens_UserId'
                         AND object_id = OBJECT_ID(N'[auth].[RefreshTokens]'))
                BEGIN
                    CREATE INDEX [IX_RefreshTokens_UserId]
                    ON [auth].[RefreshTokens]([UserId]);
                END
                """);

            migrationBuilder.Sql("""
                IF OBJECT_ID(N'[auth].[RefreshTokens]', N'U') IS NOT NULL
                   AND NOT EXISTS (
                       SELECT 1
                       FROM sys.indexes
                       WHERE name = N'IX_RefreshTokens_UserId_IsRevoked'
                         AND object_id = OBJECT_ID(N'[auth].[RefreshTokens]'))
                BEGIN
                    CREATE INDEX [IX_RefreshTokens_UserId_IsRevoked]
                    ON [auth].[RefreshTokens]([UserId], [IsRevoked]);
                END
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "RefreshTokens",
                schema: "auth");
        }
    }
}
