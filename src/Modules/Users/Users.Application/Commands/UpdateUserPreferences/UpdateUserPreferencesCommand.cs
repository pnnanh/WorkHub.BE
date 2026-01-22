using BuildingBlocks.Cqrs;
using BuildingBlocks.Result;

namespace Users.Application.Commands.UpdateUserPreferences;

public sealed record UpdateUserPreferencesCommand(
    Guid UserId,
    string? Theme,
    string? Language,
    string? TimeZone,
    bool EmailDigest,
    string? DateFormat
) : ICommand<Result>;
