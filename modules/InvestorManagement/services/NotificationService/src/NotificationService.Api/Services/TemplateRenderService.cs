namespace NotificationService.Api.Services;

public interface ITemplateRenderService
{
    (string Title, string Body) Render(string? templateKey, string title, string body, IReadOnlyDictionary<string, string>? variables);
}

public sealed class TemplateRenderService : ITemplateRenderService
{
    public (string Title, string Body) Render(string? templateKey, string title, string body, IReadOnlyDictionary<string, string>? variables)
    {
        if (variables is null || variables.Count == 0)
        {
            return (title, body);
        }

        var renderedTitle = title;
        var renderedBody = body;
        foreach (var pair in variables)
        {
            renderedTitle = renderedTitle.Replace($"{{{{{pair.Key}}}}}", pair.Value, StringComparison.OrdinalIgnoreCase);
            renderedBody = renderedBody.Replace($"{{{{{pair.Key}}}}}", pair.Value, StringComparison.OrdinalIgnoreCase);
        }
        return (renderedTitle, renderedBody);
    }
}
