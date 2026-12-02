namespace School.Records.Domain;

/// <summary>
/// Normalizes Indian mobile numbers into canonical +91 format and produces lookup candidates
/// so legacy 10-digit and +91-prefixed records resolve uniformly.
/// </summary>
public static class IndianMobileNormalizer
{
    public static string Normalize(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return string.Empty;
        }

        var digits = new string(raw.Where(char.IsDigit).ToArray());
        if (digits.Length == 10)
        {
            return "+91" + digits;
        }

        if (digits.Length == 11 && digits.StartsWith('0'))
        {
            return "+91" + digits[1..];
        }

        if (digits.Length == 12 && digits.StartsWith("91", StringComparison.Ordinal))
        {
            return "+" + digits;
        }

        return raw.Trim();
    }

    public static IReadOnlyList<string> GetMatchCandidates(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return [];
        }

        var candidates = new HashSet<string>(StringComparer.Ordinal);
        var trimmed = raw.Trim();
        candidates.Add(trimmed);

        var stripped = trimmed.Replace(" ", "", StringComparison.Ordinal).Replace("-", "", StringComparison.Ordinal);
        if (!string.IsNullOrWhiteSpace(stripped))
        {
            candidates.Add(stripped);
        }

        var normalized = Normalize(raw);
        if (!string.IsNullOrWhiteSpace(normalized))
        {
            candidates.Add(normalized);
            if (normalized.StartsWith("+91", StringComparison.Ordinal) && normalized.Length == 13)
            {
                candidates.Add(normalized[3..]); // 10-digit form
                candidates.Add(normalized[1..]); // 91XXXXXXXXXX form
            }
        }

        return candidates.ToList();
    }
}
