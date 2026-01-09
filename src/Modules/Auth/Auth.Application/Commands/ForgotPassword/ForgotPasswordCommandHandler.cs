using BuildingBlocks.Cqrs;
using BuildingBlocks.Result;
using Users.Domain.Repositories;

namespace Auth.Application.Commands.ForgotPassword;

internal sealed class ForgotPasswordCommandHandler : ICommandHandler<ForgotPasswordCommand, Result>
{
    private readonly IUserRepository _userRepository;

    public ForgotPasswordCommandHandler(IUserRepository userRepository)
    {
        _userRepository = userRepository;
    }

    public async Task<Result> Handle(ForgotPasswordCommand request, CancellationToken cancellationToken)
    {
        var user = await _userRepository.GetByEmailAsync(request.Email, cancellationToken);
        
        // Don't reveal if user exists for security
        if (user is null)
            return Result.Success();

        var tokenResult = user.GeneratePasswordResetToken();
        if (tokenResult.IsFailure)
            return Result.Success(); // Still return success for security

        await _userRepository.UpdateAsync(user, cancellationToken);

        // TODO: Send email with reset token
        // This should be handled by domain event handler

        return Result.Success();
    }
}
