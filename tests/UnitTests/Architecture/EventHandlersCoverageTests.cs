using FluentAssertions;
using System.Reflection;

namespace UnitTests.Architecture;

public class EventHandlersCoverageTests
{
    [Fact(DisplayName = "PHASE5: Chat API exposes exactly 10 event handlers and all are idempotent")]
    public void ChatEventHandlers_ShouldMatchExpectedCount_AndUseIdempotentBase()
    {
        var assembly = Assembly.Load("Chat.API");

        var handlers = assembly.GetTypes()
            .Where(type => type.IsClass && !type.IsAbstract)
            .Where(type => type.Namespace == "Chat.API.EventHandlers")
            .Where(type => !type.Name.Contains("<", StringComparison.Ordinal))
            .ToList();

        handlers.Should().HaveCount(10);

        foreach (var handler in handlers)
        {
            InheritsIdempotentBase(handler).Should().BeTrue(
                $"{handler.Name} must inherit IdempotentDomainEventHandler<T>");
        }
    }

    [Fact(DisplayName = "PHASE5: Notifications module exposes 16 event handlers and all are idempotent")]
    public void NotificationEventHandlers_ShouldMatchExpectedCount_AndUseIdempotentBase()
    {
        var assembly = Assembly.Load("Notifications.Application");

        var handlers = assembly.GetTypes()
            .Where(type => type.IsClass && !type.IsAbstract)
            .Where(type => type.Namespace == "Notifications.Application.Events")
            .Where(type => type.Name.EndsWith("Handler", StringComparison.Ordinal))
            .ToList();

        handlers.Should().HaveCount(16);

        foreach (var handler in handlers)
        {
            InheritsIdempotentBase(handler).Should().BeTrue(
                $"{handler.Name} must inherit IdempotentDomainEventHandler<T>");
        }
    }

    private static bool InheritsIdempotentBase(Type type)
    {
        var current = type.BaseType;
        while (current is not null)
        {
            if (current.IsGenericType &&
                current.GetGenericTypeDefinition().FullName == "BuildingBlocks.IntegrationEvents.IdempotentDomainEventHandler`1")
            {
                return true;
            }

            current = current.BaseType;
        }

        return false;
    }
}
