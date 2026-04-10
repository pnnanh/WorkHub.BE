using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;

namespace Tasks.Application.Commands.RemoveLabel;

public sealed record RemoveLabelCommand(
    Guid TaskId,
    Guid LabelId) : ICommand<Result>;
