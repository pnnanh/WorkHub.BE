using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;

namespace Tasks.Application.Commands.AddLabel;

public sealed record AddLabelCommand(
    Guid TaskId,
    string Name,
    string? Color) : ICommand<Result<Guid>>;
