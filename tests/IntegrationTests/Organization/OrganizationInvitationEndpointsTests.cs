using BuildingBlocks.Results;
using FluentAssertions;
using IntegrationTests.Testing;
using Organization.Application.Commands.AcceptInvitation;
using Organization.Application.Commands.CancelInvitation;
using Organization.Application.Commands.DeclineInvitation;
using Organization.Application.Commands.InviteUser;
using Organization.Application.Commands.ResendInvitation;
using SharedKernel.Domain.Enums;
using System.Net;

namespace IntegrationTests.Organization;

public class OrganizationInvitationEndpointsTests
{
    [Fact(DisplayName = "ORG-INT-INV-01 Invite endpoint dispatches command")]
    public async Task InviteUser_ShouldReturnOk()
    {
        var orgId = Guid.NewGuid();
        var invitationId = Guid.NewGuid();

        await using var factory = new TestWebApplicationFactory(request => request switch
        {
            InviteUserCommand command when command.OrganizationId == orgId => Result<Guid>.Success(invitationId),
            _ => throw new InvalidOperationException("Unexpected request")
        });

        using var client = factory.CreateClient();

        var response = await client.PostAsJsonAsyncCt($"/api/v1/organizations/{orgId}/invitations", new
        {
            email = "invitee@workhub.local",
            role = OrganizationMemberRole.Member
        });

        var body = await response.Content.ReadAsStringAsyncCt();
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        body.Should().Contain(invitationId.ToString());
    }

    [Fact(DisplayName = "ORG-INT-INV-02 Cancel invitation endpoint dispatches command")]
    public async Task CancelInvitation_ShouldReturnNoContent()
    {
        var orgId = Guid.NewGuid();
        var invitationId = Guid.NewGuid();

        await using var factory = new TestWebApplicationFactory(request => request switch
        {
            CancelInvitationCommand command when command.OrganizationId == orgId && command.InvitationId == invitationId => Result.Success(),
            _ => throw new InvalidOperationException("Unexpected request")
        });

        using var client = factory.CreateClient();

        var response = await client.DeleteAsyncCt($"/api/v1/organizations/{orgId}/invitations/{invitationId}");
        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    [Fact(DisplayName = "ORG-INT-INV-03 Resend invitation endpoint dispatches command")]
    public async Task ResendInvitation_ShouldReturnNoContent()
    {
        var orgId = Guid.NewGuid();
        var invitationId = Guid.NewGuid();

        await using var factory = new TestWebApplicationFactory(request => request switch
        {
            ResendInvitationCommand command when command.OrganizationId == orgId && command.InvitationId == invitationId => Result.Success(),
            _ => throw new InvalidOperationException("Unexpected request")
        });

        using var client = factory.CreateClient();

        var response = await client.PostAsyncCt($"/api/v1/organizations/{orgId}/invitations/{invitationId}/resend", null);
        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    [Fact(DisplayName = "ORG-INT-INV-04 Accept invitation endpoint dispatches command")]
    public async Task AcceptInvitation_ShouldReturnNoContent()
    {
        var orgId = Guid.NewGuid();
        var invitationId = Guid.NewGuid();

        await using var factory = new TestWebApplicationFactory(request => request switch
        {
            AcceptInvitationCommand command when command.OrganizationId == orgId && command.InvitationId == invitationId => Result.Success(),
            _ => throw new InvalidOperationException("Unexpected request")
        });

        using var client = factory.CreateClient();

        var response = await client.PostAsyncCt($"/api/v1/organizations/{orgId}/invitations/{invitationId}/accept", null);
        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    [Fact(DisplayName = "ORG-INT-INV-05 Decline invitation endpoint dispatches command")]
    public async Task DeclineInvitation_ShouldReturnNoContent()
    {
        var orgId = Guid.NewGuid();
        var invitationId = Guid.NewGuid();

        await using var factory = new TestWebApplicationFactory(request => request switch
        {
            DeclineInvitationCommand command when command.OrganizationId == orgId && command.InvitationId == invitationId => Result.Success(),
            _ => throw new InvalidOperationException("Unexpected request")
        });

        using var client = factory.CreateClient();

        var response = await client.PostAsyncCt($"/api/v1/organizations/{orgId}/invitations/{invitationId}/decline", null);
        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }
}
