using BuildingBlocks.Cqrs;
using HotChocolate;
using HotChocolate.Types;
using Organization.Application.Queries.GetOrganizationsByUserId;
using Organization.Application.Queries.ListOrganizations;
using Tasks.Application.Queries.ListTasks;
using Teams.Application.Queries.GetTeamsByUserId;
using Teams.Application.Queries.ListTeams;
using Users.Application.Queries.GetUserProfile;

namespace WebApi.GraphQL.Types;

/// <summary>
/// GraphQL type for User
/// Provides user profile information and relationships
/// </summary>
public class UserType : ObjectType<UserProfileDto>
{
    protected override void Configure(IObjectTypeDescriptor<UserProfileDto> descriptor)
    {
        descriptor.Name("User");
        descriptor.Description("A user in the system");

        // ID field
        descriptor
            .Field(u => u.Id)
            .Type<NonNullType<UuidType>>()
            .Description("Unique identifier for the user");

        // Email
        descriptor
            .Field(u => u.Email)
            .Type<NonNullType<StringType>>()
            .Description("User's email address");

        // Name fields
        descriptor
            .Field(u => u.FirstName)
            .Type<NonNullType<StringType>>()
            .Description("User's first name");

        descriptor
            .Field(u => u.LastName)
            .Type<NonNullType<StringType>>()
            .Description("User's last name");

        // Full name computed field
        descriptor
            .Field("fullName")
            .Type<NonNullType<StringType>>()
            .Resolve(ctx =>
            {
                var user = ctx.Parent<UserProfileDto>();
                return $"{user.FirstName} {user.LastName}";
            })
            .Description("User's full name");

        // Status
        descriptor
            .Field(u => u.Status)
            .Type<NonNullType<EnumType<SharedKernel.Domain.Enums.UserStatus>>>()
            .Description("User account status");

        // Contact info
        descriptor
            .Field(u => u.PhoneNumber)
            .Type<StringType>()
            .Description("User's phone number");

        descriptor
            .Field(u => u.Avatar)
            .Type<StringType>()
            .Description("User's avatar URL");

        descriptor
            .Field(u => u.Bio)
            .Type<StringType>()
            .Description("User's biography");

        // Timestamps
        descriptor
            .Field(u => u.CreatedAt)
            .Type<NonNullType<DateTimeType>>()
            .Description("When the user account was created");

        descriptor
            .Field(u => u.UpdatedAt)
            .Type<DateTimeType>()
            .Description("When the user profile was last updated");

        // Relationships
        descriptor
            .Field("teams")
            .Type<NonNullType<ListType<NonNullType<TeamListItemType>>>>()
            .ResolveWith<UserResolvers>(r => r.GetTeams(default!, default!, default!))
            .Description("Teams this user is a member of");

        descriptor
            .Field("organizations")
            .Type<NonNullType<ListType<NonNullType<OrganizationListItemType>>>>()
            .ResolveWith<UserResolvers>(r => r.GetOrganizations(default!, default!, default!))
            .Description("Organizations this user belongs to");

        descriptor
            .Field("assignedTasks")
            .Type<NonNullType<ListType<NonNullType<TaskType>>>>()
            .ResolveWith<UserResolvers>(r => r.GetAssignedTasks(default!, default!, default!))
            .Description("Tasks assigned to this user");
    }

    private class UserResolvers
    {
        public async Task<IEnumerable<TeamListItemDto>> GetTeams(
            [Parent] UserProfileDto user,
            [Service] IRequestSender sender,
            CancellationToken cancellationToken)
        {
            var result = await sender.Send(new GetTeamsByUserIdQuery(user.Id), cancellationToken);
            return result.IsSuccess ? result.Value!.Items : Enumerable.Empty<TeamListItemDto>();
        }

        public async Task<IEnumerable<OrganizationListItemDto>> GetOrganizations(
            [Parent] UserProfileDto user,
            [Service] IRequestSender sender,
            CancellationToken cancellationToken)
        {
            var result = await sender.Send(new GetOrganizationsByUserIdQuery(user.Id), cancellationToken);
            return result.IsSuccess ? result.Value!.Items : Enumerable.Empty<OrganizationListItemDto>();
        }

        public async Task<IEnumerable<TaskListItemDto>> GetAssignedTasks(
            [Parent] UserProfileDto user,
            [Service] IRequestSender sender,
            CancellationToken cancellationToken)
        {
            var result = await sender.Send(new ListTasksQuery(AssigneeId: user.Id), cancellationToken);
            return result.IsSuccess ? result.Value!.Items : Enumerable.Empty<TaskListItemDto>();
        }
    }
}
