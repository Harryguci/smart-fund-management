using TradingService.Api.Contracts;
using TradingService.Api.Repositories;

namespace TradingService.Api.Infrastructure;

/// <summary>
/// Background service that monitors settlement dates and auto-creates settlement batch items
/// for orders with approaching or past-due settlement dates.
/// Also monitors pending settlement batches for completion.
/// </summary>
internal sealed class SettlementMonitoringService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<SettlementMonitoringService> _logger;

    public SettlementMonitoringService(
        IServiceScopeFactory scopeFactory,
        ILogger<SettlementMonitoringService> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("SettlementMonitoringService started. Check interval: 60s");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ProcessUnsettledOrdersAsync(stoppingToken);
                await MonitorPendingBatchesAsync(stoppingToken);
                await CancelExpiredDayOrdersAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred during settlement monitoring");
            }

            await Task.Delay(TimeSpan.FromSeconds(60), stoppingToken);
        }

        _logger.LogInformation("SettlementMonitoringService stopped");
    }

    /// <summary>
    /// Finds orders that are past their settlement date and not yet included in any
    /// settlement batch. Auto-creates settlement batches for them if none exist for today.
    /// </summary>
    private async Task ProcessUnsettledOrdersAsync(CancellationToken ct)
    {
        using var scope = _scopeFactory.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<ITradingRepository>();

        var unsettledOrders = await repository.GetUnsettledOrdersAsync(ct);
        if (!unsettledOrders.Any())
        {
            _logger.LogDebug("No unsettled orders found");
            return;
        }

        _logger.LogInformation("Found {Count} unsettled orders past settlement date", unsettledOrders.Count);

        // Group by settlement date for batch creation
        var dateGroups = unsettledOrders
            .Where(o => o.SettlementDate.HasValue)
            .GroupBy(o => o.SettlementDate!.Value)
            .OrderBy(g => g.Key)
            .ToList();

        foreach (var group in dateGroups)
        {
            try
            {
                // Check if a batch already exists for this date
                var existingBatches = await repository.GetSettlementBatchesAsync(ct);
                var existingBatch = existingBatches.FirstOrDefault(b =>
                    b.SettlementDate == group.Key &&
                    string.Equals(b.Status, "Pending", StringComparison.OrdinalIgnoreCase));

                Guid batchId;
                if (existingBatch is null)
                {
                    // Create a new settlement batch for this date
                    var newBatch = await repository.CreateSettlementBatchAsync(
                        new CreateSettlementBatchRequest(
                            BatchType: SettlementBatchType.DailyNetting,
                            SettlementDate: group.Key,
                            Currency: "USD",
                            Notes: $"Auto-created batch for {group.Key:yyyy-MM-dd} settlements"),
                        actor: "system", ct);
                    batchId = newBatch.BatchId;

                    _logger.LogInformation(
                        "Created settlement batch {BatchId} for date {Date} with {Count} items",
                        batchId, group.Key.ToString("yyyy-MM-dd"), group.Count());
                }
                else
                {
                    batchId = existingBatch.BatchId;
                }

                // Add each order as a settlement batch item
                foreach (var order in group)
                {
                    // Determine the settlement direction based on order side
                    var direction = string.Equals(order.Side, "Buy", StringComparison.OrdinalIgnoreCase)
                        ? SettlementDirection.Receive
                        : SettlementDirection.Pay;

                    var settlementAmount = order.ExecutedNotional;

                    await repository.AddSettlementBatchItemAsync(batchId,
                        new AddSettlementItemRequest(
                            OrderId: order.OrderId,
                            SettlementAmount: settlementAmount,
                            Currency: "USD",
                            Direction: direction), ct);

                    _logger.LogDebug(
                        "Added settlement item for OrderId={OrderId} to Batch={BatchId}",
                        order.OrderId, batchId);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex,
                    "Failed to create settlement batch for date {Date}",
                    group.Key.ToString("yyyy-MM-dd"));
            }
        }
    }

    /// <summary>
    /// Monitors pending settlement batches and logs warnings for batches that are
    /// taking too long to settle.
    /// </summary>
    private async Task MonitorPendingBatchesAsync(CancellationToken ct)
    {
        using var scope = _scopeFactory.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<ITradingRepository>();

        var batches = await repository.GetSettlementBatchesAsync(ct);
        var pendingBatches = batches
            .Where(b => string.Equals(b.Status, "Pending", StringComparison.OrdinalIgnoreCase))
            .ToList();

        if (!pendingBatches.Any())
            return;

        foreach (var batch in pendingBatches)
        {
            var age = DateTime.UtcNow - batch.CreatedAt;
            if (age.TotalHours > 24)
            {
                _logger.LogWarning(
                    "Settlement batch {BatchId} has been pending for {Hours:F1} hours. " +
                    "Items: {Settled}/{Total} settled, {Failed} failed.",
                    batch.BatchId, age.TotalHours,
                    batch.SettledItems, batch.TotalItems, batch.FailedItems);
            }
            else if (age.TotalHours > 4)
            {
                _logger.LogInformation(
                    "Settlement batch {BatchId} pending for {Hours:F1} hours. " +
                    "Items: {Settled}/{Total} settled.",
                    batch.BatchId, age.TotalHours,
                    batch.SettledItems, batch.TotalItems);
            }

            // If all items are processed, try to auto-settle the batch
            if (batch.TotalItems > 0 && (batch.SettledItems + batch.FailedItems) >= batch.TotalItems)
            {
                _logger.LogInformation(
                    "All items processed for batch {BatchId}. Auto-settling.",
                    batch.BatchId);

                var newStatus = batch.FailedItems > 0
                    ? SettlementBatchStatus.PartiallySettled
                    : SettlementBatchStatus.Settled;

                await repository.UpdateSettlementBatchStatusAsync(batch.BatchId,
                    new UpdateSettlementBatchStatusRequest(newStatus.ToString(), null),
                    actor: "system", ct);
            }
        }
    }

    /// <summary>
    /// Cancels Day time-in-force orders that have expired (created on a previous date and not yet filled).
    /// </summary>
    private async Task CancelExpiredDayOrdersAsync(CancellationToken ct)
    {
        using var scope = _scopeFactory.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<ITradingRepository>();

        var cancelledCount = await repository.CancelUnfilledOrdersByTimeInForceAsync("system", ct);
        if (cancelledCount > 0)
        {
            _logger.LogInformation("Cancelled {Count} expired Day time-in-force orders", cancelledCount);
        }
    }
}
