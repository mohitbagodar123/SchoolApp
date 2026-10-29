namespace School.Messaging.Application.Common;

public interface ITemplateRenderer
{
    string Render(string pattern, Dictionary<string, string> variables);
}
