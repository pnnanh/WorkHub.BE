using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;

namespace Tasks.Application.Commands.DuplicateTask;

public sealed record DuplicateTaskCommand(Guid TaskId) : ICommand<Result<Guid>>;
