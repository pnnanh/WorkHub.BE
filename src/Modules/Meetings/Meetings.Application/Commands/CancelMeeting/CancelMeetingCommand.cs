using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;

namespace Meetings.Application.Commands.CancelMeeting;

public sealed record CancelMeetingCommand(
    Guid MeetingId,
    string? CancellationReason = null) : ICommand<Result>;
