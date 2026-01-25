using BuildingBlocks.Cqrs;
using BuildingBlocks.Result;

namespace Tasks.Application.Commands.DuplicateTask;

public sealed record DuplicateTaskCommand(Guid TaskId) : ICommand<Result<Guid>>;
