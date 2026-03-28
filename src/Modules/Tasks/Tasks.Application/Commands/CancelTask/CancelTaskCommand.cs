using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;

namespace Tasks.Application.Commands.CancelTask;

public sealed record CancelTaskCommand(Guid TaskId) : ICommand<Result>;
