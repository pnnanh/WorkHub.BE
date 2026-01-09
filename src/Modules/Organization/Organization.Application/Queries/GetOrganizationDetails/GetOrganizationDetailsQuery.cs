using BuildingBlocks.Cqrs;
using BuildingBlocks.Result;

namespace Organization.Application.Queries.GetOrganizationDetails;

public sealed record GetOrganizationDetailsQuery(Guid OrganizationId) 
    : IQuery<Result<OrganizationDetailsDto>>;
