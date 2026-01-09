using BuildingBlocks.Cqrs;
using BuildingBlocks.Result;

namespace Tasks.Application.Commands.CancelTask;

public sealed record CancelTaskCommand(Guid TaskId) : ICommand<Result>;
