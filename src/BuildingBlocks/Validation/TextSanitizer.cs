using Ganss.Xss;

namespace BuildingBlocks.Validation;

/// <summary>
/// Provides HTML/XSS sanitization for user-generated text content.
/// Strips all HTML tags for plain-text fields (defense-in-depth).
/// </summary>
public static class TextSanitizer
{
    private static readonly HtmlSanitizer PlainTextSanitizer = CreatePlainTextSanitizer();

    /// <summary>
    /// Sanitizes user input by stripping ALL HTML tags, leaving only plain text.
    /// Use for fields that should never contain markup (chat messages, comments, descriptions).
    /// </summary>
    public static string SanitizePlainText(string input)
    {
        if (string.IsNullOrWhiteSpace(input))
            return input;

        return PlainTextSanitizer.Sanitize(input);
    }

    private static HtmlSanitizer CreatePlainTextSanitizer()
    {
        var sanitizer = new HtmlSanitizer();
        sanitizer.AllowedTags.Clear();
        sanitizer.AllowedAttributes.Clear();
        sanitizer.AllowedCssProperties.Clear();
        sanitizer.AllowedSchemes.Clear();
        return sanitizer;
    }
}
