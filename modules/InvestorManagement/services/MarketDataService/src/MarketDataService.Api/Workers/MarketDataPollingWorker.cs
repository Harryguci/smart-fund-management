using MarketDataService.Api.Infrastructure;
using MarketDataService.Api.Providers;

namespace MarketDataService.Api.Workers;

internal sealed class MarketDataPollingWorker : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<MarketDataPollingWorker> _logger;
    private readonly MarketDataOptions _options;
    private readonly IStockQuoteProvider _provider;
    private readonly IQuoteCache _cache;
    private readonly RabbitMqPublisher _publisher;
    private readonly PollingStatus _status;
    private readonly Dictionary<string, DateTimeOffset> _lastTriggeredByRuleId = new(StringComparer.OrdinalIgnoreCase);

    public MarketDataPollingWorker(
        IServiceScopeFactory scopeFactory,
        IConfiguration configuration,
        IStockQuoteProvider provider,
        IQuoteCache cache,
        RabbitMqPublisher publisher,
        PollingStatus status,
        ILogger<MarketDataPollingWorker> logger)
    {
        _scopeFactory = scopeFactory;
        _provider = provider;
        _cache = cache;
        _publisher = publisher;
        _status = status;
        _logger = logger;
        _options = configuration.GetSection("MarketData").Get<MarketDataOptions>() ?? new MarketDataOptions();
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("MarketDataPollingWorker started (provider={Provider})", _provider.ProviderName);

        while (!stoppingToken.IsCancellationRequested)
        {
            var interval = TimeSpan.FromSeconds(Math.Clamp(_options.PollingIntervalSeconds, 1, 3600));
            
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var schedulerRepo = scope.ServiceProvider.GetRequiredService<ISchedulerRepository>();
                var settings = await schedulerRepo.GetSettingsAsync(stoppingToken);
                
                interval = TimeSpan.FromSeconds(Math.Clamp(settings.PollingIntervalSeconds, 1, 3600));

                if (IsWithinTradingWindow(settings))
                {
                    await PollOnceAsync(stoppingToken);
                }
                else
                {
                    _logger.LogTrace("Outside trading window; skipping poll.");
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _status.MarkError(DateTimeOffset.UtcNow, ex);
                _logger.LogWarning(ex, "Market data polling loop failed (will retry).");
            }

            try
            {
                await Task.Delay(interval, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
        }

        _logger.LogInformation("MarketDataPollingWorker stopped.");
    }

    private bool IsWithinTradingWindow(SchedulerSettings settings)
    {
        var now = DateTimeOffset.UtcNow;
        
        // Check Day of Week (0=Sunday, 6=Saturday)
        if (settings.IgnoredDaysOfWeek?.Contains((int)now.DayOfWeek) == true)
            return false;
            
        // Check Specific Dates
        if (settings.IgnoredDates?.Any(d => d.Date == now.Date) == true)
            return false;
            
        // Check Time Window
        var currentTime = now.TimeOfDay;
        if (currentTime < settings.StartTimeUtc || currentTime > settings.EndTimeUtc)
            return false;
            
        return true;
    }


    private async Task PollOnceAsync(CancellationToken ct)
    {
        using var scope = _scopeFactory.CreateScope();
        var symbolsRepo = scope.ServiceProvider.GetRequiredService<ISymbolRepository>();
        var quoteRepo = scope.ServiceProvider.GetRequiredService<IQuoteRepository>();
        var alertRepo = scope.ServiceProvider.GetRequiredService<IAlertRepository>();

        var symbols = await symbolsRepo.GetActiveSymbolsAsync(ct);
        if (symbols.Count == 0)
        {
            _logger.LogDebug("No active market symbols configured; skipping poll.");
            return;
        }

        var symbolList = symbols.Select(s => s.Symbol).ToList();
        _status.MarkStarted(DateTimeOffset.UtcNow, symbolList.Count);
        var providerQuotes = await _provider.GetQuotesAsync(symbolList, ct);

        var ingestedAt = DateTimeOffset.UtcNow;
        var ingestId = Guid.NewGuid();

        foreach (var q in providerQuotes)
        {
            var tsUtc = q.ProviderTsUtc?.ToUniversalTime() ?? ingestedAt;
            var normalized = new NormalizedQuote
            {
                Symbol = q.Symbol.ToUpperInvariant(),
                Currency = string.IsNullOrWhiteSpace(q.Currency) ? "USD" : q.Currency,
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
            await quoteRepo.InsertQuoteAsync(normalized, ingestId, ct);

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

            await EvaluateAlertsAsync(normalized, alertRepo, ingestId, ct);
        }

        _status.MarkCompleted(DateTimeOffset.UtcNow, providerQuotes.Count);
        _logger.LogDebug("Polled {Symbols} symbols, got {Quotes} quotes", symbolList.Count, providerQuotes.Count);
    }

    private async Task EvaluateAlertsAsync(NormalizedQuote quote, IAlertRepository alertRepo, Guid ingestId, CancellationToken ct)
    {
        var rules = await alertRepo.GetActiveRulesForSymbolAsync(quote.Symbol, ct);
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

            await alertRepo.InsertEventAsync(evt, ct);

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

