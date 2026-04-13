namespace MarketDataService.Api.Services;

internal interface IEodHistoricalSyncService
{
    Task<EodSyncResult> SyncAllAsync(CancellationToken ct);
}

internal sealed record EodSyncResult(int SymbolCount, long BarsUpserted, string? Message);
