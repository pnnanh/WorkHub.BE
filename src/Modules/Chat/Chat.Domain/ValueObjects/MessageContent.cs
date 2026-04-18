using BuildingBlocks.Domain;
using BuildingBlocks.Results;
using BuildingBlocks.Validation;

namespace Chat.Domain.ValueObjects;

public sealed record MessageContent : ValueObject
{
    public string Value { get; private init; }

    private MessageContent(string value)
    {
        Value = value;
    }

    public static Result<MessageContent> Create(string content)
    {
        if (string.IsNullOrWhiteSpace(content))
            return Result<MessageContent>.Failure(
                Error.Validation(ErrorCodes.MessageContentEmpty, "Message content is required"));

        content = TextSanitizer.SanitizePlainText(content);

        if (content.Length > 5000)
            return Result<MessageContent>.Failure(
                Error.Validation(ErrorCodes.MessageContentTooLong, "Message content cannot exceed 5000 characters"));

        return Result<MessageContent>.Success(new MessageContent(content.Trim()));
    }

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Value;
    }
}
