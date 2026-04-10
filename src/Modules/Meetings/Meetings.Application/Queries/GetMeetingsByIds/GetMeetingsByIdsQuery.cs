using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using Meetings.Application.Queries.GetMeetingDetails;

namespace Meetings.Application.Queries.GetMeetingsByIds;

public sealed record GetMeetingsByIdsQuery(IReadOnlyList<Guid> MeetingIds)
    : IQuery<Result<List<MeetingDetailsDto>>>;
