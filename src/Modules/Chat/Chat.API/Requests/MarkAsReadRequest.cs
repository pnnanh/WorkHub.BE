namespace Chat.API.Requests;

public sealed class MarkAsReadRequest
{
    public Guid LastReadMessageId { get; init; }
}
