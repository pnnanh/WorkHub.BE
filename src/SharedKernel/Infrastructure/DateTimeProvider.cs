using SharedKernel.Application;

namespace SharedKernel.Infrastructure;

/// <summary>
/// Default implementation of IDateTimeProvider
/// </summary>
public sealed class DateTimeProvider : IDateTimeProvider
{
    public DateTime UtcNow => DateTime.UtcNow;
    public DateTime Now => DateTime.Now;
    public DateOnly Today => DateOnly.FromDateTime(DateTime.Today);
}
