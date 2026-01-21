using BuildingBlocks.Cqrs;
using BuildingBlocks.Result;

namespace Tasks.Application.Commands.UpdateComment;

public sealed record UpdateCommentCommand(
    Guid TaskId,
    Guid CommentId,
    string Content) : ICommand<Result>;
