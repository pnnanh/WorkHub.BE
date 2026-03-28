using BuildingBlocks.Domain;

namespace BuildingBlocks.IntegrationEvents;

public sealed record MessageSentIntegrationEvent(
    Guid MessageId,
    Guid ChatRoomId,
    Guid SenderId,
    string Content) : DomainEvent;
