using BuildingBlocks.Cqrs;
using BuildingBlocks.Result;

namespace Tasks.Application.Commands.UnassignTask;

public sealed record UnassignTaskCommand(Guid TaskId) : ICommand<Result>;
