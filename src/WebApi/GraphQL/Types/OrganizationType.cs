using HotChocolate;
using HotChocolate.Types;
using Organization.Application.Queries.GetOrganizationDetails;

namespace WebApi.GraphQL.Types;

/// <summary>
/// GraphQL type for Organization
/// </summary>
public class OrganizationType : ObjectType<OrganizationDetailsDto>
{
    protected override void Configure(IObjectTypeDescriptor<OrganizationDetailsDto> descriptor)
    {
        descriptor.Name("Organization");
        descriptor.Description("An organization in the system");

        descriptor
            .Field(o => o.Id)
            .Type<NonNullType<UuidType>>()
            .Description("Unique identifier for the organization");

        descriptor
            .Field(o => o.Name)
            .Type<NonNullType<StringType>>()
            .Description("Organization name");

        descriptor
            .Field(o => o.Description)
            .Type<StringType>()
            .Description("Organization description");

        descriptor
            .Field(o => o.Industry)
            .Type<StringType>()
            .Description("Organization industry");

        descriptor
            .Field(o => o.LogoUrl)
            .Type<StringType>()
            .Description("Organization logo URL");

        descriptor
            .Field(o => o.Status)
            .Type<NonNullType<StringType>>()
            .Description("Organization status");

        descriptor
            .Field(o => o.CreatedAt)
            .Type<NonNullType<DateTimeType>>()
            .Description("When the organization was created");

        descriptor
            .Field(o => o.MemberCount)
            .Type<NonNullType<IntType>>()
            .Description("Number of members in the organization");
    }
}

/// <summary>
/// GraphQL type for Organization list item (lightweight representation)
/// </summary>
public class OrganizationListItemType : ObjectType<Organization.Application.Queries.ListOrganizations.OrganizationListItemDto>
{
    protected override void Configure(IObjectTypeDescriptor<Organization.Application.Queries.ListOrganizations.OrganizationListItemDto> descriptor)
    {
        descriptor.Name("OrganizationListItem");

        descriptor.Field(o => o.Id).Type<NonNullType<UuidType>>();
        descriptor.Field(o => o.Name).Type<NonNullType<StringType>>();
        descriptor.Field(o => o.Industry).Type<StringType>();
        descriptor.Field(o => o.LogoUrl).Type<StringType>();
        descriptor.Field(o => o.Status).Type<NonNullType<EnumType<SharedKernel.Domain.Enums.OrganizationStatus>>>();
        descriptor.Field(o => o.MemberCount).Type<NonNullType<IntType>>();
        descriptor.Field(o => o.CreatedAt).Type<NonNullType<DateTimeType>>();
    }
}
