using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;

namespace Meetings.Application.Commands.AddAgendaItem;

public sealed record AddAgendaItemCommand(
    Guid MeetingId,
    string Title,
    string? Description,
    int DurationMinutes) : ICommand<Result>;
