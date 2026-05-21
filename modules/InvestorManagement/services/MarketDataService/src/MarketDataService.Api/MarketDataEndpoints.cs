using System.Globalization;
using System.Security.Claims;
using MarketDataService.Api.Auth;
using MarketDataService.Api.Contracts;
using MarketDataService.Api.Infrastructure;
using MarketDataService.Api.Providers;
using MarketDataService.Api.Services;
using Npgsql;
using Dapper;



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
            QuoteEnrichmentService enrichment,
            IQuoteCache cache,
            IQuoteRepository repo,
            IPriceOverrideRepository overrides,
            IStockQuoteProvider provider,
            CancellationToken ct) =>
        {
            var normalized = NormalizeSymbol(symbol);
            if (string.IsNullOrWhiteSpace(normalized)) return Results.BadRequest(new { error = "symbol is required" });

            var list = await enrichment.BuildEnrichedQuotesAsync([normalized], cache, repo, overrides, provider, ct);
            return list.Count == 0 ? Results.NotFound() : Results.Ok(list[0]);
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
            QuoteEnrichmentService enrichment,
            IQuoteCache cache,
            IQuoteRepository repo,
            IPriceOverrideRepository overrides,
            IStockQuoteProvider provider,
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

            var results = await enrichment.BuildEnrichedQuotesAsync(symbols, cache, repo, overrides, provider, ct);
            return Results.Ok(results);
        })
        .WithName("GetLatestQuotesBatch");

        group.MapGet("/benchmarks", (IConfiguration config) =>
        {
            var opts = config.GetSection("MarketData").Get<MarketDataOptions>() ?? new MarketDataOptions();
            var list = opts.Benchmarks
                .Select(b => new BenchmarkConfigDto
                {
                    Key = (b.Key ?? string.Empty).Trim(),
                    Symbol = NormalizeSymbol(b.Symbol),
                    DisplayName = string.IsNullOrWhiteSpace(b.DisplayName) ? b.Symbol.Trim() : b.DisplayName.Trim()
                })
                .Where(b => !string.IsNullOrWhiteSpace(b.Symbol))
                .ToList();
            return Results.Ok(list);
        })
        .WithName("GetBenchmarks");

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
                    ProviderTsUtc = q.ProviderTsUtc,
                    Sequence = q.Sequence,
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
                ProviderName = s.ProviderName,
                CreatedAt = s.CreatedAt
            });
            return Results.Ok(dtos);
        })
        .WithName("GetSymbols");

        // Internal discovery endpoint for other microservices (PredictiveAnalytics, etc.)
        // Does not require user authorization.
        var internalGroup = routes.MapGroup("/api/internal/v1")
            .WithTags("MarketDataInternal");

        internalGroup.MapGet("/quotes/{symbol}", async (
            string symbol,
            QuoteEnrichmentService enrichment,
            IQuoteCache cache,
            IQuoteRepository repo,
            IPriceOverrideRepository overrides,
            IStockQuoteProvider provider,
            CancellationToken ct) =>
        {
            var normalized = NormalizeSymbol(symbol);
            if (string.IsNullOrWhiteSpace(normalized)) return Results.BadRequest(new { error = "symbol is required" });

            var list = await enrichment.BuildEnrichedQuotesAsync([normalized], cache, repo, overrides, provider, ct);
            return list.Count == 0 ? Results.NotFound() : Results.Ok(list[0]);
        })
        .WithName("InternalGetLatestQuote");

        internalGroup.MapGet("/quotes", async (
            HttpContext httpContext,
            QuoteEnrichmentService enrichment,
            IQuoteCache cache,
            IQuoteRepository repo,
            IPriceOverrideRepository overrides,
            IStockQuoteProvider provider,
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

            var results = await enrichment.BuildEnrichedQuotesAsync(symbols, cache, repo, overrides, provider, ct);
            return Results.Ok(results);
        })
        .WithName("InternalGetLatestQuotesBatch");

        internalGroup.MapGet("/history/{symbol}", async (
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
                    ProviderTsUtc = q.ProviderTsUtc,
                    Sequence = q.Sequence,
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
        .WithName("InternalGetQuoteHistory");

        internalGroup.MapGet("/symbols", async (ISymbolRepository repo, CancellationToken ct) =>
        {
            var rows = await repo.GetAllSymbolsAsync(ct);
            return Results.Ok(rows.Select(s => new { s.Symbol, s.IsActive }));
        })
        .WithName("InternalGetSymbols");

        // Anonymous read-only endpoints for the public landing page.
        var publicGroup = routes.MapGroup("/api/v1/public")
            .WithTags("MarketDataPublic");

        publicGroup.MapGet("/quotes/{symbol}", async (
            string symbol,
            QuoteEnrichmentService enrichment,
            IQuoteCache cache,
            IQuoteRepository repo,
            IPriceOverrideRepository overrides,
            IStockQuoteProvider provider,
            CancellationToken ct) =>
        {
            var normalized = NormalizeSymbol(symbol);
            if (string.IsNullOrWhiteSpace(normalized)) return Results.BadRequest(new { error = "symbol is required" });

            var list = await enrichment.BuildEnrichedQuotesAsync([normalized], cache, repo, overrides, provider, ct);
            return list.Count == 0 ? Results.NotFound() : Results.Ok(list[0]);
        })
        .WithName("PublicGetLatestQuote");

        publicGroup.MapGet("/quotes", async (
            HttpContext httpContext,
            QuoteEnrichmentService enrichment,
            IQuoteCache cache,
            IQuoteRepository repo,
            IPriceOverrideRepository overrides,
            IStockQuoteProvider provider,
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

            var results = await enrichment.BuildEnrichedQuotesAsync(symbols, cache, repo, overrides, provider, ct);
            return Results.Ok(results);
        })
        .WithName("PublicGetLatestQuotesBatch");

        publicGroup.MapGet("/benchmarks", (IConfiguration config) =>
        {
            var opts = config.GetSection("MarketData").Get<MarketDataOptions>() ?? new MarketDataOptions();
            var list = opts.Benchmarks
                .Select(b => new BenchmarkConfigDto
                {
                    Key = (b.Key ?? string.Empty).Trim(),
                    Symbol = NormalizeSymbol(b.Symbol),
                    DisplayName = string.IsNullOrWhiteSpace(b.DisplayName) ? b.Symbol.Trim() : b.DisplayName.Trim()
                })
                .Where(b => !string.IsNullOrWhiteSpace(b.Symbol))
                .ToList();
            return Results.Ok(list);
        })
        .WithName("PublicGetBenchmarks");

        publicGroup.MapGet("/history/{symbol}", async (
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
                    ProviderTsUtc = q.ProviderTsUtc,
                    Sequence = q.Sequence,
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
        .WithName("PublicGetQuoteHistory");

        group.MapPost("/symbols", async (UpsertSymbolRequest req, ISymbolRepository repo, CancellationToken ct) =>
        {
            var symbol = NormalizeSymbol(req.Symbol);
            if (string.IsNullOrWhiteSpace(symbol)) return Results.BadRequest(new { error = "symbol is required" });

            var tier = string.IsNullOrWhiteSpace(req.PollingTier) ? "default" : req.PollingTier.Trim();
            var providerName = MarketSymbolRouting.ResolvePrimaryProvider(symbol, req.ProviderName);
            await repo.UpsertSymbolAsync(symbol, req.IsActive, tier, providerName, ct);
            return Results.Ok(new { symbol, isActive = req.IsActive, pollingTier = tier, providerName });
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

        // Scheduler Settings Endpoints
        group.MapGet("/scheduler/settings", async (ISchedulerRepository repo, CancellationToken ct) =>
        {
            var settings = await repo.GetSettingsAsync(ct);
            return Results.Ok(new SchedulerSettingsDto
            {
                PollingIntervalSeconds = settings.PollingIntervalSeconds,
                StartTimeUtc = settings.StartTimeUtc.ToString(@"hh\:mm\:ss"),
                EndTimeUtc = settings.EndTimeUtc.ToString(@"hh\:mm\:ss"),
                IgnoredDates = settings.IgnoredDates ?? Array.Empty<DateTime>(),
                IgnoredDaysOfWeek = settings.IgnoredDaysOfWeek ?? Array.Empty<int>(),
                UpdatedAt = settings.UpdatedAt
            });
        })
        .WithName("GetSchedulerSettings");

        group.MapPost("/scheduler/settings", async (UpdateSchedulerSettingsRequest req, ISchedulerRepository repo, CancellationToken ct) =>
        {
            var settings = await repo.GetSettingsAsync(ct);

            if (req.PollingIntervalSeconds.HasValue)
                settings.PollingIntervalSeconds = Math.Clamp(req.PollingIntervalSeconds.Value, 1, 3600);

            if (!string.IsNullOrWhiteSpace(req.StartTimeUtc) && TimeOnly.TryParse(req.StartTimeUtc, out var start))
                settings.StartTimeUtc = start;

            if (!string.IsNullOrWhiteSpace(req.EndTimeUtc) && TimeOnly.TryParse(req.EndTimeUtc, out var end))
                settings.EndTimeUtc = end;


            if (req.IgnoredDates != null)
                settings.IgnoredDates = req.IgnoredDates;

            if (req.IgnoredDaysOfWeek != null)
                settings.IgnoredDaysOfWeek = req.IgnoredDaysOfWeek.Select(d => Math.Clamp(d, 0, 6)).Distinct().ToArray();

            await repo.UpdateSettingsAsync(settings, ct);

            return Results.Ok(new SchedulerSettingsDto
            {
                PollingIntervalSeconds = settings.PollingIntervalSeconds,
                StartTimeUtc = settings.StartTimeUtc.ToString(@"hh\:mm\:ss"),
                EndTimeUtc = settings.EndTimeUtc.ToString(@"hh\:mm\:ss"),
                IgnoredDates = settings.IgnoredDates ?? Array.Empty<DateTime>(),
                IgnoredDaysOfWeek = settings.IgnoredDaysOfWeek ?? Array.Empty<int>(),
                UpdatedAt = settings.UpdatedAt
            });
        })
        .WithName("UpdateSchedulerSettings");

        group.MapPost("/scheduler/trigger", async (MarketDataPollingService service, CancellationToken ct) =>
        {
            await service.PollOnceAsync(ct);
            return Results.Ok(new { message = "Sync triggered successfully" });
        })
        .WithName("TriggerSync");

        group.MapGet("/debug/count", async (Func<NpgsqlConnection> connectionFactory) =>
        {
            await using var conn = connectionFactory();
            var count = await conn.ExecuteScalarAsync<long>("SELECT count(*) FROM market_data.market_quotes");
            return Results.Ok(new { totalQuotes = count });
        }).ExcludeFromDescription();




        group.MapPost("/overrides", async (
            UpsertPriceOverrideRequest req,
            HttpContext httpContext,
            IQuoteRepository repo,
            IPriceOverrideRepository overrides,
            RabbitMqPublisher publisher,
            IConfiguration config,
            CancellationToken ct) =>
        {
            // Flexible check: Allow if user has specific permission OR belongs to core admin roles
            if (!PermissionClaims.UserHasPermission(httpContext.User, "SmartFund.Portfolio.Market.PriceOverride") &&
                !PermissionClaims.UserHasPermission(httpContext.User, "SmartFund.Portfolio.Accounting") &&
                !httpContext.User.IsInRole("FinanceSpecialist") &&
                !httpContext.User.IsInRole("Admin"))
            {
                return Results.Forbid();
            }

            var symbol = NormalizeSymbol(req.Symbol);
            if (string.IsNullOrWhiteSpace(symbol)) return Results.BadRequest(new { error = "symbol is required" });

            var opts = config.GetSection("MarketData").Get<MarketDataOptions>() ?? new MarketDataOptions();
            var refQuote = await repo.GetLatestQuoteAsync(symbol, ct);

            if (refQuote is not null)
            {
                var maxPct = opts.PriceOverride.MaxDeviationPercent;
                if (maxPct > 0 && refQuote.LastPrice > 0)
                {
                    var dev = Math.Abs(req.OverridePrice - refQuote.LastPrice) / refQuote.LastPrice;
                    if (dev > maxPct)
                    {
                        return Results.BadRequest(new
                        {
                            error = $"Override exceeds maximum deviation of {maxPct:P2} from latest stored quote.",
                            referencePrice = refQuote.LastPrice,
                            requested = req.OverridePrice
                        });
                    }
                }
            }

            var sub = httpContext.User.FindFirstValue(ClaimTypes.NameIdentifier)
                      ?? httpContext.User.FindFirstValue("sub");

            await overrides.UpsertAsync(symbol, req.OverridePrice, req.Reason, sub, ct);

            var evt = new MarketPriceOverrideAppliedEvent
            {
                Symbol = symbol,
                OverridePrice = req.OverridePrice,
                ReferencePrice = refQuote?.LastPrice ?? 0,
                Reason = req.Reason,
                UserSub = sub,
                AtUtc = DateTimeOffset.UtcNow
            };
            await publisher.PublishAsync($"market.price.override.{symbol}", evt, ct);

            var row = await overrides.GetRowAsync(symbol, ct);
            return Results.Ok(new PriceOverrideDto
            {
                Symbol = symbol,
                OverridePrice = row?.OverridePrice ?? req.OverridePrice,
                Reason = row?.Reason,
                UpdatedAtUtc = row?.UpdatedAtUtc ?? DateTimeOffset.UtcNow
            });
        })
        .WithName("UpsertPriceOverride");

        group.MapDelete("/overrides/{symbol}", async (
            string symbol,
            HttpContext httpContext,
            IPriceOverrideRepository overrides,
            RabbitMqPublisher publisher,
            CancellationToken ct) =>
        {
            if (!PermissionClaims.UserHasPermission(httpContext.User, "SmartFund.Portfolio.Market.PriceOverride") &&
                !PermissionClaims.UserHasPermission(httpContext.User, "SmartFund.Portfolio.Accounting"))
            {
                return Results.Forbid();
            }

            var normalized = NormalizeSymbol(symbol);
            if (string.IsNullOrWhiteSpace(normalized)) return Results.BadRequest(new { error = "symbol is required" });

            var existing = await overrides.GetRowAsync(normalized, ct);
            if (existing is null)
            {
                return Results.NoContent();
            }

            await overrides.DeleteAsync(normalized, ct);

            var sub = httpContext.User.FindFirstValue(ClaimTypes.NameIdentifier)
                      ?? httpContext.User.FindFirstValue("sub");
            var removed = new MarketPriceOverrideRemovedEvent
            {
                Symbol = normalized,
                UserSub = sub,
                AtUtc = DateTimeOffset.UtcNow
            };
            await publisher.PublishAsync($"market.price.override.removed.{normalized}", removed, ct);

            return Results.NoContent();
        })
        .WithName("DeletePriceOverride");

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
