namespace BuildingBlocks.Results;

/// <summary>
/// Represents the result of an operation without a value
/// </summary>
public class Result : IResult
{
    public bool IsSuccess { get; }
    public bool IsFailure => !IsSuccess;
    public Error Error { get; }

    protected Result(bool isSuccess, Error error)
    {
        if (isSuccess && error != Error.None)
            throw new ResultInvariantViolationException(ErrorCodes.ResultSuccessCannotHaveError);

        if (!isSuccess && error == Error.None)
            throw new ResultInvariantViolationException(ErrorCodes.ResultFailureMustHaveError);

        IsSuccess = isSuccess;
        Error = error;
    }

    public static Result Success() => new(true, Error.None);

    public static Result Failure(Error error) => new(false, error);

    public static implicit operator Result(Error error) => Failure(error);
}
