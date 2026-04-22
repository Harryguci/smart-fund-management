using System.Text;
using System.Text.Json;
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
    private readonly CertificateRepository _certificateRepository;

    public DapperTradingRepository(Func<NpgsqlConnection> connectionFactory, CertificateRepository certificateRepository, IComplianceClient? complianceClient = null, IConfiguration? configuration = null)
    {
        _connectionFactory = connectionFactory;
        _certificateRepository = certificateRepository;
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

    // Asset Allocation Planning Implementation
    public async Task<AllocationPlanDto> CreateAllocationPlanAsync(CreateAllocationPlanRequest request, string actor, CancellationToken ct)
    {
        const string sql = """
            insert into trading.allocation_plans (portfolio_id, name, description, status, target_date, total_target_percentage, notes, created_by, created_at, updated_at)
            values (@portfolioId, @name, @description, 'Draft', @targetDate, 0.0, @notes, @actor, now(), now())
            returning
                plan_id as PlanId,
                portfolio_id as PortfolioId,
                name as Name,
                description as Description,
                status as Status,
                target_date as TargetDate,
                current_deviation as CurrentDeviation,
                total_target_percentage as TotalTargetPercentage,
                notes as Notes,
                created_by as CreatedBy,
                created_at as CreatedAt,
                updated_at as UpdatedAt;
            """;

        await using var conn = _connectionFactory();
        var created = await conn.QuerySingleAsync<AllocationPlanDto>(
            new CommandDefinition(sql, new
            {
                portfolioId = request.PortfolioId,
                name = request.Name,
                description = request.Description,
                targetDate = request.TargetDate,
                notes = request.Notes,
                actor
            }, cancellationToken: ct));

        return created;
    }

    public async Task<AllocationPlanDto?> GetAllocationPlanAsync(Guid planId, CancellationToken ct)
    {
        const string sql = """
            select
                plan_id as PlanId,
                portfolio_id as PortfolioId,
                name as Name,
                description as Description,
                status as Status,
                target_date as TargetDate,
                current_deviation as CurrentDeviation,
                total_target_percentage as TotalTargetPercentage,
                notes as Notes,
                created_by as CreatedBy,
                created_at as CreatedAt,
                updated_at as UpdatedAt
            from trading.allocation_plans
            where plan_id = @planId;
            """;

        await using var conn = _connectionFactory();
        return await conn.QuerySingleOrDefaultAsync<AllocationPlanDto>(
            new CommandDefinition(sql, new { planId }, cancellationToken: ct));
    }

    public async Task<AllocationPlanDto?> UpdateAllocationPlanAsync(Guid planId, UpdateAllocationPlanRequest request, CancellationToken ct)
    {
        // First get the plan to ensure it exists
        var plan = await GetAllocationPlanAsync(planId, ct);
        if (plan is null) return null;

        // Build dynamic update SQL based on which fields are provided
        var updates = new List<string>();
        var parameters = new DynamicParameters();

        if (!string.IsNullOrWhiteSpace(request.Name))
        {
            updates.Add("name = @name");
            parameters.Add("name", request.Name);
        }

        if (request.Description != null)
        {
            updates.Add("description = @description");
            parameters.Add("description", request.Description);
        }

        if (request.TargetDate != null)
        {
            updates.Add("target_date = @targetDate");
            parameters.Add("targetDate", request.TargetDate);
        }

        if (request.Status != null)
        {
            updates.Add("status = @status");
            parameters.Add("status", request.Status.Value.ToString());
        }

        if (request.Notes != null)
        {
            updates.Add("notes = @notes");
            parameters.Add("notes", request.Notes);
        }

        if (updates.Count == 0)
        {
            return plan; // Nothing to update
        }

        updates.Add("updated_at = now()");

        var sql = $"""
            update trading.allocation_plans
            set {string.Join(", ", updates)}
            where plan_id = @planId
            returning
                plan_id as PlanId,
                portfolio_id as PortfolioId,
                name as Name,
                description as Description,
                status as Status,
                target_date as TargetDate,
                current_deviation as CurrentDeviation,
                total_target_percentage as TotalTargetPercentage,
                notes as Notes,
                created_by as CreatedBy,
                created_at as CreatedAt,
                updated_at as UpdatedAt;
            """;

        parameters.Add("planId", planId);

        await using var conn = _connectionFactory();
        return await conn.QuerySingleOrDefaultAsync<AllocationPlanDto>(
            new CommandDefinition(sql, parameters, cancellationToken: ct));
    }

    public async Task<bool> DeleteAllocationPlanAsync(Guid planId, CancellationToken ct)
    {
        const string sql = """
            delete from trading.allocation_plans
            where plan_id = @planId
            and status not in ('Active');
            """;

        await using var conn = _connectionFactory();
        var affected = await conn.ExecuteAsync(
            new CommandDefinition(sql, new { planId }, cancellationToken: ct));
        return affected > 0;
    }

    public async Task<IReadOnlyList<AllocationPlanDto>> GetAllocationPlansAsync(AllocationPlanQuery query, CancellationToken ct)
    {
        var sb = new StringBuilder();
        sb.AppendLine("""
            select
                plan_id as PlanId,
                portfolio_id as PortfolioId,
                name as Name,
                description as Description,
                status as Status,
                target_date as TargetDate,
                current_deviation as CurrentDeviation,
                total_target_percentage as TotalTargetPercentage,
                notes as Notes,
                created_by as CreatedBy,
                created_at as CreatedAt,
                updated_at as UpdatedAt
            from trading.allocation_plans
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

        sb.AppendLine("order by created_at desc");
        sb.AppendLine("limit @limit offset @offset");

        var limit = Math.Clamp(query.PageSize, 1, 200);
        var offset = Math.Max(0, (query.Page - 1) * limit);
        args.Add("limit", limit);
        args.Add("offset", offset);

        await using var conn = _connectionFactory();
        var rows = await conn.QueryAsync<AllocationPlanDto>(
            new CommandDefinition(sb.ToString(), args, cancellationToken: ct));

        // Load targets if requested
        var plans = rows.ToList();
        if (query.IncludeTargets && plans.Count > 0)
        {
            var planIds = plans.Select(p => p.PlanId).ToList();
            var targets = await GetAllocationTargetsAsync(planIds, ct);

            var targetsByPlanId = targets.ToLookup(t => t.PlanId);
            foreach (var plan in plans)
            {
                plan.Targets = targetsByPlanId[plan.PlanId].ToList();
            }
        }

        return plans;
    }

    public async Task<AllocationTargetDto> AddAllocationTargetAsync(Guid planId, AddAllocationTargetRequest request, CancellationToken ct)
    {
        // First verify the plan exists
        var plan = await GetAllocationPlanAsync(planId, ct);
        if (plan is null) throw new InvalidOperationException($"Allocation plan {planId} not found");

        const string sql = """
            insert into trading.allocation_targets (plan_id, category, symbol, target_percentage, min_percentage, max_percentage, notes, created_at, updated_at)
            values (@planId, @category, @symbol, @targetPercentage, @minPercentage, @maxPercentage, @notes, now(), now())
            returning
                target_id as TargetId,
                plan_id as PlanId,
                category as Category,
                symbol as Symbol,
                target_percentage as TargetPercentage,
                min_percentage as MinPercentage,
                max_percentage as MaxPercentage,
                current_percentage as CurrentPercentage,
                deviation as Deviation,
                notes as Notes,
                created_at as CreatedAt,
                updated_at as UpdatedAt;
            """;

        await using var conn = _connectionFactory();
        var created = await conn.QuerySingleAsync<AllocationTargetDto>(
            new CommandDefinition(sql, new
            {
                planId,
                category = request.Category.ToString(),
                symbol = request.Symbol,
                targetPercentage = request.TargetPercentage,
                minPercentage = request.MinPercentage,
                maxPercentage = request.MaxPercentage,
                notes = request.Notes
            }, cancellationToken: ct));

        // Update total target percentage for the plan
        await UpdatePlanTotalTargetPercentageAsync(planId, ct);

        return created;
    }

    public async Task<AllocationTargetDto?> UpdateAllocationTargetAsync(Guid targetId, UpdateAllocationTargetRequest request, CancellationToken ct)
    {
        // First get the target to ensure it exists
        var target = await GetSingleAllocationTargetAsync(targetId, ct);
        if (target is null) return null;

        // Build dynamic update SQL
        var updates = new List<string>();
        var parameters = new DynamicParameters();

        if (request.TargetPercentage != null)
        {
            updates.Add("target_percentage = @targetPercentage");
            parameters.Add("targetPercentage", request.TargetPercentage);
        }

        if (request.MinPercentage != null)
        {
            updates.Add("min_percentage = @minPercentage");
            parameters.Add("minPercentage", request.MinPercentage);
        }

        if (request.MaxPercentage != null)
        {
            updates.Add("max_percentage = @maxPercentage");
            parameters.Add("maxPercentage", request.MaxPercentage);
        }

        if (request.Notes != null)
        {
            updates.Add("notes = @notes");
            parameters.Add("notes", request.Notes);
        }

        if (updates.Count == 0)
        {
            return target; // Nothing to update
        }

        updates.Add("updated_at = now()");

        var sql = $"""
            update trading.allocation_targets
            set {string.Join(", ", updates)}
            where target_id = @targetId
            returning
                target_id as TargetId,
                plan_id as PlanId,
                category as Category,
                symbol as Symbol,
                target_percentage as TargetPercentage,
                min_percentage as MinPercentage,
                max_percentage as MaxPercentage,
                current_percentage as CurrentPercentage,
                deviation as Deviation,
                notes as Notes,
                created_at as CreatedAt,
                updated_at as UpdatedAt;
            """;

        parameters.Add("targetId", targetId);

        await using var conn = _connectionFactory();
        var updated = await conn.QuerySingleOrDefaultAsync<AllocationTargetDto>(
            new CommandDefinition(sql, parameters, cancellationToken: ct));

        if (updated != null && request.TargetPercentage != null)
        {
            // Update total target percentage for the plan
            await UpdatePlanTotalTargetPercentageAsync(target.PlanId, ct);
        }

        return updated;
    }

    public async Task<bool> DeleteAllocationTargetAsync(Guid targetId, CancellationToken ct)
    {
        // First get the target to know the plan ID
        var target = await GetSingleAllocationTargetAsync(targetId, ct);
        if (target is null) return false;

        const string sql = """
            delete from trading.allocation_targets
            where target_id = @targetId;
            """;

        await using var conn = _connectionFactory();
        var affected = await conn.ExecuteAsync(
            new CommandDefinition(sql, new { targetId }, cancellationToken: ct));

        if (affected > 0)
        {
            // Update total target percentage for the plan
            await UpdatePlanTotalTargetPercentageAsync(target.PlanId, ct);
        }

        return affected > 0;
    }

    public async Task<IReadOnlyList<AllocationTargetDto>> GetAllocationTargetsAsync(Guid planId, CancellationToken ct)
    {
        const string sql = """
            select
                target_id as TargetId,
                plan_id as PlanId,
                category as Category,
                symbol as Symbol,
                target_percentage as TargetPercentage,
                min_percentage as MinPercentage,
                max_percentage as MaxPercentage,
                current_percentage as CurrentPercentage,
                deviation as Deviation,
                notes as Notes,
                created_at as CreatedAt,
                updated_at as UpdatedAt
            from trading.allocation_targets
            where plan_id = @planId
            order by category, symbol nulls first;
            """;

        await using var conn = _connectionFactory();
        var rows = await conn.QueryAsync<AllocationTargetDto>(
            new CommandDefinition(sql, new { planId }, cancellationToken: ct));
        return rows.ToList();
    }

    public async Task<AllocationAnalysisDto> RunAllocationAnalysisAsync(Guid planId, RunAllocationAnalysisRequest request, CancellationToken ct)
    {
        // Get the plan and its targets
        var plan = await GetAllocationPlanAsync(planId, ct);
        if (plan is null) throw new InvalidOperationException($"Allocation plan {planId} not found");

        var targets = await GetAllocationTargetsAsync(planId, ct);
        if (targets.Count == 0)
        {
            throw new InvalidOperationException($"Allocation plan {planId} has no targets");
        }

        // Get current portfolio positions and valuation
        var positions = await GetPositionsAsync(plan.PortfolioId, ct);

        // For now, we'll use a simplified analysis
        // In a full implementation, we would:
        // 1. Get market quotes for all symbols
        // 2. Calculate current portfolio value
        // 3. Map positions to allocation categories
        // 4. Calculate current percentage for each target
        // 5. Calculate deviations
        // 6. Generate recommendations

        var analysisDate = request.AnalysisDate ?? DateTimeOffset.UtcNow;
        var totalValue = 1000000m; // Placeholder - would calculate from positions

        // Calculate placeholder analysis
        var targetAllocations = new List<AllocationTargetAnalysisDto>();
        decimal totalDeviation = 0m;

        for (int i = 0; i < targets.Count; i++)
        {
            var target = targets[i];
            var currentPercentage = 10m + (i * 5m); // Placeholder
            var currentValue = totalValue * currentPercentage / 100m;
            var targetValue = totalValue * target.TargetPercentage / 100m;
            var deviation = currentPercentage - target.TargetPercentage;
            var deviationAmount = currentValue - targetValue;

            totalDeviation += Math.Abs(deviation);

            targetAllocations.Add(new AllocationTargetAnalysisDto
            {
                TargetId = target.TargetId,
                Category = target.Category,
                Symbol = target.Symbol,
                TargetPercentage = target.TargetPercentage,
                CurrentPercentage = currentPercentage,
                CurrentValue = currentValue,
                TargetValue = targetValue,
                Deviation = deviation,
                DeviationAmount = deviationAmount,
                IsWithinBounds = true, // Placeholder
                RebalancePriority = i + 1
            });
        }

        var toleranceThreshold = 5.0m; // Default 5%
        var isWithinTolerance = totalDeviation <= toleranceThreshold;

        // Generate recommendations if requested
        IReadOnlyList<AllocationRecommendationDto>? recommendations = null;
        if (request.IncludeRecommendations)
        {
            recommendations = GenerateRecommendations(targetAllocations, totalValue);
        }

        // Store analysis in database
        const string sql = """
            insert into trading.allocation_analyses (plan_id, analysis_date, total_portfolio_value, currency, total_deviation, is_within_tolerance, tolerance_threshold, recommendations_json, created_at)
            values (@planId, @analysisDate, @totalPortfolioValue, @currency, @totalDeviation, @isWithinTolerance, @toleranceThreshold, @recommendationsJson, now())
            returning
                analysis_id as AnalysisId,
                plan_id as PlanId,
                analysis_date as AnalysisDate,
                total_portfolio_value as TotalPortfolioValue,
                currency as Currency,
                total_deviation as TotalDeviation,
                is_within_tolerance as IsWithinTolerance,
                tolerance_threshold as ToleranceThreshold,
                created_at as CreatedAt;
            """;

        await using var conn = _connectionFactory();
        var analysis = await conn.QuerySingleAsync<AllocationAnalysisDto>(
            new CommandDefinition(sql, new
            {
                planId,
                analysisDate,
                totalPortfolioValue = totalValue,
                currency = "USD",
                totalDeviation,
                isWithinTolerance,
                toleranceThreshold,
                recommendationsJson = recommendations != null
                    ? System.Text.Json.JsonSerializer.Serialize(recommendations)
                    : null
            }, cancellationToken: ct));

        // We need to set the target allocations and recommendations manually
        // since they're not part of the database query result
        var analysisDto = new AllocationAnalysisDto
        {
            AnalysisId = analysis.AnalysisId,
            PlanId = analysis.PlanId,
            AnalysisDate = analysis.AnalysisDate,
            TotalPortfolioValue = analysis.TotalPortfolioValue,
            Currency = analysis.Currency,
            TotalDeviation = analysis.TotalDeviation,
            IsWithinTolerance = analysis.IsWithinTolerance,
            ToleranceThreshold = analysis.ToleranceThreshold,
            CreatedAt = analysis.CreatedAt,
            TargetAllocations = targetAllocations,
            RecommendedActions = recommendations
        };

        return analysisDto;
    }

    public async Task<AllocationAnalysisDto?> GetAllocationAnalysisAsync(Guid analysisId, CancellationToken ct)
    {
        const string sql = """
            select
                analysis_id as AnalysisId,
                plan_id as PlanId,
                analysis_date as AnalysisDate,
                total_portfolio_value as TotalPortfolioValue,
                currency as Currency,
                total_deviation as TotalDeviation,
                is_within_tolerance as IsWithinTolerance,
                tolerance_threshold as ToleranceThreshold,
                recommendations_json as RecommendationsJson,
                created_at as CreatedAt
            from trading.allocation_analyses
            where analysis_id = @analysisId;
            """;

        await using var conn = _connectionFactory();
        var analysis = await conn.QuerySingleOrDefaultAsync<AllocationAnalysisDto>(
            new CommandDefinition(sql, new { analysisId }, cancellationToken: ct));

        if (analysis == null) return null;

        // Deserialize recommendations if present
        if (!string.IsNullOrEmpty(analysis.RecommendationsJson))
        {
            try
            {
                analysis.RecommendedActions = System.Text.Json.JsonSerializer.Deserialize<IReadOnlyList<AllocationRecommendationDto>>(analysis.RecommendationsJson);
            }
            catch
            {
                // If deserialization fails, leave as null
                analysis.RecommendedActions = null;
            }
        }

        // Get target allocations for this analysis (we would need a separate table for this in a full implementation)
        // For now, return with empty target allocations
        analysis.TargetAllocations = Array.Empty<AllocationTargetAnalysisDto>();

        return analysis;
    }

    public async Task<IReadOnlyList<AllocationAnalysisDto>> GetAllocationAnalysesAsync(AllocationAnalysisQuery query, CancellationToken ct)
    {
        var sb = new StringBuilder();
        sb.AppendLine("""
            select
                analysis_id as AnalysisId,
                plan_id as PlanId,
                analysis_date as AnalysisDate,
                total_portfolio_value as TotalPortfolioValue,
                currency as Currency,
                total_deviation as TotalDeviation,
                is_within_tolerance as IsWithinTolerance,
                tolerance_threshold as ToleranceThreshold,
                recommendations_json as RecommendationsJson,
                created_at as CreatedAt
            from trading.allocation_analyses
            where plan_id = @planId
            """);

        var args = new DynamicParameters();
        args.Add("planId", query.PlanId);

        if (query.FromDate is not null)
        {
            sb.AppendLine("  and analysis_date >= @fromDate");
            args.Add("fromDate", query.FromDate);
        }

        if (query.ToDate is not null)
        {
            sb.AppendLine("  and analysis_date <= @toDate");
            args.Add("toDate", query.ToDate);
        }

        sb.AppendLine("order by analysis_date desc");
        sb.AppendLine("limit @limit offset @offset");

        var limit = Math.Clamp(query.PageSize, 1, 100);
        var offset = Math.Max(0, (query.Page - 1) * limit);
        args.Add("limit", limit);
        args.Add("offset", offset);

        await using var conn = _connectionFactory();
        var rows = await conn.QueryAsync<AllocationAnalysisDto>(
            new CommandDefinition(sb.ToString(), args, cancellationToken: ct));

        var analyses = rows.ToList();

        // Deserialize recommendations for each analysis
        foreach (var analysis in analyses)
        {
            if (!string.IsNullOrEmpty(analysis.RecommendationsJson))
            {
                try
                {
                    analysis.RecommendedActions = System.Text.Json.JsonSerializer.Deserialize<IReadOnlyList<AllocationRecommendationDto>>(analysis.RecommendationsJson);
                }
                catch
                {
                    analysis.RecommendedActions = null;
                }
            }
            // Target allocations would be empty in this simplified implementation
            analysis.TargetAllocations = Array.Empty<AllocationTargetAnalysisDto>();
        }

        return analyses;
    }

    // Helper methods
    private async Task<AllocationTargetDto?> GetSingleAllocationTargetAsync(Guid targetId, CancellationToken ct)
    {
        const string sql = """
            select
                target_id as TargetId,
                plan_id as PlanId,
                category as Category,
                symbol as Symbol,
                target_percentage as TargetPercentage,
                min_percentage as MinPercentage,
                max_percentage as MaxPercentage,
                current_percentage as CurrentPercentage,
                deviation as Deviation,
                notes as Notes,
                created_at as CreatedAt,
                updated_at as UpdatedAt
            from trading.allocation_targets
            where target_id = @targetId;
            """;

        await using var conn = _connectionFactory();
        return await conn.QuerySingleOrDefaultAsync<AllocationTargetDto>(
            new CommandDefinition(sql, new { targetId }, cancellationToken: ct));
    }

    private async Task UpdatePlanTotalTargetPercentageAsync(Guid planId, CancellationToken ct)
    {
        const string sql = """
            update trading.allocation_plans
            set total_target_percentage = (
                select coalesce(sum(target_percentage), 0.0)
                from trading.allocation_targets
                where plan_id = @planId
            ),
            updated_at = now()
            where plan_id = @planId;
            """;

        await using var conn = _connectionFactory();
        await conn.ExecuteAsync(
            new CommandDefinition(sql, new { planId }, cancellationToken: ct));
    }

    private async Task<IReadOnlyList<AllocationTargetDto>> GetAllocationTargetsAsync(List<Guid> planIds, CancellationToken ct)
    {
        if (planIds.Count == 0) return Array.Empty<AllocationTargetDto>();

        const string sql = """
            select
                target_id as TargetId,
                plan_id as PlanId,
                category as Category,
                symbol as Symbol,
                target_percentage as TargetPercentage,
                min_percentage as MinPercentage,
                max_percentage as MaxPercentage,
                current_percentage as CurrentPercentage,
                deviation as Deviation,
                notes as Notes,
                created_at as CreatedAt,
                updated_at as UpdatedAt
            from trading.allocation_targets
            where plan_id = any(@planIds)
            order by plan_id, category, symbol nulls first;
            """;

        await using var conn = _connectionFactory();
        var rows = await conn.QueryAsync<AllocationTargetDto>(
            new CommandDefinition(sql, new { planIds = planIds.ToArray() }, cancellationToken: ct));
        return rows.ToList();
    }

    private IReadOnlyList<AllocationRecommendationDto> GenerateRecommendations(
        List<AllocationTargetAnalysisDto> targetAllocations, decimal totalValue)
    {
        var recommendations = new List<AllocationRecommendationDto>();

        foreach (var allocation in targetAllocations.OrderByDescending(a => Math.Abs(a.Deviation)))
        {
            if (Math.Abs(allocation.Deviation) < 1.0m) // Less than 1% deviation
            {
                recommendations.Add(new AllocationRecommendationDto
                {
                    Action = "HOLD",
                    Category = allocation.Category,
                    Symbol = allocation.Symbol,
                    CurrentPercentage = allocation.CurrentPercentage,
                    TargetPercentage = allocation.TargetPercentage,
                    Amount = 0m,
                    Percentage = 0m,
                    EstimatedCost = 0m,
                    Priority = 3,
                    Notes = "Within acceptable deviation range"
                });
            }
            else if (allocation.Deviation > 0) // Over-allocated
            {
                var reductionAmount = Math.Abs(allocation.DeviationAmount);
                recommendations.Add(new AllocationRecommendationDto
                {
                    Action = "SELL",
                    Category = allocation.Category,
                    Symbol = allocation.Symbol,
                    CurrentPercentage = allocation.CurrentPercentage,
                    TargetPercentage = allocation.TargetPercentage,
                    Amount = reductionAmount,
                    Percentage = allocation.Deviation,
                    EstimatedCost = reductionAmount * 0.99m, // Assume 1% transaction cost
                    Priority = 1,
                    Notes = $"Reduce {allocation.Deviation:F2}% to reach target"
                });
            }
            else // Under-allocated
            {
                var additionAmount = Math.Abs(allocation.DeviationAmount);
                recommendations.Add(new AllocationRecommendationDto
                {
                    Action = "BUY",
                    Category = allocation.Category,
                    Symbol = allocation.Symbol,
                    CurrentPercentage = allocation.CurrentPercentage,
                    TargetPercentage = allocation.TargetPercentage,
                    Amount = additionAmount,
                    Percentage = Math.Abs(allocation.Deviation),
                    EstimatedCost = additionAmount * 1.01m, // Assume 1% transaction cost
                    Priority = 2,
                    Notes = $"Increase {Math.Abs(allocation.Deviation):F2}% to reach target"
                });
            }
        }

        return recommendations;
    }

    // Fund Certificate Management - Use injected CertificateRepository
    public async Task<CertificateTypeDto> CreateCertificateTypeAsync(CreateCertificateTypeRequest request, CancellationToken ct)
    {
        return await _certificateRepository.CreateCertificateTypeAsync(request, ct);
    }

    public async Task<CertificateTypeDto?> GetCertificateTypeAsync(Guid typeId, CancellationToken ct)
    {
        return await _certificateRepository.GetCertificateTypeAsync(typeId, ct);
    }

    public async Task<CertificateTypeDto?> UpdateCertificateTypeAsync(Guid typeId, UpdateCertificateTypeRequest request, CancellationToken ct)
    {
        return await _certificateRepository.UpdateCertificateTypeAsync(typeId, request, ct);
    }

    public async Task<IReadOnlyList<CertificateTypeDto>> GetCertificateTypesAsync(CertificateTypeQuery query, CancellationToken ct)
    {
        return await _certificateRepository.GetCertificateTypesAsync(query, ct);
    }

    public async Task<CertificateBalanceDto?> GetCertificateBalanceAsync(Guid portfolioId, Guid certificateTypeId, CancellationToken ct)
    {
        return await _certificateRepository.GetCertificateBalanceAsync(portfolioId, certificateTypeId, ct);
    }

    public async Task<IReadOnlyList<CertificateBalanceDto>> GetCertificateBalancesByPortfolioAsync(Guid portfolioId, CancellationToken ct)
    {
        return await _certificateRepository.GetCertificateBalancesByPortfolioAsync(portfolioId, ct);
    }

    public async Task<CertificateBalanceDto?> AdjustCertificateBalanceAsync(
        Guid portfolioId, Guid certificateTypeId, AdjustCertificateBalanceRequest request, string actor, CancellationToken ct)
    {
        return await _certificateRepository.AdjustCertificateBalanceAsync(portfolioId, certificateTypeId, request, actor, ct);
    }

    public async Task<CertificateTransferDto> CreateCertificateTransferAsync(CreateCertificateTransferRequest request, string actor, CancellationToken ct)
    {
        return await _certificateRepository.CreateCertificateTransferAsync(request, actor, ct);
    }

    public async Task<CertificateTransferDto?> GetCertificateTransferAsync(Guid transferId, CancellationToken ct)
    {
        return await _certificateRepository.GetCertificateTransferAsync(transferId, ct);
    }

    public async Task<CertificateTransferDto?> UpdateCertificateTransferAsync(Guid transferId, UpdateCertificateTransferRequest request, CancellationToken ct)
    {
        return await _certificateRepository.UpdateCertificateTransferAsync(transferId, request, ct);
    }

    public async Task<CertificateTransferDto?> SubmitCertificateTransferAsync(Guid transferId, string actor, SubmitTransferRequest request, CancellationToken ct)
    {
        return await _certificateRepository.SubmitCertificateTransferAsync(transferId, actor, request, ct);
    }

    public async Task<CertificateTransferDto?> ApproveCertificateTransferAsync(Guid transferId, string actor, ApproveTransferRequest request, CancellationToken ct)
    {
        return await _certificateRepository.ApproveCertificateTransferAsync(transferId, actor, request, ct);
    }

    public async Task<CertificateTransferDto?> RejectCertificateTransferAsync(Guid transferId, string actor, RejectTransferRequest request, CancellationToken ct)
    {
        return await _certificateRepository.RejectCertificateTransferAsync(transferId, actor, request, ct);
    }

    public async Task<CertificateTransferDto?> SettleCertificateTransferAsync(Guid transferId, string actor, SettleTransferRequest request, CancellationToken ct)
    {
        return await _certificateRepository.SettleCertificateTransferAsync(transferId, actor, request, ct);
    }

    public async Task<CertificateTransferDto?> CancelCertificateTransferAsync(Guid transferId, string actor, CancelTransferRequest request, CancellationToken ct)
    {
        return await _certificateRepository.CancelCertificateTransferAsync(transferId, actor, request, ct);
    }

    public async Task<IReadOnlyList<CertificateTransferDto>> GetCertificateTransfersAsync(CertificateTransferQuery query, CancellationToken ct)
    {
        return await _certificateRepository.GetCertificateTransfersAsync(query, ct);
    }

    public async Task<IReadOnlyList<TransferStatusHistoryDto>> GetCertificateTransferHistoryAsync(Guid transferId, CancellationToken ct)
    {
        return await _certificateRepository.GetCertificateTransferHistoryAsync(transferId, ct);
    }

    // Venue Management
    public async Task<VenueDto> CreateVenueAsync(CreateVenueRequest request, string? actor, CancellationToken ct)
    {
        const string sql = """
            insert into trading.venue_connections 
                (venue_id, venue_name, venue_type, base_url, api_key, secret_key, api_version, 
                 is_active, connection_status, rate_limit_per_minute, created_by, created_at, updated_at)
            values 
                (gen_random_uuid(), @venueName, @venueType, @baseUrl, @apiKey, @secretKey, @apiVersion,
                 @isActive, @connectionStatus, @rateLimitPerMinute, @createdBy, now(), now())
            returning
                venue_id as VenueId,
                venue_name as VenueName,
                venue_type as VenueType,
                base_url as BaseUrl,
                api_version as ApiVersion,
                is_active as IsActive,
                connection_status as ConnectionStatus,
                last_connected_at as LastConnectedAt,
                last_error_at as LastErrorAt,
                last_error_message as LastErrorMessage,
                rate_limit_per_minute as RateLimitPerMinute,
                created_at as CreatedAt,
                updated_at as UpdatedAt,
                created_by as CreatedBy,
                updated_by as UpdatedBy;
            """;

        await using var conn = _connectionFactory();
        var created = await conn.QuerySingleAsync<VenueDto>(
            new CommandDefinition(sql, new
            {
                venueName = request.VenueName,
                venueType = request.VenueType.ToString(),
                baseUrl = request.BaseUrl,
                apiKey = request.ApiKey,
                secretKey = request.SecretKey,
                apiVersion = request.ApiVersion,
                isActive = request.IsActive,
                connectionStatus = ConnectionStatus.Disconnected.ToString(),
                rateLimitPerMinute = request.RateLimitPerMinute,
                createdBy = actor
            }, cancellationToken: ct));

        return created;
    }

    public async Task<VenueDto?> GetVenueAsync(Guid venueId, CancellationToken ct)
    {
        const string sql = """
            select
                venue_id as VenueId,
                venue_name as VenueName,
                venue_type as VenueType,
                base_url as BaseUrl,
                api_version as ApiVersion,
                is_active as IsActive,
                connection_status as ConnectionStatus,
                last_connected_at as LastConnectedAt,
                last_error_at as LastErrorAt,
                last_error_message as LastErrorMessage,
                rate_limit_per_minute as RateLimitPerMinute,
                created_at as CreatedAt,
                updated_at as UpdatedAt,
                created_by as CreatedBy,
                updated_by as UpdatedBy
            from trading.venue_connections
            where venue_id = @venueId;
            """;

        await using var conn = _connectionFactory();
        var venue = await conn.QuerySingleOrDefaultAsync<VenueDto>(
            new CommandDefinition(sql, new { venueId }, cancellationToken: ct));

        return venue;
    }

    public async Task<VenueDto?> UpdateVenueAsync(Guid venueId, UpdateVenueRequest request, CancellationToken ct)
    {
        var updates = new List<string>();
        var parameters = new DynamicParameters();
        parameters.Add("venueId", venueId);

        if (request.VenueName is not null)
        {
            updates.Add("venue_name = @venueName");
            parameters.Add("venueName", request.VenueName);
        }
        if (request.VenueType is not null)
        {
            updates.Add("venue_type = @venueType");
            parameters.Add("venueType", request.VenueType.Value.ToString());
        }
        if (request.BaseUrl is not null)
            updates.Add("base_url = @baseUrl");
        if (request.ApiKey is not null)
            updates.Add("api_key = @apiKey");
        if (request.SecretKey is not null)
            updates.Add("secret_key = @secretKey");
        if (request.ApiVersion is not null)
            updates.Add("api_version = @apiVersion");
        if (request.RateLimitPerMinute is not null)
        {
            updates.Add("rate_limit_per_minute = @rateLimitPerMinute");
            parameters.Add("rateLimitPerMinute", request.RateLimitPerMinute.Value);
        }
        if (request.IsActive is not null)
        {
            updates.Add("is_active = @isActive");
            parameters.Add("isActive", request.IsActive.Value);
        }
        if (request.ConnectionStatus is not null)
        {
            updates.Add("connection_status = @connectionStatus");
            parameters.Add("connectionStatus", request.ConnectionStatus.Value.ToString());
        }

        if (updates.Count == 0)
            return await GetVenueAsync(venueId, ct);

        updates.Add("updated_at = now()");

        var sql = $"""
            update trading.venue_connections
            set {string.Join(", ", updates)}
            where venue_id = @venueId
            returning
                venue_id as VenueId,
                venue_name as VenueName,
                venue_type as VenueType,
                base_url as BaseUrl,
                api_version as ApiVersion,
                is_active as IsActive,
                connection_status as ConnectionStatus,
                last_connected_at as LastConnectedAt,
                last_error_at as LastErrorAt,
                last_error_message as LastErrorMessage,
                rate_limit_per_minute as RateLimitPerMinute,
                created_at as CreatedAt,
                updated_at as UpdatedAt,
                created_by as CreatedBy,
                updated_by as UpdatedBy;
            """;

        await using var conn = _connectionFactory();
        var updated = await conn.QuerySingleOrDefaultAsync<VenueDto>(
            new CommandDefinition(sql, parameters, cancellationToken: ct));

        return updated;
    }

    public async Task<bool> DeleteVenueAsync(Guid venueId, CancellationToken ct)
    {
        const string sql = """
            delete from trading.venue_connections
            where venue_id = @venueId;
            """;

        await using var conn = _connectionFactory();
        var affected = await conn.ExecuteAsync(
            new CommandDefinition(sql, new { venueId }, cancellationToken: ct));

        return affected > 0;
    }

    public async Task<IReadOnlyList<VenueDto>> GetVenuesAsync(VenueQuery query, CancellationToken ct)
    {
        var whereClauses = new List<string>();
        var parameters = new DynamicParameters();

        if (query.VenueType is not null)
        {
            whereClauses.Add("venue_type = @venueType");
            parameters.Add("venueType", query.VenueType.Value.ToString());
        }
        if (query.IsActive is not null)
        {
            whereClauses.Add("is_active = @isActive");
            parameters.Add("isActive", query.IsActive.Value);
        }
        if (query.ConnectionStatus is not null)
        {
            whereClauses.Add("connection_status = @connectionStatus");
            parameters.Add("connectionStatus", query.ConnectionStatus.Value.ToString());
        }

        var whereSql = whereClauses.Count > 0 ? $"where {string.Join(" and ", whereClauses)}" : "";

        var sql = $"""
            select
                venue_id as VenueId,
                venue_name as VenueName,
                venue_type as VenueType,
                base_url as BaseUrl,
                api_version as ApiVersion,
                is_active as IsActive,
                connection_status as ConnectionStatus,
                last_connected_at as LastConnectedAt,
                last_error_at as LastErrorAt,
                last_error_message as LastErrorMessage,
                rate_limit_per_minute as RateLimitPerMinute,
                created_at as CreatedAt,
                updated_at as UpdatedAt,
                created_by as CreatedBy,
                updated_by as UpdatedBy
            from trading.venue_connections
            {whereSql}
            order by created_at desc
            limit @pageSize offset @offset;
            """;

        parameters.Add("pageSize", query.PageSize);
        parameters.Add("offset", (query.Page - 1) * query.PageSize);

        await using var conn = _connectionFactory();
        var venues = await conn.QueryAsync<VenueDto>(
            new CommandDefinition(sql, parameters, cancellationToken: ct));

        return venues.ToList();
    }

    public async Task<VenueConnectionStatusDto?> GetVenueConnectionStatusAsync(Guid venueId, CancellationToken ct)
    {
        const string sql = """
            select
                venue_id as VenueId,
                venue_name as VenueName,
                connection_status as ConnectionStatus,
                last_connected_at as LastConnectedAt,
                last_error_at as LastErrorAt,
                last_error_message as LastErrorMessage,
                is_active as IsActive,
                case 
                    when is_active = true and connection_status = 'Disconnected' then true
                    else false
                end as CanConnect,
                case 
                    when connection_status = 'Error' then 'Check configuration and try reconnecting'
                    when is_active = false then 'Venue is disabled. Enable first.'
                    when connection_status = 'Disconnected' then 'Ready to connect'
                    else null
                end as RecommendedAction
            from trading.venue_connections
            where venue_id = @venueId;
            """;

        await using var conn = _connectionFactory();
        var status = await conn.QuerySingleOrDefaultAsync<VenueConnectionStatusDto>(
            new CommandDefinition(sql, new { venueId }, cancellationToken: ct));

        return status;
    }

    public async Task<TestVenueConnectionResponse> TestVenueConnectionAsync(Guid venueId, TestVenueConnectionRequest request, CancellationToken ct)
    {
        // For now, return a mock response
        // In a real implementation, this would actually test the connection
        var response = new TestVenueConnectionResponse(
            Success: true,
            ConnectionStatus: ConnectionStatus.Connected,
            Message: "Connection test successful (mock)",
            ResponseTimeMs: 150,
            TestedAt: DateTimeOffset.UtcNow);

        return response;
    }

    public async Task<VenueDto?> UpdateVenueConnectionStatusAsync(Guid venueId, ConnectionStatus connectionStatus, string? errorMessage, CancellationToken ct)
    {
        const string sql = """
            update trading.venue_connections
            set 
                connection_status = @connectionStatus,
                last_error_message = @errorMessage,
                last_connected_at = case when @connectionStatus = 'Connected' then now() else last_connected_at end,
                last_error_at = case when @connectionStatus = 'Error' then now() else last_error_at end,
                updated_at = now()
            where venue_id = @venueId
            returning
                venue_id as VenueId,
                venue_name as VenueName,
                venue_type as VenueType,
                base_url as BaseUrl,
                api_version as ApiVersion,
                is_active as IsActive,
                connection_status as ConnectionStatus,
                last_connected_at as LastConnectedAt,
                last_error_at as LastErrorAt,
                last_error_message as LastErrorMessage,
                rate_limit_per_minute as RateLimitPerMinute,
                created_at as CreatedAt,
                updated_at as UpdatedAt,
                created_by as CreatedBy,
                updated_by as UpdatedBy;
            """;

        await using var conn = _connectionFactory();
        var updated = await conn.QuerySingleOrDefaultAsync<VenueDto>(
            new CommandDefinition(sql, new
            {
                venueId,
                connectionStatus = connectionStatus.ToString(),
                errorMessage
            }, cancellationToken: ct));

        return updated;
    }

    // External Order Mapping
    public async Task<ExternalOrderMappingDto> CreateExternalOrderMappingAsync(CreateExternalOrderMappingRequest request, CancellationToken ct)
    {
        const string sql = """
            insert into trading.external_order_mappings 
                (mapping_id, order_id, venue_id, external_order_id, external_order_reference, status_sync_status, created_at, updated_at)
            values 
                (gen_random_uuid(), @orderId, @venueId, @externalOrderId, @externalOrderReference, @statusSyncStatus, now(), now())
            returning
                mapping_id as MappingId,
                order_id as OrderId,
                venue_id as VenueId,
                external_order_id as ExternalOrderId,
                external_order_reference as ExternalOrderReference,
                status_sync_status as StatusSyncStatus,
                last_synced_at as LastSyncedAt,
                last_sync_error as LastSyncError,
                created_at as CreatedAt,
                updated_at as UpdatedAt;
            """;

        await using var conn = _connectionFactory();
        var mapping = await conn.QuerySingleAsync<ExternalOrderMappingDto>(
            new CommandDefinition(sql, new
            {
                orderId = request.OrderId,
                venueId = request.VenueId,
                externalOrderId = request.ExternalOrderId,
                externalOrderReference = request.ExternalOrderReference,
                statusSyncStatus = StatusSyncStatus.Pending.ToString()
            }, cancellationToken: ct));

        // Need to join with venue name - we'll update after creation
        mapping = await GetExternalOrderMappingAsync(mapping.MappingId, ct) ?? mapping;
        return mapping;
    }

    public async Task<ExternalOrderMappingDto?> GetExternalOrderMappingAsync(Guid mappingId, CancellationToken ct)
    {
        const string sql = """
            select
                m.mapping_id as MappingId,
                m.order_id as OrderId,
                m.venue_id as VenueId,
                v.venue_name as VenueName,
                m.external_order_id as ExternalOrderId,
                m.external_order_reference as ExternalOrderReference,
                m.status_sync_status as StatusSyncStatus,
                m.last_synced_at as LastSyncedAt,
                m.last_sync_error as LastSyncError,
                m.created_at as CreatedAt,
                m.updated_at as UpdatedAt
            from trading.external_order_mappings m
            left join trading.venue_connections v on m.venue_id = v.venue_id
            where m.mapping_id = @mappingId;
            """;

        await using var conn = _connectionFactory();
        var mapping = await conn.QuerySingleOrDefaultAsync<ExternalOrderMappingDto>(
            new CommandDefinition(sql, new { mappingId }, cancellationToken: ct));

        return mapping;
    }

    public async Task<ExternalOrderMappingDto?> GetExternalOrderMappingByExternalIdAsync(Guid venueId, string externalOrderId, CancellationToken ct)
    {
        const string sql = """
            select
                m.mapping_id as MappingId,
                m.order_id as OrderId,
                m.venue_id as VenueId,
                v.venue_name as VenueName,
                m.external_order_id as ExternalOrderId,
                m.external_order_reference as ExternalOrderReference,
                m.status_sync_status as StatusSyncStatus,
                m.last_synced_at as LastSyncedAt,
                m.last_sync_error as LastSyncError,
                m.created_at as CreatedAt,
                m.updated_at as UpdatedAt
            from trading.external_order_mappings m
            left join trading.venue_connections v on m.venue_id = v.venue_id
            where m.venue_id = @venueId and m.external_order_id = @externalOrderId;
            """;

        await using var conn = _connectionFactory();
        var mapping = await conn.QuerySingleOrDefaultAsync<ExternalOrderMappingDto>(
            new CommandDefinition(sql, new { venueId, externalOrderId }, cancellationToken: ct));

        return mapping;
    }

    public async Task<ExternalOrderMappingDto?> UpdateExternalOrderMappingAsync(Guid mappingId, UpdateExternalOrderMappingRequest request, CancellationToken ct)
    {
        var updates = new List<string>();
        var parameters = new DynamicParameters();
        parameters.Add("mappingId", mappingId);

        if (request.ExternalOrderReference is not null)
        {
            updates.Add("external_order_reference = @externalOrderReference");
            parameters.Add("externalOrderReference", request.ExternalOrderReference);
        }
        if (request.StatusSyncStatus is not null)
        {
            updates.Add("status_sync_status = @statusSyncStatus");
            parameters.Add("statusSyncStatus", request.StatusSyncStatus.Value.ToString());
        }

        if (updates.Count == 0)
            return await GetExternalOrderMappingAsync(mappingId, ct);

        updates.Add("updated_at = now()");

        var sql = $"""
            update trading.external_order_mappings
            set {string.Join(", ", updates)}
            where mapping_id = @mappingId
            returning
                mapping_id as MappingId,
                order_id as OrderId,
                venue_id as VenueId,
                external_order_id as ExternalOrderId,
                external_order_reference as ExternalOrderReference,
                status_sync_status as StatusSyncStatus,
                last_synced_at as LastSyncedAt,
                last_sync_error as LastSyncError,
                created_at as CreatedAt,
                updated_at as UpdatedAt;
            """;

        await using var conn = _connectionFactory();
        var updated = await conn.QuerySingleOrDefaultAsync<ExternalOrderMappingDto>(
            new CommandDefinition(sql, parameters, cancellationToken: ct));

        // Need to join with venue name
        if (updated is not null)
            updated = await GetExternalOrderMappingAsync(mappingId, ct) ?? updated;

        return updated;
    }

    public async Task<bool> DeleteExternalOrderMappingAsync(Guid mappingId, CancellationToken ct)
    {
        const string sql = """
            delete from trading.external_order_mappings
            where mapping_id = @mappingId;
            """;

        await using var conn = _connectionFactory();
        var affected = await conn.ExecuteAsync(
            new CommandDefinition(sql, new { mappingId }, cancellationToken: ct));

        return affected > 0;
    }

    public async Task<IReadOnlyList<ExternalOrderMappingDto>> GetExternalOrderMappingsAsync(ExternalOrderMappingQuery query, CancellationToken ct)
    {
        var whereClauses = new List<string>();
        var parameters = new DynamicParameters();

        if (query.OrderId is not null)
        {
            whereClauses.Add("m.order_id = @orderId");
            parameters.Add("orderId", query.OrderId.Value);
        }
        if (query.VenueId is not null)
        {
            whereClauses.Add("m.venue_id = @venueId");
            parameters.Add("venueId", query.VenueId.Value);
        }
        if (query.StatusSyncStatus is not null)
        {
            whereClauses.Add("m.status_sync_status = @statusSyncStatus");
            parameters.Add("statusSyncStatus", query.StatusSyncStatus.Value.ToString());
        }

        var whereSql = whereClauses.Count > 0 ? $"where {string.Join(" and ", whereClauses)}" : "";

        var sql = $"""
            select
                m.mapping_id as MappingId,
                m.order_id as OrderId,
                m.venue_id as VenueId,
                v.venue_name as VenueName,
                m.external_order_id as ExternalOrderId,
                m.external_order_reference as ExternalOrderReference,
                m.status_sync_status as StatusSyncStatus,
                m.last_synced_at as LastSyncedAt,
                m.last_sync_error as LastSyncError,
                m.created_at as CreatedAt,
                m.updated_at as UpdatedAt
            from trading.external_order_mappings m
            left join trading.venue_connections v on m.venue_id = v.venue_id
            {whereSql}
            order by m.created_at desc
            limit @pageSize offset @offset;
            """;

        parameters.Add("pageSize", query.PageSize);
        parameters.Add("offset", (query.Page - 1) * query.PageSize);

        await using var conn = _connectionFactory();
        var mappings = await conn.QueryAsync<ExternalOrderMappingDto>(
            new CommandDefinition(sql, parameters, cancellationToken: ct));

        return mappings.ToList();
    }

    public async Task<SyncExternalOrderStatusResponse> SyncExternalOrderStatusAsync(Guid mappingId, SyncExternalOrderStatusRequest request, CancellationToken ct)
    {
        // For now, return a mock response
        // In a real implementation, this would call the venue API
        var response = new SyncExternalOrderStatusResponse(
            Success: true,
            MappingId: mappingId,
            OrderId: Guid.NewGuid(),
            ExternalOrderId: "EXT12345",
            StatusSyncStatus: StatusSyncStatus.Synced,
            NewStatus: "Filled",
            Message: "Status synced successfully (mock)",
            SyncedAt: DateTimeOffset.UtcNow);

        return response;
    }

    public async Task<BatchSyncExternalOrdersResponse> BatchSyncExternalOrdersAsync(BatchSyncExternalOrdersRequest request, CancellationToken ct)
    {
        // For now, return a mock response
        var results = new List<SyncExternalOrderStatusResponse>();
        foreach (var mappingId in request.MappingIds)
        {
            results.Add(new SyncExternalOrderStatusResponse(
                Success: true,
                MappingId: mappingId,
                OrderId: Guid.NewGuid(),
                ExternalOrderId: $"EXT{mappingId.ToString()[..8]}",
                StatusSyncStatus: StatusSyncStatus.Synced,
                NewStatus: "Filled",
                Message: "Batch sync successful (mock)",
                SyncedAt: DateTimeOffset.UtcNow));
        }

        var response = new BatchSyncExternalOrdersResponse(
            TotalProcessed: request.MappingIds.Count,
            Successful: request.MappingIds.Count,
            Failed: 0,
            Results: results,
            StartedAt: DateTimeOffset.UtcNow.AddSeconds(-5),
            CompletedAt: DateTimeOffset.UtcNow);

        return response;
    }

    // Order Status Updates
    public async Task<OrderStatusUpdateDto> CreateOrderStatusUpdateAsync(CreateOrderStatusUpdateRequest request, CancellationToken ct)
    {
        const string sql = """
            insert into trading.order_status_updates 
                (update_id, order_id, external_order_id, venue_id, status, external_status, status_reason,
                 filled_quantity, remaining_quantity, average_price, update_source, received_at, raw_update_data)
            values 
                (gen_random_uuid(), @orderId, @externalOrderId, @venueId, @status, @externalStatus, @statusReason,
                 @filledQuantity, @remainingQuantity, @averagePrice, @updateSource, @receivedAt, @rawUpdateData)
            returning
                update_id as UpdateId,
                order_id as OrderId,
                external_order_id as ExternalOrderId,
                venue_id as VenueId,
                status as Status,
                external_status as ExternalStatus,
                status_reason as StatusReason,
                filled_quantity as FilledQuantity,
                remaining_quantity as RemainingQuantity,
                average_price as AveragePrice,
                update_source as UpdateSource,
                received_at as ReceivedAt,
                processed_at as ProcessedAt,
                processed_successfully as ProcessedSuccessfully,
                error_message as ErrorMessage;
            """;

        await using var conn = _connectionFactory();
        var update = await conn.QuerySingleAsync<OrderStatusUpdateDto>(
            new CommandDefinition(sql, new
            {
                orderId = request.OrderId,
                externalOrderId = request.ExternalOrderId,
                venueId = request.VenueId,
                status = request.Status,
                externalStatus = request.ExternalStatus,
                statusReason = request.StatusReason,
                filledQuantity = request.FilledQuantity,
                remainingQuantity = request.RemainingQuantity,
                averagePrice = request.AveragePrice,
                updateSource = request.UpdateSource.ToString(),
                receivedAt = DateTimeOffset.UtcNow,
                rawUpdateData = request.RawUpdateData != null ? JsonSerializer.Serialize(request.RawUpdateData) : null
            }, cancellationToken: ct));

        // Need to join with venue name - we'll update after creation
        update = await GetOrderStatusUpdateAsync(update.UpdateId, ct) ?? update;
        return update;
    }

    public async Task<OrderStatusUpdateDto?> GetOrderStatusUpdateAsync(Guid updateId, CancellationToken ct)
    {
        const string sql = """
            select
                u.update_id as UpdateId,
                u.order_id as OrderId,
                u.external_order_id as ExternalOrderId,
                u.venue_id as VenueId,
                v.venue_name as VenueName,
                u.status as Status,
                u.external_status as ExternalStatus,
                u.status_reason as StatusReason,
                u.filled_quantity as FilledQuantity,
                u.remaining_quantity as RemainingQuantity,
                u.average_price as AveragePrice,
                u.update_source as UpdateSource,
                u.received_at as ReceivedAt,
                u.processed_at as ProcessedAt,
                u.processed_successfully as ProcessedSuccessfully,
                u.error_message as ErrorMessage
            from trading.order_status_updates u
            left join trading.venue_connections v on u.venue_id = v.venue_id
            where u.update_id = @updateId;
            """;

        await using var conn = _connectionFactory();
        var update = await conn.QuerySingleOrDefaultAsync<OrderStatusUpdateDto>(
            new CommandDefinition(sql, new { updateId }, cancellationToken: ct));

        return update;
    }

    public async Task<IReadOnlyList<OrderStatusUpdateDto>> GetOrderStatusUpdatesAsync(OrderStatusUpdateQuery query, CancellationToken ct)
    {
        var whereClauses = new List<string>();
        var parameters = new DynamicParameters();

        if (query.OrderId is not null)
        {
            whereClauses.Add("u.order_id = @orderId");
            parameters.Add("orderId", query.OrderId.Value);
        }
        if (query.VenueId is not null)
        {
            whereClauses.Add("u.venue_id = @venueId");
            parameters.Add("venueId", query.VenueId.Value);
        }
        if (query.UpdateSource is not null)
        {
            whereClauses.Add("u.update_source = @updateSource");
            parameters.Add("updateSource", query.UpdateSource.Value.ToString());
        }
        if (query.From is not null)
        {
            whereClauses.Add("u.received_at >= @from");
            parameters.Add("from", query.From.Value);
        }
        if (query.To is not null)
        {
            whereClauses.Add("u.received_at <= @to");
            parameters.Add("to", query.To.Value);
        }
        if (query.ProcessedSuccessfully is not null)
        {
            whereClauses.Add("u.processed_successfully = @processedSuccessfully");
            parameters.Add("processedSuccessfully", query.ProcessedSuccessfully.Value);
        }

        var whereSql = whereClauses.Count > 0 ? $"where {string.Join(" and ", whereClauses)}" : "";

        var sql = $"""
            select
                u.update_id as UpdateId,
                u.order_id as OrderId,
                u.external_order_id as ExternalOrderId,
                u.venue_id as VenueId,
                v.venue_name as VenueName,
                u.status as Status,
                u.external_status as ExternalStatus,
                u.status_reason as StatusReason,
                u.filled_quantity as FilledQuantity,
                u.remaining_quantity as RemainingQuantity,
                u.average_price as AveragePrice,
                u.update_source as UpdateSource,
                u.received_at as ReceivedAt,
                u.processed_at as ProcessedAt,
                u.processed_successfully as ProcessedSuccessfully,
                u.error_message as ErrorMessage
            from trading.order_status_updates u
            left join trading.venue_connections v on u.venue_id = v.venue_id
            {whereSql}
            order by u.received_at desc
            limit @pageSize offset @offset;
            """;

        parameters.Add("pageSize", query.PageSize);
        parameters.Add("offset", (query.Page - 1) * query.PageSize);

        await using var conn = _connectionFactory();
        var updates = await conn.QueryAsync<OrderStatusUpdateDto>(
            new CommandDefinition(sql, parameters, cancellationToken: ct));

        return updates.ToList();
    }

    public async Task<ProcessOrderStatusUpdateResponse> ProcessOrderStatusUpdateAsync(Guid updateId, ProcessOrderStatusUpdateRequest request, CancellationToken ct)
    {
        // For now, return a mock response
        // In a real implementation, this would update the order status
        var response = new ProcessOrderStatusUpdateResponse(
            Success: true,
            UpdateId: updateId,
            OrderId: Guid.NewGuid(),
            OldStatus: "Submitted",
            NewStatus: "PartiallyExecuted",
            OrderUpdated: true,
            Message: "Order status updated successfully (mock)",
            ProcessedAt: DateTimeOffset.UtcNow);

        return response;
    }

    public async Task<IReadOnlyList<OrderStatusUpdateDto>> GetPendingOrderStatusUpdatesAsync(CancellationToken ct)
    {
        const string sql = """
            select
                u.update_id as UpdateId,
                u.order_id as OrderId,
                u.external_order_id as ExternalOrderId,
                u.venue_id as VenueId,
                v.venue_name as VenueName,
                u.status as Status,
                u.external_status as ExternalStatus,
                u.status_reason as StatusReason,
                u.filled_quantity as FilledQuantity,
                u.remaining_quantity as RemainingQuantity,
                u.average_price as AveragePrice,
                u.update_source as UpdateSource,
                u.received_at as ReceivedAt,
                u.processed_at as ProcessedAt,
                u.processed_successfully as ProcessedSuccessfully,
                u.error_message as ErrorMessage
            from trading.order_status_updates u
            left join trading.venue_connections v on u.venue_id = v.venue_id
            where u.processed_successfully is null
            order by u.received_at asc
            limit 100;
            """;

        await using var conn = _connectionFactory();
        var updates = await conn.QueryAsync<OrderStatusUpdateDto>(
            new CommandDefinition(sql, cancellationToken: ct));

        return updates.ToList();
    }

    // Venue Adapters
    public async Task<VenueAdapterDto> CreateVenueAdapterAsync(CreateVenueAdapterRequest request, CancellationToken ct)
    {
        const string sql = """
            insert into trading.venue_adapters 
                (adapter_id, venue_id, adapter_type, configuration, is_enabled, created_at, updated_at)
            values 
                (gen_random_uuid(), @venueId, @adapterType, @configuration, @isEnabled, now(), now())
            returning
                adapter_id as AdapterId,
                venue_id as VenueId,
                adapter_type as AdapterType,
                configuration as Configuration,
                is_enabled as IsEnabled,
                created_at as CreatedAt,
                updated_at as UpdatedAt;
            """;

        await using var conn = _connectionFactory();
        var adapter = await conn.QuerySingleAsync<VenueAdapterDto>(
            new CommandDefinition(sql, new
            {
                venueId = request.VenueId,
                adapterType = request.AdapterType.ToString(),
                configuration = JsonSerializer.Serialize(request.Configuration),
                isEnabled = request.IsEnabled
            }, cancellationToken: ct));

        // Need to join with venue name - we'll update after creation
        adapter = await GetVenueAdapterAsync(adapter.AdapterId, ct) ?? adapter;
        return adapter;
    }

    public async Task<VenueAdapterDto?> GetVenueAdapterAsync(Guid adapterId, CancellationToken ct)
    {
        const string sql = """
            select
                a.adapter_id as AdapterId,
                a.venue_id as VenueId,
                v.venue_name as VenueName,
                a.adapter_type as AdapterType,
                a.configuration as Configuration,
                a.is_enabled as IsEnabled,
                a.created_at as CreatedAt,
                a.updated_at as UpdatedAt
            from trading.venue_adapters a
            left join trading.venue_connections v on a.venue_id = v.venue_id
            where a.adapter_id = @adapterId;
            """;

        await using var conn = _connectionFactory();
        var adapter = await conn.QuerySingleOrDefaultAsync<VenueAdapterDto>(
            new CommandDefinition(sql, new { adapterId }, cancellationToken: ct));

        return adapter;
    }

    public async Task<VenueAdapterDto?> UpdateVenueAdapterAsync(Guid adapterId, UpdateVenueAdapterRequest request, CancellationToken ct)
    {
        var updates = new List<string>();
        var parameters = new DynamicParameters();
        parameters.Add("adapterId", adapterId);

        if (request.AdapterType is not null)
        {
            updates.Add("adapter_type = @adapterType");
            parameters.Add("adapterType", request.AdapterType.Value.ToString());
        }
        if (request.Configuration is not null)
        {
            updates.Add("configuration = @configuration");
            parameters.Add("configuration", JsonSerializer.Serialize(request.Configuration));
        }
        if (request.IsEnabled is not null)
        {
            updates.Add("is_enabled = @isEnabled");
            parameters.Add("isEnabled", request.IsEnabled.Value);
        }

        if (updates.Count == 0)
            return await GetVenueAdapterAsync(adapterId, ct);

        updates.Add("updated_at = now()");

        var sql = $"""
            update trading.venue_adapters
            set {string.Join(", ", updates)}
            where adapter_id = @adapterId
            returning
                adapter_id as AdapterId,
                venue_id as VenueId,
                adapter_type as AdapterType,
                configuration as Configuration,
                is_enabled as IsEnabled,
                created_at as CreatedAt,
                updated_at as UpdatedAt;
            """;

        await using var conn = _connectionFactory();
        var updated = await conn.QuerySingleOrDefaultAsync<VenueAdapterDto>(
            new CommandDefinition(sql, parameters, cancellationToken: ct));

        // Need to join with venue name
        if (updated is not null)
            updated = await GetVenueAdapterAsync(adapterId, ct) ?? updated;

        return updated;
    }

    public async Task<bool> DeleteVenueAdapterAsync(Guid adapterId, CancellationToken ct)
    {
        const string sql = """
            delete from trading.venue_adapters
            where adapter_id = @adapterId;
            """;

        await using var conn = _connectionFactory();
        var affected = await conn.ExecuteAsync(
            new CommandDefinition(sql, new { adapterId }, cancellationToken: ct));

        return affected > 0;
    }

    public async Task<IReadOnlyList<VenueAdapterDto>> GetVenueAdaptersByVenueAsync(Guid venueId, CancellationToken ct)
    {
        const string sql = """
            select
                a.adapter_id as AdapterId,
                a.venue_id as VenueId,
                v.venue_name as VenueName,
                a.adapter_type as AdapterType,
                a.configuration as Configuration,
                a.is_enabled as IsEnabled,
                a.created_at as CreatedAt,
                a.updated_at as UpdatedAt
            from trading.venue_adapters a
            left join trading.venue_connections v on a.venue_id = v.venue_id
            where a.venue_id = @venueId
            order by a.created_at desc;
            """;

        await using var conn = _connectionFactory();
        var adapters = await conn.QueryAsync<VenueAdapterDto>(
            new CommandDefinition(sql, new { venueId }, cancellationToken: ct));

        return adapters.ToList();
    }

    public async Task<IReadOnlyList<VenueAdapterDto>> GetEnabledVenueAdaptersAsync(CancellationToken ct)
    {
        const string sql = """
            select
                a.adapter_id as AdapterId,
                a.venue_id as VenueId,
                v.venue_name as VenueName,
                a.adapter_type as AdapterType,
                a.configuration as Configuration,
                a.is_enabled as IsEnabled,
                a.created_at as CreatedAt,
                a.updated_at as UpdatedAt
            from trading.venue_adapters a
            left join trading.venue_connections v on a.venue_id = v.venue_id
            where a.is_enabled = true
            order by a.created_at desc;
            """;

        await using var conn = _connectionFactory();
        var adapters = await conn.QueryAsync<VenueAdapterDto>(
            new CommandDefinition(sql, cancellationToken: ct));

        return adapters.ToList();
    }

    // Webhook/Integration
    public async Task<ValidateWebhookResponse> ValidateWebhookAsync(ValidateWebhookRequest request, CancellationToken ct)
    {
        // For now, return a mock response
        // In a real implementation, this would validate the webhook signature
        var response = new ValidateWebhookResponse(
            IsValid: true,
            VenueId: request.VenueId,
            Message: "Webhook signature validated (mock)",
            ValidatedAt: DateTimeOffset.UtcNow);

        return response;
    }

    public async Task<OrderStatusUpdateDto?> ProcessVenueWebhookAsync(VenueWebhookNotification notification, CancellationToken ct)
    {
        // For now, return a mock response
        // In a real implementation, this would create an order status update from the webhook
        var request = new CreateOrderStatusUpdateRequest(
            OrderId: Guid.NewGuid(),
            ExternalOrderId: notification.ExternalOrderId,
            VenueId: notification.VenueId,
            Status: notification.Status,
            ExternalStatus: notification.Status,
            StatusReason: null,
            FilledQuantity: notification.FilledQuantity,
            RemainingQuantity: notification.RemainingQuantity,
            AveragePrice: notification.AveragePrice,
            RawUpdateData: notification.RawPayload,
            UpdateSource: UpdateSource.Webhook);

        var update = await CreateOrderStatusUpdateAsync(request, ct);
        return update;
    }
}

