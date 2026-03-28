using BuildingBlocks.Results;

namespace SharedKernel.Errors;

/// <summary>
/// Authentication and authorization errors
/// </summary>
public static class AuthErrors
{
    public static Error InvalidCredentials() =>
        Error.Unauthorized(
            ErrorCodes.AUTH_INVALID_CREDENTIALS,
            "Invalid credentials provided");

    public static Error TokenExpired() =>
        Error.Unauthorized(
            ErrorCodes.AUTH_TOKEN_EXPIRED,
            "Authentication token has expired");

    public static Error TokenInvalid() =>
        Error.Unauthorized(
            ErrorCodes.AUTH_TOKEN_INVALID,
            "Invalid authentication token");

    public static Error Unauthorized() =>
        Error.Unauthorized(
            ErrorCodes.AUTH_UNAUTHORIZED,
            "Unauthorized access");

    public static Error Forbidden() =>
        Error.Forbidden(
            ErrorCodes.AUTH_FORBIDDEN,
            "Forbidden - insufficient permissions");

    public static Error EmailNotConfirmed() =>
        Error.Unauthorized(
            ErrorCodes.AUTH_EMAIL_NOT_CONFIRMED,
            "Email address not confirmed");

    public static Error AccountLocked(DateTime? unlockTime = null)
    {
        var error = Error.Unauthorized(
            ErrorCodes.AUTH_ACCOUNT_LOCKED,
            "Account is locked");

        return unlockTime.HasValue
            ? error.WithMetadata("unlockTime", unlockTime.Value)
            : error;
    }
}

/// <summary>
/// User domain errors
/// </summary>
public static class UserErrors
{
    public static Error NotFound(Guid userId) =>
        Error.NotFound(
            ErrorCodes.USER_NOT_FOUND,
            "User not found",
            new Dictionary<string, object> { ["userId"] = userId });

    public static Error AlreadyExists(string email) =>
        Error.Conflict(
            ErrorCodes.USER_ALREADY_EXISTS,
            "User already exists",
            new Dictionary<string, object> { ["email"] = email });

    public static Error EmailAlreadyExists(string email) =>
        Error.Conflict(
            ErrorCodes.USER_EMAIL_ALREADY_EXISTS,
            "Email address already in use",
            new Dictionary<string, object> { ["email"] = email });

    public static Error InvalidPassword() =>
        Error.Validation(
            ErrorCodes.USER_INVALID_PASSWORD,
            "Invalid password");

    public static Error PasswordTooWeak(string reason) =>
        Error.Validation(
            ErrorCodes.USER_PASSWORD_TOO_WEAK,
            "Password does not meet security requirements",
            new Dictionary<string, object> { ["reason"] = reason });
}

/// <summary>
/// Task domain errors
/// </summary>
public static class TaskErrors
{
    public static Error NotFound(Guid taskId) =>
        Error.NotFound(
            ErrorCodes.TASK_NOT_FOUND,
            "Task not found",
            new Dictionary<string, object> { ["taskId"] = taskId });

    public static Error AlreadyCompleted(Guid taskId) =>
        Error.Conflict(
            ErrorCodes.TASK_ALREADY_COMPLETED,
            "Task is already completed",
            new Dictionary<string, object> { ["taskId"] = taskId });

    public static Error InvalidStatusTransition(string from, string to) =>
        Error.Validation(
            ErrorCodes.TASK_INVALID_STATUS_TRANSITION,
            "Invalid status transition",
            new Dictionary<string, object>
            {
                ["fromStatus"] = from,
                ["toStatus"] = to
            });

    public static Error AssigneeNotInTeam(Guid assigneeId, Guid teamId) =>
        Error.Validation(
            ErrorCodes.TASK_ASSIGNEE_NOT_IN_TEAM,
            "Assignee is not a member of the team",
            new Dictionary<string, object>
            {
                ["assigneeId"] = assigneeId,
                ["teamId"] = teamId
            });
}

/// <summary>
/// General application errors
/// </summary>
public static class GeneralErrors
{
    public static Error NotFound(string resource, object identifier) =>
        Error.NotFound(
            ErrorCodes.GENERAL_NOT_FOUND,
            "Resource not found",
            new Dictionary<string, object>
            {
                ["resource"] = resource,
                ["identifier"] = identifier
            });

    public static Error Conflict(string message) =>
        Error.Conflict(
            ErrorCodes.GENERAL_CONFLICT,
            message);

    public static Error InternalError(string? details = null)
    {
        var error = Error.Internal(
            ErrorCodes.GENERAL_INTERNAL_ERROR,
            "An internal error occurred");

        return !string.IsNullOrEmpty(details)
            ? error.WithMetadata("details", details)
            : error;
    }

    public static Error ServiceUnavailable(string serviceName) =>
        Error.Internal(
            ErrorCodes.GENERAL_SERVICE_UNAVAILABLE,
            "Service temporarily unavailable",
            new Dictionary<string, object> { ["service"] = serviceName });

    public static Error RateLimitExceeded(int retryAfterSeconds) =>
        Error.Validation(
            ErrorCodes.GENERAL_RATE_LIMIT_EXCEEDED,
            "Rate limit exceeded",
            new Dictionary<string, object> { ["retryAfterSeconds"] = retryAfterSeconds });
}
