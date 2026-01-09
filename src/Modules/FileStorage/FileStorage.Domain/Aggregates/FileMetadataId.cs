namespace FileStorage.Domain.Aggregates;

public record FileMetadataId(Guid Value)
{
    public static FileMetadataId New() => new(Guid.NewGuid());
    public static FileMetadataId From(Guid value) => new(value);
    public override string ToString() => Value.ToString();
}
