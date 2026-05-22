using Dapper;
using ETLPipelineService.Core.Contracts.Models;
using ETLPipelineService.Core.Contracts.Providers;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace ETLPipelineService.Infrastructure.Providers;

public sealed class InvestorCohortDbProvider : IInvestorCohortProvider
{
    private sealed class InvestorCohortRow
    {
        public string FundId { get; set; } = "";
        public string FundName { get; set; } = "";
        public decimal Nav { get; set; }
        public decimal Aum { get; set; }
        public decimal? CashPercentage { get; set; }
        public int InvestorCount { get; set; }
        public int ActiveInvestorCount { get; set; }
        public decimal? NetFundFlow { get; set; }
        public decimal? SubscriptionAmount { get; set; }
        public decimal? RedemptionAmount { get; set; }
        public DateOnly SnapshotDate { get; set; }
    }

    private readonly string _connectionString;
    private readonly ILogger<InvestorCohortDbProvider> _logger;

    public InvestorCohortDbProvider(IConfiguration configuration, ILogger<InvestorCohortDbProvider> logger)
    {
        _connectionString = configuration.GetConnectionString("FundBalanceConnection")
            ?? throw new InvalidOperationException("Connection string 'FundBalanceConnection' is not configured.");
        _logger = logger;
    }

    public async IAsyncEnumerable<InvestorCohortSnapshot> GetInvestorCohortSnapshotsAsync(
        string? tenantId = null,
        string? fundId = null,
        DateOnly? fromDate = null,
        DateOnly? toDate = null,
        [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken ct = default)
    {
        await using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync(ct);

        const string sql = """
            with fund_base as (
                select
                    f.fund_id as FundId,
                    f.name as FundName,
                    f.nav as Nav,
                    f.aum as Aum,
                    f.cash_pct as CashPercentage,
                    coalesce(f.nav_date, current_date)::date as SnapshotDate
                from fund_balance.fund_admin_summaries f
                where f.is_deleted = false
                  and (@fundId is null or f.fund_id = @fundId)
            ),
            position_stats as (
                select
                    p.fund_id as FundId,
                    count(*) filter (where p.units_balance > 0) as InvestorCount,
                    count(*) filter (where p.units_balance > 0) as ActiveInvestorCount
                from fund_balance.investor_certificate_positions p
                where (@fundId is null or p.fund_id = @fundId)
                group by p.fund_id
            ),
            flow_stats as (
                select
                    f.fund_id as FundId,
                    coalesce(sum(case when lower(f.type) like 'sub%' then f.amount else 0 end), 0) as SubscriptionAmount,
                    coalesce(sum(case when lower(f.type) like 'red%' then f.amount else 0 end), 0) as RedemptionAmount,
                    coalesce(sum(case when lower(f.type) like 'sub%' then f.amount
                                      when lower(f.type) like 'red%' then -f.amount
                                      else 0 end), 0) as NetFundFlow
                from fund_balance.fund_flows f
                where (@fundId is null or f.fund_id = @fundId)
                  and f.created_at >= @startAt
                  and f.created_at < @endAt
                group by f.fund_id
            )
            select
                fb.FundId,
                fb.FundName,
                fb.Nav,
                fb.Aum,
                fb.CashPercentage,
                coalesce(ps.InvestorCount, 0) as InvestorCount,
                coalesce(ps.ActiveInvestorCount, 0) as ActiveInvestorCount,
                coalesce(fs.NetFundFlow, 0) as NetFundFlow,
                coalesce(fs.SubscriptionAmount, 0) as SubscriptionAmount,
                coalesce(fs.RedemptionAmount, 0) as RedemptionAmount,
                fb.SnapshotDate as SnapshotDate
            from fund_base fb
            left join position_stats ps on ps.FundId = fb.FundId
            left join flow_stats fs on fs.FundId = fb.FundId
            order by fb.FundId;
            """;

        var startAt = (fromDate ?? DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-1))).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        var endAt = (toDate ?? DateOnly.FromDateTime(DateTime.UtcNow)).AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);

        var rows = (await connection.QueryAsync<InvestorCohortRow>(
            new CommandDefinition(sql, new { fundId, startAt, endAt }, cancellationToken: ct))).AsList();

        _logger.LogInformation("Loaded {Count} investor cohort source rows for fundId={FundId}", rows.Count, fundId ?? "*");

        foreach (var row in rows)
        {
            if (fromDate is not null && row.SnapshotDate < fromDate.Value) continue;
            if (toDate is not null && row.SnapshotDate > toDate.Value) continue;

            var source = new SourceRecordMetadata
            {
                SourceSystem = "fund_balance",
                SourceEntity = "investor_certificate_positions",
                SourceVersion = "v1",
                SourceTimestamp = row.SnapshotDate.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc),
                IngestedAt = DateTime.UtcNow,
                TenantId = tenantId,
                FundId = row.FundId,
                ExternalId = row.FundId,
                RecordHash = $"{row.FundId}:{row.SnapshotDate:yyyyMMdd}:{row.InvestorCount}:{row.ActiveInvestorCount}:{row.NetFundFlow:F2}"
            };

            yield return new InvestorCohortSnapshot
            {
                TenantId = tenantId ?? "default",
                FundId = row.FundId,
                CohortId = "all-holders",
                CohortName = "All certificate holders",
                SnapshotDate = row.SnapshotDate,
                InvestorCount = row.InvestorCount,
                ActiveInvestorCount = row.ActiveInvestorCount,
                NewInvestorCount = 0,
                RetainedInvestorCount = row.ActiveInvestorCount,
                AverageTicketSize = row.InvestorCount > 0 ? row.Aum / row.InvestorCount : null,
                NetFundFlow = row.NetFundFlow,
                SubscriptionCount = row.SubscriptionAmount > 0 ? 1 : 0,
                RedemptionCount = row.RedemptionAmount > 0 ? 1 : 0,
                ComplianceSummaryJson = row.CashPercentage is not null
                    ? $$"""{"cashPercentage": {{row.CashPercentage.Value.ToString(System.Globalization.CultureInfo.InvariantCulture)}}}"""
                    : null,
                Source = source,
                ProcessedAt = DateTime.UtcNow
            };
        }
    }
}
