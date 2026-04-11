using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;
using Notifications.Application.ReadStores;
using Notifications.Domain.Repositories;
using SharedKernel.Application;
using NotificationAggregate = Notifications.Domain.Aggregates.Notification;

namespace Notifications.Application.Commands.SendNotification;

internal sealed class SendNotificationCommandHandler : ICommandHandler<SendNotificationCommand, Result<Guid>>
{
    private readonly INotificationRepository _notificationRepository;
    private readonly INotificationSettingsStore _notificationSettingsStore;
    private readonly INotificationsUnitOfWork _unitOfWork;
    private readonly IDateTimeProvider _dateTimeProvider;

    public SendNotificationCommandHandler(
        INotificationRepository notificationRepository,
        INotificationSettingsStore notificationSettingsStore,
        INotificationsUnitOfWork unitOfWork,
        IDateTimeProvider dateTimeProvider)
    {
        _notificationRepository = notificationRepository;
        _notificationSettingsStore = notificationSettingsStore;
        _unitOfWork = unitOfWork;
        _dateTimeProvider = dateTimeProvider;
    }

    public async Task<Result<Guid>> Handle(SendNotificationCommand request, CancellationToken cancellationToken)
    {
        var settings = await _notificationSettingsStore.GetAsync(request.UserId, cancellationToken);
        if (IsSuppressedBySettings(request.RelatedEntityType, settings))
            return Result<Guid>.Success(Guid.Empty);

        var notificationResult = NotificationAggregate.Create(
            request.UserId,
            request.Type,
            request.Title,
            request.Message,
            _dateTimeProvider.UtcNow,
            request.Data,
            request.RelatedEntityType,
            request.RelatedEntityId,
            priority: request.Priority);

        if (notificationResult.IsFailure)
            return Result<Guid>.Failure(notificationResult.Error);

        await _notificationRepository.AddAsync(notificationResult.Value, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<Guid>.Success(notificationResult.Value.Id.Value);
    }

    private static bool IsSuppressedBySettings(string? relatedEntityType, Queries.GetNotificationSettings.NotificationSettingsDto settings)
    {
        if (string.IsNullOrWhiteSpace(relatedEntityType))
            return false;

        return relatedEntityType.Trim().ToLowerInvariant() switch
        {
            "task" => !settings.TaskAssignments,
            "meeting" => !settings.MeetingInvites,
            "comment" => !settings.Comments,
            "mention" => !settings.Mentions,
            _ => false
        };
    }
}
