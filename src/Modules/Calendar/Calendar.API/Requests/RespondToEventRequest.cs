using SharedKernel.Domain.Enums;

namespace Calendar.API.Requests;

public sealed class RespondToEventRequest
{
    public AttendeeResponseStatus Response { get; init; }
}
