using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;

namespace Notifications.Application.Commands.UpdateNotificationSettings;

internal sealed class UpdateNotificationSettingsCommandHandler : ICommandHandler<UpdateNotificationSettingsCommand, Result>
{
    public Task<Result> Handle(UpdateNotificationSettingsCommand request, CancellationToken cancellationToken)
    {
        // Placeholder: Would update user notification preferences in database
        // For now, just return success
        return Task.FromResult(Result.Success());
    }
}
