namespace Chat.Application.EventHandlers;

using BuildingBlocks.Idempotency;
using BuildingBlocks.IntegrationEvents;
using Chat.Domain.Repositories;
using Microsoft.Extensions.Logging;
using SharedKernel.Domain.Enums;

public sealed class UserDeactivatedRemoveChatMembershipHandler
    : IdempotentDomainEventHandler<UserDeactivatedIntegrationEvent>
{
    private readonly IChatRoomRepository _chatRoomRepository;
    private readonly IChatUnitOfWork _unitOfWork;

    public UserDeactivatedRemoveChatMembershipHandler(
        IChatRoomRepository chatRoomRepository,
        IChatUnitOfWork unitOfWork,
        IIdempotencyStore idempotency,
        ILogger<UserDeactivatedRemoveChatMembershipHandler> logger)
        : base(idempotency, logger)
    {
        _chatRoomRepository = chatRoomRepository;
        _unitOfWork = unitOfWork;
    }

    protected override async Task<string> HandleCoreAsync(
        UserDeactivatedIntegrationEvent notification, CancellationToken cancellationToken)
    {
        var rooms = await _chatRoomRepository.GetByUserIdAsync(
            notification.UserId, cancellationToken);

        var removedCount = 0;
        foreach (var room in rooms)
        {
            // Only remove from Group and Channel rooms
            // Direct rooms: keep but mark user as "deactivated"
            if (room.Type is ChatRoomType.Group or ChatRoomType.Channel)
            {
                var result = room.RemoveMember(notification.UserId);
                if (result.IsSuccess)
                {
                    removedCount++;
                    await _chatRoomRepository.UpdateAsync(room, cancellationToken);
                }
            }
        }

        return $"UserId: {notification.UserId}, RoomsUpdated: {removedCount}";
    }
}
