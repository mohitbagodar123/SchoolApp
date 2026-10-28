namespace School.Tenancy.Application.Common;

public static class CsvSanitizer
{
    private static readonly char[] InjectionChars = ['=', '+', '-', '@', '\t', '\r'];

    public static string Neutralize(string? input)
    {
        if (string.IsNullOrEmpty(input))
        {
            return string.Empty;
        }

        if (Array.Exists(InjectionChars, c => c == input[0]))
        {
            return "'" + input;
        }

        var trimmed = input.Trim();
        if (trimmed.Length > 0 && Array.Exists(InjectionChars, c => c == trimmed[0]))
        {
            return "'" + trimmed;
        }

        return trimmed;
    }

    public static string StripLeadingApostrophe(string? input)
    {
        if (string.IsNullOrEmpty(input))
        {
            return string.Empty;
        }

        if (input.StartsWith('\'') && input.Length > 1 && Array.Exists(InjectionChars, c => c == input[1]))
        {
            return input[1..];
        }

        return input;
    }
}
