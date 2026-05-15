namespace MarketDataService.Api.Infrastructure;

internal static class SymbolSeeder
{
    public static async Task SeedIfEmptyAsync(ISymbolRepository repo, IEnumerable<string> symbols, CancellationToken ct)
    {
        var existing = await repo.GetAllSymbolsAsync(ct);
        if (existing.Count > 0) return;

        foreach (var s in symbols)
        {
            var symbol = (s ?? string.Empty).Trim().ToUpperInvariant();
            if (string.IsNullOrWhiteSpace(symbol)) continue;
            await repo.UpsertSymbolAsync(
                symbol,
                isActive: true,
                pollingTier: "default",
                providerName: MarketSymbolRouting.ResolvePrimaryProvider(symbol),
                ct);
        }
    }
}

