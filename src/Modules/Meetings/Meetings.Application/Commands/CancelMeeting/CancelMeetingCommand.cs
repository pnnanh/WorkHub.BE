using BuildingBlocks.Cqrs;
using BuildingBlocks.Result;

namespace Meetings.Application.Commands.CancelMeeting;

public sealed record CancelMeetingCommand(
    Guid MeetingId,
    string? CancellationReason = null) : ICommand<Result>;
