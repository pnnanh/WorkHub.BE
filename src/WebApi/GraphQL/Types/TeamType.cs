using HotChocolate;
using HotChocolate.Types;
using Teams.Application.Queries.GetTeamDetails;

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

        // TODO: Add relationships via DataLoaders
        // - lead: Team lead user (via UsersDataLoader)
        // - members: Team members
        // - tasks: Team tasks
    }
}
