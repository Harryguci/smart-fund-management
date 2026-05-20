using System.Collections.Concurrent;
using System.Linq;
using System.Threading.Tasks.Dataflow;
using ETLPipelineService.Core.Contracts.Providers;
using ETLPipelineService.Core.Interfaces;
using ETLPipelineService.Core.Models;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace ETLPipelineService.Core.Pipeline;

public class NewsDataPipeline
{
    private const string PipelineName = "news-data";
    private const string WatermarkType = "article_cursor";

    private readonly string _providerName;

    private readonly IExtractor<RawArticle> _extractor;
    private readonly ITransformer<RawArticle, TickerFeature> _transformer;
    private readonly ILoader<TickerFeature> _loader;
    private readonly ILoader<RawArticle> _articleArchiveLoader;
    private readonly IPipelineCheckpointStore _checkpointStore;
    private readonly IMessageBus _messageBus;
    private readonly ILogger<NewsDataPipeline> _logger;

    public NewsDataPipeline(
        IExtractor<RawArticle> extractor,
        ITransformer<RawArticle, TickerFeature> transformer,
        ILoader<TickerFeature> loader,
        ILoader<RawArticle> articleArchiveLoader,
        IPipelineCheckpointStore checkpointStore,
        IMessageBus messageBus,
        IConfiguration configuration,
        ILogger<NewsDataPipeline> logger)
    {
        _extractor = extractor;
        _transformer = transformer;
        _loader = loader;
        _articleArchiveLoader = articleArchiveLoader;
        _checkpointStore = checkpointStore;
        _messageBus = messageBus;
        var useDatabase = string.Equals(
            configuration["NewsCrawler:UseDatabase"],
            "true",
            StringComparison.OrdinalIgnoreCase);
        _providerName = useDatabase ? "db" : "api";
        _logger = logger;
    }

    public async Task ExecuteAsync(CancellationToken ct = default)
    {
        _logger.LogInformation("Initializing News Data Pipeline");

        // Track articles by ticker and date for sentiment enrichment
        var enrichmentMap = new ConcurrentDictionary<(string Ticker, DateOnly Date), ConcurrentBag<Guid>>();

        // Define blocks
        var transformBlock = new TransformBlock<RawArticle, (RawArticle Raw, TickerFeature Feature)>(
            async data =>
            {
                var feature = await _transformer.TransformAsync(data, ct);
                return (data, feature);
            },
            new ExecutionDataflowBlockOptions
            {
                MaxDegreeOfParallelism = 4,
                CancellationToken = ct
            });

        int loadedCount = 0;
        var loadBlock = new ActionBlock<(RawArticle Raw, TickerFeature Feature)>(
            async pair =>
            {
                await _articleArchiveLoader.LoadAsync(pair.Raw, ct);
                await _loader.LoadAsync(pair.Feature, ct);

                // Track for enrichment
                var key = (pair.Feature.Key.Ticker, pair.Feature.Key.Date);
                var bag = enrichmentMap.GetOrAdd(key, _ => new ConcurrentBag<Guid>());
                bag.Add(pair.Raw.Id);

                Interlocked.Increment(ref loadedCount);
            },
            new ExecutionDataflowBlockOptions
            {
                MaxDegreeOfParallelism = 2,
                CancellationToken = ct
            });

        // Link blocks
        transformBlock.LinkTo(loadBlock, new DataflowLinkOptions { PropagateCompletion = true });

        // Feed extractor data into the pipeline
        _logger.LogInformation("Streaming news articles from extractor into pipeline");

        int extractedCount = 0;
        DateTime? maxCrawledAt = null;
        Guid maxArticleId = Guid.Empty;
        await foreach (var item in _extractor.ExtractAsync(ct))
        {
            extractedCount++;
            if (maxCrawledAt is null
                || item.CrawledAt > maxCrawledAt.Value
                || (item.CrawledAt == maxCrawledAt.Value && item.Id.CompareTo(maxArticleId) > 0))
            {
                maxCrawledAt = item.CrawledAt;
                maxArticleId = item.Id;
            }

            if (!await transformBlock.SendAsync(item, ct))
            {
                break;
            }
        }

        _logger.LogInformation("Extracted {Count} articles. Waiting for transformation and loading...", extractedCount);

        transformBlock.Complete();
        await loadBlock.Completion;

        // Publish enrichment requests
        _logger.LogInformation("Publishing {Count} enrichment requests to RabbitMQ", enrichmentMap.Count);
        foreach (var entry in enrichmentMap)
        {
            var request = new
            {
                ticker = entry.Key.Ticker,
                date = entry.Key.Date.ToString("yyyy-MM-dd"),
                article_ids = entry.Value.ToArray()
            };

            await _messageBus.PublishAsync(request, "news.enriched.request", ct);
        }

        if (maxCrawledAt is not null)
        {
            var cursor = $"{maxCrawledAt.Value.ToUniversalTime():O}|{maxArticleId:D}";
            await _checkpointStore.UpsertWatermarkAsync(
                PipelineName,
                _providerName,
                cursor,
                watermarkType: WatermarkType,
                ct: ct);
        }

        _logger.LogInformation("News Data Pipeline completed successfully. Total Features Loaded: {LoadedCount}", loadedCount);
    }
}
