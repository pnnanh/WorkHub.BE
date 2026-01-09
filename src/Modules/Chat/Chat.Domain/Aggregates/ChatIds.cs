namespace Chat.Domain.Aggregates;

public record ChatRoomId(Guid Value)
{
    public static ChatRoomId New() => new(Guid.NewGuid());
    public static ChatRoomId From(Guid value) => new(value);
    public override string ToString() => Value.ToString();
}

public record MessageId(Guid Value)
{
    public static MessageId New() => new(Guid.NewGuid());
    public static MessageId From(Guid value) => new(value);
    public override string ToString() => Value.ToString();
}
