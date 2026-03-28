using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;

namespace Meetings.Application.Queries.GetMeetingDetails;

public sealed record GetMeetingDetailsQuery(Guid MeetingId) : IQuery<Result<MeetingDetailsDto>>;
