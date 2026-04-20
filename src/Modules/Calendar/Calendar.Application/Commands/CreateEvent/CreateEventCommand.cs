using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using Calendar.Domain.ValueObjects;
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
    List<Guid>? AttendeeIds,
    string? TimeZoneId = null,
    RecurrenceRule? Recurrence = null) : ICommand<Result<Guid>>, IRequiresOrganizationContext;
