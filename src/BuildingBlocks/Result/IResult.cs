namespace BuildingBlocks.Result;

/// <summary>
/// Marker interface that exposes the success flag without reflection.
/// Implemented by both <see cref="Result"/> and <see cref="Result{T}"/>.
/// </summary>
public interface IResult
{
    bool IsSuccess { get; }
    bool IsFailure { get; }
    Error Error { get; }
}
