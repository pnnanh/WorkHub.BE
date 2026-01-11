using System;
using SharedKernel.Domain.Enums;

namespace Tasks.API.Requests;

public sealed record UpdateTaskRequest(
    string Title,
    string? Description,
    TaskPriority Priority,
    DateTime? DueDate);
