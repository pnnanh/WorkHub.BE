using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using Notifications.Domain.Aggregates;
using Notifications.Domain.Repositories;
using SharedKernel.Application;
using SharedKernel.Interfaces;

namespace Notifications.Application.Commands.DeleteNotification;

internal sealed class DeleteNotificationCommandHandler : ICommandHandler<DeleteNotificationCommand, Result>
{
    private readonly INotificationRepository _notificationRepository;
    private readonly ICurrentUserService _currentUserService;
    private readonly INotificationsUnitOfWork _unitOfWork;
    private readonly IDateTimeProvider _dateTimeProvider;

    public DeleteNotificationCommandHandler(
        INotificationRepository notificationRepository,
        ICurrentUserService currentUserService,
        INotificationsUnitOfWork unitOfWork,
        IDateTimeProvider dateTimeProvider)
    {
        _notificationRepository = notificationRepository;
        _currentUserService = currentUserService;
        _unitOfWork = unitOfWork;
        _dateTimeProvider = dateTimeProvider;
    }

    public async Task<Result> Handle(DeleteNotificationCommand request, CancellationToken cancellationToken)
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

        var deleteResult = notification.SoftDelete(_dateTimeProvider.UtcNow);
        if (deleteResult.IsFailure)
            return deleteResult;

        await _notificationRepository.UpdateAsync(notification, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
