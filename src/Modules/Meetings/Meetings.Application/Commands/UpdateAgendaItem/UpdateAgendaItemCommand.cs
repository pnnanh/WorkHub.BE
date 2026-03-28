using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;

namespace Meetings.Application.Commands.UpdateAgendaItem;

public sealed record UpdateAgendaItemCommand(
    Guid MeetingId,
    Guid AgendaItemId,
    string Title,
    string? Description,
    int DurationMinutes) : ICommand<Result>;
