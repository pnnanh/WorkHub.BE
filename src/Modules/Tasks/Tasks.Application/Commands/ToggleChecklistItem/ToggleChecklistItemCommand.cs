using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;

namespace Tasks.Application.Commands.ToggleChecklistItem;

public sealed record ToggleChecklistItemCommand(
    Guid TaskId,
    Guid ChecklistItemId,
    Guid RequestingUserId) : ICommand<Result>;


