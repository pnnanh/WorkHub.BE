using BuildingBlocks.Cqrs;
using BuildingBlocks.Result;

namespace Calendar.Application.Commands.RemoveAttendee;

public sealed record RemoveAttendeeCommand(
    Guid EventId,
    Guid UserId) : ICommand<Result>;
