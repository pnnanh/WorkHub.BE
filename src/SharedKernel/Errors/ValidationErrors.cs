using BuildingBlocks.Results;

namespace SharedKernel.Errors;

/// <summary>
/// Common validation errors used across all modules
/// </summary>
public static class ValidationErrors
{
    public static Error RequiredField(string fieldName) =>
        Error.Validation(
            ErrorCodes.ValidationRequiredField,
            "Required field is missing",
            new Dictionary<string, object> { ["field"] = fieldName });

    public static Error InvalidEmail(string fieldName = "email") =>
        Error.Validation(
            ErrorCodes.ValidationInvalidEmail,
            "Invalid email format",
            new Dictionary<string, object> { ["field"] = fieldName });

    public static Error InvalidFormat(string fieldName, string expectedFormat) =>
        Error.Validation(
            ErrorCodes.ValidationInvalidFormat,
            "Invalid format",
            new Dictionary<string, object> 
            { 
                ["field"] = fieldName,
                ["expectedFormat"] = expectedFormat
            });

    public static Error LengthExceeded(string fieldName, int maxLength, int actualLength) =>
        Error.Validation(
            ErrorCodes.ValidationLengthExceeded,
            "Value exceeds maximum length",
            new Dictionary<string, object>
            {
                ["field"] = fieldName,
                ["maxLength"] = maxLength,
                ["actualLength"] = actualLength
            });

    public static Error LengthTooShort(string fieldName, int minLength, int actualLength) =>
        Error.Validation(
            ErrorCodes.ValidationLengthTooShort,
            "Value is too short",
            new Dictionary<string, object>
            {
                ["field"] = fieldName,
                ["minLength"] = minLength,
                ["actualLength"] = actualLength
            });

    public static Error InvalidRange(string fieldName, object min, object max) =>
        Error.Validation(
            ErrorCodes.ValidationInvalidRange,
            "Value is out of valid range",
            new Dictionary<string, object>
            {
                ["field"] = fieldName,
                ["min"] = min,
                ["max"] = max
            });

    public static Error DuplicateValue(string fieldName, object value) =>
        Error.Validation(
            ErrorCodes.ValidationDuplicateValue,
            "Value already exists",
            new Dictionary<string, object>
            {
                ["field"] = fieldName,
                ["value"] = value
            });
}
