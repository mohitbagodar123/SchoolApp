using System.Text.RegularExpressions;
using School.Messaging.Application.Common;

namespace School.Messaging.Infrastructure.Services;

public partial class TemplateRenderer : ITemplateRenderer
{
    [GeneratedRegex(@"\{([a-zA-Z0-9_]+)\}")]
    private static partial Regex VariableRegex();

    public string Render(string pattern, Dictionary<string, string> variables)
    {
        if (string.IsNullOrWhiteSpace(pattern))
        {
            return string.Empty;
        }

        return VariableRegex().Replace(pattern, match =>
        {
            var key = match.Groups[1].Value;
            return variables.TryGetValue(key, out var val) ? val : match.Value;
        });
    }
}
