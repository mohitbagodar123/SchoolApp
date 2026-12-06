namespace School.Identity.Application.Common;

/// <summary>
/// Normalizes Indian mobile numbers to E.164 (<c>+91XXXXXXXXXX</c>) and produces match candidates
/// for querying legacy 10-digit or <c>91</c>-prefixed rows.
/// </summary>
public static class MobileNumberNormalizer
{
    public static string Standardize(string mobile)
    {
        var digits = new string(mobile.Where(char.IsDigit).ToArray());
        if (digits.Length == 10)
        {
            return "+91" + digits;
        }
        if (digits.Length == 12 && digits.StartsWith("91", StringComparison.Ordinal))
        {
            return "+" + digits;
        }
        return mobile.Trim();
    }

    public static IReadOnlyList<string> GetMatchCandidates(string mobile)
    {
        var standardized = Standardize(mobile);
        var candidates = new HashSet<string>(StringComparer.Ordinal) { standardized };

        var trimmed = mobile.Trim();
        if (!string.IsNullOrEmpty(trimmed))
        {
            candidates.Add(trimmed);
        }

        if (standardized.Length == 13 && standardized.StartsWith("+91", StringComparison.Ordinal))
        {
            var tenDigit = standardized[3..];
            candidates.Add(tenDigit);
            candidates.Add("91" + tenDigit);
        }

        return [.. candidates];
    }
}
