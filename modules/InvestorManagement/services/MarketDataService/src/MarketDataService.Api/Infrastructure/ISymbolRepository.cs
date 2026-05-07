namespace MarketDataService.Api.Infrastructure;

internal interface ISymbolRepository
{
    Task<IReadOnlyList<SymbolConfig>> GetActiveSymbolsAsync(CancellationToken ct);

    Task<IReadOnlyList<SymbolConfig>> GetAllSymbolsAsync(CancellationToken ct);

    Task UpsertSymbolAsync(string symbol, bool isActive, string pollingTier, string? providerName, CancellationToken ct);

    Task DeleteSymbolAsync(string symbol, CancellationToken ct);
}

