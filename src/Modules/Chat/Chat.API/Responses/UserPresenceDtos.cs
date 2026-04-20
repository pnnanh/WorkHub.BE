using SharedKernel.Domain.Enums;

namespace Chat.API.Responses;

public sealed record UserPresenceDto(
    Guid UserId,
    bool IsOnline,
    UserPresenceStatus Status,
    int ConnectionCount,
    DateTime LastChecked);

public sealed record BulkUserPresenceDto(
    Guid UserId,
    bool IsOnline,
    UserPresenceStatus Status);

public sealed record OnlineUsersDto(
    int Count,
    IReadOnlyCollection<string> UserIds,
    DateTime Timestamp);

public sealed record SetPresenceStatusRequest(UserPresenceStatus Status);
