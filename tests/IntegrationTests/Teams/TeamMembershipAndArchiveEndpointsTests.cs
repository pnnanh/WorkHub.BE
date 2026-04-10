using BuildingBlocks.Results;
using FluentAssertions;
using IntegrationTests.Testing;
using System.Net;
using Teams.Application.Commands.AddTeamMember;
using Teams.Application.Commands.ArchiveTeam;
using Teams.Application.Commands.UnarchiveTeam;

namespace IntegrationTests.Teams;

public class TeamMembershipAndArchiveEndpointsTests
{
    [Fact(DisplayName = "TEAMS-INT-01 Add member rejects non-organization member")]
    public async Task AddMember_ShouldReject_WhenUserIsNotOrgMember()
    {
        var teamId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        await using var factory = new TestWebApplicationFactory(request => request switch
        {
            AddTeamMemberCommand command when command.TeamId == teamId && command.UserId == userId
                => Result.Failure(Error.Validation("Team.UserNotOrganizationMember", "User must be a member of the organization")),
            _ => throw new InvalidOperationException("Unexpected request")
        });

        using var client = factory.CreateClient();
        var response = await client.PostAsJsonAsyncCt($"/api/v1/teams/{teamId}/members", new
        {
            teamId,
            userId
        });

        var body = await response.Content.ReadAsStringAsyncCt();
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        body.Should().Contain("Team.UserNotOrganizationMember");
    }

    [Fact(DisplayName = "TEAMS-INT-02 Archive endpoint dispatches command")]
    public async Task ArchiveTeam_ShouldReturnNoContent()
    {
        var teamId = Guid.NewGuid();

        await using var factory = new TestWebApplicationFactory(request => request switch
        {
            ArchiveTeamCommand command when command.TeamId == teamId => Result.Success(),
            _ => throw new InvalidOperationException("Unexpected request")
        });

        using var client = factory.CreateClient();
        var response = await client.DeleteAsyncCt($"/api/v1/teams/{teamId}");

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    [Fact(DisplayName = "TEAMS-INT-03 Unarchive endpoint dispatches command")]
    public async Task UnarchiveTeam_ShouldReturnNoContent()
    {
        var teamId = Guid.NewGuid();

        await using var factory = new TestWebApplicationFactory(request => request switch
        {
            UnarchiveTeamCommand command when command.TeamId == teamId => Result.Success(),
            _ => throw new InvalidOperationException("Unexpected request")
        });

        using var client = factory.CreateClient();
        var response = await client.PutAsyncCt($"/api/v1/teams/{teamId}/unarchive", null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }
}
