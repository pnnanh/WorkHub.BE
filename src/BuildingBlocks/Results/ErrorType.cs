namespace BuildingBlocks.Results;

/// <summary>
/// Represents the type of error
/// </summary>
public enum ErrorType
{
    None,
    Validation,
    NotFound,
    Conflict,
    Unauthorized,
    Forbidden,
    Internal
}
