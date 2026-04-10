namespace Tasks.API.Requests;

public sealed record ReorderChecklistItemsRequest(List<Guid> OrderedItemIds);
