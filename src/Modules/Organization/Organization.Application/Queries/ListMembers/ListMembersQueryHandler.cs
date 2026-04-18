using BuildingBlocks.Cqrs;
using BuildingBlocks.Pagination;
using BuildingBlocks.Results;
using Organization.Application.ReadStores;
using SharedKernel.Interfaces;

namespace Organization.Application.Queries.ListMembers;

internal sealed class ListMembersQueryHandler 
    : IQueryHandler<ListMembersQuery, Result<PagedList<OrganizationMemberDto>>>
{
    private readonly IOrganizationReadStore _readStore;
    private readonly ICurrentUserService _currentUserService;
    private readonly IOrganizationMembershipIntegrationService _orgMembershipService;

    public ListMembersQueryHandler(
        IOrganizationReadStore readStore,
        ICurrentUserService currentUserService,
        IOrganizationMembershipIntegrationService orgMembershipService)
    {
        _readStore = readStore;
        _currentUserService = currentUserService;
        _orgMembershipService = orgMembershipService;
    }

    public async Task<Result<PagedList<OrganizationMemberDto>>> Handle(
        ListMembersQuery request, 
        CancellationToken cancellationToken)
    {
        if (_currentUserService.UserId is not { } currentUserId)
            return Result<PagedList<OrganizationMemberDto>>.Failure(
                Error.Unauthorized(ErrorCodes.AuthUnauthorized, "User must be authenticated"));

        if (!await _orgMembershipService.IsUserMemberOfOrganizationAsync(request.OrganizationId, currentUserId, cancellationToken))
            return Result<PagedList<OrganizationMemberDto>>.Failure(
                Error.Forbidden(ErrorCodes.OrganizationNotAuthorized, "You are not a member of this organization"));

        var members = await _readStore.GetMembersAsync(
            request.OrganizationId,
            request.PageNumber,
            request.PageSize,
            cancellationToken);

        return Result<PagedList<OrganizationMemberDto>>.Success(members);
    }
}
