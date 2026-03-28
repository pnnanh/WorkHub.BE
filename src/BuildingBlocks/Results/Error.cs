namespace BuildingBlocks.Results;

/// <summary>
/// Represents an error with optional metadata for additional context
/// </summary>
public sealed record Error
{
    public static readonly Error None = new(ErrorType.None, string.Empty, string.Empty, null);

    public ErrorType Type { get; }
    public string Code { get; }
    public string Message { get; }
    public Dictionary<string, object>? Metadata { get; }

    private Error(ErrorType type, string code, string message, Dictionary<string, object>? metadata)
    {
        Type = type;
        Code = code;
        Message = message;
        Metadata = metadata;
    }

    public static Error Validation(string code, string message, Dictionary<string, object>? metadata = null) =>
        new(ErrorType.Validation, code, message, metadata);

    public static Error NotFound(string code, string message, Dictionary<string, object>? metadata = null) =>
        new(ErrorType.NotFound, code, message, metadata);

    public static Error Conflict(string code, string message, Dictionary<string, object>? metadata = null) =>
        new(ErrorType.Conflict, code, message, metadata);

    public static Error Unauthorized(string code, string message, Dictionary<string, object>? metadata = null) =>
        new(ErrorType.Unauthorized, code, message, metadata);

    public static Error Forbidden(string code, string message, Dictionary<string, object>? metadata = null) =>
        new(ErrorType.Forbidden, code, message, metadata);

    public static Error Internal(string code, string message, Dictionary<string, object>? metadata = null) =>
        new(ErrorType.Internal, code, message, metadata);

    // Helper method to add metadata
    public Error WithMetadata(string key, object value)
    {
        var metadata = Metadata != null 
            ? new Dictionary<string, object>(Metadata) 
            : new Dictionary<string, object>();
        
        metadata[key] = value;
        
        return new Error(Type, Code, Message, metadata);
    }
}
