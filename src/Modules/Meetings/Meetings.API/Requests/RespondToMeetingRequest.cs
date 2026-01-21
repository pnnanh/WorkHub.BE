using SharedKernel.Domain.Enums;

namespace Meetings.API.Requests;

public sealed class RespondToMeetingRequest
{
    public AttendeeResponseStatus Response { get; init; }
}
