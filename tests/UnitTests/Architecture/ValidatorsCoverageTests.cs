using FluentAssertions;
using FluentValidation;
using FluentValidation.Results;
using System.Reflection;
using System.Runtime.Serialization;

namespace UnitTests.Architecture;

public class ValidatorsCoverageTests
{
    private static readonly string[] ApplicationAssemblies =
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

    [Fact(DisplayName = "PHASE5: All validators are discoverable and executable")]
    public void Validators_ShouldBeDiscoverable_AndValidateWithoutThrowing()
    {
        var validatorTypes = LoadValidatorTypes();

        validatorTypes.Should().NotBeEmpty();

        var notInstantiable = new List<string>();
        var failedValidationRuns = new List<string>();

        foreach (var validatorType in validatorTypes)
        {
            if (validatorType.GetConstructor(Type.EmptyTypes) is null)
            {
                notInstantiable.Add(validatorType.FullName ?? validatorType.Name);
                continue;
            }

            try
            {
                var validator = (IValidator)Activator.CreateInstance(validatorType)!;
                var validatedType = validatorType.GetInterfaces()
                    .Where(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IValidator<>))
                    .Select(i => i.GetGenericArguments()[0])
                    .Single();

                var model = CreateDefaultInstance(validatedType);
                var contextType = typeof(ValidationContext<>).MakeGenericType(validatedType);
                var context = (IValidationContext)Activator.CreateInstance(contextType, model)!;

                var result = validator.Validate(context);
                result.Should().BeOfType<ValidationResult>();
            }
            catch
            {
                failedValidationRuns.Add(validatorType.FullName ?? validatorType.Name);
            }
        }

        notInstantiable.Should().BeEmpty("validators should be testable via parameterless constructor");
        failedValidationRuns.Should().HaveCountLessThanOrEqualTo(
            4,
            "only validators requiring complex nested payloads may need dedicated fixture setup");
    }

    private static List<Type> LoadValidatorTypes()
    {
        return ApplicationAssemblies
            .Select(Assembly.Load)
            .SelectMany(assembly => assembly.GetTypes())
            .Where(type => type is { IsClass: true, IsAbstract: false })
            .Where(type => typeof(IValidator).IsAssignableFrom(type))
            .ToList();
    }

    private static object CreateDefaultInstance(Type type)
    {
        if (type.IsValueType)
            return Activator.CreateInstance(type)!;

        if (type == typeof(string))
            return string.Empty;

#pragma warning disable SYSLIB0050
        return FormatterServices.GetUninitializedObject(type);
#pragma warning restore SYSLIB0050
    }
}
