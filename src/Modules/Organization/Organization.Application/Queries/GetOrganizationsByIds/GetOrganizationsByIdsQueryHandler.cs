using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using Organization.Application.Queries.GetOrganizationDetails;
using Organization.Domain.Aggregates;
using Organization.Domain.Repositories;

namespace Organization.Application.Queries.GetOrganizationsByIds;

internal sealed class GetOrganizationsByIdsQueryHandler
    : IQueryHandler<GetOrganizationsByIdsQuery, Result<List<OrganizationDetailsDto>>>
{
    private readonly IOrganizationRepository _organizationRepository;

    public GetOrganizationsByIdsQueryHandler(IOrganizationRepository organizationRepository)
    {
        _organizationRepository = organizationRepository;
    }

    public async Task<Result<List<OrganizationDetailsDto>>> Handle(
        GetOrganizationsByIdsQuery request,
        CancellationToken cancellationToken)
    {
        if (request.OrganizationIds.Count == 0)
            return Result<List<OrganizationDetailsDto>>.Success(new List<OrganizationDetailsDto>());

        var ids = request.OrganizationIds.Select(id => OrganizationId.From(id)).ToList();
        var organizations = await _organizationRepository.GetByIdsAsync(ids, cancellationToken);

        var dtos = organizations.Select(org => new OrganizationDetailsDto(
            org.Id.Value,
            org.Name.Value,
            org.Description,
            org.Industry,
            org.LogoUrl,
            org.Status,
            org.Members.Count,
            org.CreatedAt,
            org.UpdatedAt)).ToList();

        return Result<List<OrganizationDetailsDto>>.Success(dtos);
    }
}
