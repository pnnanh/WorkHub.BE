using BuildingBlocks.Cqrs;
using BuildingBlocks.Result;

namespace Meetings.Application.Commands.EndMeeting;

public sealed record EndMeetingCommand(Guid MeetingId) : ICommand<Result>;
