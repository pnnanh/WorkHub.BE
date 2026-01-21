using BuildingBlocks.Cqrs;
using BuildingBlocks.Result;
using SharedKernel.Domain.Enums;

namespace Calendar.Application.Commands.RespondToEvent;

public sealed record RespondToEventCommand(
    Guid CalendarEventId,
    AttendeeResponseStatus Response) : ICommand<Result>;
