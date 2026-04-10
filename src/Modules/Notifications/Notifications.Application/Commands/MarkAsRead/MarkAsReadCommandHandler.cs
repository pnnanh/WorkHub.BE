using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using Notifications.Domain.Aggregates;
using Notifications.Domain.Repositories;
using SharedKernel.Interfaces;

namespace Notifications.Application.Commands.MarkAsRead;

internal sealed class MarkAsReadCommandHandler : ICommandHandler<MarkAsReadCommand, Result>
{
    private readonly INotificationRepository _notificationRepository;
    private readonly ICurrentUserService _currentUserService;
    private readonly INotificationsUnitOfWork _unitOfWork;

    public MarkAsReadCommandHandler(
        INotificationRepository notificationRepository,
        ICurrentUserService currentUserService,
        INotificationsUnitOfWork unitOfWork)
    {
        _notificationRepository = notificationRepository;
        _currentUserService = currentUserService;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result> Handle(MarkAsReadCommand request, CancellationToken cancellationToken)
    {
        if (_currentUserService.UserId is not { } currentUserId)
            return Result.Failure(Error.Unauthorized(ErrorCodes.UserNotAuthenticated, "User must be authenticated"));

        var notification = await _notificationRepository.GetByIdAsync(
            NotificationId.From(request.NotificationId),
            cancellationToken);

        if (notification is null)
            return Result.Failure(Error.NotFound(ErrorCodes.NotificationNotFound, "Notification not found"));

        if (notification.UserId != currentUserId)
            return Result.Failure(Error.Forbidden(ErrorCodes.NotificationNotFound, "Notification not found"));

        var markResult = notification.MarkAsRead(DateTimeOffset.UtcNow.UtcDateTime);
        if (markResult.IsFailure)
        {
            // Idempotency: if already read, treat as success — caller intent is satisfied
            if (notification.IsRead)
                return Result.Success();

            return markResult;
        }

        await _notificationRepository.UpdateAsync(notification, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
