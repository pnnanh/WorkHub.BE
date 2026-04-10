using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;

namespace Tasks.Application.Commands.BulkCancelTasks;

public sealed record BulkCancelTasksCommand(List<Guid> TaskIds) : ICommand<Result>;
