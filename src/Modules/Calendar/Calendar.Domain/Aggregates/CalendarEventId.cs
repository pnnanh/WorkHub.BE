namespace Calendar.Domain.Aggregates;

public record CalendarEventId(Guid Value)
{
    public static CalendarEventId New() => new(Guid.NewGuid());
    public static CalendarEventId From(Guid value) => new(value);
    public override string ToString() => Value.ToString();
}
