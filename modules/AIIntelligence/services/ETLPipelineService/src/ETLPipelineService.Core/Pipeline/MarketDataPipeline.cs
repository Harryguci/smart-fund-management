using System.Threading.Tasks.Dataflow;
using ETLPipelineService.Core.Interfaces;
using ETLPipelineService.Core.Models;
using Microsoft.Extensions.Logging;

namespace ETLPipelineService.Core.Pipeline;

public class MarketDataPipeline
{
    private readonly IExtractor<RawMarketData> _extractor;
    private readonly ITransformer<RawMarketData, TickerFeature> _transformer;
    private readonly ILoader<TickerFeature> _loader;
    private readonly ILogger<MarketDataPipeline> _logger;

    public MarketDataPipeline(
        IExtractor<RawMarketData> extractor,
        ITransformer<RawMarketData, TickerFeature> transformer,
        ILoader<TickerFeature> loader,
        ILogger<MarketDataPipeline> logger)
    {
        _extractor = extractor;
        _transformer = transformer;
        _loader = loader;
        _logger = logger;
    }

    public async Task ExecuteAsync(CancellationToken ct = default)
    {
        _logger.LogInformation("Initializing Market Data Pipeline");

        // Define blocks
        var transformBlock = new TransformBlock<RawMarketData, TickerFeature>(
            data => _transformer.TransformAsync(data, ct),
            new ExecutionDataflowBlockOptions
            {
                MaxDegreeOfParallelism = 4,
                CancellationToken = ct
            });

        int loadedCount = 0;
        var loadBlock = new ActionBlock<TickerFeature>(
            async feature => 
            {
                await _loader.LoadAsync(feature, ct);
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
        _logger.LogInformation("Streaming data from extractor into pipeline");
        
        int extractedCount = 0;
        await foreach (var item in _extractor.ExtractAsync(ct))
        {
            extractedCount++;
            if (!await transformBlock.SendAsync(item, ct))
            {
                break;
            }
        }
        
        _logger.LogInformation("Extracted {Count} items. Waiting for transformation and loading...", extractedCount);

        transformBlock.Complete();
        await loadBlock.Completion;

        _logger.LogInformation("Market Data Pipeline completed successfully. Total Loaded: {LoadedCount}", loadedCount);
    }
}

