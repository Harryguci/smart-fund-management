using System;
using System.Threading.Tasks;
using AccountingService.Application.Contracts.Accounting;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace AccountingService.Application.Accounting
{
    public class MarketDataServicePriceProvider : IMarketPriceProvider
    {
        private readonly IDistributedCache _cache;
        private readonly ILogger<MarketDataServicePriceProvider> _logger;
        private readonly string _connectionString;
        private readonly TimeSpan _cacheTtl = TimeSpan.FromMinutes(5);

        public MarketDataServicePriceProvider(
            IDistributedCache cache,
            ILogger<MarketDataServicePriceProvider> logger,
            IConfiguration configuration)
        {
            _cache = cache;
            _logger = logger;
            // Use the same PostgreSQL host as AccountingService, but target the market_data DB
            var accountingCs = configuration.GetConnectionString("AccountingService")
                ?? throw new InvalidOperationException("Missing connection string: AccountingService");
            _connectionString = BuildMarketDataConnectionString(accountingCs, configuration);
        }

        private static string BuildMarketDataConnectionString(string accountingCs, IConfiguration config)
        {
            // Option 1: explicit MarketData connection string
            var explicitCs = config.GetConnectionString("MarketData");
            if (!string.IsNullOrWhiteSpace(explicitCs))
                return explicitCs;

            // Option 2: derive from AccountingService connection string, swap Database
            var builder = new NpgsqlConnectionStringBuilder(accountingCs);
            builder.Database = "sfms_market_data";
            return builder.ConnectionString;
        }

        public async Task<decimal?> GetPriceAsync(string symbol, DateTime effectiveDate)
        {
            var normalized = (symbol ?? string.Empty).Trim().ToUpperInvariant();
            if (string.IsNullOrEmpty(normalized))
            {
                _logger.LogWarning("GetPriceAsync called with empty symbol");
                return null;
            }

            // 1. Check Redis cache
            var cacheKey = $"market:price:{normalized}:{effectiveDate:yyyyMMdd}";
            try
            {
                var cached = await _cache.GetStringAsync(cacheKey);
                if (cached != null && decimal.TryParse(cached, out var cachedPrice))
                {
                    _logger.LogDebug("Cache hit for {Symbol} on {Date}: {Price}", normalized, effectiveDate, cachedPrice);
                    return cachedPrice;
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Redis cache read failed for {Symbol}, falling through to DB", normalized);
            }

            // 2. Check price overrides (manual appraisals for illiquid assets)
            try
            {
                await using var conn = new NpgsqlConnection(_connectionString);
                await conn.OpenAsync();

                // 2a. Check market_data.price_overrides first (RealEstate, Other, etc.)
                await using var overrideCmd = new NpgsqlCommand(
                    @"
SELECT override_price
FROM market_data.price_overrides
WHERE symbol = @symbol",
                    conn);
                overrideCmd.Parameters.AddWithValue("symbol", normalized);
                var overrideResult = await overrideCmd.ExecuteScalarAsync();
                if (overrideResult != null && overrideResult is not DBNull)
                {
                    var overridePrice = Convert.ToDecimal(overrideResult);
                    _logger.LogInformation(
                        "Got override price for {Symbol} = {Price} (from market_data.price_overrides)",
                        normalized,
                        overridePrice);
                    return overridePrice;
                }

                // 2b. Fallback to market_data.market_quotes (live market prices)
                await using var cmd = new NpgsqlCommand(
                    @"
SELECT last_price
FROM market_data.market_quotes
WHERE symbol = @symbol
  AND last_price > 0
ORDER BY ts_utc DESC
LIMIT 1",
                    conn);
                cmd.Parameters.AddWithValue("symbol", normalized);

                var result = await cmd.ExecuteScalarAsync();
                if (result == null || result is DBNull)
                {
                    _logger.LogInformation("No quote found in market_data for {Symbol}", normalized);
                    return null;
                }

                var price = Convert.ToDecimal(result);

                // 3. Cache in Redis
                try
                {
                    await _cache.SetStringAsync(
                        cacheKey,
                        price.ToString("F6"),
                        new DistributedCacheEntryOptions
                        {
                            AbsoluteExpirationRelativeToNow = _cacheTtl
                        });
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Failed to cache price for {Symbol}", normalized);
                }

                _logger.LogInformation(
                    "Got price for {Symbol} = {Price} (from market_data.market_quotes)",
                    normalized,
                    price);

                return price;
            }
            catch (PostgresException ex)
            {
                _logger.LogError(
                    ex,
                    "Database error querying market_data.market_quotes for {Symbol} (SqlState: {SqlState})",
                    normalized,
                    ex.SqlState);
                return null;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error fetching price for {Symbol}", normalized);
                return null;
            }
        }
    }
}
