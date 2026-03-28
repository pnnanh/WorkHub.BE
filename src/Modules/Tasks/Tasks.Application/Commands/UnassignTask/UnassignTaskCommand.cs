using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;

namespace Tasks.Application.Commands.UnassignTask;

public sealed record UnassignTaskCommand(Guid TaskId) : ICommand<Result>;
