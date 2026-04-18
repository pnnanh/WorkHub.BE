using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;

namespace Tasks.Application.Commands.ReopenTask;

public sealed record ReopenTaskCommand(Guid TaskId) : ICommand<Result>;
