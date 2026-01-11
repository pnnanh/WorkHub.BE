using System;

namespace Meetings.API.Requests;

public sealed record AddMinutesActionItemDto(
    string Description,
    Guid? AssignedToId,
    DateTime? DueDate);
