using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;

namespace Notifications.Application.Commands.UpdateNotificationSettings;

internal sealed class UpdateNotificationSettingsCommandHandler : ICommandHandler<UpdateNotificationSettingsCommand, Result>
{
    public Task<Result> Handle(UpdateNotificationSettingsCommand request, CancellationToken cancellationToken)
    {
        return Task.FromResult(
            Result.Failure(
                Error.Validation(
                    ErrorCodes.FeatureNotImplemented,
                    "Notification setting updates are not implemented yet")));
    }
}
