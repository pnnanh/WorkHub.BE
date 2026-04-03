namespace BuildingBlocks.Results;

/// <summary>
/// Thrown when a Result invariant is violated at runtime.
/// </summary>
public sealed class ResultInvariantViolationException : Exception
{
    public string ErrorCode { get; }

    public ResultInvariantViolationException(string errorCode)
        : base(errorCode)
    {
        ErrorCode = errorCode;
    }
}
