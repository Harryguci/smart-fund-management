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

            var created = await repo.CreatePortfolioAsync(request, ct);
            return Results.Ok(created);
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

            var actor = ResolveActor(httpContext);
            var execution = await repo.RecordExecutionAsync(orderId, request, actor, ct);
            return execution is null ? Results.Conflict(new { error = "Execution cannot be recorded for this order." }) : Results.Ok(execution);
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

