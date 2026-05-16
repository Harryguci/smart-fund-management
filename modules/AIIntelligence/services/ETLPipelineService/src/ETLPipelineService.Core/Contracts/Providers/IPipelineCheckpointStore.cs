namespace ETLPipelineService.Core.Contracts.Providers;

public interface IPipelineCheckpointStore
{
    Task<string?> GetWatermarkAsync(
        string pipelineName,
        string providerName,
        string? tenantId = null,
        string? fundId = null,
        string watermarkType = "snapshot_date",
        CancellationToken ct = default);

    Task UpsertWatermarkAsync(
        string pipelineName,
        string providerName,
        string watermarkValue,
        string? tenantId = null,
        string? fundId = null,
        string watermarkType = "snapshot_date",
        CancellationToken ct = default);

    Task<DateOnly?> GetLatestSnapshotDateAsync(
        string pipelineName,
        string providerName,
        string? tenantId = null,
        string? fundId = null,
        string watermarkType = "snapshot_date",
        CancellationToken ct = default);

    Task UpsertLatestSnapshotDateAsync(
        string pipelineName,
        string providerName,
        DateOnly snapshotDate,
        string? tenantId = null,
        string? fundId = null,
        string watermarkType = "snapshot_date",
        CancellationToken ct = default);
}
