using BuildingBlocks.Results;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace BuildingBlocks.Cqrs;

/// <summary>
/// In-house request sender that resolves handlers directly from DI.
/// </summary>
public sealed class CustomRequestSender : IRequestSender
{
    private readonly IServiceProvider _serviceProvider;

    public CustomRequestSender(IServiceProvider serviceProvider)
    {
        _serviceProvider = serviceProvider;
    }

    public async Task Send(ICommand command, CancellationToken cancellationToken = default)
    {
        var commandType = command.GetType();
        var handlerType = typeof(ICommandHandler<>).MakeGenericType(commandType);
        var handler = _serviceProvider.GetRequiredService(handlerType);

        var handleMethod = handlerType.GetMethod("Handle")
            ?? throw new InvalidOperationException($"Handle method not found on {handlerType.FullName}");

        var task = handleMethod.Invoke(handler, new object[] { command, cancellationToken }) as Task
            ?? throw new InvalidOperationException($"Handle method on {handlerType.FullName} did not return a Task");

        await task;
    }

    public async Task<TResponse> Send<TResponse>(ICommand<TResponse> command, CancellationToken cancellationToken = default)
    {
        var validationFailure = await TryBuildValidationFailureResponseAsync<TResponse>(command, cancellationToken);
        if (validationFailure.HasFailure)
        {
            return validationFailure.Failure!;
        }

        var commandType = command.GetType();
        var handlerType = typeof(ICommandHandler<,>).MakeGenericType(commandType, typeof(TResponse));
        var handler = _serviceProvider.GetRequiredService(handlerType);

        var handleMethod = handlerType.GetMethod("Handle")
            ?? throw new InvalidOperationException($"Handle method not found on {handlerType.FullName}");

        var task = handleMethod.Invoke(handler, new object[] { command, cancellationToken }) as Task<TResponse>
            ?? throw new InvalidOperationException($"Handle method on {handlerType.FullName} did not return Task<{typeof(TResponse).Name}>");

        return await task;
    }

    public async Task<TResponse> Send<TResponse>(IQuery<TResponse> query, CancellationToken cancellationToken = default)
    {
        var validationFailure = await TryBuildValidationFailureResponseAsync<TResponse>(query, cancellationToken);
        if (validationFailure.HasFailure)
        {
            return validationFailure.Failure!;
        }

        var queryType = query.GetType();
        var handlerType = typeof(IQueryHandler<,>).MakeGenericType(queryType, typeof(TResponse));
        var handler = _serviceProvider.GetRequiredService(handlerType);

        var handleMethod = handlerType.GetMethod("Handle")
            ?? throw new InvalidOperationException($"Handle method not found on {handlerType.FullName}");

        var task = handleMethod.Invoke(handler, new object[] { query, cancellationToken }) as Task<TResponse>
            ?? throw new InvalidOperationException($"Handle method on {handlerType.FullName} did not return Task<{typeof(TResponse).Name}>");

        return await task;
    }

    private async Task<(bool HasFailure, TResponse? Failure)> TryBuildValidationFailureResponseAsync<TResponse>(
        object request,
        CancellationToken cancellationToken)
    {
        // Keep parity with existing ValidationBehavior that handles only Result/Result<T> responses.
        if (!typeof(Result).IsAssignableFrom(typeof(TResponse)))
        {
            return (false, default);
        }

        var requestType = request.GetType();
        var validatorType = typeof(IValidator<>).MakeGenericType(requestType);
        var validators = _serviceProvider.GetServices(validatorType).Cast<IValidator>().ToList();

        if (validators.Count == 0)
        {
            return (false, default);
        }

        var validationContext = new ValidationContext<object>(request);
        var validationResults = await Task.WhenAll(
            validators.Select(v => v.ValidateAsync(validationContext, cancellationToken)));

        var failures = validationResults
            .Where(r => !r.IsValid)
            .SelectMany(r => r.Errors)
            .ToList();

        if (failures.Count == 0)
        {
            return (false, default);
        }

        var errorMessage = string.Join("; ", failures.Select(f => f.ErrorMessage));
        var error = Error.Validation("Validation.Failed", errorMessage);

        if (typeof(TResponse) == typeof(Result))
        {
            return (true, (TResponse)(object)Result.Failure(error));
        }

        var failureFactory = typeof(TResponse).GetMethod("Failure", new[] { typeof(Error) });
        if (failureFactory is null)
        {
            throw new InvalidOperationException(
                $"Type {typeof(TResponse).FullName} must expose static Failure(Error) to support validation parity.");
        }

        var failure = failureFactory.Invoke(null, new object[] { error });
        return (true, (TResponse?)failure);
    }
}
