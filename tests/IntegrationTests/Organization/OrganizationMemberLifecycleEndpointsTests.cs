using BuildingBlocks.Results;
using FluentAssertions;
using IntegrationTests.Testing;
using Organization.Application.Commands.AddMember;
using Organization.Application.Commands.RemoveMember;
using Organization.Application.Commands.TransferOwnership;
using SharedKernel.Domain.Enums;
using System.Net;

namespace IntegrationTests.Organization;

public class OrganizationMemberLifecycleEndpointsTests
{
    [Fact(DisplayName = "ORG-INT-LIFE-01 Add member endpoint dispatches command")]
    public async Task AddMember_ShouldReturnNoContent()
    {
        var orgId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        await using var factory = new TestWebApplicationFactory(request => request switch
        {
            AddMemberCommand command when command.OrganizationId == orgId && command.UserId == userId => Result.Success(),
            _ => throw new InvalidOperationException("Unexpected request")
        });

        using var client = factory.CreateClient();
        var response = await client.PostAsJsonAsyncCt($"/api/v1/organizations/{orgId}/members", new
        {
            organizationId = orgId,
            userId,
            role = OrganizationMemberRole.Member
        });

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    [Fact(DisplayName = "ORG-INT-LIFE-02 Remove member endpoint dispatches command")]
    public async Task RemoveMember_ShouldReturnNoContent()
    {
        var orgId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        await using var factory = new TestWebApplicationFactory(request => request switch
        {
            RemoveMemberCommand command when command.OrganizationId == orgId && command.UserId == userId => Result.Success(),
            _ => throw new InvalidOperationException("Unexpected request")
        });

        using var client = factory.CreateClient();
        var response = await client.DeleteAsyncCt($"/api/v1/organizations/{orgId}/members/{userId}");

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    [Fact(DisplayName = "ORG-INT-LIFE-03 Transfer ownership endpoint dispatches command")]
    public async Task TransferOwnership_ShouldReturnNoContent()
    {
        var orgId = Guid.NewGuid();
        var newOwnerId = Guid.NewGuid();

        await using var factory = new TestWebApplicationFactory(request => request switch
        {
            TransferOwnershipCommand command when command.OrganizationId == orgId && command.NewOwnerId == newOwnerId => Result.Success(),
            _ => throw new InvalidOperationException("Unexpected request")
        });

        using var client = factory.CreateClient();
        var response = await client.PutAsJsonAsyncCt($"/api/v1/organizations/{orgId}/transfer-ownership", new
        {
            newOwnerId
        });

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }
}
