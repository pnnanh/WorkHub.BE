using BuildingBlocks.Cqrs;
using BuildingBlocks.Result;

namespace Meetings.Application.Queries.GetMeetingDetails;

public sealed record GetMeetingDetailsQuery(Guid MeetingId) : IQuery<Result<MeetingDetailsDto>>;
