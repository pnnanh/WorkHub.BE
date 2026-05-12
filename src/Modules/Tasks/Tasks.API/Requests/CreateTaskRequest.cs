using System;
using SharedKernel.Domain.Enums;

namespace Tasks.API.Requests;

public sealed record CreateTaskRequest(
    Guid OrganizationId,
    Guid? TeamId,
    string Title,
    string? Description,
    TaskPriority Priority,
    DateTime? DueDate,
    Guid? AssigneeId);
