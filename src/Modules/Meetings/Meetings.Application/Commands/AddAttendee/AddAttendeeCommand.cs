using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;

namespace Meetings.Application.Commands.AddAttendee;

public sealed record AddAttendeeCommand(
    Guid MeetingId,
    Guid UserId,
    bool IsRequired) : ICommand<Result>;
