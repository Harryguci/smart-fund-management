using System.Text;
using Dapper;
using Npgsql;
using Microsoft.Extensions.Configuration;
using TradingService.Api.Contracts;
using TradingService.Api.Infrastructure;

namespace TradingService.Api.Repositories;

internal sealed class DapperTradingRepository : ITradingRepository
{
    private readonly Func<NpgsqlConnection> _connectionFactory;
    private readonly IComplianceClient? _complianceClient;
    private readonly IConfiguration? _configuration;

    public DapperTradingRepository(Func<NpgsqlConnection> connectionFactory, IComplianceClient? complianceClient = null, IConfiguration? configuration = null)
    {
        _connectionFactory = connectionFactory;
        _complianceClient = complianceClient;
        _configuration = configuration;
    }

    public async Task<PortfolioDto> CreatePortfolioAsync(CreatePortfolioRequest request, CancellationToken ct)
    {
        const string sql = """
            insert into trading.portfolios (fund_id, name, base_currency)
            values (@fundId, @name, coalesce(@baseCurrency, 'USD'))
            returning
                portfolio_id as PortfolioId,
                fund_id as FundId,
                name as Name,
                base_currency as BaseCurrency,
                status as Status,
                created_at as CreatedAt,
                updated_at as UpdatedAt;
            """;

        await using var conn = _connectionFactory();
        var created = await conn.QuerySingleAsync<PortfolioDto>(
            new CommandDefinition(sql, new
            {
                fundId = request.FundId,
                name = request.Name,
                baseCurrency = request.BaseCurrency
            }, cancellationToken: ct));

        return created;
    }

    public async Task<IReadOnlyList<PortfolioDto>> GetPortfoliosAsync(string? fundId, CancellationToken ct)
    {
        const string sql = """
            select
                portfolio_id as PortfolioId,
                fund_id as FundId,
                name as Name,
                base_currency as BaseCurrency,
                status as Status,
                created_at as CreatedAt,
                updated_at as UpdatedAt
            from trading.portfolios
            where (@fundId is null or fund_id = @fundId)
            order by created_at desc;
            """;

        await using var conn = _connectionFactory();
        var rows = await conn.QueryAsync<PortfolioDto>(
            new CommandDefinition(sql, new { fundId }, cancellationToken: ct));
        return rows.ToList();
    }

    public async Task<OrderDto> CreateOrderAsync(CreateOrderRequest request, string actor, CancellationToken ct)
    {
        const string insertSql = """
            insert into trading.orders (
                portfolio_id, side, symbol, order_type, quantity, limit_price, status, notes, created_by
            )
            values (
                @portfolioId, @side, upper(trim(@symbol)), @orderType, @quantity, @limitPrice, 'Draft', @notes, @createdBy
            )
            returning
                order_id as OrderId,
                portfolio_id as PortfolioId,
                side as Side,
                symbol as Symbol,
                order_type as OrderType,
                quantity as Quantity,
                limit_price as LimitPrice,
                status as Status,
                notes as Notes,
                executed_quantity as ExecutedQuantity,
                executed_notional as ExecutedNotional,
                created_by as CreatedBy,
                created_at as CreatedAt,
                submitted_by as SubmittedBy,
                submitted_at as SubmittedAt,
                approved_by as ApprovedBy,
                approved_at as ApprovedAt,
                cancelled_by as CancelledBy,
                cancelled_at as CancelledAt,
                cancel_reason as CancelReason,
                updated_at as UpdatedAt;
            """;

        const string historySql = """
            insert into trading.order_status_history (order_id, from_status, to_status, changed_by, note)
            values (@orderId, null, 'Draft', @changedBy, @note);
            """;

        await using var conn = _connectionFactory();
        await conn.OpenAsync(ct);
        await using var tx = await conn.BeginTransactionAsync(ct);

        var created = await conn.QuerySingleAsync<OrderDto>(
            new CommandDefinition(insertSql, new
            {
                portfolioId = request.PortfolioId,
                side = request.Side.ToString(),
                symbol = request.Symbol,
                orderType = request.OrderType.ToString(),
                quantity = request.Quantity,
                limitPrice = request.LimitPrice,
                notes = request.Notes,
                createdBy = actor
            }, transaction: tx, cancellationToken: ct));

        await conn.ExecuteAsync(new CommandDefinition(historySql, new
        {
            orderId = created.OrderId,
            changedBy = actor,
            note = "Order created"
        }, transaction: tx, cancellationToken: ct));

        await tx.CommitAsync(ct);
        return created;
    }

    public async Task<IReadOnlyList<OrderDto>> GetOrdersAsync(OrderQuery query, CancellationToken ct)
    {
        var limit = Math.Clamp(query.PageSize, 1, 200);
        var offset = Math.Max(0, (query.Page - 1) * limit);

        var sb = new StringBuilder();
        sb.AppendLine("""
            select
                order_id as OrderId,
                portfolio_id as PortfolioId,
                side as Side,
                symbol as Symbol,
                order_type as OrderType,
                quantity as Quantity,
                limit_price as LimitPrice,
                status as Status,
                notes as Notes,
                executed_quantity as ExecutedQuantity,
                executed_notional as ExecutedNotional,
                created_by as CreatedBy,
                created_at as CreatedAt,
                submitted_by as SubmittedBy,
                submitted_at as SubmittedAt,
                approved_by as ApprovedBy,
                approved_at as ApprovedAt,
                cancelled_by as CancelledBy,
                cancelled_at as CancelledAt,
                cancel_reason as CancelReason,
                updated_at as UpdatedAt
            from trading.orders
            where 1=1
            """);

        var args = new DynamicParameters();

        if (query.PortfolioId is not null)
        {
            sb.AppendLine("  and portfolio_id = @portfolioId");
            args.Add("portfolioId", query.PortfolioId);
        }

        if (query.Status is not null)
        {
            sb.AppendLine("  and status = @status");
            args.Add("status", query.Status.Value.ToString());
        }

        if (!string.IsNullOrWhiteSpace(query.Symbol))
        {
            sb.AppendLine("  and symbol = upper(trim(@symbol))");
            args.Add("symbol", query.Symbol);
        }

        if (query.From is not null)
        {
            sb.AppendLine("  and created_at >= @from");
            args.Add("from", query.From);
        }

        if (query.To is not null)
        {
            sb.AppendLine("  and created_at <= @to");
            args.Add("to", query.To);
        }

        sb.AppendLine("order by created_at desc");
        sb.AppendLine("limit @limit offset @offset");

        args.Add("limit", limit);
        args.Add("offset", offset);

        await using var conn = _connectionFactory();
        var rows = await conn.QueryAsync<OrderDto>(new CommandDefinition(sb.ToString(), args, cancellationToken: ct));
        return rows.ToList();
    }

    public async Task<OrderDto?> GetOrderAsync(Guid orderId, CancellationToken ct)
    {
        const string sql = """
            select
                order_id as OrderId,
                portfolio_id as PortfolioId,
                side as Side,
                symbol as Symbol,
                order_type as OrderType,
                quantity as Quantity,
                limit_price as LimitPrice,
                status as Status,
                notes as Notes,
                executed_quantity as ExecutedQuantity,
                executed_notional as ExecutedNotional,
                created_by as CreatedBy,
                created_at as CreatedAt,
                submitted_by as SubmittedBy,
                submitted_at as SubmittedAt,
                approved_by as ApprovedBy,
                approved_at as ApprovedAt,
                cancelled_by as CancelledBy,
                cancelled_at as CancelledAt,
                cancel_reason as CancelReason,
                updated_at as UpdatedAt
            from trading.orders
            where order_id = @orderId;
            """;

        await using var conn = _connectionFactory();
        return await conn.QuerySingleOrDefaultAsync<OrderDto>(new CommandDefinition(sql, new { orderId }, cancellationToken: ct));
    }

    public async Task<OrderDto?> SubmitOrderAsync(Guid orderId, string actor, CancellationToken ct)
    {
        // First get the order to validate
        var order = await GetOrderAsync(orderId, ct);
        if (order is null) return null;

        // If compliance client is available, perform pre-trade validation
        if (_complianceClient is not null)
        {
            // Get current positions for this portfolio
            var positions = await GetPositionsAsync(order.PortfolioId, ct);
            var position = positions.FirstOrDefault(p => string.Equals(p.Symbol, order.Symbol, StringComparison.OrdinalIgnoreCase));

            // Parse enums from string (as stored in DB)
            Enum.TryParse<OrderSide>(order.Side, true, out var side);
            Enum.TryParse<OrderType>(order.OrderType, true, out var orderType);

            // Get fundId from portfolio (we need to fetch portfolio info)
            // For now, we'll use a placeholder - in a real implementation we'd fetch portfolio details
            var fundId = await GetFundIdForPortfolioAsync(order.PortfolioId, ct);

            var validationRequest = new ComplianceValidationRequestDto(
                PortfolioId: order.PortfolioId,
                FundId: fundId ?? "UNKNOWN",
                Symbol: order.Symbol,
                Side: side,
                Quantity: order.Quantity,
                OrderType: orderType,
                LimitPrice: order.LimitPrice,
                CurrentPositionQuantity: position?.Quantity,
                CurrentPositionAvgCost: position?.AvgCost,
                Actor: actor);

            // Get bearer token from configuration/context (simplified for now)
            string? bearerToken = null;
            var validationResult = await _complianceClient.ValidateTradeAsync(validationRequest, bearerToken, ct);

            if (validationResult.ValidationStatus == ComplianceValidationStatus.Fail)
            {
                // Log compliance failure and return null to indicate submission blocked
                // We could also throw a specific exception or return a custom result
                return null;
            }

            // If warning, we can proceed but might want to log
            // For now, warnings are logged but don't block submission
        }

        return await TransitionAsync(orderId, allowedFrom: ["Draft"], toStatus: "Submitted", actor, note: "Order submitted", ct,
            updateSql: """
                update trading.orders
                set status = 'Submitted',
                    submitted_by = @actor,
                    submitted_at = now(),
                    updated_at = now()
                where order_id = @orderId and status = @fromStatus
                returning
                    order_id as OrderId,
                    portfolio_id as PortfolioId,
                    side as Side,
                    symbol as Symbol,
                    order_type as OrderType,
                    quantity as Quantity,
                    limit_price as LimitPrice,
                    status as Status,
                    notes as Notes,
                    executed_quantity as ExecutedQuantity,
                    executed_notional as ExecutedNotional,
                    created_by as CreatedBy,
                    created_at as CreatedAt,
                    submitted_by as SubmittedBy,
                    submitted_at as SubmittedAt,
                    approved_by as ApprovedBy,
                    approved_at as ApprovedAt,
                    cancelled_by as CancelledBy,
                    cancelled_at as CancelledAt,
                    cancel_reason as CancelReason,
                    updated_at as UpdatedAt;
                """);
    }

    public Task<OrderDto?> ApproveOrderAsync(Guid orderId, string actor, CancellationToken ct)
    {
        return TransitionAsync(orderId, allowedFrom: ["Submitted"], toStatus: "Approved", actor, note: "Order approved", ct,
            updateSql: """
                update trading.orders
                set status = 'Approved',
                    approved_by = @actor,
                    approved_at = now(),
                    updated_at = now()
                where order_id = @orderId and status = @fromStatus
                returning
                    order_id as OrderId,
                    portfolio_id as PortfolioId,
                    side as Side,
                    symbol as Symbol,
                    order_type as OrderType,
                    quantity as Quantity,
                    limit_price as LimitPrice,
                    status as Status,
                    notes as Notes,
                    executed_quantity as ExecutedQuantity,
                    executed_notional as ExecutedNotional,
                    created_by as CreatedBy,
                    created_at as CreatedAt,
                    submitted_by as SubmittedBy,
                    submitted_at as SubmittedAt,
                    approved_by as ApprovedBy,
                    approved_at as ApprovedAt,
                    cancelled_by as CancelledBy,
                    cancelled_at as CancelledAt,
                    cancel_reason as CancelReason,
                    updated_at as UpdatedAt;
                """);
    }

    public Task<OrderDto?> RejectOrderAsync(Guid orderId, string actor, string? reason, CancellationToken ct)
    {
        return TransitionAsync(orderId, allowedFrom: ["Submitted"], toStatus: "Rejected", actor, note: reason ?? "Order rejected", ct,
            updateSql: """
                update trading.orders
                set status = 'Rejected',
                    approved_by = @actor,
                    approved_at = now(),
                    cancel_reason = @reason,
                    updated_at = now()
                where order_id = @orderId and status = @fromStatus
                returning
                    order_id as OrderId,
                    portfolio_id as PortfolioId,
                    side as Side,
                    symbol as Symbol,
                    order_type as OrderType,
                    quantity as Quantity,
                    limit_price as LimitPrice,
                    status as Status,
                    notes as Notes,
                    executed_quantity as ExecutedQuantity,
                    executed_notional as ExecutedNotional,
                    created_by as CreatedBy,
                    created_at as CreatedAt,
                    submitted_by as SubmittedBy,
                    submitted_at as SubmittedAt,
                    approved_by as ApprovedBy,
                    approved_at as ApprovedAt,
                    cancelled_by as CancelledBy,
                    cancelled_at as CancelledAt,
                    cancel_reason as CancelReason,
                    updated_at as UpdatedAt;
                """,
            extraArgs: new { reason });
    }

    public Task<OrderDto?> CancelOrderAsync(Guid orderId, string actor, string? reason, CancellationToken ct)
    {
        return TransitionAsync(orderId, allowedFrom: ["Draft", "Submitted", "Approved"], toStatus: "Cancelled", actor, note: reason ?? "Order cancelled", ct,
            updateSql: """
                update trading.orders
                set status = 'Cancelled',
                    cancelled_by = @actor,
                    cancelled_at = now(),
                    cancel_reason = @reason,
                    updated_at = now()
                where order_id = @orderId
                  and status = @fromStatus
                returning
                    order_id as OrderId,
                    portfolio_id as PortfolioId,
                    side as Side,
                    symbol as Symbol,
                    order_type as OrderType,
                    quantity as Quantity,
                    limit_price as LimitPrice,
                    status as Status,
                    notes as Notes,
                    executed_quantity as ExecutedQuantity,
                    executed_notional as ExecutedNotional,
                    created_by as CreatedBy,
                    created_at as CreatedAt,
                    submitted_by as SubmittedBy,
                    submitted_at as SubmittedAt,
                    approved_by as ApprovedBy,
                    approved_at as ApprovedAt,
                    cancelled_by as CancelledBy,
                    cancelled_at as CancelledAt,
                    cancel_reason as CancelReason,
                    updated_at as UpdatedAt;
                """,
            extraArgs: new { reason });
    }

    public async Task<IReadOnlyList<OrderStatusHistoryDto>> GetOrderHistoryAsync(Guid orderId, CancellationToken ct)
    {
        const string sql = """
            select
                id as Id,
                order_id as OrderId,
                from_status as FromStatus,
                to_status as ToStatus,
                changed_by as ChangedBy,
                changed_at as ChangedAt,
                note as Note
            from trading.order_status_history
            where order_id = @orderId
            order by changed_at asc;
            """;

        await using var conn = _connectionFactory();
        var rows = await conn.QueryAsync<OrderStatusHistoryDto>(new CommandDefinition(sql, new { orderId }, cancellationToken: ct));
        return rows.ToList();
    }

    public async Task<ExecutionDto?> RecordExecutionAsync(Guid orderId, RecordExecutionRequest request, string actor, CancellationToken ct)
    {
        const string lockOrderSql = """
            select
                order_id as OrderId,
                portfolio_id as PortfolioId,
                side as Side,
                symbol as Symbol,
                quantity as Quantity,
                status as Status,
                executed_quantity as ExecutedQuantity,
                executed_notional as ExecutedNotional
            from trading.orders
            where order_id = @orderId
            for update;
            """;

        const string insertExecutionSql = """
            insert into trading.executions (order_id, executed_qty, executed_price, executed_at, venue, recorded_by)
            values (@orderId, @executedQty, @executedPrice, @executedAt, @venue, @recordedBy)
            returning
                execution_id as ExecutionId,
                order_id as OrderId,
                executed_qty as ExecutedQty,
                executed_price as ExecutedPrice,
                executed_at as ExecutedAt,
                venue as Venue,
                recorded_by as RecordedBy,
                created_at as CreatedAt;
            """;

        const string updateOrderAggSql = """
            update trading.orders
            set executed_quantity = @newExecutedQty,
                executed_notional = @newExecutedNotional,
                status = @newStatus,
                updated_at = now()
            where order_id = @orderId;
            """;

        const string upsertPositionSql = """
            insert into trading.positions (portfolio_id, symbol, quantity, avg_cost, updated_at)
            values (@portfolioId, @symbol, @newQty, @newAvgCost, now())
            on conflict (portfolio_id, symbol)
            do update set
                quantity = excluded.quantity,
                avg_cost = excluded.avg_cost,
                updated_at = now();
            """;

        const string getPositionSql = """
            select
                portfolio_id as PortfolioId,
                symbol as Symbol,
                quantity as Quantity,
                avg_cost as AvgCost,
                updated_at as UpdatedAt
            from trading.positions
            where portfolio_id = @portfolioId and symbol = @symbol
            for update;
            """;

        const string historySql = """
            insert into trading.order_status_history (order_id, from_status, to_status, changed_by, note)
            values (@orderId, @fromStatus, @toStatus, @actor, @note);
            """;

        await using var conn = _connectionFactory();
        await conn.OpenAsync(ct);
        await using var tx = await conn.BeginTransactionAsync(ct);

        var order = await conn.QuerySingleOrDefaultAsync(
            new CommandDefinition(lockOrderSql, new { orderId }, transaction: tx, cancellationToken: ct));

        if (order is null)
        {
            await tx.RollbackAsync(ct);
            return null;
        }

        string status = order.Status;
        if (!string.Equals(status, "Approved", StringComparison.OrdinalIgnoreCase)
            && !string.Equals(status, "PartiallyExecuted", StringComparison.OrdinalIgnoreCase))
        {
            await tx.RollbackAsync(ct);
            return null;
        }

        decimal orderQty = order.Quantity;
        decimal executedQty = order.ExecutedQuantity;
        decimal executedNotional = order.ExecutedNotional;

        var remaining = orderQty - executedQty;
        if (request.ExecutedQty <= 0 || request.ExecutedQty > remaining)
        {
            await tx.RollbackAsync(ct);
            return null;
        }

        var execution = await conn.QuerySingleAsync<ExecutionDto>(
            new CommandDefinition(insertExecutionSql, new
            {
                orderId,
                executedQty = request.ExecutedQty,
                executedPrice = request.ExecutedPrice,
                executedAt = request.ExecutedAt,
                venue = request.Venue,
                recordedBy = actor
            }, transaction: tx, cancellationToken: ct));

        var newExecutedQty = executedQty + request.ExecutedQty;
        var newExecutedNotional = executedNotional + (request.ExecutedQty * request.ExecutedPrice);
        var newStatus = newExecutedQty >= orderQty ? "Completed" : "PartiallyExecuted";

        await conn.ExecuteAsync(new CommandDefinition(updateOrderAggSql, new
        {
            orderId,
            newExecutedQty,
            newExecutedNotional,
            newStatus
        }, transaction: tx, cancellationToken: ct));

        // Update positions
        var portfolioId = (Guid)order.PortfolioId;
        var symbol = (string)order.Symbol;
        var side = (string)order.Side;

        var position = await conn.QuerySingleOrDefaultAsync<PositionDto>(
            new CommandDefinition(getPositionSql, new { portfolioId, symbol }, transaction: tx, cancellationToken: ct));

        var oldQty = position?.Quantity ?? 0m;
        var oldAvg = position?.AvgCost ?? 0m;

        var signedDelta = string.Equals(side, "Buy", StringComparison.OrdinalIgnoreCase)
            ? request.ExecutedQty
            : -request.ExecutedQty;

        var newQty = oldQty + signedDelta;
        if (newQty < 0)
        {
            await tx.RollbackAsync(ct);
            return null;
        }

        decimal newAvgCost;
        if (signedDelta > 0)
        {
            newAvgCost = newQty == 0 ? 0 : ((oldQty * oldAvg) + (request.ExecutedQty * request.ExecutedPrice)) / newQty;
        }
        else
        {
            newAvgCost = newQty == 0 ? 0 : oldAvg;
        }

        await conn.ExecuteAsync(new CommandDefinition(upsertPositionSql, new
        {
            portfolioId,
            symbol,
            newQty,
            newAvgCost
        }, transaction: tx, cancellationToken: ct));

        if (!string.Equals(status, newStatus, StringComparison.OrdinalIgnoreCase))
        {
            await conn.ExecuteAsync(new CommandDefinition(historySql, new
            {
                orderId,
                fromStatus = status,
                toStatus = newStatus,
                actor,
                note = "Execution recorded"
            }, transaction: tx, cancellationToken: ct));
        }

        await tx.CommitAsync(ct);
        return execution;
    }

    public async Task<IReadOnlyList<ExecutionDto>> GetExecutionsAsync(Guid orderId, CancellationToken ct)
    {
        const string sql = """
            select
                execution_id as ExecutionId,
                order_id as OrderId,
                executed_qty as ExecutedQty,
                executed_price as ExecutedPrice,
                executed_at as ExecutedAt,
                venue as Venue,
                recorded_by as RecordedBy,
                created_at as CreatedAt
            from trading.executions
            where order_id = @orderId
            order by executed_at desc;
            """;

        await using var conn = _connectionFactory();
        var rows = await conn.QueryAsync<ExecutionDto>(new CommandDefinition(sql, new { orderId }, cancellationToken: ct));
        return rows.ToList();
    }

    public async Task<IReadOnlyList<PositionDto>> GetPositionsAsync(Guid portfolioId, CancellationToken ct)
    {
        const string sql = """
            select
                portfolio_id as PortfolioId,
                symbol as Symbol,
                quantity as Quantity,
                avg_cost as AvgCost,
                updated_at as UpdatedAt
            from trading.positions
            where portfolio_id = @portfolioId
            order by symbol asc;
            """;

        await using var conn = _connectionFactory();
        var rows = await conn.QueryAsync<PositionDto>(new CommandDefinition(sql, new { portfolioId }, cancellationToken: ct));
        return rows.ToList();
    }

    private async Task<string?> GetFundIdForPortfolioAsync(Guid portfolioId, CancellationToken ct)
    {
        const string sql = """
            select fund_id as FundId
            from trading.portfolios
            where portfolio_id = @portfolioId;
            """;

        await using var conn = _connectionFactory();
        var result = await conn.QuerySingleOrDefaultAsync<string>(
            new CommandDefinition(sql, new { portfolioId }, cancellationToken: ct));
        return result;
    }

    private async Task<OrderDto?> TransitionAsync(
        Guid orderId,
        string[] allowedFrom,
        string toStatus,
        string actor,
        string? note,
        CancellationToken ct,
        string updateSql,
        object? extraArgs = null)
    {
        const string historySql = """
            insert into trading.order_status_history (order_id, from_status, to_status, changed_by, note)
            values (@orderId, @fromStatus, @toStatus, @actor, @note);
            """;

        const string lockSql = """
            select status
            from trading.orders
            where order_id = @orderId
            for update;
            """;

        await using var conn = _connectionFactory();
        await conn.OpenAsync(ct);
        await using var tx = await conn.BeginTransactionAsync(ct);

        var fromStatus = await conn.QuerySingleOrDefaultAsync<string?>(
            new CommandDefinition(lockSql, new { orderId }, transaction: tx, cancellationToken: ct));

        if (fromStatus is null || !allowedFrom.Contains(fromStatus, StringComparer.OrdinalIgnoreCase))
        {
            await tx.RollbackAsync(ct);
            return null;
        }

        var args = new DynamicParameters(extraArgs);
        args.Add("orderId", orderId);
        args.Add("actor", actor);
        args.Add("fromStatus", fromStatus);

        var updated = await conn.QuerySingleOrDefaultAsync<OrderDto>(
            new CommandDefinition(updateSql, args, transaction: tx, cancellationToken: ct));

        if (updated is null)
        {
            await tx.RollbackAsync(ct);
            return null;
        }

        await conn.ExecuteAsync(new CommandDefinition(historySql, new
        {
            orderId,
            fromStatus,
            toStatus,
            actor,
            note
        }, transaction: tx, cancellationToken: ct));

        await tx.CommitAsync(ct);
        return updated;
    }

    public async Task<PortfolioAnalyticsResponseDto> GetPortfolioAnalyticsAsync(PortfolioAnalyticsRequestDto request, CancellationToken ct)
    {
        // Get current positions and market data to calculate basic metrics
        var positions = await GetPositionsAsync(request.PortfolioId, ct);
        if (positions.Count == 0)
        {
            return new PortfolioAnalyticsResponseDto(
                PortfolioId: request.PortfolioId,
                CalculationDate: DateTimeOffset.UtcNow,
                Period: new AnalyticsPeriodDto(
                    StartDate: request.StartDate ?? DateTimeOffset.UtcNow.AddMonths(-1),
                    EndDate: request.EndDate ?? DateTimeOffset.UtcNow,
                    DaysInPeriod: (request.EndDate ?? DateTimeOffset.UtcNow).Subtract(request.StartDate ?? DateTimeOffset.UtcNow.AddMonths(-1)).Days),
                Valuation: new PortfolioValuationDto(
                    CurrentValue: 0m,
                    Currency: "USD",
                    AsOf: DateTimeOffset.UtcNow,
                    CostBasis: 0m,
                    UnrealizedPnL: 0m,
                    UnrealizedPnLPercentage: 0m),
                Performance: new PortfolioPerformanceDto(
                    TotalReturn: 0m,
                    TotalReturnPercentage: 0m,
                    TimeWeightedReturn: 0m,
                    TimeWeightedReturnAnnualized: 0m,
                    RealizedPnL: 0m,
                    RealizedPnLPercentage: 0m,
                    Dividends: 0m,
                    Fees: 0m),
                RiskMetrics: new PortfolioRiskMetricsDto(
                    ConcentrationTop5: 0m,
                    Volatility30d: 0m,
                    Beta: 0m,
                    SharpeRatio: 0m,
                    MaxDrawdown: 0m,
                    Var95: 0m),
                Positions: Array.Empty<PositionAnalyticsDto>());
        }

        // For now, return basic analytics with placeholder values
        // In a full implementation, we would:
        // 1. Fetch market quotes for all symbols
        // 2. Calculate current portfolio value
        // 3. Calculate cost basis from positions
        // 4. Calculate unrealized PnL
        // 5. Fetch historical snapshots for performance calculation
        // 6. Calculate risk metrics

        // This is a placeholder implementation - to be enhanced in Phase 1.7
        var totalCostBasis = positions.Sum(p => p.Quantity * p.AvgCost);
        var currentValue = totalCostBasis * 1.05m; // Assume 5% gain for demo

        var period = new AnalyticsPeriodDto(
            StartDate: request.StartDate ?? DateTimeOffset.UtcNow.AddMonths(-1),
            EndDate: request.EndDate ?? DateTimeOffset.UtcNow,
            DaysInPeriod: (request.EndDate ?? DateTimeOffset.UtcNow).Subtract(request.StartDate ?? DateTimeOffset.UtcNow.AddMonths(-1)).Days);

        var valuation = new PortfolioValuationDto(
            CurrentValue: currentValue,
            Currency: "USD",
            AsOf: DateTimeOffset.UtcNow,
            CostBasis: totalCostBasis,
            UnrealizedPnL: currentValue - totalCostBasis,
            UnrealizedPnLPercentage: totalCostBasis > 0 ? (currentValue - totalCostBasis) / totalCostBasis * 100 : 0);

        var performance = new PortfolioPerformanceDto(
            TotalReturn: currentValue - totalCostBasis,
            TotalReturnPercentage: totalCostBasis > 0 ? (currentValue - totalCostBasis) / totalCostBasis * 100 : 0,
            TimeWeightedReturn: 0.05m, // 5% for demo
            TimeWeightedReturnAnnualized: 0.15m, // 15% annualized for demo
            RealizedPnL: 0m, // Would need execution history
            RealizedPnLPercentage: 0m,
            Dividends: 0m,
            Fees: 0m);

        var riskMetrics = new PortfolioRiskMetricsDto(
            ConcentrationTop5: 0.85m, // 85% in top 5 holdings for demo
            Volatility30d: 0.12m, // 12% volatility
            Beta: 1.05m, // Slightly above market
            SharpeRatio: 1.2m,
            MaxDrawdown: -0.08m, // -8% max drawdown
            Var95: -0.05m); // 5% VaR at 95% confidence

        var positionAnalytics = new List<PositionAnalyticsDto>();
        if (request.IncludePositions)
        {
            foreach (var position in positions)
            {
                var currentPrice = position.AvgCost * 1.05m; // Assume 5% gain
                var currentValuePos = position.Quantity * currentPrice;
                var weight = currentValue > 0 ? currentValuePos / currentValue : 0;

                positionAnalytics.Add(new PositionAnalyticsDto(
                    Symbol: position.Symbol,
                    Quantity: position.Quantity,
                    AvgCost: position.AvgCost,
                    CurrentPrice: currentPrice,
                    CurrentValue: currentValuePos,
                    Weight: weight,
                    UnrealizedPnL: currentValuePos - (position.Quantity * position.AvgCost),
                    UnrealizedPnLPercentage: position.AvgCost > 0 ? (currentPrice - position.AvgCost) / position.AvgCost * 100 : 0,
                    RealizedPnL: 0m,
                    DaysHeld: 30,
                    ContributionToReturn: weight * performance.TotalReturnPercentage));
            }
        }

        return new PortfolioAnalyticsResponseDto(
            PortfolioId: request.PortfolioId,
            CalculationDate: DateTimeOffset.UtcNow,
            Period: period,
            Valuation: valuation,
            Performance: performance,
            RiskMetrics: riskMetrics,
            Positions: positionAnalytics);
    }

    public async Task<PortfolioSnapshotDto> CreatePortfolioSnapshotAsync(CreateSnapshotRequestDto request, CancellationToken ct)
    {
        // For now, create a simple snapshot with current portfolio value
        // In a full implementation, we would:
        // 1. Get current positions and market quotes
        // 2. Calculate total value
        // 3. Store snapshot in database

        // This is a placeholder implementation - actual database storage will be added later
        var snapshotId = Guid.NewGuid();
        var snapshotDate = request.SnapshotDate ?? DateTimeOffset.UtcNow;

        // Get current positions to calculate cost basis
        var positions = await GetPositionsAsync(request.PortfolioId, ct);
        var totalCostBasis = positions.Sum(p => p.Quantity * p.AvgCost);
        var currentValue = totalCostBasis * 1.05m; // Assume 5% gain for demo

        return new PortfolioSnapshotDto(
            SnapshotId: snapshotId,
            PortfolioId: request.PortfolioId,
            SnapshotDate: snapshotDate,
            TotalValue: currentValue,
            Currency: "USD",
            CostBasis: totalCostBasis,
            UnrealizedPnL: currentValue - totalCostBasis,
            RealizedPnL: 0m,
            CashBalance: 0m,
            CreatedAt: DateTimeOffset.UtcNow);
    }

    public async Task<IReadOnlyList<PortfolioSnapshotDto>> GetPortfolioSnapshotsAsync(SnapshotQueryDto query, CancellationToken ct)
    {
        // For now, return empty list - actual database query will be implemented later
        // This placeholder ensures the interface is satisfied during initial development

        // In a full implementation, we would:
        // 1. Query the portfolio_snapshots table
        // 2. Apply filters based on query parameters
        // 3. Paginate results

        await Task.CompletedTask; // Remove warning

        return Array.Empty<PortfolioSnapshotDto>();
    }
}

