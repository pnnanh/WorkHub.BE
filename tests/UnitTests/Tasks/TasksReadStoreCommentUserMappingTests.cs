using FluentAssertions;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using NSubstitute;
using SharedKernel.Domain.Enums;
using SharedKernel.Interfaces;
using global::Tasks.Infrastructure.EF;
using global::Tasks.Infrastructure.ReadStores;

namespace UnitTests.Tasks;

public class TasksReadStoreCommentUserMappingTests
{
    [Fact(DisplayName = "TASKS-P1-COMMENTMAP-01 GetCommentsAsync should map user name from identity service")]
    public async Task GetCommentsAsync_ShouldMapUserDisplayName()
    {
        var cancellationToken = TestContext.Current.CancellationToken;

        await using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync(cancellationToken);

        var options = new DbContextOptionsBuilder<TasksDbContext>()
            .UseSqlite(connection)
            .Options;

        var taskId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var utcNow = DateTime.UtcNow;

        var orgContext = Substitute.For<IOrganizationContext>();
        orgContext.HasOrganizationContext.Returns(false);

        await using (var seedContext = new TasksDbContext(options, orgContext))
        {
            await seedContext.Database.EnsureCreatedAsync(cancellationToken);

            var rowVersion = new byte[] { 1 };
            await seedContext.Database.ExecuteSqlInterpolatedAsync($@"
INSERT INTO Tasks (Id1, OrganizationId, TeamId, Description, Status, Priority, CreatorId, AssigneeId, DueDate, ReminderAt, CompletedAt, Id, Title, IsDeleted, DeletedAt, CreatedAt, UpdatedAt, RowVersion)
VALUES ({taskId}, {Guid.NewGuid()}, {Guid.NewGuid()}, {"desc"}, {"ToDo"}, {"Normal"}, {userId}, {userId}, {utcNow.AddDays(1)}, {null}, {null}, {taskId}, {"Comment Mapping Task"}, {false}, {null}, {utcNow}, {utcNow}, {rowVersion});", cancellationToken);

            await seedContext.Database.ExecuteSqlInterpolatedAsync($@"
INSERT INTO TaskComments (Id, UserId, Content, CreatedAt, EditedAt, IsEdited, DeletedAt, TaskId_FK, IsDeleted, UpdatedAt)
VALUES ({Guid.NewGuid()}, {userId}, {"first"}, {utcNow}, {null}, {false}, {null}, {taskId}, {false}, {utcNow});", cancellationToken);
        }

        await using (var queryContext = new TasksDbContext(options, orgContext))
        {
            var userIdentityIntegrationService = Substitute.For<IUserIdentityIntegrationService>();
            userIdentityIntegrationService.GetByIdAsync(userId, Arg.Any<CancellationToken>())
                .Returns(new IntegrationUserInfo(
                    userId,
                    "mina.phan@workhub.local",
                    "Mina",
                    "Phan",
                    UserStatus.Active));

            var readStore = new TasksReadStore(queryContext, userIdentityIntegrationService);
            var comments = await readStore.GetCommentsAsync(taskId, 1, 10, cancellationToken);

            comments.Items.Should().ContainSingle();
            comments.Items[0].UserId.Should().Be(userId);
            comments.Items[0].UserName.Should().Be("Mina Phan");
        }
    }

    [Fact(DisplayName = "TASKS-P1-COMMENTMAP-02 GetCommentsAsync should fallback to email when name empty")]
    public async Task GetCommentsAsync_ShouldFallbackToEmail_WhenNameEmpty()
    {
        var cancellationToken = TestContext.Current.CancellationToken;

        await using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync(cancellationToken);

        var options = new DbContextOptionsBuilder<TasksDbContext>()
            .UseSqlite(connection)
            .Options;

        var taskId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var utcNow = DateTime.UtcNow;

        var orgContext2 = Substitute.For<IOrganizationContext>();
        orgContext2.HasOrganizationContext.Returns(false);

        await using (var seedContext = new TasksDbContext(options, orgContext2))
        {
            await seedContext.Database.EnsureCreatedAsync(cancellationToken);

            var rowVersion = new byte[] { 1 };
            await seedContext.Database.ExecuteSqlInterpolatedAsync($@"
INSERT INTO Tasks (Id1, OrganizationId, TeamId, Description, Status, Priority, CreatorId, AssigneeId, DueDate, ReminderAt, CompletedAt, Id, Title, IsDeleted, DeletedAt, CreatedAt, UpdatedAt, RowVersion)
VALUES ({taskId}, {Guid.NewGuid()}, {Guid.NewGuid()}, {"desc"}, {"ToDo"}, {"Normal"}, {userId}, {userId}, {utcNow.AddDays(1)}, {null}, {null}, {taskId}, {"Comment Mapping Task"}, {false}, {null}, {utcNow}, {utcNow}, {rowVersion});", cancellationToken);

            await seedContext.Database.ExecuteSqlInterpolatedAsync($@"
INSERT INTO TaskComments (Id, UserId, Content, CreatedAt, EditedAt, IsEdited, DeletedAt, TaskId_FK, IsDeleted, UpdatedAt)
VALUES ({Guid.NewGuid()}, {userId}, {"first"}, {utcNow}, {null}, {false}, {null}, {taskId}, {false}, {utcNow});", cancellationToken);
        }

        await using (var queryContext = new TasksDbContext(options, orgContext2))
        {
            var userIdentityIntegrationService = Substitute.For<IUserIdentityIntegrationService>();
            userIdentityIntegrationService.GetByIdAsync(userId, Arg.Any<CancellationToken>())
                .Returns(new IntegrationUserInfo(
                    userId,
                    "fallback.name@workhub.local",
                    string.Empty,
                    string.Empty,
                    UserStatus.Active));

            var readStore = new TasksReadStore(queryContext, userIdentityIntegrationService);
            var comments = await readStore.GetCommentsAsync(taskId, 1, 10, cancellationToken);

            comments.Items.Should().ContainSingle();
            comments.Items[0].UserName.Should().Be("fallback.name@workhub.local");
        }
    }
}
