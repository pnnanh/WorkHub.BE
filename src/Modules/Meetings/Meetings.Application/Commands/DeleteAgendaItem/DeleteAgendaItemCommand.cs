using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;

namespace Meetings.Application.Commands.DeleteAgendaItem;

public sealed record DeleteAgendaItemCommand(
    Guid MeetingId,
    Guid AgendaItemId) : ICommand<Result>;
