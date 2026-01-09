using BuildingBlocks.Cqrs;
using BuildingBlocks.Result;
using Users.Domain.Repositories;

namespace Auth.Application.Commands.ResetPassword;

internal sealed class ResetPasswordCommandHandler : ICommandHandler<ResetPasswordCommand, Result>
{
    private readonly IUserRepository _userRepository;

    public ResetPasswordCommandHandler(IUserRepository userRepository)
    {
        _userRepository = userRepository;
    }

    public async Task<Result> Handle(ResetPasswordCommand request, CancellationToken cancellationToken)
    {
        // Find user by reset token (need to add this method to repository)
        // For now, we'll need to implement a way to find user by reset token
        // This is a security consideration - we don't want to expose which email has which token

        return Result.Failure(
            Error.Validation("Auth.NotImplemented", "Reset password flow requires additional repository method"));

        // TODO: Implement proper token lookup
        // var user = await _userRepository.GetByResetTokenAsync(request.ResetToken, cancellationToken);
        // if (user is null)
        //     return Result.Failure(Error.NotFound("Auth.InvalidToken", "Invalid or expired reset token"));
        //
        // var resetResult = user.ResetPassword(request.ResetToken, request.NewPassword);
        // if (resetResult.IsFailure)
        //     return resetResult;
        //
        // await _userRepository.UpdateAsync(user, cancellationToken);
        //
        // return Result.Success();
    }
}
