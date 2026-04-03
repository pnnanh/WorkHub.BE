using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using Notifications.Domain.Aggregates;
using Notifications.Domain.Repositories;
using SharedKernel.Interfaces;

namespace Notifications.Application.Commands.DeleteNotification;

internal sealed class DeleteNotificationCommandHandler : ICommandHandler<DeleteNotificationCommand, Result>
{
    private readonly INotificationRepository _notificationRepository;
    private readonly INotificationsUnitOfWork _unitOfWork;

    public DeleteNotificationCommandHandler(
        INotificationRepository notificationRepository,
        INotificationsUnitOfWork unitOfWork)
    {
        _notificationRepository = notificationRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result> Handle(DeleteNotificationCommand request, CancellationToken cancellationToken)
    {
        var notification = await _notificationRepository.GetByIdAsync(
            NotificationId.From(request.NotificationId),
            cancellationToken);

        if (notification is null)
            return Result.Failure(Error.NotFound(ErrorCodes.NotificationNotFound, "Notification not found"));

        await _notificationRepository.DeleteAsync(notification, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
