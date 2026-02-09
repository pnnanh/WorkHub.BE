using BuildingBlocks.Cqrs;
using BuildingBlocks.Result;

namespace Meetings.Application.Commands.UpdateMeeting;

public sealed record UpdateMeetingCommand(
    Guid MeetingId,
    string Title,
    string? Description,
    DateTime StartTime,
    DateTime EndTime,
    string? Location,
    string? MeetingUrl
) : ICommand<Result>;
