using System;

namespace Calendar.API.Requests;

public sealed record UpdateEventRequest(
    string Title,
    string? Description,
    DateTime StartTime,
    DateTime EndTime,
    string? Location,
    bool IsAllDay);
