using FluentAssertions;
using SharedKernel.Domain.Enums;
using TeamAggregate = Teams.Domain.Aggregates.Team;

namespace UnitTests.Teams;

public class TeamTests
{
    [Fact(DisplayName = "TEAMS-P0-02 Team lead should be member on create")]
    public void Create_ShouldAddLeadAsMember()
    {
        var leadId = Guid.NewGuid();

        var result = TeamAggregate.Create(Guid.NewGuid(), "Core Team", "desc", leadId, DateTime.UtcNow);

        result.IsSuccess.Should().BeTrue();
        result.Value.Members.Should().ContainSingle(m => m.UserId == leadId && m.Role == TeamMemberRole.Lead);
    }

    [Fact(DisplayName = "TEAMS-P0-03 Add member requires lead permission")]
    public void AddMember_ShouldFail_WhenRequesterIsNotLead()
    {
        var leadId = Guid.NewGuid();
        var team = TeamAggregate.Create(Guid.NewGuid(), "Core Team", "desc", leadId, DateTime.UtcNow).Value;

        var result = team.AddMember(Guid.NewGuid(), Guid.NewGuid(), DateTime.UtcNow);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Team.InsufficientPermissions");
    }

    [Fact(DisplayName = "TEAMS-P0-03 Add member should reject duplicates")]
    public void AddMember_ShouldFail_WhenMemberAlreadyExists()
    {
        var leadId = Guid.NewGuid();
        var memberId = Guid.NewGuid();
        var team = TeamAggregate.Create(Guid.NewGuid(), "Core Team", "desc", leadId, DateTime.UtcNow).Value;
        team.AddMember(memberId, leadId, DateTime.UtcNow).IsSuccess.Should().BeTrue();

        var result = team.AddMember(memberId, leadId, DateTime.UtcNow);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Team.MemberAlreadyExists");
    }

    [Fact(DisplayName = "TEAMS-P0-04 Remove member cannot remove lead")]
    public void RemoveMember_ShouldFail_WhenRemovingLead()
    {
        var leadId = Guid.NewGuid();
        var team = TeamAggregate.Create(Guid.NewGuid(), "Core Team", "desc", leadId, DateTime.UtcNow).Value;

        var result = team.RemoveMember(leadId, leadId);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Team.CannotRemoveLead");
    }

    [Fact(DisplayName = "TEAMS-P0-04 Remove member should fail when member not found")]
    public void RemoveMember_ShouldFail_WhenMemberNotFound()
    {
        var leadId = Guid.NewGuid();
        var team = TeamAggregate.Create(Guid.NewGuid(), "Core Team", "desc", leadId, DateTime.UtcNow).Value;

        var result = team.RemoveMember(Guid.NewGuid(), leadId);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Team.MemberNotFound");
    }

    [Fact(DisplayName = "TEAMS-P0-05 Transfer lead requires new lead to be member")]
    public void TransferLead_ShouldFail_WhenNewLeadIsNotMember()
    {
        var leadId = Guid.NewGuid();
        var team = TeamAggregate.Create(Guid.NewGuid(), "Core Team", "desc", leadId, DateTime.UtcNow).Value;

        var result = team.TransferLead(Guid.NewGuid(), leadId);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Team.NewLeadNotMember");
    }

    [Fact(DisplayName = "TEAMS-P0-05 Transfer lead requires current lead permission")]
    public void TransferLead_ShouldFail_WhenRequesterIsNotCurrentLead()
    {
        var leadId = Guid.NewGuid();
        var memberId = Guid.NewGuid();
        var team = TeamAggregate.Create(Guid.NewGuid(), "Core Team", "desc", leadId, DateTime.UtcNow).Value;
        team.AddMember(memberId, leadId, DateTime.UtcNow).IsSuccess.Should().BeTrue();

        var result = team.TransferLead(memberId, Guid.NewGuid());

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Team.InsufficientPermissions");
    }

    [Fact(DisplayName = "TEAMS-P0-05 Transfer lead should update lead role")]
    public void TransferLead_ShouldSucceed_WhenNewLeadIsMember()
    {
        var leadId = Guid.NewGuid();
        var newLeadId = Guid.NewGuid();
        var team = TeamAggregate.Create(Guid.NewGuid(), "Core Team", "desc", leadId, DateTime.UtcNow).Value;
        team.AddMember(newLeadId, leadId, DateTime.UtcNow);

        var result = team.TransferLead(newLeadId, leadId);

        result.IsSuccess.Should().BeTrue();
        team.LeadId.Should().Be(newLeadId);
        team.Members.Should().ContainSingle(m => m.UserId == newLeadId && m.Role == TeamMemberRole.Lead);
        team.Members.Should().ContainSingle(m => m.UserId == leadId && m.Role == TeamMemberRole.Member);
    }

    [Fact(DisplayName = "TEAMS-P1-TR-01 Transfer lead should demote old lead to member")]
    public void TransferLead_ShouldDemoteOldLead_WhenTransferSucceeds()
    {
        var leadId = Guid.NewGuid();
        var newLeadId = Guid.NewGuid();
        var team = TeamAggregate.Create(Guid.NewGuid(), "Core Team", "desc", leadId, DateTime.UtcNow).Value;
        team.AddMember(newLeadId, leadId, DateTime.UtcNow).IsSuccess.Should().BeTrue();

        var result = team.TransferLead(newLeadId, leadId);

        result.IsSuccess.Should().BeTrue();
        team.Members.Should().ContainSingle(m => m.UserId == leadId && m.Role == TeamMemberRole.Member);
        team.Members.Should().ContainSingle(m => m.UserId == newLeadId && m.Role == TeamMemberRole.Lead);
    }

    [Fact(DisplayName = "TEAMS-P0-06 Archive team requires lead permission")]
    public void Archive_ShouldFail_WhenRequesterIsNotLead()
    {
        var leadId = Guid.NewGuid();
        var team = TeamAggregate.Create(Guid.NewGuid(), "Core Team", "desc", leadId, DateTime.UtcNow).Value;

        var result = team.Archive(Guid.NewGuid());

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Team.InsufficientPermissions");
    }

    [Fact(DisplayName = "TEAMS-P0-06 Add member should fail when team is archived")]
    public void AddMember_ShouldFail_WhenTeamArchived()
    {
        var leadId = Guid.NewGuid();
        var team = TeamAggregate.Create(Guid.NewGuid(), "Core Team", "desc", leadId, DateTime.UtcNow).Value;
        team.Archive(leadId).IsSuccess.Should().BeTrue();

        var result = team.AddMember(Guid.NewGuid(), leadId, DateTime.UtcNow);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Team.Archived");
    }

    [Fact(DisplayName = "TEAMS-P0-06 Remove member should fail when team is archived")]
    public void RemoveMember_ShouldFail_WhenTeamArchived()
    {
        var leadId = Guid.NewGuid();
        var memberId = Guid.NewGuid();
        var team = TeamAggregate.Create(Guid.NewGuid(), "Core Team", "desc", leadId, DateTime.UtcNow).Value;
        team.AddMember(memberId, leadId, DateTime.UtcNow).IsSuccess.Should().BeTrue();
        team.Archive(leadId).IsSuccess.Should().BeTrue();

        var result = team.RemoveMember(memberId, leadId);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Team.Archived");
    }

    [Fact(DisplayName = "TEAMS-P0-06 Archived team cannot be updated")]
    public void Update_ShouldFail_WhenTeamArchived()
    {
        var leadId = Guid.NewGuid();
        var team = TeamAggregate.Create(Guid.NewGuid(), "Core Team", "desc", leadId, DateTime.UtcNow).Value;
        team.Archive(leadId);

        var result = team.Update("Updated Team", "updated");

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Team.Archived");
    }

    [Fact(DisplayName = "TEAMS-P0-06 Archive should fail when team already archived")]
    public void Archive_ShouldFail_WhenAlreadyArchived()
    {
        var leadId = Guid.NewGuid();
        var team = TeamAggregate.Create(Guid.NewGuid(), "Core Team", "desc", leadId, DateTime.UtcNow).Value;
        team.Archive(leadId).IsSuccess.Should().BeTrue();

        var result = team.Archive(leadId);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Team.AlreadyArchived");
    }
}
