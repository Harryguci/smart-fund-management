namespace MarketDataService.Api.Infrastructure;

internal interface IPriceOverrideRepository
{
    Task<IReadOnlyDictionary<string, decimal>> GetOverridePricesForSymbolsAsync(
        IReadOnlyList<string> symbols,
        CancellationToken ct);

    Task<PriceOverrideRow?> GetRowAsync(string symbol, CancellationToken ct);

    Task UpsertAsync(string symbol, decimal overridePrice, string? reason, string? createdBySub, CancellationToken ct);

    Task DeleteAsync(string symbol, CancellationToken ct);
}
