using System;

namespace Meetings.API.Request;

public sealed record AddAttendeeRequest(
    Guid UserId,
    bool IsRequired);
