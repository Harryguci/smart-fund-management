using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Npgsql;
using Volo.Abp.DependencyInjection;

namespace AccountingService.Application.Accounting;

/// <summary>
/// Periodically syncs trading.positions from sfms_trading into accounting.Holdings in sfms_fund_balance.
/// Runs every 60 seconds by default.
/// </summary>
public class HoldingSyncWorker : BackgroundService, ITransientDependency
{
    private readonly IConfiguration _configuration;
    private readonly GatewayDistributedDataClient _gatewayDataClient;
    private readonly ILogger<HoldingSyncWorker> _logger;
    private readonly TimeSpan _period;
    private readonly bool _enabled;

    public HoldingSyncWorker(
        IConfiguration configuration,
        GatewayDistributedDataClient gatewayDataClient,
        ILogger<HoldingSyncWorker> logger)
    {
        _configuration = configuration;
        _gatewayDataClient = gatewayDataClient;
        _logger = logger;
        var seconds = configuration.GetValue<int?>("HoldingSync:PeriodSeconds") ?? 60;
        _period = TimeSpan.FromSeconds(seconds);
        _enabled = configuration.GetValue<bool?>("HoldingSync:Enabled") ?? true;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!_enabled)
        {
            _logger.LogInformation("HoldingSyncWorker disabled by configuration.");
            return;
        }

        if (_gatewayDataClient.IsConfigured)
        {
            _logger.LogInformation("HoldingSyncWorker disabled because distributed HTTP data mode is configured.");
            return;
        }

        _logger.LogInformation("HoldingSyncWorker started (period: {Period})", _period);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await Task.Delay(_period, stoppingToken);
                await SyncOnceAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "HoldingSyncWorker iteration failed");
            }
        }
    }

    private async Task SyncOnceAsync(CancellationToken ct)
    {
        var tradingCs = BuildTradingConnectionString();
        var accountingCs = _configuration.GetConnectionString("AccountingService")
            ?? throw new InvalidOperationException("Missing connection string: AccountingService");

        var positions = await LoadTradingPositionsAsync(tradingCs, ct);
        if (positions.Count == 0)
        {
            _logger.LogDebug("No trading positions to sync");
            return;
        }

        await UpsertHoldingsAsync(accountingCs, positions, ct);
        _logger.LogInformation("Synced {Count} positions from trading.positions to accounting.Holdings", positions.Count);
    }

    private string BuildTradingConnectionString()
    {
        var explicitCs = _configuration.GetConnectionString("TradingService");
        if (!string.IsNullOrWhiteSpace(explicitCs))
            return explicitCs;

        var accountingCs = _configuration.GetConnectionString("AccountingService")
            ?? throw new InvalidOperationException("Missing connection string: AccountingService");
        var builder = new NpgsqlConnectionStringBuilder(accountingCs);
        builder.Database = "sfms_trading";
        return builder.ConnectionString;
    }

    private sealed record PositionRow(
        string Symbol,
        string AssetClass,
        decimal Quantity,
        decimal? AvgCost,
        string FundId);

    private static async Task<List<PositionRow>> LoadTradingPositionsAsync(
        string tradingCs,
        CancellationToken ct)
    {
        var results = new List<PositionRow>();

        await using var conn = new NpgsqlConnection(tradingCs);
        await conn.OpenAsync(ct);

        await using var cmd = new NpgsqlCommand(
            @"
SELECT p.symbol, p.asset_class, p.quantity, p.avg_cost, port.fund_id
FROM trading.positions p
JOIN trading.portfolios port ON port.portfolio_id = p.portfolio_id
WHERE port.status = 'Active'",
            conn);

        await using var reader = await cmd.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
        {
            var symbol = reader.GetString(0);

            results.Add(new PositionRow(
                Symbol: symbol,
                AssetClass: reader.IsDBNull(1) ? "Stock" : reader.GetString(1),
                Quantity: reader.GetDecimal(2),
                AvgCost: reader.IsDBNull(3) ? null : reader.GetDecimal(3),
                FundId: reader.GetString(4)));
        }

        return results;
    }

    private static async Task UpsertHoldingsAsync(
        string accountingCs,
        List<PositionRow> positions,
        CancellationToken ct)
    {
        await using var conn = new NpgsqlConnection(accountingCs);
        await conn.OpenAsync(ct);

        // Delete all existing holdings for the fund(s) being synced, then insert fresh
        var fundIds = positions.Select(p => p.FundId).Distinct().ToList();
        foreach (var fid in fundIds)
        {
            var fundAggId = await ResolveFundAggregateIdAsync(conn, fid, ct);
            if (fundAggId == null) continue;

            await using var delCmd = new NpgsqlCommand(
                @"DELETE FROM accounting.""Holdings"" WHERE ""FundId"" = @fid AND ""HoldingDate"" = CURRENT_DATE",
                conn);
            delCmd.Parameters.AddWithValue("fid", fundAggId.Value);
            await delCmd.ExecuteNonQueryAsync(ct);
        }

        foreach (var pos in positions)
        {
            var fundAggId = await ResolveFundAggregateIdAsync(conn, pos.FundId, ct);
            if (fundAggId == null) continue;

            await using var upsert = new NpgsqlCommand(
                @"
INSERT INTO accounting.""Holdings"" (
    ""Id"", ""FundId"", ""SecuritySymbol"", ""SecurityType"", ""Quantity"", ""CostBasis"",
    ""HoldingDate"", ""ExtraProperties"", ""ConcurrencyStamp"", ""CreationTime"", ""CreatorId"", ""IsDeleted""
) VALUES (
    gen_random_uuid(), @fundId, @symbol, @assetClass, @quantity, @costBasis,
    CURRENT_DATE, '{}', @stamp, NOW(), NULL, FALSE
)",
                conn);

            upsert.Parameters.AddWithValue("fundId", fundAggId.Value);
            upsert.Parameters.AddWithValue("symbol", pos.Symbol);
            upsert.Parameters.AddWithValue("assetClass", pos.AssetClass);
            upsert.Parameters.AddWithValue("quantity", pos.Quantity);
            upsert.Parameters.AddWithValue("costBasis", (object?)pos.AvgCost ?? DBNull.Value);
            upsert.Parameters.AddWithValue("stamp", Guid.NewGuid().ToString("N"));

            await upsert.ExecuteNonQueryAsync(ct);
        }
    }

    private static async Task<Guid?> ResolveFundAggregateIdAsync(
        NpgsqlConnection conn,
        string fundCode,
        CancellationToken ct)
    {
        await using var cmd = new NpgsqlCommand(
            @"SELECT ""Id"" FROM accounting.""Funds"" WHERE ""Code"" = @code LIMIT 1",
            conn);
        cmd.Parameters.AddWithValue("code", fundCode);
        var result = await cmd.ExecuteScalarAsync(ct);
        if (result is Guid guid)
            return guid;

        await using var cmd2 = new NpgsqlCommand(
            @"SELECT fund_id FROM fund_balance.fund_admin_summaries WHERE fund_id = @fid AND is_deleted = false LIMIT 1",
            conn);
        cmd2.Parameters.AddWithValue("fid", fundCode);
        var raw = await cmd2.ExecuteScalarAsync(ct);
        if (raw is string rawStr && Guid.TryParse(rawStr, out var parsed))
            return parsed;

        using var md5 = System.Security.Cryptography.MD5.Create();
        var bytes = md5.ComputeHash(System.Text.Encoding.UTF8.GetBytes("sfms-accounting-fund:" + fundCode.ToUpperInvariant()));
        return new Guid(bytes);
    }
}
