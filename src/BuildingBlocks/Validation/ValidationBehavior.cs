using FluentValidation;
using BuildingBlocks.Results;

namespace BuildingBlocks.Validation;

/// <summary>
/// Validation helper retained for backward compatibility during mediator migration.
/// </summary>
public static class ValidationBehavior
{
    public static async Task<Result> ValidateAsync<TRequest>(
        TRequest request,
        IEnumerable<IValidator<TRequest>> validators,
        CancellationToken cancellationToken)
    {
        if (!validators.Any())
        {
            return Result.Success();
        }

        var context = new ValidationContext<TRequest>(request);

        var validationResults = await Task.WhenAll(
            validators.Select(v => v.ValidateAsync(context, cancellationToken)));

        var failures = validationResults
            .Where(r => !r.IsValid)
            .SelectMany(r => r.Errors)
            .ToList();

        if (failures.Any())
        {
            var errorMessage = string.Join("; ", failures.Select(f => f.ErrorMessage));
            var error = Error.Validation(ErrorCodes.ValidationFailed, errorMessage);
            return Result.Failure(error);
        }

        return Result.Success();
    }
}
