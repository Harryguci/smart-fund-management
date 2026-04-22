# Phase 3.3: Divestment & Asset Liquidation Management (BFD 3.4)

## Overview

Implement systematic liquidation workflows, bulk order creation for divestment, tax lot selection strategies, and integration with compliance systems for liquidation validation. This phase addresses BFD 3.4 requirements for managing asset divestment and liquidation processes.

## Business Requirements (BFD 3.4)

- Systematic liquidation workflows for portfolio rebalancing
- Bulk order creation for divestment operations
- Tax lot selection strategies (FIFO, LIFO, Highest Cost)
- Integration with compliance systems for liquidation validation
- Real-time progress tracking of liquidation operations
- Audit trail for all liquidation transactions

## Technical Architecture

### Database Schema Additions

#### 1. **Liquidation Plans** (`trading.liquidation_plans`)

- Plans for systematic divestment of portfolio assets
- Target liquidation percentages/amounts by asset class
- Timeline and execution strategy
- Compliance validation status

#### 2. **Liquidation Tasks** (`trading.liquidation_tasks`)

- Individual liquidation steps within a plan
- Links to generated orders and tax lots
- Execution status and progress tracking
- Error handling and retry mechanisms

#### 3. **Tax Lots** (`trading.tax_lots`)

- Track individual purchase lots for tax optimization
- Cost basis and holding period tracking
- Links to positions and executions
- Available quantity for liquidation

### Entity Definitions

#### LiquidationPlan Entity

```csharp
internal sealed class LiquidationPlan
{
    public Guid PlanId { get; set; }
    public Guid PortfolioId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string LiquidationType { get; set; } = string.Empty; // "FULL_DIVESTMENT", "PARTIAL_DIVESTMENT", "REBALANCING"
    public string Status { get; set; } = "DRAFT"; // "DRAFT", "SUBMITTED", "APPROVED", "EXECUTING", "COMPLETED", "CANCELLED", "FAILED"
    public decimal? TargetPercentage { get; set; } // Percentage of portfolio to liquidate
    public decimal? TargetAmount { get; set; } // Absolute amount to liquidate
    public string Currency { get; set; } = "USD";
    public DateTimeOffset? TargetCompletionDate { get; set; }
    public string TaxLotStrategy { get; set; } = "FIFO"; // "FIFO", "LIFO", "HIGHEST_COST", "SPECIFIC_IDENTIFICATION"
    public bool AllowPartialExecution { get; set; } = true;
    public string? ComplianceStatus { get; set; } // "PENDING", "APPROVED", "REJECTED"
    public string? ComplianceNotes { get; set; }
    public string CreatedBy { get; set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; set; }
    public string? SubmittedBy { get; set; }
    public DateTimeOffset? SubmittedAt { get; set; }
    public string? ApprovedBy { get; set; }
    public DateTimeOffset? ApprovedAt { get; set; }
    public string? ExecutedBy { get; set; }
    public DateTimeOffset? ExecutedAt { get; set; }
    public string? CancelledBy { get; set; }
    public DateTimeOffset? CancelledAt { get; set; }
    public string? CancelReason { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public string? Notes { get; set; }
}
```

#### LiquidationTask Entity

```csharp
internal sealed class LiquidationTask
{
    public Guid TaskId { get; set; }
    public Guid PlanId { get; set; }
    public string Symbol { get; set; } = string.Empty;
    public decimal TargetQuantity { get; set; }
    public decimal ExecutedQuantity { get; set; }
    public decimal? TargetPrice { get; set; }
    public string Status { get; set; } = "PENDING"; // "PENDING", "GENERATING_ORDERS", "ORDERS_CREATED", "EXECUTING", "COMPLETED", "FAILED"
    public string? OrderBatchId { get; set; }
    public int GeneratedOrderCount { get; set; }
    public int CompletedOrderCount { get; set; }
    public decimal? AverageExecutionPrice { get; set; }
    public DateTimeOffset? StartedAt { get; set; }
    public DateTimeOffset? CompletedAt { get; set; }
    public string? ErrorMessage { get; set; }
    public int RetryCount { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public string? Notes { get; set; }
}
```

#### TaxLot Entity

```csharp
internal sealed class TaxLot
{
    public Guid LotId { get; set; }
    public Guid PortfolioId { get; set; }
    public string Symbol { get; set; } = string.Empty;
    public decimal Quantity { get; set; }
    public decimal CostBasis { get; set; }
    public decimal CostPerUnit { get; set; }
    public DateTimeOffset PurchaseDate { get; set; }
    public DateTimeOffset SettlementDate { get; set; }
    public string? SourceExecutionId { get; set; }
    public decimal AvailableQuantity { get; set; }
    public decimal ReservedQuantity { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public string? Notes { get; set; }
}
```

#### TaxLotAssignment Entity

```csharp
internal sealed class TaxLotAssignment
{
    public Guid AssignmentId { get; set; }
    public Guid LotId { get; set; }
    public Guid? TaskId { get; set; }
    public Guid? OrderId { get; set; }
    public decimal AssignedQuantity { get; set; }
    public DateTimeOffset AssignedAt { get; set; }
    public string AssignedBy { get; set; } = string.Empty;
    public bool IsReleased { get; set; } = false;
    public DateTimeOffset? ReleasedAt { get; set; }
    public string? ReleaseReason { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}
```

### API Endpoints

#### 1. **Liquidation Plan Management**

- `GET /api/trading/liquidation-plans` - List liquidation plans (with filtering)
- `POST /api/trading/liquidation-plans` - Create new liquidation plan
- `GET /api/trading/liquidation-plans/{planId}` - Get plan details
- `PUT /api/trading/liquidation-plans/{planId}` - Update plan
- `DELETE /api/trading/liquidation-plans/{planId}` - Delete plan (if in DRAFT)
- `POST /api/trading/liquidation-plans/{planId}/submit` - Submit plan for approval
- `POST /api/trading/liquidation-plans/{planId}/approve` - Approve plan
- `POST /api/trading/liquidation-plans/{planId}/reject` - Reject plan
- `POST /api/trading/liquidation-plans/{planId}/execute` - Execute plan
- `POST /api/trading/liquidation-plans/{planId}/cancel` - Cancel plan
- `GET /api/trading/liquidation-plans/{planId}/progress` - Get execution progress

#### 2. **Liquidation Task Management**

- `GET /api/trading/liquidation-plans/{planId}/tasks` - List tasks for plan
- `GET /api/trading/liquidation-plans/{planId}/tasks/{taskId}` - Get task details
- `POST /api/trading/liquidation-plans/{planId}/tasks/{taskId}/retry` - Retry failed task
- `POST /api/trading/liquidation-plans/{planId}/tasks/{taskId}/cancel` - Cancel individual task

#### 3. **Tax Lot Management**

- `GET /api/trading/portfolios/{portfolioId}/tax-lots` - List tax lots for portfolio
- `GET /api/trading/portfolios/{portfolioId}/tax-lots/{symbol}` - List tax lots for specific symbol
- `POST /api/trading/portfolios/{portfolioId}/tax-lots` - Create/manual tax lot entry
- `PUT /api/trading/portfolios/{portfolioId}/tax-lots/{lotId}` - Update tax lot
- `GET /api/trading/portfolios/{portfolioId}/tax-lots/strategies` - Get available tax lot strategies
- `POST /api/trading/liquidation-plans/{planId}/assign-tax-lots` - Assign tax lots to liquidation plan

#### 4. **Bulk Order Operations**

- `POST /api/trading/bulk-orders` - Create bulk orders from liquidation
- `GET /api/trading/bulk-orders/{batchId}` - Get bulk order batch status
- `GET /api/trading/bulk-orders/{batchId}/orders` - List orders in batch

### DTO Contracts (LiquidationDtos.cs)

#### Enums

```csharp
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum LiquidationPlanStatus
{
    Draft,
    Submitted,
    Approved,
    Executing,
    Completed,
    Cancelled,
    Failed,
    Rejected
}

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum LiquidationTaskStatus
{
    Pending,
    GeneratingOrders,
    OrdersCreated,
    Executing,
    Completed,
    Failed,
    Cancelled
}

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum TaxLotSelectionStrategy
{
    FIFO,           // First-In, First-Out
    LIFO,           // Last-In, First-Out
    HighestCost,    // Sell highest cost lots first
    SpecificIdentification, // Manual selection
    WeightedAverage // Pro-rata from all lots
}

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum LiquidationType
{
    FullDivestment,     // Liquidate entire portfolio
    PartialDivestment,  // Liquidate specific percentage/amount
    Rebalancing,        // Rebalance to target allocation
    ForcedLiquidation   // Regulatory or margin call
}
```

#### Request/Response DTOs

```csharp
public sealed record CreateLiquidationPlanRequest(
    [property: JsonPropertyName("portfolioId")] Guid PortfolioId,
    [property: JsonPropertyName("name")] string Name,
    [property: JsonPropertyName("description")] string? Description,
    [property: JsonPropertyName("liquidationType")] LiquidationType LiquidationType,
    [property: JsonPropertyName("targetPercentage")] decimal? TargetPercentage,
    [property: JsonPropertyName("targetAmount")] decimal? TargetAmount,
    [property: JsonPropertyName("currency")] string Currency = "USD",
    [property: JsonPropertyName("targetCompletionDate")] DateTimeOffset? TargetCompletionDate,
    [property: JsonPropertyName("taxLotStrategy")] TaxLotSelectionStrategy TaxLotStrategy = TaxLotSelectionStrategy.FIFO,
    [property: JsonPropertyName("allowPartialExecution")] bool AllowPartialExecution = true,
    [property: JsonPropertyName("notes")] string? Notes);

public sealed record LiquidationPlanDto(
    [property: JsonPropertyName("planId")] Guid PlanId,
    [property: JsonPropertyName("portfolioId")] Guid PortfolioId,
    [property: JsonPropertyName("portfolioName")] string PortfolioName,
    [property: JsonPropertyName("name")] string Name,
    [property: JsonPropertyName("description")] string? Description,
    [property: JsonPropertyName("liquidationType")] LiquidationType LiquidationType,
    [property: JsonPropertyName("status")] LiquidationPlanStatus Status,
    [property: JsonPropertyName("targetPercentage")] decimal? TargetPercentage,
    [property: JsonPropertyName("targetAmount")] decimal? TargetAmount,
    [property: JsonPropertyName("currency")] string Currency,
    [property: JsonPropertyName("targetCompletionDate")] DateTimeOffset? TargetCompletionDate,
    [property: JsonPropertyName("taxLotStrategy")] TaxLotSelectionStrategy TaxLotStrategy,
    [property: JsonPropertyName("allowPartialExecution")] bool AllowPartialExecution,
    [property: JsonPropertyName("complianceStatus")] string? ComplianceStatus,
    [property: JsonPropertyName("complianceNotes")] string? ComplianceNotes,
    [property: JsonPropertyName("totalTasks")] int TotalTasks,
    [property: JsonPropertyName("completedTasks")] int CompletedTasks,
    [property: JsonPropertyName("totalTargetValue")] decimal? TotalTargetValue,
    [property: JsonPropertyName("executedValue")] decimal ExecutedValue,
    [property: JsonPropertyName("progressPercentage")] decimal ProgressPercentage,
    [property: JsonPropertyName("createdBy")] string CreatedBy,
    [property: JsonPropertyName("createdAt")] DateTimeOffset CreatedAt,
    [property: JsonPropertyName("submittedBy")] string? SubmittedBy,
    [property: JsonPropertyName("submittedAt")] DateTimeOffset? SubmittedAt,
    [property: JsonPropertyName("approvedBy")] string? ApprovedBy,
    [property: JsonPropertyName("approvedAt")] DateTimeOffset? ApprovedAt,
    [property: JsonPropertyName("executedBy")] string? ExecutedBy,
    [property: JsonPropertyName("executedAt")] DateTimeOffset? ExecutedAt,
    [property: JsonPropertyName("cancelledBy")] string? CancelledBy,
    [property: JsonPropertyName("cancelledAt")] DateTimeOffset? CancelledAt,
    [property: JsonPropertyName("cancelReason")] string? CancelReason,
    [property: JsonPropertyName("updatedAt")] DateTimeOffset UpdatedAt,
    [property: JsonPropertyName("notes")] string? Notes);

public sealed record LiquidationTaskDto(
    [property: JsonPropertyName("taskId")] Guid TaskId,
    [property: JsonPropertyName("planId")] Guid PlanId,
    [property: JsonPropertyName("symbol")] string Symbol,
    [property: JsonPropertyName("targetQuantity")] decimal TargetQuantity,
    [property: JsonPropertyName("executedQuantity")] decimal ExecutedQuantity,
    [property: JsonPropertyName("targetPrice")] decimal? TargetPrice,
    [property: JsonPropertyName("status")] LiquidationTaskStatus Status,
    [property: JsonPropertyName("orderBatchId")] string? OrderBatchId,
    [property: JsonPropertyName("generatedOrderCount")] int GeneratedOrderCount,
    [property: JsonPropertyName("completedOrderCount")] int CompletedOrderCount,
    [property: JsonPropertyName("averageExecutionPrice")] decimal? AverageExecutionPrice,
    [property: JsonPropertyName("startedAt")] DateTimeOffset? StartedAt,
    [property: JsonPropertyName("completedAt")] DateTimeOffset? CompletedAt,
    [property: JsonPropertyName("errorMessage")] string? ErrorMessage,
    [property: JsonPropertyName("retryCount")] int RetryCount,
    [property: JsonPropertyName("createdAt")] DateTimeOffset CreatedAt,
    [property: JsonPropertyName("updatedAt")] DateTimeOffset UpdatedAt,
    [property: JsonPropertyName("notes")] string? Notes);

public sealed record TaxLotDto(
    [property: JsonPropertyName("lotId")] Guid LotId,
    [property: JsonPropertyName("portfolioId")] Guid PortfolioId,
    [property: JsonPropertyName("symbol")] string Symbol,
    [property: JsonPropertyName("quantity")] decimal Quantity,
    [property: JsonPropertyName("availableQuantity")] decimal AvailableQuantity,
    [property: JsonPropertyName("reservedQuantity")] decimal ReservedQuantity,
    [property: JsonPropertyName("costBasis")] decimal CostBasis,
    [property: JsonPropertyName("costPerUnit")] decimal CostPerUnit,
    [property: JsonPropertyName("purchaseDate")] DateTimeOffset PurchaseDate,
    [property: JsonPropertyName("settlementDate")] DateTimeOffset SettlementDate,
    [property: JsonPropertyName("holdingDays")] int HoldingDays,
    [property: JsonPropertyName("sourceExecutionId")] string? SourceExecutionId,
    [property: JsonPropertyName("isActive")] bool IsActive,
    [property: JsonPropertyName("createdAt")] DateTimeOffset CreatedAt,
    [property: JsonPropertyName("updatedAt")] DateTimeOffset UpdatedAt,
    [property: JsonPropertyName("notes")] string? Notes);

public sealed record TaxLotAssignmentDto(
    [property: JsonPropertyName("assignmentId")] Guid AssignmentId,
    [property: JsonPropertyName("lotId")] Guid LotId,
    [property: JsonPropertyName("taskId")] Guid? TaskId,
    [property: JsonPropertyName("orderId")] Guid? OrderId,
    [property: JsonPropertyName("assignedQuantity")] decimal AssignedQuantity,
    [property: JsonPropertyName("assignedAt")] DateTimeOffset AssignedAt,
    [property: JsonPropertyName("assignedBy")] string AssignedBy,
    [property: JsonPropertyName("isReleased")] bool IsReleased,
    [property: JsonPropertyName("releasedAt")] DateTimeOffset? ReleasedAt,
    [property: JsonPropertyName("releaseReason")] string? ReleaseReason);

public sealed record CreateBulkOrdersRequest(
    [property: JsonPropertyName("planId")] Guid PlanId,
    [property: JsonPropertyName("taskIds")] IReadOnlyList<Guid> TaskIds,
    [property: JsonPropertyName("orderSizeLimit")] decimal? OrderSizeLimit, // Max order size
    [property: JsonPropertyName("venueId")] Guid? VenueId, // Specific venue for execution
    [property: JsonPropertyName("dryRun")] bool DryRun = false); // Preview without creating orders

public sealed record BulkOrderBatchDto(
    [property: JsonPropertyName("batchId")] Guid BatchId,
    [property: JsonPropertyName("planId")] Guid PlanId,
    [property: JsonPropertyName("totalOrders")] int TotalOrders,
    [property: JsonPropertyName("createdOrders")] int CreatedOrders,
    [property: JsonPropertyName("failedOrders")] int FailedOrders,
    [property: JsonPropertyName("totalQuantity")] decimal TotalQuantity,
    [property: JsonPropertyName("estimatedProceeds")] decimal? EstimatedProceeds,
    [property: JsonPropertyName("status")] string Status, // "PROCESSING", "COMPLETED", "FAILED"
    [property: JsonPropertyName("createdAt")] DateTimeOffset CreatedAt,
    [property: JsonPropertyName("completedAt")] DateTimeOffset? CompletedAt,
    [property: JsonPropertyName("createdBy")] string CreatedBy);

public sealed record LiquidationProgressDto(
    [property: JsonPropertyName("planId")] Guid PlanId,
    [property: JsonPropertyName("totalTasks")] int TotalTasks,
    [property: JsonPropertyName("completedTasks")] int CompletedTasks,
    [property: JsonPropertyName("pendingTasks")] int PendingTasks,
    [property: JsonPropertyName("failedTasks")] int FailedTasks,
    [property: JsonPropertyName("totalTargetValue")] decimal? TotalTargetValue,
    [property: JsonPropertyName("executedValue")] decimal ExecutedValue,
    [property: JsonPropertyName("progressPercentage")] decimal ProgressPercentage,
    [property: JsonPropertyName("estimatedCompletionTime")] DateTimeOffset? EstimatedCompletionTime,
    [property: JsonPropertyName("lastUpdated")] DateTimeOffset LastUpdated);

// Query DTOs
public sealed record LiquidationPlanQuery(
    [property: JsonPropertyName("portfolioId")] Guid? PortfolioId,
    [property: JsonPropertyName("status")] LiquidationPlanStatus? Status,
    [property: JsonPropertyName("liquidationType")] LiquidationType? LiquidationType,
    [property: JsonPropertyName("createdBy")] string? CreatedBy,
    [property: JsonPropertyName("fromDate")] DateTimeOffset? FromDate,
    [property: JsonPropertyName("toDate")] DateTimeOffset? ToDate,
    [property: JsonPropertyName("page")] int Page = 1,
    [property: JsonPropertyName("pageSize")] int PageSize = 50);

public sealed record TaxLotQuery(
    [property: JsonPropertyName("portfolioId")] Guid PortfolioId,
    [property: JsonPropertyName("symbol")] string? Symbol,
    [property: JsonPropertyName("isActive")] bool? IsActive,
    [property: JsonPropertyName("hasAvailableQuantity")] bool? HasAvailableQuantity,
    [property: JsonPropertyName("page")] int Page = 1,
    [property: JsonPropertyName("pageSize")] int PageSize = 100);
```

### Business Logic Implementation

#### 1. **Tax Lot Selection Strategies**

**FIFO (First-In, First-Out)**

```csharp
public class FifoTaxLotSelector : ITaxLotSelector
{
    public IReadOnlyList<TaxLotAssignment> SelectLots(
        IReadOnlyList<TaxLot> availableLots,
        decimal requiredQuantity)
    {
        // Sort by purchase date (oldest first)
        var sortedLots = availableLots
            .Where(lot => lot.AvailableQuantity > 0)
            .OrderBy(lot => lot.PurchaseDate)
            .ThenBy(lot => lot.SettlementDate)
            .ToList();

        return AssignFromSortedLots(sortedLots, requiredQuantity);
    }
}
```

**LIFO (Last-In, First-Out)**

```csharp
public class LifoTaxLotSelector : ITaxLotSelector
{
    public IReadOnlyList<TaxLotAssignment> SelectLots(
        IReadOnlyList<TaxLot> availableLots,
        decimal requiredQuantity)
    {
        // Sort by purchase date (newest first)
        var sortedLots = availableLots
            .Where(lot => lot.AvailableQuantity > 0)
            .OrderByDescending(lot => lot.PurchaseDate)
            .ThenByDescending(lot => lot.SettlementDate)
            .ToList();

        return AssignFromSortedLots(sortedLots, requiredQuantity);
    }
}
```

**Highest Cost**

```csharp
public class HighestCostTaxLotSelector : ITaxLotSelector
{
    public IReadOnlyList<TaxLotAssignment> SelectLots(
        IReadOnlyList<TaxLot> availableLots,
        decimal requiredQuantity)
    {
        // Sort by cost per unit (highest first)
        var sortedLots = availableLots
            .Where(lot => lot.AvailableQuantity > 0)
            .OrderByDescending(lot => lot.CostPerUnit)
            .ToList();

        return AssignFromSortedLots(sortedLots, requiredQuantity);
    }
}
```

#### 2. **Liquidation Workflow Engine**

```csharp
public class LiquidationWorkflowEngine
{
    private readonly ITradingRepository _tradingRepository;
    private readonly IComplianceClient _complianceClient;
    private readonly ITaxLotSelectorFactory _taxLotSelectorFactory;
    private readonly ILogger<LiquidationWorkflowEngine> _logger;

    public async Task<LiquidationPlan> ExecuteLiquidationPlanAsync(
        Guid planId,
        string executedBy,
        CancellationToken cancellationToken = default)
    {
        // 1. Validate plan is in APPROVED status
        var plan = await _tradingRepository.GetLiquidationPlanAsync(planId);
        if (plan.Status != "APPROVED")
            throw new InvalidOperationException($"Plan {planId} is not in APPROVED status");

        // 2. Update plan status to EXECUTING
        plan.Status = "EXECUTING";
        plan.ExecutedBy = executedBy;
        plan.ExecutedAt = DateTimeOffset.UtcNow;
        await _tradingRepository.UpdateLiquidationPlanAsync(plan);

        try
        {
            // 3. Generate liquidation tasks based on portfolio positions
            var tasks = await GenerateLiquidationTasksAsync(plan);

            // 4. Process each task sequentially
            foreach (var task in tasks)
            {
                await ProcessLiquidationTaskAsync(task, plan.TaxLotStrategy);
            }

            // 5. Mark plan as COMPLETED
            plan.Status = "COMPLETED";
            await _tradingRepository.UpdateLiquidationPlanAsync(plan);

            return plan;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to execute liquidation plan {PlanId}", planId);

            // 6. Mark plan as FAILED on error
            plan.Status = "FAILED";
            await _tradingRepository.UpdateLiquidationPlanAsync(plan);

            throw;
        }
    }

    private async Task<IReadOnlyList<LiquidationTask>> GenerateLiquidationTasksAsync(
        LiquidationPlan plan)
    {
        // Get current portfolio positions
        var positions = await _tradingRepository.GetPositionsAsync(plan.PortfolioId);

        var tasks = new List<LiquidationTask>();

        foreach (var position in positions)
        {
            decimal targetQuantity = CalculateTargetQuantity(plan, position);

            if (targetQuantity > 0)
            {
                var task = new LiquidationTask
                {
                    TaskId = Guid.NewGuid(),
                    PlanId = plan.PlanId,
                    Symbol = position.Symbol,
                    TargetQuantity = targetQuantity,
                    Status = "PENDING",
                    CreatedAt = DateTimeOffset.UtcNow,
                    UpdatedAt = DateTimeOffset.UtcNow
                };

                tasks.Add(task);
                await _tradingRepository.CreateLiquidationTaskAsync(task);
            }
        }

        return tasks;
    }

    private decimal CalculateTargetQuantity(
        LiquidationPlan plan,
        Position position)
    {
        if (plan.LiquidationType == "FULL_DIVESTMENT")
        {
            // Liquidate 100% of position
            return position.Quantity;
        }
        else if (plan.LiquidationType == "PARTIAL_DIVESTMENT" && plan.TargetPercentage.HasValue)
        {
            // Liquidate specified percentage
            return position.Quantity * (plan.TargetPercentage.Value / 100m);
        }
        else if (plan.LiquidationType == "PARTIAL_DIVESTMENT" && plan.TargetAmount.HasValue)
        {
            // Need market price to calculate quantity from target amount
            // This would require integration with MarketDataService
            // For now, return 0 - actual implementation would fetch price
            return 0;
        }

        return 0;
    }
}
```

#### 3. **Bulk Order Generator**

```csharp
public class BulkOrderGenerator
{
    private readonly ITradingRepository _tradingRepository;
    private readonly IOrderService _orderService;
    private readonly ILogger<BulkOrderGenerator> _logger;

    public async Task<BulkOrderBatch> GenerateOrdersForTaskAsync(
        Guid taskId,
        string createdBy,
        Guid? venueId = null,
        decimal? orderSizeLimit = null,
        CancellationToken cancellationToken = default)
    {
        var task = await _tradingRepository.GetLiquidationTaskAsync(taskId);
        if (task.Status != "PENDING" && task.Status != "FAILED")
            throw new InvalidOperationException($"Task {taskId} is not in PENDING or FAILED status");

        // Update task status
        task.Status = "GENERATING_ORDERS";
        task.StartedAt = DateTimeOffset.UtcNow;
        await _tradingRepository.UpdateLiquidationTaskAsync(task);

        var batch = new BulkOrderBatch
        {
            BatchId = Guid.NewGuid(),
            PlanId = task.PlanId,
            Status = "PROCESSING",
            CreatedAt = DateTimeOffset.UtcNow,
            CreatedBy = createdBy
        };

        await _tradingRepository.CreateBulkOrderBatchAsync(batch);

        try
        {
            // Get tax lot assignments for this task
            var taxLotAssignments = await _tradingRepository
                .GetTaxLotAssignmentsForTaskAsync(taskId);

            // Group assignments by symbol and create orders
            var assignmentsBySymbol = taxLotAssignments
                .GroupBy(a => a.Symbol);

            foreach (var symbolGroup in assignmentsBySymbol)
            {
                await CreateOrdersForSymbolAsync(
                    symbolGroup.Key,
                    symbolGroup.ToList(),
                    batch.BatchId,
                    task,
                    venueId,
                    orderSizeLimit,
                    createdBy,
                    cancellationToken);
            }

            // Update batch status
            batch.Status = "COMPLETED";
            batch.CompletedAt = DateTimeOffset.UtcNow;
            await _tradingRepository.UpdateBulkOrderBatchAsync(batch);

            // Update task status
            task.Status = "ORDERS_CREATED";
            task.OrderBatchId = batch.BatchId.ToString();
            task.GeneratedOrderCount = await _tradingRepository
                .GetOrderCountForBatchAsync(batch.BatchId);
            await _tradingRepository.UpdateLiquidationTaskAsync(task);

            return batch;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to generate orders for task {TaskId}", taskId);

            batch.Status = "FAILED";
            batch.CompletedAt = DateTimeOffset.UtcNow;
            await _tradingRepository.UpdateBulkOrderBatchAsync(batch);

            task.Status = "FAILED";
            task.ErrorMessage = ex.Message;
            await _tradingRepository.UpdateLiquidationTaskAsync(task);

            throw;
        }
    }
}
```

### Integration Points

#### 1. **Compliance Service Integration**

- Pre-liquidation validation for regulatory compliance
- Concentration limit checks
- Insider trading restrictions validation
- Regulatory holding period validation

#### 2. **Accounting Service Integration**

- Tax lot cost basis updates
- Capital gains/loss calculations
- Settlement date coordination
- Cash ledger updates for liquidation proceeds

#### 3. **Real-time Notifications (via TradingHub)**

```csharp
public class LiquidationNotificationService
{
    private readonly TradingHub _tradingHub;

    public async Task NotifyLiquidationPlanStatusChangeAsync(
        Guid planId,
        string oldStatus,
        string newStatus,
        string changedBy)
    {
        await _tradingHub.SendLiquidationPlanStatusUpdateAsync(
            planId,
            oldStatus,
            newStatus,
            changedBy,
            DateTimeOffset.UtcNow);
    }

    public async Task NotifyLiquidationTaskProgressAsync(
        Guid taskId,
        decimal progressPercentage,
        decimal executedQuantity,
        decimal? averagePrice)
    {
        await _tradingHub.SendLiquidationTaskProgressUpdateAsync(
            taskId,
            progressPercentage,
            executedQuantity,
            averagePrice,
            DateTimeOffset.UtcNow);
    }
}
```

#### 4. **Market Data Service Integration**

- Real-time pricing for liquidation target calculations
- Historical prices for tax lot cost basis
- Market liquidity assessment for order sizing

### Implementation Timeline (2-3 weeks)

#### Week 1: Database & Core Models

1. Design and implement database schema for liquidation tables
2. Create EF Core entities and update TradingDbContext
3. Generate and apply migration scripts
4. Implement repository interfaces and Dapper implementations
5. Create basic validation and business rules

#### Week 2: Business Logic & API Endpoints

1. Implement tax lot selection strategies (FIFO, LIFO, Highest Cost)
2. Develop liquidation workflow engine
3. Create bulk order generation logic
4. Implement API endpoints with comprehensive validation
5. Add error handling and retry mechanisms

#### Week 3: Integration & Testing

1. Integrate with compliance service for validation
2. Add real-time notifications via TradingHub
3. Implement comprehensive unit tests (>90% coverage)
4. Create integration tests for end-to-end workflows
5. Performance testing for large liquidation operations
6. Documentation and API documentation (OpenAPI/Swagger)

### Testing Strategy

#### Unit Tests

- Tax lot selection strategies validation
- Liquidation workflow state transitions
- Bulk order generation logic
- Error handling and retry mechanisms

#### Integration Tests

- End-to-end liquidation plan execution
- Compliance validation integration
- Tax lot assignment and tracking
- Real-time notification delivery

#### Performance Tests

- Large portfolio liquidation (1000+ positions)
- Concurrent liquidation plan execution
- Bulk order generation performance
- Database query optimization

### Monitoring & Observability

#### Key Metrics

- Liquidation plan execution time
- Tax lot assignment accuracy
- Bulk order generation success rate
- Compliance validation latency
- Real-time notification delivery success

#### Alerts

- Liquidation plan execution failures
- Tax lot assignment errors
- Compliance validation failures
- Notification delivery failures
- Performance degradation

### Deployment Considerations

#### Database Migration

- Backward compatibility with existing positions
- Data migration for existing tax lots (if needed)
- Index optimization for query performance

#### Feature Flags

- Gradual rollout of liquidation features
- A/B testing for tax lot strategies
- Rollback capability for production issues

#### Security & Compliance

- Role-based access control for liquidation operations
- Audit logging for all financial transactions
- Data encryption for sensitive tax information
- Regulatory compliance validation at every step

### Success Criteria

#### Technical Metrics

- Liquidation plan creation: < 5 seconds
- Bulk order generation: < 30 seconds for 100 orders
- Tax lot assignment accuracy: 100%
- API response time (95th percentile): < 200ms
- System availability during trading hours: 99.9%

#### Business Metrics

- User satisfaction with liquidation workflow: > 4.5/5
- Reduction in manual liquidation processing time: > 80%
- Compliance validation coverage: 100%
- Error rate in liquidation operations: < 0.1%

### Risk Mitigation

#### Technical Risks

1. **Data Consistency**: Use distributed transactions with compensation patterns
2. **Performance Degradation**: Implement caching, query optimization, load testing
3. **Integration Failures**: Circuit breakers, fallback mechanisms, graceful degradation
4. **Concurrency Issues**: Optimistic concurrency control, database locking strategies

#### Business Risks

1. **Regulatory Compliance**: Regular compliance reviews, audit trail completeness
2. **Operational Errors**: Comprehensive validation, user training, rollback procedures
3. **User Adoption**: Gradual rollout, user feedback, training materials
4. **Process Changes**: Change management, stakeholder communication

### Dependencies

#### Internal Dependencies

1. **ComplianceService**: Must be operational for Phase 3.3
2. **MarketDataService**: Required for accurate pricing in liquidation calculations
3. **AccountingService**: Needed for tax lot tracking and capital gains calculations
4. **NotificationService**: Required for real-time status updates

#### External Dependencies

1. **PostgreSQL**: Database for new tables
2. **RabbitMQ**: Event publishing for liquidation status updates
3. **Redis**: Optional caching for performance optimization

### Next Steps

1. **Immediate** (Week 1-2):
   - Implement database schema and EF Core entities
   - Create repository interfaces and implementations
   - Develop tax lot selection strategies

2. **Short-term** (Week 2-3):
   - Implement liquidation workflow engine
   - Create API endpoints
   - Add integration with compliance service

3. **Long-term** (Post-Phase 3.3):
   - Performance optimization based on usage patterns
   - Additional tax lot strategies (tax-loss harvesting)
   - Enhanced reporting and analytics
   - Integration with external custody systems
