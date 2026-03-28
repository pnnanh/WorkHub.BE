using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;

namespace Tasks.Application.Commands.AssignTask;

public sealed record AssignTaskCommand(
    Guid TaskId,
    Guid AssigneeId) : ICommand<Result>;
