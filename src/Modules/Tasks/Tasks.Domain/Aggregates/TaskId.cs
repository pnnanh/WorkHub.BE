namespace Tasks.Domain.Aggregates;

public record TaskId(Guid Value)
{
    public static TaskId New() => new(Guid.NewGuid());
    public static TaskId From(Guid value) => new(value);
    public override string ToString() => Value.ToString();
}
