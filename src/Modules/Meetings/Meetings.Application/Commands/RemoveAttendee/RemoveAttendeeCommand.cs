using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;

namespace Meetings.Application.Commands.RemoveAttendee;

public sealed record RemoveAttendeeCommand(
    Guid MeetingId,
    Guid UserId) : ICommand<Result>;
