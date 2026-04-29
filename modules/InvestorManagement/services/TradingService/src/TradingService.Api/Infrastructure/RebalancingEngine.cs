using TradingService.Api.Contracts;
using TradingService.Api.Repositories;

namespace TradingService.Api.Infrastructure;

/// <summary>
/// Core business logic for portfolio rebalancing.
/// Analyzes portfolio allocations vs targets, generates recommendations,
/// and executes rebalance plans by creating liquidation plans and orders.
/// </summary>
internal sealed class RebalancingEngine
{
    private readonly ITradingRepository _repository;

    public RebalancingEngine(ITradingRepository repository)
    {
        _repository = repository;
    }

    /// <summary>
    /// Analyzes a portfolio against its allocation plan targets.
    /// Fetches current positions, compares to targets, detects drift,
    /// and generates buy/sell/hold recommendations.
    /// Returns the updated RebalanceRun with recommendations.
    /// </summary>
    public async Task<RebalanceRunDto> AnalyzePortfolioAsync(
        Guid runId, string actor, CancellationToken ct)
    {
        var run = await _repository.GetRebalanceRunAsync(runId, ct);
        if (run is null)
            throw new InvalidOperationException($"Rebalance run {runId} not found");

        if (run.Status != Contracts.RebalanceRunStatus.Draft)
            throw new InvalidOperationException(
                $"Rebalance run {runId} is in status '{run.Status}'. Only Draft runs can be analyzed.");

        // Update status to Analyzing
        await _repository.UpdateRebalanceRunStatusAsync(runId, "Analyzing", ct);

        try
        {
            // Get allocation plan targets
            var targets = await _repository.GetAllocationTargetsAsync(run.AllocationPlanId, ct);
            if (targets.Count == 0)
                throw new InvalidOperationException(
                    $"Allocation plan {run.AllocationPlanId} has no targets defined");

            // Get current positions
            var positions = await _repository.GetPositionsAsync(run.PortfolioId, ct);

            // Calculate total portfolio value (simplified: assume $100 per unit)
            var totalPortfolioValue = positions.Sum(p => p.Quantity * 100m);
            if (totalPortfolioValue <= 0)
                totalPortfolioValue = 1_000_000m; // Default placeholder if no positions exist

            // Build analysis per target
            var recommendations = new List<RebalanceOrderDto>();
            decimal totalDeviation = 0m;
            int buyCount = 0, sellCount = 0;
            decimal totalTurnover = 0m;

            foreach (var target in targets)
            {
                // Find matching position
                var position = string.IsNullOrWhiteSpace(target.Symbol)
                    ? null
                    : positions.FirstOrDefault(p =>
                        string.Equals(p.Symbol, target.Symbol, StringComparison.OrdinalIgnoreCase));

                var currentValue = position is not null ? position.Quantity * 100m : 0m;
                var currentPercentage = totalPortfolioValue > 0
                    ? (currentValue / totalPortfolioValue) * 100
                    : 0m;
                var deviation = currentPercentage - target.TargetPercentage;
                totalDeviation += Math.Abs(deviation);

                // Determine action
                var action = Contracts.RebalanceAction.Hold;
                var priority = Contracts.RebalancePriority.Low;
                var estimatedQuantity = 0m;

                if (deviation > 1m) // Over-allocated by >1%
                {
                    action = Contracts.RebalanceAction.Sell;
                    var targetValue = target.TargetPercentage / 100m * totalPortfolioValue;
                    var excessValue = currentValue - targetValue;
                    estimatedQuantity = excessValue / 100m; // simplified: $100/unit
                    priority = deviation > 5m
                        ? Contracts.RebalancePriority.High
                        : Contracts.RebalancePriority.Medium;
                    sellCount++;
                }
                else if (deviation < -1m) // Under-allocated by >1%
                {
                    action = Contracts.RebalanceAction.Buy;
                    var targetValue = target.TargetPercentage / 100m * totalPortfolioValue;
                    var deficitValue = targetValue - currentValue;
                    estimatedQuantity = deficitValue / 100m;
                    priority = deviation < -5m
                        ? Contracts.RebalancePriority.High
                        : Contracts.RebalancePriority.Medium;
                    buyCount++;
                }

                var estimatedValue = estimatedQuantity * 100m;
                totalTurnover += estimatedValue;

                recommendations.Add(new RebalanceOrderDto
                {
                    OrderId = Guid.NewGuid(),
                    RunId = runId,
                    TargetId = target.TargetId,
                    Category = target.Category,
                    Symbol = target.Symbol,
                    Action = action,
                    CurrentPercentage = Math.Round(currentPercentage, 2),
                    TargetPercentage = target.TargetPercentage,
                    Deviation = Math.Round(deviation, 2),
                    CurrentValue = currentValue,
                    TargetValue = target.TargetPercentage / 100m * totalPortfolioValue,
                    EstimatedQuantity = Math.Round(estimatedQuantity, 4),
                    EstimatedPrice = 100m,
                    EstimatedValue = Math.Round(estimatedValue, 2),
                    Priority = priority,
                    IsSelected = action != Contracts.RebalanceAction.Hold,
                    IsExecuted = false,
                    Notes = action == Contracts.RebalanceAction.Sell
                        ? $"Reduce by {Math.Abs(deviation):F2}% to reach target"
                        : action == Contracts.RebalanceAction.Buy
                            ? $"Increase by {Math.Abs(deviation):F2}% to reach target"
                            : "Within acceptable range",
                    CreatedAt = DateTimeOffset.UtcNow
                });
            }

            // Update the run with analysis results
            // Use repository to save orders
            foreach (var rec in recommendations.Where(r => r.Action != Contracts.RebalanceAction.Hold))
            {
                await _repository.CreateRebalanceOrderAsync(runId, rec, ct);
            }

            // Update the run stats
            await _repository.UpdateRebalanceRunStatusAsync(runId, "RecommendationsReady", ct);

            // Fetch the updated run with orders
            var updatedRun = await _repository.GetRebalanceRunAsync(runId, ct);
            if (updatedRun is null)
                throw new InvalidOperationException($"Rebalance run {runId} not found after analysis");

            var orders = await _repository.GetRebalanceOrdersAsync(runId, ct);
            updatedRun.Orders = orders.ToList();

            return updatedRun;
        }
        catch
        {
            // On failure, mark the run as Failed
            await _repository.UpdateRebalanceRunStatusAsync(runId, "Failed", ct);
            throw;
        }
    }

    /// <summary>
    /// Performs a what-if analysis without modifying any data.
    /// Returns projected allocations, deviation, and estimated turnover.
    /// </summary>
    public async Task<WhatIfRebalanceResultDto> WhatIfAnalysisAsync(
        WhatIfRebalanceRequest request, CancellationToken ct)
    {
        return await _repository.WhatIfRebalanceAsync(request, ct);
    }

    /// <summary>
    /// Executes an approved rebalance run.
    /// Creates LiquidationPlans for sell recommendations and
    /// Buy Orders for buy recommendations.
    /// </summary>
    public async Task<RebalanceRunDto> ExecuteRebalanceAsync(
        Guid runId, string actor, ExecuteRebalanceRunRequest request, CancellationToken ct)
    {
        var run = await _repository.GetRebalanceRunAsync(runId, ct);
        if (run is null)
            throw new InvalidOperationException($"Rebalance run {runId} not found");

        if (run.Status != Contracts.RebalanceRunStatus.Approved)
            throw new InvalidOperationException(
                $"Rebalance run {runId} is in status '{run.Status}'. Only Approved runs can be executed.");

        // Update status to Executing
        await _repository.ExecuteRebalanceRunAsync(runId, actor, request, ct);

        try
        {
            var orders = await _repository.GetRebalanceOrdersAsync(runId, ct);

            // Create buy orders directly for buy recommendations
            var buyOrders = orders.Where(o => o.Action == Contracts.RebalanceAction.Buy && o.IsSelected).ToList();
            foreach (var buyOrder in buyOrders)
            {
                // Extract symbol if available, or use a category-based placeholder
                var symbol = !string.IsNullOrWhiteSpace(buyOrder.Symbol)
                    ? buyOrder.Symbol
                    : buyOrder.Category.ToString().ToUpperInvariant();

                await _repository.CreateOrderAsync(
                    new CreateOrderRequest(
                        PortfolioId: run.PortfolioId,
                        Side: Contracts.OrderSide.Buy,
                        Symbol: symbol,
                        AssetClass: Contracts.AssetClass.Stock,
                        OrderType: Contracts.OrderType.Market,
                        Quantity: buyOrder.EstimatedQuantity,
                        LimitPrice: null,
                        Notes: $"Auto-generated from rebalance run {runId}"
                    ), actor, ct);

                // Mark the rebalance order as executed
                await _repository.UpdateRebalanceOrderExecutionAsync(
                    buyOrder.OrderId, Guid.NewGuid(), ct);
            }

            // For sell recommendations, create a liquidation plan
            var sellOrders = orders.Where(o => o.Action == Contracts.RebalanceAction.Sell && o.IsSelected).ToList();
            if (sellOrders.Count > 0)
            {
                var liquidationPlan = await _repository.CreateLiquidationPlanAsync(
                    new CreateLiquidationPlanRequest(
                        PortfolioId: run.PortfolioId,
                        Name: $"Rebalance Liquidation - {runId:N}",
                        Description: $"Auto-generated liquidation from rebalance run {runId}",
                        LiquidationType: Contracts.LiquidationType.Rebalancing,
                        TargetPercentage: null,
                        TargetAmount: sellOrders.Sum(o => o.EstimatedValue),
                        Currency: run.Currency,
                        TargetCompletionDate: null,
                        TaxLotStrategy: Contracts.TaxLotSelectionStrategy.FIFO,
                        AllowPartialExecution: true,
                        Notes: $"Rebalance run: {runId}"
                    ), actor, ct);

                // Create liquidation tasks for each sell recommendation
                foreach (var sellOrder in sellOrders)
                {
                    var symbol = !string.IsNullOrWhiteSpace(sellOrder.Symbol)
                        ? sellOrder.Symbol
                        : sellOrder.Category.ToString().ToUpperInvariant();

                    if (sellOrder.EstimatedQuantity > 0)
                    {
                        await _repository.CreateLiquidationTaskAsync(
                            liquidationPlan.PlanId, symbol, sellOrder.EstimatedQuantity,
                            sellOrder.EstimatedPrice, actor, ct);
                    }
                }

                // Submit and approve the liquidation plan so it's ready for execution
                await _repository.SubmitLiquidationPlanAsync(
                    liquidationPlan.PlanId, actor,
                    new SubmitLiquidationPlanRequest(Notes: "Auto-submitted from rebalancing engine"), ct);

                await _repository.ApproveLiquidationPlanAsync(
                    liquidationPlan.PlanId, actor,
                    new ApproveLiquidationPlanRequest(Notes: "Auto-approved from rebalancing engine"), ct);
            }

            // Update the run as completed
            await _repository.UpdateRebalanceRunStatusAsync(runId, "Completed", ct);

            var finalRun = await _repository.GetRebalanceRunAsync(runId, ct);
            if (finalRun is null)
                throw new InvalidOperationException($"Rebalance run {runId} not found after execution");

            var allOrders = await _repository.GetRebalanceOrdersAsync(runId, ct);
            finalRun.Orders = allOrders.ToList();

            return finalRun;
        }
        catch
        {
            await _repository.UpdateRebalanceRunStatusAsync(runId, "Failed", ct);
            throw;
        }
    }

    /// <summary>
    /// Checks if a portfolio has drifted beyond the defined thresholds.
    /// Returns true if rebalancing should be triggered.
    /// </summary>
    public async Task<bool> CheckThresholdDriftAsync(
        Guid portfolioId, Guid allocationPlanId, CancellationToken ct)
    {
        var thresholds = await _repository.GetRebalanceThresholdsAsync(
            new Contracts.RebalanceThresholdQuery(
                PortfolioId: portfolioId,
                AllocationTargetId: null,
                IsEnabled: true,
                Page: 1,
                PageSize: 100), ct);

        if (thresholds.Count == 0)
            return false; // No thresholds configured, not triggered

        var targets = await _repository.GetAllocationTargetsAsync(allocationPlanId, ct);
        if (targets.Count == 0)
            return false;

        var positions = await _repository.GetPositionsAsync(portfolioId, ct);

        // Check each threshold against current drift
        foreach (var threshold in thresholds)
        {
            var relevantTargets = threshold.AllocationTargetId is not null
                ? targets.Where(t => t.TargetId == threshold.AllocationTargetId).ToList()
                : targets.ToList();

            foreach (var target in relevantTargets)
            {
                var position = !string.IsNullOrWhiteSpace(target.Symbol)
                    ? positions.FirstOrDefault(p =>
                        string.Equals(p.Symbol, target.Symbol, StringComparison.OrdinalIgnoreCase))
                    : null;

                var currentValue = position is not null ? position.Quantity * 100m : 0m;
                // We use a simplified portfolio value per asset for drift checking
                var currentPercentage = currentValue > 0
                    ? (currentValue / (currentValue + 1_000_000m)) * 100
                    : 0m;
                var deviation = Math.Abs(currentPercentage - target.TargetPercentage);

                if (deviation >= threshold.DriftThreshold)
                    return true; // Threshold breached
            }
        }

        return false;
    }
}
