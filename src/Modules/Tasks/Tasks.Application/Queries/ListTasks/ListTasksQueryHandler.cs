using BuildingBlocks.Cqrs;
using BuildingBlocks.Pagination;
using BuildingBlocks.Results;
using SharedKernel.Interfaces;
using Tasks.Application.ReadStores;

namespace Tasks.Application.Queries.ListTasks;

internal sealed class ListTasksQueryHandler
    : IQueryHandler<ListTasksQuery, Result<PagedList<TaskListItemDto>>>
{
    private readonly ITasksReadStore _readStore;
    private readonly ICurrentUserService _currentUserService;
    private readonly IOrganizationMembershipIntegrationService _orgMembershipService;

    public ListTasksQueryHandler(
        ITasksReadStore readStore,
        ICurrentUserService currentUserService,
        IOrganizationMembershipIntegrationService orgMembershipService)
    {
        _readStore = readStore;
        _currentUserService = currentUserService;
        _orgMembershipService = orgMembershipService;
    }

    public async Task<Result<PagedList<TaskListItemDto>>> Handle(
        ListTasksQuery request,
        CancellationToken cancellationToken)
    {
        if (_currentUserService.UserId is not { } currentUserId)
            return Result<PagedList<TaskListItemDto>>.Failure(
                Error.Unauthorized(ErrorCodes.AuthUnauthorized, "User must be authenticated"));

        if (request.OrganizationId.HasValue &&
            !await _orgMembershipService.IsUserMemberOfOrganizationAsync(request.OrganizationId.Value, currentUserId, cancellationToken))
            return Result<PagedList<TaskListItemDto>>.Failure(
                Error.Forbidden(ErrorCodes.AuthForbidden, "You are not a member of this organization"));

        var filter = new TaskQueryFilter(
            OrganizationId: request.OrganizationId,
            TeamId: request.TeamId,
            AssigneeId: request.AssigneeId,
            Status: request.Status,
            Priority: request.Priority,
            Search: request.Search,
            DueDateFrom: request.DueDateFrom,
            DueDateTo: request.DueDateTo,
            SortBy: request.SortBy,
            SortOrder: request.SortOrder,
            PageNumber: request.PageNumber,
            PageSize: request.PageSize);

        var tasks = await _readStore.GetTasksAsync(filter, cancellationToken);

        return Result<PagedList<TaskListItemDto>>.Success(tasks);
    }
}
