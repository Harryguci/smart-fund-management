using MarketDataService.Api.Infrastructure;
using MarketDataService.Api.Providers;
using Microsoft.Extensions.Options;

namespace MarketDataService.Api.Services;

internal sealed class EodHistoricalSyncService : IEodHistoricalSyncService
{
    private readonly EodDataSoapClient _eodClient;
    private readonly IEodBarRepository _eodRepo;
    private readonly ISymbolRepository _symbolRepo;
    private readonly IOptionsMonitor<EodDataOptions> _eodOpt;
    private readonly IConfiguration _configuration;
    private readonly ILogger<EodHistoricalSyncService> _logger;

    public EodHistoricalSyncService(
        EodDataSoapClient eodClient,
        IEodBarRepository eodRepo,
        ISymbolRepository symbolRepo,
        IOptionsMonitor<EodDataOptions> eodOpt,
        IConfiguration configuration,
        ILogger<EodHistoricalSyncService> logger)
    {
        _eodClient = eodClient;
        _eodRepo = eodRepo;
        _symbolRepo = symbolRepo;
        _eodOpt = eodOpt;
        _configuration = configuration;
        _logger = logger;
    }

    public async Task<EodSyncResult> SyncAllAsync(CancellationToken ct)
    {
        var o = _eodOpt.CurrentValue;
        if (!o.Enabled)
        {
            return new EodSyncResult(0, 0, "EOD sync is disabled (EodData:Enabled=false).");
        }

        if (string.IsNullOrWhiteSpace(o.Username) || string.IsNullOrWhiteSpace(o.Password))
        {
            return new EodSyncResult(0, 0, "EodData:Username and EodData:Password are required.");
        }

        var activeSymbols = await _symbolRepo.GetActiveSymbolsAsync(ct);
        var dbSymbols = activeSymbols.Select(s => s.Symbol).ToArray();
        
        var market = _configuration.GetSection("MarketData").Get<MarketDataOptions>() ?? new MarketDataOptions();
        
        // Merge DB symbols with config symbols (config as fallback)
        var combinedSymbols = dbSymbols.Length > 0 ? dbSymbols : market.Symbols;

        var pairs = ResolvePairs(o, combinedSymbols);

        if (pairs.Count == 0)
        {
            return new EodSyncResult(0, 0, "No symbols to sync. Configure EodData:Symbols or MarketData:Symbols.");
        }

        var end = DateTime.UtcNow.Date;
        var lookback = Math.Clamp(o.LookbackDays, 1, 365 * 50);
        var start = end.AddDays(-lookback);
        var maxBars = Math.Clamp(o.MaxBarsPerQuery, 1, 500_000);

        long upserted = 0;
        foreach (var (exchange, symbol) in pairs)
        {
            try
            {
                var fetched = await _eodClient.FetchDailyBarsAsync(exchange, symbol, start, end, ct);
                var bars = fetched.Count > maxBars
                    ? fetched.OrderByDescending(b => b.BarDate).Take(maxBars).ToList()
                    : fetched;

                if (bars.Count > 0)
                {
                    await _eodRepo.UpsertBarsAsync(bars, ct);
                }

                upserted += bars.Count;
                _logger.LogInformation(
                    "EOD sync upserted {Count} bars for {Exchange}:{Symbol}",
                    bars.Count,
                    exchange,
                    symbol);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "EOD sync failed for {Exchange}:{Symbol}", exchange, symbol);
            }
        }

        return new EodSyncResult(pairs.Count, upserted, null);
    }

    internal static List<(string Exchange, string Symbol)> ResolvePairs(EodDataOptions eod, string[]? marketSymbols)
    {
        var pairs = new List<(string Exchange, string Symbol)>();
        var defEx = string.IsNullOrWhiteSpace(eod.DefaultExchange)
            ? "NASDAQ"
            : eod.DefaultExchange.Trim().ToUpperInvariant();

        foreach (var entry in eod.Symbols)
        {
            var sym = (entry.Symbol ?? "").Trim().ToUpperInvariant();
            if (string.IsNullOrEmpty(sym)) continue;
            var ex = string.IsNullOrWhiteSpace(entry.Exchange) ? defEx : entry.Exchange.Trim().ToUpperInvariant();
            pairs.Add((ex, sym));
        }

        if (pairs.Count == 0 && marketSymbols is { Length: > 0 })
        {
            foreach (var s in marketSymbols)
            {
                var sym = (s ?? "").Trim().ToUpperInvariant();
                if (string.IsNullOrEmpty(sym)) continue;
                pairs.Add((defEx, sym));
            }
        }

        var maxSym = Math.Clamp(eod.MaxSymbolsPerSync, 1, 10_000);
        return pairs
            .DistinctBy(p => $"{p.Exchange}|{p.Symbol}", StringComparer.OrdinalIgnoreCase)
            .Take(maxSym)
            .ToList();
    }
}
