using GreenDonut;
using BuildingBlocks.Cqrs;
using Meetings.Application.Queries.GetMeetingDetails;
using Meetings.Application.Queries.GetMeetingsByIds;

namespace WebApi.GraphQL.DataLoaders;

/// <summary>
/// DataLoader for batch loading meetings
/// Prevents N+1 queries when loading multiple meetings
/// </summary>
public class MeetingsDataLoader : BatchDataLoader<Guid, MeetingDetailsDto>
{
    private readonly IRequestSender _sender;

    public MeetingsDataLoader(
        IRequestSender sender,
        IBatchScheduler batchScheduler,
        DataLoaderOptions? options = null)
        : base(batchScheduler, options ?? new DataLoaderOptions())
    {
        _sender = sender;
    }

    protected override async Task<IReadOnlyDictionary<Guid, MeetingDetailsDto>> LoadBatchAsync(
        IReadOnlyList<Guid> meetingIds,
        CancellationToken cancellationToken)
    {
        var query = new GetMeetingsByIdsQuery(meetingIds);
        var result = await _sender.Send(query, cancellationToken);

        if (!result.IsSuccess || result.Value is null)
            return new Dictionary<Guid, MeetingDetailsDto>();

        return result.Value.ToDictionary(m => m.Id);
    }
}
