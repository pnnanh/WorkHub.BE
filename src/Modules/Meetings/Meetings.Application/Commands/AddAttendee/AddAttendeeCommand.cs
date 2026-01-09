using BuildingBlocks.Cqrs;
using BuildingBlocks.Result;

namespace Meetings.Application.Commands.AddAttendee;

public sealed record AddAttendeeCommand(
    Guid MeetingId,
    Guid UserId,
    bool IsRequired) : ICommand<Result>;
