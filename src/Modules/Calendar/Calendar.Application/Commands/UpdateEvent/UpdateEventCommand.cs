using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;

namespace Calendar.Application.Commands.UpdateEvent;

public sealed record UpdateEventCommand(
    Guid EventId,
    string Title,
    string? Description,
    DateTime StartTime,
    DateTime EndTime,
    string? Location,
    bool IsAllDay) : ICommand<Result>;
