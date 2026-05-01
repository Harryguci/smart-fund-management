using ETLPipelineService.Core.Interfaces;
using ETLPipelineService.Core.Models;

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
        // Generate embedding for the article title/content
        var textToEmbed = $"{input.Title} {input.Summary}";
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
}

