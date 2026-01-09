namespace Teams.Domain.Aggregates;

public record TeamId(Guid Value)
{
    public static TeamId New() => new(Guid.NewGuid());
    public static TeamId From(Guid value) => new(value);
    public override string ToString() => Value.ToString();
}
