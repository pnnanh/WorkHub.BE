namespace Meetings.API.Requests;

public sealed class CancelMeetingRequest
{
    public string? CancellationReason { get; init; }
}
