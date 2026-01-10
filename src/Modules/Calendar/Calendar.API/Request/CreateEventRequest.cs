using System;
using System.Collections.Generic;
using SharedKernel.Domain.Enums;

namespace Calendar.API.Request;

public sealed record CreateEventRequest(
    string Title,
    string? Description,
    DateTime StartTime,
    DateTime EndTime,
    EventType EventType,
    string? Location,
    bool IsAllDay,
    List<Guid>? AttendeeIds);
