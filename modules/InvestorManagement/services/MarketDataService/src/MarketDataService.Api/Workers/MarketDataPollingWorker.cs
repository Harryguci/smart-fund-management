using MarketDataService.Api.Infrastructure;
using MarketDataService.Api.Providers;
using MarketDataService.Api.Services;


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
                    var pollingService = scope.ServiceProvider.GetRequiredService<MarketDataPollingService>();
                    await pollingService.PollOnceAsync(stoppingToken);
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
        var currentTime = TimeOnly.FromDateTime(now.UtcDateTime);
        if (currentTime < settings.StartTimeUtc || currentTime > settings.EndTimeUtc)
            return false;
            
        return true;
    }
}


