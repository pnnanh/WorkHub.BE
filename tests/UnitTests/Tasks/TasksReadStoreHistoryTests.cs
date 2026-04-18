using FluentAssertions;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using NSubstitute;
using SharedKernel.Domain.Enums;
using SharedKernel.Interfaces;
using global::Tasks.Infrastructure.EF;
using global::Tasks.Infrastructure.ReadStores;

namespace UnitTests.Tasks;

public class TasksReadStoreHistoryTests
{
    [Fact(DisplayName = "TASKS-P1-HISTMAP-01 GetHistoryAsync should map task/comment timeline in chronological order")]
    public async Task GetHistoryAsync_ShouldMapTimelineInChronologicalOrder()
    {
        var cancellationToken = TestContext.Current.CancellationToken;

        await using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync(cancellationToken);

        var options = new DbContextOptionsBuilder<TasksDbContext>()
            .UseSqlite(connection)
            .Options;

        var taskId = Guid.Empty;
        var commentUserId = Guid.NewGuid();
        var baseTime = new DateTime(2026, 4, 10, 8, 0, 0, DateTimeKind.Utc);

        await using (var seedContext = new TasksDbContext(options, Substitute.For<IOrganizationContext>()))
        {
            await seedContext.Database.EnsureCreatedAsync(cancellationToken);

            taskId = Guid.NewGuid();
            var organizationId = Guid.NewGuid();
            var creatorId = Guid.NewGuid();
            var teamId = Guid.NewGuid();
            var rowVersion = new byte[] { 1 };

                await seedContext.Database.ExecuteSqlInterpolatedAsync($@"
INSERT INTO Tasks (Id1, OrganizationId, TeamId, Description, Status, Priority, CreatorId, AssigneeId, DueDate, ReminderAt, CompletedAt, Id, Title, IsDeleted, DeletedAt, CreatedAt, UpdatedAt, RowVersion)
        VALUES ({taskId}, {organizationId}, {teamId}, {"desc"}, {"ToDo"}, {"High"}, {creatorId}, {creatorId}, {baseTime.AddDays(1)}, {null}, {null}, {taskId}, {"History Mapping Task"}, {false}, {null}, {baseTime}, {baseTime.AddMinutes(40)}, {rowVersion});", cancellationToken);

                await seedContext.Database.ExecuteSqlInterpolatedAsync($@"
INSERT INTO TaskComments (Id, UserId, Content, CreatedAt, EditedAt, IsEdited, DeletedAt, TaskId_FK, IsDeleted, UpdatedAt)
        VALUES ({Guid.NewGuid()}, {commentUserId}, {"Edited note"}, {baseTime.AddMinutes(10)}, {baseTime.AddMinutes(20)}, {true}, {baseTime.AddMinutes(30)}, {taskId}, {false}, {baseTime.AddMinutes(30)});", cancellationToken);
        }

        await using (var queryContext = new TasksDbContext(options, Substitute.For<IOrganizationContext>()))
        {
            var userIdentityIntegrationService = Substitute.For<IUserIdentityIntegrationService>();
            var readStore = new TasksReadStore(queryContext, userIdentityIntegrationService);
            var history = await readStore.GetHistoryAsync(taskId, cancellationToken);

            history.Should().HaveCount(5);
            history.Select(h => h.Action).Should().Equal(
                "TaskCreated",
                "CommentAdded",
                "CommentEdited",
                "CommentDeleted",
                "TaskUpdated");

            history.Should().BeInAscendingOrder(h => h.ChangedAt);
            history.Should().OnlyContain(h => h.TaskId == taskId);

            var added = history.Single(h => h.Action == "CommentAdded");
            added.NewValue.Should().Be("Edited note");

            var deleted = history.Single(h => h.Action == "CommentDeleted");
            deleted.OldValue.Should().Be("Edited note");
            deleted.NewValue.Should().BeNull();
        }
    }

    [Fact(DisplayName = "TASKS-P1-HISTMAP-02 GetHistoryAsync should return empty list for missing task")]
    public async Task GetHistoryAsync_ShouldReturnEmpty_WhenTaskMissing()
    {
        var cancellationToken = TestContext.Current.CancellationToken;

        await using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync(cancellationToken);

        var options = new DbContextOptionsBuilder<TasksDbContext>()
            .UseSqlite(connection)
            .Options;

        await using var context = new TasksDbContext(options, Substitute.For<IOrganizationContext>());
        await context.Database.EnsureCreatedAsync(cancellationToken);
        var userIdentityIntegrationService = Substitute.For<IUserIdentityIntegrationService>();
        var readStore = new TasksReadStore(context, userIdentityIntegrationService);

        var history = await readStore.GetHistoryAsync(Guid.NewGuid(), cancellationToken);

        history.Should().BeEmpty();
    }
}
