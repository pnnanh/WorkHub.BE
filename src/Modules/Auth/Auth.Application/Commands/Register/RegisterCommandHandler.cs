using BuildingBlocks.Cqrs;
using BuildingBlocks.Result;
using SharedKernel.Domain.ValueObjects;
using Users.Domain.Aggregates;
using Users.Domain.Repositories;

namespace Auth.Application.Commands.Register;

internal sealed class RegisterCommandHandler : ICommandHandler<RegisterCommand, Result<Guid>>
{
    private readonly IUserRepository _userRepository;

    public RegisterCommandHandler(IUserRepository userRepository)
    {
        _userRepository = userRepository;
    }

    public async Task<Result<Guid>> Handle(RegisterCommand request, CancellationToken cancellationToken)
    {
        // Check if email already exists
        var emailExists = await _userRepository.ExistsAsync(request.Email, cancellationToken);
        if (emailExists)
        {
            return Result<Guid>.Failure(
                Error.Conflict("Auth.EmailExists", "Email is already registered"));
        }

        // Create Email value object
        var emailResult = Email.Create(request.Email);
        if (emailResult.IsFailure)
            return Result<Guid>.Failure(emailResult.Error);

        // Create User aggregate
        var userResult = User.Create(
            emailResult.Value,
            request.FirstName,
            request.LastName,
            request.Password);

        if (userResult.IsFailure)
            return Result<Guid>.Failure(userResult.Error);

        // Save user
        await _userRepository.AddAsync(userResult.Value, cancellationToken);

        return Result<Guid>.Success(userResult.Value.Id.Value);
    }
}
