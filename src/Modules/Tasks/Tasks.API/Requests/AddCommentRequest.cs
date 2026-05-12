namespace Tasks.API.Requests;

public sealed record AddCommentRequest(string Content, IReadOnlyList<Guid>? MentionedUserIds = null);
