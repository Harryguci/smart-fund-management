using Microsoft.AspNetCore.Authorization;
using TradingService.Api.Contracts;
using TradingService.Api.Infrastructure;
using TradingService.Api.Repositories;

namespace TradingService.Api;

public static class TradingEndpoints
{
    public static IEndpointRouteBuilder MapTradingEndpoints(this IEndpointRouteBuilder routes)
    {
        var group = routes.MapGroup("/api/admin/trading")
            .WithTags("AdminTrading")
            .RequireAuthorization();

        group.MapGet("/portfolios", async (string? fundId, ITradingRepository repo, CancellationToken ct) =>
        {
            var portfolios = await repo.GetPortfoliosAsync(fundId, ct);
            return Results.Ok(portfolios);
        })
        .WithName("GetTradingPortfolios");

        group.MapPost("/portfolios", [Authorize(Policy = TradingPolicies.SpecialistOrAdmin)] async (
            CreatePortfolioRequest request,
            ITradingRepository repo,
            CancellationToken ct) =>
        {
            if (string.IsNullOrWhiteSpace(request.FundId) || string.IsNullOrWhiteSpace(request.Name))
            {
                return Results.BadRequest(new { error = "fundId and name are required" });
            }

            try
            {
                var created = await repo.CreatePortfolioAsync(request, ct);
                return Results.Ok(created);
            }
            catch (InvalidOperationException ex)
            {
                return Results.Conflict(new { error = ex.Message });
            }
        })
        .WithName("CreateTradingPortfolio");

        group.MapGet("/orders", async (HttpContext httpContext, ITradingRepository repo, CancellationToken ct) =>
        {
            var q = httpContext.Request.Query;
            Guid? portfolioId = Guid.TryParse(q["portfolioId"], out var pid) ? pid : null;
            OrderStatus? status = Enum.TryParse<OrderStatus>(q["status"], true, out var s) ? s : null;

            DateTimeOffset? from = DateTimeOffset.TryParse(q["from"], out var f) ? f : null;
            DateTimeOffset? to = DateTimeOffset.TryParse(q["to"], out var t) ? t : null;

            var page = int.TryParse(q["page"], out var p) ? p : 1;
            var pageSize = int.TryParse(q["pageSize"], out var ps) ? ps : 50;

            var query = new OrderQuery(
                PortfolioId: portfolioId,
                Status: status,
                Symbol: q["symbol"],
                From: from,
                To: to,
                Page: page,
                PageSize: pageSize);

            var orders = await repo.GetOrdersAsync(query, ct);
            return Results.Ok(orders);
        })
        .WithName("GetTradingOrders");

        group.MapGet("/orders/{orderId:guid}", async (Guid orderId, ITradingRepository repo, CancellationToken ct) =>
        {
            var order = await repo.GetOrderAsync(orderId, ct);
            return order is null ? Results.NotFound() : Results.Ok(order);
        })
        .WithName("GetTradingOrder");

        group.MapGet("/orders/{orderId:guid}/history", async (Guid orderId, ITradingRepository repo, CancellationToken ct) =>
        {
            var history = await repo.GetOrderHistoryAsync(orderId, ct);
            return Results.Ok(history);
        })
        .WithName("GetTradingOrderHistory");

        group.MapPost("/orders", [Authorize(Policy = TradingPolicies.SpecialistOrAdmin)] async (
            CreateOrderRequest request,
            HttpContext httpContext,
            ITradingRepository repo,
            CancellationToken ct) =>
        {
            if (request.PortfolioId == Guid.Empty)
            {
                return Results.BadRequest(new { error = "portfolioId is required" });
            }

            if (string.IsNullOrWhiteSpace(request.Symbol))
            {
                return Results.BadRequest(new { error = "symbol is required" });
            }

            if (request.Quantity <= 0)
            {
                return Results.BadRequest(new { error = "quantity must be > 0" });
            }

            if (request.AssetClass is AssetClass.Stock or AssetClass.Bond)
            {
                if (request.Quantity % 1 != 0)
                {
                    return Results.BadRequest(new { error = $"quantity must be a whole number for {request.AssetClass}." });
                }
            }

            if (request.OrderType == OrderType.Limit && request.LimitPrice is null)
            {
                return Results.BadRequest(new { error = "limitPrice is required for Limit orders" });
            }

            var actor = ResolveActor(httpContext);
            var created = await repo.CreateOrderAsync(request, actor, ct);
            return Results.Ok(created);
        })
        .WithName("CreateTradingOrder");

        group.MapPost("/orders/{orderId:guid}/submit", [Authorize(Policy = TradingPolicies.SpecialistOrAdmin)] async (
            Guid orderId,
            HttpContext httpContext,
            ITradingRepository repo,
            CancellationToken ct) =>
        {
            var actor = ResolveActor(httpContext);
            var updated = await repo.SubmitOrderAsync(orderId, actor, ct);
            return updated is null ? Results.Conflict(new { error = "Order cannot be submitted in its current state." }) : Results.Ok(updated);
        })
        .WithName("SubmitTradingOrder");

        group.MapPost("/orders/{orderId:guid}/approve", [Authorize(Policy = TradingPolicies.BackofficeOrAdmin)] async (
            Guid orderId,
            HttpContext httpContext,
            ITradingRepository repo,
            CancellationToken ct) =>
        {
            var actor = ResolveActor(httpContext);
            var updated = await repo.ApproveOrderAsync(orderId, actor, ct);
            return updated is null ? Results.Conflict(new { error = "Order cannot be approved in its current state." }) : Results.Ok(updated);
        })
        .WithName("ApproveTradingOrder");

        group.MapPost("/orders/{orderId:guid}/reject", [Authorize(Policy = TradingPolicies.BackofficeOrAdmin)] async (
            Guid orderId,
            RejectOrderRequest request,
            HttpContext httpContext,
            ITradingRepository repo,
            CancellationToken ct) =>
        {
            var actor = ResolveActor(httpContext);
            var updated = await repo.RejectOrderAsync(orderId, actor, request.Reason, ct);
            return updated is null ? Results.Conflict(new { error = "Order cannot be rejected in its current state." }) : Results.Ok(updated);
        })
        .WithName("RejectTradingOrder");

        group.MapPost("/orders/{orderId:guid}/cancel", [Authorize(Policy = TradingPolicies.BackofficeOrAdmin)] async (
            Guid orderId,
            CancelOrderRequest request,
            HttpContext httpContext,
            ITradingRepository repo,
            CancellationToken ct) =>
        {
            var actor = ResolveActor(httpContext);
            var updated = await repo.CancelOrderAsync(orderId, actor, request.Reason, ct);
            return updated is null ? Results.Conflict(new { error = "Order cannot be cancelled in its current state." }) : Results.Ok(updated);
        })
        .WithName("CancelTradingOrder");

        group.MapGet("/orders/{orderId:guid}/executions", async (
            Guid orderId,
            ITradingRepository repo,
            CancellationToken ct) =>
        {
            var executions = await repo.GetExecutionsAsync(orderId, ct);
            return Results.Ok(executions);
        })
        .WithName("GetTradingOrderExecutions");

        group.MapPost("/orders/{orderId:guid}/executions", [Authorize(Policy = TradingPolicies.SpecialistOrAdmin)] async (
            Guid orderId,
            RecordExecutionRequest request,
            HttpContext httpContext,
            ITradingRepository repo,
            CancellationToken ct) =>
        {
            if (request.ExecutedQty <= 0 || request.ExecutedPrice <= 0)
            {
                return Results.BadRequest(new { error = "executedQty and executedPrice must be > 0" });
            }

            // Return explicit conflict reason when order is not currently executable.
            var currentOrder = await repo.GetOrderAsync(orderId, ct);
            if (currentOrder is null)
            {
                return Results.Conflict(new { error = "Execution cannot be recorded because the order does not exist." });
            }

            if (!string.Equals(currentOrder.Status, "Approved", StringComparison.OrdinalIgnoreCase)
                && !string.Equals(currentOrder.Status, "PartiallyExecuted", StringComparison.OrdinalIgnoreCase))
            {
                return Results.Conflict(new
                {
                    error = $"Execution cannot be recorded because order status is '{currentOrder.Status ?? "null"}'. Allowed: Approved, PartiallyExecuted."
                });
            }

            // Validate execution quantity does not exceed remaining order quantity.
            var remaining = currentOrder.Quantity - currentOrder.ExecutedQuantity;
            if (request.ExecutedQty > remaining)
            {
                return Results.Conflict(new
                {
                    error = $"Execution qty ({request.ExecutedQty}) exceeds remaining order qty ({remaining}). Total order qty: {currentOrder.Quantity}, already executed: {currentOrder.ExecutedQuantity}."
                });
            }

            // For Sell orders, validate the portfolio has sufficient position quantity.
            if (string.Equals(currentOrder.Side, "Sell", StringComparison.OrdinalIgnoreCase))
            {
                var positions = await repo.GetPositionsAsync(currentOrder.PortfolioId, ct);
                var position = positions.FirstOrDefault(p =>
                    string.Equals(p.Symbol, currentOrder.Symbol, StringComparison.OrdinalIgnoreCase));
                var currentPosition = position?.Quantity ?? 0m;
                if (currentPosition < request.ExecutedQty)
                {
                    return Results.Conflict(new
                    {
                        error = $"Insufficient position. Current position for {currentOrder.Symbol}: {currentPosition}, execution qty: {request.ExecutedQty}."
                    });
                }
            }

            var actor = ResolveActor(httpContext);
            var execution = await repo.RecordExecutionAsync(orderId, request, actor, ct);
            return execution is null
                ? Results.Conflict(new { error = "Execution cannot be recorded for this order. This may be due to a concurrent modification or database error." })
                : Results.Ok(execution);
        })
        .WithName("RecordTradingExecution");

        group.MapGet("/portfolios/{portfolioId:guid}/positions", async (
            Guid portfolioId,
            ITradingRepository repo,
            CancellationToken ct) =>
        {
            var positions = await repo.GetPositionsAsync(portfolioId, ct);
            return Results.Ok(positions);
        })
        .WithName("GetTradingPositions");

        group.MapGet("/portfolios/{portfolioId:guid}/cash-balance", async (
            Guid portfolioId,
            ITradingRepository repo,
            CancellationToken ct) =>
        {
            var balance = await repo.GetCashBalanceAsync(portfolioId, ct);
            if (balance is not null)
            {
                return Results.Ok(balance);
            }

            var portfolios = await repo.GetPortfoliosAsync(null, ct);
            var portfolio = portfolios.FirstOrDefault(p => p.PortfolioId == portfolioId);
            if (portfolio is null)
            {
                return Results.NotFound();
            }

            return Results.Ok(new CashBalanceDto
            {
                PortfolioId = portfolioId,
                Currency = portfolio.BaseCurrency,
                Balance = 0m,
                UpdatedAt = DateTime.UtcNow
            });
        })
        .WithName("GetTradingCashBalance");

        group.MapGet("/portfolios/{portfolioId:guid}/money-flows", async (
            Guid portfolioId,
            HttpContext httpContext,
            ITradingRepository repo,
            CancellationToken ct) =>
        {
            var q = httpContext.Request.Query;
            DateTimeOffset? from = DateTimeOffset.TryParse(q["from"], out var fromParsed) ? fromParsed : null;
            DateTimeOffset? to = DateTimeOffset.TryParse(q["to"], out var toParsed) ? toParsed : null;
            PortfolioMoneyFlowType? entryType = Enum.TryParse<PortfolioMoneyFlowType>(q["entryType"], true, out var parsedType)
                ? parsedType
                : null;
            var limit = int.TryParse(q["limit"], out var parsedLimit) ? parsedLimit : 100;

            var rows = await repo.GetPortfolioMoneyFlowsAsync(
                new PortfolioMoneyFlowQuery(portfolioId, from, to, entryType, limit),
                ct);
            return Results.Ok(rows);
        })
        .WithName("GetTradingPortfolioMoneyFlows");

        group.MapPost("/portfolios/{portfolioId:guid}/money-flows", [Authorize(Policy = TradingPolicies.SpecialistOrAdmin)] async (
            Guid portfolioId,
            CreatePortfolioMoneyFlowRequest request,
            HttpContext httpContext,
            ITradingRepository repo,
            CancellationToken ct) =>
        {
            if (request.Amount <= 0)
            {
                return Results.BadRequest(new { error = "amount must be > 0" });
            }

            if (request.EntryType == PortfolioMoneyFlowType.CapitalContribution && string.IsNullOrWhiteSpace(request.Source))
            {
                return Results.BadRequest(new { error = "source is required for capital contributions" });
            }

            if (request.EntryType == PortfolioMoneyFlowType.CapitalWithdrawal && string.IsNullOrWhiteSpace(request.Reason))
            {
                return Results.BadRequest(new { error = "reason is required for capital withdrawals" });
            }

            if (request.EntryType is PortfolioMoneyFlowType.TradeBuy or PortfolioMoneyFlowType.TradeSell)
            {
                return Results.BadRequest(new { error = "trade money flow types are system generated" });
            }

            try
            {
                var actor = ResolveActor(httpContext);
                var created = await repo.CreatePortfolioMoneyFlowAsync(portfolioId, request, actor, ct);
                return Results.Ok(created);
            }
            catch (InvalidOperationException ex)
            {
                return Results.BadRequest(new { error = ex.Message });
            }
        })
        .WithName("CreateTradingPortfolioMoneyFlow");

        group.MapPost("/portfolios/{portfolioId:guid}/valuation/preview", async (
            Guid portfolioId,
            HttpContext httpContext,
            ITradingRepository repo,
            IMarketDataClient marketData,
            IConfiguration config,
            CancellationToken ct) =>
        {
            var positions = await repo.GetPositionsAsync(portfolioId, ct);
            if (positions.Count == 0)
            {
                return Results.Ok(new PortfolioValuationPreviewResponse(
                    PortfolioId: portfolioId,
                    Currency: "USD",
                    AsOf: DateTimeOffset.UtcNow,
                    MaxQuoteAgeSeconds: config.GetValue<int?>("MarketDataService:MaxQuoteAgeSeconds") ?? 10,
                    Positions: Array.Empty<PortfolioValuationPositionDto>(),
                    TotalValue: 0m,
                    UsedStaleQuotes: false));
            }

            var symbols = positions.Select(p => p.Symbol).Distinct(StringComparer.OrdinalIgnoreCase).ToList();

            var bearer = httpContext.Request.Headers.Authorization.ToString();
            var token = bearer.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase)
                ? bearer["Bearer ".Length..].Trim()
                : null;

            var quotes = await marketData.GetLatestQuotesAsync(symbols, token, ct);
            var quoteBySymbol = quotes.ToDictionary(q => q.Symbol.ToUpperInvariant(), StringComparer.OrdinalIgnoreCase);

            var asOf = DateTimeOffset.UtcNow;
            var maxAge = config.GetValue<int?>("MarketDataService:MaxQuoteAgeSeconds") ?? 10;

            var results = new List<PortfolioValuationPositionDto>(positions.Count);
            decimal total = 0m;
            var usedStale = false;

            foreach (var pos in positions)
            {
                var sym = (pos.Symbol ?? string.Empty).Trim().ToUpperInvariant();
                if (string.IsNullOrWhiteSpace(sym)) continue;

                if (!quoteBySymbol.TryGetValue(sym, out var q))
                {
                    continue;
                }

                var ageSeconds = (long)Math.Max(0, (asOf - q.TsUtc).TotalSeconds);
                var isStale = ageSeconds > maxAge;
                usedStale |= isStale;

                var value = pos.Quantity * q.LastPrice;
                total += value;

                results.Add(new PortfolioValuationPositionDto(
                    Symbol: sym,
                    Quantity: pos.Quantity,
                    Price: q.LastPrice,
                    Value: value,
                    TsUtc: q.TsUtc,
                    AgeSeconds: ageSeconds,
                    IsStale: isStale));
            }

            return Results.Ok(new PortfolioValuationPreviewResponse(
                PortfolioId: portfolioId,
                Currency: quotes.FirstOrDefault()?.Currency ?? "USD",
                AsOf: asOf,
                MaxQuoteAgeSeconds: maxAge,
                Positions: results,
                TotalValue: total,
                UsedStaleQuotes: usedStale));
        })
        .WithName("PreviewPortfolioValuation");

        // Asset Allocation Planning Endpoints
        group.MapPost("/allocation-plans", [Authorize(Policy = TradingPolicies.SpecialistOrAdmin)] async (
            CreateAllocationPlanRequest request,
            HttpContext httpContext,
            ITradingRepository repo,
            CancellationToken ct) =>
        {
            if (request.PortfolioId == Guid.Empty)
            {
                return Results.BadRequest(new { error = "portfolioId is required" });
            }

            if (string.IsNullOrWhiteSpace(request.Name))
            {
                return Results.BadRequest(new { error = "name is required" });
            }

            var actor = ResolveActor(httpContext);
            var created = await repo.CreateAllocationPlanAsync(request, actor, ct);
            return Results.Ok(created);
        })
        .WithName("CreateAllocationPlan");

        group.MapGet("/allocation-plans", async (
            HttpContext httpContext,
            ITradingRepository repo,
            CancellationToken ct) =>
        {
            var q = httpContext.Request.Query;
            Guid? portfolioId = Guid.TryParse(q["portfolioId"], out var pid) ? pid : null;
            AllocationPlanStatus? status = Enum.TryParse<AllocationPlanStatus>(q["status"], true, out var s) ? s : null;
            var includeTargets = bool.TryParse(q["includeTargets"], out var it) ? it : true;
            var page = int.TryParse(q["page"], out var p) ? p : 1;
            var pageSize = int.TryParse(q["pageSize"], out var ps) ? ps : 50;

            var query = new AllocationPlanQuery(
                PortfolioId: portfolioId,
                Status: status,
                IncludeTargets: includeTargets,
                Page: page,
                PageSize: pageSize);

            var plans = await repo.GetAllocationPlansAsync(query, ct);
            return Results.Ok(plans);
        })
        .WithName("GetAllocationPlans");

        group.MapGet("/allocation-plans/{planId:guid}", async (
            Guid planId,
            ITradingRepository repo,
            CancellationToken ct) =>
        {
            var plan = await repo.GetAllocationPlanAsync(planId, ct);
            return plan is null ? Results.NotFound() : Results.Ok(plan);
        })
        .WithName("GetAllocationPlan");

        group.MapPut("/allocation-plans/{planId:guid}", [Authorize(Policy = TradingPolicies.SpecialistOrAdmin)] async (
            Guid planId,
            UpdateAllocationPlanRequest request,
            ITradingRepository repo,
            CancellationToken ct) =>
        {
            var updated = await repo.UpdateAllocationPlanAsync(planId, request, ct);
            return updated is null ? Results.NotFound() : Results.Ok(updated);
        })
        .WithName("UpdateAllocationPlan");

        group.MapDelete("/allocation-plans/{planId:guid}", [Authorize(Policy = TradingPolicies.SpecialistOrAdmin)] async (
            Guid planId,
            ITradingRepository repo,
            CancellationToken ct) =>
        {
            var deleted = await repo.DeleteAllocationPlanAsync(planId, ct);
            return deleted ? Results.NoContent() : Results.NotFound();
        })
        .WithName("DeleteAllocationPlan");

        group.MapPost("/allocation-plans/{planId:guid}/targets", [Authorize(Policy = TradingPolicies.SpecialistOrAdmin)] async (
            Guid planId,
            AddAllocationTargetRequest request,
            ITradingRepository repo,
            CancellationToken ct) =>
        {
            if (request.TargetPercentage <= 0 || request.TargetPercentage > 100)
            {
                return Results.BadRequest(new { error = "targetPercentage must be between 0 and 100" });
            }

            try
            {
                var created = await repo.AddAllocationTargetAsync(planId, request, ct);
                return Results.Ok(created);
            }
            catch (InvalidOperationException ex)
            {
                return Results.NotFound(new { error = ex.Message });
            }
        })
        .WithName("AddAllocationTarget");

        group.MapGet("/allocation-plans/{planId:guid}/targets", async (
            Guid planId,
            ITradingRepository repo,
            CancellationToken ct) =>
        {
            var targets = await repo.GetAllocationTargetsAsync(planId, ct);
            return Results.Ok(targets);
        })
        .WithName("GetAllocationTargets");

        group.MapPut("/allocation-targets/{targetId:guid}", [Authorize(Policy = TradingPolicies.SpecialistOrAdmin)] async (
            Guid targetId,
            UpdateAllocationTargetRequest request,
            ITradingRepository repo,
            CancellationToken ct) =>
        {
            var updated = await repo.UpdateAllocationTargetAsync(targetId, request, ct);
            return updated is null ? Results.NotFound() : Results.Ok(updated);
        })
        .WithName("UpdateAllocationTarget");

        group.MapDelete("/allocation-targets/{targetId:guid}", [Authorize(Policy = TradingPolicies.SpecialistOrAdmin)] async (
            Guid targetId,
            ITradingRepository repo,
            CancellationToken ct) =>
        {
            var deleted = await repo.DeleteAllocationTargetAsync(targetId, ct);
            return deleted ? Results.NoContent() : Results.NotFound();
        })
        .WithName("DeleteAllocationTarget");

        group.MapPost("/allocation-plans/{planId:guid}/analyses", [Authorize(Policy = TradingPolicies.SpecialistOrAdmin)] async (
            Guid planId,
            RunAllocationAnalysisRequest request,
            ITradingRepository repo,
            CancellationToken ct) =>
        {
            try
            {
                var analysis = await repo.RunAllocationAnalysisAsync(planId, request, ct);
                return Results.Ok(analysis);
            }
            catch (InvalidOperationException ex)
            {
                return Results.NotFound(new { error = ex.Message });
            }
        })
        .WithName("RunAllocationAnalysis");

        group.MapGet("/allocation-analyses/{analysisId:guid}", async (
            Guid analysisId,
            ITradingRepository repo,
            CancellationToken ct) =>
        {
            var analysis = await repo.GetAllocationAnalysisAsync(analysisId, ct);
            return analysis is null ? Results.NotFound() : Results.Ok(analysis);
        })
        .WithName("GetAllocationAnalysis");

        group.MapGet("/allocation-plans/{planId:guid}/analyses", async (
            Guid planId,
            HttpContext httpContext,
            ITradingRepository repo,
            CancellationToken ct) =>
        {
            var q = httpContext.Request.Query;
            DateTimeOffset? fromDate = DateTimeOffset.TryParse(q["fromDate"], out var fd) ? fd : null;
            DateTimeOffset? toDate = DateTimeOffset.TryParse(q["toDate"], out var td) ? td : null;
            var page = int.TryParse(q["page"], out var p) ? p : 1;
            var pageSize = int.TryParse(q["pageSize"], out var ps) ? ps : 20;

            var query = new AllocationAnalysisQuery(
                PlanId: planId,
                FromDate: fromDate,
                ToDate: toDate,
                Page: page,
                PageSize: pageSize);

            var analyses = await repo.GetAllocationAnalysesAsync(query, ct);
            return Results.Ok(analyses);
        })
        .WithName("GetAllocationAnalyses");

        // Fund Certificate Type Endpoints
        group.MapPost("/certificate-types", [Authorize(Policy = TradingPolicies.SpecialistOrAdmin)] async (
            CreateCertificateTypeRequest request,
            ITradingRepository repo,
            CancellationToken ct) =>
        {
            if (string.IsNullOrWhiteSpace(request.FundId) || string.IsNullOrWhiteSpace(request.CertificateCode))
            {
                return Results.BadRequest(new { error = "fundId and certificateCode are required" });
            }

            var created = await repo.CreateCertificateTypeAsync(request, ct);
            return Results.Ok(created);
        })
        .WithName("CreateCertificateType");

        group.MapGet("/certificate-types/{typeId:guid}", async (
            Guid typeId,
            ITradingRepository repo,
            CancellationToken ct) =>
        {
            var certificateType = await repo.GetCertificateTypeAsync(typeId, ct);
            return certificateType is null ? Results.NotFound() : Results.Ok(certificateType);
        })
        .WithName("GetCertificateType");

        group.MapPut("/certificate-types/{typeId:guid}", [Authorize(Policy = TradingPolicies.SpecialistOrAdmin)] async (
            Guid typeId,
            UpdateCertificateTypeRequest request,
            ITradingRepository repo,
            CancellationToken ct) =>
        {
            var updated = await repo.UpdateCertificateTypeAsync(typeId, request, ct);
            return updated is null ? Results.NotFound() : Results.Ok(updated);
        })
        .WithName("UpdateCertificateType");

        group.MapGet("/certificate-types", async (
            HttpContext httpContext,
            ITradingRepository repo,
            CancellationToken ct) =>
        {
            var q = httpContext.Request.Query;
            string? fundId = q["fundId"];
            bool? isActive = bool.TryParse(q["isActive"], out var active) ? active : null;
            var page = int.TryParse(q["page"], out var p) ? p : 1;
            var pageSize = int.TryParse(q["pageSize"], out var ps) ? ps : 50;

            var query = new CertificateTypeQuery(
                FundId: fundId,
                IsActive: isActive,
                Page: page,
                PageSize: pageSize);

            var certificateTypes = await repo.GetCertificateTypesAsync(query, ct);
            return Results.Ok(certificateTypes);
        })
        .WithName("GetCertificateTypes");

        // Fund Certificate Balance Endpoints
        group.MapGet("/portfolios/{portfolioId:guid}/certificate-balances", async (
            Guid portfolioId,
            ITradingRepository repo,
            CancellationToken ct) =>
        {
            var balances = await repo.GetCertificateBalancesByPortfolioAsync(portfolioId, ct);
            return Results.Ok(balances);
        })
        .WithName("GetCertificateBalancesByPortfolio");

        group.MapGet("/portfolios/{portfolioId:guid}/certificate-balances/{certificateTypeId:guid}", async (
            Guid portfolioId,
            Guid certificateTypeId,
            ITradingRepository repo,
            CancellationToken ct) =>
        {
            var balance = await repo.GetCertificateBalanceAsync(portfolioId, certificateTypeId, ct);
            return balance is null ? Results.NotFound() : Results.Ok(balance);
        })
        .WithName("GetCertificateBalance");

        group.MapPost("/portfolios/{portfolioId:guid}/certificate-balances/{certificateTypeId:guid}/adjust", [Authorize(Policy = TradingPolicies.SpecialistOrAdmin)] async (
            Guid portfolioId,
            Guid certificateTypeId,
            AdjustCertificateBalanceRequest request,
            HttpContext httpContext,
            ITradingRepository repo,
            CancellationToken ct) =>
        {
            if (request.QuantityDelta == 0)
            {
                return Results.BadRequest(new { error = "quantityDelta cannot be zero" });
            }

            var actor = ResolveActor(httpContext);
            var adjusted = await repo.AdjustCertificateBalanceAsync(portfolioId, certificateTypeId, request, actor, ct);
            return adjusted is null ? Results.NotFound() : Results.Ok(adjusted);
        })
        .WithName("AdjustCertificateBalance");

        // Fund Certificate Transfer Endpoints
        group.MapPost("/certificate-transfers", [Authorize(Policy = TradingPolicies.SpecialistOrAdmin)] async (
            CreateCertificateTransferRequest request,
            HttpContext httpContext,
            ITradingRepository repo,
            CancellationToken ct) =>
        {
            if (request.CertificateTypeId == Guid.Empty)
            {
                return Results.BadRequest(new { error = "certificateTypeId is required" });
            }

            if (request.Quantity <= 0)
            {
                return Results.BadRequest(new { error = "quantity must be > 0" });
            }

            var actor = ResolveActor(httpContext);
            var created = await repo.CreateCertificateTransferAsync(request, actor, ct);
            return Results.Ok(created);
        })
        .WithName("CreateCertificateTransfer");

        group.MapGet("/certificate-transfers/{transferId:guid}", async (
            Guid transferId,
            ITradingRepository repo,
            CancellationToken ct) =>
        {
            var transfer = await repo.GetCertificateTransferAsync(transferId, ct);
            return transfer is null ? Results.NotFound() : Results.Ok(transfer);
        })
        .WithName("GetCertificateTransfer");

        group.MapPut("/certificate-transfers/{transferId:guid}", [Authorize(Policy = TradingPolicies.SpecialistOrAdmin)] async (
            Guid transferId,
            UpdateCertificateTransferRequest request,
            ITradingRepository repo,
            CancellationToken ct) =>
        {
            var updated = await repo.UpdateCertificateTransferAsync(transferId, request, ct);
            return updated is null ? Results.NotFound() : Results.Ok(updated);
        })
        .WithName("UpdateCertificateTransfer");

        group.MapPost("/certificate-transfers/{transferId:guid}/submit", [Authorize(Policy = TradingPolicies.SpecialistOrAdmin)] async (
            Guid transferId,
            SubmitTransferRequest request,
            HttpContext httpContext,
            ITradingRepository repo,
            CancellationToken ct) =>
        {
            var actor = ResolveActor(httpContext);
            var submitted = await repo.SubmitCertificateTransferAsync(transferId, actor, request, ct);
            return submitted is null ? Results.NotFound() : Results.Ok(submitted);
        })
        .WithName("SubmitCertificateTransfer");

        group.MapPost("/certificate-transfers/{transferId:guid}/approve", [Authorize(Policy = TradingPolicies.BackofficeOrAdmin)] async (
            Guid transferId,
            ApproveTransferRequest request,
            HttpContext httpContext,
            ITradingRepository repo,
            CancellationToken ct) =>
        {
            var actor = ResolveActor(httpContext);
            var approved = await repo.ApproveCertificateTransferAsync(transferId, actor, request, ct);
            return approved is null ? Results.NotFound() : Results.Ok(approved);
        })
        .WithName("ApproveCertificateTransfer");

        group.MapPost("/certificate-transfers/{transferId:guid}/reject", [Authorize(Policy = TradingPolicies.BackofficeOrAdmin)] async (
            Guid transferId,
            RejectTransferRequest request,
            HttpContext httpContext,
            ITradingRepository repo,
            CancellationToken ct) =>
        {
            var actor = ResolveActor(httpContext);
            var rejected = await repo.RejectCertificateTransferAsync(transferId, actor, request, ct);
            return rejected is null ? Results.NotFound() : Results.Ok(rejected);
        })
        .WithName("RejectCertificateTransfer");

        group.MapPost("/certificate-transfers/{transferId:guid}/settle", [Authorize(Policy = TradingPolicies.SpecialistOrAdmin)] async (
            Guid transferId,
            SettleTransferRequest request,
            HttpContext httpContext,
            ITradingRepository repo,
            CancellationToken ct) =>
        {
            var actor = ResolveActor(httpContext);
            var settled = await repo.SettleCertificateTransferAsync(transferId, actor, request, ct);
            return settled is null ? Results.NotFound() : Results.Ok(settled);
        })
        .WithName("SettleCertificateTransfer");

        group.MapPost("/certificate-transfers/{transferId:guid}/cancel", [Authorize(Policy = TradingPolicies.SpecialistOrAdmin)] async (
            Guid transferId,
            CancelTransferRequest request,
            HttpContext httpContext,
            ITradingRepository repo,
            CancellationToken ct) =>
        {
            var actor = ResolveActor(httpContext);
            var cancelled = await repo.CancelCertificateTransferAsync(transferId, actor, request, ct);
            return cancelled is null ? Results.NotFound() : Results.Ok(cancelled);
        })
        .WithName("CancelCertificateTransfer");

        group.MapGet("/certificate-transfers", async (
            HttpContext httpContext,
            ITradingRepository repo,
            CancellationToken ct) =>
        {
            var q = httpContext.Request.Query;
            FundCertificateTransferType? transferType = Enum.TryParse<FundCertificateTransferType>(q["transferType"], true, out var tt) ? tt : null;
            Guid? certificateTypeId = Guid.TryParse(q["certificateTypeId"], out var cid) ? cid : null;
            Guid? portfolioId = Guid.TryParse(q["portfolioId"], out var pid) ? pid : null;
            FundCertificateTransferStatus? status = Enum.TryParse<FundCertificateTransferStatus>(q["status"], true, out var st) ? st : null;
            DateOnly? fromDate = DateOnly.TryParse(q["fromDate"], out var fd) ? fd : null;
            DateOnly? toDate = DateOnly.TryParse(q["toDate"], out var td) ? td : null;
            var page = int.TryParse(q["page"], out var p) ? p : 1;
            var pageSize = int.TryParse(q["pageSize"], out var ps) ? ps : 50;

            var query = new CertificateTransferQuery(
                TransferType: transferType,
                CertificateTypeId: certificateTypeId,
                PortfolioId: portfolioId,
                Status: status,
                FromDate: fromDate,
                ToDate: toDate,
                Page: page,
                PageSize: pageSize);

            var transfers = await repo.GetCertificateTransfersAsync(query, ct);
            return Results.Ok(transfers);
        })
        .WithName("GetCertificateTransfers");

        group.MapGet("/certificate-transfers/{transferId:guid}/history", async (
            Guid transferId,
            ITradingRepository repo,
            CancellationToken ct) =>
        {
            var history = await repo.GetCertificateTransferHistoryAsync(transferId, ct);
            return Results.Ok(history);
        })
        .WithName("GetCertificateTransferHistory");

        // Phase 3.2: Real-time Order Matching Status Tracking Endpoints

        // Venue Management
        group.MapPost("/venues", [Authorize(Policy = TradingPolicies.BackofficeOrAdmin)] async (
            CreateVenueRequest request,
            HttpContext httpContext,
            ITradingRepository repo,
            CancellationToken ct) =>
        {
            var actor = ResolveActor(httpContext);
            var created = await repo.CreateVenueAsync(request, actor, ct);
            return Results.Ok(created);
        })
        .WithName("CreateVenue");

        group.MapGet("/venues", async (
            HttpContext httpContext,
            ITradingRepository repo,
            CancellationToken ct) =>
        {
            var q = httpContext.Request.Query;
            VenueType? venueType = Enum.TryParse<VenueType>(q["venueType"], true, out var vt) ? vt : null;
            bool? isActive = bool.TryParse(q["isActive"], out var ia) ? ia : null;
            ConnectionStatus? connectionStatus = Enum.TryParse<ConnectionStatus>(q["connectionStatus"], true, out var cs) ? cs : null;
            var page = int.TryParse(q["page"], out var p) ? p : 1;
            var pageSize = int.TryParse(q["pageSize"], out var ps) ? ps : 50;

            var query = new VenueQuery(
                VenueType: venueType,
                IsActive: isActive,
                ConnectionStatus: connectionStatus,
                Page: page,
                PageSize: pageSize);

            var venues = await repo.GetVenuesAsync(query, ct);
            return Results.Ok(venues);
        })
        .WithName("GetVenues");

        group.MapGet("/venues/{venueId:guid}", async (
            Guid venueId,
            ITradingRepository repo,
            CancellationToken ct) =>
        {
            var venue = await repo.GetVenueAsync(venueId, ct);
            return venue is null ? Results.NotFound() : Results.Ok(venue);
        })
        .WithName("GetVenue");

        group.MapPut("/venues/{venueId:guid}", [Authorize(Policy = TradingPolicies.BackofficeOrAdmin)] async (
            Guid venueId,
            UpdateVenueRequest request,
            ITradingRepository repo,
            CancellationToken ct) =>
        {
            var updated = await repo.UpdateVenueAsync(venueId, request, ct);
            return updated is null ? Results.NotFound() : Results.Ok(updated);
        })
        .WithName("UpdateVenue");

        group.MapDelete("/venues/{venueId:guid}", [Authorize(Policy = TradingPolicies.SpecialistOrAdmin)] async (
            Guid venueId,
            ITradingRepository repo,
            CancellationToken ct) =>
        {
            var deleted = await repo.DeleteVenueAsync(venueId, ct);
            return deleted ? Results.NoContent() : Results.NotFound();
        })
        .WithName("DeleteVenue");

        group.MapGet("/venues/{venueId:guid}/status", async (
            Guid venueId,
            ITradingRepository repo,
            CancellationToken ct) =>
        {
            var status = await repo.GetVenueConnectionStatusAsync(venueId, ct);
            return status is null ? Results.NotFound() : Results.Ok(status);
        })
        .WithName("GetVenueConnectionStatus");

        group.MapPost("/venues/{venueId:guid}/test-connection", [Authorize(Policy = TradingPolicies.BackofficeOrAdmin)] async (
            Guid venueId,
            TestVenueConnectionRequest request,
            ITradingRepository repo,
            CancellationToken ct) =>
        {
            var result = await repo.TestVenueConnectionAsync(venueId, request, ct);
            return Results.Ok(result);
        })
        .WithName("TestVenueConnection");

        // External Order Mapping
        group.MapPost("/external-order-mappings", [Authorize(Policy = TradingPolicies.BackofficeOrAdmin)] async (
            CreateExternalOrderMappingRequest request,
            ITradingRepository repo,
            CancellationToken ct) =>
        {
            var created = await repo.CreateExternalOrderMappingAsync(request, ct);
            return Results.Ok(created);
        })
        .WithName("CreateExternalOrderMapping");

        group.MapGet("/external-order-mappings", async (
            HttpContext httpContext,
            ITradingRepository repo,
            CancellationToken ct) =>
        {
            var q = httpContext.Request.Query;
            Guid? orderId = Guid.TryParse(q["orderId"], out var oid) ? oid : null;
            Guid? venueId = Guid.TryParse(q["venueId"], out var vid) ? vid : null;
            StatusSyncStatus? statusSyncStatus = Enum.TryParse<StatusSyncStatus>(q["statusSyncStatus"], true, out var ss) ? ss : null;
            var page = int.TryParse(q["page"], out var p) ? p : 1;
            var pageSize = int.TryParse(q["pageSize"], out var ps) ? ps : 50;

            var query = new ExternalOrderMappingQuery(
                OrderId: orderId,
                VenueId: venueId,
                StatusSyncStatus: statusSyncStatus,
                Page: page,
                PageSize: pageSize);

            var mappings = await repo.GetExternalOrderMappingsAsync(query, ct);
            return Results.Ok(mappings);
        })
        .WithName("GetExternalOrderMappings");

        group.MapGet("/external-order-mappings/{mappingId:guid}", async (
            Guid mappingId,
            ITradingRepository repo,
            CancellationToken ct) =>
        {
            var mapping = await repo.GetExternalOrderMappingAsync(mappingId, ct);
            return mapping is null ? Results.NotFound() : Results.Ok(mapping);
        })
        .WithName("GetExternalOrderMapping");

        group.MapPut("/external-order-mappings/{mappingId:guid}", [Authorize(Policy = TradingPolicies.BackofficeOrAdmin)] async (
            Guid mappingId,
            UpdateExternalOrderMappingRequest request,
            ITradingRepository repo,
            CancellationToken ct) =>
        {
            var updated = await repo.UpdateExternalOrderMappingAsync(mappingId, request, ct);
            return updated is null ? Results.NotFound() : Results.Ok(updated);
        })
        .WithName("UpdateExternalOrderMapping");

        group.MapDelete("/external-order-mappings/{mappingId:guid}", [Authorize(Policy = TradingPolicies.SpecialistOrAdmin)] async (
            Guid mappingId,
            ITradingRepository repo,
            CancellationToken ct) =>
        {
            var deleted = await repo.DeleteExternalOrderMappingAsync(mappingId, ct);
            return deleted ? Results.NoContent() : Results.NotFound();
        })
        .WithName("DeleteExternalOrderMapping");

        group.MapPost("/external-order-mappings/{mappingId:guid}/sync", [Authorize(Policy = TradingPolicies.BackofficeOrAdmin)] async (
            Guid mappingId,
            SyncExternalOrderStatusRequest request,
            ITradingRepository repo,
            CancellationToken ct) =>
        {
            var result = await repo.SyncExternalOrderStatusAsync(mappingId, request, ct);
            return Results.Ok(result);
        })
        .WithName("SyncExternalOrderStatus");

        group.MapPost("/external-order-mappings/batch-sync", [Authorize(Policy = TradingPolicies.BackofficeOrAdmin)] async (
            BatchSyncExternalOrdersRequest request,
            ITradingRepository repo,
            CancellationToken ct) =>
        {
            var result = await repo.BatchSyncExternalOrdersAsync(request, ct);
            return Results.Ok(result);
        })
        .WithName("BatchSyncExternalOrders");

        // Order Status Updates
        group.MapPost("/order-status-updates", [Authorize(Policy = TradingPolicies.BackofficeOrAdmin)] async (
            CreateOrderStatusUpdateRequest request,
            ITradingRepository repo,
            CancellationToken ct) =>
        {
            var created = await repo.CreateOrderStatusUpdateAsync(request, ct);
            return Results.Ok(created);
        })
        .WithName("CreateOrderStatusUpdate");

        group.MapGet("/order-status-updates", async (
            HttpContext httpContext,
            ITradingRepository repo,
            CancellationToken ct) =>
        {
            var q = httpContext.Request.Query;
            Guid? orderId = Guid.TryParse(q["orderId"], out var oid) ? oid : null;
            Guid? venueId = Guid.TryParse(q["venueId"], out var vid) ? vid : null;
            UpdateSource? updateSource = Enum.TryParse<UpdateSource>(q["updateSource"], true, out var us) ? us : null;
            DateTimeOffset? from = DateTimeOffset.TryParse(q["from"], out var f) ? f : null;
            DateTimeOffset? to = DateTimeOffset.TryParse(q["to"], out var t) ? t : null;
            bool? processedSuccessfully = bool.TryParse(q["processedSuccessfully"], out var ps) ? ps : null;
            var page = int.TryParse(q["page"], out var p) ? p : 1;
            var pageSize = int.TryParse(q["pageSize"], out var ps2) ? ps2 : 50;

            var query = new OrderStatusUpdateQuery(
                OrderId: orderId,
                VenueId: venueId,
                UpdateSource: updateSource,
                From: from,
                To: to,
                ProcessedSuccessfully: processedSuccessfully,
                Page: page,
                PageSize: pageSize);

            var updates = await repo.GetOrderStatusUpdatesAsync(query, ct);
            return Results.Ok(updates);
        })
        .WithName("GetOrderStatusUpdates");

        group.MapGet("/order-status-updates/{updateId:guid}", async (
            Guid updateId,
            ITradingRepository repo,
            CancellationToken ct) =>
        {
            var update = await repo.GetOrderStatusUpdateAsync(updateId, ct);
            return update is null ? Results.NotFound() : Results.Ok(update);
        })
        .WithName("GetOrderStatusUpdate");

        group.MapPost("/order-status-updates/{updateId:guid}/process", [Authorize(Policy = TradingPolicies.BackofficeOrAdmin)] async (
            Guid updateId,
            ProcessOrderStatusUpdateRequest request,
            ITradingRepository repo,
            CancellationToken ct) =>
        {
            var result = await repo.ProcessOrderStatusUpdateAsync(updateId, request, ct);
            return Results.Ok(result);
        })
        .WithName("ProcessOrderStatusUpdate");

        group.MapGet("/order-status-updates/pending", [Authorize(Policy = TradingPolicies.BackofficeOrAdmin)] async (
            ITradingRepository repo,
            CancellationToken ct) =>
        {
            var updates = await repo.GetPendingOrderStatusUpdatesAsync(ct);
            return Results.Ok(updates);
        })
        .WithName("GetPendingOrderStatusUpdates");

        // Venue Adapters
        group.MapPost("/venue-adapters", [Authorize(Policy = TradingPolicies.SpecialistOrAdmin)] async (
            CreateVenueAdapterRequest request,
            ITradingRepository repo,
            CancellationToken ct) =>
        {
            var created = await repo.CreateVenueAdapterAsync(request, ct);
            return Results.Ok(created);
        })
        .WithName("CreateVenueAdapter");

        group.MapGet("/venue-adapters/{adapterId:guid}", async (
            Guid adapterId,
            ITradingRepository repo,
            CancellationToken ct) =>
        {
            var adapter = await repo.GetVenueAdapterAsync(adapterId, ct);
            return adapter is null ? Results.NotFound() : Results.Ok(adapter);
        })
        .WithName("GetVenueAdapter");

        group.MapPut("/venue-adapters/{adapterId:guid}", [Authorize(Policy = TradingPolicies.SpecialistOrAdmin)] async (
            Guid adapterId,
            UpdateVenueAdapterRequest request,
            ITradingRepository repo,
            CancellationToken ct) =>
        {
            var updated = await repo.UpdateVenueAdapterAsync(adapterId, request, ct);
            return updated is null ? Results.NotFound() : Results.Ok(updated);
        })
        .WithName("UpdateVenueAdapter");

        group.MapDelete("/venue-adapters/{adapterId:guid}", [Authorize(Policy = TradingPolicies.SpecialistOrAdmin)] async (
            Guid adapterId,
            ITradingRepository repo,
            CancellationToken ct) =>
        {
            var deleted = await repo.DeleteVenueAdapterAsync(adapterId, ct);
            return deleted ? Results.NoContent() : Results.NotFound();
        })
        .WithName("DeleteVenueAdapter");

        group.MapGet("/venues/{venueId:guid}/adapters", async (
            Guid venueId,
            ITradingRepository repo,
            CancellationToken ct) =>
        {
            var adapters = await repo.GetVenueAdaptersByVenueAsync(venueId, ct);
            return Results.Ok(adapters);
        })
        .WithName("GetVenueAdaptersByVenue");

        group.MapGet("/venue-adapters/enabled", async (
            ITradingRepository repo,
            CancellationToken ct) =>
        {
            var adapters = await repo.GetEnabledVenueAdaptersAsync(ct);
            return Results.Ok(adapters);
        })
        .WithName("GetEnabledVenueAdapters");

        // Webhook/Integration Endpoints (public, no auth required for webhooks)
        var webhookGroup = routes.MapGroup("/api/webhooks/trading")
            .WithTags("TradingWebhooks");

        webhookGroup.MapPost("/venue/{venueId:guid}", async (
            Guid venueId,
            HttpContext httpContext,
            VenueWebhookNotification notification,
            ITradingRepository repo,
            CancellationToken ct) =>
        {
            // Validate webhook signature
            var validateRequest = new ValidateWebhookRequest(
                VenueId: venueId,
                Payload: notification.RawPayload,
                Signature: notification.Signature,
                Timestamp: notification.Timestamp);

            var validation = await repo.ValidateWebhookAsync(validateRequest, ct);
            if (!validation.IsValid)
            {
                return Results.Unauthorized();
            }

            var update = await repo.ProcessVenueWebhookAsync(notification, ct);
            return update is null ? Results.BadRequest() : Results.Ok(update);
        })
        .WithName("ProcessVenueWebhook");

        // ====================================================================
        // Phase 3.3: Divestment & Asset Liquidation Management Endpoints
        // ====================================================================
        var liquidationGroup = routes.MapGroup("/api/admin/trading/liquidation")
            .WithTags("LiquidationManagement")
            .RequireAuthorization();

        // --- Liquidation Plan CRUD ---

        liquidationGroup.MapPost("/plans", [Authorize(Policy = TradingPolicies.SpecialistOrAdmin)] async (
            CreateLiquidationPlanRequest request,
            HttpContext httpContext,
            ITradingRepository repo,
            CancellationToken ct) =>
        {
            if (request.PortfolioId == Guid.Empty)
            {
                return Results.BadRequest(new { error = "portfolioId is required" });
            }

            if (string.IsNullOrWhiteSpace(request.Name))
            {
                return Results.BadRequest(new { error = "name is required" });
            }

            var actor = ResolveActor(httpContext);
            var created = await repo.CreateLiquidationPlanAsync(request, actor, ct);
            return Results.Ok(created);
        })
        .WithName("CreateLiquidationPlan");

        liquidationGroup.MapGet("/plans", async (
            HttpContext httpContext,
            ITradingRepository repo,
            CancellationToken ct) =>
        {
            var q = httpContext.Request.Query;
            Guid? portfolioId = Guid.TryParse(q["portfolioId"], out var pid) ? pid : null;
            LiquidationPlanStatus? status = Enum.TryParse<LiquidationPlanStatus>(q["status"], true, out var s) ? s : null;
            LiquidationType? liquidationType = Enum.TryParse<LiquidationType>(q["liquidationType"], true, out var lt) ? lt : null;
            var createdBy = q["createdBy"].FirstOrDefault();
            DateTimeOffset? fromDate = DateTimeOffset.TryParse(q["fromDate"], out var fd) ? fd : null;
            DateTimeOffset? toDate = DateTimeOffset.TryParse(q["toDate"], out var td) ? td : null;
            var page = int.TryParse(q["page"], out var p) ? p : 1;
            var pageSize = int.TryParse(q["pageSize"], out var ps) ? ps : 50;

            var query = new LiquidationPlanQuery(
                PortfolioId: portfolioId,
                Status: status,
                LiquidationType: liquidationType,
                CreatedBy: createdBy,
                FromDate: fromDate,
                ToDate: toDate,
                Page: page,
                PageSize: pageSize);

            var plans = await repo.GetLiquidationPlansAsync(query, ct);
            return Results.Ok(plans);
        })
        .WithName("GetLiquidationPlans");

        liquidationGroup.MapGet("/plans/{planId:guid}", async (
            Guid planId,
            ITradingRepository repo,
            CancellationToken ct) =>
        {
            var plan = await repo.GetLiquidationPlanAsync(planId, ct);
            return plan is null ? Results.NotFound() : Results.Ok(plan);
        })
        .WithName("GetLiquidationPlan");

        liquidationGroup.MapPut("/plans/{planId:guid}", [Authorize(Policy = TradingPolicies.SpecialistOrAdmin)] async (
            Guid planId,
            UpdateLiquidationPlanRequest request,
            ITradingRepository repo,
            CancellationToken ct) =>
        {
            var updated = await repo.UpdateLiquidationPlanAsync(planId, request, ct);
            return updated is null ? Results.NotFound() : Results.Ok(updated);
        })
        .WithName("UpdateLiquidationPlan");

        liquidationGroup.MapDelete("/plans/{planId:guid}", [Authorize(Policy = TradingPolicies.SpecialistOrAdmin)] async (
            Guid planId,
            ITradingRepository repo,
            CancellationToken ct) =>
        {
            var deleted = await repo.DeleteLiquidationPlanAsync(planId, ct);
            return deleted ? Results.NoContent() : Results.NotFound();
        })
        .WithName("DeleteLiquidationPlan");

        // --- Liquidation Plan Status Transitions ---

        liquidationGroup.MapPost("/plans/{planId:guid}/submit", [Authorize(Policy = TradingPolicies.SpecialistOrAdmin)] async (
            Guid planId,
            SubmitLiquidationPlanRequest request,
            HttpContext httpContext,
            ITradingRepository repo,
            CancellationToken ct) =>
        {
            var actor = ResolveActor(httpContext);
            var updated = await repo.SubmitLiquidationPlanAsync(planId, actor, request, ct);
            return updated is null ? Results.Conflict(new { error = "Plan cannot be submitted in its current state." }) : Results.Ok(updated);
        })
        .WithName("SubmitLiquidationPlan");

        liquidationGroup.MapPost("/plans/{planId:guid}/approve", [Authorize(Policy = TradingPolicies.BackofficeOrAdmin)] async (
            Guid planId,
            ApproveLiquidationPlanRequest request,
            HttpContext httpContext,
            ITradingRepository repo,
            CancellationToken ct) =>
        {
            var actor = ResolveActor(httpContext);
            var updated = await repo.ApproveLiquidationPlanAsync(planId, actor, request, ct);
            return updated is null ? Results.Conflict(new { error = "Plan cannot be approved in its current state." }) : Results.Ok(updated);
        })
        .WithName("ApproveLiquidationPlan");

        liquidationGroup.MapPost("/plans/{planId:guid}/reject", [Authorize(Policy = TradingPolicies.BackofficeOrAdmin)] async (
            Guid planId,
            RejectLiquidationPlanRequest request,
            HttpContext httpContext,
            ITradingRepository repo,
            CancellationToken ct) =>
        {
            if (string.IsNullOrWhiteSpace(request.Reason))
            {
                return Results.BadRequest(new { error = "reason is required for rejection" });
            }

            var actor = ResolveActor(httpContext);
            var updated = await repo.RejectLiquidationPlanAsync(planId, actor, request, ct);
            return updated is null ? Results.Conflict(new { error = "Plan cannot be rejected in its current state." }) : Results.Ok(updated);
        })
        .WithName("RejectLiquidationPlan");

        liquidationGroup.MapPost("/plans/{planId:guid}/execute", [Authorize(Policy = TradingPolicies.SpecialistOrAdmin)] async (
            Guid planId,
            ExecuteLiquidationPlanRequest request,
            HttpContext httpContext,
            ITradingRepository repo,
            CancellationToken ct) =>
        {
            var actor = ResolveActor(httpContext);
            var updated = await repo.ExecuteLiquidationPlanAsync(planId, actor, request, ct);
            return updated is null ? Results.Conflict(new { error = "Plan cannot be executed in its current state." }) : Results.Ok(updated);
        })
        .WithName("ExecuteLiquidationPlan");

        liquidationGroup.MapPost("/plans/{planId:guid}/cancel", [Authorize(Policy = TradingPolicies.SpecialistOrAdmin)] async (
            Guid planId,
            CancelLiquidationPlanRequest request,
            HttpContext httpContext,
            ITradingRepository repo,
            CancellationToken ct) =>
        {
            if (string.IsNullOrWhiteSpace(request.Reason))
            {
                return Results.BadRequest(new { error = "reason is required for cancellation" });
            }

            var actor = ResolveActor(httpContext);
            var updated = await repo.CancelLiquidationPlanAsync(planId, actor, request, ct);
            return updated is null ? Results.Conflict(new { error = "Plan cannot be cancelled in its current state." }) : Results.Ok(updated);
        })
        .WithName("CancelLiquidationPlan");

        // --- Liquidation Task Endpoints ---

        liquidationGroup.MapGet("/plans/{planId:guid}/tasks", async (
            Guid planId,
            ITradingRepository repo,
            CancellationToken ct) =>
        {
            var tasks = await repo.GetLiquidationTasksAsync(planId, ct);
            return Results.Ok(tasks);
        })
        .WithName("GetLiquidationTasks");

        liquidationGroup.MapGet("/plans/{planId:guid}/tasks/status/{status}", async (
            Guid planId,
            LiquidationTaskStatus status,
            ITradingRepository repo,
            CancellationToken ct) =>
        {
            var tasks = await repo.GetLiquidationTasksByStatusAsync(planId, status, ct);
            return Results.Ok(tasks);
        })
        .WithName("GetLiquidationTasksByStatus");

        liquidationGroup.MapPost("/tasks/{taskId:guid}/retry", [Authorize(Policy = TradingPolicies.SpecialistOrAdmin)] async (
            Guid taskId,
            RetryLiquidationTaskRequest request,
            ITradingRepository repo,
            CancellationToken ct) =>
        {
            var updated = await repo.UpdateLiquidationTaskAsync(taskId, new UpdateLiquidationTaskRequest(
                TargetQuantity: null,
                TargetPrice: null,
                Notes: request.Notes), ct);
            if (updated is null)
            {
                return Results.NotFound(new { error = "Task not found." });
            }
            return Results.Ok(updated);
        })
        .WithName("RetryLiquidationTask");

        liquidationGroup.MapPost("/tasks/{taskId:guid}/cancel", [Authorize(Policy = TradingPolicies.SpecialistOrAdmin)] async (
            Guid taskId,
            CancelLiquidationTaskRequest request,
            ITradingRepository repo,
            CancellationToken ct) =>
        {
            if (string.IsNullOrWhiteSpace(request.Reason))
            {
                return Results.BadRequest(new { error = "reason is required for cancellation" });
            }

            var updated = await repo.UpdateLiquidationTaskAsync(taskId, new UpdateLiquidationTaskRequest(
                TargetQuantity: null,
                TargetPrice: null,
                Notes: request.Reason), ct);
            if (updated is null)
            {
                return Results.NotFound(new { error = "Task not found." });
            }
            return Results.Ok(updated);
        })
        .WithName("CancelLiquidationTask");

        // --- Tax Lot Management Endpoints ---

        liquidationGroup.MapGet("/plans/{planId:guid}/tax-lots", async (
            Guid planId,
            HttpContext httpContext,
            ITradingRepository repo,
            CancellationToken ct) =>
        {
            // First get the plan to find the portfolioId
            var plan = await repo.GetLiquidationPlanAsync(planId, ct);
            if (plan is null)
            {
                return Results.NotFound(new { error = "Plan not found." });
            }

            var q = httpContext.Request.Query;
            var symbol = q["symbol"].FirstOrDefault();
            var page = int.TryParse(q["page"], out var p) ? p : 1;
            var pageSize = int.TryParse(q["pageSize"], out var ps) ? ps : 100;

            var query = new TaxLotQuery(
                PortfolioId: plan.PortfolioId,
                Symbol: symbol,
                IsActive: true,
                HasAvailableQuantity: true,
                Page: page,
                PageSize: pageSize);

            var lots = await repo.GetTaxLotsAsync(query, ct);
            return Results.Ok(lots);
        })
        .WithName("GetLiquidationPlanTaxLots");

        liquidationGroup.MapPost("/tax-lots", [Authorize(Policy = TradingPolicies.SpecialistOrAdmin)] async (
            HttpContext httpContext,
            ITradingRepository repo,
            CancellationToken ct) =>
        {
            // Read the request body manually since CreateTaxLotRequest requires portfolioId from query
            var portfolioIdStr = httpContext.Request.Query["portfolioId"].FirstOrDefault();
            if (!Guid.TryParse(portfolioIdStr, out var portfolioId))
            {
                return Results.BadRequest(new { error = "portfolioId query parameter is required" });
            }

            var request = await httpContext.Request.ReadFromJsonAsync<CreateTaxLotRequest>(ct);
            if (request is null)
            {
                return Results.BadRequest(new { error = "Invalid request body" });
            }

            if (string.IsNullOrWhiteSpace(request.Symbol) || request.Quantity <= 0 || request.CostBasis <= 0)
            {
                return Results.BadRequest(new { error = "symbol, quantity (>0), and costBasis (>0) are required" });
            }

            var actor = ResolveActor(httpContext);
            var created = await repo.CreateTaxLotAsync(portfolioId, request, actor, ct);
            return Results.Ok(created);
        })
        .WithName("CreateTaxLot");

        liquidationGroup.MapPut("/tax-lots/{lotId:guid}", [Authorize(Policy = TradingPolicies.SpecialistOrAdmin)] async (
            Guid lotId,
            UpdateTaxLotRequest request,
            ITradingRepository repo,
            CancellationToken ct) =>
        {
            var updated = await repo.UpdateTaxLotAsync(lotId, request, ct);
            return updated is null ? Results.NotFound() : Results.Ok(updated);
        })
        .WithName("UpdateTaxLot");

        liquidationGroup.MapPost("/plans/{planId:guid}/tax-lots/assign", [Authorize(Policy = TradingPolicies.SpecialistOrAdmin)] async (
            Guid planId,
            AssignTaxLotsRequest request,
            HttpContext httpContext,
            ITradingRepository repo,
            CancellationToken ct) =>
        {
            if (request.PlanId == Guid.Empty)
            {
                // Use planId from route
                request = request with { PlanId = planId };
            }

            if (string.IsNullOrWhiteSpace(request.Symbol) || request.Quantity <= 0)
            {
                return Results.BadRequest(new { error = "symbol and quantity (>0) are required" });
            }

            var actor = ResolveActor(httpContext);
            var result = await repo.AssignTaxLotsAsync(request, actor, ct);
            return Results.Ok(result);
        })
        .WithName("AssignTaxLots");

        liquidationGroup.MapGet("/tasks/{taskId:guid}/assignments", async (
            Guid taskId,
            ITradingRepository repo,
            CancellationToken ct) =>
        {
            var assignments = await repo.GetTaxLotAssignmentsAsync(taskId, ct);
            return Results.Ok(assignments);
        })
        .WithName("GetTaskTaxLotAssignments");

        liquidationGroup.MapPost("/assignments/{assignmentId:guid}/release", [Authorize(Policy = TradingPolicies.SpecialistOrAdmin)] async (
            Guid assignmentId,
            HttpContext httpContext,
            ITradingRepository repo,
            CancellationToken ct) =>
        {
            var actor = ResolveActor(httpContext);
            var released = await repo.ReleaseTaxLotAssignmentAsync(assignmentId, "Manual release", actor, ct);
            return released ? Results.Ok(new { success = true }) : Results.NotFound();
        })
        .WithName("ReleaseTaxLotAssignment");

        // --- Bulk Order Operations ---

        liquidationGroup.MapPost("/plans/{planId:guid}/bulk-orders", [Authorize(Policy = TradingPolicies.SpecialistOrAdmin)] async (
            Guid planId,
            CreateBulkOrdersRequest request,
            HttpContext httpContext,
            ITradingRepository repo,
            CancellationToken ct) =>
        {
            if (request.PlanId == Guid.Empty)
            {
                request = request with { PlanId = planId };
            }

            if (request.TaskIds.Count == 0)
            {
                return Results.BadRequest(new { error = "taskIds must contain at least one task" });
            }

            var actor = ResolveActor(httpContext);
            var batch = await repo.CreateBulkOrdersAsync(request, actor, ct);
            return Results.Ok(batch);
        })
        .WithName("CreateBulkOrders");

        liquidationGroup.MapGet("/bulk-orders/{batchId:guid}", async (
            Guid batchId,
            ITradingRepository repo,
            CancellationToken ct) =>
        {
            var batch = await repo.GetBulkOrderBatchAsync(batchId, ct);
            return batch is null ? Results.NotFound() : Results.Ok(batch);
        })
        .WithName("GetBulkOrderBatch");

        // --- Progress Tracking ---

        liquidationGroup.MapGet("/plans/{planId:guid}/progress", async (
            Guid planId,
            ITradingRepository repo,
            CancellationToken ct) =>
        {
            var progress = await repo.GetLiquidationProgressAsync(planId, ct);
            return Results.Ok(progress);
        })
        .WithName("GetLiquidationProgress");

        // --- Strategy Info ---

        liquidationGroup.MapGet("/tax-lot-strategies", async (
            ITradingRepository repo,
            CancellationToken ct) =>
        {
            var strategies = await repo.GetAvailableTaxLotStrategiesAsync(ct);
            return Results.Ok(strategies);
        })
        .WithName("GetAvailableTaxLotStrategies");

        // ============================================================
        // Phase 3: Rebalancing Engine Endpoints
        // ============================================================

        #region Rebalancing Runs

        // GET /api/admin/trading/rebalance/runs - List rebalance runs
        group.MapGet("/rebalance/runs", async (HttpContext httpContext,
            ITradingRepository repo, CancellationToken ct) =>
        {
            var q = httpContext.Request.Query;
            Guid? portfolioId = Guid.TryParse(q["portfolioId"], out var pid) ? pid : null;
            Guid? planId = Guid.TryParse(q["allocationPlanId"], out var apid) ? apid : null;
            RebalanceRunStatus? status = Enum.TryParse<RebalanceRunStatus>(q["status"], true, out var s) ? s : null;
            RebalanceTriggerType? triggerType = Enum.TryParse<RebalanceTriggerType>(q["triggerType"], true, out var tt) ? tt : null;
            DateTimeOffset? from = DateTimeOffset.TryParse(q["fromDate"], out var f) ? f : null;
            DateTimeOffset? to = DateTimeOffset.TryParse(q["toDate"], out var t) ? t : null;
            var page = int.TryParse(q["page"], out var p) ? p : 1;
            var pageSize = int.TryParse(q["pageSize"], out var ps) ? ps : 50;

            var query = new RebalanceRunQuery(
                PortfolioId: portfolioId,
                AllocationPlanId: planId,
                Status: status,
                TriggerType: triggerType,
                CreatedBy: q["createdBy"],
                FromDate: from,
                ToDate: to,
                Page: page,
                PageSize: pageSize);

            var runs = await repo.GetRebalanceRunsAsync(query, ct);
            return Results.Ok(runs);
        })
        .WithName("GetRebalanceRuns");

        // GET /api/admin/trading/rebalance/runs/{runId} - Get rebalance run detail
        group.MapGet("/rebalance/runs/{runId:guid}", async (Guid runId,
            ITradingRepository repo, CancellationToken ct) =>
        {
            var run = await repo.GetRebalanceRunAsync(runId, ct);
            if (run is null) return Results.NotFound();
            var orders = await repo.GetRebalanceOrdersAsync(runId, ct);
            run.Orders = orders.ToList();
            return Results.Ok(run);
        })
        .WithName("GetRebalanceRun");

        // GET /api/admin/trading/rebalance/runs/{runId}/summary - Get rebalance summary
        group.MapGet("/rebalance/runs/{runId:guid}/summary", async (Guid runId,
            ITradingRepository repo, CancellationToken ct) =>
        {
            var summary = await repo.GetRebalanceSummaryAsync(runId, ct);
            return Results.Ok(summary);
        })
        .WithName("GetRebalanceRunSummary");

        // POST /api/admin/trading/rebalance/runs - Create a new rebalance run
        group.MapPost("/rebalance/runs", [Authorize(Policy = TradingPolicies.SpecialistOrAdmin)] async (
            CreateRebalanceRunRequest request,
            HttpContext httpContext,
            ITradingRepository repo,
            CancellationToken ct) =>
        {
            if (request.PortfolioId == Guid.Empty)
                return Results.BadRequest(new { error = "portfolioId is required" });
            if (request.AllocationPlanId == Guid.Empty)
                return Results.BadRequest(new { error = "allocationPlanId is required" });

            var actor = ResolveActor(httpContext);
            var run = await repo.CreateRebalanceRunAsync(request, actor, ct);
            return Results.Ok(run);
        })
        .WithName("CreateRebalanceRun");

        // POST /api/admin/trading/rebalance/runs/{runId}/analyze - Run analysis
        group.MapPost("/rebalance/runs/{runId:guid}/analyze", [Authorize(Policy = TradingPolicies.SpecialistOrAdmin)] async (
            Guid runId,
            HttpContext httpContext,
            RebalancingEngine engine,
            CancellationToken ct) =>
        {
            var actor = ResolveActor(httpContext);
            var result = await engine.AnalyzePortfolioAsync(runId, actor, ct);
            return Results.Ok(result);
        })
        .WithName("AnalyzeRebalanceRun");

        // POST /api/admin/trading/rebalance/runs/{runId}/approve - Approve rebalance
        group.MapPost("/rebalance/runs/{runId:guid}/approve", [Authorize(Policy = TradingPolicies.SpecialistOrAdmin)] async (
            Guid runId,
            ApproveRebalanceRunRequest request,
            HttpContext httpContext,
            ITradingRepository repo,
            CancellationToken ct) =>
        {
            var actor = ResolveActor(httpContext);
            var run = await repo.ApproveRebalanceRunAsync(runId, actor, request, ct);
            return run is null ? Results.NotFound() : Results.Ok(run);
        })
        .WithName("ApproveRebalanceRun");

        // POST /api/admin/trading/rebalance/runs/{runId}/execute - Execute rebalance
        group.MapPost("/rebalance/runs/{runId:guid}/execute", [Authorize(Policy = TradingPolicies.SpecialistOrAdmin)] async (
            Guid runId,
            ExecuteRebalanceRunRequest request,
            HttpContext httpContext,
            RebalancingEngine engine,
            CancellationToken ct) =>
        {
            var actor = ResolveActor(httpContext);
            var result = await engine.ExecuteRebalanceAsync(runId, actor, request, ct);
            return Results.Ok(result);
        })
        .WithName("ExecuteRebalanceRun");

        // POST /api/admin/trading/rebalance/runs/{runId}/cancel - Cancel rebalance
        group.MapPost("/rebalance/runs/{runId:guid}/cancel", [Authorize(Policy = TradingPolicies.SpecialistOrAdmin)] async (
            Guid runId,
            CancelRebalanceRunRequest request,
            HttpContext httpContext,
            ITradingRepository repo,
            CancellationToken ct) =>
        {
            var actor = ResolveActor(httpContext);
            var run = await repo.CancelRebalanceRunAsync(runId, actor, request, ct);
            return run is null ? Results.NotFound() : Results.Ok(run);
        })
        .WithName("CancelRebalanceRun");

        #endregion

        #region Rebalance Orders

        // GET /api/admin/trading/rebalance/runs/{runId}/orders - List orders for a run
        group.MapGet("/rebalance/runs/{runId:guid}/orders", async (Guid runId,
            ITradingRepository repo, CancellationToken ct) =>
        {
            var orders = await repo.GetRebalanceOrdersAsync(runId, ct);
            return Results.Ok(orders);
        })
        .WithName("GetRebalanceOrders");

        // PATCH /api/admin/trading/rebalance/orders/{orderId} - Update a rebalance order
        group.MapPatch("/rebalance/orders/{orderId:guid}", [Authorize(Policy = TradingPolicies.SpecialistOrAdmin)] async (
            Guid orderId,
            UpdateRebalanceOrderRequest request,
            ITradingRepository repo,
            CancellationToken ct) =>
        {
            var order = await repo.UpdateRebalanceOrderAsync(orderId, request, ct);
            return order is null ? Results.NotFound() : Results.Ok(order);
        })
        .WithName("UpdateRebalanceOrder");

        #endregion

        #region Rebalance Thresholds

        // GET /api/admin/trading/rebalance/thresholds - List thresholds
        group.MapGet("/rebalance/thresholds", async (HttpContext httpContext,
            ITradingRepository repo, CancellationToken ct) =>
        {
            var q = httpContext.Request.Query;
            Guid? portfolioId = Guid.TryParse(q["portfolioId"], out var pid) ? pid : null;
            Guid? targetId = Guid.TryParse(q["allocationTargetId"], out var tid) ? tid : null;
            bool? isEnabled = bool.TryParse(q["isEnabled"], out var ie) ? ie : null;
            var page = int.TryParse(q["page"], out var p) ? p : 1;
            var pageSize = int.TryParse(q["pageSize"], out var ps) ? ps : 50;

            var query = new RebalanceThresholdQuery(
                PortfolioId: portfolioId,
                AllocationTargetId: targetId,
                IsEnabled: isEnabled,
                Page: page,
                PageSize: pageSize);

            var thresholds = await repo.GetRebalanceThresholdsAsync(query, ct);
            return Results.Ok(thresholds);
        })
        .WithName("GetRebalanceThresholds");

        // GET /api/admin/trading/rebalance/thresholds/{thresholdId:guid} - Get threshold
        group.MapGet("/rebalance/thresholds/{thresholdId:guid}", async (Guid thresholdId,
            ITradingRepository repo, CancellationToken ct) =>
        {
            var threshold = await repo.GetRebalanceThresholdAsync(thresholdId, ct);
            return threshold is null ? Results.NotFound() : Results.Ok(threshold);
        })
        .WithName("GetRebalanceThreshold");

        // POST /api/admin/trading/rebalance/thresholds - Create threshold
        group.MapPost("/rebalance/thresholds", [Authorize(Policy = TradingPolicies.SpecialistOrAdmin)] async (
            CreateRebalanceThresholdRequest request,
            ITradingRepository repo,
            CancellationToken ct) =>
        {
            if (request.PortfolioId == Guid.Empty)
                return Results.BadRequest(new { error = "portfolioId is required" });
            if (request.DriftThreshold <= 0)
                return Results.BadRequest(new { error = "driftThreshold must be > 0" });

            var threshold = await repo.CreateRebalanceThresholdAsync(request, ct);
            return Results.Ok(threshold);
        })
        .WithName("CreateRebalanceThreshold");

        // PATCH /api/admin/trading/rebalance/thresholds/{thresholdId:guid} - Update threshold
        group.MapPatch("/rebalance/thresholds/{thresholdId:guid}", [Authorize(Policy = TradingPolicies.SpecialistOrAdmin)] async (
            Guid thresholdId,
            UpdateRebalanceThresholdRequest request,
            ITradingRepository repo,
            CancellationToken ct) =>
        {
            var threshold = await repo.UpdateRebalanceThresholdAsync(thresholdId, request, ct);
            return threshold is null ? Results.NotFound() : Results.Ok(threshold);
        })
        .WithName("UpdateRebalanceThreshold");

        // DELETE /api/admin/trading/rebalance/thresholds/{thresholdId:guid} - Delete threshold
        group.MapDelete("/rebalance/thresholds/{thresholdId:guid}", [Authorize(Policy = TradingPolicies.SpecialistOrAdmin)] async (
            Guid thresholdId,
            ITradingRepository repo,
            CancellationToken ct) =>
        {
            var deleted = await repo.DeleteRebalanceThresholdAsync(thresholdId, ct);
            return deleted ? Results.NoContent() : Results.NotFound();
        })
        .WithName("DeleteRebalanceThreshold");

        #endregion

        #region Rebalance Schedules

        // GET /api/admin/trading/rebalance/schedules - List schedules
        group.MapGet("/rebalance/schedules", async (HttpContext httpContext,
            ITradingRepository repo, CancellationToken ct) =>
        {
            var q = httpContext.Request.Query;
            Guid? portfolioId = Guid.TryParse(q["portfolioId"], out var pid) ? pid : null;
            Guid? planId = Guid.TryParse(q["allocationPlanId"], out var apid) ? apid : null;
            bool? isEnabled = bool.TryParse(q["isEnabled"], out var ie) ? ie : null;
            var page = int.TryParse(q["page"], out var p) ? p : 1;
            var pageSize = int.TryParse(q["pageSize"], out var ps) ? ps : 50;

            var query = new RebalanceScheduleQuery(
                PortfolioId: portfolioId,
                AllocationPlanId: planId,
                IsEnabled: isEnabled,
                Page: page,
                PageSize: pageSize);

            var schedules = await repo.GetRebalanceSchedulesAsync(query, ct);
            return Results.Ok(schedules);
        })
        .WithName("GetRebalanceSchedules");

        // GET /api/admin/trading/rebalance/schedules/{scheduleId:guid} - Get schedule
        group.MapGet("/rebalance/schedules/{scheduleId:guid}", async (Guid scheduleId,
            ITradingRepository repo, CancellationToken ct) =>
        {
            var schedule = await repo.GetRebalanceScheduleAsync(scheduleId, ct);
            return schedule is null ? Results.NotFound() : Results.Ok(schedule);
        })
        .WithName("GetRebalanceSchedule");

        // POST /api/admin/trading/rebalance/schedules - Create schedule
        group.MapPost("/rebalance/schedules", [Authorize(Policy = TradingPolicies.SpecialistOrAdmin)] async (
            CreateRebalanceScheduleRequest request,
            ITradingRepository repo,
            CancellationToken ct) =>
        {
            if (request.PortfolioId == Guid.Empty)
                return Results.BadRequest(new { error = "portfolioId is required" });
            if (request.AllocationPlanId == Guid.Empty)
                return Results.BadRequest(new { error = "allocationPlanId is required" });
            if (string.IsNullOrWhiteSpace(request.Name))
                return Results.BadRequest(new { error = "name is required" });
            if (string.IsNullOrWhiteSpace(request.CronExpression))
                return Results.BadRequest(new { error = "cronExpression is required" });

            var schedule = await repo.CreateRebalanceScheduleAsync(request, ct);
            return Results.Ok(schedule);
        })
        .WithName("CreateRebalanceSchedule");

        // PATCH /api/admin/trading/rebalance/schedules/{scheduleId:guid} - Update schedule
        group.MapPatch("/rebalance/schedules/{scheduleId:guid}", [Authorize(Policy = TradingPolicies.SpecialistOrAdmin)] async (
            Guid scheduleId,
            UpdateRebalanceScheduleRequest request,
            ITradingRepository repo,
            CancellationToken ct) =>
        {
            var schedule = await repo.UpdateRebalanceScheduleAsync(scheduleId, request, ct);
            return schedule is null ? Results.NotFound() : Results.Ok(schedule);
        })
        .WithName("UpdateRebalanceSchedule");

        // DELETE /api/admin/trading/rebalance/schedules/{scheduleId:guid} - Delete schedule
        group.MapDelete("/rebalance/schedules/{scheduleId:guid}", [Authorize(Policy = TradingPolicies.SpecialistOrAdmin)] async (
            Guid scheduleId,
            ITradingRepository repo,
            CancellationToken ct) =>
        {
            var deleted = await repo.DeleteRebalanceScheduleAsync(scheduleId, ct);
            return deleted ? Results.NoContent() : Results.NotFound();
        })
        .WithName("DeleteRebalanceSchedule");

        #endregion

        #region What-If Analysis

        // POST /api/admin/trading/rebalance/what-if - Run what-if analysis
        group.MapPost("/rebalance/what-if", [Authorize(Policy = TradingPolicies.SpecialistOrAdmin)] async (
            WhatIfRebalanceRequest request,
            RebalancingEngine engine,
            CancellationToken ct) =>
        {
            if (request.PortfolioId == Guid.Empty)
                return Results.BadRequest(new { error = "portfolioId is required" });
            if (request.AllocationPlanId == Guid.Empty)
                return Results.BadRequest(new { error = "allocationPlanId is required" });

            var result = await engine.WhatIfAnalysisAsync(request, ct);
            return Results.Ok(result);
        })
        .WithName("WhatIfRebalance");

        #endregion

        #region Phase 4: Order Amendments

        // PATCH /api/admin/trading/orders/{orderId:guid}/amend - Amend an order
        group.MapPatch("/orders/{orderId:guid}/amend", [Authorize(Policy = TradingPolicies.SpecialistOrAdmin)] async (
            Guid orderId,
            AmendOrderRequest request,
            ITradingRepository repo,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            var actor = ResolveActor(httpContext);
            var amendment = await repo.AmendOrderAsync(orderId, request, actor, ct);
            return amendment is null ? Results.BadRequest(new { error = "Order not found or cannot be amended" }) : Results.Ok(amendment);
        })
        .WithName("AmendOrder");

        // GET /api/admin/trading/orders/{orderId:guid}/amendments - Get order amendments
        group.MapGet("/orders/{orderId:guid}/amendments", [Authorize(Policy = TradingPolicies.SpecialistOrAdmin)] async (
            Guid orderId,
            ITradingRepository repo,
            CancellationToken ct) =>
        {
            var amendments = await repo.GetAmendmentsAsync(orderId, ct);
            return Results.Ok(amendments);
        })
        .WithName("GetOrderAmendments");

        #endregion

        #region Phase 4: Commission Tracking

        // POST /api/admin/trading/orders/{orderId:guid}/commissions - Add commission
        group.MapPost("/orders/{orderId:guid}/commissions", [Authorize(Policy = TradingPolicies.SpecialistOrAdmin)] async (
            Guid orderId,
            AddCommissionRequest request,
            ITradingRepository repo,
            CancellationToken ct) =>
        {
            var commission = await repo.AddCommissionAsync(orderId, request, ct);
            return Results.Created($"/api/admin/trading/orders/{orderId}/commissions/{commission.CommissionId}", commission);
        })
        .WithName("AddOrderCommission");

        // GET /api/admin/trading/orders/{orderId:guid}/commissions - Get order commissions
        group.MapGet("/orders/{orderId:guid}/commissions", [Authorize(Policy = TradingPolicies.SpecialistOrAdmin)] async (
            Guid orderId,
            ITradingRepository repo,
            CancellationToken ct) =>
        {
            var commissions = await repo.GetCommissionsAsync(orderId, ct);
            return Results.Ok(commissions);
        })
        .WithName("GetOrderCommissions");

        #endregion

        #region Phase 4: Settlement Batches

        // POST /api/admin/trading/settlement-batches - Create settlement batch
        group.MapPost("/settlement-batches", [Authorize(Policy = TradingPolicies.BackofficeOrAdmin)] async (
            CreateSettlementBatchRequest request,
            ITradingRepository repo,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            var actor = ResolveActor(httpContext);
            var batch = await repo.CreateSettlementBatchAsync(request, actor, ct);
            return Results.Created($"/api/admin/trading/settlement-batches/{batch.BatchId}", batch);
        })
        .WithName("CreateSettlementBatch");

        // GET /api/admin/trading/settlement-batches - List all settlement batches
        group.MapGet("/settlement-batches", [Authorize(Policy = TradingPolicies.BackofficeOrAdmin)] async (
            ITradingRepository repo,
            CancellationToken ct) =>
        {
            var batches = await repo.GetSettlementBatchesAsync(ct);
            return Results.Ok(batches);
        })
        .WithName("GetSettlementBatches");

        // GET /api/admin/trading/settlement-batches/{batchId:guid} - Get single batch
        group.MapGet("/settlement-batches/{batchId:guid}", [Authorize(Policy = TradingPolicies.BackofficeOrAdmin)] async (
            Guid batchId,
            ITradingRepository repo,
            CancellationToken ct) =>
        {
            var batch = await repo.GetSettlementBatchAsync(batchId, ct);
            return batch is null ? Results.NotFound() : Results.Ok(batch);
        })
        .WithName("GetSettlementBatch");

        // PUT /api/admin/trading/settlement-batches/{batchId:guid}/status - Update batch status
        group.MapPut("/settlement-batches/{batchId:guid}/status", [Authorize(Policy = TradingPolicies.BackofficeOrAdmin)] async (
            Guid batchId,
            UpdateSettlementBatchStatusRequest request,
            ITradingRepository repo,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            var actor = ResolveActor(httpContext);
            var batch = await repo.UpdateSettlementBatchStatusAsync(batchId, request, actor, ct);
            return batch is null ? Results.NotFound() : Results.Ok(batch);
        })
        .WithName("UpdateSettlementBatchStatus");

        // POST /api/admin/trading/settlement-batches/{batchId:guid}/items - Add item to batch
        group.MapPost("/settlement-batches/{batchId:guid}/items", [Authorize(Policy = TradingPolicies.BackofficeOrAdmin)] async (
            Guid batchId,
            AddSettlementItemRequest request,
            ITradingRepository repo,
            CancellationToken ct) =>
        {
            try
            {
                var item = await repo.AddSettlementBatchItemAsync(batchId, request, ct);
                return Results.Created($"/api/admin/trading/settlement-batches/{batchId}/items/{item.ItemId}", item);
            }
            catch (InvalidOperationException ex)
            {
                return Results.BadRequest(new { error = ex.Message });
            }
        })
        .WithName("AddSettlementBatchItem");

        // GET /api/admin/trading/settlement-batches/{batchId:guid}/items - List items in batch
        group.MapGet("/settlement-batches/{batchId:guid}/items", [Authorize(Policy = TradingPolicies.BackofficeOrAdmin)] async (
            Guid batchId,
            ITradingRepository repo,
            CancellationToken ct) =>
        {
            var items = await repo.GetSettlementBatchItemsAsync(batchId, ct);
            return Results.Ok(items);
        })
        .WithName("GetSettlementBatchItems");

        // PUT /api/admin/trading/settlement-batches/items/{itemId:guid}/status - Update item status
        group.MapPut("/settlement-batches/items/{itemId:guid}/status", [Authorize(Policy = TradingPolicies.BackofficeOrAdmin)] async (
            Guid itemId,
            UpdateSettlementItemStatusRequest request,
            ITradingRepository repo,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            var actor = ResolveActor(httpContext);
            var item = await repo.UpdateSettlementBatchItemStatusAsync(itemId, request, actor, ct);
            return item is null ? Results.NotFound() : Results.Ok(item);
        })
        .WithName("UpdateSettlementBatchItemStatus");

        #endregion

        #region Phase 4: Time-in-Force & Settlement Cleanup

        // POST /api/admin/trading/orders/cancel-expired-tif - Cancel expired Day orders
        group.MapPost("/orders/cancel-expired-tif", [Authorize(Policy = TradingPolicies.BackofficeOrAdmin)] async (
            ITradingRepository repo,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            var actor = ResolveActor(httpContext);
            var count = await repo.CancelUnfilledOrdersByTimeInForceAsync(actor, ct);
            return Results.Ok(new { cancelledCount = count });
        })
        .WithName("CancelExpiredTimeInForceOrders");

        // GET /api/admin/trading/orders/unsettled - Get unsettled orders
        group.MapGet("/orders/unsettled", [Authorize(Policy = TradingPolicies.BackofficeOrAdmin)] async (
            ITradingRepository repo,
            CancellationToken ct) =>
        {
            var orders = await repo.GetUnsettledOrdersAsync(ct);
            return Results.Ok(orders);
        })
        .WithName("GetUnsettledOrders");

        #endregion

        return routes;
    }

    private static string ResolveActor(HttpContext httpContext)
    {
        var headerName = httpContext.Request.Headers["X-User-Name"].ToString();
        if (!string.IsNullOrWhiteSpace(headerName)) return headerName;

        var headerId = httpContext.Request.Headers["X-User-Id"].ToString();
        if (!string.IsNullOrWhiteSpace(headerId)) return headerId;

        var claimName = httpContext.User.Identity?.Name;
        if (!string.IsNullOrWhiteSpace(claimName)) return claimName;

        var sub = httpContext.User.Claims.FirstOrDefault(c => c.Type == "sub")?.Value;
        return string.IsNullOrWhiteSpace(sub) ? "unknown" : sub;
    }
}

