using System;
using SharedKernel.Domain.Enums;

namespace Tasks.API.Request;

public sealed record CreateTaskRequest(
    Guid OrganizationId,
    Guid? TeamId,
    string Title,
    string? Description,
    TaskPriority Priority,
    DateTime? DueDate);
