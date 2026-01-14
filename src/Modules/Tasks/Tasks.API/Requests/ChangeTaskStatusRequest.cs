using SharedKernel.Domain.Enums;

namespace Tasks.API.Requests;

public sealed record ChangeTaskStatusRequest(SharedKernel.Domain.Enums.TaskStatus NewStatus);
