using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;

namespace Organization.Application.Queries.GetOrganizationDetails;

public sealed record GetOrganizationDetailsQuery(Guid OrganizationId) 
    : IQuery<Result<OrganizationDetailsDto>>;
