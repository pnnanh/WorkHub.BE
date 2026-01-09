using BuildingBlocks.Cqrs;
using BuildingBlocks.Result;

namespace Tasks.Application.Commands.CompleteTask;

public sealed record CompleteTaskCommand(Guid TaskId) : ICommand<Result>;
