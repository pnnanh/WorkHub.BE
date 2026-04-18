using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using Organization.Application.ReadStores;
using SharedKernel.Interfaces;

namespace Organization.Application.Queries.GetOrganizationStatistics;

public sealed class GetOrganizationStatisticsQueryHandler : IQueryHandler<GetOrganizationStatisticsQuery, Result<OrganizationStatisticsDto>>
{
    private readonly IOrganizationReadStore _readStore;
    private readonly ICurrentUserService _currentUserService;
    private readonly IOrganizationMembershipIntegrationService _orgMembershipService;

    public GetOrganizationStatisticsQueryHandler(
        IOrganizationReadStore readStore,
        ICurrentUserService currentUserService,
        IOrganizationMembershipIntegrationService orgMembershipService)
    {
        _readStore = readStore;
        _currentUserService = currentUserService;
        _orgMembershipService = orgMembershipService;
    }

    public async Task<Result<OrganizationStatisticsDto>> Handle(GetOrganizationStatisticsQuery request, CancellationToken cancellationToken)
    {
        if (_currentUserService.UserId is not { } currentUserId)
            return Result<OrganizationStatisticsDto>.Failure(
                Error.Unauthorized(ErrorCodes.AuthUnauthorized, "User must be authenticated"));

        if (!await _orgMembershipService.IsUserMemberOfOrganizationAsync(request.OrganizationId, currentUserId, cancellationToken))
            return Result<OrganizationStatisticsDto>.Failure(
                Error.Forbidden(ErrorCodes.OrganizationNotAuthorized, "You are not a member of this organization"));

        var statistics = await _readStore.GetOrganizationStatisticsAsync(request.OrganizationId, cancellationToken);
        return Result<OrganizationStatisticsDto>.Success(statistics);
    }
}
