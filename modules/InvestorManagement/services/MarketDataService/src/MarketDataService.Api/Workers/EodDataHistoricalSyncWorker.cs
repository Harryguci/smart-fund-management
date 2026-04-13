using MarketDataService.Api.Infrastructure;
using MarketDataService.Api.Services;
using Microsoft.Extensions.Options;

namespace MarketDataService.Api.Workers;

/// <summary>
/// Periodically pulls EOD bars from EODData (SOAP) into <c>market_data.eod_bars</c> when <see cref="EodDataOptions.Enabled"/> is true.
/// </summary>
internal sealed class EodDataHistoricalSyncWorker : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IOptionsMonitor<EodDataOptions> _options;
    private readonly ILogger<EodDataHistoricalSyncWorker> _logger;

    public EodDataHistoricalSyncWorker(
        IServiceScopeFactory scopeFactory,
        IOptionsMonitor<EodDataOptions> options,
        ILogger<EodDataHistoricalSyncWorker> logger)
    {
        _scopeFactory = scopeFactory;
        _options = options;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("EodDataHistoricalSyncWorker started.");

        while (!stoppingToken.IsCancellationRequested)
        {
            var o = _options.CurrentValue;
            var interval = TimeSpan.FromHours(Math.Clamp(o.SyncIntervalHours, 1, 168));

            if (!o.Enabled || string.IsNullOrWhiteSpace(o.Username))
            {
                try
                {
                    await Task.Delay(TimeSpan.FromMinutes(5), stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }

                continue;
            }

            try
            {
                using var scope = _scopeFactory.CreateScope();
                var sync = scope.ServiceProvider.GetRequiredService<IEodHistoricalSyncService>();
                var result = await sync.SyncAllAsync(stoppingToken);
                _logger.LogInformation(
                    "EOD scheduled sync finished: symbols={Symbols}, bars={Bars}, message={Message}",
                    result.SymbolCount,
                    result.BarsUpserted,
                    result.Message);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "EOD scheduled sync loop failed (will retry after interval).");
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

        _logger.LogInformation("EodDataHistoricalSyncWorker stopped.");
    }
}
