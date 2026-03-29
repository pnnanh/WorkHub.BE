using GreenDonut;
using BuildingBlocks.Cqrs;
using Meetings.Application.Queries.GetMeetingDetails;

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
        // TODO: Create GetMeetingsByIdsQuery for batch loading
        // For now, load one by one (will be optimized later)
        var meetings = new Dictionary<Guid, MeetingDetailsDto>();

        foreach (var meetingId in meetingIds)
        {
            var query = new GetMeetingDetailsQuery(meetingId);
            var result = await _sender.Send(query, cancellationToken);

            if (result.IsSuccess && result.Value != null)
            {
                meetings[meetingId] = result.Value;
            }
        }

        return meetings;
    }
}
