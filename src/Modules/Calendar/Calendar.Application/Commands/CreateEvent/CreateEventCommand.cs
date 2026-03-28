using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using SharedKernel.Domain.Enums;

namespace Calendar.Application.Commands.CreateEvent;

public sealed record CreateEventCommand(
    string Title,
    string? Description,
    DateTime StartTime,
    DateTime EndTime,
    EventType EventType,
    string? Location,
    bool IsAllDay,
    List<Guid>? AttendeeIds) : ICommand<Result<Guid>>;
