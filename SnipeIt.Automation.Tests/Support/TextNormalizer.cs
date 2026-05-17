namespace SnipeIt.Automation.Tests.Support;

public static class TextNormalizer
{
    public static string NormalizeWhitespace(string value)
    {
        var parts = value.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        return string.Join(' ', parts);
    }

    public static string UserNameForAssertion(string selectedUserText)
    {
        return PrimaryDropdownTextForAssertion(selectedUserText);
    }

    public static string PrimaryDropdownTextForAssertion(string selectedDropdownText)
    {
        var normalized = NormalizeWhitespace(selectedDropdownText);
        var withoutParentheses = normalized.Split('(', 2)[0];
        var withoutDashMetadata = withoutParentheses.Split(" - ", 2, StringSplitOptions.None)[0];

        return string.IsNullOrWhiteSpace(withoutDashMetadata)
            ? normalized
            : withoutDashMetadata.Trim();
    }
}
