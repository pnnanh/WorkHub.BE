using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using SharedKernel.Domain.Enums;

namespace Calendar.Application.Commands.RespondToEvent;

public sealed record RespondToEventCommand(
    Guid CalendarEventId,
    AttendeeResponseStatus Response) : ICommand<Result>;
