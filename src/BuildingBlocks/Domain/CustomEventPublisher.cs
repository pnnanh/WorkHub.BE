using Microsoft.Extensions.DependencyInjection;

namespace BuildingBlocks.Domain;

/// <summary>
/// In-house domain event publisher that resolves all handlers from DI and executes them sequentially.
/// </summary>
public sealed class CustomEventPublisher : IEventPublisher
{
    private readonly IServiceProvider _serviceProvider;

    public CustomEventPublisher(IServiceProvider serviceProvider)
    {
        _serviceProvider = serviceProvider;
    }

    public async Task Publish(IDomainEvent domainEvent, CancellationToken cancellationToken = default)
    {
        var domainEventType = domainEvent.GetType();
        var handlerType = typeof(IDomainEventHandler<>).MakeGenericType(domainEventType);
        var handlers = _serviceProvider.GetServices(handlerType).Cast<object>().ToList();

        if (handlers.Count == 0)
        {
            return;
        }

        var handleMethod = handlerType.GetMethod("Handle")
            ?? throw new InvalidOperationException($"Handle method not found on {handlerType.FullName}");

        foreach (var handler in handlers)
        {
            var task = handleMethod.Invoke(handler, new object[] { domainEvent, cancellationToken }) as Task
                ?? throw new InvalidOperationException($"Handle method on {handlerType.FullName} did not return a Task");

            await task;
        }
    }
}
