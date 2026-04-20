using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;

namespace Tasks.Application.Commands.BulkDeleteTasks;

public sealed record BulkDeleteTasksCommand(
    List<Guid> TaskIds) : ICommand<Result>;
