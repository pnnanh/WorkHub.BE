using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using Organization.Application.Queries.GetOrganizationDetails;

namespace Organization.Application.Queries.GetOrganizationsByIds;

public sealed record GetOrganizationsByIdsQuery(IReadOnlyList<Guid> OrganizationIds)
    : IQuery<Result<List<OrganizationDetailsDto>>>;
