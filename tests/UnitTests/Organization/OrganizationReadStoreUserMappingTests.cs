using FluentAssertions;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using NSubstitute;
using Organization.Infrastructure.EF;
using Organization.Infrastructure.ReadStores;
using SharedKernel.Domain.Enums;
using SharedKernel.Interfaces;

namespace UnitTests.Organization;

public class OrganizationReadStoreUserMappingTests
{
    [Fact(DisplayName = "ORG-P1-RS-01 GetMembersAsync should map user name and email")]
    public async Task GetMembersAsync_ShouldMapUserIdentityFields()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var ownerId = Guid.NewGuid();
        var memberId = Guid.NewGuid();
        var now = DateTime.UtcNow;

        await using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync(cancellationToken);

        var options = new DbContextOptionsBuilder<OrganizationDbContext>()
            .UseSqlite(connection)
            .Options;

        Guid organizationId;

        await using (var seedContext = new OrganizationDbContext(options))
        {
            await seedContext.Database.EnsureCreatedAsync(cancellationToken);

            organizationId = Guid.NewGuid();
            var rowVersion = new byte[] { 1 };

            await seedContext.Database.ExecuteSqlInterpolatedAsync($@"
INSERT INTO Organizations (Id1, Description, Industry, LogoUrl, Status, Id, Name, IsDeleted, DeletedAt, CreatedAt, UpdatedAt, RowVersion)
VALUES ({organizationId}, {"desc"}, {"Software"}, {null}, {"Active"}, {organizationId}, {"Core Org"}, {false}, {null}, {now}, {null}, {rowVersion});", cancellationToken);

            await seedContext.Database.ExecuteSqlInterpolatedAsync($@"
INSERT INTO OrganizationMembers (Id, UserId, Role, JoinedAt, OrganizationId_FK, IsDeleted, DeletedAt, CreatedAt, UpdatedAt)
VALUES ({Guid.NewGuid()}, {ownerId}, {"Owner"}, {now}, {organizationId}, {false}, {null}, {now}, {null});", cancellationToken);

            await seedContext.Database.ExecuteSqlInterpolatedAsync($@"
INSERT INTO OrganizationMembers (Id, UserId, Role, JoinedAt, OrganizationId_FK, IsDeleted, DeletedAt, CreatedAt, UpdatedAt)
VALUES ({Guid.NewGuid()}, {memberId}, {"Member"}, {now.AddMinutes(1)}, {organizationId}, {false}, {null}, {now.AddMinutes(1)}, {null});", cancellationToken);
        }

        var users = Substitute.For<IUserIdentityIntegrationService>();
        var teamStats = Substitute.For<ITeamStatisticsIntegrationService>();
        users.GetByIdAsync(ownerId, Arg.Any<CancellationToken>())
            .Returns(new IntegrationUserInfo(ownerId, "owner@workhub.local", "Lena", "Ng", UserStatus.Active));
        users.GetByIdAsync(memberId, Arg.Any<CancellationToken>())
            .Returns(new IntegrationUserInfo(memberId, "member@workhub.local", "Mia", "Tran", UserStatus.Active));

        await using (var queryContext = new OrganizationDbContext(options))
        {
            var readStore = new OrganizationReadStore(queryContext, users, teamStats);

            var result = await readStore.GetMembersAsync(organizationId, 1, 10, cancellationToken);

            result.Items.Should().ContainSingle(x => x.UserId == ownerId && x.UserName == "Lena Ng" && x.Email == "owner@workhub.local");
            result.Items.Should().ContainSingle(x => x.UserId == memberId && x.UserName == "Mia Tran" && x.Email == "member@workhub.local");
        }
    }

    [Fact(DisplayName = "ORG-P1-RS-02 GetPendingInvitationsAsync should map invitedByName")]
    public async Task GetPendingInvitationsAsync_ShouldMapInvitedByName()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var ownerId = Guid.NewGuid();
        var now = DateTime.UtcNow;

        await using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync(cancellationToken);

        var options = new DbContextOptionsBuilder<OrganizationDbContext>()
            .UseSqlite(connection)
            .Options;

        Guid organizationId;

        await using (var seedContext = new OrganizationDbContext(options))
        {
            await seedContext.Database.EnsureCreatedAsync(cancellationToken);

            organizationId = Guid.NewGuid();
            var invitationId = Guid.NewGuid();
            var rowVersion = new byte[] { 1 };

            await seedContext.Database.ExecuteSqlInterpolatedAsync($@"
INSERT INTO Organizations (Id1, Description, Industry, LogoUrl, Status, Id, Name, IsDeleted, DeletedAt, CreatedAt, UpdatedAt, RowVersion)
VALUES ({organizationId}, {"desc"}, {"Software"}, {null}, {"Active"}, {organizationId}, {"Invite Org"}, {false}, {null}, {now}, {null}, {rowVersion});", cancellationToken);

            await seedContext.Database.ExecuteSqlInterpolatedAsync($@"
INSERT INTO OrganizationMembers (Id, UserId, Role, JoinedAt, OrganizationId_FK, IsDeleted, DeletedAt, CreatedAt, UpdatedAt)
VALUES ({Guid.NewGuid()}, {ownerId}, {"Owner"}, {now}, {organizationId}, {false}, {null}, {now}, {null});", cancellationToken);

            await seedContext.Database.ExecuteSqlInterpolatedAsync($@"
INSERT INTO Invitations (Id, Email, InvitedByUserId, Role, Status, ExpiresAt, ResendCount, OrganizationId_FK, IsDeleted, DeletedAt, CreatedAt, UpdatedAt)
VALUES ({invitationId}, {"invitee@workhub.local"}, {ownerId}, {"Member"}, {"Pending"}, {now.AddDays(7)}, {0}, {organizationId}, {false}, {null}, {now}, {null});", cancellationToken);
        }

        var users = Substitute.For<IUserIdentityIntegrationService>();
        var teamStats = Substitute.For<ITeamStatisticsIntegrationService>();
        users.GetByIdAsync(ownerId, Arg.Any<CancellationToken>())
            .Returns(new IntegrationUserInfo(ownerId, "owner@workhub.local", "Lena", "Ng", UserStatus.Active));

        await using (var queryContext = new OrganizationDbContext(options))
        {
            var readStore = new OrganizationReadStore(queryContext, users, teamStats);

            var result = await readStore.GetPendingInvitationsAsync(organizationId, 1, 10, cancellationToken);

            result.Items.Should().HaveCount(1);
            result.Items[0].InvitedBy.Should().Be(ownerId);
            result.Items[0].InvitedByName.Should().Be("Lena Ng");
        }
    }

    [Fact(DisplayName = "ORG-P1-RS-03 GetOrganizationStatisticsAsync should include active teams and pending invitations")]
    public async Task GetOrganizationStatisticsAsync_ShouldIncludeActiveTeamsAndPendingInvitations()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var ownerId = Guid.NewGuid();
        var now = DateTime.UtcNow;

        await using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync(cancellationToken);

        var options = new DbContextOptionsBuilder<OrganizationDbContext>()
            .UseSqlite(connection)
            .Options;

        var organizationId = Guid.NewGuid();

        await using (var seedContext = new OrganizationDbContext(options))
        {
            await seedContext.Database.EnsureCreatedAsync(cancellationToken);

            var rowVersion = new byte[] { 1 };

            await seedContext.Database.ExecuteSqlInterpolatedAsync($@"
INSERT INTO Organizations (Id1, Description, Industry, LogoUrl, Status, Id, Name, IsDeleted, DeletedAt, CreatedAt, UpdatedAt, RowVersion)
VALUES ({organizationId}, {"desc"}, {"Software"}, {null}, {"Active"}, {organizationId}, {"Stats Org"}, {false}, {null}, {now}, {null}, {rowVersion});", cancellationToken);

            await seedContext.Database.ExecuteSqlInterpolatedAsync($@"
INSERT INTO OrganizationMembers (Id, UserId, Role, JoinedAt, OrganizationId_FK, IsDeleted, DeletedAt, CreatedAt, UpdatedAt)
VALUES ({Guid.NewGuid()}, {ownerId}, {"Owner"}, {now}, {organizationId}, {false}, {null}, {now}, {null});", cancellationToken);

            await seedContext.Database.ExecuteSqlInterpolatedAsync($@"
INSERT INTO Invitations (Id, Email, InvitedByUserId, Role, Status, ExpiresAt, ResendCount, OrganizationId_FK, IsDeleted, DeletedAt, CreatedAt, UpdatedAt)
VALUES ({Guid.NewGuid()}, {"invitee1@workhub.local"}, {ownerId}, {"Member"}, {"Pending"}, {now.AddDays(2)}, {0}, {organizationId}, {false}, {null}, {now}, {null});", cancellationToken);

            await seedContext.Database.ExecuteSqlInterpolatedAsync($@"
INSERT INTO Invitations (Id, Email, InvitedByUserId, Role, Status, ExpiresAt, ResendCount, OrganizationId_FK, IsDeleted, DeletedAt, CreatedAt, UpdatedAt)
        VALUES ({Guid.NewGuid()}, {"invitee2@workhub.local"}, {ownerId}, {"Member"}, {"Pending"}, {now.AddDays(-1)}, {0}, {organizationId}, {false}, {null}, {now}, {null});", cancellationToken);
        }

        var users = Substitute.For<IUserIdentityIntegrationService>();
        var teamStats = Substitute.For<ITeamStatisticsIntegrationService>();
        teamStats.GetActiveTeamsCountByOrganizationAsync(organizationId, Arg.Any<CancellationToken>())
            .Returns(3);

        await using (var queryContext = new OrganizationDbContext(options))
        {
            var readStore = new OrganizationReadStore(queryContext, users, teamStats);

            var result = await readStore.GetOrganizationStatisticsAsync(organizationId, cancellationToken);

            result.TotalMembers.Should().Be(1);
            result.ActiveMembers.Should().Be(1);
            result.TotalTeams.Should().Be(3);
            result.PendingInvitations.Should().Be(1);
        }
    }
}
