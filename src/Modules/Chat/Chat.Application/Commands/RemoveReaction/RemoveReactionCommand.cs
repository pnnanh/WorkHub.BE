using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;

namespace Chat.Application.Commands.RemoveReaction;

public sealed record RemoveReactionCommand(
    Guid MessageId
) : ICommand<Result>;
