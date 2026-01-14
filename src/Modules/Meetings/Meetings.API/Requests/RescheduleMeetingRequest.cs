using System;

namespace Meetings.API.Requests;

public sealed record RescheduleMeetingRequest(
    DateTime NewStartTime,
    DateTime NewEndTime);
