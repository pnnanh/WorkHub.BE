using BuildingBlocks.Idempotency;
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
            ?? throw new InvalidOperationException(ErrorCodes.CqrsHandlerMethodNotFound);

        var task = handleMethod.Invoke(handler, new object[] { command, cancellationToken }) as Task
            ?? throw new InvalidOperationException(ErrorCodes.CqrsHandlerInvalidReturnType);

        await task;
    }

    public async Task<TResponse> Send<TResponse>(ICommand<TResponse> command, CancellationToken cancellationToken = default)
    {
        var guardFailure = TryBuildSystemGuardFailureResponse<TResponse>(command);
        if (guardFailure.HasFailure)
        {
            return guardFailure.Failure!;
        }

        var idempotencyFailure = await TryBuildIdempotencyFailureResponseAsync<TResponse>(command, cancellationToken);
        if (idempotencyFailure.HasFailure)
        {
            return idempotencyFailure.Failure!;
        }

        var validationFailure = await TryBuildValidationFailureResponseAsync<TResponse>(command, cancellationToken);
        if (validationFailure.HasFailure)
        {
            return validationFailure.Failure!;
        }

        var commandType = command.GetType();
        var handlerType = typeof(ICommandHandler<,>).MakeGenericType(commandType, typeof(TResponse));
        var handler = _serviceProvider.GetRequiredService(handlerType);

        var handleMethod = handlerType.GetMethod("Handle")
            ?? throw new InvalidOperationException(ErrorCodes.CqrsHandlerMethodNotFound);

        var task = handleMethod.Invoke(handler, new object[] { command, cancellationToken }) as Task<TResponse>
            ?? throw new InvalidOperationException(ErrorCodes.CqrsHandlerInvalidReturnType);

        var response = await task;
        await TryMarkIdempotentRequestAsProcessedAsync(command, response, cancellationToken);

        return response;
    }

    public async Task<TResponse> Send<TResponse>(IQuery<TResponse> query, CancellationToken cancellationToken = default)
    {
        var guardFailure = TryBuildSystemGuardFailureResponse<TResponse>(query);
        if (guardFailure.HasFailure)
        {
            return guardFailure.Failure!;
        }

        var validationFailure = await TryBuildValidationFailureResponseAsync<TResponse>(query, cancellationToken);
        if (validationFailure.HasFailure)
        {
            return validationFailure.Failure!;
        }

        var queryType = query.GetType();
        var handlerType = typeof(IQueryHandler<,>).MakeGenericType(queryType, typeof(TResponse));
        var handler = _serviceProvider.GetRequiredService(handlerType);

        var handleMethod = handlerType.GetMethod("Handle")
            ?? throw new InvalidOperationException(ErrorCodes.CqrsHandlerMethodNotFound);

        var task = handleMethod.Invoke(handler, new object[] { query, cancellationToken }) as Task<TResponse>
            ?? throw new InvalidOperationException(ErrorCodes.CqrsHandlerInvalidReturnType);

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
        var error = Error.Validation(ErrorCodes.ValidationFailed, errorMessage);

        if (typeof(TResponse) == typeof(Result))
        {
            return (true, (TResponse)(object)Result.Failure(error));
        }

        var failureFactory = typeof(TResponse).GetMethod("Failure", new[] { typeof(Error) });
        if (failureFactory is null)
        {
            throw new InvalidOperationException(
                ErrorCodes.CqrsValidationFailureFactoryMissing);
        }

        var failure = failureFactory.Invoke(null, new object[] { error });
        return (true, (TResponse?)failure);
    }

    private (bool HasFailure, TResponse? Failure) TryBuildSystemGuardFailureResponse<TResponse>(object request)
    {
        if (!typeof(Result).IsAssignableFrom(typeof(TResponse)))
        {
            return (false, default);
        }

        var guardContext = _serviceProvider.GetService<ISystemGuardContext>();

        if (request is IRequiresOrganizationContext && (guardContext is null || !guardContext.HasOrganizationContext))
        {
            return TryBuildFailureResponse<TResponse>(
                Error.Forbidden(
                    ErrorCodes.OrganizationContextRequired,
                    "Organization context is required for this operation."));
        }

        if (request is IBypassOrganizationScope && (guardContext is null || !guardContext.CanBypassOrganizationScope))
        {
            return TryBuildFailureResponse<TResponse>(
                Error.Forbidden(
                    ErrorCodes.OrganizationScopeBypassForbidden,
                    "Bypass organization scope is restricted to owner operations."));
        }

        return (false, default);
    }

    private async Task<(bool HasFailure, TResponse? Failure)> TryBuildIdempotencyFailureResponseAsync<TResponse>(
        object request,
        CancellationToken cancellationToken)
    {
        if (!typeof(Result).IsAssignableFrom(typeof(TResponse))
            || request is not IIdempotencyRequest idempotencyRequest
            || idempotencyRequest.IdempotencyKey is not { } idempotencyKey)
        {
            return (false, default);
        }

        var idempotencyStore = _serviceProvider.GetService<IIdempotencyStore>();
        if (idempotencyStore is null)
        {
            return (false, default);
        }

        var handlerType = request.GetType().FullName;
        if (await idempotencyStore.HasProcessedAsync(idempotencyKey, handlerType, cancellationToken))
        {
            return TryBuildFailureResponse<TResponse>(
                Error.Conflict(
                    ErrorCodes.IdempotencyDuplicateRequest,
                    "Duplicate idempotent request."));
        }

        return (false, default);
    }

    private async Task TryMarkIdempotentRequestAsProcessedAsync<TResponse>(
        object request,
        TResponse response,
        CancellationToken cancellationToken)
    {
        if (!typeof(Result).IsAssignableFrom(typeof(TResponse))
            || request is not IIdempotencyRequest idempotencyRequest
            || idempotencyRequest.IdempotencyKey is not { } idempotencyKey)
        {
            return;
        }

        var idempotencyStore = _serviceProvider.GetService<IIdempotencyStore>();
        if (idempotencyStore is null || !IsResultSuccess(response))
        {
            return;
        }

        var handlerType = request.GetType().FullName;
        await idempotencyStore.MarkAsProcessedAsync(idempotencyKey, handlerType, null, cancellationToken);
    }

    private static bool IsResultSuccess<TResponse>(TResponse response)
    {
        if (response is not Result result)
        {
            return false;
        }

        return result.IsSuccess;
    }

    private static (bool HasFailure, TResponse? Failure) TryBuildFailureResponse<TResponse>(Error error)
    {
        if (typeof(TResponse) == typeof(Result))
        {
            return (true, (TResponse)(object)Result.Failure(error));
        }

        var failureFactory = typeof(TResponse).GetMethod("Failure", new[] { typeof(Error) });
        if (failureFactory is null)
        {
            throw new InvalidOperationException(
                ErrorCodes.CqrsValidationFailureFactoryMissing);
        }

        var failure = failureFactory.Invoke(null, new object[] { error });
        return (true, (TResponse?)failure);
    }
}
