using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using Organization.Domain.Aggregates;
using Organization.Domain.Repositories;

namespace Organization.Application.Queries.GetOrganizationDetails;

internal sealed class GetOrganizationDetailsQueryHandler 
    : IQueryHandler<GetOrganizationDetailsQuery, Result<OrganizationDetailsDto>>
{
    private readonly IOrganizationRepository _organizationRepository;

    public GetOrganizationDetailsQueryHandler(IOrganizationRepository organizationRepository)
    {
        _organizationRepository = organizationRepository;
    }

    public async Task<Result<OrganizationDetailsDto>> Handle(
        GetOrganizationDetailsQuery request, 
        CancellationToken cancellationToken)
    {
        var organization = await _organizationRepository.GetByIdAsync(
            OrganizationId.From(request.OrganizationId), 
            cancellationToken);

        if (organization is null)
        {
            return Result<OrganizationDetailsDto>.Failure(
                Error.NotFound(ErrorCodes.OrganizationNotFound, "Organization not found"));
        }

        var dto = new OrganizationDetailsDto(
            organization.Id.Value,
            organization.Name.Value,
            organization.Description,
            organization.Industry,
            organization.LogoUrl,
            organization.Status,
            organization.Members.Count,
            organization.CreatedAt,
            organization.UpdatedAt);

        return Result<OrganizationDetailsDto>.Success(dto);
    }
}
