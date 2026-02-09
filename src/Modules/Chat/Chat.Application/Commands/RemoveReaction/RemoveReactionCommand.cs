using BuildingBlocks.Cqrs;
using BuildingBlocks.Result;

namespace Chat.Application.Commands.RemoveReaction;

public sealed record RemoveReactionCommand(
    Guid MessageId
) : ICommand<Result>;
