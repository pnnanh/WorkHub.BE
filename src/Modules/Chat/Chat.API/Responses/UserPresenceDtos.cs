namespace Chat.API.Responses;

public sealed record UserPresenceDto(
    Guid UserId,
    bool IsOnline,
    int ConnectionCount,
    DateTime LastChecked);

public sealed record BulkUserPresenceDto(
    Guid UserId,
    bool IsOnline);

public sealed record OnlineUsersDto(
    int Count,
    IReadOnlyCollection<string> UserIds,
    DateTime Timestamp);
