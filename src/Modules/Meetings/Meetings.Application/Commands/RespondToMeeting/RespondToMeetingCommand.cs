using BuildingBlocks.Cqrs;
using BuildingBlocks.Result;
using SharedKernel.Domain.Enums;

namespace Meetings.Application.Commands.RespondToMeeting;

public sealed record RespondToMeetingCommand(
    Guid MeetingId,
    AttendeeResponseStatus Response) : ICommand<Result>;
