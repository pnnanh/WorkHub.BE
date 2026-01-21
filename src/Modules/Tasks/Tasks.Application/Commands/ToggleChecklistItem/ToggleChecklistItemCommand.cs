using BuildingBlocks.Cqrs;
using BuildingBlocks.Result;

namespace Tasks.Application.Commands.ToggleChecklistItem;

public sealed record ToggleChecklistItemCommand(
    Guid TaskId,
    Guid ChecklistItemId) : ICommand<Result>;
