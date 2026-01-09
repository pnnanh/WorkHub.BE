using BuildingBlocks.Cqrs;
using BuildingBlocks.Result;

namespace Calendar.Application.Commands.AddAttendee;

public sealed record AddAttendeeCommand(
    Guid EventId,
    Guid UserId) : ICommand<Result>;
