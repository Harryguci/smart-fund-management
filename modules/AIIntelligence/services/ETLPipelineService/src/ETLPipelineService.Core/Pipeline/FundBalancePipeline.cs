using System.Threading.Tasks.Dataflow;
using ETLPipelineService.Core.Contracts.Models;
using ETLPipelineService.Core.Contracts.Providers;
using ETLPipelineService.Core.Interfaces;
using Microsoft.Extensions.Logging;

namespace ETLPipelineService.Core.Pipeline;

public sealed class FundBalancePipeline
{
    private readonly IExtractor<FundSnapshot> _extractor;
    private readonly ILoader<FundSnapshot> _loader;
    private readonly IPipelineCheckpointStore _checkpointStore;
    private readonly ILogger<FundBalancePipeline> _logger;

    public FundBalancePipeline(
        IExtractor<FundSnapshot> extractor,
        ILoader<FundSnapshot> loader,
        IPipelineCheckpointStore checkpointStore,
        ILogger<FundBalancePipeline> logger)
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
            "Initializing Fund Balance Pipeline (from={FromDate}, to={ToDate}, useWatermark={UseWatermark})",
            request.FromDate?.ToString("yyyy-MM-dd") ?? "*",
            request.ToDate?.ToString("yyyy-MM-dd") ?? "*",
            request.UseWatermark);

        var latestWatermark = request.UseWatermark && request.FromDate is null
            ? await _checkpointStore.GetLatestSnapshotDateAsync(
                pipelineName: "fund-balance",
                providerName: request.ProviderName,
                watermarkType: request.WatermarkType,
                ct: ct)
            : null;

        var effectiveFromDate = request.FromDate ?? latestWatermark?.AddDays(1);
        var effectiveToDate = request.ToDate ?? DateOnly.FromDateTime(DateTime.UtcNow);

        _logger.LogInformation(
            "Fund Balance Pipeline window resolved to from={FromDate}, to={ToDate}, watermark={Watermark}",
            effectiveFromDate?.ToString("yyyy-MM-dd") ?? "*",
            effectiveToDate.ToString("yyyy-MM-dd"),
            latestWatermark?.ToString("yyyy-MM-dd") ?? "none");

        var loadBlock = new ActionBlock<FundSnapshot>(
            async snapshot => await _loader.LoadAsync(snapshot, ct),
            new ExecutionDataflowBlockOptions
            {
                MaxDegreeOfParallelism = 2,
                CancellationToken = ct
            });

        int extractedCount = 0;
        DateOnly? maxSnapshotDate = null;
        await foreach (var item in _extractor.ExtractAsync(ct))
        {
            if (effectiveFromDate is not null && item.SnapshotDate < effectiveFromDate.Value)
            {
                continue;
            }

            if (item.SnapshotDate > effectiveToDate)
            {
                continue;
            }

            extractedCount++;
            maxSnapshotDate = maxSnapshotDate is null || item.SnapshotDate > maxSnapshotDate ? item.SnapshotDate : maxSnapshotDate;
            if (!await loadBlock.SendAsync(item, ct))
            {
                break;
            }
        }

        _logger.LogInformation("Extracted {Count} fund snapshots. Waiting for load completion...", extractedCount);

        loadBlock.Complete();
        await loadBlock.Completion;

        if (maxSnapshotDate is not null)
        {
            await _checkpointStore.UpsertLatestSnapshotDateAsync(
                pipelineName: "fund-balance",
                providerName: request.ProviderName,
                snapshotDate: maxSnapshotDate.Value,
                watermarkType: request.WatermarkType,
                ct: ct);
        }

        _logger.LogInformation("Fund Balance Pipeline completed successfully.");
    }
}
