using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;

namespace Calendar.Application.Commands.DeleteEvent;

public sealed record DeleteEventCommand(Guid EventId) : ICommand<Result>;
