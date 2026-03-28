using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;

namespace Tasks.Application.Commands.DeleteChecklistItem;

public sealed record DeleteChecklistItemCommand(
    Guid TaskId,
    Guid ChecklistItemId,
    Guid RequestingUserId) : ICommand<Result>;


