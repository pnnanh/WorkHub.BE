using BuildingBlocks.Results;
using FluentAssertions;
using IntegrationTests.Testing;
using Organization.Application.Commands.BulkInviteMembers;
using System.Net;

namespace IntegrationTests.Organization;

public class OrganizationBulkInviteEndpointsTests
{
    [Fact(DisplayName = "ORG-INT-BULK-01 Bulk invite endpoint returns summary")]
    public async Task BulkInvite_ShouldReturnOk_WithSummary()
    {
        var orgId = Guid.NewGuid();
        var emails = new List<string> { "a@workhub.local", "b@workhub.local", "c@workhub.local" };

        await using var factory = new TestWebApplicationFactory(request => request switch
        {
            BulkInviteMembersCommand command when command.OrganizationId == orgId =>
                Result<BulkInviteResult>.Success(new BulkInviteResult(
                    TotalInvited: emails.Count,
                    SuccessfulInvites: 2,
                    FailedInvites: 1,
                    FailedEmails: new List<string> { "c@workhub.local" })),
            _ => throw new InvalidOperationException("Unexpected request")
        });

        using var client = factory.CreateClient();
        var response = await client.PostAsJsonAsyncCt($"/api/v1/organizations/{orgId}/invite", new
        {
            emailAddresses = emails,
            role = "Member"
        });

        var body = await response.Content.ReadAsStringAsyncCt();
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        body.Should().Contain("totalInvited");
        body.Should().Contain("successfulInvites");
        body.Should().Contain("failedEmails");
    }
}
