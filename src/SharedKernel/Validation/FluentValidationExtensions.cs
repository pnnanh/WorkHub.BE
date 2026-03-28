using FluentValidation;

namespace SharedKernel.Validation;

public static class FluentValidationExtensions
{
    // Plan-aligned alias for required Guid identifiers.
    public static IRuleBuilderOptions<T, Guid> RuleForGuidId<T>(
        this IRuleBuilder<T, Guid> ruleBuilder,
        string fieldName)
        => ruleBuilder.RuleForRequiredGuid(fieldName);

    public static IRuleBuilderOptions<T, Guid> RuleForRequiredGuid<T>(
        this IRuleBuilder<T, Guid> ruleBuilder,
        string fieldName)
    {
        return ruleBuilder
            .NotEmpty()
            .WithMessage($"{fieldName} is required");
    }

    // Plan-aligned alias for optional description rules.
    public static IRuleBuilderOptions<T, string?> RuleForDescription<T>(
        this IRuleBuilder<T, string?> ruleBuilder,
        int maxLength = 2000)
        => ruleBuilder.RuleForOptionalDescription(maxLength);

    public static IRuleBuilderOptions<T, string> RuleForTitle<T>(
        this IRuleBuilder<T, string> ruleBuilder,
        string fieldName,
        int maxLength = 200)
    {
        return ruleBuilder
            .NotEmpty().WithMessage($"{fieldName} is required")
            .MinimumLength(3).WithMessage($"{fieldName} must be at least 3 characters")
            .MaximumLength(maxLength).WithMessage($"{fieldName} cannot exceed {maxLength} characters");
    }

    public static IRuleBuilderOptions<T, string?> RuleForOptionalDescription<T>(
        this IRuleBuilder<T, string?> ruleBuilder,
        int maxLength = 2000)
    {
        return ruleBuilder
            .Must(description => string.IsNullOrWhiteSpace(description) || description.Length <= maxLength)
            .WithMessage($"Description cannot exceed {maxLength} characters");
    }

    public static IRuleBuilderOptions<T, string> RuleForEmailAddress<T>(
        this IRuleBuilder<T, string> ruleBuilder)
    {
        return ruleBuilder
            .NotEmpty().WithMessage("Email is required")
            .EmailAddress().WithMessage("Invalid email format")
            .MaximumLength(255).WithMessage("Email cannot exceed 255 characters");
    }

    // Plan-aligned alias for email rules.
    public static IRuleBuilderOptions<T, string> RuleForEmail<T>(
        this IRuleBuilder<T, string> ruleBuilder)
        => ruleBuilder.RuleForEmailAddress();

    public static IRuleBuilderOptions<T, string> RuleForStrongPassword<T>(
        this IRuleBuilder<T, string> ruleBuilder,
        string requiredMessage)
    {
        return ruleBuilder
            .NotEmpty().WithMessage(requiredMessage)
            .MinimumLength(8).WithMessage("Password must be at least 8 characters")
            .Matches(@"[A-Z]").WithMessage("Password must contain at least one uppercase letter")
            .Matches(@"[a-z]").WithMessage("Password must contain at least one lowercase letter")
            .Matches(@"\d").WithMessage("Password must contain at least one digit");
    }

    // Plan-aligned alias for password rules.
    public static IRuleBuilderOptions<T, string> RuleForPassword<T>(
        this IRuleBuilder<T, string> ruleBuilder,
        string requiredMessage)
        => ruleBuilder.RuleForStrongPassword(requiredMessage);

    public static IRuleBuilderOptions<T, DateTime> RuleForStartTimeNotInPast<T>(
        this IRuleBuilder<T, DateTime> ruleBuilder,
        string requiredMessage)
    {
        return ruleBuilder
            .NotEmpty().WithMessage(requiredMessage)
            .GreaterThanOrEqualTo(DateTime.UtcNow.AddMinutes(-5))
            .WithMessage("Start time cannot be in the past");
    }

    public static IRuleBuilderOptions<T, DateTime> RuleForEndTimeAfterStart<T>(
        this IRuleBuilder<T, DateTime> ruleBuilder,
        Func<T, DateTime> startAccessor,
        string requiredMessage)
    {
        return ruleBuilder
            .NotEmpty().WithMessage(requiredMessage)
            .Must((model, endTime) => endTime > startAccessor(model))
            .WithMessage("End time must be after start time");
    }

    // Plan-aligned reusable date range rule for non-nullable ranges.
    public static IRuleBuilderOptions<T, DateTime> RuleForDateRange<T>(
        this IRuleBuilder<T, DateTime> endRuleBuilder,
        Func<T, DateTime> startAccessor,
        string endFieldName)
    {
        return endRuleBuilder
            .NotEmpty().WithMessage($"{endFieldName} is required")
            .Must((model, endDate) => endDate > startAccessor(model))
            .WithMessage($"{endFieldName} must be after start date");
    }

    // Plan-aligned reusable date range rule for nullable end dates.
    public static IRuleBuilderOptions<T, DateTime?> RuleForDateRange<T>(
        this IRuleBuilder<T, DateTime?> endRuleBuilder,
        Func<T, DateTime?> startAccessor,
        string endFieldName)
    {
        return endRuleBuilder
            .Must((model, endDate) => !endDate.HasValue || !startAccessor(model).HasValue || endDate > startAccessor(model))
            .WithMessage($"{endFieldName} must be after start date");
    }
}