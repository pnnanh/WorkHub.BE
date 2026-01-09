using BuildingBlocks.Cqrs;
using BuildingBlocks.Result;

namespace Meetings.Application.Commands.StartMeeting;

public sealed record StartMeetingCommand(Guid MeetingId) : ICommand<Result>;
