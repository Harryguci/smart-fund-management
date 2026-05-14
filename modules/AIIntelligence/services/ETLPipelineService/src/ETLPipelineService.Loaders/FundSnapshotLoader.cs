using System.Text.Json;
using Dapper;
using ETLPipelineService.Core.Contracts.Models;
using ETLPipelineService.Core.Interfaces;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace ETLPipelineService.Loaders;

public sealed class FundSnapshotLoader : ILoader<FundSnapshot>
{
    private readonly string _connectionString;
    private readonly ILoader<EtlRejectionRecord> _rejectionLoader;
    private readonly ILogger<FundSnapshotLoader> _logger;

    public FundSnapshotLoader(
        string connectionString,
        ILoader<EtlRejectionRecord> rejectionLoader,
        ILogger<FundSnapshotLoader> logger)
    {
        _connectionString = connectionString;
        _rejectionLoader = rejectionLoader;
        _logger = logger;
    }

    public async Task LoadAsync(FundSnapshot data, CancellationToken ct = default)
    {
        var validationError = Validate(data);
        if (validationError is not null)
        {
            await _rejectionLoader.LoadAsync(new EtlRejectionRecord
            {
                PipelineName = "fund-balance",
                SourceName = data.Source.SourceSystem,
                TenantId = data.TenantId,
                FundId = data.FundId,
                SourceEntity = data.Source.SourceEntity,
                SourceKey = $"{data.FundId}:{data.SnapshotDate:yyyy-MM-dd}",
                ReasonCode = validationError.Code,
                ReasonMessage = validationError.Message,
                PayloadJson = JsonSerializer.Serialize(data),
                CreatedAt = DateTime.UtcNow
            }, ct);
            return;
        }

        await using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync(ct);

        const string sql = """
            insert into ai.fund_snapshots (
                tenant_id,
                fund_id,
                snapshot_date,
                snapshot_granularity,
                nav,
                aum,
                daily_return,
                week_to_date_return,
                month_to_date_return,
                net_fund_flow,
                subscription_amount,
                redemption_amount,
                cash_ratio,
                top_holdings_concentration,
                unrealized_pnl,
                realized_pnl,
                risk_flags,
                source_metadata,
                processed_at
            ) values (
                @TenantId,
                @FundId,
                @SnapshotDate,
                @SnapshotGranularity,
                @Nav,
                @Aum,
                @DailyReturn,
                @WeekToDateReturn,
                @MonthToDateReturn,
                @NetFundFlow,
                @SubscriptionAmount,
                @RedemptionAmount,
                @CashRatio,
                @TopHoldingsConcentration,
                @UnrealizedPnl,
                @RealizedPnl,
                @RiskFlags::jsonb,
                @SourceMetadata::jsonb,
                @ProcessedAt
            )
            on conflict (tenant_id, fund_id, snapshot_date, snapshot_granularity) do update set
                nav = excluded.nav,
                aum = excluded.aum,
                daily_return = excluded.daily_return,
                week_to_date_return = excluded.week_to_date_return,
                month_to_date_return = excluded.month_to_date_return,
                net_fund_flow = excluded.net_fund_flow,
                subscription_amount = excluded.subscription_amount,
                redemption_amount = excluded.redemption_amount,
                cash_ratio = excluded.cash_ratio,
                top_holdings_concentration = excluded.top_holdings_concentration,
                unrealized_pnl = excluded.unrealized_pnl,
                realized_pnl = excluded.realized_pnl,
                risk_flags = excluded.risk_flags,
                source_metadata = excluded.source_metadata,
                processed_at = excluded.processed_at;
            """;

        var parameters = new
        {
            data.TenantId,
            data.FundId,
            data.SnapshotDate,
            data.SnapshotGranularity,
            data.Nav,
            data.Aum,
            data.DailyReturn,
            data.WeekToDateReturn,
            data.MonthToDateReturn,
            data.NetFundFlow,
            data.SubscriptionAmount,
            data.RedemptionAmount,
            data.CashRatio,
            data.TopHoldingsConcentration,
            data.UnrealizedPnl,
            data.RealizedPnl,
            RiskFlags = JsonSerializer.Serialize(data.RiskFlags),
            SourceMetadata = JsonSerializer.Serialize(data.Source),
            data.ProcessedAt
        };

        var affected = await connection.ExecuteAsync(sql, parameters);
        if (affected > 0)
        {
            _logger.LogDebug("Saved fund snapshot for {FundId} on {Date}", data.FundId, data.SnapshotDate);
        }
    }

    private static ValidationError? Validate(FundSnapshot data)
    {
        if (string.IsNullOrWhiteSpace(data.TenantId))
        {
            return new ValidationError("missing_tenant", "TenantId is required.");
        }

        if (string.IsNullOrWhiteSpace(data.FundId))
        {
            return new ValidationError("missing_fund", "FundId is required.");
        }

        if (data.SnapshotDate == default)
        {
            return new ValidationError("missing_snapshot_date", "SnapshotDate is required.");
        }

        if (string.IsNullOrWhiteSpace(data.SnapshotGranularity))
        {
            return new ValidationError("missing_granularity", "SnapshotGranularity is required.");
        }

        if (data.Nav.HasValue && data.Nav.Value < 0m)
        {
            return new ValidationError("invalid_nav", "NAV cannot be negative.");
        }

        if (data.Aum.HasValue && data.Aum.Value < 0m)
        {
            return new ValidationError("invalid_aum", "AUM cannot be negative.");
        }

        if (data.CashRatio.HasValue && (data.CashRatio < 0m || data.CashRatio > 100m))
        {
            return new ValidationError("invalid_cash_ratio", "Cash ratio must be between 0 and 100.");
        }

        return null;
    }

    private sealed record ValidationError(string Code, string Message);
}
