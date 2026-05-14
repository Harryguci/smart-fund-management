using System.Globalization;
using System.Net.Http.Json;
using MarketDataService.Api.Contracts;
using MarketDataService.Api.Infrastructure;
using MarketDataService.Api.Services;
using Microsoft.Extensions.Options;

namespace MarketDataService.Api;

public static class EodDataEndpoints
{
    public static IEndpointRouteBuilder MapEodDataEndpoints(this IEndpointRouteBuilder routes)
    {
        var group = routes.MapGroup("/api/v1/eod")
            .WithTags("EodData")
            .RequireAuthorization();

        var getBars = group.MapGet("/bars/{symbol}", async (
            string symbol,
            HttpContext httpContext,
            IEodBarRepository repo,
            IOptionsMonitor<EodDataOptions> eodOpt,
            ILoggerFactory loggerFactory,
            CancellationToken ct) =>
        {
            var logger = loggerFactory.CreateLogger("EodDataEndpoints");
            var normalized = (symbol ?? "").Trim().ToUpperInvariant();
            if (string.IsNullOrEmpty(normalized))
            {
                return Results.BadRequest(new { error = "symbol is required" });
            }

            var exchange = httpContext.Request.Query["exchange"].ToString();
            exchange = string.IsNullOrWhiteSpace(exchange) ? null : exchange.Trim().ToUpperInvariant();

            var from = ParseDateOnly(httpContext.Request.Query["from"]);
            var to = ParseDateOnly(httpContext.Request.Query["to"]);
            var opts = eodOpt.CurrentValue;
            var limit = ParseInt(httpContext.Request.Query["limit"], opts.MaxReadRows);
            limit = Math.Clamp(limit, 1, 100_000);

            var rows = await repo.GetBarsAsync(normalized, exchange, from, to, limit, ct);
            if (rows.Count == 0)
            {
                try
                {
                    var sync = httpContext.RequestServices.GetRequiredService<IEodHistoricalSyncService>();
                    logger.LogInformation("No data for {Symbol} in DB, triggering auto-sync.", normalized);
                    await sync.SyncSymbolAsync(normalized, 1, ct);
                    
                    // Re-fetch from DB after sync
                    rows = await repo.GetBarsAsync(normalized, exchange, from, to, limit, ct);
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "Error in EodData auto-sync for {Symbol}", normalized);
                    // Continue with empty rows if sync fails
                }
            }

            var ascending = rows.OrderBy(r => r.BarDate).ToList();

            var bars = ascending.Select(r => new EodBarPointDto
            {
                BarDate = r.BarDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                Open = r.Open,
                High = r.High,
                Low = r.Low,
                Close = r.Close,
                Volume = r.Volume,
                Currency = r.Currency,
                Provider = r.Provider,
                SourceTsUtc = r.SourceTsUtc
            }).ToList();

            return Results.Ok(new EodBarsResponseDto
            {
                Symbol = normalized,
                Exchange = exchange,
                Bars = bars
            });
        })
        .WithName("GetEodBars");

        var syncAll = group.MapPost("/sync", async (
            IEodHistoricalSyncService sync,
            CancellationToken ct) =>
        {
            var result = await sync.SyncAllAsync(ct);
            if (result.SymbolCount == 0 && result.BarsUpserted == 0 && result.Message is not null)
            {
                return Results.BadRequest(new EodSyncResponseDto
                {
                    SymbolCount = 0,
                    BarsUpserted = 0,
                    Message = result.Message
                });
            }

            return Results.Ok(new EodSyncResponseDto
            {
                SymbolCount = result.SymbolCount,
                BarsUpserted = result.BarsUpserted,
                Message = result.Message
            });
        })
        .WithName("SyncEodBars");

        var syncSymbol = group.MapPost("/sync/{symbol}", async (
            string symbol,
            HttpContext httpContext,
            IEodHistoricalSyncService sync,
            CancellationToken ct) =>
        {
            var yearsRaw = httpContext.Request.Query["years"].ToString();
            if (!int.TryParse(yearsRaw, out var years))
            {
                years = 1;
            }

            var result = await sync.SyncSymbolAsync(symbol, years, ct);
            if (result.BarsUpserted == 0 && result.Message is not null)
            {
                return Results.BadRequest(new EodSyncResponseDto
                {
                    SymbolCount = 0,
                    BarsUpserted = 0,
                    Message = result.Message
                });
            }

            return Results.Ok(new EodSyncResponseDto
            {
                SymbolCount = 1,
                BarsUpserted = result.BarsUpserted,
                Message = result.Message
            });
        })
        .WithName("SyncSymbolEodBars");

        // Allow anonymous access to sync triggers and bars in development for easier testing/automation
        var env = routes.ServiceProvider.GetService<IWebHostEnvironment>();
        if (env?.IsDevelopment() == true)
        {
            getBars.AllowAnonymous();
            syncAll.AllowAnonymous();
            syncSymbol.AllowAnonymous();
        }

        return routes;
    }

    private static DateTime? ParseDateOnly(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return null;
        return DateOnly.TryParse(raw, CultureInfo.InvariantCulture, DateTimeStyles.None, out var d)
            ? d.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc).Date
            : null;
    }

    private static int ParseInt(string? raw, int defaultValue)
    {
        if (string.IsNullOrWhiteSpace(raw)) return defaultValue;
        return int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out var i) ? i : defaultValue;
    }
}
