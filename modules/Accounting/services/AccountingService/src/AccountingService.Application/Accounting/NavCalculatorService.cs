using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Volo.Abp.Application.Services;
using Volo.Abp.Uow;
using Volo.Abp;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Npgsql;
using AccountingService.Domain.Accounting;
using AccountingService.Accounting;
using AccountingService.Application.Contracts.Accounting;
using AccountingService.Application.Integration;

namespace AccountingService.Application.Accounting
{
    [RemoteService(IsEnabled = false)]
    public class NavCalculatorService : ApplicationService, INavCalculatorService
    {
        private readonly IMarketPriceProvider _priceProvider;
        private readonly ILogger<NavCalculatorService> _logger;
        private readonly string _connectionString;
        private readonly GatewayDistributedDataClient _gatewayDataClient;
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly bool _requireDistributedData;
        private readonly INavCalculationNotificationPublisher _navNotificationPublisher;

        public NavCalculatorService(
            IMarketPriceProvider priceProvider,
            ILogger<NavCalculatorService> logger,
            IConfiguration configuration,
            GatewayDistributedDataClient gatewayDataClient,
            IHttpContextAccessor httpContextAccessor,
            INavCalculationNotificationPublisher navNotificationPublisher)
        {
            _priceProvider = priceProvider;
            _logger = logger;
            _connectionString = configuration.GetConnectionString("AccountingService")
                ?? throw new InvalidOperationException("Missing connection string: AccountingService");
            _gatewayDataClient = gatewayDataClient;
            _httpContextAccessor = httpContextAccessor;
            _requireDistributedData = configuration.GetValue<bool?>("DistributedData:Required") ?? true;
            _navNotificationPublisher = navNotificationPublisher;
        }

        [UnitOfWork]
        public async Task<NavCalculationDto> CalculateNavAsync(DateTime tradingDate, Guid? fundId, string? fundCode)
        {
            fundCode = fundCode?.Trim();
            var cancellationToken = _httpContextAccessor.HttpContext?.RequestAborted ?? CancellationToken.None;
            var useDistributedSources = _gatewayDataClient.IsConfigured;

            if (!useDistributedSources && _requireDistributedData)
            {
                throw new UserFriendlyException(
                    "DistributedData:GatewayBaseUrl is not configured in AccountingService. Refusing local database fallback for NAV calculation.");
            }

            if (useDistributedSources)
            {
                if (string.IsNullOrWhiteSpace(fundCode))
                {
                    throw new UserFriendlyException("FundCode is required when distributed data mode is enabled.");
                }

                var remoteSnapshot = await TryLoadFromGatewaySummaryAsync(fundCode);
                if (remoteSnapshot == null)
                {
                    throw new UserFriendlyException($"Fund not found from distributed API source: {fundCode}");
                }

                return await CalculateNavFromDistributedSourcesAsync(
                    tradingDate,
                    remoteSnapshot.Value.Fund,
                    remoteSnapshot.Value.Nav ?? 0m,
                    remoteSnapshot.Value.Aum ?? 0m,
                    cancellationToken);
            }

            var (fund, _, summaryNav, summaryAum) = await ResolveFundViaNpgsqlAsync(fundId, fundCode);

            var resolvedFundId = fund.Id;

            await using (var calcConn = new NpgsqlConnection(_connectionString))
            {
                await calcConn.OpenAsync();
                var holdingRows = await LoadHoldingRowsAsync(calcConn, resolvedFundId, tradingDate);

                decimal totalAssets = 0;
                foreach (var holding in holdingRows)
                {
                    if (string.Equals(holding.SecurityType, "Cash", StringComparison.OrdinalIgnoreCase))
                    {
                        totalAssets += holding.Quantity;
                    }
                    else
                    {
                        var price = holding.UnitPrice;
                        if (!price.HasValue)
                        {
                            price = await _priceProvider.GetPriceAsync(holding.SecuritySymbol, tradingDate);
                        }

                        if (!price.HasValue)
                        {
                            _logger.LogWarning(
                                "Missing market price for symbol {Symbol} on {Date}",
                                holding.SecuritySymbol,
                                tradingDate);
                            throw new UserFriendlyException(
                                $"Missing market price for symbol {holding.SecuritySymbol} on {tradingDate:yyyy-MM-dd}");
                        }

                        totalAssets += holding.Quantity * price.Value;
                    }
                }

                var totalLiabilities = await LoadLiabilitySumAsync(calcConn, resolvedFundId, tradingDate);

                // Determine outstanding shares — prefer live certificate positions over static seed data.
                // Priority: 1) certificate_positions sum  2) FundShareClasses.outstanding_shares  3) estimate from summary
                long outstandingShares = 0;
                decimal navPerShare = 0m;

                var certTotalUnits = useDistributedSources && !string.IsNullOrWhiteSpace(fund.Code)
                    ? await _gatewayDataClient.GetOutstandingSharesAsync(fund.Code, cancellationToken)
                    : fundCode != null
                        ? await LoadCertificateTotalUnitsAsync(calcConn, fundCode)
                        : (long?)null;

                ShareClassRow? shareClass = null;
                if (!useDistributedSources && !string.IsNullOrEmpty(fundCode))
                    shareClass = await LoadShareClassRowByCodeAsync(calcConn, fundCode, tradingDate);
                if (!useDistributedSources)
                    shareClass ??= await LoadShareClassRowByIdAsync(calcConn, resolvedFundId, tradingDate);

                if (certTotalUnits.HasValue && certTotalUnits.Value > 0)
                {
                    outstandingShares = certTotalUnits.Value;
                    _logger.LogInformation(
                        "Using live certificate position total ({Shares} units) for fund '{FundCode}' on {Date}.",
                        outstandingShares, fundCode ?? "(unknown)", tradingDate.ToString("yyyy-MM-dd"));
                }
                else if (!useDistributedSources && shareClass != null && shareClass.OutstandingShares > 0)
                {
                    outstandingShares = shareClass.OutstandingShares;
                    _logger.LogInformation(
                        "No certificate positions; using FundShareClasses.OutstandingShares={Shares} for '{FundCode}'.",
                        outstandingShares, fundCode ?? "(unknown)");
                }
                else if (!useDistributedSources && shareClass != null && shareClass.OutstandingShares == 0)
                {
                    // Zero shares issued — use InitialNav as fallback price
                    outstandingShares = 0;
                    navPerShare = shareClass.InitialNav;
                    _logger.LogInformation(
                        "Fund '{FundCode}' has zero outstanding shares on {Date}. " +
                        "Using InitialNav={InitialNav} as navPerShare.",
                        fundCode ?? "(unknown)", tradingDate.ToString("yyyy-MM-dd"), shareClass.InitialNav);
                }
                else // no certificate positions, no FundShareClass
                {
                    if (useDistributedSources)
                    {
                        throw new UserFriendlyException(
                            $"No remote certificate outstanding shares were found for fund {fund.Code}. NAV calculation was not created.");
                    }

                    if (summaryNav.HasValue && summaryNav.Value > 0)
                    {
                        if (totalAssets == 0m)
                            totalAssets = summaryAum ?? summaryNav.Value;

                        if (summaryAum.HasValue && summaryAum.Value > 0 && summaryNav.Value > 0)
                            outstandingShares = Math.Max(1, (long)(summaryAum.Value / summaryNav.Value));
                        else
                            outstandingShares = 1;

                        _logger.LogWarning(
                            "No certificate positions or FundShareClass for '{FundCode}' on {Date}. " +
                            "Estimated shares={Shares} from summary (aum={Aum}, nav={Nav}).",
                            fundCode ?? "(unknown)", tradingDate.ToString("yyyy-MM-dd"),
                            outstandingShares, summaryAum, summaryNav);
                    }
                    else
                    {
                        throw new UserFriendlyException(
                            "No active share class found for the fund on the given date, and no NAV in fund summary.");
                    }
                }

                // Compute navPerShare unless already set (zero-shares InitialNav case)
                if (outstandingShares > 0)
                    navPerShare = (totalAssets - totalLiabilities) / outstandingShares;

                // Avoid GuidGenerator: LazyServiceProvider may be null in some hosts.
                var navCalculation = new NavCalculation(
                    Guid.NewGuid(),
                    resolvedFundId,
                    tradingDate)
                {
                    Status = "Completed",
                    TotalAssets = totalAssets,
                    TotalLiabilities = totalLiabilities,
                    OutstandingShares = outstandingShares,
                    NavPerShare = navPerShare,
                    CalculatedAt = DateTime.UtcNow,
                    DetailsJson = JsonSerializer.Serialize(new { fundCode = fund.Code })
                };

                await TryInsertNavCalculationAsync(calcConn, navCalculation, fund.Code);

                var result = new NavCalculationDto
                {
                    Id = navCalculation.Id,
                    FundId = navCalculation.FundId,
                    FundCode = fund.Code,
                    CalculationDate = navCalculation.CalculationDate,
                    Status = navCalculation.Status,
                    TotalAssets = navCalculation.TotalAssets,
                    TotalLiabilities = navCalculation.TotalLiabilities,
                    OutstandingShares = navCalculation.OutstandingShares,
                    NavPerShare = navCalculation.NavPerShare,
                    CalculatedAt = navCalculation.CalculatedAt,
                    DetailsJson = navCalculation.DetailsJson ?? string.Empty
                };

                await PublishNavCalculatedNotificationAsync(result, cancellationToken);
                return result;
            }
        }

        private async Task<NavCalculationDto> CalculateNavFromDistributedSourcesAsync(
            DateTime tradingDate,
            Fund fund,
            decimal summaryNav,
            decimal summaryAum,
            CancellationToken cancellationToken)
        {
            var holdingRows = await LoadDistributedHoldingRowsAsync(fund.Code, cancellationToken);
            if (holdingRows.Count == 0)
            {
                throw new UserFriendlyException(
                    $"Distributed trading positions for fund {fund.Code} were not found. NAV calculation was not created.");
            }

            decimal totalAssets = 0m;
            foreach (var holding in holdingRows)
            {
                if (string.Equals(holding.SecurityType, "Cash", StringComparison.OrdinalIgnoreCase))
                {
                    totalAssets += holding.Quantity;
                    continue;
                }

                if (!holding.UnitPrice.HasValue)
                {
                    throw new UserFriendlyException(
                        $"Missing remote market price for symbol {holding.SecuritySymbol}.");
                }

                totalAssets += holding.Quantity * holding.UnitPrice.Value;
            }

            await using var calcConn = new NpgsqlConnection(_connectionString);
            await calcConn.OpenAsync(cancellationToken);

            var totalLiabilities = await LoadLiabilitySumAsync(calcConn, fund.Id, tradingDate);
            var remoteCertificateShares = await _gatewayDataClient.GetOutstandingSharesAsync(fund.Code, cancellationToken);
            long? derivedShares = null;
            if (summaryNav > 0m && summaryAum > 0m)
            {
                derivedShares = Math.Max(1L, decimal.ToInt64(decimal.Round(summaryAum / summaryNav, 0, MidpointRounding.AwayFromZero)));
            }

            long outstandingShares;
            if (remoteCertificateShares.HasValue && remoteCertificateShares.Value > 0)
            {
                outstandingShares = remoteCertificateShares.Value;
                if (derivedShares.HasValue && derivedShares.Value != outstandingShares)
                {
                    _logger.LogWarning(
                        "Distributed trading certificate balances for fund {FundCode} returned {RemoteShares}, while summary AUM/NAV implies {DerivedShares}. Using remote certificate balances as the authoritative share count.",
                        fund.Code,
                        remoteCertificateShares.Value,
                        derivedShares.Value);
                }
            }
            else if (derivedShares.HasValue)
            {
                outstandingShares = derivedShares.Value;
                _logger.LogWarning(
                    "No distributed certificate balances were found for fund {FundCode}. Falling back to summary-derived shares={DerivedShares}.",
                    fund.Code,
                    outstandingShares);
            }
            else
            {
                throw new UserFriendlyException(
                    $"No distributed certificate outstanding shares were found for fund {fund.Code}, and summary NAV/AUM could not derive them.");
            }

            var navPerShare = outstandingShares > 0
                ? (totalAssets - totalLiabilities) / outstandingShares
                : 0m;

            var navCalculation = new NavCalculation(
                Guid.NewGuid(),
                fund.Id,
                tradingDate)
            {
                Status = "Completed",
                TotalAssets = totalAssets,
                TotalLiabilities = totalLiabilities,
                OutstandingShares = outstandingShares,
                NavPerShare = navPerShare,
                CalculatedAt = DateTime.UtcNow,
                DetailsJson = JsonSerializer.Serialize(new
                {
                    fundCode = fund.Code,
                    source = "gateway:distributed-holdings-and-market-data",
                    holdingsCount = holdingRows.Count,
                    summaryNav,
                    summaryAum,
                    derivedShares,
                    remoteCertificateShares
                })
            };

            await TryInsertNavCalculationAsync(calcConn, navCalculation, fund.Code);

            var distributedResult = new NavCalculationDto
            {
                Id = navCalculation.Id,
                FundId = navCalculation.FundId,
                FundCode = fund.Code,
                CalculationDate = navCalculation.CalculationDate,
                Status = navCalculation.Status,
                TotalAssets = navCalculation.TotalAssets,
                TotalLiabilities = navCalculation.TotalLiabilities,
                OutstandingShares = navCalculation.OutstandingShares,
                NavPerShare = navCalculation.NavPerShare,
                CalculatedAt = navCalculation.CalculatedAt,
                DetailsJson = navCalculation.DetailsJson ?? string.Empty
            };

            await PublishNavCalculatedNotificationAsync(distributedResult, cancellationToken);
            return distributedResult;
        }

        private Task PublishNavCalculatedNotificationAsync(NavCalculationDto result, CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(result.FundCode))
            {
                return Task.CompletedTask;
            }

            return _navNotificationPublisher.PublishNavCalculatedAsync(
                result.FundCode,
                result.NavPerShare,
                result.CalculationDate,
                "VND",
                usedStaleQuotes: false,
                cancellationToken);
        }

        private async Task<List<HoldingRow>> LoadDistributedHoldingRowsAsync(string fundCode, CancellationToken cancellationToken)
        {
            var positions = await _gatewayDataClient.GetTradingPositionsForFundAsync(fundCode, cancellationToken);
            if (positions.Count == 0)
            {
                return [];
            }

            var quoteSymbols = positions
                .Where(static p => !string.Equals(p.AssetClass, "Cash", StringComparison.OrdinalIgnoreCase))
                .Select(static p => p.Symbol)
                .ToList();
            var quotes = await _gatewayDataClient.GetLatestQuotesAsync(quoteSymbols, cancellationToken);

            return positions.Select(position =>
            {
                var normalizedAssetClass = string.IsNullOrWhiteSpace(position.AssetClass) ? "Stock" : position.AssetClass.Trim();
                decimal? unitPrice = null;
                if (!string.Equals(normalizedAssetClass, "Cash", StringComparison.OrdinalIgnoreCase))
                {
                    if (!quotes.TryGetValue(position.Symbol.Trim().ToUpperInvariant(), out var price))
                    {
                        throw new UserFriendlyException($"Missing remote market price for symbol {position.Symbol}.");
                    }

                    unitPrice = price;
                }

                return new HoldingRow
                {
                    SecuritySymbol = position.Symbol,
                    SecurityType = normalizedAssetClass,
                    Quantity = string.Equals(normalizedAssetClass, "Cash", StringComparison.OrdinalIgnoreCase)
                        ? position.Quantity
                        : position.Quantity,
                    UnitPrice = unitPrice
                };
            }).ToList();
        }

        private sealed class HoldingRow
        {
            public string SecuritySymbol { get; init; } = string.Empty;
            public string SecurityType { get; init; } = string.Empty;
            public decimal Quantity { get; init; }
            public decimal? UnitPrice { get; init; }
        }

        private sealed class ShareClassRow
        {
            public long OutstandingShares { get; init; }
            public decimal InitialNav { get; init; }
        }

        private static async Task<List<HoldingRow>> LoadHoldingRowsAsync(
            NpgsqlConnection conn,
            Guid fundId,
            DateTime tradingDate)
        {
            var list = new List<HoldingRow>();
            var start = DateTime.SpecifyKind(tradingDate.Date, DateTimeKind.Utc);
            var end = start.AddDays(1);
            try
            {
                await using var cmd = new NpgsqlCommand(
                    @"
SELECT ""SecuritySymbol"", ""SecurityType"", ""Quantity""
FROM accounting.""Holdings""
WHERE ""FundId"" = @fid
  AND ""HoldingDate"" >= @start AND ""HoldingDate"" < @end",
                    conn);
                cmd.Parameters.AddWithValue("fid", fundId);
                cmd.Parameters.AddWithValue("start", start);
                cmd.Parameters.AddWithValue("end", end);
                await using var reader = await cmd.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    list.Add(new HoldingRow
                    {
                        SecuritySymbol = reader.GetString(0),
                        SecurityType = reader.IsDBNull(1) ? string.Empty : reader.GetString(1),
                        Quantity = reader.GetDecimal(2),
                        UnitPrice = null
                    });
                }
            }
            catch (PostgresException ex) when (ex.SqlState is "42P01" or "3F000")
            {
                return list;
            }

            return list;
        }

        private static async Task<decimal> LoadLiabilitySumAsync(
            NpgsqlConnection conn,
            Guid fundId,
            DateTime tradingDate)
        {
            var start = DateTime.SpecifyKind(tradingDate.Date, DateTimeKind.Utc);
            var end = start.AddDays(1);
            try
            {
                await using var cmd = new NpgsqlCommand(
                    @"
SELECT COALESCE(SUM(""Amount""), 0)
FROM accounting.""Liabilities""
WHERE ""FundId"" = @fid
  AND ""AccruedDate"" >= @start AND ""AccruedDate"" < @end
  AND COALESCE(""Status"", '') <> 'Paid'",
                    conn);
                cmd.Parameters.AddWithValue("fid", fundId);
                cmd.Parameters.AddWithValue("start", start);
                cmd.Parameters.AddWithValue("end", end);
                var scalar = await cmd.ExecuteScalarAsync();
                return scalar is DBNull or null ? 0m : Convert.ToDecimal(scalar);
            }
            catch (PostgresException ex) when (ex.SqlState is "42P01" or "3F000")
            {
                return 0m;
            }
        }

        /// <summary>
        /// Look up active FundShareClass by FundId (for funds resolved from accounting.Funds table).
        /// </summary>
        private static async Task<ShareClassRow?> LoadShareClassRowByIdAsync(
            NpgsqlConnection conn,
            Guid fundId,
            DateTime tradingDate)
        {
            var end = DateTime.SpecifyKind(tradingDate.Date, DateTimeKind.Utc).AddDays(1);
            try
            {
                await using var cmd = new NpgsqlCommand(
                    @"
SELECT ""OutstandingShares"", ""InitialNav""
FROM accounting.""FundShareClasses""
WHERE ""FundId"" = @fid
  AND ""IsActive"" = TRUE
  AND ""EffectiveDate"" < @end
ORDER BY ""EffectiveDate"" DESC
LIMIT 1",
                    conn);
                cmd.Parameters.AddWithValue("fid", fundId);
                cmd.Parameters.AddWithValue("end", end);
                await using var reader = await cmd.ExecuteReaderAsync();
                if (!await reader.ReadAsync())
                    return null;

                return new ShareClassRow
                {
                    OutstandingShares = reader.GetInt64(0),
                    InitialNav = reader.GetDecimal(1)
                };
            }
            catch (PostgresException ex) when (ex.SqlState is "42P01" or "3F000")
            {
                return null;
            }
        }

        /// <summary>
        /// Look up active FundShareClass by fund code.
        /// Joins accounting.Funds → accounting.FundShareClasses so that funds resolved
        /// from fund_admin_summaries (with StableGuidFromFundKey-derived IDs) can still
        /// find their share class via the Code column.
        /// </summary>
        private static async Task<ShareClassRow?> LoadShareClassRowByCodeAsync(
            NpgsqlConnection conn,
            string fundCode,
            DateTime tradingDate)
        {
            var end = DateTime.SpecifyKind(tradingDate.Date, DateTimeKind.Utc).AddDays(1);
            try
            {
                await using var cmd = new NpgsqlCommand(
                    @"
SELECT sc.""OutstandingShares"", sc.""InitialNav""
FROM accounting.""FundShareClasses"" sc
INNER JOIN accounting.""Funds"" f ON f.""Id"" = sc.""FundId""
WHERE f.""Code"" = @code
  AND sc.""IsActive"" = TRUE
  AND sc.""EffectiveDate"" < @end
ORDER BY sc.""EffectiveDate"" DESC
LIMIT 1",
                    conn);
                cmd.Parameters.AddWithValue("code", fundCode);
                cmd.Parameters.AddWithValue("end", end);
                await using var reader = await cmd.ExecuteReaderAsync();
                if (!await reader.ReadAsync())
                    return null;

                return new ShareClassRow
                {
                    OutstandingShares = reader.GetInt64(0),
                    InitialNav = reader.GetDecimal(1)
                };
            }
            catch (PostgresException ex) when (ex.SqlState is "42P01" or "3F000")
            {
                return null;
            }
        }

        /// <summary>
        /// Query live certificate position totals from fund_balance.investor_certificate_positions.
        /// This is the authoritative source for total fund units outstanding (actual issued certificates).
        /// </summary>
        private static async Task<long?> LoadCertificateTotalUnitsAsync(
            NpgsqlConnection conn,
            string fundCode)
        {
            try
            {
                await using var cmd = new NpgsqlCommand(
                    @"
SELECT COALESCE(SUM(units_balance), 0)::bigint
FROM fund_balance.investor_certificate_positions
WHERE fund_id = @fundCode",
                    conn);
                cmd.Parameters.AddWithValue("fundCode", fundCode);
                var result = await cmd.ExecuteScalarAsync();
                return result == null || result is DBNull ? (long?)null : Convert.ToInt64(result);
            }
            catch (PostgresException ex) when (ex.SqlState is "42P01" or "3F000" or "42703")
            {
                return null;
            }
        }

        private async Task TryInsertNavCalculationAsync(NpgsqlConnection conn, NavCalculation n, string fundCode)
        {
            await using (var ensureCmd = new NpgsqlCommand(NavCalculationRunsSchema.Ensure, conn))
            {
                await ensureCmd.ExecuteNonQueryAsync();
            }

            await DeleteExistingNavRunsAsync(conn, n.FundId, fundCode, n.CalculationDate);

            var now = DateTime.UtcNow;
            var stamp = Guid.NewGuid().ToString("N");
            try
            {
                await using var cmd = new NpgsqlCommand(
                    @"
INSERT INTO accounting.""NavCalculations"" (
  ""Id"", ""ExtraProperties"", ""ConcurrencyStamp"",
  ""FundId"", ""CalculationDate"", ""Status"",
  ""TotalAssets"", ""TotalLiabilities"", ""OutstandingShares"", ""NavPerShare"",
  ""CalculatedAt"", ""DetailsJson"",
  ""CreationTime"", ""IsDeleted""
) VALUES (
  @id, '{}', @stamp,
  @fundId, @calcDate, @status,
  @ta, @tl, @os, @nav,
  @calcAt, @details,
  @creationTime, FALSE
)",
                    conn);
                cmd.Parameters.AddWithValue("id", n.Id);
                cmd.Parameters.AddWithValue("stamp", stamp);
                cmd.Parameters.AddWithValue("fundId", n.FundId);
                cmd.Parameters.AddWithValue("calcDate", n.CalculationDate);
                cmd.Parameters.AddWithValue("status", n.Status);
                cmd.Parameters.AddWithValue("ta", n.TotalAssets);
                cmd.Parameters.AddWithValue("tl", n.TotalLiabilities);
                cmd.Parameters.AddWithValue("os", n.OutstandingShares);
                cmd.Parameters.AddWithValue("nav", n.NavPerShare);
                cmd.Parameters.AddWithValue("calcAt", n.CalculatedAt);
                cmd.Parameters.AddWithValue("details", (object?)n.DetailsJson ?? DBNull.Value);
                cmd.Parameters.AddWithValue("creationTime", now);
                await cmd.ExecuteNonQueryAsync();
            }
            catch (Exception ex)
            {
                _logger.LogDebug(
                    ex,
                    "Optional accounting.NavCalculations insert skipped. FundId={FundId}",
                    n.FundId);
            }

            try
            {
                await using var fb = new NpgsqlCommand(
                    @"
INSERT INTO fund_balance.nav_calculation_runs (
  id, fund_id, fund_aggregate_id, calculation_date, status,
  total_assets, total_liabilities, outstanding_shares, nav_per_share,
  calculated_at_utc, details_json
) VALUES (
  @id, @fundCode, @fundAggId, @calcDate, @status,
  @ta, @tl, @os, @nav,
  @calcAt, @details
)",
                    conn);
                fb.Parameters.AddWithValue("id", n.Id);
                fb.Parameters.AddWithValue("fundCode", fundCode);
                fb.Parameters.AddWithValue("fundAggId", n.FundId);
                fb.Parameters.AddWithValue("calcDate", n.CalculationDate);
                fb.Parameters.AddWithValue("status", n.Status);
                fb.Parameters.AddWithValue("ta", n.TotalAssets);
                fb.Parameters.AddWithValue("tl", n.TotalLiabilities);
                fb.Parameters.AddWithValue("os", n.OutstandingShares);
                fb.Parameters.AddWithValue("nav", n.NavPerShare);
                fb.Parameters.AddWithValue("calcAt", n.CalculatedAt);
                fb.Parameters.AddWithValue("details", (object?)n.DetailsJson ?? DBNull.Value);
                await fb.ExecuteNonQueryAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Failed to persist NAV run to fund_balance.nav_calculation_runs. FundCode={FundCode}",
                    fundCode);
                throw new UserFriendlyException(
                    "NAV was calculated but could not be saved to history. Check database permissions and logs.");
            }
        }

        private async Task DeleteExistingNavRunsAsync(
            NpgsqlConnection conn,
            Guid fundAggregateId,
            string fundCode,
            DateTime calculationDate)
        {
            try
            {
                await using var accountingDelete = new NpgsqlCommand(
                    @"DELETE FROM accounting.""NavCalculations"" WHERE ""FundId"" = @fundId AND ""CalculationDate"" = @calcDate",
                    conn);
                accountingDelete.Parameters.AddWithValue("fundId", fundAggregateId);
                accountingDelete.Parameters.AddWithValue("calcDate", calculationDate);
                await accountingDelete.ExecuteNonQueryAsync();
            }
            catch (Exception ex)
            {
                _logger.LogDebug(
                    ex,
                    "Optional cleanup of accounting.NavCalculations skipped. FundId={FundId}, Date={CalculationDate}",
                    fundAggregateId,
                    calculationDate);
            }

            await using var historyDelete = new NpgsqlCommand(
                @"DELETE FROM fund_balance.nav_calculation_runs WHERE fund_id = @fundCode AND calculation_date = @calcDate",
                conn);
            historyDelete.Parameters.AddWithValue("fundCode", fundCode);
            historyDelete.Parameters.AddWithValue("calcDate", calculationDate);
            await historyDelete.ExecuteNonQueryAsync();
        }

        private static Guid StableGuidFromFundKey(string key)
        {
            var bytes = MD5.HashData(Encoding.UTF8.GetBytes("sfms-accounting-fund:" + key.ToUpperInvariant()));
            return new Guid(bytes);
        }

        private async Task<(Fund Fund, string Source, decimal? SummaryNav, decimal? SummaryAum)> ResolveFundViaNpgsqlAsync(
            Guid? fundId,
            string? fundCode)
        {
            if (_gatewayDataClient.IsConfigured && !string.IsNullOrWhiteSpace(fundCode))
            {
                var remoteFund = await TryLoadFromGatewaySummaryAsync(fundCode);
                if (remoteFund != null)
                    return (remoteFund.Value.Fund, "gateway:/api/admin/funds/summary", remoteFund.Value.Nav, remoteFund.Value.Aum);
            }

            await using var conn = new NpgsqlConnection(_connectionString);
            await conn.OpenAsync();

            if (fundId.HasValue && fundId.Value != Guid.Empty)
            {
                var byPk = await TryLoadFromAccountingFundsByIdAsync(conn, fundId.Value);
                if (byPk != null)
                    return (byPk, "accounting.Funds", null, null);
            }

            if (!string.IsNullOrEmpty(fundCode))
            {
                var byCode = await TryLoadFromAccountingFundsByCodeAsync(conn, fundCode);
                if (byCode != null)
                    return (byCode, "accounting.Funds", null, null);

                var fromSummary = await TryLoadFromFundAdminSummaryAsync(conn, fundCode);
                if (fromSummary != null)
                    return (fromSummary.Value.Fund, "fund_balance.fund_admin_summaries", fromSummary.Value.Nav, fromSummary.Value.Aum);
            }

            if (fundId.HasValue && fundId.Value != Guid.Empty)
            {
                var fromSummary = await TryLoadFromFundAdminSummaryAsync(conn, fundId.Value.ToString());
                if (fromSummary != null)
                    return (fromSummary.Value.Fund, "fund_balance.fund_admin_summaries", fromSummary.Value.Nav, fromSummary.Value.Aum);
            }

            var hint = !string.IsNullOrEmpty(fundCode) ? fundCode : fundId?.ToString();
            throw new UserFriendlyException($"Fund not found: {hint}");
        }

        private async Task<(Fund Fund, decimal? Nav, decimal? Aum)?> TryLoadFromGatewaySummaryAsync(string fundCode)
        {
            var summaries = await _gatewayDataClient.GetFundSummariesAsync(
                _httpContextAccessor.HttpContext?.RequestAborted ?? CancellationToken.None);
            var match = summaries.FirstOrDefault(summary =>
                string.Equals(summary.FundId, fundCode, StringComparison.OrdinalIgnoreCase));
            if (match == null)
                return null;

            return (
                new Fund(StableGuidFromFundKey(match.FundId), match.FundId, match.Name),
                match.Nav,
                match.Aum);
        }

        private static async Task<Fund?> TryLoadFromAccountingFundsByIdAsync(NpgsqlConnection conn, Guid id)
        {
            try
            {
                await using var cmd = new NpgsqlCommand(
                    @"SELECT ""Id"", ""Code"", ""Name"" FROM accounting.""Funds"" WHERE ""Id"" = @id LIMIT 1",
                    conn);
                cmd.Parameters.AddWithValue("id", id);
                await using var reader = await cmd.ExecuteReaderAsync();
                if (await reader.ReadAsync())
                    return new Fund(reader.GetGuid(0), reader.GetString(1), reader.GetString(2));
            }
            catch (PostgresException ex) when (ex.SqlState is "42P01" or "3F000")
            {
                return null;
            }

            return null;
        }

        private static async Task<Fund?> TryLoadFromAccountingFundsByCodeAsync(NpgsqlConnection conn, string code)
        {
            try
            {
                await using var cmd = new NpgsqlCommand(
                    @"SELECT ""Id"", ""Code"", ""Name"" FROM accounting.""Funds"" WHERE ""Code"" = @code LIMIT 1",
                    conn);
                cmd.Parameters.AddWithValue("code", code);
                await using var reader = await cmd.ExecuteReaderAsync();
                if (await reader.ReadAsync())
                    return new Fund(reader.GetGuid(0), reader.GetString(1), reader.GetString(2));
            }
            catch (PostgresException ex) when (ex.SqlState is "42P01" or "3F000")
            {
                return null;
            }

            return null;
        }

        private static async Task<(Fund Fund, decimal? Nav, decimal? Aum)?> TryLoadFromFundAdminSummaryAsync(
            NpgsqlConnection conn,
            string fundKey)
        {
            await using var cmd = new NpgsqlCommand(
                @"
SELECT fund_id, name, nav, aum
FROM fund_balance.fund_admin_summaries
WHERE is_deleted = false AND fund_id = @fid
LIMIT 1",
                conn);
            cmd.Parameters.AddWithValue("fid", fundKey);
            await using var reader = await cmd.ExecuteReaderAsync();
            if (!await reader.ReadAsync())
                return null;

            var idStr = reader.GetString(0);
            var name = reader.GetString(1);
            var nav = reader.IsDBNull(2) ? (decimal?)null : reader.GetDecimal(2);
            var aum = reader.IsDBNull(3) ? (decimal?)null : reader.GetDecimal(3);
            var resolvedId = Guid.TryParse(idStr, out var parsed) ? parsed : StableGuidFromFundKey(idStr);
            return (new Fund(resolvedId, idStr, name), nav, aum);
        }
    }
}
