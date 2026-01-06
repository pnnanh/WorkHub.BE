namespace SharedKernel.Application;

/// <summary>
/// Interface for providing current date and time
/// </summary>
public interface IDateTimeProvider
{
    DateTime UtcNow { get; }
    DateTime Now { get; }
    DateOnly Today { get; }
}
