using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;

namespace Meetings.Application.Commands.EndMeeting;

public sealed record EndMeetingCommand(Guid MeetingId) : ICommand<Result>;
