namespace Organization.Domain.Aggregates;

public record OrganizationId(Guid Value)
{
    public static OrganizationId New() => new(Guid.NewGuid());
    public static OrganizationId From(Guid value) => new(value);
    public override string ToString() => Value.ToString();
}
