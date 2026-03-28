using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;

namespace Meetings.Application.Commands.RescheduleMeeting;

public sealed record RescheduleMeetingCommand(
    Guid MeetingId,
    DateTime NewStartTime,
    DateTime NewEndTime) : ICommand<Result>;
