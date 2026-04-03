using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using Notifications.Domain.Aggregates;
using Notifications.Domain.Repositories;
using SharedKernel.Interfaces;

namespace Notifications.Application.Commands.MarkAsRead;

internal sealed class MarkAsReadCommandHandler : ICommandHandler<MarkAsReadCommand, Result>
{
    private readonly INotificationRepository _notificationRepository;
    private readonly INotificationsUnitOfWork _unitOfWork;

    public MarkAsReadCommandHandler(
        INotificationRepository notificationRepository,
        INotificationsUnitOfWork unitOfWork)
    {
        _notificationRepository = notificationRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result> Handle(MarkAsReadCommand request, CancellationToken cancellationToken)
    {
        var notification = await _notificationRepository.GetByIdAsync(
            NotificationId.From(request.NotificationId),
            cancellationToken);

        if (notification is null)
            return Result.Failure(Error.NotFound(ErrorCodes.NotificationNotFound, "Notification not found"));

        var markResult = notification.MarkAsRead(DateTimeOffset.UtcNow.UtcDateTime);
        if (markResult.IsFailure)
            return markResult;

        await _notificationRepository.UpdateAsync(notification, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
