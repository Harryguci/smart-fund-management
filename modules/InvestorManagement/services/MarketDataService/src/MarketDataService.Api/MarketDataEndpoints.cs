using System.Globalization;
using MarketDataService.Api.Contracts;
using MarketDataService.Api.Infrastructure;
using Microsoft.AspNetCore.Authorization;

namespace MarketDataService.Api;

public static class MarketDataEndpoints
{
    public static IEndpointRouteBuilder MapMarketDataEndpoints(this IEndpointRouteBuilder routes)
    {
        var group = routes.MapGroup("/api/v1")
            .WithTags("MarketData")
            .RequireAuthorization();

        group.MapGet("/quotes/{symbol}", async (
            string symbol,
            IQuoteCache cache,
            IQuoteRepository repo,
            CancellationToken ct) =>
        {
            var normalized = NormalizeSymbol(symbol);
            if (string.IsNullOrWhiteSpace(normalized)) return Results.BadRequest(new { error = "symbol is required" });

            var cached = await cache.GetLatestAsync(normalized, ct);
            if (cached is not null) return Results.Ok(ToQuoteDto(cached));

            var latest = await repo.GetLatestQuoteAsync(normalized, ct);
            return latest is null ? Results.NotFound() : Results.Ok(ToQuoteDto(latest));
        })
        .WithName("GetLatestQuote");

        group.MapGet("/stats", (PollingStatus status) =>
        {
            return Results.Ok(new
            {
                status.LastPollStartedAt,
                status.LastPollCompletedAt,
                status.LastSymbolsCount,
                status.LastQuotesCount,
                status.LastError,
                status.LastErrorAt
            });
        })
        .WithName("GetMarketDataStats");

        group.MapGet("/quotes", async (
            HttpContext httpContext,
            IQuoteCache cache,
            IQuoteRepository repo,
            CancellationToken ct) =>
        {
            var symbolsRaw = httpContext.Request.Query["symbols"].ToString();
            if (string.IsNullOrWhiteSpace(symbolsRaw))
            {
                return Results.BadRequest(new { error = "symbols query parameter is required (comma-separated)" });
            }

            var symbols = symbolsRaw.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(NormalizeSymbol)
                .Where(s => !string.IsNullOrWhiteSpace(s))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Take(200)
                .ToList();

            var results = new List<QuoteDto>(symbols.Count);
            foreach (var s in symbols)
            {
                var cached = await cache.GetLatestAsync(s, ct);
                if (cached is not null)
                {
                    results.Add(ToQuoteDto(cached));
                    continue;
                }

                var latest = await repo.GetLatestQuoteAsync(s, ct);
                if (latest is not null) results.Add(ToQuoteDto(latest));
            }

            return Results.Ok(results);
        })
        .WithName("GetLatestQuotesBatch");

        group.MapGet("/history/{symbol}", async (
            string symbol,
            HttpContext httpContext,
            IQuoteRepository repo,
            IConfiguration config,
            CancellationToken ct) =>
        {
            var normalized = NormalizeSymbol(symbol);
            if (string.IsNullOrWhiteSpace(normalized)) return Results.BadRequest(new { error = "symbol is required" });

            var opts = config.GetSection("MarketData").Get<MarketDataOptions>() ?? new MarketDataOptions();

            var from = ParseDateTimeOffset(httpContext.Request.Query["from"]);
            var to = ParseDateTimeOffset(httpContext.Request.Query["to"]);
            var limit = ParseInt(httpContext.Request.Query["limit"], opts.MaxHistoryRows);

            var rows = await repo.GetQuoteHistoryAsync(normalized, from, to, limit, ct);
            var points = rows
                .Select(q => new QuoteHistoryPointDto
                {
                    Symbol = q.Symbol,
                    TsUtc = q.TsUtc,
                    LastPrice = q.LastPrice,
                    Bid = q.Bid,
                    Ask = q.Ask,
                    Volume = q.Volume,
                    Currency = q.Currency,
                    Provider = q.Provider
                })
                .ToList();

            return Results.Ok(new { symbol = normalized, points });
        })
        .WithName("GetQuoteHistory");

        group.MapGet("/symbols", async (ISymbolRepository repo, CancellationToken ct) =>
        {
            var rows = await repo.GetAllSymbolsAsync(ct);
            var dtos = rows.Select(s => new SymbolConfigDto
            {
                Symbol = s.Symbol,
                IsActive = s.IsActive,
                PollingTier = s.PollingTier,
                CreatedAt = s.CreatedAt
            });
            return Results.Ok(dtos);
        })
        .WithName("GetSymbols");

        group.MapPost("/symbols", async (UpsertSymbolRequest req, ISymbolRepository repo, CancellationToken ct) =>
        {
            var symbol = NormalizeSymbol(req.Symbol);
            if (string.IsNullOrWhiteSpace(symbol)) return Results.BadRequest(new { error = "symbol is required" });

            var tier = string.IsNullOrWhiteSpace(req.PollingTier) ? "default" : req.PollingTier.Trim();
            await repo.UpsertSymbolAsync(symbol, req.IsActive, tier, ct);
            return Results.Ok(new { symbol, isActive = req.IsActive, pollingTier = tier });
        })
        .WithName("UpsertSymbol");

        group.MapDelete("/symbols/{symbol}", async (string symbol, ISymbolRepository repo, CancellationToken ct) =>
        {
            var normalized = NormalizeSymbol(symbol);
            if (string.IsNullOrWhiteSpace(normalized)) return Results.BadRequest(new { error = "symbol is required" });

            await repo.DeleteSymbolAsync(normalized, ct);
            return Results.NoContent();
        })
        .WithName("DeleteSymbol");

        group.MapGet("/alerts/rules", async (HttpContext httpContext, IAlertRepository repo, CancellationToken ct) =>
        {
            var symbol = httpContext.Request.Query["symbol"].ToString();
            symbol = string.IsNullOrWhiteSpace(symbol) ? null : NormalizeSymbol(symbol);
            var rules = await repo.GetAlertRulesAsync(symbol, ct);
            var dtos = rules.Select(r => new AlertRuleDto
            {
                RuleId = r.RuleId,
                Symbol = r.Symbol,
                Condition = r.Condition,
                Threshold = r.Threshold,
                CooldownSeconds = r.CooldownSeconds,
                Severity = r.Severity,
                IsActive = r.IsActive,
                CreatedAt = r.CreatedAt
            });
            return Results.Ok(dtos);
        })
        .WithName("GetAlertRules");

        group.MapPost("/alerts/rules", async (UpsertAlertRuleRequest req, IAlertRepository repo, CancellationToken ct) =>
        {
            var symbol = NormalizeSymbol(req.Symbol);
            if (string.IsNullOrWhiteSpace(symbol)) return Results.BadRequest(new { error = "symbol is required" });

            var condition = (req.Condition ?? string.Empty).Trim();
            if (condition is not ("price_gt" or "price_lt"))
            {
                return Results.BadRequest(new { error = "condition must be one of: price_gt, price_lt" });
            }

            var ruleId = string.IsNullOrWhiteSpace(req.RuleId) ? Guid.NewGuid().ToString("N") : req.RuleId.Trim();
            var cooldown = Math.Clamp(req.CooldownSeconds, 0, 86_400);
            var severity = string.IsNullOrWhiteSpace(req.Severity) ? "medium" : req.Severity.Trim();

            var rule = new AlertRule
            {
                RuleId = ruleId,
                Symbol = symbol,
                Condition = condition,
                Threshold = req.Threshold,
                CooldownSeconds = cooldown,
                Severity = severity,
                IsActive = req.IsActive,
                CreatedAt = DateTimeOffset.UtcNow
            };

            await repo.UpsertRuleAsync(rule, ct);

            return Results.Ok(new AlertRuleDto
            {
                RuleId = rule.RuleId,
                Symbol = rule.Symbol,
                Condition = rule.Condition,
                Threshold = rule.Threshold,
                CooldownSeconds = rule.CooldownSeconds,
                Severity = rule.Severity,
                IsActive = rule.IsActive,
                CreatedAt = rule.CreatedAt
            });
        })
        .WithName("UpsertAlertRule");

        group.MapDelete("/alerts/rules/{ruleId}", async (string ruleId, IAlertRepository repo, CancellationToken ct) =>
        {
            if (string.IsNullOrWhiteSpace(ruleId)) return Results.BadRequest(new { error = "ruleId is required" });
            await repo.DeleteRuleAsync(ruleId.Trim(), ct);
            return Results.NoContent();
        })
        .WithName("DeleteAlertRule");

        group.MapGet("/alerts/events", async (HttpContext httpContext, IAlertRepository repo, CancellationToken ct) =>
        {
            var symbol = httpContext.Request.Query["symbol"].ToString();
            symbol = string.IsNullOrWhiteSpace(symbol) ? null : NormalizeSymbol(symbol);
            var limit = ParseInt(httpContext.Request.Query["limit"], 100);
            var events = await repo.GetEventsAsync(symbol, limit, ct);
            var dtos = events.Select(e => new AlertEventDto
            {
                Id = e.Id,
                RuleId = e.RuleId,
                Symbol = e.Symbol,
                Condition = e.Condition,
                Threshold = e.Threshold,
                TriggerPrice = e.TriggerPrice,
                Severity = e.Severity,
                TriggeredAt = e.TriggeredAt
            });
            return Results.Ok(dtos);
        })
        .WithName("GetAlertEvents");

        // Temporary endpoint to validate event wiring end-to-end before alert rules exist.
        group.MapPost("/alerts/test", async (
            TestAlertRequest req,
            RabbitMqPublisher publisher,
            CancellationToken ct) =>
        {
            var ruleId = (req.RuleId ?? string.Empty).Trim();
            var symbol = NormalizeSymbol(req.Symbol);
            if (string.IsNullOrWhiteSpace(ruleId)) return Results.BadRequest(new { error = "ruleId is required" });
            if (string.IsNullOrWhiteSpace(symbol)) return Results.BadRequest(new { error = "symbol is required" });

            var evt = new MarketAlertTriggeredEvent
            {
                RuleId = ruleId,
                Symbol = symbol,
                Condition = string.IsNullOrWhiteSpace(req.Condition) ? "price_gt" : req.Condition.Trim(),
                TriggerPrice = req.TriggerPrice,
                TriggeredAt = DateTimeOffset.UtcNow,
                Severity = string.IsNullOrWhiteSpace(req.Severity) ? "medium" : req.Severity.Trim()
            };

            await publisher.PublishAsync($"market.alert.triggered.{ruleId}", evt, ct);
            return Results.Ok(evt);
        })
        .WithName("TestAlertEvent");

        return routes;
    }

    private static QuoteDto ToQuoteDto(NormalizedQuote q) => new()
    {
        Symbol = q.Symbol,
        Currency = q.Currency,
        LastPrice = q.LastPrice,
        Bid = q.Bid,
        Ask = q.Ask,
        Volume = q.Volume,
        TsUtc = q.TsUtc,
        ProviderTsUtc = q.ProviderTsUtc,
        Provider = q.Provider,
        Sequence = q.Sequence
    };

    private static string NormalizeSymbol(string symbol) =>
        (symbol ?? string.Empty).Trim().ToUpperInvariant();

    private static DateTimeOffset? ParseDateTimeOffset(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return null;
        return DateTimeOffset.TryParse(raw, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var dto)
            ? dto.ToUniversalTime()
            : null;
    }

    private static int ParseInt(string? raw, int defaultValue)
    {
        if (string.IsNullOrWhiteSpace(raw)) return defaultValue;
        return int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out var i) ? i : defaultValue;
    }
}

