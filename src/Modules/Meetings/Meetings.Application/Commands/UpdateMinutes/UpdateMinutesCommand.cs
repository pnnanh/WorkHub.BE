using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;

namespace Meetings.Application.Commands.UpdateMinutes;

public sealed record UpdateMinutesCommand(
    Guid MeetingId,
    string Content) : ICommand<Result>;
