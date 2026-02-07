using HotChocolate;
using HotChocolate.Types;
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

        // TODO: Add relationships via DataLoaders
        // - teams: User's teams
        // - organizations: User's organizations
        // - assignedTasks: Tasks assigned to user
    }
}
