using ETLPipelineService.Core.Interfaces;
using ETLPipelineService.Core.Models;
using System.Text.Json;

namespace ETLPipelineService.Transformers;

public class FeatureEngineer : ITransformer<RawMarketData, TickerFeature>, ITransformer<RawArticle, TickerFeature>
{
    private readonly IEmbeddingService _embeddingService;

    public FeatureEngineer(IEmbeddingService embeddingService)
    {
        _embeddingService = embeddingService;
    }

    public async Task<TickerFeature> TransformAsync(RawMarketData input, CancellationToken ct = default)
    {
        // For market data, we can embed the symbol or some textual representation of the state
        // For now, let's embed the symbol name to ensure the column is populated
        var embedding = await _embeddingService.GetEmbeddingAsync(input.Symbol, ct);

        var feature = new TickerFeature
        {
            Key = new TickerFeatureKey(input.Symbol, DateOnly.FromDateTime(input.BarDate)),
            Embedding = embedding,
            ProcessedAt = DateTime.UtcNow
        };

        return feature;
    }


    public async Task<TickerFeature> TransformAsync(RawArticle input, CancellationToken ct = default)
    {
        // Fold extracted entity/theme metadata into the embedding text so macro articles
        // without clear tickers remain semantically searchable downstream.
        var textToEmbed = $"{input.Title} {input.Summary} {BuildMetadataEmbeddingSuffix(input.MetadataJson)}".Trim();
        var embedding = await _embeddingService.GetEmbeddingAsync(textToEmbed, ct);

        // Pick the first ticker for the feature key
        var primaryTicker = input.Tickers?.FirstOrDefault() ?? "UNKNOWN";

        return new TickerFeature
        {
            Key = new TickerFeatureKey(primaryTicker, DateOnly.FromDateTime(input.PublishedAt ?? DateTime.UtcNow)),
            Embedding = embedding,
            ProcessedAt = DateTime.UtcNow
        };
    }

    private static string BuildMetadataEmbeddingSuffix(string? metadataJson)
    {
        if (string.IsNullOrWhiteSpace(metadataJson))
        {
            return string.Empty;
        }

        try
        {
            using var document = JsonDocument.Parse(metadataJson);
            var root = document.RootElement;
            var entityKeys = ReadStringArray(root, "entity_keys");
            var themes = ReadStringArray(root, "themes");
            var sentiment = root.TryGetProperty("llm_sentiment", out var sentimentElement)
                ? sentimentElement.GetString()
                : null;

            return string.Join(
                " ",
                new[]
                {
                    entityKeys.Count > 0 ? $"Entities: {string.Join(", ", entityKeys)}." : string.Empty,
                    themes.Count > 0 ? $"Themes: {string.Join(", ", themes)}." : string.Empty,
                    !string.IsNullOrWhiteSpace(sentiment) ? $"Sentiment: {sentiment}." : string.Empty
                }.Where(value => !string.IsNullOrWhiteSpace(value)));
        }
        catch (JsonException)
        {
            return string.Empty;
        }
    }

    private static List<string> ReadStringArray(JsonElement root, string propertyName)
    {
        if (!root.TryGetProperty(propertyName, out var element) || element.ValueKind != JsonValueKind.Array)
        {
            return [];
        }

        var values = new List<string>();
        foreach (var item in element.EnumerateArray())
        {
            var value = item.GetString();
            if (!string.IsNullOrWhiteSpace(value))
            {
                values.Add(value);
            }
        }

        return values;
    }
}
