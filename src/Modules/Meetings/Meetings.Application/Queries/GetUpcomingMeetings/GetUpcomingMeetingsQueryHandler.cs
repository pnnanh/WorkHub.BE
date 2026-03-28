using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using Meetings.Application.ReadStores;

namespace Meetings.Application.Queries.GetUpcomingMeetings;

public sealed class GetUpcomingMeetingsQueryHandler : IQueryHandler<GetUpcomingMeetingsQuery, Result<List<UpcomingMeetingDto>>>
{
    private readonly IMeetingReadStore _readStore;

    public GetUpcomingMeetingsQueryHandler(IMeetingReadStore readStore)
    {
        _readStore = readStore;
    }

    public async Task<Result<List<UpcomingMeetingDto>>> Handle(GetUpcomingMeetingsQuery request, CancellationToken cancellationToken)
    {
        var meetings = await _readStore.GetUpcomingMeetingsAsync(
            request.OrganizationId,
            request.UserId,
            request.DaysAhead,
            cancellationToken);

        return Result<List<UpcomingMeetingDto>>.Success(meetings);
    }
}
