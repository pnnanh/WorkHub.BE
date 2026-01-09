using BuildingBlocks.Cqrs;
using BuildingBlocks.Result;

namespace Auth.Application.Commands.ChangePassword;

public record ChangePasswordCommand(
    Guid UserId,
    string OldPassword,
    string NewPassword
) : ICommand<Result>;
