namespace BuildingBlocks.Results;

/// <summary>
/// Centralized error codes for the entire application
/// Format: DOMAIN_CATEGORY_SPECIFIC_ERROR
/// Example: AUTH_VALIDATION_INVALID_EMAIL
/// </summary>
public static class ErrorCodes
{
    // ===================================
    // AUTHENTICATION & AUTHORIZATION
    // ===================================
    
    public const string AUTH_INVALID_CREDENTIALS = "AUTH_INVALID_CREDENTIALS";
    public const string AUTH_TOKEN_EXPIRED = "AUTH_TOKEN_EXPIRED";
    public const string AUTH_TOKEN_INVALID = "AUTH_TOKEN_INVALID";
    public const string AUTH_UNAUTHORIZED = "AUTH_UNAUTHORIZED";
    public const string AUTH_FORBIDDEN = "AUTH_FORBIDDEN";
    public const string AUTH_EMAIL_NOT_CONFIRMED = "AUTH_EMAIL_NOT_CONFIRMED";
    public const string AUTH_ACCOUNT_LOCKED = "AUTH_ACCOUNT_LOCKED";
    
    // ===================================
    // VALIDATION ERRORS
    // ===================================
    
    public const string VALIDATION_REQUIRED_FIELD = "VALIDATION_REQUIRED_FIELD";
    public const string VALIDATION_INVALID_EMAIL = "VALIDATION_INVALID_EMAIL";
    public const string VALIDATION_INVALID_FORMAT = "VALIDATION_INVALID_FORMAT";
    public const string VALIDATION_LENGTH_EXCEEDED = "VALIDATION_LENGTH_EXCEEDED";
    public const string VALIDATION_LENGTH_TOO_SHORT = "VALIDATION_LENGTH_TOO_SHORT";
    public const string VALIDATION_INVALID_RANGE = "VALIDATION_INVALID_RANGE";
    public const string VALIDATION_INVALID_ENUM = "VALIDATION_INVALID_ENUM";
    public const string VALIDATION_DUPLICATE_VALUE = "VALIDATION_DUPLICATE_VALUE";
    
    // ===================================
    // USER ERRORS
    // ===================================
    
    public const string USER_NOT_FOUND = "USER_NOT_FOUND";
    public const string USER_ALREADY_EXISTS = "USER_ALREADY_EXISTS";
    public const string USER_EMAIL_ALREADY_EXISTS = "USER_EMAIL_ALREADY_EXISTS";
    public const string USER_INVALID_PASSWORD = "USER_INVALID_PASSWORD";
    public const string USER_PASSWORD_TOO_WEAK = "USER_PASSWORD_TOO_WEAK";
    public const string USER_PROFILE_INCOMPLETE = "USER_PROFILE_INCOMPLETE";
    
    // ===================================
    // ORGANIZATION ERRORS
    // ===================================
    
    public const string ORG_NOT_FOUND = "ORG_NOT_FOUND";
    public const string ORG_ALREADY_EXISTS = "ORG_ALREADY_EXISTS";
    public const string ORG_MEMBER_NOT_FOUND = "ORG_MEMBER_NOT_FOUND";
    public const string ORG_MEMBER_ALREADY_EXISTS = "ORG_MEMBER_ALREADY_EXISTS";
    public const string ORG_INSUFFICIENT_PERMISSIONS = "ORG_INSUFFICIENT_PERMISSIONS";
    
    // ===================================
    // TEAM ERRORS
    // ===================================
    
    public const string TEAM_NOT_FOUND = "TEAM_NOT_FOUND";
    public const string TEAM_ALREADY_EXISTS = "TEAM_ALREADY_EXISTS";
    public const string TEAM_MEMBER_NOT_FOUND = "TEAM_MEMBER_NOT_FOUND";
    public const string TEAM_MEMBER_ALREADY_EXISTS = "TEAM_MEMBER_ALREADY_EXISTS";
    
    // ===================================
    // TASK ERRORS
    // ===================================
    
    public const string TASK_NOT_FOUND = "TASK_NOT_FOUND";
    public const string TASK_ALREADY_COMPLETED = "TASK_ALREADY_COMPLETED";
    public const string TASK_INVALID_STATUS_TRANSITION = "TASK_INVALID_STATUS_TRANSITION";
    public const string TASK_ASSIGNEE_NOT_IN_TEAM = "TASK_ASSIGNEE_NOT_IN_TEAM";
    public const string TASK_COMMENT_NOT_FOUND = "TASK_COMMENT_NOT_FOUND";
    
    // ===================================
    // MEETING ERRORS
    // ===================================
    
    public const string MEETING_NOT_FOUND = "MEETING_NOT_FOUND";
    public const string MEETING_ALREADY_STARTED = "MEETING_ALREADY_STARTED";
    public const string MEETING_ALREADY_ENDED = "MEETING_ALREADY_ENDED";
    public const string MEETING_TIME_CONFLICT = "MEETING_TIME_CONFLICT";
    public const string MEETING_ATTENDEE_NOT_FOUND = "MEETING_ATTENDEE_NOT_FOUND";
    
    // ===================================
    // CHAT ERRORS
    // ===================================
    
    public const string CHAT_ROOM_NOT_FOUND = "CHAT_ROOM_NOT_FOUND";
    public const string CHAT_MESSAGE_NOT_FOUND = "CHAT_MESSAGE_NOT_FOUND";
    public const string CHAT_NOT_MEMBER = "CHAT_NOT_MEMBER";
    public const string CHAT_ALREADY_MEMBER = "CHAT_ALREADY_MEMBER";
    
    // ===================================
    // NOTIFICATION ERRORS
    // ===================================
    
    public const string NOTIFICATION_NOT_FOUND = "NOTIFICATION_NOT_FOUND";
    public const string NOTIFICATION_ALREADY_READ = "NOTIFICATION_ALREADY_READ";
    
    // ===================================
    // FILE STORAGE ERRORS
    // ===================================
    
    public const string FILE_NOT_FOUND = "FILE_NOT_FOUND";
    public const string FILE_TOO_LARGE = "FILE_TOO_LARGE";
    public const string FILE_INVALID_TYPE = "FILE_INVALID_TYPE";
    public const string FILE_UPLOAD_FAILED = "FILE_UPLOAD_FAILED";
    public const string FILE_DOWNLOAD_FAILED = "FILE_DOWNLOAD_FAILED";
    
    // ===================================
    // CALENDAR ERRORS
    // ===================================
    
    public const string CALENDAR_EVENT_NOT_FOUND = "CALENDAR_EVENT_NOT_FOUND";
    public const string CALENDAR_EVENT_CONFLICT = "CALENDAR_EVENT_CONFLICT";
    
    // ===================================
    // GENERAL ERRORS
    // ===================================
    
    public const string GENERAL_INTERNAL_ERROR = "GENERAL_INTERNAL_ERROR";
    public const string GENERAL_NOT_FOUND = "GENERAL_NOT_FOUND";
    public const string GENERAL_CONFLICT = "GENERAL_CONFLICT";
    public const string GENERAL_BAD_REQUEST = "GENERAL_BAD_REQUEST";
    public const string GENERAL_SERVICE_UNAVAILABLE = "GENERAL_SERVICE_UNAVAILABLE";
    public const string GENERAL_RATE_LIMIT_EXCEEDED = "GENERAL_RATE_LIMIT_EXCEEDED";
    
    // ===================================
    // BUSINESS RULE ERRORS
    // ===================================
    
    public const string BUSINESS_RULE_VIOLATION = "BUSINESS_RULE_VIOLATION";
    public const string BUSINESS_OPERATION_NOT_ALLOWED = "BUSINESS_OPERATION_NOT_ALLOWED";
    public const string BUSINESS_CONCURRENCY_CONFLICT = "BUSINESS_CONCURRENCY_CONFLICT";
}
