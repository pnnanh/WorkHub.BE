using System;

namespace Meetings.API.Request;

public sealed record RescheduleMeetingRequest(
    DateTime NewStartTime,
    DateTime NewEndTime);
