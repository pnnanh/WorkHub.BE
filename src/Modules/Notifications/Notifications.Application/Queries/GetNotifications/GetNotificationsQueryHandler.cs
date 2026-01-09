using BuildingBlocks.Cqrs;
using BuildingBlocks.Result;
using Notifications.Domain.Repositories;
using SharedKernel.Interfaces;

namespace Notifications.Application.Queries.GetNotifications;

internal sealed class GetNotificationsQueryHandler
    : IQueryHandler<GetNotificationsQuery, Result<List<NotificationDto>>>
{
    private readonly INotificationRepository _notificationRepository;
    private readonly ICurrentUserService _currentUserService;

    public GetNotificationsQueryHandler(
        INotificationRepository notificationRepository,
        ICurrentUserService currentUserService)
    {
        _notificationRepository = notificationRepository;
        _currentUserService = currentUserService;
    }

    public async Task<Result<List<NotificationDto>>> Handle(
        GetNotificationsQuery request,
        CancellationToken cancellationToken)
    {
        var currentUserId = _currentUserService.UserId
            ?? throw new InvalidOperationException("User must be authenticated");

        var notifications = await _notificationRepository.GetByUserIdAsync(
            currentUserId,
            request.OnlyUnread,
            request.PageSize,
            request.PageNumber,
            cancellationToken);

        var dtos = notifications.Select(n => new NotificationDto(
            n.Id.Value,
            n.Type,
            n.Title,
            n.Message,
            n.Data,
            n.RelatedEntityType,
            n.RelatedEntityId,
            n.IsRead,
            n.ReadAt,
            n.CreatedAt,
            n.ExpiresAt
        )).ToList();

        return Result<List<NotificationDto>>.Success(dtos);
    }
}
