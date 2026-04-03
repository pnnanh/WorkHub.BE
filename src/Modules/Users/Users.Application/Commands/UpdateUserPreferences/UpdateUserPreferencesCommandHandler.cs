using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;

namespace Users.Application.Commands.UpdateUserPreferences;

internal sealed class UpdateUserPreferencesCommandHandler : ICommandHandler<UpdateUserPreferencesCommand, Result>
{
    public Task<Result> Handle(UpdateUserPreferencesCommand request, CancellationToken cancellationToken)
    {
        return Task.FromResult(
            Result.Failure(
                Error.Validation(
                    ErrorCodes.FeatureNotImplemented,
                    "User preference updates are not implemented yet")));
    }
}
