using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;

namespace Tasks.Application.Commands.BulkAssignTask;

public sealed record BulkAssignTaskCommand(
    List<Guid> TaskIds,
    Guid AssigneeId) : ICommand<Result>;
