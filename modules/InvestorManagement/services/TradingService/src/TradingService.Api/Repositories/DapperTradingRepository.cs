using System.Text;
using Dapper;
using Npgsql;
using TradingService.Api.Contracts;

namespace TradingService.Api.Repositories;

internal sealed class DapperTradingRepository : ITradingRepository
{
    private readonly Func<NpgsqlConnection> _connectionFactory;

    public DapperTradingRepository(Func<NpgsqlConnection> connectionFactory)
    {
        _connectionFactory = connectionFactory;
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

    public Task<OrderDto?> SubmitOrderAsync(Guid orderId, string actor, CancellationToken ct)
    {
        return TransitionAsync(orderId, allowedFrom: ["Draft"], toStatus: "Submitted", actor, note: "Order submitted", ct,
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
}

