using BuildingBlocks.Cqrs;
using BuildingBlocks.Result;

namespace Meetings.Application.Commands.DeleteAgendaItem;

public sealed record DeleteAgendaItemCommand(
    Guid MeetingId,
    Guid AgendaItemId) : ICommand<Result>;
