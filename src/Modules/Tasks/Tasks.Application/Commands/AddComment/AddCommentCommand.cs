using BuildingBlocks.Cqrs;
using BuildingBlocks.Result;

namespace Tasks.Application.Commands.AddComment;

public sealed record AddCommentCommand(
    Guid TaskId,
    string Content) : ICommand<Result>;
