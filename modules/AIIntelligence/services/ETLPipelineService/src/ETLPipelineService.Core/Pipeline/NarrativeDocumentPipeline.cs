using System.Threading.Tasks.Dataflow;
using ETLPipelineService.Core.Contracts.Models;
using ETLPipelineService.Core.Contracts.Providers;
using ETLPipelineService.Core.Interfaces;
using Microsoft.Extensions.Logging;

namespace ETLPipelineService.Core.Pipeline;

public sealed class NarrativeDocumentPipeline
{
    private readonly IExtractor<NarrativeDocument> _extractor;
    private readonly ILoader<NarrativeDocument> _loader;
    private readonly IPipelineCheckpointStore _checkpointStore;
    private readonly ILogger<NarrativeDocumentPipeline> _logger;

    public NarrativeDocumentPipeline(
        IExtractor<NarrativeDocument> extractor,
        ILoader<NarrativeDocument> loader,
        IPipelineCheckpointStore checkpointStore,
        ILogger<NarrativeDocumentPipeline> logger)
    {
        _extractor = extractor;
        _loader = loader;
        _checkpointStore = checkpointStore;
        _logger = logger;
    }

    public async Task ExecuteAsync(CancellationToken ct = default)
    {
        await ExecuteAsync(new FundBalancePipelineRequest(), ct);
    }

    public async Task ExecuteAsync(FundBalancePipelineRequest request, CancellationToken ct = default)
    {
        _logger.LogInformation(
            "Initializing Narrative Document Pipeline (from={FromDate}, to={ToDate}, useWatermark={UseWatermark})",
            request.FromDate?.ToString("yyyy-MM-dd") ?? "*",
            request.ToDate?.ToString("yyyy-MM-dd") ?? "*",
            request.UseWatermark);

        var latestWatermark = request.UseWatermark && request.FromDate is null
            ? await _checkpointStore.GetLatestSnapshotDateAsync(
                pipelineName: "narrative-docs",
                providerName: request.ProviderName,
                watermarkType: request.WatermarkType,
                ct: ct)
            : null;

        var effectiveFromDate = request.FromDate ?? latestWatermark?.AddDays(1);
        var effectiveToDate = request.ToDate ?? DateOnly.FromDateTime(DateTime.UtcNow);

        var loadBlock = new ActionBlock<NarrativeDocument>(
            async document => await _loader.LoadAsync(document, ct),
            new ExecutionDataflowBlockOptions
            {
                MaxDegreeOfParallelism = 2,
                CancellationToken = ct
            });

        int extractedCount = 0;
        DateOnly? maxSnapshotDate = null;
        await foreach (var item in _extractor.ExtractAsync(ct))
        {
            var effectiveDate = item.EffectiveFrom.HasValue
                ? DateOnly.FromDateTime(item.EffectiveFrom.Value)
                : DateOnly.FromDateTime(item.Source.SourceTimestamp);

            if (effectiveFromDate is not null && effectiveDate < effectiveFromDate.Value)
            {
                continue;
            }

            if (effectiveDate > effectiveToDate)
            {
                continue;
            }

            extractedCount++;
            maxSnapshotDate = maxSnapshotDate is null || effectiveDate > maxSnapshotDate ? effectiveDate : maxSnapshotDate;
            if (!await loadBlock.SendAsync(item, ct))
            {
                break;
            }
        }

        _logger.LogInformation("Extracted {Count} narrative documents. Waiting for load completion...", extractedCount);

        loadBlock.Complete();
        await loadBlock.Completion;

        if (maxSnapshotDate is not null)
        {
            await _checkpointStore.UpsertLatestSnapshotDateAsync(
                pipelineName: "narrative-docs",
                providerName: request.ProviderName,
                snapshotDate: maxSnapshotDate.Value,
                watermarkType: request.WatermarkType,
                ct: ct);
        }

        _logger.LogInformation("Narrative Document Pipeline completed successfully.");
    }
}
