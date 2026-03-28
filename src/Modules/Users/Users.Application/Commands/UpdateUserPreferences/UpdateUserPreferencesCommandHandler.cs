using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;

namespace Users.Application.Commands.UpdateUserPreferences;

internal sealed class UpdateUserPreferencesCommandHandler : ICommandHandler<UpdateUserPreferencesCommand, Result>
{
    public Task<Result> Handle(UpdateUserPreferencesCommand request, CancellationToken cancellationToken)
    {
        // Placeholder: Would update user preferences in database
        return Task.FromResult(Result.Success());
    }
}
