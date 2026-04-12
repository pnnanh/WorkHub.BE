namespace Notifications.API.Responses;

public sealed record NotificationStreamConnectionDto(
    Guid UserId,
    DateTime Timestamp,
    string Message);

public sealed record NotificationStreamErrorDto(
    string Message,
    DateTime Timestamp);
