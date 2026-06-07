using MarketDataService.Api.Infrastructure;
using MarketDataService.Api.Providers;

namespace MarketDataService.Api.Services;

internal sealed class MarketDataPollingService
{
    private readonly IStockQuoteProvider _provider;
    private readonly IQuoteCache _cache;
    private readonly RabbitMqPublisher _publisher;
    private readonly PollingStatus _status;
    private readonly ISymbolRepository _symbolsRepo;
    private readonly IQuoteRepository _quoteRepo;
    private readonly IAlertRepository _alertRepo;
    private readonly ILogger<MarketDataPollingService> _logger;
    private readonly Dictionary<string, DateTimeOffset> _lastTriggeredByRuleId = new(StringComparer.OrdinalIgnoreCase);

    public MarketDataPollingService(
        IStockQuoteProvider provider,
        IQuoteCache cache,
        RabbitMqPublisher publisher,
        PollingStatus status,
        ISymbolRepository symbolsRepo,
        IQuoteRepository quoteRepo,
        IAlertRepository alertRepo,
        ILogger<MarketDataPollingService> logger)
    {
        _provider = provider;
        _cache = cache;
        _publisher = publisher;
        _status = status;
        _symbolsRepo = symbolsRepo;
        _quoteRepo = quoteRepo;
        _alertRepo = alertRepo;
        _logger = logger;
    }

    public async Task PollOnceAsync(CancellationToken ct)
    {
        var symbols = await _symbolsRepo.GetActiveSymbolsAsync(ct);
        if (symbols.Count == 0)
        {
            _logger.LogWarning("No active market symbols found in database (market_data.market_symbols). Skipping manual poll. Please add symbols in the Settings dashboard.");
            return;
        }

        var symbolList = symbols.Select(s => s.Symbol).ToList();

        _status.MarkStarted(DateTimeOffset.UtcNow, symbolList.Count);

        _logger.LogInformation("Starting manual market data poll for symbols: {Symbols}", string.Join(", ", symbolList));
        var providerQuotes = await _provider.GetQuotesAsync(symbolList, ct);

        var ingestedAt = DateTimeOffset.UtcNow;
        var ingestId = Guid.NewGuid();

        foreach (var q in providerQuotes)
        {
            _logger.LogInformation("Processing quote for {Symbol}: Price={Price}", q.Symbol, q.LastPrice);
            var tsUtc = q.ProviderTsUtc?.ToUniversalTime() ?? ingestedAt;

            var normalized = new NormalizedQuote
            {
                Symbol = q.Symbol.ToUpperInvariant(),
                Currency = QuoteDtoMapper.ResolveCurrency(q.Symbol, q.Currency, _provider.ProviderName),
                LastPrice = q.LastPrice,
                Bid = q.Bid,
                Ask = q.Ask,
                Volume = q.Volume,
                TsUtc = tsUtc,
                ProviderTsUtc = q.ProviderTsUtc?.ToUniversalTime(),
                Provider = _provider.ProviderName,
                Sequence = q.Sequence
            };

            await _cache.SetLatestAsync(normalized, ct);
            await _quoteRepo.InsertQuoteAsync(normalized, ingestId, ct);

            var evt = new MarketQuoteUpdatedEvent
            {
                Symbol = normalized.Symbol,
                Currency = normalized.Currency,
                LastPrice = normalized.LastPrice,
                Bid = normalized.Bid,
                Ask = normalized.Ask,
                Volume = normalized.Volume,
                TsUtc = normalized.TsUtc,
                ProviderTsUtc = normalized.ProviderTsUtc,
                Provider = normalized.Provider,
                Sequence = normalized.Sequence,
                IngestedAt = ingestedAt,
                IngestId = ingestId
            };

            await _publisher.PublishAsync($"market.quote.updated.{normalized.Symbol}", evt, ct);

            await EvaluateAlertsAsync(normalized, ingestId, ct);
        }

        _status.MarkCompleted(DateTimeOffset.UtcNow, providerQuotes.Count);
        _logger.LogInformation("Manual poll completed: {Quotes} quotes processed", providerQuotes.Count);
    }

    private async Task EvaluateAlertsAsync(NormalizedQuote quote, Guid ingestId, CancellationToken ct)
    {
        var rules = await _alertRepo.GetActiveRulesForSymbolAsync(quote.Symbol, ct);
        if (rules.Count == 0) return;

        var now = DateTimeOffset.UtcNow;

        foreach (var rule in rules)
        {
            if (!ShouldEvaluate(rule, now)) continue;

            var triggered = rule.Condition switch
            {
                "price_gt" => quote.LastPrice > rule.Threshold,
                "price_lt" => quote.LastPrice < rule.Threshold,
                _ => false
            };

            if (!triggered) continue;

            _lastTriggeredByRuleId[rule.RuleId] = now;

            var evt = new AlertEvent
            {
                RuleId = rule.RuleId,
                Symbol = quote.Symbol,
                Condition = rule.Condition,
                Threshold = rule.Threshold,
                TriggerPrice = quote.LastPrice,
                Severity = rule.Severity,
                TriggeredAt = now,
                IngestId = ingestId
            };

            await _alertRepo.InsertEventAsync(evt, ct);

            var busEvent = new MarketAlertTriggeredEvent
            {
                RuleId = rule.RuleId,
                Symbol = quote.Symbol,
                Condition = rule.Condition,
                TriggerPrice = quote.LastPrice,
                TriggeredAt = now,
                Severity = rule.Severity
            };

            await _publisher.PublishAsync($"market.alert.triggered.{rule.RuleId}", busEvent, ct);
        }
    }

    private bool ShouldEvaluate(AlertRule rule, DateTimeOffset now)
    {
        if (!_lastTriggeredByRuleId.TryGetValue(rule.RuleId, out var last)) return true;

        var cooldown = TimeSpan.FromSeconds(Math.Clamp(rule.CooldownSeconds, 0, 86_400));
        return now - last >= cooldown;
    }
}
