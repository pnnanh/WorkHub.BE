using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using Meetings.Application.ReadStores;
using SharedKernel.Interfaces;

namespace Meetings.Application.Queries.GetUpcomingMeetings;

public sealed class GetUpcomingMeetingsQueryHandler : IQueryHandler<GetUpcomingMeetingsQuery, Result<List<UpcomingMeetingDto>>>
{
    private readonly IMeetingReadStore _readStore;
    private readonly ICurrentUserService _currentUserService;
    private readonly IOrganizationMembershipIntegrationService _orgMembershipService;

    public GetUpcomingMeetingsQueryHandler(
        IMeetingReadStore readStore,
        ICurrentUserService currentUserService,
        IOrganizationMembershipIntegrationService orgMembershipService)
    {
        _readStore = readStore;
        _currentUserService = currentUserService;
        _orgMembershipService = orgMembershipService;
    }

    public async Task<Result<List<UpcomingMeetingDto>>> Handle(GetUpcomingMeetingsQuery request, CancellationToken cancellationToken)
    {
        if (_currentUserService.UserId is not { } currentUserId)
            return Result<List<UpcomingMeetingDto>>.Failure(
                Error.Unauthorized(ErrorCodes.AuthUnauthorized, "User must be authenticated"));

        if (!await _orgMembershipService.IsUserMemberOfOrganizationAsync(
                request.OrganizationId, currentUserId, cancellationToken))
        {
            return Result<List<UpcomingMeetingDto>>.Failure(
                Error.Forbidden(ErrorCodes.OrganizationNotAuthorized, "You are not a member of this organization"));
        }

        var meetings = await _readStore.GetUpcomingMeetingsAsync(
            request.OrganizationId,
            request.UserId,
            request.DaysAhead,
            cancellationToken);

        return Result<List<UpcomingMeetingDto>>.Success(meetings);
    }
}
