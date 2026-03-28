using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;

namespace Meetings.Application.Commands.AddMinutes;

public sealed record ActionItemRequest(
    string Description,
    Guid? AssignedToId,
    DateTime? DueDate);

public sealed record AddMinutesCommand(
    Guid MeetingId,
    string Content,
    List<ActionItemRequest>? ActionItems) : ICommand<Result>;
