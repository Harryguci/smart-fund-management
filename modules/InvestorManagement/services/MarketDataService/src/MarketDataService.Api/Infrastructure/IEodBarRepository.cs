namespace MarketDataService.Api.Infrastructure;

internal interface IEodBarRepository
{
    Task UpsertBarsAsync(IReadOnlyList<EodBarRow> bars, CancellationToken ct);

    Task<IReadOnlyList<EodBarRow>> GetBarsAsync(
        string symbol,
        string? exchange,
        DateTime? fromUtcDate,
        DateTime? toUtcDate,
        int limit,
        CancellationToken ct);
}
