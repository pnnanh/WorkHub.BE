using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;

namespace Tasks.Application.Commands.DeleteComment;

public sealed record DeleteCommentCommand(
    Guid TaskId,
    Guid CommentId) : ICommand<Result>;
