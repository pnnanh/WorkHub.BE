namespace Organization.API.Requests;

public sealed class TransferOwnershipRequest
{
    public Guid NewOwnerId { get; init; }
}
