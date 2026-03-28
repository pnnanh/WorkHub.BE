using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;

namespace Tasks.Application.Commands.CompleteTask;

public sealed record CompleteTaskCommand(Guid TaskId) : ICommand<Result>;
