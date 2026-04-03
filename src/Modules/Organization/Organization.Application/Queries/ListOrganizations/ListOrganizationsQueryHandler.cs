using BuildingBlocks.Cqrs;
using BuildingBlocks.Pagination;
using BuildingBlocks.Results;
using Organization.Application.ReadStores;
using SharedKernel.Interfaces;

namespace Organization.Application.Queries.ListOrganizations;

internal sealed class ListOrganizationsQueryHandler 
    : IQueryHandler<ListOrganizationsQuery, Result<PagedList<OrganizationListItemDto>>>
{
    private readonly IOrganizationReadStore _readStore;
    private readonly ICurrentUserService _currentUserService;

    public ListOrganizationsQueryHandler(
        IOrganizationReadStore readStore,
        ICurrentUserService currentUserService)
    {
        _readStore = readStore;
        _currentUserService = currentUserService;
    }

    public async Task<Result<PagedList<OrganizationListItemDto>>> Handle(
        ListOrganizationsQuery request, 
        CancellationToken cancellationToken)
    {
        if (_currentUserService.UserId is not { } currentUserId)
        return Result<PagedList<OrganizationListItemDto>>.Failure(Error.Unauthorized(ErrorCodes.UserNotAuthenticated, "User must be authenticated"));

        var organizations = await _readStore.GetUserOrganizationsAsync(
            currentUserId,
            request.PageNumber,
            request.PageSize,
            cancellationToken);

        return Result<PagedList<OrganizationListItemDto>>.Success(organizations);
    }
}
