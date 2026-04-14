using BuildingBlocks.Results;

namespace SharedKernel.Errors;

/// <summary>
/// Authentication and authorization errors
/// </summary>
public static class AuthErrors
{
    public static Error InvalidCredentials() =>
        Error.Unauthorized(
            ErrorCodes.AuthInvalidCredentials,
            "Invalid credentials provided");

    public static Error TokenExpired() =>
        Error.Unauthorized(
            ErrorCodes.AuthTokenExpired,
            "Authentication token has expired");

    public static Error TokenInvalid() =>
        Error.Unauthorized(
            ErrorCodes.AuthTokenInvalid,
            "Invalid authentication token");

    public static Error Unauthorized() =>
        Error.Unauthorized(
            ErrorCodes.AuthUnauthorized,
            "Unauthorized access");

    public static Error Forbidden() =>
        Error.Forbidden(
            ErrorCodes.AuthForbidden,
            "Forbidden - insufficient permissions");

    public static Error EmailNotConfirmed() =>
        Error.Unauthorized(
            ErrorCodes.AuthEmailNotConfirmed,
            "Email address not confirmed");

    public static Error AccountLocked(DateTime? unlockTime = null)
    {
        var error = Error.Unauthorized(
            ErrorCodes.AuthAccountLocked,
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
            ErrorCodes.UserNotFound,
            "User not found",
            new Dictionary<string, object> { ["userId"] = userId });

    public static Error AlreadyExists(string email) =>
        Error.Conflict(
            ErrorCodes.UserAlreadyExists,
            "User already exists",
            new Dictionary<string, object> { ["email"] = email });

    public static Error EmailAlreadyExists(string email) =>
        Error.Conflict(
            ErrorCodes.UserEmailAlreadyExists,
            "Email address already in use",
            new Dictionary<string, object> { ["email"] = email });

    public static Error InvalidPassword() =>
        Error.Validation(
            ErrorCodes.UserInvalidPassword,
            "Invalid password");

    public static Error PasswordTooWeak(string reason) =>
        Error.Validation(
            ErrorCodes.UserPasswordTooWeak,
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
            ErrorCodes.TaskNotFound,
            "Task not found",
            new Dictionary<string, object> { ["taskId"] = taskId });

    public static Error AlreadyCompleted(Guid taskId) =>
        Error.Conflict(
            ErrorCodes.TaskAlreadyCompleted,
            "Task is already completed",
            new Dictionary<string, object> { ["taskId"] = taskId });

    public static Error InvalidStatusTransition(string from, string to) =>
        Error.Validation(
            ErrorCodes.TaskInvalidStatusTransition,
            "Invalid status transition",
            new Dictionary<string, object>
            {
                ["fromStatus"] = from,
                ["toStatus"] = to
            });

    public static Error AssigneeNotInOrganization(Guid assigneeId, Guid organizationId) =>
        Error.Conflict(
            ErrorCodes.TaskAssigneeNotInOrganization,
            "Assignee is not a member of the task's organization",
            new Dictionary<string, object>
            {
                ["assigneeId"] = assigneeId,
                ["organizationId"] = organizationId
            });

    public static Error AssigneeNotInTeam(Guid assigneeId, Guid teamId) =>
        Error.Conflict(
            ErrorCodes.TaskAssigneeNotInTeam,
            "Assignee is not a member of the task's team",
            new Dictionary<string, object>
            {
                ["assigneeId"] = assigneeId,
                ["teamId"] = teamId
            });

    public static Error AssigneeInactive(Guid assigneeId) =>
        Error.Conflict(
            ErrorCodes.TaskAssigneeInactive,
            "Assignee must be an active user",
            new Dictionary<string, object>
            {
                ["assigneeId"] = assigneeId
            });
}

/// <summary>
/// General application errors
/// </summary>
public static class GeneralErrors
{
    public static Error NotFound(string resource, object identifier) =>
        Error.NotFound(
            ErrorCodes.GeneralNotFound,
            "Resource not found",
            new Dictionary<string, object>
            {
                ["resource"] = resource,
                ["identifier"] = identifier
            });

    public static Error Conflict(string message) =>
        Error.Conflict(
            ErrorCodes.GeneralConflict,
            message);

    public static Error InternalError(string? details = null)
    {
        var error = Error.Internal(
            ErrorCodes.GeneralInternalError,
            "An internal error occurred");

        return !string.IsNullOrEmpty(details)
            ? error.WithMetadata("details", details)
            : error;
    }

    public static Error ServiceUnavailable(string serviceName) =>
        Error.Internal(
            ErrorCodes.GeneralServiceUnavailable,
            "Service temporarily unavailable",
            new Dictionary<string, object> { ["service"] = serviceName });

    public static Error RateLimitExceeded(int retryAfterSeconds) =>
        Error.Validation(
            ErrorCodes.GeneralRateLimitExceeded,
            "Rate limit exceeded",
            new Dictionary<string, object> { ["retryAfterSeconds"] = retryAfterSeconds });
}
