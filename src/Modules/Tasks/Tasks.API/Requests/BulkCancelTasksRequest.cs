namespace Tasks.API.Requests;

public sealed record BulkCancelTasksRequest(List<Guid> TaskIds);
