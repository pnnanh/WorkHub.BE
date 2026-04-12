using System;
using System.Collections.Generic;

namespace Meetings.API.Requests;

public sealed record CreateMeetingRequest(
    string Title,
    string? Description,
    DateTime StartTime,
    DateTime EndTime,
    Guid? OrganizationId,
    Guid? TeamId,
    string? Location,
    string? MeetingUrl,
    List<Guid>? AttendeeIds,
    bool RequiredAttendees);
