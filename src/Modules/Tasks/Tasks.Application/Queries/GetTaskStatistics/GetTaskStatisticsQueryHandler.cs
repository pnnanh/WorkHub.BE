using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using SharedKernel.Interfaces;
using Tasks.Application.ReadStores;

namespace Tasks.Application.Queries.GetTaskStatistics;

public sealed class GetTaskStatisticsQueryHandler : IQueryHandler<GetTaskStatisticsQuery, Result<TaskStatisticsDto>>
{
    private readonly ITasksReadStore _readStore;
    private readonly ICurrentUserService _currentUserService;
    private readonly IOrganizationMembershipIntegrationService _orgMembershipService;

    public GetTaskStatisticsQueryHandler(
        ITasksReadStore readStore,
        ICurrentUserService currentUserService,
        IOrganizationMembershipIntegrationService orgMembershipService)
    {
        _readStore = readStore;
        _currentUserService = currentUserService;
        _orgMembershipService = orgMembershipService;
    }

    public async Task<Result<TaskStatisticsDto>> Handle(GetTaskStatisticsQuery request, CancellationToken cancellationToken)
    {
        if (_currentUserService.UserId is not { } currentUserId)
            return Result<TaskStatisticsDto>.Failure(
                Error.Unauthorized(ErrorCodes.AuthUnauthorized, "User must be authenticated"));

        if (request.OrganizationId != Guid.Empty &&
            !await _orgMembershipService.IsUserMemberOfOrganizationAsync(request.OrganizationId, currentUserId, cancellationToken))
            return Result<TaskStatisticsDto>.Failure(
                Error.Forbidden(ErrorCodes.AuthForbidden, "You are not a member of this organization"));

        var statistics = await _readStore.GetTaskStatisticsAsync(
            request.OrganizationId,
            request.TeamId,
            cancellationToken);

        return Result<TaskStatisticsDto>.Success(statistics);
    }
}
