using FluentAssertions;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using NSubstitute;
using SharedKernel.Domain.Enums;
using SharedKernel.Interfaces;
using Teams.Infrastructure.EF;
using Teams.Infrastructure.ReadStores;

namespace UnitTests.Teams;

public class TeamsReadStoreUserMappingTests
{
    [Fact(DisplayName = "TEAMS-P1-RS-01 GetTeamsAsync should map lead names from user integration service")]
    public async Task GetTeamsAsync_ShouldMapLeadName()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var leadId = Guid.NewGuid();

        await using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync(cancellationToken);

        var options = new DbContextOptionsBuilder<TeamsDbContext>()
            .UseSqlite(connection)
            .Options;

        await using (var seedContext = new TeamsDbContext(options, Substitute.For<IOrganizationContext>()))
        {
            await seedContext.Database.EnsureCreatedAsync(cancellationToken);

            var teamId = Guid.NewGuid();
            var organizationId = Guid.NewGuid();
            var createdAt = DateTime.UtcNow;
            var rowVersion = new byte[] { 1 };

                await seedContext.Database.ExecuteSqlInterpolatedAsync($@"
INSERT INTO Teams (Id1, OrganizationId, Description, LeadId, Status, Id, Name, IsDeleted, DeletedAt, CreatedAt, UpdatedAt, RowVersion)
        VALUES ({teamId}, {organizationId}, {"Core platform"}, {leadId}, {"Active"}, {teamId}, {"Platform"}, {false}, {null}, {createdAt}, {null}, {rowVersion});", cancellationToken);

                await seedContext.Database.ExecuteSqlInterpolatedAsync($@"
INSERT INTO TeamMembers (Id, UserId, Role, JoinedAt, TeamId_FK, IsDeleted, DeletedAt, CreatedAt, UpdatedAt)
        VALUES ({Guid.NewGuid()}, {leadId}, {"Lead"}, {createdAt}, {teamId}, {false}, {null}, {createdAt}, {null});", cancellationToken);
        }

        var users = Substitute.For<IUserIdentityIntegrationService>();
        users.GetByIdAsync(leadId, Arg.Any<CancellationToken>())
            .Returns(new IntegrationUserInfo(
                leadId,
                "lead@workhub.local",
                "Lena",
                "Ng",
                UserStatus.Active));

        await using (var queryContext = new TeamsDbContext(options, Substitute.For<IOrganizationContext>()))
        {
            var readStore = new TeamsReadStore(queryContext, users);

            var result = await readStore.GetTeamsAsync(null, 1, 10, cancellationToken);

            result.Items.Should().ContainSingle();
            result.Items[0].LeadName.Should().Be("Lena Ng");
        }
    }

    [Fact(DisplayName = "TEAMS-P1-RS-02 GetMembersAsync should map member name and email")]
    public async Task GetMembersAsync_ShouldMapMemberUserInfo()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var leadId = Guid.NewGuid();
        var memberId = Guid.NewGuid();

        await using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync(cancellationToken);

        var options = new DbContextOptionsBuilder<TeamsDbContext>()
            .UseSqlite(connection)
            .Options;

        Guid teamId;

        await using (var seedContext = new TeamsDbContext(options, Substitute.For<IOrganizationContext>()))
        {
            await seedContext.Database.EnsureCreatedAsync(cancellationToken);

            teamId = Guid.NewGuid();
            var organizationId = Guid.NewGuid();
            var createdAt = DateTime.UtcNow;
            var rowVersion = new byte[] { 1 };

                await seedContext.Database.ExecuteSqlInterpolatedAsync($@"
INSERT INTO Teams (Id1, OrganizationId, Description, LeadId, Status, Id, Name, IsDeleted, DeletedAt, CreatedAt, UpdatedAt, RowVersion)
        VALUES ({teamId}, {organizationId}, {"Collaboration team"}, {leadId}, {"Active"}, {teamId}, {"Collab"}, {false}, {null}, {createdAt}, {null}, {rowVersion});", cancellationToken);

                await seedContext.Database.ExecuteSqlInterpolatedAsync($@"
INSERT INTO TeamMembers (Id, UserId, Role, JoinedAt, TeamId_FK, IsDeleted, DeletedAt, CreatedAt, UpdatedAt)
        VALUES ({Guid.NewGuid()}, {leadId}, {"Lead"}, {createdAt}, {teamId}, {false}, {null}, {createdAt}, {null});", cancellationToken);

                await seedContext.Database.ExecuteSqlInterpolatedAsync($@"
INSERT INTO TeamMembers (Id, UserId, Role, JoinedAt, TeamId_FK, IsDeleted, DeletedAt, CreatedAt, UpdatedAt)
        VALUES ({Guid.NewGuid()}, {memberId}, {"Member"}, {createdAt.AddMinutes(1)}, {teamId}, {false}, {null}, {createdAt.AddMinutes(1)}, {null});", cancellationToken);
        }

        var users = Substitute.For<IUserIdentityIntegrationService>();
        users.GetByIdAsync(leadId, Arg.Any<CancellationToken>())
            .Returns(new IntegrationUserInfo(
                leadId,
                "lead@workhub.local",
                "Lead",
                "User",
                UserStatus.Active));

        users.GetByIdAsync(memberId, Arg.Any<CancellationToken>())
            .Returns(new IntegrationUserInfo(
                memberId,
                "member@workhub.local",
                "Mia",
                "Tran",
                UserStatus.Active));

        await using (var queryContext = new TeamsDbContext(options, Substitute.For<IOrganizationContext>()))
        {
            var readStore = new TeamsReadStore(queryContext, users);

            var result = await readStore.GetMembersAsync(teamId, 1, 10, cancellationToken);

            result.Items.Should().ContainSingle(m => m.UserId == leadId && m.UserName == "Lead User" && m.Email == "lead@workhub.local");
            result.Items.Should().ContainSingle(m => m.UserId == memberId && m.UserName == "Mia Tran" && m.Email == "member@workhub.local");
        }
    }
}
