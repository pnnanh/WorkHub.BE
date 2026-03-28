using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;

namespace Meetings.Application.Commands.StartMeeting;

public sealed record StartMeetingCommand(Guid MeetingId) : ICommand<Result>;
