using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;

namespace Notifications.Application.Queries.GetNotificationSettings;

internal sealed class GetNotificationSettingsQueryHandler : IQueryHandler<GetNotificationSettingsQuery, Result<NotificationSettingsDto>>
{
    public Task<Result<NotificationSettingsDto>> Handle(GetNotificationSettingsQuery request, CancellationToken cancellationToken)
    {
        return Task.FromResult(
            Result<NotificationSettingsDto>.Failure(
                Error.Validation(
                    ErrorCodes.FeatureNotImplemented,
                    "Notification setting retrieval is not implemented yet")));
    }
}
