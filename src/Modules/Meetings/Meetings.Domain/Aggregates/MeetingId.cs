namespace Meetings.Domain.Aggregates;

public record MeetingId(Guid Value)
{
    public static MeetingId New() => new(Guid.NewGuid());
    public static MeetingId From(Guid value) => new(value);
    public override string ToString() => Value.ToString();
}
