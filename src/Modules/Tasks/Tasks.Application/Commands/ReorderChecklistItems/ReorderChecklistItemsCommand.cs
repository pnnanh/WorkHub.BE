using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;

namespace Tasks.Application.Commands.ReorderChecklistItems;

public sealed record ReorderChecklistItemsCommand(
    Guid TaskId,
    List<Guid> OrderedItemIds) : ICommand<Result>;
