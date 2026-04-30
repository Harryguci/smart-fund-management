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

    public Task<TickerFeature> TransformAsync(RawMarketData input, CancellationToken ct = default)
    {
        var feature = new TickerFeature
        {
            Key = new TickerFeatureKey(input.Symbol, DateOnly.FromDateTime(input.BarDate)),
            ProcessedAt = DateTime.UtcNow
        };

        return Task.FromResult(feature);
    }

    public async Task<TickerFeature> TransformAsync(RawArticle input, CancellationToken ct = default)
    {
        // Generate embedding for the article title/content
        var textToEmbed = $"{input.Title} {input.Summary}";
        var embedding = await _embeddingService.GetEmbeddingAsync(textToEmbed, ct);

        return new TickerFeature
        {
            Key = new TickerFeatureKey(input.Tickers?.FirstOrDefault() ?? "UNKNOWN", DateOnly.FromDateTime(input.PublishedAt ?? DateTime.UtcNow)),
            Embedding = embedding,
            ProcessedAt = DateTime.UtcNow
        };
    }
}

