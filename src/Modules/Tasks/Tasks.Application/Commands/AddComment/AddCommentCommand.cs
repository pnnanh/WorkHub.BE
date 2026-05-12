using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;

namespace Tasks.Application.Commands.AddComment;

public sealed record AddCommentCommand(
    Guid TaskId,
    string Content,
    IReadOnlyList<Guid>? MentionedUserIds = null) : ICommand<Result>;
