using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;

namespace Tasks.Application.Commands.AddTaskBlocker;

public sealed record AddTaskBlockerCommand(
    Guid TaskId,
    Guid BlockerTaskId) : ICommand<Result>;
