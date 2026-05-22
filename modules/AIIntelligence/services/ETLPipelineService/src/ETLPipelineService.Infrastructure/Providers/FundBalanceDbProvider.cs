using Dapper;
using ETLPipelineService.Core.Contracts.Models;
using ETLPipelineService.Core.Contracts.Providers;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace ETLPipelineService.Infrastructure.Providers;

public sealed class FundBalanceDbProvider : IFundBalanceProvider
{
    private sealed class FundSummaryRow
    {
        public string FundId { get; set; } = "";
        public string Name { get; set; } = "";
        public string Currency { get; set; } = "";
        public decimal Nav { get; set; }
        public DateTimeOffset NavDate { get; set; }
        public decimal Aum { get; set; }
        public decimal? AumChange1d { get; set; }
        public decimal? CashPercentage { get; set; }
        public int? InvestorCount { get; set; }
        public string Status { get; set; } = "";
    }

    private sealed class FundFlowAggregateRow
    {
        public decimal? Subscriptions { get; set; }
        public decimal? Redemptions { get; set; }
        public decimal? NetFlow { get; set; }
    }

    private readonly string _connectionString;
    private readonly ILogger<FundBalanceDbProvider> _logger;

    public FundBalanceDbProvider(IConfiguration configuration, ILogger<FundBalanceDbProvider> logger)
    {
        _connectionString = configuration.GetConnectionString("FundBalanceConnection")
            ?? throw new InvalidOperationException("Connection string 'FundBalanceConnection' is not configured.");
        _logger = logger;
    }

    public async IAsyncEnumerable<FundSnapshot> GetFundSnapshotsAsync(
        string? tenantId = null,
        string? fundId = null,
        DateOnly? fromDate = null,
        DateOnly? toDate = null,
        [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken ct = default)
    {
        await using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync(ct);

        const string summarySql = """
            select
                fund_id as FundId,
                name as Name,
                currency as Currency,
                nav as Nav,
                (coalesce(nav_date, current_date)::timestamp at time zone 'UTC') as NavDate,
                aum as Aum,
                aum_change_1d as AumChange1d,
                cash_pct as CashPercentage,
                investor_count as InvestorCount,
                status as Status
            from fund_balance.fund_admin_summaries
            where is_deleted = false
              and (@fundId is null or fund_id = @fundId)
            order by fund_id
            """;

        var summaryRows = (await connection.QueryAsync<FundSummaryRow>(
            new CommandDefinition(summarySql, new { fundId }, cancellationToken: ct))).AsList();

        _logger.LogInformation(
            "Loaded {Count} fund balance source rows for fundId={FundId}",
            summaryRows.Count, fundId ?? "*");

        foreach (var summary in summaryRows)
        {
            var snapshotDate = DateOnly.FromDateTime(summary.NavDate.UtcDateTime);
            if (fromDate is not null && snapshotDate < fromDate.Value) continue;
            if (toDate is not null && snapshotDate > toDate.Value) continue;

            var flowAgg = await GetFlowAggregateAsync(connection, summary.FundId, snapshotDate, ct);
            var flags = BuildRiskFlags(summary, flowAgg);
            var sourceMetadata = new SourceRecordMetadata
            {
                SourceSystem = "fund_balance",
                SourceEntity = "fund_admin_summaries",
                SourceVersion = "v1",
                SourceTimestamp = summary.NavDate.UtcDateTime,
                IngestedAt = DateTime.UtcNow,
                TenantId = tenantId,
                FundId = summary.FundId,
                ExternalId = summary.FundId,
                RecordHash = $"{summary.FundId}:{snapshotDate:yyyyMMdd}:{summary.Nav:F6}:{summary.Aum:F6}"
            };

            yield return new FundSnapshot
            {
                TenantId = tenantId ?? "default",
                FundId = summary.FundId,
                SnapshotDate = snapshotDate,
                SnapshotGranularity = "daily",
                Nav = summary.Nav,
                Aum = summary.Aum,
                DailyReturn = summary.AumChange1d.HasValue && summary.Aum != 0m
                    ? summary.AumChange1d.Value / summary.Aum
                    : null,
                WeekToDateReturn = null,
                MonthToDateReturn = null,
                NetFundFlow = flowAgg.NetFlow,
                SubscriptionAmount = flowAgg.Subscriptions,
                RedemptionAmount = flowAgg.Redemptions,
                CashRatio = summary.CashPercentage,
                TopHoldingsConcentration = null,
                UnrealizedPnl = null,
                RealizedPnl = null,
                RiskFlags = flags,
                Source = sourceMetadata,
                ProcessedAt = DateTime.UtcNow
            };
        }
    }

    private static async Task<FundFlowAggregateRow> GetFlowAggregateAsync(
        NpgsqlConnection connection,
        string fundId,
        DateOnly snapshotDate,
        CancellationToken ct)
    {
        const string sql = """
            select
                coalesce(sum(case when lower(type) like 'sub%' then amount else 0 end), 0) as Subscriptions,
                coalesce(sum(case when lower(type) like 'red%' then amount else 0 end), 0) as Redemptions,
                coalesce(sum(case when lower(type) like 'sub%' then amount
                                  when lower(type) like 'red%' then -amount
                                  else 0 end), 0) as NetFlow
            from fund_balance.fund_flows
            where fund_id = @fundId
              and created_at >= @startAt
              and created_at < @endAt
            """;

        var startAt = snapshotDate.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        var endAt = snapshotDate.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);

        return await connection.QuerySingleAsync<FundFlowAggregateRow>(
            new CommandDefinition(sql, new { fundId, startAt, endAt }, cancellationToken: ct));
    }

    private static string[] BuildRiskFlags(FundSummaryRow summary, FundFlowAggregateRow flowAgg)
    {
        var flags = new List<string>();

        if (summary.CashPercentage is not null && summary.CashPercentage < 5m)
        {
            flags.Add("low_cash_ratio");
        }

        if (summary.Aum <= 0)
        {
            flags.Add("non_positive_aum");
        }

        if ((flowAgg.NetFlow ?? 0m) < 0m)
        {
            flags.Add("net_outflow");
        }

        return flags.ToArray();
    }
}
