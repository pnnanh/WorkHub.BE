using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;

namespace Calendar.Application.Commands.AddAttendee;

public sealed record AddAttendeeCommand(
    Guid EventId,
    Guid UserId) : ICommand<Result>;
