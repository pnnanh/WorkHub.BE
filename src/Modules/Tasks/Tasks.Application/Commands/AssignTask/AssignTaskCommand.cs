using BuildingBlocks.Cqrs;
using BuildingBlocks.Result;

namespace Tasks.Application.Commands.AssignTask;

public sealed record AssignTaskCommand(
    Guid TaskId,
    Guid AssigneeId) : ICommand<Result>;
