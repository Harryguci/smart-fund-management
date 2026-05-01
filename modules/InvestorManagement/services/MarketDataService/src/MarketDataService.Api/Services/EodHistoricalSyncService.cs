using System.Net.Http.Json;
using MarketDataService.Api.Contracts;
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
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ILogger<EodHistoricalSyncService> _logger;

    public EodHistoricalSyncService(
        EodDataSoapClient eodClient,
        IEodBarRepository eodRepo,
        ISymbolRepository symbolRepo,
        IOptionsMonitor<EodDataOptions> eodOpt,
        IConfiguration configuration,
        IHttpClientFactory httpClientFactory,
        ILogger<EodHistoricalSyncService> logger)
    {
        _eodClient = eodClient;
        _eodRepo = eodRepo;
        _symbolRepo = symbolRepo;
        _eodOpt = eodOpt;
        _configuration = configuration;
        _httpClientFactory = httpClientFactory;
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

    public async Task<EodSyncResult> SyncSymbolAsync(string symbol, int years, CancellationToken ct)
    {
        var normalized = (symbol ?? "").Trim().ToUpperInvariant();
        if (string.IsNullOrEmpty(normalized)) return new EodSyncResult(0, 0, "Symbol is required.");

        years = Math.Clamp(years, 1, 10);
        var end = DateTime.UtcNow.Date;
        var start = end.AddYears(-years);

        long upserted = 0;
        var messages = new List<string>();

        // 1. Try VnStock if BaseUrl is configured
        var vnBaseUrl = _configuration["MarketData:Provider:BaseUrl"]?.TrimEnd('/');
        if (!string.IsNullOrEmpty(vnBaseUrl))
        {
            try
            {
                var client = _httpClientFactory.CreateClient();
                var url = $"{vnBaseUrl}/history/{normalized}?start={start:yyyy-MM-dd}&end={end:yyyy-MM-dd}";

                _logger.LogInformation("Triggering VnStock historical sync for {Symbol}: {Url}", normalized, url);
                var response = await client.GetAsync(url, ct);
                if (response.IsSuccessStatusCode)
                {
                    var history = await response.Content.ReadFromJsonAsync<List<EodBarPointDto>>(cancellationToken: ct);
                    if (history != null && history.Count > 0)
                    {
                        var rows = history.Select(h => new EodBarRow
                        {
                            Provider = "vnstock",
                            Symbol = normalized,
                            Exchange = "VN", // Default for vnstock
                            BarDate = DateTime.Parse(h.BarDate),
                            Open = h.Open,
                            High = h.High,
                            Low = h.Low,
                            Close = h.Close,
                            Volume = h.Volume,
                            Currency = h.Currency ?? "VND",
                            SourceTsUtc = DateTimeOffset.UtcNow
                        }).ToList();

                        await _eodRepo.UpsertBarsAsync(rows, ct);
                        upserted += rows.Count;
                        _logger.LogInformation("VnStock historical sync completed for {Symbol}, {Count} bars.", normalized, rows.Count);
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "VnStock historical sync failed for {Symbol}", normalized);
                messages.Add($"VnStock failed: {ex.Message}");
            }
        }

        // 2. Try EODData if enabled
        var eodOpt = _eodOpt.CurrentValue;
        if (eodOpt.Enabled && !string.IsNullOrWhiteSpace(eodOpt.Username))
        {
            try
            {
                // Find exchange if defined in settings
                var defEx = eodOpt.DefaultExchange ?? "NASDAQ";
                var entry = eodOpt.Symbols.FirstOrDefault(s => string.Equals(s.Symbol, normalized, StringComparison.OrdinalIgnoreCase));
                var exchange = entry?.Exchange ?? defEx;

                _logger.LogInformation("Triggering EODData historical sync for {Exchange}:{Symbol}", exchange, normalized);
                var fetched = await _eodClient.FetchDailyBarsAsync(exchange, normalized, start, end, ct);
                if (fetched.Count > 0)
                {
                    await _eodRepo.UpsertBarsAsync(fetched, ct);
                    upserted += fetched.Count;
                    _logger.LogInformation("EODData historical sync completed for {Exchange}:{Symbol}, {Count} bars.", exchange, normalized, fetched.Count);
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "EODData historical sync failed for {Symbol}", normalized);
                messages.Add($"EODData failed: {ex.Message}");
            }
        }

        if (upserted == 0 && messages.Count > 0)
        {
            return new EodSyncResult(1, 0, string.Join("; ", messages));
        }

        return new EodSyncResult(1, upserted, upserted > 0 ? null : "No data found in any source.");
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
