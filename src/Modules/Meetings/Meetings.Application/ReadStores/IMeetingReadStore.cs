using Meetings.Application.Queries.GetUpcomingMeetings;
using Meetings.Application.Queries.SearchMeetings;

namespace Meetings.Application.ReadStores;

public interface IMeetingReadStore
{
    Task<SearchMeetingsResponse> SearchMeetingsAsync(SearchMeetingsQuery query, CancellationToken cancellationToken);
    Task<List<UpcomingMeetingDto>> GetUpcomingMeetingsAsync(Guid organizationId, Guid? userId, int daysAhead, CancellationToken cancellationToken);
}
