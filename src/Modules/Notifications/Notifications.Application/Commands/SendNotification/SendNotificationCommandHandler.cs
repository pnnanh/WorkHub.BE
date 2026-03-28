using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using Notifications.Domain.Repositories;
using SharedKernel.Interfaces;
using NotificationAggregate = Notifications.Domain.Aggregates.Notification;

namespace Notifications.Application.Commands.SendNotification;

internal sealed class SendNotificationCommandHandler : ICommandHandler<SendNotificationCommand, Result<Guid>>
{
    private readonly INotificationRepository _notificationRepository;
    private readonly INotificationsUnitOfWork _unitOfWork;

    public SendNotificationCommandHandler(
        INotificationRepository notificationRepository,
        INotificationsUnitOfWork unitOfWork)
    {
        _notificationRepository = notificationRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<Guid>> Handle(SendNotificationCommand request, CancellationToken cancellationToken)
    {
        var notificationResult = NotificationAggregate.Create(
            request.UserId,
            request.Type,
            request.Title,
            request.Message,
            DateTimeOffset.UtcNow.UtcDateTime,
            request.Data,
            request.RelatedEntityType,
            request.RelatedEntityId);

        if (notificationResult.IsFailure)
            return Result<Guid>.Failure(notificationResult.Error);

        await _notificationRepository.AddAsync(notificationResult.Value, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<Guid>.Success(notificationResult.Value.Id.Value);
    }
}
