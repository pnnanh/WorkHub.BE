using BuildingBlocks.Cqrs;
using HotChocolate;
using HotChocolate.Types;
using Teams.Application.Queries.GetTeamDetails;
using Teams.Application.Queries.GetTeamMembers;
using Users.Application.Queries.GetUserProfile;
using WebApi.GraphQL.DataLoaders;

namespace WebApi.GraphQL.Types;

/// <summary>
/// GraphQL type for Team
/// </summary>
public class TeamType : ObjectType<TeamDetailsDto>
{
    protected override void Configure(IObjectTypeDescriptor<TeamDetailsDto> descriptor)
    {
        descriptor.Name("Team");
        descriptor.Description("A team in the organization");

        // ID
        descriptor
            .Field(t => t.Id)
            .Type<NonNullType<UuidType>>()
            .Description("Unique identifier for the team");

        // Organization
        descriptor
            .Field(t => t.OrganizationId)
            .Type<NonNullType<UuidType>>()
            .Description("Organization this team belongs to");

        // Basic info
        descriptor
            .Field(t => t.Name)
            .Type<NonNullType<StringType>>()
            .Description("Team name");

        descriptor
            .Field(t => t.Description)
            .Type<StringType>()
            .Description("Team description");

        // Lead
        descriptor
            .Field(t => t.LeadId)
            .Type<NonNullType<UuidType>>()
            .Description("Team lead user ID");

        descriptor
            .Field(t => t.LeadName)
            .Type<NonNullType<StringType>>()
            .Description("Team lead name");

        // Status
        descriptor
            .Field(t => t.Status)
            .Type<NonNullType<EnumType<SharedKernel.Domain.Enums.TeamStatus>>>()
            .Description("Team status");

        // Metrics
        descriptor
            .Field(t => t.MemberCount)
            .Type<NonNullType<IntType>>()
            .Description("Number of team members");

        // Timestamps
        descriptor
            .Field(t => t.CreatedAt)
            .Type<NonNullType<DateTimeType>>()
            .Description("When the team was created");

        descriptor
            .Field(t => t.UpdatedAt)
            .Type<DateTimeType>()
            .Description("When the team was last updated");

        // Relationships via DataLoaders
        descriptor
            .Field("lead")
            .Type<UserType>()
            .ResolveWith<TeamResolvers>(r => r.GetLead(default!, default!))
            .Description("Team lead user profile");

        descriptor
            .Field("members")
            .Type<NonNullType<ListType<NonNullType<TeamMemberType>>>>()
            .ResolveWith<TeamResolvers>(r => r.GetMembers(default!, default!, default!))
            .Description("Team members");
    }

    private class TeamResolvers
    {
        public async Task<UserProfileDto?> GetLead(
            [Parent] TeamDetailsDto team,
            UsersDataLoader dataLoader)
        {
            return await dataLoader.LoadAsync(team.LeadId);
        }

        public async Task<IEnumerable<TeamMemberDto>> GetMembers(
            [Parent] TeamDetailsDto team,
            [Service] IRequestSender sender,
            CancellationToken cancellationToken)
        {
            var result = await sender.Send(new GetTeamMembersQuery(team.Id, PageSize: 100), cancellationToken);
            return result.IsSuccess ? result.Value!.Items : Enumerable.Empty<TeamMemberDto>();
        }
    }
}

/// <summary>
/// GraphQL type for Team list item (lightweight team representation)
/// </summary>
public class TeamListItemType : ObjectType<Teams.Application.Queries.ListTeams.TeamListItemDto>
{
    protected override void Configure(IObjectTypeDescriptor<Teams.Application.Queries.ListTeams.TeamListItemDto> descriptor)
    {
        descriptor.Name("TeamListItem");

        descriptor.Field(t => t.Id).Type<NonNullType<UuidType>>();
        descriptor.Field(t => t.OrganizationId).Type<NonNullType<UuidType>>();
        descriptor.Field(t => t.Name).Type<NonNullType<StringType>>();
        descriptor.Field(t => t.LeadId).Type<NonNullType<UuidType>>();
        descriptor.Field(t => t.LeadName).Type<NonNullType<StringType>>();
        descriptor.Field(t => t.Status).Type<NonNullType<EnumType<SharedKernel.Domain.Enums.TeamStatus>>>();
        descriptor.Field(t => t.MemberCount).Type<NonNullType<IntType>>();
        descriptor.Field(t => t.CreatedAt).Type<NonNullType<DateTimeType>>();
    }
}

/// <summary>
/// GraphQL type for a team member
/// </summary>
public class TeamMemberType : ObjectType<TeamMemberDto>
{
    protected override void Configure(IObjectTypeDescriptor<TeamMemberDto> descriptor)
    {
        descriptor.Name("TeamMember");

        descriptor.Field(m => m.UserId).Type<NonNullType<UuidType>>().Description("Member user ID");
        descriptor.Field(m => m.UserName).Type<NonNullType<StringType>>().Description("Member display name");
        descriptor.Field(m => m.Email).Type<NonNullType<StringType>>().Description("Member email");
        descriptor.Field(m => m.Role).Type<NonNullType<EnumType<SharedKernel.Domain.Enums.TeamMemberRole>>>().Description("Member role in the team");
        descriptor.Field(m => m.JoinedAt).Type<NonNullType<DateTimeType>>().Description("When the member joined");
    }
}
