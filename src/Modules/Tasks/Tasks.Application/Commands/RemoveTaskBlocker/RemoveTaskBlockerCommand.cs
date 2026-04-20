using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;

namespace Tasks.Application.Commands.RemoveTaskBlocker;

public sealed record RemoveTaskBlockerCommand(
    Guid TaskId,
    Guid BlockerTaskId) : ICommand<Result>;
