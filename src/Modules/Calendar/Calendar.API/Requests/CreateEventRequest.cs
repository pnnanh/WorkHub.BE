using System;
using System.Collections.Generic;
using Calendar.Domain.ValueObjects;
using SharedKernel.Domain.Enums;

namespace Calendar.API.Requests;

public sealed record CreateEventRequest(
    string Title,
    string? Description,
    DateTime StartTime,
    DateTime EndTime,
    EventType EventType,
    string? Location,
    bool IsAllDay,
    List<Guid>? AttendeeIds,
    string? TimeZoneId = null,
    RecurrenceRule? Recurrence = null);

