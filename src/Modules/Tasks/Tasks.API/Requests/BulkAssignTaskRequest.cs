namespace Tasks.API.Requests;

public sealed record BulkAssignTaskRequest(List<Guid> TaskIds, Guid AssigneeId);
