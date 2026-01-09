using BuildingBlocks.Cqrs;
using BuildingBlocks.Result;

namespace Calendar.Application.Commands.DeleteEvent;

public sealed record DeleteEventCommand(Guid EventId) : ICommand<Result>;
