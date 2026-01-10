using System;

namespace Meetings.API.Request;

public sealed record AddMinutesActionItemDto(
    string Description,
    Guid? AssignedToId,
    DateTime? DueDate);
