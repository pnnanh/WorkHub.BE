using SharedKernel.Domain.Enums;

namespace Tasks.API.Request;

public sealed record ChangeTaskStatusRequest(TaskStatus NewStatus);
