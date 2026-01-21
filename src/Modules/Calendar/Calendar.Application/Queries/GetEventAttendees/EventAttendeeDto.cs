using SharedKernel.Domain.Enums;

namespace Calendar.Application.Queries.GetEventAttendees;

public sealed record EventAttendeeDto(
    Guid AttendeeId,
    Guid UserId,
    string? UserName,
    AttendeeResponseStatus ResponseStatus,
    DateTime? RespondedAt);
