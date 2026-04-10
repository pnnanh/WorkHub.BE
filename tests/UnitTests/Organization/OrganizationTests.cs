using FluentAssertions;
using OrgAggregate = Organization.Domain.Aggregates.Organization;
using SharedKernel.Domain.Enums;

namespace UnitTests.Organization;

public class OrganizationTests
{
    [Fact(DisplayName = "ORG-P0-01 Creator should become owner when organization is created")]
    public void Create_ShouldAssignCreatorAsOwner()
    {
        var creatorId = Guid.NewGuid();

        var result = OrgAggregate.Create(
            name: "WorkHub Org",
            description: "desc",
            industry: "Software",
            logoUrl: "https://cdn/logo.png",
            creatorId: creatorId,
            utcNow: DateTime.UtcNow);

        result.IsSuccess.Should().BeTrue();
        result.Value.Status.Should().Be(OrganizationStatus.Active);
        result.Value.Members.Should().ContainSingle(m => m.UserId == creatorId && m.Role == OrganizationMemberRole.Owner);
    }

    [Fact(DisplayName = "ORG-P0-03 Add member requires owner or admin permission")]
    public void AddMember_ShouldFail_WhenRequesterHasNoPermission()
    {
        var ownerId = Guid.NewGuid();
        var memberId = Guid.NewGuid();
        var organization = CreateOrganization(ownerId);

        var result = organization.AddMember(memberId, OrganizationMemberRole.Member, Guid.NewGuid(), DateTime.UtcNow);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Organization.InsufficientPermissions");
    }

    [Fact(DisplayName = "ORG-P0-03 Add member should reject duplicate membership")]
    public void AddMember_ShouldFail_WhenMemberAlreadyExists()
    {
        var ownerId = Guid.NewGuid();
        var memberId = Guid.NewGuid();
        var organization = CreateOrganization(ownerId);
        organization.AddMember(memberId, OrganizationMemberRole.Member, ownerId, DateTime.UtcNow).IsSuccess.Should().BeTrue();

        var result = organization.AddMember(memberId, OrganizationMemberRole.Member, ownerId, DateTime.UtcNow);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Organization.MemberAlreadyExists");
    }

    [Fact(DisplayName = "ORG-P0-03 Add member should fail when organization is archived")]
    public void AddMember_ShouldFail_WhenOrganizationArchived()
    {
        var ownerId = Guid.NewGuid();
        var organization = CreateOrganization(ownerId);
        organization.Archive(ownerId).IsSuccess.Should().BeTrue();

        var result = organization.AddMember(Guid.NewGuid(), OrganizationMemberRole.Member, ownerId, DateTime.UtcNow);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Organization.Archived");
    }

    [Fact(DisplayName = "ORG-P0-04 Remove member should fail when member not found")]
    public void RemoveMember_ShouldFail_WhenMemberNotFound()
    {
        var ownerId = Guid.NewGuid();
        var organization = CreateOrganization(ownerId);

        var result = organization.RemoveMember(Guid.NewGuid(), ownerId);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Organization.MemberNotFound");
    }

    [Fact(DisplayName = "ORG-P0-04 Remove member should fail when removing last owner")]
    public void RemoveMember_ShouldFail_WhenRemovingLastOwner()
    {
        var creatorId = Guid.NewGuid();
        var organization = CreateOrganization(creatorId);

        var result = organization.RemoveMember(creatorId, creatorId);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Organization.LastOwner");
    }

    [Fact(DisplayName = "ORG-P0-05 Only owner can update member role")]
    public void UpdateMemberRole_ShouldFail_WhenRequesterIsNotOwner()
    {
        var ownerId = Guid.NewGuid();
        var adminId = Guid.NewGuid();
        var memberId = Guid.NewGuid();
        var organization = CreateOrganization(ownerId);
        organization.AddMember(adminId, OrganizationMemberRole.Admin, ownerId, DateTime.UtcNow);
        organization.AddMember(memberId, OrganizationMemberRole.Member, ownerId, DateTime.UtcNow);

        var result = organization.UpdateMemberRole(memberId, OrganizationMemberRole.Admin, adminId);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Organization.InsufficientPermissions");
    }

    [Fact(DisplayName = "ORG-P0-06 Cannot demote last owner")]
    public void UpdateMemberRole_ShouldFail_WhenDemotingLastOwner()
    {
        var ownerId = Guid.NewGuid();
        var organization = CreateOrganization(ownerId);

        var result = organization.UpdateMemberRole(ownerId, OrganizationMemberRole.Admin, ownerId);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Organization.LastOwner");
    }

    [Fact(DisplayName = "ORG-P0-07 Transfer ownership should fail when transferring to self")]
    public void TransferOwnership_ShouldFail_WhenTransferringToSelf()
    {
        var ownerId = Guid.NewGuid();
        var organization = CreateOrganization(ownerId);

        var result = organization.TransferOwnership(ownerId, ownerId);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Organization.SelfTransfer");
    }

    [Fact(DisplayName = "ORG-P0-07 Transfer ownership should swap roles correctly")]
    public void TransferOwnership_ShouldPromoteNewOwnerAndDemoteCurrentOwner()
    {
        var ownerId = Guid.NewGuid();
        var newOwnerId = Guid.NewGuid();
        var organization = CreateOrganization(ownerId);
        organization.AddMember(newOwnerId, OrganizationMemberRole.Member, ownerId, DateTime.UtcNow);

        var result = organization.TransferOwnership(newOwnerId, ownerId);

        result.IsSuccess.Should().BeTrue();
        organization.Members.Should().ContainSingle(m => m.UserId == newOwnerId && m.Role == OrganizationMemberRole.Owner);
        organization.Members.Should().ContainSingle(m => m.UserId == ownerId && m.Role == OrganizationMemberRole.Admin);
    }

    [Fact(DisplayName = "ORG-P0-08 Archive organization should fail when already archived")]
    public void Archive_ShouldFail_WhenAlreadyArchived()
    {
        var ownerId = Guid.NewGuid();
        var organization = CreateOrganization(ownerId);
        organization.Archive(ownerId).IsSuccess.Should().BeTrue();

        var result = organization.Archive(ownerId);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Organization.AlreadyArchived");
    }

    [Fact(DisplayName = "ORG-P0-08 Archived organization should block further updates")]
    public void Update_ShouldFail_WhenOrganizationArchived()
    {
        var ownerId = Guid.NewGuid();
        var organization = CreateOrganization(ownerId);
        organization.Archive(ownerId);

        var result = organization.Update("New Name", "desc", "industry", "https://cdn/new-logo.png");

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Organization.Archived");
    }

    [Fact(DisplayName = "ORG-P1-INV-01 Cancel invitation should update status")]
    public void CancelInvitation_ShouldSucceed_WhenInvitationIsPending()
    {
        var ownerId = Guid.NewGuid();
        var organization = CreateOrganization(ownerId);
        var invitationId = organization.InviteUser(
            "member@workhub.local",
            OrganizationMemberRole.Member,
            ownerId,
            DateTime.UtcNow).Value;

        var result = organization.CancelInvitation(invitationId);

        result.IsSuccess.Should().BeTrue();
    }

    [Fact(DisplayName = "ORG-P1-INV-02 Resend invitation should fail if invitation is cancelled")]
    public void ResendInvitation_ShouldFail_WhenInvitationIsCancelled()
    {
        var ownerId = Guid.NewGuid();
        var organization = CreateOrganization(ownerId);
        var invitationId = organization.InviteUser(
            "member@workhub.local",
            OrganizationMemberRole.Member,
            ownerId,
            DateTime.UtcNow).Value;
        organization.CancelInvitation(invitationId).IsSuccess.Should().BeTrue();

        var result = organization.ResendInvitation(invitationId, DateTime.UtcNow);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Invitation.Cancelled");
    }

    [Fact(DisplayName = "ORG-P1-INV-03 Accept invitation should fail if invitation is cancelled")]
    public void AcceptInvitation_ShouldFail_WhenInvitationIsCancelled()
    {
        var ownerId = Guid.NewGuid();
        var organization = CreateOrganization(ownerId);
        var invitationId = organization.InviteUser(
            "member@workhub.local",
            OrganizationMemberRole.Member,
            ownerId,
            DateTime.UtcNow).Value;
        organization.CancelInvitation(invitationId).IsSuccess.Should().BeTrue();

        var result = organization.AcceptInvitation(invitationId);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Invitation.Cancelled");
    }

    [Fact(DisplayName = "ORG-P1-INV-04 Decline invitation should succeed when pending")]
    public void DeclineInvitation_ShouldSucceed_WhenInvitationIsPending()
    {
        var ownerId = Guid.NewGuid();
        var organization = CreateOrganization(ownerId);
        var invitationId = organization.InviteUser(
            "member@workhub.local",
            OrganizationMemberRole.Member,
            ownerId,
            DateTime.UtcNow).Value;

        var result = organization.DeclineInvitation(invitationId);

        result.IsSuccess.Should().BeTrue();
    }

    private static OrgAggregate CreateOrganization(Guid creatorId)
    {
        return OrgAggregate.Create(
            name: $"WorkHub Org {Guid.NewGuid():N}",
            description: "desc",
            industry: "Software",
            logoUrl: "https://cdn/logo.png",
            creatorId: creatorId,
            utcNow: DateTime.UtcNow).Value;
    }
}
