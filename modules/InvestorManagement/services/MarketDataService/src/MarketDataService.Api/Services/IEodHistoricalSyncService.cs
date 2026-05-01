namespace MarketDataService.Api.Services;

public interface IEodHistoricalSyncService
{
    Task<EodSyncResult> SyncAllAsync(CancellationToken ct);

    /// <summary>
    /// Triggers a manual sync of historical EOD bars for a specific symbol.
    /// </summary>
    /// <param name="symbol">The stock symbol to sync.</param>
    /// <param name="years">Number of years of history to pull (default 1).</param>
    /// <param name="ct">Cancellation token.</param>
    Task<EodSyncResult> SyncSymbolAsync(string symbol, int years, CancellationToken ct);
}

public sealed record EodSyncResult(int SymbolCount, long BarsUpserted, string? Message);
