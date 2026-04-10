using BuildingBlocks.Pagination;
using Organization.Application.Queries.GetOrganizationStatistics;
using Organization.Application.Queries.GetPendingInvitations;
using Organization.Application.Queries.ListMembers;
using Organization.Application.Queries.ListOrganizations;

namespace Organization.Application.ReadStores;

public interface IOrganizationReadStore
{
    Task<PagedList<OrganizationListItemDto>> GetOrganizationsAsync(
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<PagedList<OrganizationListItemDto>> GetUserOrganizationsAsync(
        Guid userId,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<PagedList<OrganizationMemberDto>> GetMembersAsync(
        Guid organizationId,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<OrganizationStatisticsDto> GetOrganizationStatisticsAsync(
        Guid organizationId,
        CancellationToken cancellationToken = default);

    Task<PagedList<InvitationDto>> GetPendingInvitationsAsync(
        Guid organizationId,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default);
}
