using System.Data.Common;
using Calendar.Infrastructure.EF;
using Calendar.Infrastructure.Repositories;
using Chat.Infrastructure.EF;
using Chat.Infrastructure.ReadStores;
using FluentAssertions;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using NSubstitute;
using SharedKernel.Interfaces;

namespace UnitTests.Performance;

public sealed class Phase3QueryCountTests
{
    [Fact(DisplayName = "PHASE3: Chat 100-message load executes <= 3 SQL queries")]
    public async Task Chat_100_Message_Load_Should_Execute_At_Most_Three_Queries()
    {
        var ct = TestContext.Current.CancellationToken;

        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync(ct);

        var counter = new SelectQueryCounterInterceptor();
        var options = new DbContextOptionsBuilder<ChatDbContext>()
            .UseSqlite(connection)
            .AddInterceptors(counter)
            .Options;

        await using var context = new ChatDbContext(options, CreateOrganizationContext());
        await context.Database.ExecuteSqlRawAsync(
            """
            CREATE TABLE Messages (
                Id TEXT NOT NULL PRIMARY KEY,
                Id1 TEXT NOT NULL,
                ChatRoomId TEXT NOT NULL,
                SenderId TEXT NOT NULL,
                Content TEXT NOT NULL,
                AttachmentUrls TEXT NULL,
                SentAt TEXT NOT NULL,
                EditedAt TEXT NULL,
                IsDeleted INTEGER NOT NULL,
                ParentMessageId TEXT NULL,
                ReplyCount INTEGER NOT NULL,
                IsPinned INTEGER NOT NULL,
                PinnedById TEXT NULL,
                PinnedAt TEXT NULL,
                RowVersion BLOB NOT NULL DEFAULT X'00'
            );

            CREATE TABLE MessageReactions (
                Id TEXT NOT NULL PRIMARY KEY,
                MessageId_FK TEXT NOT NULL,
                UserId TEXT NOT NULL,
                Reaction TEXT NOT NULL,
                CreatedAt TEXT NOT NULL
            );
            """,
            ct);

        var roomId = Guid.NewGuid();
        var senderId = Guid.NewGuid();
        var reactorId = Guid.NewGuid();
        var now = DateTime.UtcNow;

        for (var i = 0; i < 100; i++)
        {
            var messageId = Guid.NewGuid();

            await context.Database.ExecuteSqlInterpolatedAsync(
                $"""
                INSERT INTO Messages (
                    Id, Id1, ChatRoomId, SenderId, Content, AttachmentUrls, SentAt, EditedAt,
                    IsDeleted, ParentMessageId, ReplyCount, IsPinned, PinnedById, PinnedAt)
                VALUES (
                    {messageId}, {messageId}, {roomId}, {senderId}, {$"message-{i}"}, {string.Empty}, {now.AddSeconds(i)}, {null},
                    {0}, {null}, {0}, {0}, {null}, {null});
                """,
                ct);

            await context.Database.ExecuteSqlInterpolatedAsync(
                $"""
                INSERT INTO MessageReactions (Id, MessageId_FK, UserId, Reaction, CreatedAt)
                VALUES ({Guid.NewGuid()}, {messageId}, {reactorId}, {"ThumbsUp"}, {now.AddSeconds(i)});
                """,
                ct);
        }

        counter.Reset();

        var readStore = new ChatReadStore(context);

        var messages = await readStore.GetMessagesByRoomAsync(roomId, 100, null, ct);

        messages.Should().HaveCount(100);
        counter.SelectQueryCount.Should().BeLessThanOrEqualTo(3);
    }

    [Fact(DisplayName = "PHASE3: Calendar 500-event load executes <= 2 SQL queries")]
    public async Task Calendar_500_Event_Load_Should_Execute_At_Most_Two_Queries()
    {
        var ct = TestContext.Current.CancellationToken;

        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync(ct);

        var counter = new SelectQueryCounterInterceptor();
        var options = new DbContextOptionsBuilder<CalendarDbContext>()
            .UseSqlite(connection)
            .AddInterceptors(counter)
            .Options;

        await using var context = new CalendarDbContext(options, CreateOrganizationContext());
        await context.Database.ExecuteSqlRawAsync(
            """
            CREATE TABLE CalendarEvents (
                Id TEXT NOT NULL PRIMARY KEY,
                Id1 TEXT NOT NULL,
                CreatorId TEXT NOT NULL,
                Title TEXT NOT NULL,
                Description TEXT NULL,
                StartTime TEXT NOT NULL,
                EndTime TEXT NOT NULL,
                EventType TEXT NOT NULL,
                Location TEXT NULL,
                IsAllDay INTEGER NOT NULL,
                CreatedAt TEXT NOT NULL,
                UpdatedAt TEXT NULL,
                DeletedAt TEXT NULL,
                IsDeleted INTEGER NOT NULL DEFAULT 0,
                RowVersion BLOB NOT NULL DEFAULT X'00'
            );

            CREATE TABLE EventAttendees (
                Id TEXT NOT NULL PRIMARY KEY,
                CalendarEventId_FK TEXT NOT NULL,
                UserId TEXT NOT NULL,
                ResponseStatus TEXT NOT NULL,
                AddedAt TEXT NOT NULL,
                RespondedAt TEXT NULL,
                CreatedAt TEXT NOT NULL,
                UpdatedAt TEXT NULL,
                DeletedAt TEXT NULL,
                IsDeleted INTEGER NOT NULL DEFAULT 0,
                RowVersion BLOB NOT NULL DEFAULT X'00'
            );
            """,
            ct);

        var targetUserId = Guid.NewGuid();
        var creatorId = Guid.NewGuid();
        var now = DateTime.UtcNow;

        for (var i = 0; i < 250; i++)
        {
            var creatorEventId = Guid.NewGuid();
            await context.Database.ExecuteSqlInterpolatedAsync(
                $"""
                INSERT INTO CalendarEvents (
                    Id, Id1, CreatorId, Title, Description, StartTime, EndTime,
                    EventType, Location, IsAllDay, CreatedAt, UpdatedAt)
                VALUES (
                    {creatorEventId}, {creatorEventId}, {targetUserId}, {$"creator-event-{i}"}, {null}, {now.AddDays(i)}, {now.AddDays(i).AddHours(1)},
                    {"Meeting"}, {null}, {0}, {now}, {null});
                """,
                ct);

            var attendeeEventId = Guid.NewGuid();
            await context.Database.ExecuteSqlInterpolatedAsync(
                $"""
                INSERT INTO CalendarEvents (
                    Id, Id1, CreatorId, Title, Description, StartTime, EndTime,
                    EventType, Location, IsAllDay, CreatedAt, UpdatedAt)
                VALUES (
                    {attendeeEventId}, {attendeeEventId}, {creatorId}, {$"attendee-event-{i}"}, {null}, {now.AddDays(i)}, {now.AddDays(i).AddHours(2)},
                    {"Meeting"}, {null}, {0}, {now}, {null});
                """,
                ct);

            await context.Database.ExecuteSqlInterpolatedAsync(
                $"""
                INSERT INTO EventAttendees (
                    Id, CalendarEventId_FK, UserId, ResponseStatus, AddedAt, RespondedAt, CreatedAt)
                VALUES (
                    {Guid.NewGuid()}, {attendeeEventId}, {targetUserId}, {"Pending"}, {now}, {null}, {now});
                """,
                ct);
        }

        counter.Reset();

        var repository = new CalendarEventRepository(context);

        var events = await repository.GetByUserIdAsync(
            targetUserId,
            now.AddDays(-1),
            now.AddDays(400),
            ct);

        events.Should().HaveCount(500);
        counter.SelectQueryCount.Should().BeLessThanOrEqualTo(2);
    }

    private sealed class SelectQueryCounterInterceptor : DbCommandInterceptor
    {
        private int _selectQueryCount;

        public int SelectQueryCount => _selectQueryCount;

        public void Reset() => Interlocked.Exchange(ref _selectQueryCount, 0);

        public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
            DbCommand command,
            CommandEventData eventData,
            InterceptionResult<DbDataReader> result,
            CancellationToken cancellationToken = default)
        {
            if (command.CommandText.TrimStart().StartsWith("SELECT", StringComparison.OrdinalIgnoreCase))
            {
                Interlocked.Increment(ref _selectQueryCount);
            }

            return base.ReaderExecutingAsync(command, eventData, result, cancellationToken);
        }
    }

    private static IOrganizationContext CreateOrganizationContext()
    {
        var ctx = Substitute.For<IOrganizationContext>();
        ctx.OrganizationId.Returns((Guid?)null);
        ctx.HasOrganizationContext.Returns(false);
        return ctx;
    }
}
