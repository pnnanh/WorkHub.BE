using BuildingBlocks.Domain;
using Microsoft.Extensions.DependencyInjection;
using System.Reflection;

namespace BuildingBlocks.Cqrs;

public static class CqrsServiceRegistrationExtensions
{
    private static readonly Type CommandHandlerOpenType = typeof(ICommandHandler<>);
    private static readonly Type CommandHandlerWithResponseOpenType = typeof(ICommandHandler<,>);
    private static readonly Type QueryHandlerOpenType = typeof(IQueryHandler<,>);
    private static readonly Type DomainEventHandlerOpenType = typeof(IDomainEventHandler<>);

    /// <summary>
    /// Explicitly registers custom CQRS/domain handler abstractions to support custom mediator runtime modes.
    /// </summary>
    public static IServiceCollection RegisterCustomMediatorAbstractionsFromAssemblies(
        this IServiceCollection services,
        params Assembly[] assemblies)
    {
        var implementations = assemblies
            .Distinct()
            .SelectMany(a => a.GetTypes())
            .Where(t => t is { IsAbstract: false, IsInterface: false })
            .ToList();

        foreach (var implementation in implementations)
        {
            var contracts = implementation
                .GetInterfaces()
                .Where(IsSupportedHandlerInterface)
                .ToList();

            foreach (var contract in contracts)
            {
                var serviceType = NormalizeServiceType(contract);
                var implementationType = NormalizeImplementationType(implementation);

                if (!services.Any(sd =>
                        sd.ServiceType == serviceType &&
                        sd.ImplementationType == implementationType))
                {
                    services.AddScoped(serviceType, implementationType);
                }
            }
        }

        return services;
    }

    private static bool IsSupportedHandlerInterface(Type interfaceType)
    {
        if (!interfaceType.IsGenericType)
        {
            return false;
        }

        var genericType = interfaceType.GetGenericTypeDefinition();

        return genericType == CommandHandlerOpenType
            || genericType == CommandHandlerWithResponseOpenType
            || genericType == QueryHandlerOpenType
            || genericType == DomainEventHandlerOpenType;
    }

    private static Type NormalizeServiceType(Type contract)
    {
        return contract.IsGenericType && contract.ContainsGenericParameters
            ? contract.GetGenericTypeDefinition()
            : contract;
    }

    private static Type NormalizeImplementationType(Type implementation)
    {
        return implementation.IsGenericType && implementation.ContainsGenericParameters
            ? implementation.GetGenericTypeDefinition()
            : implementation;
    }
}
