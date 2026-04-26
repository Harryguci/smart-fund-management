using TradingService.Api.Contracts;
using TradingService.Api.Repositories;

namespace TradingService.Api.Infrastructure;

/// <summary>
/// Background service that periodically evaluates stop orders and trailing stops.
/// Checks market prices against stop thresholds and triggers orders when conditions are met.
/// </summary>
internal sealed class StopOrderEvaluationService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<StopOrderEvaluationService> _logger;

    public StopOrderEvaluationService(
        IServiceScopeFactory scopeFactory,
        ILogger<StopOrderEvaluationService> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("StopOrderEvaluationService started. Check interval: 10s");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await EvaluateStopOrdersAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred during stop order evaluation");
            }

            await Task.Delay(TimeSpan.FromSeconds(10), stoppingToken);
        }

        _logger.LogInformation("StopOrderEvaluationService stopped");
    }

    /// <summary>
    /// Evaluates all active stop orders. For stop-limit and stop-market orders,
    /// checks if the stop price has been triggered. For trailing stops, checks
    /// if the trailing stop percentage has been exceeded.
    /// </summary>
    private async Task EvaluateStopOrdersAsync(CancellationToken ct)
    {
        using var scope = _scopeFactory.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<ITradingRepository>();

        // Get all approved orders and filter for stop orders in memory
        // (OrderQuery doesn't have a HasActiveStop filter, so we query broadly)
        var allOrders = await repository.GetOrdersAsync(new OrderQuery(
            PortfolioId: null, Status: null, Symbol: null,
            From: null, To: null,
            Page: 1, PageSize: 500), ct);

        var stopOrders = allOrders.Where(o =>
            o.StopPrice.HasValue &&
            !o.StopTriggered &&
            string.Equals(o.Status, "Approved", StringComparison.OrdinalIgnoreCase))
            .ToList();

        _logger.LogDebug("Evaluating {Count} active stop orders", stopOrders.Count);

        foreach (var order in stopOrders)
        {
            try
            {
                // Get current market price for the symbol
                var marketPrice = await GetMarketPriceAsync(order.Symbol, ct);
                if (marketPrice is null or 0)
                {
                    _logger.LogDebug("No market price available for {Symbol}, skipping stop evaluation", order.Symbol);
                    continue;
                }

                bool triggered = false;

                if (string.Equals(order.Side, "Buy", StringComparison.OrdinalIgnoreCase))
                {
                    // Buy stop: trigger when market price rises to or above the stop price
                    if (marketPrice >= order.StopPrice)
                        triggered = true;
                }
                else if (string.Equals(order.Side, "Sell", StringComparison.OrdinalIgnoreCase))
                {
                    // Sell stop: trigger when market price falls to or below the stop price
                    if (marketPrice <= order.StopPrice)
                        triggered = true;
                }

                if (!triggered && order.TrailingStopPercent.HasValue && order.OrderType == "TrailingStop")
                {
                    // For trailing stops, use the highest (for buy) or lowest (for sell) price since order creation
                    // This is a simplified check - in production, track trailing high/low per order
                    triggered = await EvaluateTrailingStopAsync(order, marketPrice.Value, ct);
                }

                if (triggered)
                {
                    _logger.LogInformation(
                        "Stop order triggered: OrderId={OrderId}, Symbol={Symbol}, Side={Side}, " +
                        "StopPrice={StopPrice}, MarketPrice={MarketPrice}, TrailingStopPct={TrailingStopPct}",
                        order.OrderId, order.Symbol, order.Side,
                        order.StopPrice, marketPrice, order.TrailingStopPercent);

                    // Trigger the stop order - this converts it to a market/limit order
                    await repository.SubmitOrderAsync(order.OrderId, "system", ct);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex,
                    "Failed to evaluate stop order: OrderId={OrderId}, Symbol={Symbol}",
                    order.OrderId, order.Symbol);
            }
        }
    }

    /// <summary>
    /// Evaluates trailing stop conditions. A trailing stop triggers when the market moves
    /// against the position by the specified percentage from the best price.
    /// </summary>
    private async Task<bool> EvaluateTrailingStopAsync(OrderDto order, decimal currentPrice, CancellationToken ct)
    {
        if (!order.TrailingStopPercent.HasValue || order.TrailingStopPercent.Value <= 0)
            return false;

        using var scope = _scopeFactory.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<ITradingRepository>();

        // Get the trailing high/low from the order's amendments or execution history
        // For simplicity, use the order's limit_price as initial reference price
        var referencePrice = order.LimitPrice ?? currentPrice;

        if (string.Equals(order.Side, "Sell", StringComparison.OrdinalIgnoreCase))
        {
            // For sell trailing stops: track the highest price since creation
            // Trigger when price drops by trailing_stop_percent from the high
            var trailAmount = referencePrice * (order.TrailingStopPercent.Value / 100m);
            var stopLevel = referencePrice - trailAmount;

            if (currentPrice <= stopLevel)
            {
                _logger.LogInformation(
                    "Trailing stop sell triggered: OrderId={OrderId}, Reference={Reference}, " +
                    "TrailPct={TrailPct}%, TrailAmount={TrailAmount}, StopLevel={StopLevel}, Current={Current}",
                    order.OrderId, referencePrice, order.TrailingStopPercent, trailAmount, stopLevel, currentPrice);
                return true;
            }
        }
        else if (string.Equals(order.Side, "Buy", StringComparison.OrdinalIgnoreCase))
        {
            // For buy trailing stops: track the lowest price since creation
            // Trigger when price rises by trailing_stop_percent from the low
            var trailAmount = referencePrice * (order.TrailingStopPercent.Value / 100m);
            var stopLevel = referencePrice + trailAmount;

            if (currentPrice >= stopLevel)
            {
                _logger.LogInformation(
                    "Trailing stop buy triggered: OrderId={OrderId}, Reference={Reference}, " +
                    "TrailPct={TrailPct}%, TrailAmount={TrailAmount}, StopLevel={StopLevel}, Current={Current}",
                    order.OrderId, referencePrice, order.TrailingStopPercent, trailAmount, stopLevel, currentPrice);
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Gets the current market price for a symbol. Uses the MarketDataClient if available.
    /// </summary>
    private async Task<decimal?> GetMarketPriceAsync(string symbol, CancellationToken ct)
    {
        try
        {
            using var scope = _scopeFactory.CreateScope();
            var marketDataClient = scope.ServiceProvider.GetService<IMarketDataClient>();
            if (marketDataClient is not null)
            {
                var quotes = await marketDataClient.GetLatestQuotesAsync(new[] { symbol }, null, ct);
                var quote = quotes.FirstOrDefault();
                if (quote is not null)
                {
                    // Use LastPrice or MidPrice depending on what's available
                    var price = quote.GetType().GetProperty("LastPrice")?.GetValue(quote) as decimal?
                             ?? quote.GetType().GetProperty("MidPrice")?.GetValue(quote) as decimal?
                             ?? quote.GetType().GetProperty("BidPrice")?.GetValue(quote) as decimal?;
                    return price;
                }

                _logger.LogWarning("No quote data returned for {Symbol}", symbol);
                return null;
            }

            // Fallback: no market data client registered
            _logger.LogWarning("No IMarketDataClient registered, cannot get market price for {Symbol}", symbol);
            return null;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to get market price for {Symbol}", symbol);
            return null;
        }
    }
}
