using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using Organization.Domain.Aggregates;
using Organization.Domain.Repositories;
using SharedKernel.Interfaces;

namespace Organization.Application.Queries.GetOrganizationDetails;

internal sealed class GetOrganizationDetailsQueryHandler 
    : IQueryHandler<GetOrganizationDetailsQuery, Result<OrganizationDetailsDto>>
{
    private readonly IOrganizationRepository _organizationRepository;
    private readonly ICurrentUserService _currentUserService;
    private readonly IOrganizationMembershipIntegrationService _orgMembershipService;

    public GetOrganizationDetailsQueryHandler(
        IOrganizationRepository organizationRepository,
        ICurrentUserService currentUserService,
        IOrganizationMembershipIntegrationService orgMembershipService)
    {
        _organizationRepository = organizationRepository;
        _currentUserService = currentUserService;
        _orgMembershipService = orgMembershipService;
    }

    public async Task<Result<OrganizationDetailsDto>> Handle(
        GetOrganizationDetailsQuery request, 
        CancellationToken cancellationToken)
    {
        if (_currentUserService.UserId is not { } currentUserId)
            return Result<OrganizationDetailsDto>.Failure(
                Error.Unauthorized(ErrorCodes.AuthUnauthorized, "User must be authenticated"));

        if (!await _orgMembershipService.IsUserMemberOfOrganizationAsync(request.OrganizationId, currentUserId, cancellationToken))
            return Result<OrganizationDetailsDto>.Failure(
                Error.Forbidden(ErrorCodes.OrganizationNotAuthorized, "You are not a member of this organization"));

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
