namespace Tasks.Application.Queries.GetTaskComments;

public sealed record TaskCommentDto(
    Guid Id,
    Guid UserId,
    string UserName,
    string Content,
    DateTime CreatedAt);
