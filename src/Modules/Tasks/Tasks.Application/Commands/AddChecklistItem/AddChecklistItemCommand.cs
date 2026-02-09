using BuildingBlocks.Cqrs;
using BuildingBlocks.Result;

namespace Tasks.Application.Commands.AddChecklistItem;

public sealed record AddChecklistItemCommand(
    Guid TaskId,
    string Description,
    Guid RequestingUserId) : ICommand<Result<Guid>>;
