using BuildingBlocks.Cqrs;
using BuildingBlocks.Results;

namespace Auth.Application.Commands.ResetPassword;

public record ResetPasswordCommand(
    string ResetToken,
    string NewPassword
) : ICommand<Result>;
