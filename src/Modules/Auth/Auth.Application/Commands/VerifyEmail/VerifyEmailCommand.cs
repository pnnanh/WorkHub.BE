using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;

namespace Auth.Application.Commands.VerifyEmail;

public record VerifyEmailCommand(
    Guid UserId,
    string VerificationToken
) : ICommand<Result>;
