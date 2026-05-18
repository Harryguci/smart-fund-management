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
    private sealed record ExecutionOrderSnapshot(
        Guid OrderId,
        Guid PortfolioId,
        string FundId,
        string BaseCurrency,
        string Side,
        string Symbol,
        string AssetClass,
        decimal Quantity,
        string Status,
        decimal ExecutedQuantity,
        decimal ExecutedNotional);

    private readonly Func<NpgsqlConnection> _connectionFactory;
    private readonly IComplianceClient? _complianceClient;
    private readonly IConfiguration? _configuration;
    private readonly CertificateRepository _certificateRepository;
    private readonly TaxLotSelectionService _taxLotSelectionService;

    public DapperTradingRepository(Func<NpgsqlConnection> connectionFactory, CertificateRepository certificateRepository, TaxLotSelectionService taxLotSelectionService, IComplianceClient? complianceClient = null, IConfiguration? configuration = null)
    {
        _connectionFactory = connectionFactory;
        _certificateRepository = certificateRepository;
        _taxLotSelectionService = taxLotSelectionService;
        _complianceClient = complianceClient;
        _configuration = configuration;
    }

    public async Task<PortfolioDto> CreatePortfolioAsync(CreatePortfolioRequest request, CancellationToken ct)
    {
        const string existsSql = """
            select exists(
                select 1
                from trading.portfolios
                where fund_id = @fundId
            );
            """;

        const string sql = """
            insert into trading.portfolios (portfolio_id, fund_id, name, base_currency, status, created_at, updated_at)
            values (gen_random_uuid(), @fundId, @name, coalesce(@baseCurrency, 'USD'), 'Active', now(), now())
            returning
                portfolio_id as "PortfolioId",
                fund_id as "FundId",
                name as "Name",
                base_currency as "BaseCurrency",
                status as "Status",
                created_at::timestamptz as "CreatedAt",
                updated_at::timestamptz as "UpdatedAt";
            """;

        await using var conn = _connectionFactory();
        var hasPortfolio = await conn.QuerySingleAsync<bool>(
            new CommandDefinition(existsSql, new { fundId = request.FundId }, cancellationToken: ct));
        if (hasPortfolio)
        {
            throw new InvalidOperationException($"Fund '{request.FundId}' already has a portfolio.");
        }

        PortfolioDto created;
        try
        {
            created = await conn.QuerySingleAsync<PortfolioDto>(
                new CommandDefinition(sql, new
                {
                    fundId = request.FundId,
                    name = request.Name,
                    baseCurrency = request.BaseCurrency
                }, cancellationToken: ct));
        }
        catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.UniqueViolation)
        {
            throw new InvalidOperationException($"Fund '{request.FundId}' already has a portfolio.", ex);
        }

        return created;
    }

    public async Task<IReadOnlyList<PortfolioDto>> GetPortfoliosAsync(string? fundId, CancellationToken ct)
    {
        await EnsurePortfoliosForExistingFundsAsync(ct);

        if (!string.IsNullOrWhiteSpace(fundId))
        {
            await EnsurePortfolioExistsForFundAsync(fundId, ct);
        }

        const string sql = """
            select
                portfolio_id as "PortfolioId",
                fund_id as "FundId",
                name as "Name",
                base_currency as "BaseCurrency",
                status as "Status",
                created_at::timestamptz as "CreatedAt",
                updated_at::timestamptz as "UpdatedAt"
            from trading.portfolios
            where (@fundId is null or fund_id = @fundId)
            order by created_at desc;
            """;

        await using var conn = _connectionFactory();
        var rows = await conn.QueryAsync<PortfolioDto>(
            new CommandDefinition(sql, new { fundId }, cancellationToken: ct));
        return rows.ToList();
    }

    private async Task EnsurePortfoliosForExistingFundsAsync(CancellationToken ct)
    {
        const string seedPortfoliosSql = """
            insert into trading.portfolios (portfolio_id, fund_id, name, base_currency, status, created_at, updated_at)
            select
                gen_random_uuid(),
                s.fund_id,
                s.name,
                s.currency,
                'Active',
                now(),
                now()
            from fund_balance.fund_admin_summaries s
            where not exists (
                select 1 from trading.portfolios p
                where p.fund_id = s.fund_id
            )
            on conflict do nothing;
            """;

        await using var conn = _connectionFactory();
        await conn.OpenAsync(ct);
        try
        {
            await conn.ExecuteAsync(new CommandDefinition(seedPortfoliosSql, cancellationToken: ct));
        }
        catch (PostgresException ex) when (ex.SqlState == "42P01")
        {
            // fund_balance schema/table may not be initialized in this environment.
            // Best-effort backfill only; callers can still work with fund-specific fallback.
        }
        catch (PostgresException)
        {
            throw;
        }
    }

    private async Task EnsurePortfolioExistsForFundAsync(string fundId, CancellationToken ct)
    {
        const string ensureFromFundSummarySql = """
            insert into trading.portfolios (portfolio_id, fund_id, name, base_currency, status, created_at, updated_at)
            select gen_random_uuid(), s.fund_id, s.name, s.currency, 'Active', now(), now()
            from fund_balance.fund_admin_summaries s
            where s.fund_id = @fundId
              and not exists (
                select 1
                from trading.portfolios p
                where p.fund_id = s.fund_id
              );
            """;

        const string ensureFallbackSql = """
            insert into trading.portfolios (portfolio_id, fund_id, name, base_currency, status, created_at, updated_at)
            select gen_random_uuid(), @fundId, @fundId, 'USD', 'Active', now(), now()
            where not exists (
                select 1
                from trading.portfolios p
                where p.fund_id = @fundId
            );
            """;

        await using var conn = _connectionFactory();
        await conn.OpenAsync(ct);
        try
        {
            await conn.ExecuteAsync(new CommandDefinition(
                ensureFromFundSummarySql,
                new { fundId },
                cancellationToken: ct));
        }
        catch (PostgresException ex) when (ex.SqlState == "42P01")
        {
            // fund_balance schema/table may not be initialized in this environment.
            // We still guarantee one portfolio per fund by using the fallback insert.
        }

        try
        {
            await conn.ExecuteAsync(new CommandDefinition(
                ensureFallbackSql,
                new { fundId },
                cancellationToken: ct));
        }
        catch (PostgresException)
        {
            throw;
        }
    }

    public async Task<OrderDto> CreateOrderAsync(CreateOrderRequest request, string actor, CancellationToken ct)
    {
        const string insertSql = """
            insert into trading.orders (
                order_id, portfolio_id, side, symbol, asset_class, order_type, quantity, limit_price, status, notes, created_by,
                time_in_force, stop_price, trailing_stop_percent, settlement_date, created_at, updated_at,
                executed_quantity, executed_notional
            )
            values (
                gen_random_uuid(), @portfolioId, @side, upper(trim(@symbol)), @assetClass, @orderType, @quantity, @limitPrice, 'Draft', @notes, @createdBy,
                @timeInForce, @stopPrice, @trailingStopPercent, @settlementDate, now(), now(),
                0, 0
            )
            returning
                order_id as OrderId,
                portfolio_id as PortfolioId,
                side as Side,
                symbol as Symbol,
                asset_class as AssetClass,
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
                time_in_force as TimeInForce,
                stop_price as StopPrice,
                trailing_stop_percent as TrailingStopPercent,
                stop_triggered as StopTriggered,
                stop_triggered_at as StopTriggeredAt,
                original_order_type as OriginalOrderType,
                settlement_date as SettlementDate,
                commission_amount as CommissionAmount,
                commission_currency as CommissionCurrency,
                parent_order_id as ParentOrderId,
                triggered_by_stop_order_id as TriggeredByStopOrderId,
                updated_at as UpdatedAt;
            """;

        const string historySql = """
            insert into trading.order_status_history (order_id, from_status, to_status, changed_by, note, changed_at)
            values (@orderId, null, 'Draft', @changedBy, @note, now());
            """;

        await using var conn = _connectionFactory();
        await conn.OpenAsync(ct);
        await using var tx = await conn.BeginTransactionAsync(ct);

        var settlementDateParam = request.SettlementDate?.ToDateTime(TimeOnly.MinValue);

        var insertParams = new
        {
            portfolioId = request.PortfolioId,
            side = request.Side.ToString(),
            symbol = request.Symbol,
            assetClass = request.AssetClass.ToString(),
            orderType = request.OrderType.ToString(),
            quantity = request.Quantity,
            limitPrice = request.LimitPrice,
            notes = request.Notes,
            createdBy = actor,
            timeInForce = request.TimeInForce?.ToString(),
            stopPrice = request.StopPrice,
            trailingStopPercent = request.TrailingStopPercent,
            settlementDate = settlementDateParam
        };

        OrderDto created;
        try
        {
            created = await conn.QuerySingleAsync<OrderDto>(
                new CommandDefinition(insertSql, insertParams, transaction: tx, cancellationToken: ct));
        }
        catch
        {
            throw;
        }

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
                asset_class as AssetClass,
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
                time_in_force as TimeInForce,
                stop_price as StopPrice,
                trailing_stop_percent as TrailingStopPercent,
                stop_triggered as StopTriggered,
                stop_triggered_at as StopTriggeredAt,
                original_order_type as OriginalOrderType,
                settlement_date as SettlementDate,
                commission_amount as CommissionAmount,
                commission_currency as CommissionCurrency,
                parent_order_id as ParentOrderId,
                triggered_by_stop_order_id as TriggeredByStopOrderId,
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
                asset_class as AssetClass,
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
                time_in_force as TimeInForce,
                stop_price as StopPrice,
                trailing_stop_percent as TrailingStopPercent,
                stop_triggered as StopTriggered,
                stop_triggered_at as StopTriggeredAt,
                original_order_type as OriginalOrderType,
                settlement_date as SettlementDate,
                commission_amount as CommissionAmount,
                commission_currency as CommissionCurrency,
                parent_order_id as ParentOrderId,
                triggered_by_stop_order_id as TriggeredByStopOrderId,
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
                    asset_class as AssetClass,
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
                    time_in_force as TimeInForce,
                    stop_price as StopPrice,
                    trailing_stop_percent as TrailingStopPercent,
                    stop_triggered as StopTriggered,
                    stop_triggered_at as StopTriggeredAt,
                    original_order_type as OriginalOrderType,
                    settlement_date as SettlementDate,
                    commission_amount as CommissionAmount,
                    commission_currency as CommissionCurrency,
                    parent_order_id as ParentOrderId,
                    triggered_by_stop_order_id as TriggeredByStopOrderId,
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
                    asset_class as AssetClass,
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
                    asset_class as AssetClass,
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
                    asset_class as AssetClass,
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
                o.portfolio_id as PortfolioId,
                p.fund_id as FundId,
                p.base_currency as BaseCurrency,
                side as Side,
                symbol as Symbol,
                asset_class as AssetClass,
                quantity as Quantity,
                status as Status,
                executed_quantity as ExecutedQuantity,
                executed_notional as ExecutedNotional
            from trading.orders o
            join trading.portfolios p on p.portfolio_id = o.portfolio_id
            where order_id = @orderId
            for update;
            """;

        const string insertExecutionSql = """
            insert into trading.executions (execution_id, order_id, executed_qty, executed_price, executed_at, venue, recorded_by, created_at)
            values (gen_random_uuid(), @orderId, @executedQty, @executedPrice, @executedAt, @venue, @recordedBy, now())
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
            insert into trading.positions (portfolio_id, symbol, asset_class, quantity, avg_cost, updated_at)
            values (@portfolioId, @symbol, @assetClass, @newQty, @newAvgCost, now())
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
                asset_class as AssetClass,
                quantity as Quantity,
                avg_cost as AvgCost,
                updated_at as UpdatedAt
            from trading.positions
            where portfolio_id = @portfolioId and symbol = @symbol
            for update;
            """;

        const string historySql = """
            insert into trading.order_status_history (order_id, from_status, to_status, changed_by, note, changed_at)
            values (@orderId, @fromStatus, @toStatus, @actor, @note, now());
            """;

        await using var conn = _connectionFactory();
        await conn.OpenAsync(ct);
        await using var tx = await conn.BeginTransactionAsync(ct);

        var order = await conn.QuerySingleOrDefaultAsync<ExecutionOrderSnapshot>(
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
        var portfolioId = order.PortfolioId;
        var symbol = order.Symbol;
        var side = order.Side;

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
            assetClass = order.AssetClass,
            newQty,
            newAvgCost
        }, transaction: tx, cancellationToken: ct));

        var cashDelta = request.ExecutedQty * request.ExecutedPrice;
        await ApplyCashFlowEntryAsync(
            conn,
            tx,
            portfolioId,
            order.FundId,
            order.BaseCurrency,
            string.Equals(side, "Buy", StringComparison.OrdinalIgnoreCase) ? "TradeBuy" : "TradeSell",
            string.Equals(side, "Buy", StringComparison.OrdinalIgnoreCase) ? "Out" : "In",
            cashDelta,
            request.ExecutedAt,
            actor,
            sourceOrderId: orderId,
            sourceExecutionId: execution.ExecutionId,
            source: null,
            reason: null,
            notes: $"Auto cash update from {side} execution for {symbol}",
            isSystemGenerated: true,
            ct: ct);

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
                asset_class as AssetClass,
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

    public async Task<CashBalanceDto?> GetCashBalanceAsync(Guid portfolioId, CancellationToken ct)
    {
        const string sql = """
            select
                l.portfolio_id as PortfolioId,
                l.currency as Currency,
                l.balance as Balance,
                l.updated_at as UpdatedAt
            from trading.cash_ledger l
            where l.portfolio_id = @portfolioId
            order by l.updated_at desc
            limit 1;
            """;

        await using var conn = _connectionFactory();
        var balance = await conn.QuerySingleOrDefaultAsync<CashBalanceDto>(
            new CommandDefinition(sql, new { portfolioId }, cancellationToken: ct));
        if (balance is not null)
        {
            return balance;
        }

        var portfolio = await conn.QuerySingleOrDefaultAsync<PortfolioSnapshot>(
            new CommandDefinition("""
                select
                    portfolio_id as PortfolioId,
                    fund_id as FundId,
                    base_currency as BaseCurrency
                from trading.portfolios
                where portfolio_id = @portfolioId;
                """, new { portfolioId }, cancellationToken: ct));

        return portfolio is null
            ? null
            : new CashBalanceDto
            {
                PortfolioId = portfolio.PortfolioId,
                Currency = portfolio.BaseCurrency,
                Balance = 0m,
                UpdatedAt = DateTime.UtcNow
            };
    }

    public async Task<IReadOnlyList<PortfolioMoneyFlowDto>> GetPortfolioMoneyFlowsAsync(PortfolioMoneyFlowQuery query, CancellationToken ct)
    {
        var sql = new StringBuilder("""
            select
                f.entry_id as EntryId,
                f.portfolio_id as PortfolioId,
                f.fund_id as FundId,
                f.entry_type as EntryType,
                f.direction as Direction,
                f.amount as Amount,
                f.currency as Currency,
                f.occurred_at as OccurredAt,
                f.source as Source,
                f.reason as Reason,
                f.notes as Notes,
                f.source_order_id as SourceOrderId,
                f.source_execution_id as SourceExecutionId,
                f.is_system_generated as IsSystemGenerated,
                f.created_by as CreatedBy,
                f.created_at as CreatedAt
            from trading.portfolio_money_flows f
            where f.portfolio_id = @portfolioId
            """);

        var args = new DynamicParameters();
        args.Add("portfolioId", query.PortfolioId);
        if (query.From is not null)
        {
            sql.AppendLine("and f.occurred_at >= @fromTs");
            args.Add("fromTs", query.From);
        }

        if (query.To is not null)
        {
            sql.AppendLine("and f.occurred_at <= @toTs");
            args.Add("toTs", query.To);
        }

        if (query.EntryType is not null)
        {
            sql.AppendLine("and f.entry_type = @entryType");
            args.Add("entryType", query.EntryType.ToString());
        }

        sql.AppendLine("order by f.occurred_at desc, f.created_at desc");
        if (query.Limit is > 0)
        {
            sql.AppendLine("limit @limit");
            args.Add("limit", query.Limit.Value);
        }

        await using var conn = _connectionFactory();
        var rows = await conn.QueryAsync<PortfolioMoneyFlowDto>(
            new CommandDefinition(NormalizeSql(sql), args, cancellationToken: ct));
        return rows.ToList();
    }

    public async Task<PortfolioMoneyFlowDto> CreatePortfolioMoneyFlowAsync(Guid portfolioId, CreatePortfolioMoneyFlowRequest request, string actor, CancellationToken ct)
    {
        if (request.Amount <= 0)
        {
            throw new InvalidOperationException("Amount must be greater than zero.");
        }

        await using var conn = _connectionFactory();
        await conn.OpenAsync(ct);
        await using var tx = await conn.BeginTransactionAsync(ct);

        var portfolio = await GetPortfolioSnapshotAsync(conn, tx, portfolioId, ct)
            ?? throw new InvalidOperationException("Portfolio not found.");

        var entryType = request.EntryType.ToString();
        if (entryType is "TradeBuy" or "TradeSell")
        {
            throw new InvalidOperationException("Trade cash flow entries are system generated.");
        }

        if (request.EntryType == PortfolioMoneyFlowType.CapitalContribution && string.IsNullOrWhiteSpace(request.Source))
        {
            throw new InvalidOperationException("Source is required for capital contributions.");
        }

        if (request.EntryType == PortfolioMoneyFlowType.CapitalWithdrawal && string.IsNullOrWhiteSpace(request.Reason))
        {
            throw new InvalidOperationException("Reason is required for capital withdrawals.");
        }

        var direction = request.EntryType == PortfolioMoneyFlowType.CapitalContribution ? "In" : "Out";

        var created = await ApplyCashFlowEntryAsync(
            conn,
            tx,
            portfolioId,
            portfolio.FundId,
            string.IsNullOrWhiteSpace(request.Currency) ? portfolio.BaseCurrency : request.Currency!,
            entryType,
            direction,
            request.Amount,
            request.OccurredAt,
            actor,
            sourceOrderId: null,
            sourceExecutionId: null,
            source: request.Source,
            reason: request.Reason,
            notes: request.Notes,
            isSystemGenerated: false,
            ct: ct);

        await tx.CommitAsync(ct);
        return created;
    }

    public async Task<PortfolioMoneyFlowDto> CreateCertificateSettlementMoneyFlowAsync(
        CreateCertificateSettlementMoneyFlowRequest request,
        string actor,
        CancellationToken ct)
    {
        if (request.Amount <= 0)
        {
            throw new InvalidOperationException("Amount must be greater than zero.");
        }

        if (string.IsNullOrWhiteSpace(request.FundId))
        {
            throw new InvalidOperationException("Fund id is required.");
        }

        if (string.IsNullOrWhiteSpace(request.SettlementKey))
        {
            throw new InvalidOperationException("Settlement key is required.");
        }

        var settlementNote = $"certificate-settlement:{request.SettlementKey.Trim()}";
        var isIssuance = string.Equals(request.MovementType, "Issuance", StringComparison.OrdinalIgnoreCase);
        var isRedemption = string.Equals(request.MovementType, "Redemption", StringComparison.OrdinalIgnoreCase);
        if (!isIssuance && !isRedemption)
        {
            throw new InvalidOperationException("Movement type must be Issuance or Redemption.");
        }

        const string existingSql = """
            select
                entry_id as EntryId,
                portfolio_id as PortfolioId,
                fund_id as FundId,
                entry_type as EntryType,
                direction as Direction,
                amount as Amount,
                currency as Currency,
                occurred_at as OccurredAt,
                source as Source,
                reason as Reason,
                notes as Notes,
                source_order_id as SourceOrderId,
                source_execution_id as SourceExecutionId,
                is_system_generated as IsSystemGenerated,
                created_by as CreatedBy,
                created_at as CreatedAt
            from trading.portfolio_money_flows
            where notes = @settlementNote
            limit 1;
            """;

        await using var conn = _connectionFactory();
        await conn.OpenAsync(ct);

        var existing = await conn.QuerySingleOrDefaultAsync<PortfolioMoneyFlowDto>(
            new CommandDefinition(existingSql, new { settlementNote }, cancellationToken: ct));
        if (existing is not null)
        {
            return existing;
        }

        var portfolios = await GetPortfoliosAsync(request.FundId.Trim(), ct);
        var portfolio = portfolios.FirstOrDefault()
            ?? throw new InvalidOperationException($"No portfolio found for fund '{request.FundId}'.");

        var currency = string.IsNullOrWhiteSpace(request.Currency)
            ? portfolio.BaseCurrency
            : request.Currency.Trim().ToUpperInvariant();
        var investorLabel = request.InvestorId.ToString();
        var referenceSuffix = string.IsNullOrWhiteSpace(request.ReferenceId)
            ? string.Empty
            : $" ref {request.ReferenceId.Trim()}";

        string entryType;
        string direction;
        string? source;
        string? reason;
        if (isIssuance)
        {
            entryType = PortfolioMoneyFlowType.CapitalContribution.ToString();
            direction = "In";
            source = $"Certificate issuance (investor {investorLabel}){referenceSuffix}";
            reason = null;
        }
        else
        {
            entryType = PortfolioMoneyFlowType.CapitalWithdrawal.ToString();
            direction = "Out";
            source = null;
            reason = $"Certificate redemption (investor {investorLabel}){referenceSuffix}";
        }

        await using var tx = await conn.BeginTransactionAsync(ct);
        var created = await ApplyCashFlowEntryAsync(
            conn,
            tx,
            portfolio.PortfolioId,
            portfolio.FundId,
            currency,
            entryType,
            direction,
            request.Amount,
            DateTimeOffset.UtcNow,
            actor,
            sourceOrderId: null,
            sourceExecutionId: null,
            source,
            reason,
            settlementNote,
            isSystemGenerated: true,
            ct);

        await tx.CommitAsync(ct);
        return created;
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

    private sealed record PortfolioSnapshot(Guid PortfolioId, string FundId, string BaseCurrency);

    private static async Task<PortfolioSnapshot?> GetPortfolioSnapshotAsync(
        NpgsqlConnection conn,
        NpgsqlTransaction tx,
        Guid portfolioId,
        CancellationToken ct)
    {
        const string sql = """
            select
                portfolio_id as PortfolioId,
                fund_id as FundId,
                base_currency as BaseCurrency
            from trading.portfolios
            where portfolio_id = @portfolioId
            for update;
            """;

        return await conn.QuerySingleOrDefaultAsync<PortfolioSnapshot>(
            new CommandDefinition(sql, new { portfolioId }, transaction: tx, cancellationToken: ct));
    }

    private static async Task<PortfolioMoneyFlowDto> ApplyCashFlowEntryAsync(
        NpgsqlConnection conn,
        NpgsqlTransaction tx,
        Guid portfolioId,
        string fundId,
        string currency,
        string entryType,
        string direction,
        decimal amount,
        DateTimeOffset occurredAt,
        string actor,
        Guid? sourceOrderId,
        Guid? sourceExecutionId,
        string? source,
        string? reason,
        string? notes,
        bool isSystemGenerated,
        CancellationToken ct)
    {
        const string insertFlowSql = """
            insert into trading.portfolio_money_flows (
                entry_id, portfolio_id, fund_id, entry_type, direction, amount, currency, occurred_at,
                source, reason, notes, source_order_id, source_execution_id, is_system_generated, created_by, created_at
            )
            values (
                gen_random_uuid(), @portfolioId, @fundId, @entryType, @direction, @amount, @currency, @occurredAt,
                @source, @reason, @notes, @sourceOrderId, @sourceExecutionId, @isSystemGenerated, @actor, now()
            )
            returning
                entry_id as EntryId,
                portfolio_id as PortfolioId,
                fund_id as FundId,
                entry_type as EntryType,
                direction as Direction,
                amount as Amount,
                currency as Currency,
                occurred_at as OccurredAt,
                source as Source,
                reason as Reason,
                notes as Notes,
                source_order_id as SourceOrderId,
                source_execution_id as SourceExecutionId,
                is_system_generated as IsSystemGenerated,
                created_by as CreatedBy,
                created_at as CreatedAt;
            """;

        const string upsertCashLedgerSql = """
            insert into trading.cash_ledger (portfolio_id, currency, balance, updated_at)
            values (@portfolioId, @currency, @signedAmount, now())
            on conflict (portfolio_id, currency)
            do update set
                balance = trading.cash_ledger.balance + @signedAmount,
                updated_at = now();
            """;

        var signedAmount = string.Equals(direction, "In", StringComparison.OrdinalIgnoreCase)
            ? amount
            : -amount;

        var created = await conn.QuerySingleAsync<PortfolioMoneyFlowDto>(
            new CommandDefinition(insertFlowSql, new
            {
                portfolioId,
                fundId,
                entryType,
                direction,
                amount,
                currency,
                occurredAt,
                source,
                reason,
                notes,
                sourceOrderId,
                sourceExecutionId,
                isSystemGenerated,
                actor
            }, transaction: tx, cancellationToken: ct));

        await conn.ExecuteAsync(new CommandDefinition(upsertCashLedgerSql, new
        {
            portfolioId,
            currency,
            signedAmount
        }, transaction: tx, cancellationToken: ct));

        return created;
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
            insert into trading.order_status_history (order_id, from_status, to_status, changed_by, note, changed_at)
            values (@orderId, @fromStatus, @toStatus, @actor, @note, now());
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

    // Phase 3.3: Divestment & Asset Liquidation Management Implementation

    private const string LiquidationPlanSelectColumns = """
        lp.plan_id as PlanId,
        lp.portfolio_id as PortfolioId,
        p.name as PortfolioName,
        lp.name as Name,
        lp.description as Description,
        lp.liquidation_type as LiquidationType,
        lp.status as Status,
        lp.target_percentage as TargetPercentage,
        lp.target_amount as TargetAmount,
        lp.currency as Currency,
        lp.target_completion_date as TargetCompletionDate,
        lp.tax_lot_strategy as TaxLotStrategy,
        lp.allow_partial_execution as AllowPartialExecution,
        lp.compliance_status as ComplianceStatus,
        lp.compliance_notes as ComplianceNotes,
        coalesce(lt.total_tasks, 0) as TotalTasks,
        coalesce(lt.completed_tasks, 0) as CompletedTasks,
        lp.total_target_value as TotalTargetValue,
        coalesce(lp.executed_value, 0) as ExecutedValue,
        case when coalesce(lp.total_target_value, 0) > 0
            then (coalesce(lp.executed_value, 0) / lp.total_target_value) * 100
            else 0
        end as ProgressPercentage,
        lp.created_by as CreatedBy,
        lp.created_at as CreatedAt,
        lp.submitted_by as SubmittedBy,
        lp.submitted_at as SubmittedAt,
        lp.approved_by as ApprovedBy,
        lp.approved_at as ApprovedAt,
        lp.executed_by as ExecutedBy,
        lp.executed_at as ExecutedAt,
        lp.cancelled_by as CancelledBy,
        lp.cancelled_at as CancelledAt,
        lp.cancel_reason as CancelReason,
        lp.updated_at as UpdatedAt,
        lp.notes as Notes
        """;

    public async Task<LiquidationPlanDto> CreateLiquidationPlanAsync(CreateLiquidationPlanRequest request, string actor, CancellationToken ct)
    {
        const string sql = """
            insert into trading.liquidation_plans (
                plan_id, portfolio_id, name, description, liquidation_type, status,
                target_percentage, target_amount, currency, target_completion_date,
                tax_lot_strategy, allow_partial_execution, created_by, created_at, updated_at, notes
            )
            values (
                gen_random_uuid(), @portfolioId, @name, @description, @liquidationType, 'Draft',
                @targetPercentage, @targetAmount, @currency, @targetCompletionDate,
                @taxLotStrategy, @allowPartialExecution, @actor, now(), now(), @notes
            )
            returning
                plan_id as PlanId,
                portfolio_id as PortfolioId,
                (select name from trading.portfolios where portfolio_id = @portfolioId) as PortfolioName,
                name as Name,
                description as Description,
                liquidation_type as LiquidationType,
                status as Status,
                target_percentage as TargetPercentage,
                target_amount as TargetAmount,
                currency as Currency,
                target_completion_date as TargetCompletionDate,
                tax_lot_strategy as TaxLotStrategy,
                allow_partial_execution as AllowPartialExecution,
                compliance_status as ComplianceStatus,
                compliance_notes as ComplianceNotes,
                0 as TotalTasks,
                0 as CompletedTasks,
                total_target_value as TotalTargetValue,
                coalesce(executed_value, 0) as ExecutedValue,
                0 as ProgressPercentage,
                created_by as CreatedBy,
                created_at as CreatedAt,
                submitted_by as SubmittedBy,
                submitted_at as SubmittedAt,
                approved_by as ApprovedBy,
                approved_at as ApprovedAt,
                executed_by as ExecutedBy,
                executed_at as ExecutedAt,
                cancelled_by as CancelledBy,
                cancelled_at as CancelledAt,
                cancel_reason as CancelReason,
                updated_at as UpdatedAt,
                notes as Notes;
            """;

        await using var conn = _connectionFactory();
        var created = await conn.QuerySingleAsync<LiquidationPlanDto>(
            new CommandDefinition(sql, new
            {
                portfolioId = request.PortfolioId,
                name = request.Name,
                description = request.Description,
                liquidationType = request.LiquidationType.ToString(),
                targetPercentage = request.TargetPercentage,
                targetAmount = request.TargetAmount,
                currency = request.Currency,
                targetCompletionDate = request.TargetCompletionDate,
                taxLotStrategy = request.TaxLotStrategy.ToString(),
                allowPartialExecution = request.AllowPartialExecution,
                notes = request.Notes,
                actor
            }, cancellationToken: ct));

        return created;
    }

    public async Task<LiquidationPlanDto?> GetLiquidationPlanAsync(Guid planId, CancellationToken ct)
    {
        var sql = $"""
            select {LiquidationPlanSelectColumns}
            from trading.liquidation_plans lp
            left join trading.portfolios p on lp.portfolio_id = p.portfolio_id
            left join (
                select plan_id,
                    count(*) as total_tasks,
                    count(case when status = 'Completed' then 1 end) as completed_tasks
                from trading.liquidation_tasks
                group by plan_id
            ) lt on lp.plan_id = lt.plan_id
            where lp.plan_id = @planId;
            """;

        await using var conn = _connectionFactory();
        return await conn.QuerySingleOrDefaultAsync<LiquidationPlanDto>(
            new CommandDefinition(sql, new { planId }, cancellationToken: ct));
    }

    public async Task<LiquidationPlanDto?> UpdateLiquidationPlanAsync(Guid planId, UpdateLiquidationPlanRequest request, CancellationToken ct)
    {
        var plan = await GetLiquidationPlanAsync(planId, ct);
        if (plan is null) return null;

        // Only allow updates on Draft plans
        if (plan.Status != LiquidationPlanStatus.Draft)
        {
            return null;
        }

        var updates = new List<string>();
        var args = new DynamicParameters();
        args.Add("planId", planId);

        if (request.Name is not null) { updates.Add("name = @name"); args.Add("name", request.Name); }
        if (request.Description is not null) { updates.Add("description = @description"); args.Add("description", request.Description); }
        if (request.TargetPercentage is not null) { updates.Add("target_percentage = @targetPercentage"); args.Add("targetPercentage", request.TargetPercentage); }
        if (request.TargetAmount is not null) { updates.Add("target_amount = @targetAmount"); args.Add("targetAmount", request.TargetAmount); }
        if (request.TargetCompletionDate is not null) { updates.Add("target_completion_date = @targetCompletionDate"); args.Add("targetCompletionDate", request.TargetCompletionDate); }
        if (request.TaxLotStrategy is not null) { updates.Add("tax_lot_strategy = @taxLotStrategy"); args.Add("taxLotStrategy", request.TaxLotStrategy.Value.ToString()); }
        if (request.AllowPartialExecution is not null) { updates.Add("allow_partial_execution = @allowPartialExecution"); args.Add("allowPartialExecution", request.AllowPartialExecution.Value); }
        if (request.Notes is not null) { updates.Add("notes = @notes"); args.Add("notes", request.Notes); }

        if (updates.Count == 0) return plan;

        updates.Add("updated_at = now()");

        var sql = $"""
            update trading.liquidation_plans
            set {string.Join(", ", updates)}
            where plan_id = @planId
            returning
                plan_id as PlanId,
                portfolio_id as PortfolioId,
                (select name from trading.portfolios where portfolio_id = plan_id) as PortfolioName,
                name as Name,
                description as Description,
                liquidation_type as LiquidationType,
                status as Status,
                target_percentage as TargetPercentage,
                target_amount as TargetAmount,
                currency as Currency,
                target_completion_date as TargetCompletionDate,
                tax_lot_strategy as TaxLotStrategy,
                allow_partial_execution as AllowPartialExecution,
                compliance_status as ComplianceStatus,
                compliance_notes as ComplianceNotes,
                0 as TotalTasks,
                0 as CompletedTasks,
                total_target_value as TotalTargetValue,
                coalesce(executed_value, 0) as ExecutedValue,
                0 as ProgressPercentage,
                created_by as CreatedBy,
                created_at as CreatedAt,
                submitted_by as SubmittedBy,
                submitted_at as SubmittedAt,
                approved_by as ApprovedBy,
                approved_at as ApprovedAt,
                executed_by as ExecutedBy,
                executed_at as ExecutedAt,
                cancelled_by as CancelledBy,
                cancelled_at as CancelledAt,
                cancel_reason as CancelReason,
                updated_at as UpdatedAt,
                notes as Notes;
            """;

        await using var conn = _connectionFactory();
        return await conn.QuerySingleOrDefaultAsync<LiquidationPlanDto>(
            new CommandDefinition(sql, args, cancellationToken: ct));
    }

    public async Task<bool> DeleteLiquidationPlanAsync(Guid planId, CancellationToken ct)
    {
        // Only allow deletion of Draft plans
        const string sql = """
            delete from trading.liquidation_plans
            where plan_id = @planId and status = 'Draft';
            """;

        await using var conn = _connectionFactory();
        var affected = await conn.ExecuteAsync(
            new CommandDefinition(sql, new { planId }, cancellationToken: ct));
        return affected > 0;
    }

    public async Task<IReadOnlyList<LiquidationPlanDto>> GetLiquidationPlansAsync(LiquidationPlanQuery query, CancellationToken ct)
    {
        var sb = new StringBuilder();
        sb.Append($"""
            select {LiquidationPlanSelectColumns}
            from trading.liquidation_plans lp
            left join trading.portfolios p on lp.portfolio_id = p.portfolio_id
            left join (
                select plan_id,
                    count(*) as total_tasks,
                    count(case when status = 'Completed' then 1 end) as completed_tasks
                from trading.liquidation_tasks
                group by plan_id
            ) lt on lp.plan_id = lt.plan_id
            where 1=1
            """);

        var args = new DynamicParameters();

        if (query.PortfolioId is not null)
        {
            sb.AppendLine("  and lp.portfolio_id = @portfolioId");
            args.Add("portfolioId", query.PortfolioId);
        }

        if (query.Status is not null)
        {
            sb.AppendLine("  and lp.status = @status");
            args.Add("status", query.Status.Value.ToString());
        }

        if (query.LiquidationType is not null)
        {
            sb.AppendLine("  and lp.liquidation_type = @liquidationType");
            args.Add("liquidationType", query.LiquidationType.Value.ToString());
        }

        if (!string.IsNullOrWhiteSpace(query.CreatedBy))
        {
            sb.AppendLine("  and lp.created_by = @createdBy");
            args.Add("createdBy", query.CreatedBy);
        }

        if (query.FromDate is not null)
        {
            sb.AppendLine("  and lp.created_at >= @fromDate");
            args.Add("fromDate", query.FromDate);
        }

        if (query.ToDate is not null)
        {
            sb.AppendLine("  and lp.created_at <= @toDate");
            args.Add("toDate", query.ToDate);
        }

        sb.AppendLine("order by lp.created_at desc");
        sb.AppendLine("limit @limit offset @offset");

        var limit = Math.Clamp(query.PageSize, 1, 200);
        var offset = Math.Max(0, (query.Page - 1) * limit);
        args.Add("limit", limit);
        args.Add("offset", offset);

        await using var conn = _connectionFactory();
        var rows = await conn.QueryAsync<LiquidationPlanDto>(
            new CommandDefinition(sb.ToString(), args, cancellationToken: ct));
        return rows.ToList();
    }

    public async Task<LiquidationPlanDto?> SubmitLiquidationPlanAsync(Guid planId, string actor, SubmitLiquidationPlanRequest request, CancellationToken ct)
    {
        return await TransitionLiquidationPlanAsync(planId, "Draft", "Submitted",
            updateSql: """
                update trading.liquidation_plans
                set status = 'Submitted',
                    submitted_by = @actor,
                    submitted_at = now(),
                    notes = coalesce(@notes, notes),
                    updated_at = now()
                where plan_id = @planId and status = @fromStatus
                """,
            actor, request.Notes, ct);
    }

    public async Task<LiquidationPlanDto?> ApproveLiquidationPlanAsync(Guid planId, string actor, ApproveLiquidationPlanRequest request, CancellationToken ct)
    {
        return await TransitionLiquidationPlanAsync(planId, "Submitted", "Approved",
            updateSql: """
                update trading.liquidation_plans
                set status = 'Approved',
                    approved_by = @actor,
                    approved_at = now(),
                    notes = coalesce(@notes, notes),
                    updated_at = now()
                where plan_id = @planId and status = @fromStatus
                """,
            actor, request.Notes, ct);
    }

    public async Task<LiquidationPlanDto?> RejectLiquidationPlanAsync(Guid planId, string actor, RejectLiquidationPlanRequest request, CancellationToken ct)
    {
        return await TransitionLiquidationPlanAsync(planId, "Submitted", "Rejected",
            updateSql: """
                update trading.liquidation_plans
                set status = 'Rejected',
                    approved_by = @actor,
                    approved_at = now(),
                    cancel_reason = @reason,
                    updated_at = now()
                where plan_id = @planId and status = @fromStatus
                """,
            actor, request.Reason, ct,
            extraArgs: new { reason = request.Reason });
    }

    public async Task<LiquidationPlanDto?> ExecuteLiquidationPlanAsync(Guid planId, string actor, ExecuteLiquidationPlanRequest request, CancellationToken ct)
    {
        return await TransitionLiquidationPlanAsync(planId, "Approved", "Executing",
            updateSql: """
                update trading.liquidation_plans
                set status = 'Executing',
                    executed_by = @actor,
                    executed_at = now(),
                    notes = coalesce(@notes, notes),
                    updated_at = now()
                where plan_id = @planId and status = @fromStatus
                """,
            actor, request.Notes, ct);
    }

    public async Task<LiquidationPlanDto?> CancelLiquidationPlanAsync(Guid planId, string actor, CancelLiquidationPlanRequest request, CancellationToken ct)
    {
        // Allow cancellation from Draft, Submitted, or Approved status
        return await TransitionLiquidationPlanAsync(planId, new[] { "Draft", "Submitted", "Approved" }, "Cancelled",
            updateSql: """
                update trading.liquidation_plans
                set status = 'Cancelled',
                    cancelled_by = @actor,
                    cancelled_at = now(),
                    cancel_reason = @reason,
                    updated_at = now()
                where plan_id = @planId and status = @fromStatus
                """,
            actor, request.Reason, ct,
            extraArgs: new { reason = request.Reason });
    }

    private async Task<LiquidationPlanDto?> TransitionLiquidationPlanAsync(
        Guid planId,
        string fromStatus,
        string toStatus,
        string updateSql,
        string actor,
        string? note,
        CancellationToken ct,
        object? extraArgs = null)
    {
        return await TransitionLiquidationPlanAsync(planId, new[] { fromStatus }, toStatus, updateSql, actor, note, ct, extraArgs);
    }

    private async Task<LiquidationPlanDto?> TransitionLiquidationPlanAsync(
        Guid planId,
        string[] allowedFrom,
        string toStatus,
        string updateSql,
        string actor,
        string? note,
        CancellationToken ct,
        object? extraArgs = null)
    {
        await using var conn = _connectionFactory();
        await conn.OpenAsync(ct);
        await using var tx = await conn.BeginTransactionAsync(ct);

        // Lock and check current status
        const string lockSql = """
            select status
            from trading.liquidation_plans
            where plan_id = @planId
            for update;
            """;

        var currentStatus = await conn.QuerySingleOrDefaultAsync<string>(
            new CommandDefinition(lockSql, new { planId }, transaction: tx, cancellationToken: ct));

        if (currentStatus is null || !allowedFrom.Contains(currentStatus, StringComparer.OrdinalIgnoreCase))
        {
            await tx.RollbackAsync(ct);
            return null;
        }

        var args = new DynamicParameters(extraArgs);
        args.Add("planId", planId);
        args.Add("actor", actor);
        args.Add("fromStatus", currentStatus);
        args.Add("notes", note);

        await conn.ExecuteAsync(
            new CommandDefinition(updateSql, args, transaction: tx, cancellationToken: ct));

        await tx.CommitAsync(ct);

        // Fetch and return updated plan
        return await GetLiquidationPlanAsync(planId, ct);
    }

    public async Task<LiquidationTaskDto> CreateLiquidationTaskAsync(Guid planId, string symbol, decimal targetQuantity, decimal? targetPrice, string actor, CancellationToken ct)
    {
        const string sql = """
            insert into trading.liquidation_tasks (
                task_id, plan_id, symbol, target_quantity, target_price, status, created_at, updated_at
            )
            values (
                gen_random_uuid(), @planId, upper(trim(@symbol)), @targetQuantity, @targetPrice, 'Pending', now(), now()
            )
            returning
                task_id as TaskId,
                plan_id as PlanId,
                symbol as Symbol,
                target_quantity as TargetQuantity,
                executed_quantity as ExecutedQuantity,
                target_price as TargetPrice,
                status as Status,
                order_batch_id as OrderBatchId,
                generated_order_count as GeneratedOrderCount,
                completed_order_count as CompletedOrderCount,
                average_execution_price as AverageExecutionPrice,
                started_at as StartedAt,
                completed_at as CompletedAt,
                error_message as ErrorMessage,
                retry_count as RetryCount,
                created_at as CreatedAt,
                updated_at as UpdatedAt,
                notes as Notes;
            """;

        await using var conn = _connectionFactory();
        var created = await conn.QuerySingleAsync<LiquidationTaskDto>(
            new CommandDefinition(sql, new
            {
                planId,
                symbol,
                targetQuantity,
                targetPrice
            }, cancellationToken: ct));

        return created;
    }

    public async Task<LiquidationTaskDto?> GetLiquidationTaskAsync(Guid taskId, CancellationToken ct)
    {
        const string sql = """
            select
                task_id as TaskId,
                plan_id as PlanId,
                symbol as Symbol,
                target_quantity as TargetQuantity,
                executed_quantity as ExecutedQuantity,
                target_price as TargetPrice,
                status as Status,
                order_batch_id as OrderBatchId,
                generated_order_count as GeneratedOrderCount,
                completed_order_count as CompletedOrderCount,
                average_execution_price as AverageExecutionPrice,
                started_at as StartedAt,
                completed_at as CompletedAt,
                error_message as ErrorMessage,
                retry_count as RetryCount,
                created_at as CreatedAt,
                updated_at as UpdatedAt,
                notes as Notes
            from trading.liquidation_tasks
            where task_id = @taskId;
            """;

        await using var conn = _connectionFactory();
        return await conn.QuerySingleOrDefaultAsync<LiquidationTaskDto>(
            new CommandDefinition(sql, new { taskId }, cancellationToken: ct));
    }

    public async Task<LiquidationTaskDto?> UpdateLiquidationTaskAsync(Guid taskId, UpdateLiquidationTaskRequest request, CancellationToken ct)
    {
        var task = await GetLiquidationTaskAsync(taskId, ct);
        if (task is null) return null;

        var updates = new List<string>();
        var args = new DynamicParameters();
        args.Add("taskId", taskId);

        if (request.TargetQuantity is not null) { updates.Add("target_quantity = @targetQuantity"); args.Add("targetQuantity", request.TargetQuantity); }
        if (request.TargetPrice is not null) { updates.Add("target_price = @targetPrice"); args.Add("targetPrice", request.TargetPrice); }
        if (request.Notes is not null) { updates.Add("notes = @notes"); args.Add("notes", request.Notes); }

        if (updates.Count == 0) return task;

        updates.Add("updated_at = now()");

        var sql = $"""
            update trading.liquidation_tasks
            set {string.Join(", ", updates)}
            where task_id = @taskId
            returning
                task_id as TaskId,
                plan_id as PlanId,
                symbol as Symbol,
                target_quantity as TargetQuantity,
                executed_quantity as ExecutedQuantity,
                target_price as TargetPrice,
                status as Status,
                order_batch_id as OrderBatchId,
                generated_order_count as GeneratedOrderCount,
                completed_order_count as CompletedOrderCount,
                average_execution_price as AverageExecutionPrice,
                started_at as StartedAt,
                completed_at as CompletedAt,
                error_message as ErrorMessage,
                retry_count as RetryCount,
                created_at as CreatedAt,
                updated_at as UpdatedAt,
                notes as Notes;
            """;

        await using var conn = _connectionFactory();
        return await conn.QuerySingleOrDefaultAsync<LiquidationTaskDto>(
            new CommandDefinition(sql, args, cancellationToken: ct));
    }

    public async Task<IReadOnlyList<LiquidationTaskDto>> GetLiquidationTasksAsync(Guid planId, CancellationToken ct)
    {
        const string sql = """
            select
                task_id as TaskId,
                plan_id as PlanId,
                symbol as Symbol,
                target_quantity as TargetQuantity,
                executed_quantity as ExecutedQuantity,
                target_price as TargetPrice,
                status as Status,
                order_batch_id as OrderBatchId,
                generated_order_count as GeneratedOrderCount,
                completed_order_count as CompletedOrderCount,
                average_execution_price as AverageExecutionPrice,
                started_at as StartedAt,
                completed_at as CompletedAt,
                error_message as ErrorMessage,
                retry_count as RetryCount,
                created_at as CreatedAt,
                updated_at as UpdatedAt,
                notes as Notes
            from trading.liquidation_tasks
            where plan_id = @planId
            order by symbol asc, created_at asc;
            """;

        await using var conn = _connectionFactory();
        var rows = await conn.QueryAsync<LiquidationTaskDto>(
            new CommandDefinition(sql, new { planId }, cancellationToken: ct));
        return rows.ToList();
    }

    public async Task<IReadOnlyList<LiquidationTaskDto>> GetLiquidationTasksByStatusAsync(Guid planId, LiquidationTaskStatus status, CancellationToken ct)
    {
        const string sql = """
            select
                task_id as TaskId,
                plan_id as PlanId,
                symbol as Symbol,
                target_quantity as TargetQuantity,
                executed_quantity as ExecutedQuantity,
                target_price as TargetPrice,
                status as Status,
                order_batch_id as OrderBatchId,
                generated_order_count as GeneratedOrderCount,
                completed_order_count as CompletedOrderCount,
                average_execution_price as AverageExecutionPrice,
                started_at as StartedAt,
                completed_at as CompletedAt,
                error_message as ErrorMessage,
                retry_count as RetryCount,
                created_at as CreatedAt,
                updated_at as UpdatedAt,
                notes as Notes
            from trading.liquidation_tasks
            where plan_id = @planId and status = @status
            order by created_at asc;
            """;

        await using var conn = _connectionFactory();
        var rows = await conn.QueryAsync<LiquidationTaskDto>(
            new CommandDefinition(sql, new { planId, status = status.ToString() }, cancellationToken: ct));
        return rows.ToList();
    }

    public async Task<AssignTaxLotsResponse> AssignTaxLotsAsync(AssignTaxLotsRequest request, string actor, CancellationToken ct)
    {
        // 1. Get the liquidation plan to validate
        const string getPlanSql = """
            select plan_id, portfolio_id, status, tax_lot_strategy
            from trading.liquidation_plans
            where plan_id = @planId;
            """;

        await using var conn = _connectionFactory();
        var plan = await conn.QuerySingleOrDefaultAsync<dynamic>(
            new CommandDefinition(getPlanSql, new { planId = request.PlanId }, cancellationToken: ct));

        if (plan is null)
        {
            return new AssignTaxLotsResponse(
                Success: false,
                PlanId: request.PlanId,
                Symbol: request.Symbol,
                RequestedQuantity: request.Quantity,
                AssignedQuantity: 0m,
                AssignedLotCount: 0,
                Message: $"Liquidation plan {request.PlanId} not found",
                Assignments: Array.Empty<TaxLotAssignmentDto>(),
                AssignedAt: DateTimeOffset.UtcNow);
        }

        // Check if plan is in a state that allows tax lot assignment
        string planStatus = plan.status;
        if (planStatus != "Draft" && planStatus != "Approved")
        {
            return new AssignTaxLotsResponse(
                Success: false,
                PlanId: request.PlanId,
                Symbol: request.Symbol,
                RequestedQuantity: request.Quantity,
                AssignedQuantity: 0m,
                AssignedLotCount: 0,
                Message: $"Cannot assign tax lots to plan in status '{planStatus}'",
                Assignments: Array.Empty<TaxLotAssignmentDto>(),
                AssignedAt: DateTimeOffset.UtcNow);
        }

        // 2. Get available tax lots for the portfolio and symbol
        var taxLotQuery = new TaxLotQuery(
            PortfolioId: (Guid)plan.portfolio_id,
            Symbol: request.Symbol,
            IsActive: true,
            HasAvailableQuantity: true,
            Page: 1,
            PageSize: 1000);

        var availableLots = await GetTaxLotsAsync(taxLotQuery, ct);

        if (availableLots.Count == 0)
        {
            return new AssignTaxLotsResponse(
                Success: false,
                PlanId: request.PlanId,
                Symbol: request.Symbol,
                RequestedQuantity: request.Quantity,
                AssignedQuantity: 0m,
                AssignedLotCount: 0,
                Message: $"No available tax lots found for symbol {request.Symbol}",
                Assignments: Array.Empty<TaxLotAssignmentDto>(),
                AssignedAt: DateTimeOffset.UtcNow);
        }

        // 3. Validate if requested quantity can be satisfied
        var validationResult = _taxLotSelectionService.ValidateQuantity(availableLots, request.Quantity);
        if (!validationResult.CanSatisfy)
        {
            return new AssignTaxLotsResponse(
                Success: false,
                PlanId: request.PlanId,
                Symbol: request.Symbol,
                RequestedQuantity: request.Quantity,
                AssignedQuantity: 0m,
                AssignedLotCount: 0,
                Message: $"Insufficient available quantity. Requested: {request.Quantity}, Available: {validationResult.AvailableQuantity}",
                Assignments: Array.Empty<TaxLotAssignmentDto>(),
                AssignedAt: DateTimeOffset.UtcNow);
        }

        // 4. Select tax lots based on strategy (use plan's strategy if not overridden in request)
        var strategy = request.Strategy;
        var selectedLots = _taxLotSelectionService.SelectTaxLots(
            availableLots,
            request.Quantity,
            strategy);

        if (selectedLots.Count == 0)
        {
            return new AssignTaxLotsResponse(
                Success: false,
                PlanId: request.PlanId,
                Symbol: request.Symbol,
                RequestedQuantity: request.Quantity,
                AssignedQuantity: 0m,
                AssignedLotCount: 0,
                Message: "Tax lot selection returned no results",
                Assignments: Array.Empty<TaxLotAssignmentDto>(),
                AssignedAt: DateTimeOffset.UtcNow);
        }

        // 5. If dry run, return the selection without saving
        if (request.DryRun)
        {
            var dryRunAssignments = selectedLots.Select(lot => new TaxLotAssignmentDto(
                AssignmentId: Guid.NewGuid(),
                LotId: lot.LotId,
                TaskId: null,
                OrderId: null,
                AssignedQuantity: lot.AssignedQuantity,
                AssignedAt: DateTimeOffset.UtcNow,
                AssignedBy: actor,
                IsReleased: false,
                ReleasedAt: null,
                ReleaseReason: null)).ToList();

            return new AssignTaxLotsResponse(
                Success: true,
                PlanId: request.PlanId,
                Symbol: request.Symbol,
                RequestedQuantity: request.Quantity,
                AssignedQuantity: selectedLots.Sum(lot => lot.AssignedQuantity),
                AssignedLotCount: selectedLots.Count,
                Message: $"Dry run: {selectedLots.Count} lots selected for {selectedLots.Sum(lot => lot.AssignedQuantity)} quantity",
                Assignments: dryRunAssignments,
                AssignedAt: DateTimeOffset.UtcNow);
        }

        // 6. Create liquidation task for this symbol if it doesn't exist
        const string getOrCreateTaskSql = """
            insert into trading.liquidation_tasks (
                task_id, plan_id, symbol, target_quantity, status, created_at, updated_at
            )
            values (
                gen_random_uuid(), @planId, @symbol, @targetQuantity, 'Pending', now(), now()
            )
            on conflict (plan_id, symbol) do update set
                target_quantity = excluded.target_quantity,
                updated_at = now()
            returning task_id;
            """;

        var taskId = await conn.QuerySingleAsync<Guid>(
            new CommandDefinition(getOrCreateTaskSql, new
            {
                planId = request.PlanId,
                symbol = request.Symbol,
                targetQuantity = request.Quantity
            }, cancellationToken: ct));

        // 7. Create tax lot assignments in database
        var assignments = new List<TaxLotAssignmentDto>();
        var assignedAt = DateTimeOffset.UtcNow;

        foreach (var selectedLot in selectedLots)
        {
            // Reserve the quantity from the tax lot
            const string updateTaxLotSql = """
                update trading.tax_lots
                set available_quantity = available_quantity - @assignedQuantity,
                    reserved_quantity = reserved_quantity + @assignedQuantity,
                    updated_at = now()
                where lot_id = @lotId and available_quantity >= @assignedQuantity;
                """;

            var rowsAffected = await conn.ExecuteAsync(
                new CommandDefinition(updateTaxLotSql, new
                {
                    lotId = selectedLot.LotId,
                    assignedQuantity = selectedLot.AssignedQuantity
                }, cancellationToken: ct));

            if (rowsAffected == 0)
            {
                // Failed to reserve quantity - this shouldn't happen if validation passed
                continue;
            }

            // Create tax lot assignment
            const string insertAssignmentSql = """
                insert into trading.tax_lot_assignments (
                    assignment_id, lot_id, task_id, assigned_quantity, assigned_at, assigned_by,
                    is_released, created_at
                )
                values (
                    gen_random_uuid(), @lotId, @taskId, @assignedQuantity, @assignedAt, @assignedBy,
                    false, now()
                )
                returning
                    assignment_id as AssignmentId,
                    lot_id as LotId,
                    task_id as TaskId,
                    null as OrderId,
                    assigned_quantity as AssignedQuantity,
                    assigned_at as AssignedAt,
                    assigned_by as AssignedBy,
                    is_released as IsReleased,
                    released_at as ReleasedAt,
                    release_reason as ReleaseReason;
                """;

            var assignment = await conn.QuerySingleAsync<TaxLotAssignmentDto>(
                new CommandDefinition(insertAssignmentSql, new
                {
                    lotId = selectedLot.LotId,
                    taskId = taskId,
                    assignedQuantity = selectedLot.AssignedQuantity,
                    assignedAt = assignedAt,
                    assignedBy = actor
                }, cancellationToken: ct));

            assignments.Add(assignment);
        }

        // 8. Update liquidation task status if we have assignments
        if (assignments.Count > 0)
        {
            const string updateTaskSql = """
                update trading.liquidation_tasks
                set status = 'Pending',
                    updated_at = now()
                where task_id = @taskId;
                """;

            await conn.ExecuteAsync(
                new CommandDefinition(updateTaskSql, new { taskId }, cancellationToken: ct));
        }

        // 9. Return response
        var totalAssigned = assignments.Sum(a => a.AssignedQuantity);
        var success = totalAssigned > 0;

        return new AssignTaxLotsResponse(
            Success: success,
            PlanId: request.PlanId,
            Symbol: request.Symbol,
            RequestedQuantity: request.Quantity,
            AssignedQuantity: totalAssigned,
            AssignedLotCount: assignments.Count,
            Message: success
                ? $"Successfully assigned {totalAssigned} quantity from {assignments.Count} lots"
                : "Failed to assign any tax lots",
            Assignments: assignments,
            AssignedAt: assignedAt);
    }

    public async Task<IReadOnlyList<TaxLotDto>> GetTaxLotsAsync(TaxLotQuery query, CancellationToken ct)
    {
        var sb = new StringBuilder();
        sb.AppendLine("""
            select
                lot_id as LotId,
                portfolio_id as PortfolioId,
                symbol as Symbol,
                asset_class as AssetClass,
                quantity as Quantity,
                available_quantity as AvailableQuantity,
                reserved_quantity as ReservedQuantity,
                cost_basis as CostBasis,
                cost_per_unit as CostPerUnit,
                purchase_date as PurchaseDate,
                settlement_date as SettlementDate,
                source_execution_id as SourceExecutionId,
                is_active as IsActive,
                created_at as CreatedAt,
                updated_at as UpdatedAt,
                notes as Notes
            from trading.tax_lots
            where portfolio_id = @portfolioId
            """);

        var args = new DynamicParameters();
        args.Add("portfolioId", query.PortfolioId);

        if (!string.IsNullOrWhiteSpace(query.Symbol))
        {
            sb.AppendLine("  and symbol = upper(trim(@symbol))");
            args.Add("symbol", query.Symbol);
        }

        if (query.IsActive is not null)
        {
            sb.AppendLine("  and is_active = @isActive");
            args.Add("isActive", query.IsActive.Value);
        }

        if (query.HasAvailableQuantity is true)
        {
            sb.AppendLine("  and available_quantity > 0");
        }
        else if (query.HasAvailableQuantity is false)
        {
            sb.AppendLine("  and available_quantity <= 0");
        }

        sb.AppendLine("order by purchase_date asc");
        sb.AppendLine("limit @pageSize offset @offset");

        var pageSize = Math.Clamp(query.PageSize, 1, 1000);
        var offset = Math.Max(0, (query.Page - 1) * pageSize);
        args.Add("pageSize", pageSize);
        args.Add("offset", offset);

        await using var conn = _connectionFactory();
        var rows = await conn.QueryAsync<TaxLotDto>(
            new CommandDefinition(sb.ToString(), args, cancellationToken: ct));
        return rows.ToList();
    }

    public async Task<TaxLotDto> CreateTaxLotAsync(Guid portfolioId, CreateTaxLotRequest request, string actor, CancellationToken ct)
    {
        const string sql = """
            insert into trading.tax_lots (
                lot_id, portfolio_id, symbol, quantity, cost_basis, cost_per_unit,
                purchase_date, settlement_date, source_execution_id,
                available_quantity, reserved_quantity, is_active, created_at, updated_at, notes
            )
            values (
                gen_random_uuid(), @portfolioId, upper(trim(@symbol)), @quantity, @costBasis, @costPerUnit,
                @purchaseDate, coalesce(@settlementDate, @purchaseDate), @sourceExecutionId,
                @quantity, 0, true, now(), now(), @notes
            )
            returning
                lot_id as LotId,
                portfolio_id as PortfolioId,
                symbol as Symbol,
                asset_class as AssetClass,
                quantity as Quantity,
                available_quantity as AvailableQuantity,
                reserved_quantity as ReservedQuantity,
                cost_basis as CostBasis,
                cost_per_unit as CostPerUnit,
                purchase_date as PurchaseDate,
                settlement_date as SettlementDate,
                extract(epoch from (now() - purchase_date)) / 86400 as HoldingDays,
                source_execution_id as SourceExecutionId,
                is_active as IsActive,
                created_at as CreatedAt,
                updated_at as UpdatedAt,
                notes as Notes;
            """;

        await using var conn = _connectionFactory();
        var created = await conn.QuerySingleAsync<TaxLotDto>(
            new CommandDefinition(sql, new
            {
                portfolioId,
                symbol = request.Symbol,
                quantity = request.Quantity,
                costBasis = request.CostBasis,
                costPerUnit = request.CostPerUnit,
                purchaseDate = request.PurchaseDate,
                settlementDate = request.SettlementDate,
                sourceExecutionId = request.SourceExecutionId,
                notes = request.Notes
            }, cancellationToken: ct));

        return created;
    }

    public async Task<TaxLotDto?> UpdateTaxLotAsync(Guid lotId, UpdateTaxLotRequest request, CancellationToken ct)
    {
        var sb = new StringBuilder();
        sb.AppendLine("update trading.tax_lots set updated_at = now()");
        var args = new DynamicParameters();
        args.Add("lotId", lotId);

        if (request.Quantity.HasValue)
        {
            sb.AppendLine(", quantity = @quantity");
            args.Add("quantity", request.Quantity.Value);
        }
        if (request.CostBasis.HasValue)
        {
            sb.AppendLine(", cost_basis = @costBasis");
            args.Add("costBasis", request.CostBasis.Value);
        }
        if (request.CostPerUnit.HasValue)
        {
            sb.AppendLine(", cost_per_unit = @costPerUnit");
            args.Add("costPerUnit", request.CostPerUnit.Value);
        }
        if (request.PurchaseDate.HasValue)
        {
            sb.AppendLine(", purchase_date = @purchaseDate");
            args.Add("purchaseDate", request.PurchaseDate.Value);
        }
        if (request.SettlementDate.HasValue)
        {
            sb.AppendLine(", settlement_date = @settlementDate");
            args.Add("settlementDate", request.SettlementDate.Value);
        }
        if (request.IsActive.HasValue)
        {
            sb.AppendLine(", is_active = @isActive");
            args.Add("isActive", request.IsActive.Value);
        }
        if (request.AvailableQuantity.HasValue)
        {
            sb.AppendLine(", available_quantity = @availableQuantity");
            args.Add("availableQuantity", request.AvailableQuantity.Value);
        }
        if (request.Notes is not null)
        {
            sb.AppendLine(", notes = @notes");
            args.Add("notes", request.Notes);
        }

        sb.AppendLine("""
            where lot_id = @lotId
            returning
                lot_id as LotId,
                portfolio_id as PortfolioId,
                symbol as Symbol,
                asset_class as AssetClass,
                quantity as Quantity,
                available_quantity as AvailableQuantity,
                reserved_quantity as ReservedQuantity,
                cost_basis as CostBasis,
                cost_per_unit as CostPerUnit,
                purchase_date as PurchaseDate,
                settlement_date as SettlementDate,
                extract(epoch from (now() - purchase_date)) / 86400 as HoldingDays,
                source_execution_id as SourceExecutionId,
                is_active as IsActive,
                created_at as CreatedAt,
                updated_at as UpdatedAt,
                notes as Notes;
            """);

        await using var conn = _connectionFactory();
        var updated = await conn.QuerySingleOrDefaultAsync<TaxLotDto>(
            new CommandDefinition(sb.ToString(), args, cancellationToken: ct));

        return updated;
    }

    public async Task<IReadOnlyList<TaxLotAssignmentDto>> GetTaxLotAssignmentsAsync(Guid taskId, CancellationToken ct)
    {
        const string sql = """
            select
                assignment_id as AssignmentId,
                lot_id as LotId,
                task_id as TaskId,
                order_id as OrderId,
                assigned_quantity as AssignedQuantity,
                assigned_at as AssignedAt,
                assigned_by as AssignedBy,
                is_released as IsReleased,
                released_at as ReleasedAt,
                release_reason as ReleaseReason
            from trading.tax_lot_assignments
            where task_id = @taskId
            order by assigned_at desc;
            """;

        await using var conn = _connectionFactory();
        var rows = await conn.QueryAsync<TaxLotAssignmentDto>(
            new CommandDefinition(sql, new { taskId }, cancellationToken: ct));

        return rows.ToList();
    }

    public async Task<bool> ReleaseTaxLotAssignmentAsync(Guid assignmentId, string releaseReason, string actor, CancellationToken ct)
    {
        await using var conn = _connectionFactory();
        await using var tx = await conn.BeginTransactionAsync(ct);

        try
        {
            // 1. Get the assignment details with row-level lock
            const string getAssignmentSql = """
                select
                    a.assignment_id as AssignmentId,
                    a.lot_id as LotId,
                    a.assigned_quantity as AssignedQuantity,
                    a.is_released as IsReleased
                from trading.tax_lot_assignments a
                where a.assignment_id = @assignmentId
                for update of a skip locked;
                """;

            var assignment = await conn.QuerySingleOrDefaultAsync(
                new CommandDefinition(getAssignmentSql, new { assignmentId }, cancellationToken: ct, transaction: tx));

            if (assignment is null)
                return false;

            if (assignment.IsReleased)
                return false; // Already released

            var lotId = (Guid)assignment.LotId;
            var assignedQuantity = (decimal)assignment.AssignedQuantity;

            // 2. Release the reserved quantity back to available
            const string updateTaxLotSql = """
                update trading.tax_lots
                set available_quantity = available_quantity + @assignedQuantity,
                    reserved_quantity = reserved_quantity - @assignedQuantity,
                    updated_at = now()
                where lot_id = @lotId;
                """;

            await conn.ExecuteAsync(
                new CommandDefinition(updateTaxLotSql, new { lotId, assignedQuantity }, cancellationToken: ct, transaction: tx));

            // 3. Mark assignment as released
            const string releaseAssignmentSql = """
                update trading.tax_lot_assignments
                set is_released = true,
                    released_at = now(),
                    release_reason = @releaseReason
                where assignment_id = @assignmentId;
                """;

            await conn.ExecuteAsync(
                new CommandDefinition(releaseAssignmentSql, new { assignmentId, releaseReason }, cancellationToken: ct, transaction: tx));

            await tx.CommitAsync(ct);
            return true;
        }
        catch
        {
            await tx.RollbackAsync(ct);
            throw;
        }
    }

    public async Task<BulkOrderBatchDto> CreateBulkOrdersAsync(CreateBulkOrdersRequest request, string actor, CancellationToken ct)
    {
        await using var conn = _connectionFactory();
        await conn.OpenAsync(ct);
        await using var tx = await conn.BeginTransactionAsync(ct);

        try
        {
            // 1. Get the liquidation plan to verify
            const string getPlanSql = """
                select plan_id, portfolio_id, status, total_target_value, executed_value
                from trading.liquidation_plans
                where plan_id = @planId
                for update;
                """;

            var plan = await conn.QuerySingleOrDefaultAsync<dynamic>(
                new CommandDefinition(getPlanSql, new { planId = request.PlanId }, transaction: tx, cancellationToken: ct));

            if (plan is null)
                throw new InvalidOperationException($"Liquidation plan {request.PlanId} not found");

            string planStatus = plan.status;
            if (planStatus != "Executing" && planStatus != "Approved")
                throw new InvalidOperationException($"Cannot create orders for plan in status '{planStatus}'");

            var portfolioId = (Guid)plan.portfolio_id;

            // 2. Get the specified tasks with their tax lot assignments
            const string getTasksSql = """
                select
                    t.task_id as TaskId,
                    t.plan_id as PlanId,
                    t.symbol as Symbol,
                    t.target_quantity as TargetQuantity,
                    t.executed_quantity as ExecutedQuantity,
                    t.status as Status
                from trading.liquidation_tasks t
                where t.plan_id = @planId and t.task_id = any(@taskIds)
                for update of t;
                """;

            var tasks = (await conn.QueryAsync<dynamic>(
                new CommandDefinition(getTasksSql, new { planId = request.PlanId, taskIds = request.TaskIds.ToArray() }, transaction: tx, cancellationToken: ct))).ToList();

            if (tasks.Count == 0)
                throw new InvalidOperationException("No valid tasks found for the given task IDs");

            // 3. Get assignments for each task
            const string getAssignmentsSql = """
                select
                    a.assignment_id as AssignmentId,
                    a.lot_id as LotId,
                    a.task_id as TaskId,
                    a.assigned_quantity as AssignedQuantity,
                    a.is_released as IsReleased,
                    tl.cost_per_unit as CostPerUnit
                from trading.tax_lot_assignments a
                join trading.tax_lots tl on a.lot_id = tl.lot_id
                where a.task_id = any(@taskIds)
                  and a.is_released = false
                  and a.order_id is null
                for update of a;
                """;

            var assignments = (await conn.QueryAsync<dynamic>(
                new CommandDefinition(getAssignmentsSql, new { taskIds = request.TaskIds.ToArray() }, transaction: tx, cancellationToken: ct))).ToList();

            if (assignments.Count == 0)
                throw new InvalidOperationException("No unassigned tax lot assignments found for the specified tasks");

            // 4. Create Sell orders for each assignment
            var orderIds = new List<Guid>();
            var totalQuantity = 0m;
            var totalEstimatedProceeds = 0m;
            var createdOrderCount = 0;
            var failedOrderCount = 0;

            const string createOrderSql = """
                insert into trading.orders (
                    portfolio_id, side, symbol, order_type, quantity, limit_price, status, notes, created_by, created_at, updated_at
                )
                values (
                    @portfolioId, 'Sell', @symbol, 'Market', @quantity, @limitPrice, 'Draft', @notes, @actor, now(), now()
                )
                returning order_id as OrderId;
                """;

            const string updateAssignmentSql = """
                update trading.tax_lot_assignments
                set order_id = @orderId
                where assignment_id = @assignmentId;
                """;

            // Group assignments by task to get symbol info
            var taskLookup = tasks.ToDictionary(t => (Guid)t.TaskId, t => (string)t.Symbol);

            foreach (var assignment in assignments)
            {
                var taskId = (Guid)assignment.TaskId;
                if (!taskLookup.TryGetValue(taskId, out var symbol))
                    continue;

                var quantity = (decimal)assignment.AssignedQuantity;
                var costPerUnit = (decimal)assignment.CostPerUnit;

                // Check order size limit
                var orderQuantity = quantity;
                if (request.OrderSizeLimit.HasValue && quantity > request.OrderSizeLimit.Value)
                {
                    orderQuantity = request.OrderSizeLimit.Value;
                    // For simplicity, we'll split into multiple orders in a future enhancement
                    // For now, cap at the limit
                }

                try
                {
                    var orderId = await conn.QuerySingleAsync<Guid>(
                        new CommandDefinition(createOrderSql, new
                        {
                            portfolioId,
                            symbol,
                            quantity = orderQuantity,
                            limitPrice = request.DryRun ? (decimal?)null : costPerUnit,
                            notes = $"Auto-generated from liquidation plan {request.PlanId}, task {taskId}",
                            actor
                        }, transaction: tx, cancellationToken: ct));

                    // Update assignment with order ID
                    await conn.ExecuteAsync(
                        new CommandDefinition(updateAssignmentSql, new { orderId, assignmentId = (Guid)assignment.AssignmentId }, transaction: tx, cancellationToken: ct));

                    orderIds.Add(orderId);
                    totalQuantity += orderQuantity;
                    totalEstimatedProceeds += orderQuantity * costPerUnit;
                    createdOrderCount++;
                }
                catch
                {
                    failedOrderCount++;
                }
            }

            // 5. Create bulk order batch record
            var batchId = Guid.NewGuid();
            var batchStatus = failedOrderCount > 0 && createdOrderCount > 0 ? "COMPLETED" : failedOrderCount > 0 ? "FAILED" : "COMPLETED";
            var now = DateTimeOffset.UtcNow;

            const string insertBatchSql = """
                insert into trading.bulk_order_batches (
                    batch_id, plan_id, total_orders, created_orders, failed_orders,
                    total_quantity, estimated_proceeds, status, created_at, completed_at, created_by
                )
                values (
                    @batchId, @planId, @totalOrders, @createdOrders, @failedOrders,
                    @totalQuantity, @estimatedProceeds, @status, @createdAt, @completedAt, @createdBy
                )
                returning
                    batch_id as BatchId,
                    plan_id as PlanId,
                    total_orders as TotalOrders,
                    created_orders as CreatedOrders,
                    failed_orders as FailedOrders,
                    total_quantity as TotalQuantity,
                    estimated_proceeds as EstimatedProceeds,
                    status as Status,
                    created_at as CreatedAt,
                    completed_at as CompletedAt,
                    created_by as CreatedBy;
                """;

            var batch = await conn.QuerySingleAsync<BulkOrderBatchDto>(
                new CommandDefinition(insertBatchSql, new
                {
                    batchId,
                    planId = request.PlanId,
                    totalOrders = createdOrderCount + failedOrderCount,
                    createdOrders = createdOrderCount,
                    failedOrders = failedOrderCount,
                    totalQuantity,
                    estimatedProceeds = totalEstimatedProceeds,
                    status = batchStatus,
                    createdAt = now,
                    completedAt = now,
                    createdBy = actor
                }, transaction: tx, cancellationToken: ct));

            // 6. Update tasks with batch info
            const string updateTaskBatchSql = """
                update trading.liquidation_tasks
                set order_batch_id = @orderBatchId,
                    generated_order_count = @generatedOrderCount,
                    status = case when @generatedOrderCount > 0 then 'OrdersCreated' else status end,
                    updated_at = now()
                where task_id = @taskId;
                """;

            foreach (var task in tasks)
            {
                var taskId = (Guid)task.TaskId;
                var taskAssignments = assignments.Where(a => (Guid)a.TaskId == taskId).ToList();
                await conn.ExecuteAsync(
                    new CommandDefinition(updateTaskBatchSql, new
                    {
                        orderBatchId = batchId.ToString(),
                        generatedOrderCount = taskAssignments.Count,
                        taskId
                    }, transaction: tx, cancellationToken: ct));
            }

            await tx.CommitAsync(ct);
            return batch;
        }
        catch
        {
            await tx.RollbackAsync(ct);
            throw;
        }
    }

    public async Task<BulkOrderBatchDto?> GetBulkOrderBatchAsync(Guid batchId, CancellationToken ct)
    {
        const string sql = """
            select
                batch_id as BatchId,
                plan_id as PlanId,
                total_orders as TotalOrders,
                created_orders as CreatedOrders,
                failed_orders as FailedOrders,
                total_quantity as TotalQuantity,
                estimated_proceeds as EstimatedProceeds,
                status as Status,
                created_at as CreatedAt,
                completed_at as CompletedAt,
                created_by as CreatedBy
            from trading.bulk_order_batches
            where batch_id = @batchId;
            """;

        await using var conn = _connectionFactory();
        return await conn.QuerySingleOrDefaultAsync<BulkOrderBatchDto>(
            new CommandDefinition(sql, new { batchId }, cancellationToken: ct));
    }

    public async Task<IReadOnlyList<TaxLotSelectionStrategy>> GetAvailableTaxLotStrategiesAsync(CancellationToken ct)
    {
        return new List<TaxLotSelectionStrategy>
        {
            TaxLotSelectionStrategy.FIFO,
            TaxLotSelectionStrategy.LIFO,
            TaxLotSelectionStrategy.HighestCost,
            TaxLotSelectionStrategy.SpecificIdentification,
            TaxLotSelectionStrategy.WeightedAverage
        };
    }

    public async Task<LiquidationProgressDto> GetLiquidationProgressAsync(Guid planId, CancellationToken ct)
    {
        const string sql = """
            select
                lp.plan_id as PlanId,
                coalesce(lt.total_tasks, 0) as TotalTasks,
                coalesce(lt.completed_tasks, 0) as CompletedTasks,
                coalesce(lt.pending_tasks, 0) as PendingTasks,
                coalesce(lt.failed_tasks, 0) as FailedTasks,
                lp.total_target_value as TotalTargetValue,
                coalesce(lp.executed_value, 0) as ExecutedValue,
                case when coalesce(lp.total_target_value, 0) > 0
                    then (coalesce(lp.executed_value, 0) / lp.total_target_value) * 100
                    else coalesce(lt.completed_pct, 0)
                end as ProgressPercentage,
                lp.updated_at as LastUpdated
            from trading.liquidation_plans lp
            left join (
                select
                    plan_id,
                    count(*) as total_tasks,
                    count(case when status = 'Completed' then 1 end) as completed_tasks,
                    count(case when status = 'Pending' or status = 'GeneratingOrders' or status = 'OrdersCreated' or status = 'Executing' then 1 end) as pending_tasks,
                    count(case when status = 'Failed' then 1 end) as failed_tasks,
                    case when count(*) > 0
                        then (count(case when status = 'Completed' then 1 end)::decimal / count(*)) * 100
                        else 0
                    end as completed_pct
                from trading.liquidation_tasks
                group by plan_id
            ) lt on lp.plan_id = lt.plan_id
            where lp.plan_id = @planId;
            """;

        await using var conn = _connectionFactory();
        var progress = await conn.QuerySingleOrDefaultAsync<LiquidationProgressDto>(
            new CommandDefinition(sql, new { planId }, cancellationToken: ct));

        if (progress is null)
        {
            return new LiquidationProgressDto(
                PlanId: planId,
                TotalTasks: 0,
                CompletedTasks: 0,
                PendingTasks: 0,
                FailedTasks: 0,
                TotalTargetValue: null,
                ExecutedValue: 0m,
                ProgressPercentage: 0m,
                EstimatedCompletionTime: null,
                LastUpdated: DateTimeOffset.UtcNow);
        }

        return progress;
    }

    // ====================================================================
    // Phase 3: Rebalancing Engine
    // ====================================================================

    private const string RebalanceRunSelectColumns = """
        rr.run_id as RunId,
        rr.portfolio_id as PortfolioId,
        (select name from trading.portfolios where portfolio_id = rr.portfolio_id) as PortfolioName,
        rr.allocation_plan_id as AllocationPlanId,
        (select name from trading.allocation_plans where plan_id = rr.allocation_plan_id) as AllocationPlanName,
        rr.trigger_type as TriggerType,
        rr.status as Status,
        rr.total_deviation_before as TotalDeviationBefore,
        rr.total_deviation_after as TotalDeviationAfter,
        rr.total_portfolio_value as TotalPortfolioValue,
        rr.currency as Currency,
        rr.total_orders as TotalOrders,
        rr.buy_orders as BuyOrders,
        rr.sell_orders as SellOrders,
        rr.estimated_turnover as EstimatedTurnover,
        rr.estimated_cost as EstimatedCost,
        rr.tolerance_threshold as ToleranceThreshold,
        rr.is_within_tolerance as IsWithinTolerance,
        rr.notes as Notes,
        rr.created_by as CreatedBy,
        rr.created_at as CreatedAt,
        rr.approved_by as ApprovedBy,
        rr.approved_at as ApprovedAt,
        rr.executed_by as ExecutedBy,
        rr.executed_at as ExecutedAt,
        rr.cancelled_by as CancelledBy,
        rr.cancelled_at as CancelledAt,
        rr.cancel_reason as CancelReason,
        rr.updated_at as UpdatedAt
    """;

    private const string RebalanceOrderSelectColumns = """
        ro.order_id as OrderId,
        ro.run_id as RunId,
        ro.target_id as TargetId,
        ro.category as Category,
        ro.symbol as Symbol,
        ro.action as Action,
        ro.current_percentage as CurrentPercentage,
        ro.target_percentage as TargetPercentage,
        ro.deviation as Deviation,
        ro.current_value as CurrentValue,
        ro.target_value as TargetValue,
        ro.estimated_quantity as EstimatedQuantity,
        ro.estimated_price as EstimatedPrice,
        ro.estimated_value as EstimatedValue,
        ro.priority as Priority,
        ro.is_selected as IsSelected,
        ro.is_executed as IsExecuted,
        ro.executed_order_id as ExecutedOrderId,
        ro.notes as Notes,
        ro.created_at as CreatedAt
    """;

    private const string RebalanceThresholdSelectColumns = """
        rt.threshold_id as ThresholdId,
        rt.portfolio_id as PortfolioId,
        rt.allocation_target_id as AllocationTargetId,
        (select category from trading.allocation_targets where target_id = rt.allocation_target_id) as Category,
        (select symbol from trading.allocation_targets where target_id = rt.allocation_target_id) as Symbol,
        rt.drift_threshold as DriftThreshold,
        rt.min_trigger_days as MinTriggerDays,
        rt.is_enabled as IsEnabled,
        rt.last_triggered_at as LastTriggeredAt,
        rt.notes as Notes,
        rt.created_at as CreatedAt,
        rt.updated_at as UpdatedAt
    """;

    private const string RebalanceScheduleSelectColumns = """
        rs.schedule_id as ScheduleId,
        rs.portfolio_id as PortfolioId,
        (select name from trading.portfolios where portfolio_id = rs.portfolio_id) as PortfolioName,
        rs.allocation_plan_id as AllocationPlanId,
        (select name from trading.allocation_plans where plan_id = rs.allocation_plan_id) as AllocationPlanName,
        rs.name as Name,
        rs.cron_expression as CronExpression,
        rs.is_enabled as IsEnabled,
        rs.last_run_at as LastRunAt,
        rs.last_run_status as LastRunStatus,
        rs.next_run_at as NextRunAt,
        rs.total_runs as TotalRuns,
        rs.notes as Notes,
        rs.created_at as CreatedAt,
        rs.updated_at as UpdatedAt
    """;

    // ----- Rebalance Run -----

    public async Task<RebalanceRunDto> CreateRebalanceRunAsync(CreateRebalanceRunRequest request, string actor, CancellationToken ct)
    {
        const string sql = $"""
            insert into trading.rebalance_runs (
                run_id, portfolio_id, allocation_plan_id, trigger_type, status,
                total_portfolio_value, currency, total_orders, buy_orders, sell_orders,
                estimated_turnover, estimated_cost, tolerance_threshold, is_within_tolerance,
                notes, created_by, created_at, updated_at
            )
            values (
                gen_random_uuid(), @portfolioId, @allocationPlanId, @triggerType, 'Draft',
                0, 'USD', 0, 0, 0,
                0, null, 5.0, true,
                @notes, @actor, now(), now()
            )
            returning {RebalanceRunSelectColumns}
            """;

        await using var conn = _connectionFactory();
        return await conn.QuerySingleAsync<RebalanceRunDto>(
            new CommandDefinition(sql, new
            {
                portfolioId = request.PortfolioId,
                allocationPlanId = request.AllocationPlanId,
                triggerType = request.TriggerType.ToString(),
                notes = request.Notes,
                actor
            }, cancellationToken: ct));
    }

    public async Task<RebalanceRunDto?> GetRebalanceRunAsync(Guid runId, CancellationToken ct)
    {
        var sql = $"""
            select {RebalanceRunSelectColumns}
            from trading.rebalance_runs rr
            where rr.run_id = @runId
            """;

        await using var conn = _connectionFactory();
        return await conn.QuerySingleOrDefaultAsync<RebalanceRunDto>(
            new CommandDefinition(sql, new { runId }, cancellationToken: ct));
    }

    public async Task<IReadOnlyList<RebalanceRunDto>> GetRebalanceRunsAsync(RebalanceRunQuery query, CancellationToken ct)
    {
        var sb = new StringBuilder();
        sb.Append($"""
            select {RebalanceRunSelectColumns}
            from trading.rebalance_runs rr
            where 1=1
            """);

        var args = new DynamicParameters();

        if (query.PortfolioId is not null)
        {
            sb.AppendLine("  and rr.portfolio_id = @portfolioId");
            args.Add("portfolioId", query.PortfolioId);
        }

        if (query.AllocationPlanId is not null)
        {
            sb.AppendLine("  and rr.allocation_plan_id = @allocationPlanId");
            args.Add("allocationPlanId", query.AllocationPlanId);
        }

        if (query.Status is not null)
        {
            sb.AppendLine("  and rr.status = @status");
            args.Add("status", query.Status.Value.ToString());
        }

        if (query.TriggerType is not null)
        {
            sb.AppendLine("  and rr.trigger_type = @triggerType");
            args.Add("triggerType", query.TriggerType.Value.ToString());
        }

        if (!string.IsNullOrWhiteSpace(query.CreatedBy))
        {
            sb.AppendLine("  and rr.created_by = @createdBy");
            args.Add("createdBy", query.CreatedBy);
        }

        if (query.FromDate is not null)
        {
            sb.AppendLine("  and rr.created_at >= @fromDate");
            args.Add("fromDate", query.FromDate);
        }

        if (query.ToDate is not null)
        {
            sb.AppendLine("  and rr.created_at <= @toDate");
            args.Add("toDate", query.ToDate);
        }

        sb.AppendLine("order by rr.created_at desc");
        sb.AppendLine("limit @limit offset @offset");

        var limit = Math.Clamp(query.PageSize, 1, 200);
        var offset = Math.Max(0, (query.Page - 1) * limit);
        args.Add("limit", limit);
        args.Add("offset", offset);

        await using var conn = _connectionFactory();
        var rows = await conn.QueryAsync<RebalanceRunDto>(
            new CommandDefinition(sb.ToString(), args, cancellationToken: ct));
        return rows.ToList();
    }

    public async Task<RebalanceRunDto?> UpdateRebalanceRunStatusAsync(Guid runId, string newStatus, CancellationToken ct)
    {
        const string sql = $"""
            update trading.rebalance_runs
            set status = @newStatus,
                updated_at = now()
            where run_id = @runId
            returning {RebalanceRunSelectColumns}
            """;

        await using var conn = _connectionFactory();
        return await conn.QuerySingleOrDefaultAsync<RebalanceRunDto>(
            new CommandDefinition(sql, new { runId, newStatus }, cancellationToken: ct));
    }

    public async Task<RebalanceRunDto?> ApproveRebalanceRunAsync(Guid runId, string actor, ApproveRebalanceRunRequest request, CancellationToken ct)
    {
        const string sql = $"""
            update trading.rebalance_runs
            set status = 'Approved',
                approved_by = @actor,
                approved_at = now(),
                notes = coalesce(@notes, notes),
                updated_at = now()
            where run_id = @runId and status = 'RecommendationsReady'
            returning {RebalanceRunSelectColumns}
            """;

        await using var conn = _connectionFactory();
        return await conn.QuerySingleOrDefaultAsync<RebalanceRunDto>(
            new CommandDefinition(sql, new { runId, actor, notes = request.Notes }, cancellationToken: ct));
    }

    public async Task<RebalanceRunDto?> ExecuteRebalanceRunAsync(Guid runId, string actor, ExecuteRebalanceRunRequest request, CancellationToken ct)
    {
        const string sql = $"""
            update trading.rebalance_runs
            set status = 'Executing',
                executed_by = @actor,
                executed_at = now(),
                notes = coalesce(@notes, notes),
                updated_at = now()
            where run_id = @runId and status = 'Approved'
            returning {RebalanceRunSelectColumns}
            """;

        await using var conn = _connectionFactory();
        return await conn.QuerySingleOrDefaultAsync<RebalanceRunDto>(
            new CommandDefinition(sql, new { runId, actor, notes = request.Notes }, cancellationToken: ct));
    }

    public async Task<RebalanceRunDto?> CancelRebalanceRunAsync(Guid runId, string actor, CancelRebalanceRunRequest request, CancellationToken ct)
    {
        const string sql = $"""
            update trading.rebalance_runs
            set status = 'Cancelled',
                cancelled_by = @actor,
                cancelled_at = now(),
                cancel_reason = @reason,
                updated_at = now()
            where run_id = @runId
              and status in ('Draft', 'Analyzing', 'RecommendationsReady')
            returning {RebalanceRunSelectColumns}
            """;

        await using var conn = _connectionFactory();
        return await conn.QuerySingleOrDefaultAsync<RebalanceRunDto>(
            new CommandDefinition(sql, new { runId, actor, reason = request.Reason }, cancellationToken: ct));
    }

    // ----- Rebalance Orders -----

    public async Task<RebalanceOrderDto> CreateRebalanceOrderAsync(Guid runId, RebalanceOrderDto order, CancellationToken ct)
    {
        const string sql = $"""
            insert into trading.rebalance_orders (
                order_id, run_id, target_id, category, symbol,
                action, current_percentage, target_percentage, deviation,
                current_value, target_value, estimated_quantity, estimated_price,
                estimated_value, priority, is_selected, is_executed, notes, created_at
            )
            values (
                gen_random_uuid(), @runId, @targetId, @category, @symbol,
                @action, @currentPercentage, @targetPercentage, @deviation,
                @currentValue, @targetValue, @estimatedQuantity, @estimatedPrice,
                @estimatedValue, @priority, @isSelected, @isExecuted, @notes, now()
            )
            returning {RebalanceOrderSelectColumns}
            """;

        await using var conn = _connectionFactory();
        return await conn.QuerySingleAsync<RebalanceOrderDto>(
            new CommandDefinition(sql, new
            {
                runId,
                targetId = order.TargetId,
                category = order.Category.ToString(),
                symbol = order.Symbol,
                action = order.Action.ToString(),
                currentPercentage = order.CurrentPercentage,
                targetPercentage = order.TargetPercentage,
                deviation = order.Deviation,
                currentValue = order.CurrentValue,
                targetValue = order.TargetValue,
                estimatedQuantity = order.EstimatedQuantity,
                estimatedPrice = order.EstimatedPrice,
                estimatedValue = order.EstimatedValue,
                priority = order.Priority.ToString(),
                isSelected = order.IsSelected,
                isExecuted = order.IsExecuted,
                notes = order.Notes
            }, cancellationToken: ct));
    }

    public async Task<IReadOnlyList<RebalanceOrderDto>> GetRebalanceOrdersAsync(Guid runId, CancellationToken ct)
    {
        var sql = $"""
            select {RebalanceOrderSelectColumns}
            from trading.rebalance_orders ro
            where ro.run_id = @runId
            order by ro.created_at
            """;

        await using var conn = _connectionFactory();
        var rows = await conn.QueryAsync<RebalanceOrderDto>(
            new CommandDefinition(sql, new { runId }, cancellationToken: ct));
        return rows.ToList();
    }

    public async Task<RebalanceOrderDto?> UpdateRebalanceOrderAsync(Guid orderId, UpdateRebalanceOrderRequest request, CancellationToken ct)
    {
        var updates = new List<string>();
        var args = new DynamicParameters();
        args.Add("orderId", orderId);

        if (request.Action is not null) { updates.Add("action = @action"); args.Add("action", request.Action.Value.ToString()); }
        if (request.EstimatedQuantity is not null) { updates.Add("estimated_quantity = @estimatedQuantity"); args.Add("estimatedQuantity", request.EstimatedQuantity); }
        if (request.Notes is not null) { updates.Add("notes = @notes"); args.Add("notes", request.Notes); }

        if (updates.Count == 0)
        {
            const string getSql = $"""
                select {RebalanceOrderSelectColumns}
                from trading.rebalance_orders ro
                where ro.order_id = @orderId
                """;
            await using var readConn = _connectionFactory();
            return await readConn.QuerySingleOrDefaultAsync<RebalanceOrderDto>(
                new CommandDefinition(getSql, args, cancellationToken: ct));
        }

        var sql = $"""
            update trading.rebalance_orders
            set {string.Join(", ", updates)}
            where order_id = @orderId
            returning {RebalanceOrderSelectColumns}
            """;

        await using var conn = _connectionFactory();
        return await conn.QuerySingleOrDefaultAsync<RebalanceOrderDto>(
            new CommandDefinition(sql, args, cancellationToken: ct));
    }

    public async Task<RebalanceOrderDto?> UpdateRebalanceOrderExecutionAsync(Guid orderId, Guid executedOrderId, CancellationToken ct)
    {
        const string sql = $"""
            update trading.rebalance_orders
            set is_selected = true,
                is_executed = true,
                executed_order_id = @executedOrderId
            where order_id = @orderId
            returning {RebalanceOrderSelectColumns}
            """;

        await using var conn = _connectionFactory();
        return await conn.QuerySingleOrDefaultAsync<RebalanceOrderDto>(
            new CommandDefinition(sql, new { orderId, executedOrderId }, cancellationToken: ct));
    }

    // ----- Rebalance Thresholds -----

    public async Task<RebalanceThresholdDto> CreateRebalanceThresholdAsync(CreateRebalanceThresholdRequest request, CancellationToken ct)
    {
        const string sql = $"""
            insert into trading.rebalance_thresholds (
                threshold_id, portfolio_id, allocation_target_id,
                drift_threshold, min_trigger_days, is_enabled,
                notes, created_at, updated_at
            )
            values (
                gen_random_uuid(), @portfolioId, @allocationTargetId,
                @driftThreshold, @minTriggerDays, @isEnabled,
                @notes, now(), now()
            )
            returning {RebalanceThresholdSelectColumns}
            """;

        await using var conn = _connectionFactory();
        return await conn.QuerySingleAsync<RebalanceThresholdDto>(
            new CommandDefinition(sql, new
            {
                portfolioId = request.PortfolioId,
                allocationTargetId = request.AllocationTargetId,
                driftThreshold = request.DriftThreshold,
                minTriggerDays = request.MinTriggerDays,
                isEnabled = request.IsEnabled,
                notes = request.Notes
            }, cancellationToken: ct));
    }

    public async Task<RebalanceThresholdDto?> GetRebalanceThresholdAsync(Guid thresholdId, CancellationToken ct)
    {
        var sql = $"""
            select {RebalanceThresholdSelectColumns}
            from trading.rebalance_thresholds rt
            where rt.threshold_id = @thresholdId
            """;

        await using var conn = _connectionFactory();
        return await conn.QuerySingleOrDefaultAsync<RebalanceThresholdDto>(
            new CommandDefinition(sql, new { thresholdId }, cancellationToken: ct));
    }

    public async Task<IReadOnlyList<RebalanceThresholdDto>> GetRebalanceThresholdsAsync(RebalanceThresholdQuery query, CancellationToken ct)
    {
        var sb = new StringBuilder();
        sb.Append($"""
            select {RebalanceThresholdSelectColumns}
            from trading.rebalance_thresholds rt
            where 1=1
            """);

        var args = new DynamicParameters();

        if (query.PortfolioId is not null)
        {
            sb.AppendLine("  and rt.portfolio_id = @portfolioId");
            args.Add("portfolioId", query.PortfolioId);
        }

        if (query.AllocationTargetId is not null)
        {
            sb.AppendLine("  and rt.allocation_target_id = @allocationTargetId");
            args.Add("allocationTargetId", query.AllocationTargetId);
        }

        if (query.IsEnabled is not null)
        {
            sb.AppendLine("  and rt.is_enabled = @isEnabled");
            args.Add("isEnabled", query.IsEnabled.Value);
        }

        sb.AppendLine("order by rt.created_at desc");
        sb.AppendLine("limit @limit offset @offset");

        var limit = Math.Clamp(query.PageSize, 1, 200);
        var offset = Math.Max(0, (query.Page - 1) * limit);
        args.Add("limit", limit);
        args.Add("offset", offset);

        await using var conn = _connectionFactory();
        var rows = await conn.QueryAsync<RebalanceThresholdDto>(
            new CommandDefinition(sb.ToString(), args, cancellationToken: ct));
        return rows.ToList();
    }

    public async Task<RebalanceThresholdDto?> UpdateRebalanceThresholdAsync(Guid thresholdId, UpdateRebalanceThresholdRequest request, CancellationToken ct)
    {
        var updates = new List<string>();
        var args = new DynamicParameters();
        args.Add("thresholdId", thresholdId);

        if (request.DriftThreshold is not null) { updates.Add("drift_threshold = @driftThreshold"); args.Add("driftThreshold", request.DriftThreshold); }
        if (request.MinTriggerDays is not null) { updates.Add("min_trigger_days = @minTriggerDays"); args.Add("minTriggerDays", request.MinTriggerDays); }
        if (request.IsEnabled is not null) { updates.Add("is_enabled = @isEnabled"); args.Add("isEnabled", request.IsEnabled.Value); }
        if (request.Notes is not null) { updates.Add("notes = @notes"); args.Add("notes", request.Notes); }

        if (updates.Count == 0)
        {
            return await GetRebalanceThresholdAsync(thresholdId, ct);
        }

        updates.Add("updated_at = now()");

        var sql = $"""
            update trading.rebalance_thresholds
            set {string.Join(", ", updates)}
            where threshold_id = @thresholdId
            returning {RebalanceThresholdSelectColumns}
            """;

        await using var conn = _connectionFactory();
        return await conn.QuerySingleOrDefaultAsync<RebalanceThresholdDto>(
            new CommandDefinition(sql, args, cancellationToken: ct));
    }

    public async Task<bool> DeleteRebalanceThresholdAsync(Guid thresholdId, CancellationToken ct)
    {
        const string sql = """
            delete from trading.rebalance_thresholds
            where threshold_id = @thresholdId
            """;

        await using var conn = _connectionFactory();
        var affected = await conn.ExecuteAsync(
            new CommandDefinition(sql, new { thresholdId }, cancellationToken: ct));
        return affected > 0;
    }

    // ----- Rebalance Schedules -----

    public async Task<RebalanceScheduleDto> CreateRebalanceScheduleAsync(CreateRebalanceScheduleRequest request, CancellationToken ct)
    {
        const string sql = $"""
            insert into trading.rebalance_schedules (
                schedule_id, portfolio_id, allocation_plan_id,
                name, cron_expression, is_enabled,
                total_runs, notes, created_at, updated_at
            )
            values (
                gen_random_uuid(), @portfolioId, @allocationPlanId,
                @name, @cronExpression, @isEnabled,
                0, @notes, now(), now()
            )
            returning {RebalanceScheduleSelectColumns}
            """;

        await using var conn = _connectionFactory();
        return await conn.QuerySingleAsync<RebalanceScheduleDto>(
            new CommandDefinition(sql, new
            {
                portfolioId = request.PortfolioId,
                allocationPlanId = request.AllocationPlanId,
                name = request.Name,
                cronExpression = request.CronExpression,
                isEnabled = request.IsEnabled,
                notes = request.Notes
            }, cancellationToken: ct));
    }

    public async Task<RebalanceScheduleDto?> GetRebalanceScheduleAsync(Guid scheduleId, CancellationToken ct)
    {
        var sql = $"""
            select {RebalanceScheduleSelectColumns}
            from trading.rebalance_schedules rs
            where rs.schedule_id = @scheduleId
            """;

        await using var conn = _connectionFactory();
        return await conn.QuerySingleOrDefaultAsync<RebalanceScheduleDto>(
            new CommandDefinition(sql, new { scheduleId }, cancellationToken: ct));
    }

    public async Task<IReadOnlyList<RebalanceScheduleDto>> GetRebalanceSchedulesAsync(RebalanceScheduleQuery query, CancellationToken ct)
    {
        var sb = new StringBuilder();
        sb.Append($"""
            select {RebalanceScheduleSelectColumns}
            from trading.rebalance_schedules rs
            where 1=1
            """);

        var args = new DynamicParameters();

        if (query.PortfolioId is not null)
        {
            sb.AppendLine("  and rs.portfolio_id = @portfolioId");
            args.Add("portfolioId", query.PortfolioId);
        }

        if (query.AllocationPlanId is not null)
        {
            sb.AppendLine("  and rs.allocation_plan_id = @allocationPlanId");
            args.Add("allocationPlanId", query.AllocationPlanId);
        }

        if (query.IsEnabled is not null)
        {
            sb.AppendLine("  and rs.is_enabled = @isEnabled");
            args.Add("isEnabled", query.IsEnabled.Value);
        }

        sb.AppendLine("order by rs.created_at desc");
        sb.AppendLine("limit @limit offset @offset");

        var limit = Math.Clamp(query.PageSize, 1, 200);
        var offset = Math.Max(0, (query.Page - 1) * limit);
        args.Add("limit", limit);
        args.Add("offset", offset);

        await using var conn = _connectionFactory();
        var rows = await conn.QueryAsync<RebalanceScheduleDto>(
            new CommandDefinition(sb.ToString(), args, cancellationToken: ct));
        return rows.ToList();
    }

    public async Task<RebalanceScheduleDto?> UpdateRebalanceScheduleAsync(Guid scheduleId, UpdateRebalanceScheduleRequest request, CancellationToken ct)
    {
        var updates = new List<string>();
        var args = new DynamicParameters();
        args.Add("scheduleId", scheduleId);

        if (request.Name is not null) { updates.Add("name = @name"); args.Add("name", request.Name); }
        if (request.CronExpression is not null) { updates.Add("cron_expression = @cronExpression"); args.Add("cronExpression", request.CronExpression); }
        if (request.IsEnabled is not null) { updates.Add("is_enabled = @isEnabled"); args.Add("isEnabled", request.IsEnabled.Value); }
        if (request.Notes is not null) { updates.Add("notes = @notes"); args.Add("notes", request.Notes); }

        if (updates.Count == 0)
        {
            return await GetRebalanceScheduleAsync(scheduleId, ct);
        }

        updates.Add("updated_at = now()");

        var sql = $"""
            update trading.rebalance_schedules
            set {string.Join(", ", updates)}
            where schedule_id = @scheduleId
            returning {RebalanceScheduleSelectColumns}
            """;

        await using var conn = _connectionFactory();
        return await conn.QuerySingleOrDefaultAsync<RebalanceScheduleDto>(
            new CommandDefinition(sql, args, cancellationToken: ct));
    }

    public async Task<bool> DeleteRebalanceScheduleAsync(Guid scheduleId, CancellationToken ct)
    {
        const string sql = """
            delete from trading.rebalance_schedules
            where schedule_id = @scheduleId
            """;

        await using var conn = _connectionFactory();
        var affected = await conn.ExecuteAsync(
            new CommandDefinition(sql, new { scheduleId }, cancellationToken: ct));
        return affected > 0;
    }

    // ----- Rebalance Summary -----

    public async Task<RebalanceSummaryDto> GetRebalanceSummaryAsync(Guid runId, CancellationToken ct)
    {
        var sql = $"""
            select
                rr.run_id as RunId,
                rr.portfolio_id as PortfolioId,
                rr.total_deviation_before as TotalDeviationBefore,
                rr.total_deviation_after as TotalDeviationAfter,
                rr.total_portfolio_value as TotalPortfolioValue,
                rr.estimated_turnover as EstimatedTurnover,
                case when rr.total_portfolio_value > 0
                    then (rr.estimated_turnover / rr.total_portfolio_value) * 100
                    else 0
                end as TurnoverPercentage,
                rr.total_orders as TotalTrades,
                rr.buy_orders as BuyTrades,
                rr.sell_orders as SellTrades,
                coalesce((
                    select sum(estimated_value)
                    from trading.rebalance_orders
                    where run_id = rr.run_id and action = 'Buy'
                ), 0) as TotalBuyValue,
                coalesce((
                    select sum(estimated_value)
                    from trading.rebalance_orders
                    where run_id = rr.run_id and action = 'Sell'
                ), 0) as TotalSellValue,
                coalesce((
                    select sum(estimated_value) from trading.rebalance_orders
                    where run_id = rr.run_id and action = 'Sell'
                ), 0) - coalesce((
                    select sum(estimated_value) from trading.rebalance_orders
                    where run_id = rr.run_id and action = 'Buy'
                ), 0) as NetCashImpact,
                rr.estimated_cost as EstimatedCost,
                rr.is_within_tolerance as IsWithinTolerance,
                rr.tolerance_threshold as ToleranceThreshold,
                rr.status as Status,
                rr.created_at as CreatedAt
            from trading.rebalance_runs rr
            where rr.run_id = @runId
            """;

        await using var conn = _connectionFactory();
        var summary = await conn.QuerySingleOrDefaultAsync<RebalanceSummaryDto>(
            new CommandDefinition(sql, new { runId }, cancellationToken: ct));

        return summary ?? new RebalanceSummaryDto
        {
            RunId = runId,
            PortfolioId = Guid.Empty,
            TotalDeviationBefore = 0,
            TotalDeviationAfter = 0,
            TotalPortfolioValue = 0,
            EstimatedTurnover = 0,
            TurnoverPercentage = 0,
            TotalTrades = 0,
            BuyTrades = 0,
            SellTrades = 0,
            TotalBuyValue = 0,
            TotalSellValue = 0,
            NetCashImpact = 0,
            ToleranceThreshold = 5.0m,
            IsWithinTolerance = true,
            Status = RebalanceRunStatus.Draft,
            CreatedAt = DateTimeOffset.UtcNow
        };
    }

    // ----- What-If Analysis -----

    public async Task<WhatIfRebalanceResultDto> WhatIfRebalanceAsync(WhatIfRebalanceRequest request, CancellationToken ct)
    {
        // Perform a what-if analysis by fetching current positions and comparing against allocation targets
        var positionsSql = """
            select
                symbol as Symbol,
                quantity as Quantity
            from trading.positions
            where portfolio_id = @portfolioId
            """;

        var targetsSql = """
            select
                at.target_id as TargetId,
                at.category as Category,
                at.symbol as Symbol,
                at.target_percentage as TargetPercentage,
                at.min_percentage as MinPercentage,
                at.max_percentage as MaxPercentage
            from trading.allocation_targets at
            join trading.allocation_plans ap on at.plan_id = ap.plan_id
            where ap.plan_id = @allocationPlanId
              and ap.status = 'Active'
            """;

        await using var conn = _connectionFactory();

        // Get portfolio value
        var portfolioValueSql = """
            select coalesce(sum(p.quantity * 100), 0) as TotalValue
            from trading.positions p
            where p.portfolio_id = @portfolioId
            """;

        var portfolioValue = await conn.QuerySingleAsync<decimal>(
            new CommandDefinition(portfolioValueSql, new { portfolioId = request.PortfolioId }, cancellationToken: ct));

        // Get positions
        var positions = (await conn.QueryAsync(positionsSql,
            new CommandDefinition(positionsSql, new { portfolioId = request.PortfolioId }, cancellationToken: ct)))
            .Select(x => (Symbol: (string)x.symbol, Quantity: (decimal)x.quantity))
            .ToList();

        // Get targets
        var targets = await conn.QueryAsync<AllocationTargetDto>(
            new CommandDefinition(targetsSql, new { allocationPlanId = request.AllocationPlanId }, cancellationToken: ct));

        var recommendations = new List<WhatIfRebalanceRecommendationDto>();
        var totalDeviation = 0m;

        foreach (var target in targets)
        {
            // Find current holdings for this target
            (string Symbol, decimal Quantity)? position = string.IsNullOrWhiteSpace(target.Symbol)
                ? null
                : positions.FirstOrDefault(p =>
                    string.Equals(p.Symbol, target.Symbol, StringComparison.OrdinalIgnoreCase));

            var currentValue = position.HasValue ? position.Value.Quantity * 100 : 0m;
            var currentPercentage = portfolioValue > 0 ? (currentValue / portfolioValue) * 100 : 0m;
            var deviation = currentPercentage - target.TargetPercentage;
            var deviationAmount = (target.TargetPercentage - currentPercentage) / 100 * portfolioValue;

            // Determine action
            var action = RebalanceAction.Hold;
            var priority = RebalancePriority.Low;

            if (deviation > 1)
            {
                action = RebalanceAction.Sell;
                priority = deviation > 5 ? RebalancePriority.High : RebalancePriority.Medium;
            }
            else if (deviation < -1)
            {
                action = RebalanceAction.Buy;
                priority = deviation < -5 ? RebalancePriority.High : RebalancePriority.Medium;
            }

            var isWithinBounds = true;
            if (target.MaxPercentage.HasValue && currentPercentage > target.MaxPercentage.Value)
                isWithinBounds = false;
            if (target.MinPercentage.HasValue && currentPercentage < target.MinPercentage.Value)
                isWithinBounds = false;

            totalDeviation += Math.Abs(deviation);

            recommendations.Add(new WhatIfRebalanceRecommendationDto
            {
                TargetId = target.TargetId,
                Category = target.Category,
                Symbol = target.Symbol,
                Action = action,
                CurrentPercentage = Math.Round(currentPercentage, 2),
                TargetPercentage = target.TargetPercentage,
                Deviation = Math.Round(deviation, 2),
                CurrentValue = currentValue,
                TargetValue = target.TargetPercentage / 100 * portfolioValue,
                AdjustmentAmount = Math.Abs(deviationAmount),
                Priority = priority,
                IsWithinBounds = isWithinBounds
            });
        }

        var estimatedTurnover = recommendations
            .Where(r => r.Action == RebalanceAction.Sell)
            .Sum(r => Math.Abs(r.AdjustmentAmount));

        var toleranceThreshold = 5.0m;

        return new WhatIfRebalanceResultDto
        {
            PortfolioId = request.PortfolioId,
            AllocationPlanId = request.AllocationPlanId,
            AnalysisDate = DateTimeOffset.UtcNow,
            TotalPortfolioValue = portfolioValue,
            Currency = "USD",
            TotalDeviation = Math.Round(totalDeviation, 2),
            IsWithinTolerance = totalDeviation <= toleranceThreshold,
            ToleranceThreshold = toleranceThreshold,
            EstimatedTurnover = estimatedTurnover,
            TurnoverPercentage = portfolioValue > 0 ? Math.Round(estimatedTurnover / portfolioValue * 100, 2) : 0,
            Recommendations = recommendations
        };
    }


    // ====================================================================
    // Phase 4: Enhanced Order Types & Settlement
    // ====================================================================

    // ----- Order Amendments -----

    public async Task<AmendmentDto?> AmendOrderAsync(Guid orderId, AmendOrderRequest request, string actor, CancellationToken ct)
    {
        await using var conn = _connectionFactory();
        await conn.OpenAsync(ct);
        await using var tx = await conn.BeginTransactionAsync(ct);

        // Lock the order and check its current state
        const string lockSql = """
            select order_id, status, quantity, limit_price, stop_price, time_in_force, trailing_stop_percent
            from trading.orders
            where order_id = @orderId
            for update;
            """;
        var order = await conn.QuerySingleOrDefaultAsync(
            new CommandDefinition(lockSql, new { orderId }, transaction: tx, cancellationToken: ct));
        if (order is null)
        {
            await tx.RollbackAsync(ct);
            return null;
        }
        string status = order.status;
        if (!string.Equals(status, "Draft", StringComparison.OrdinalIgnoreCase)
            && !string.Equals(status, "Approved", StringComparison.OrdinalIgnoreCase))
        {
            await tx.RollbackAsync(ct);
            return null;
        }

        // Build dynamic update SQL
        var updates = new List<string>();
        var args = new DynamicParameters();
        args.Add("orderId", orderId);

        if (request.NewQuantity is not null)
        {
            updates.Add("quantity = @newQuantity");
            args.Add("newQuantity", request.NewQuantity.Value);
        }
        if (request.NewLimitPrice is not null)
        {
            updates.Add("limit_price = @newLimitPrice");
            args.Add("newLimitPrice", request.NewLimitPrice.Value);
        }
        if (request.NewStopPrice is not null)
        {
            updates.Add("stop_price = @newStopPrice");
            args.Add("newStopPrice", request.NewStopPrice.Value);
        }
        if (request.NewTimeInForce is not null)
        {
            updates.Add("time_in_force = @newTimeInForce");
            args.Add("newTimeInForce", request.NewTimeInForce.Value.ToString());
        }
        if (request.NewTrailingStopPercent is not null)
        {
            updates.Add("trailing_stop_percent = @newTrailingStopPercent");
            args.Add("newTrailingStopPercent", request.NewTrailingStopPercent.Value);
        }

        if (updates.Count == 0)
        {
            await tx.RollbackAsync(ct);
            return null;
        }

        updates.Add("updated_at = now()");

        var updateSql = $"""
            update trading.orders
            set {string.Join(", ", updates)}
            where order_id = @orderId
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
                time_in_force as TimeInForce,
                stop_price as StopPrice,
                trailing_stop_percent as TrailingStopPercent,
                stop_triggered as StopTriggered,
                stop_triggered_at as StopTriggeredAt,
                original_order_type as OriginalOrderType,
                settlement_date as SettlementDate,
                commission_amount as CommissionAmount,
                commission_currency as CommissionCurrency,
                parent_order_id as ParentOrderId,
                triggered_by_stop_order_id as TriggeredByStopOrderId,
                updated_at as UpdatedAt;
            """;

        var updated = await conn.QuerySingleOrDefaultAsync<OrderDto>(
            new CommandDefinition(updateSql, args, transaction: tx, cancellationToken: ct));

        if (updated is null)
        {
            await tx.RollbackAsync(ct);
            return null;
        }

        // Record amendment in order_amendments table
        var amendmentTypes = new List<string>();
        if (request.NewQuantity is not null) amendmentTypes.Add("Quantity");
        if (request.NewLimitPrice is not null) amendmentTypes.Add("LimitPrice");
        if (request.NewStopPrice is not null) amendmentTypes.Add("StopPrice");
        if (request.NewTimeInForce is not null) amendmentTypes.Add("TIF");
        if (request.NewTrailingStopPercent is not null) amendmentTypes.Add("TrailingStop");
        var amendmentTypeStr = string.Join(", ", amendmentTypes);

        const string insertAmendmentSql = """
            insert into trading.order_amendments (amendment_id, order_id, amendment_type, old_quantity, new_quantity, old_limit_price, new_limit_price, old_stop_price, new_stop_price, old_time_in_force, new_time_in_force, old_trailing_stop_percent, new_trailing_stop_percent, reason, changed_by, changed_at)
            values (gen_random_uuid(), @orderId, @amendmentType, @oldQuantity, @newQuantity, @oldLimitPrice, @newLimitPrice, @oldStopPrice, @newStopPrice, @oldTimeInForce, @newTimeInForce, @oldTrailingStopPercent, @newTrailingStopPercent, @reason, @actor, now())
            returning
                amendment_id as AmendmentId,
                order_id as OrderId,
                amendment_type as AmendmentType,
                old_quantity as OldQuantity,
                new_quantity as NewQuantity,
                old_limit_price as OldLimitPrice,
                new_limit_price as NewLimitPrice,
                old_stop_price as OldStopPrice,
                new_stop_price as NewStopPrice,
                old_time_in_force as OldTimeInForce,
                new_time_in_force as NewTimeInForce,
                old_trailing_stop_percent as OldTrailingStopPercent,
                new_trailing_stop_percent as NewTrailingStopPercent,
                reason as Reason,
                changed_by as ChangedBy,
                changed_at as ChangedAt;
            """;

        var amendment = await conn.QuerySingleAsync<AmendmentDto>(
            new CommandDefinition(insertAmendmentSql, new
            {
                orderId,
                amendmentType = amendmentTypeStr,
                oldQuantity = (decimal)order.quantity,
                newQuantity = request.NewQuantity,
                oldLimitPrice = order.limit_price as decimal?,
                newLimitPrice = request.NewLimitPrice,
                oldStopPrice = order.stop_price as decimal?,
                newStopPrice = request.NewStopPrice,
                oldTimeInForce = order.time_in_force as string,
                newTimeInForce = request.NewTimeInForce?.ToString(),
                oldTrailingStopPercent = order.trailing_stop_percent as decimal?,
                newTrailingStopPercent = request.NewTrailingStopPercent,
                reason = request.Reason,
                actor
            }, transaction: tx, cancellationToken: ct));

        await tx.CommitAsync(ct);
        return amendment;
    }

    public async Task<IReadOnlyList<AmendmentDto>> GetAmendmentsAsync(Guid orderId, CancellationToken ct)
    {
        const string sql = """
            select
                amendment_id as AmendmentId,
                order_id as OrderId,
                amendment_type as AmendmentType,
                old_quantity as OldQuantity,
                new_quantity as NewQuantity,
                old_limit_price as OldLimitPrice,
                new_limit_price as NewLimitPrice,
                old_stop_price as OldStopPrice,
                new_stop_price as NewStopPrice,
                old_time_in_force as OldTimeInForce,
                new_time_in_force as NewTimeInForce,
                old_trailing_stop_percent as OldTrailingStopPercent,
                new_trailing_stop_percent as NewTrailingStopPercent,
                reason as Reason,
                changed_by as ChangedBy,
                changed_at as ChangedAt
            from trading.order_amendments
            where order_id = @orderId
            order by changed_at desc;
            """;

        await using var conn = _connectionFactory();
        var rows = await conn.QueryAsync<AmendmentDto>(
            new CommandDefinition(sql, new { orderId }, cancellationToken: ct));
        return rows.ToList();
    }

    // ----- Commission Tracking -----

    public async Task<OrderCommissionDto> AddCommissionAsync(Guid orderId, AddCommissionRequest request, CancellationToken ct)
    {
        const string sql = """
            insert into trading.order_commissions (commission_id, order_id, commission_type, amount, currency, execution_id, description, created_at)
            values (gen_random_uuid(), @orderId, @commissionType, @amount, @currency, @executionId, @description, now())
            returning
                commission_id as CommissionId,
                order_id as OrderId,
                execution_id as ExecutionId,
                commission_type as CommissionType,
                amount as Amount,
                currency as Currency,
                description as Description,
                created_at as CreatedAt;
            """;

        await using var conn = _connectionFactory();
        var created = await conn.QuerySingleAsync<OrderCommissionDto>(
            new CommandDefinition(sql, new
            {
                orderId,
                commissionType = request.CommissionType.ToString(),
                amount = request.Amount,
                currency = request.Currency ?? "USD",
                executionId = request.ExecutionId,
                description = request.Description
            }, cancellationToken: ct));

        // Also update the order's commission_amount and commission_currency
        const string updateOrderSql = """
            update trading.orders
            set commission_amount = coalesce(commission_amount, 0) + @amount,
                commission_currency = @currency,
                updated_at = now()
            where order_id = @orderId;
            """;

        await using var conn2 = _connectionFactory();
        await conn2.ExecuteAsync(
            new CommandDefinition(updateOrderSql, new { orderId, amount = request.Amount, currency = request.Currency ?? "USD" }, cancellationToken: ct));

        return created;
    }

    public async Task<IReadOnlyList<OrderCommissionDto>> GetCommissionsAsync(Guid orderId, CancellationToken ct)
    {
        const string sql = """
            select
                commission_id as CommissionId,
                order_id as OrderId,
                execution_id as ExecutionId,
                commission_type as CommissionType,
                amount as Amount,
                currency as Currency,
                description as Description,
                created_at as CreatedAt
            from trading.order_commissions
            where order_id = @orderId
            order by created_at desc;
            """;

        await using var conn = _connectionFactory();
        var rows = await conn.QueryAsync<OrderCommissionDto>(
            new CommandDefinition(sql, new { orderId }, cancellationToken: ct));
        return rows.ToList();
    }

    // ----- Settlement Batches -----

    public async Task<SettlementBatchDto> CreateSettlementBatchAsync(CreateSettlementBatchRequest request, string? actor, CancellationToken ct)
    {
        const string sql = """
            insert into trading.settlement_batches (batch_id, batch_type, settlement_date, status, currency, total_settlement_amount, total_items, settled_items, failed_items, notes, created_at, processed_by)
            values (gen_random_uuid(), @batchType, @settlementDate, 'Pending', @currency, 0, 0, 0, 0, @notes, now(), @actor)
            returning
                batch_id as BatchId,
                batch_type as BatchType,
                settlement_date as SettlementDate,
                status as Status,
                currency as Currency,
                total_settlement_amount as TotalSettlementAmount,
                total_items as TotalItems,
                settled_items as SettledItems,
                failed_items as FailedItems,
                notes as Notes,
                created_at as CreatedAt,
                settled_at as SettledAt,
                processed_by as ProcessedBy,
                updated_at as UpdatedAt;
            """;

        await using var conn = _connectionFactory();
        var created = await conn.QuerySingleAsync<SettlementBatchDto>(
            new CommandDefinition(sql, new
            {
                batchType = request.BatchType.ToString(),
                settlementDate = request.SettlementDate,
                currency = request.Currency ?? "USD",
                notes = request.Notes,
                actor
            }, cancellationToken: ct));
        return created;
    }

    public async Task<SettlementBatchDto?> GetSettlementBatchAsync(Guid batchId, CancellationToken ct)
    {
        const string sql = """
            select
                batch_id as BatchId,
                batch_type as BatchType,
                settlement_date as SettlementDate,
                status as Status,
                currency as Currency,
                total_settlement_amount as TotalSettlementAmount,
                total_items as TotalItems,
                settled_items as SettledItems,
                failed_items as FailedItems,
                notes as Notes,
                created_at as CreatedAt,
                settled_at as SettledAt,
                processed_by as ProcessedBy,
                updated_at as UpdatedAt
            from trading.settlement_batches
            where batch_id = @batchId;
            """;

        await using var conn = _connectionFactory();
        return await conn.QuerySingleOrDefaultAsync<SettlementBatchDto>(
            new CommandDefinition(sql, new { batchId }, cancellationToken: ct));
    }

    public async Task<IReadOnlyList<SettlementBatchDto>> GetSettlementBatchesAsync(CancellationToken ct)
    {
        const string sql = """
            select
                batch_id as BatchId,
                batch_type as BatchType,
                settlement_date as SettlementDate,
                status as Status,
                currency as Currency,
                total_settlement_amount as TotalSettlementAmount,
                total_items as TotalItems,
                settled_items as SettledItems,
                failed_items as FailedItems,
                notes as Notes,
                created_at as CreatedAt,
                settled_at as SettledAt,
                processed_by as ProcessedBy,
                updated_at as UpdatedAt
            from trading.settlement_batches
            order by created_at desc;
            """;

        await using var conn = _connectionFactory();
        var rows = await conn.QueryAsync<SettlementBatchDto>(
            new CommandDefinition(sql, cancellationToken: ct));
        return rows.ToList();
    }

    public async Task<SettlementBatchItemDto> AddSettlementBatchItemAsync(Guid batchId, AddSettlementItemRequest request, CancellationToken ct)
    {
        await using var conn = _connectionFactory();
        await conn.OpenAsync(ct);
        await using var tx = await conn.BeginTransactionAsync(ct);

        // Lock the batch to update totals
        const string lockBatchSql = """
            select batch_id, status, total_items, total_settlement_amount
            from trading.settlement_batches
            where batch_id = @batchId
            for update;
            """;
        var batch = await conn.QuerySingleOrDefaultAsync(
            new CommandDefinition(lockBatchSql, new { batchId }, transaction: tx, cancellationToken: ct));
        if (batch is null)
        {
            await tx.RollbackAsync(ct);
            throw new InvalidOperationException($"Settlement batch {batchId} not found");
        }

        const string insertSql = """
            insert into trading.settlement_batch_items (item_id, batch_id, order_id, settlement_amount, currency, direction, status, created_at)
            values (gen_random_uuid(), @batchId, @orderId, @settlementAmount, @currency, @direction, 'Pending', now())
            returning
                item_id as ItemId,
                batch_id as BatchId,
                order_id as OrderId,
                settlement_amount as SettlementAmount,
                currency as Currency,
                direction as Direction,
                status as Status,
                failure_reason as FailureReason,
                created_at as CreatedAt,
                settled_at as SettledAt;
            """;

        var created = await conn.QuerySingleAsync<SettlementBatchItemDto>(
            new CommandDefinition(insertSql, new
            {
                batchId,
                orderId = request.OrderId,
                settlementAmount = request.SettlementAmount,
                currency = request.Currency ?? "USD",
                direction = request.Direction.ToString()
            }, transaction: tx, cancellationToken: ct));

        // Update batch totals
        const string updateBatchSql = """
            update trading.settlement_batches
            set total_items = total_items + 1,
                total_settlement_amount = total_settlement_amount + @settlementAmount,
                updated_at = now()
            where batch_id = @batchId;
            """;
        await conn.ExecuteAsync(
            new CommandDefinition(updateBatchSql, new { batchId, settlementAmount = request.SettlementAmount }, transaction: tx, cancellationToken: ct));

        await tx.CommitAsync(ct);
        return created;
    }

    public async Task<IReadOnlyList<SettlementBatchItemDto>> GetSettlementBatchItemsAsync(Guid batchId, CancellationToken ct)
    {
        const string sql = """
            select
                item_id as ItemId,
                batch_id as BatchId,
                order_id as OrderId,
                settlement_amount as SettlementAmount,
                currency as Currency,
                direction as Direction,
                status as Status,
                failure_reason as FailureReason,
                created_at as CreatedAt,
                settled_at as SettledAt
            from trading.settlement_batch_items
            where batch_id = @batchId
            order by created_at asc;
            """;

        await using var conn = _connectionFactory();
        var rows = await conn.QueryAsync<SettlementBatchItemDto>(
            new CommandDefinition(sql, new { batchId }, cancellationToken: ct));
        return rows.ToList();
    }

    public async Task<SettlementBatchItemDto?> UpdateSettlementBatchItemStatusAsync(Guid itemId, UpdateSettlementItemStatusRequest request, string? actor, CancellationToken ct)
    {
        await using var conn = _connectionFactory();
        await conn.OpenAsync(ct);
        await using var tx = await conn.BeginTransactionAsync(ct);

        // Lock the item and its batch
        const string lockItemSql = """
            select i.item_id, i.batch_id, i.status, i.settlement_amount, b.status as batch_status
            from trading.settlement_batch_items i
            join trading.settlement_batches b on i.batch_id = b.batch_id
            where i.item_id = @itemId
            for update of i, b;
            """;
        var item = await conn.QuerySingleOrDefaultAsync(
            new CommandDefinition(lockItemSql, new { itemId }, transaction: tx, cancellationToken: ct));
        if (item is null)
        {
            await tx.RollbackAsync(ct);
            return null;
        }

        var newStatus = request.Status.ToString();
        var oldStatus = (string)item.status;

        const string updateItemSql = """
            update trading.settlement_batch_items
            set status = @newStatus,
                failure_reason = @failureReason,
                settled_at = case when @newStatus = 'Settled' then now() else settled_at end
            where item_id = @itemId
            returning
                item_id as ItemId,
                batch_id as BatchId,
                order_id as OrderId,
                settlement_amount as SettlementAmount,
                currency as Currency,
                direction as Direction,
                status as Status,
                failure_reason as FailureReason,
                created_at as CreatedAt,
                settled_at as SettledAt;
            """;

        var updated = await conn.QuerySingleAsync<SettlementBatchItemDto>(
            new CommandDefinition(updateItemSql, new
            {
                itemId,
                newStatus,
                failureReason = request.FailureReason
            }, transaction: tx, cancellationToken: ct));

        // Update batch counters
        string? updateBatchCounters;
        if (newStatus == "Settled" && oldStatus != "Settled")
        {
            updateBatchCounters = """
                update trading.settlement_batches
                set settled_items = settled_items + 1,
                    updated_at = now()
                where batch_id = @batchId;
                """;
        }
        else if (newStatus == "Failed" && oldStatus != "Failed")
        {
            updateBatchCounters = """
                update trading.settlement_batches
                set failed_items = failed_items + 1,
                    updated_at = now()
                where batch_id = @batchId;
                """;
        }
        else
        {
            updateBatchCounters = null;
        }

        if (updateBatchCounters is not null)
        {
            await conn.ExecuteAsync(
                new CommandDefinition(updateBatchCounters, new { batchId = (Guid)item.batch_id }, transaction: tx, cancellationToken: ct));
        }

        // Check if all items are settled and auto-settle the batch
        const string checkBatchSql = """
            select total_items, settled_items, failed_items
            from trading.settlement_batches
            where batch_id = @batchId;
            """;
        var batchCounts = await conn.QuerySingleAsync(
            new CommandDefinition(checkBatchSql, new { batchId = (Guid)item.batch_id }, transaction: tx, cancellationToken: ct));
        var totalItems = (int)batchCounts.total_items;
        var settledItems = (int)batchCounts.settled_items;
        var failedItems = (int)batchCounts.failed_items;

        if (totalItems > 0 && (settledItems + failedItems) >= totalItems)
        {
            const string settleBatchSql = """
                update trading.settlement_batches
                set status = case when failed_items > 0 then 'PartiallySettled' else 'Settled' end,
                    settled_at = now(),
                    processed_by = @actor,
                    updated_at = now()
                where batch_id = @batchId and status = 'Pending';
                """;
            await conn.ExecuteAsync(
                new CommandDefinition(settleBatchSql, new { batchId = (Guid)item.batch_id, actor }, transaction: tx, cancellationToken: ct));
        }

        await tx.CommitAsync(ct);
        return updated;
    }

    public async Task<SettlementBatchDto?> UpdateSettlementBatchStatusAsync(Guid batchId, UpdateSettlementBatchStatusRequest request, string? actor, CancellationToken ct)
    {
        const string sql = """
            update trading.settlement_batches
            set status = @newStatus,
                notes = coalesce(@notes, notes),
                settled_at = case when @newStatus = 'Settled' then now() else settled_at end,
                processed_by = @actor,
                updated_at = now()
            where batch_id = @batchId
            returning
                batch_id as BatchId,
                batch_type as BatchType,
                settlement_date as SettlementDate,
                status as Status,
                currency as Currency,
                total_settlement_amount as TotalSettlementAmount,
                total_items as TotalItems,
                settled_items as SettledItems,
                failed_items as FailedItems,
                notes as Notes,
                created_at as CreatedAt,
                settled_at as SettledAt,
                processed_by as ProcessedBy,
                updated_at as UpdatedAt;
            """;

        await using var conn = _connectionFactory();
        return await conn.QuerySingleOrDefaultAsync<SettlementBatchDto>(
            new CommandDefinition(sql, new
            {
                batchId,
                newStatus = request.Status.ToString(),
                notes = request.Notes,
                actor
            }, cancellationToken: ct));
    }

    // ----- Time-in-Force Order Cleanup -----

    public async Task<int> CancelUnfilledOrdersByTimeInForceAsync(string actor, CancellationToken ct)
    {
        const string sql = """
            with expired_orders as (
                select order_id
                from trading.orders
                where status in ('Approved', 'Submitted')
                  and time_in_force = 'Day'
                  and created_at::date < current_date
                for update skip locked
            )
            update trading.orders o
            set status = 'Cancelled',
                cancelled_by = @actor,
                cancelled_at = now(),
                cancel_reason = 'Expired: Time-in-Force (Day)',
                updated_at = now()
            from expired_orders eo
            where o.order_id = eo.order_id;
            """;

        await using var conn = _connectionFactory();
        var affected = await conn.ExecuteAsync(
            new CommandDefinition(sql, new { actor }, cancellationToken: ct));
        return affected;
    }

    // ----- Unsettled Orders -----

    public async Task<IReadOnlyList<OrderDto>> GetUnsettledOrdersAsync(CancellationToken ct)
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
                time_in_force as TimeInForce,
                stop_price as StopPrice,
                trailing_stop_percent as TrailingStopPercent,
                stop_triggered as StopTriggered,
                stop_triggered_at as StopTriggeredAt,
                original_order_type as OriginalOrderType,
                settlement_date as SettlementDate,
                commission_amount as CommissionAmount,
                commission_currency as CommissionCurrency,
                parent_order_id as ParentOrderId,
                triggered_by_stop_order_id as TriggeredByStopOrderId,
                updated_at as UpdatedAt
            from trading.orders o
            where o.status in ('Completed', 'PartiallyExecuted')
              and o.settlement_date <= current_date
              and not exists (
                  select 1 from trading.settlement_batch_items sbi
                  where sbi.order_id = o.order_id
              )
            order by o.settlement_date asc;
            """;

        await using var conn = _connectionFactory();
        var rows = await conn.QueryAsync<OrderDto>(
            new CommandDefinition(sql, cancellationToken: ct));
        return rows.ToList();
    }

    private static string NormalizeSql(StringBuilder sql) =>
        sql.ToString().Replace("\r", string.Empty, StringComparison.Ordinal);
}
