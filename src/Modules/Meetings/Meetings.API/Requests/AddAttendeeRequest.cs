using System;

namespace Meetings.API.Requests;

public sealed record AddAttendeeRequest(
    Guid UserId,
    bool IsRequired);
