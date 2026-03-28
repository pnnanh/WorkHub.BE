using FluentAssertions;
using NetArchTest.Rules;
using System.Reflection;

namespace UnitTests.Architecture;

public class ArchitectureRulesTests
{
    private static readonly string[] DomainAssemblyNames =
    [
        "Auth.Domain",
        "Users.Domain",
        "Tasks.Domain",
        "Organization.Domain",
        "Teams.Domain",
        "Calendar.Domain",
        "Meetings.Domain",
        "Chat.Domain",
        "Notifications.Domain",
        "FileStorage.Domain",
        "AuditLog.Domain"
    ];

    private static readonly string[] ApplicationAssemblyNames =
    [
        "Auth.Application",
        "Users.Application",
        "Tasks.Application",
        "Organization.Application",
        "Teams.Application",
        "Calendar.Application",
        "Meetings.Application",
        "Chat.Application",
        "Notifications.Application",
        "FileStorage.Application",
        "AuditLog.Application"
    ];

    [Fact(DisplayName = "ARCH-P0 Domain assemblies should not depend on EF Core")]
    public void Domain_ShouldNotDependOnEntityFramework()
    {
        var domainAssemblies = LoadAssemblies(DomainAssemblyNames);

        foreach (var assembly in domainAssemblies)
        {
            var result = Types.InAssembly(assembly)
                .ShouldNot()
                .HaveDependencyOnAny("Microsoft.EntityFrameworkCore")
                .GetResult();

            result.IsSuccessful.Should().BeTrue($"{assembly.GetName().Name} should not reference EF Core");
        }
    }

    [Fact(DisplayName = "ARCH-P0 Domain assemblies should not depend on ASP.NET Core")]
    public void Domain_ShouldNotDependOnAspNetCore()
    {
        var domainAssemblies = LoadAssemblies(DomainAssemblyNames);

        foreach (var assembly in domainAssemblies)
        {
            var result = Types.InAssembly(assembly)
                .ShouldNot()
                .HaveDependencyOnAny("Microsoft.AspNetCore")
                .GetResult();

            result.IsSuccessful.Should().BeTrue($"{assembly.GetName().Name} should not reference ASP.NET Core");
        }
    }

    [Fact(DisplayName = "ARCH-P1 Application assemblies should not depend on Infrastructure namespaces")]
    public void Application_ShouldNotDependOnInfrastructureNamespaces()
    {
        var applicationAssemblies = LoadAssemblies(ApplicationAssemblyNames);

        foreach (var assembly in applicationAssemblies)
        {
            var result = Types.InAssembly(assembly)
                .ShouldNot()
                .HaveDependencyOnAny("Infrastructure")
                .GetResult();

            result.IsSuccessful.Should().BeTrue($"{assembly.GetName().Name} should not reference Infrastructure namespaces");
        }
    }

    private static Assembly[] LoadAssemblies(IEnumerable<string> assemblyNames)
    {
        return assemblyNames
            .Select(Assembly.Load)
            .ToArray();
    }
}
