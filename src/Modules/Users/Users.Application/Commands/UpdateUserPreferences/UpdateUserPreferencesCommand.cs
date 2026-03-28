using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;

namespace Users.Application.Commands.UpdateUserPreferences;

public sealed record UpdateUserPreferencesCommand(
    Guid UserId,
    string? Theme,
    string? Language,
    string? TimeZone,
    bool EmailDigest,
    string? DateFormat
) : ICommand<Result>;
