using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using Meetings.Application.ReadStores;

namespace Meetings.Application.Queries.SearchMeetings;

public sealed class SearchMeetingsQueryHandler : IQueryHandler<SearchMeetingsQuery, Result<SearchMeetingsResponse>>
{
    private readonly IMeetingReadStore _readStore;

    public SearchMeetingsQueryHandler(IMeetingReadStore readStore)
    {
        _readStore = readStore;
    }

    public async Task<Result<SearchMeetingsResponse>> Handle(SearchMeetingsQuery request, CancellationToken cancellationToken)
    {
        var response = await _readStore.SearchMeetingsAsync(request, cancellationToken);
        return Result<SearchMeetingsResponse>.Success(response);
    }
}
