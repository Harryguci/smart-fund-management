using System.Text.RegularExpressions;
using ETLPipelineService.Core.Interfaces;

namespace ETLPipelineService.Transformers;

public class TextCleaner : ITransformer<string, string>
{
    private static readonly Regex HtmlRegex = new("<.*?>", RegexOptions.Compiled);

    public Task<string> TransformAsync(string input, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(input)) return Task.FromResult(string.Empty);

        // Strip HTML
        var cleaned = HtmlRegex.Replace(input, string.Empty);

        // Basic normalization
        cleaned = cleaned.Replace("&nbsp;", " ")
                        .Replace("\r\n", "\n")
                        .Trim();

        return Task.FromResult(cleaned);
    }
}
