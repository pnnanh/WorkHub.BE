namespace BuildingBlocks;

using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

/// <summary>
/// Redacts known sensitive fields from JSON-serialized event payloads.
/// Used by audit logging to prevent credential exposure.
/// </summary>
public static class SensitiveFieldRedactor
{
    private const string RedactedValue = "[REDACTED]";

    // Case-insensitive field names to redact
    private static readonly HashSet<string> SensitiveFields = new(StringComparer.OrdinalIgnoreCase)
    {
        "Password", "PasswordHash", "NewPassword", "OldPassword", "CurrentPassword",
        "Token", "AccessToken", "RefreshToken",
        "Secret", "ApiKey", "ConnectionString",
        "SecurityStamp", "VerificationToken", "ResetToken"
    };

    /// <summary>
    /// Serializes an object to JSON with sensitive fields redacted.
    /// </summary>
    public static string SerializeWithRedaction<T>(T value)
    {
        var json = JsonSerializer.Serialize(value, JsonOptions);
        return RedactJsonString(json);
    }

    /// <summary>
    /// Redacts sensitive fields in an existing JSON string.
    /// </summary>
    public static string RedactJsonString(string json)
    {
        try
        {
            using var document = JsonDocument.Parse(json);
            using var stream = new MemoryStream();
            using var writer = new Utf8JsonWriter(stream, new JsonWriterOptions { Indented = false });
            RedactElement(document.RootElement, writer);
            writer.Flush();
            return Encoding.UTF8.GetString(stream.ToArray());
        }
        catch
        {
            // If parsing fails, return the original — don't break audit logging
            return json;
        }
    }

    private static void RedactElement(JsonElement element, Utf8JsonWriter writer)
    {
        switch (element.ValueKind)
        {
            case JsonValueKind.Object:
                writer.WriteStartObject();
                foreach (var property in element.EnumerateObject())
                {
                    writer.WritePropertyName(property.Name);
                    if (SensitiveFields.Contains(property.Name))
                        writer.WriteStringValue(RedactedValue);
                    else
                        RedactElement(property.Value, writer);
                }
                writer.WriteEndObject();
                break;

            case JsonValueKind.Array:
                writer.WriteStartArray();
                foreach (var item in element.EnumerateArray())
                    RedactElement(item, writer);
                writer.WriteEndArray();
                break;

            default:
                element.WriteTo(writer);
                break;
        }
    }

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };
}
