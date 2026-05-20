using System.Collections.Generic;
using Dapper;
using ETLPipelineService.Core.Contracts.Models;
using ETLPipelineService.Core.Contracts.Providers;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace ETLPipelineService.Infrastructure.Providers;

public sealed class FundNarrativeDbProvider : INarrativeDocumentProvider
{
    private sealed record SnapshotRow(
        string FundId,
        string TenantId,
        DateOnly SnapshotDate,
        decimal? Nav,
        decimal? Aum,
        decimal? DailyReturn,
        decimal? WeekToDateReturn,
        decimal? MonthToDateReturn,
        decimal? NetFundFlow,
        decimal? SubscriptionAmount,
        decimal? RedemptionAmount,
        decimal? CashRatio,
        decimal? UnrealizedPnl,
        decimal? RealizedPnl,
        string[]? RiskFlags);

    private sealed record CohortRow(
        string FundId,
        string TenantId,
        DateOnly SnapshotDate,
        int InvestorCount,
        int ActiveInvestorCount,
        int NewInvestorCount,
        int RetainedInvestorCount,
        decimal? AverageTicketSize,
        decimal? NetFundFlow,
        int SubscriptionCount,
        int RedemptionCount);

    private readonly string _connectionString;
    private readonly ILogger<FundNarrativeDbProvider> _logger;

    public FundNarrativeDbProvider(IConfiguration configuration, ILogger<FundNarrativeDbProvider> logger)
    {
        _connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("Connection string 'DefaultConnection' is not configured.");
        _logger = logger;
    }

    public async IAsyncEnumerable<NarrativeDocument> GetNarrativeDocumentsAsync(
        string? tenantId = null,
        string? fundId = null,
        string? documentType = null,
        DateOnly? fromDate = null,
        DateOnly? toDate = null,
        [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken ct = default)
    {
        await using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync(ct);

        const string fundSql = """
            select
                tenant_id as TenantId,
                fund_id as FundId,
                snapshot_date as SnapshotDate,
                nav as Nav,
                aum as Aum,
                daily_return as DailyReturn,
                week_to_date_return as WeekToDateReturn,
                month_to_date_return as MonthToDateReturn,
                net_fund_flow as NetFundFlow,
                subscription_amount as SubscriptionAmount,
                redemption_amount as RedemptionAmount,
                cash_ratio as CashRatio,
                unrealized_pnl as UnrealizedPnl,
                realized_pnl as RealizedPnl,
                risk_flags as RiskFlags
            from ai.fund_snapshots
            where (@tenantId is null or tenant_id = @tenantId)
              and (@fundId is null or fund_id = @fundId)
              and (@documentType is null or @documentType = '' or 'daily_fund_commentary' = @documentType)
              and (@fromDate is null or snapshot_date >= @fromDate)
              and (@toDate is null or snapshot_date <= @toDate)
            order by snapshot_date desc
            limit 10;
            """;

        const string cohortSql = """
            select
                tenant_id as TenantId,
                fund_id as FundId,
                snapshot_date as SnapshotDate,
                investor_count as InvestorCount,
                active_investor_count as ActiveInvestorCount,
                new_investor_count as NewInvestorCount,
                retained_investor_count as RetainedInvestorCount,
                average_ticket_size as AverageTicketSize,
                net_fund_flow as NetFundFlow,
                subscription_count as SubscriptionCount,
                redemption_count as RedemptionCount
            from ai.investor_cohort_snapshots
            where (@tenantId is null or tenant_id = @tenantId)
              and (@fundId is null or fund_id = @fundId)
              and (@documentType is null or @documentType = '' or 'investor_cohort_summary' = @documentType)
              and (@fromDate is null or snapshot_date >= @fromDate)
              and (@toDate is null or snapshot_date <= @toDate)
            order by snapshot_date desc
            limit 10;
            """;

        var fundRows = (await connection.QueryAsync<SnapshotRow>(
            new CommandDefinition(fundSql, new { tenantId, fundId, documentType, fromDate, toDate }, cancellationToken: ct))).AsList();
        var cohortRows = (await connection.QueryAsync<CohortRow>(
            new CommandDefinition(cohortSql, new { tenantId, fundId, documentType, fromDate, toDate }, cancellationToken: ct))).AsList();

        _logger.LogInformation(
            "Loaded narrative source rows fund={FundId} fundRows={FundCount} cohortRows={CohortCount}",
            fundId ?? "*",
            fundRows.Count,
            cohortRows.Count);

        foreach (var row in fundRows)
        {
            yield return BuildFundNarrative(row);
        }

        foreach (var row in cohortRows)
        {
            yield return BuildCohortNarrative(row);
        }
    }

    private static string[] CollectFundQualityNotes(SnapshotRow row)
    {
        var notes = new List<string>();
        if (row.Nav is null)
        {
            notes.Add("missing_nav");
        }

        if (row.Aum is null)
        {
            notes.Add("missing_aum");
        }

        if (row.Nav is null && row.Aum is null && row.DailyReturn is null)
        {
            notes.Add("sparse_metrics");
        }

        return notes.ToArray();
    }

    private static string[] CollectCohortQualityNotes(CohortRow row)
    {
        var notes = new List<string>();
        if (row.InvestorCount <= 0 && row.ActiveInvestorCount <= 0)
        {
            notes.Add("zero_investor_counts");
        }

        return notes.ToArray();
    }

    private static string BuildFundSummary(SnapshotRow row)
    {
        return
            $"As-of {row.SnapshotDate:yyyy-MM-dd} | Fund {row.FundId} | NAV={(row.Nav?.ToString("0.######") ?? "n/a")} | AUM={(row.Aum?.ToString("0.######") ?? "n/a")} | daily_return={(row.DailyReturn?.ToString("0.######") ?? "n/a")} | net_flow={(row.NetFundFlow?.ToString("0.######") ?? "n/a")}";
    }

    private static string BuildCohortSummary(CohortRow row)
    {
        return
            $"As-of {row.SnapshotDate:yyyy-MM-dd} | Fund {row.FundId} | investors={row.InvestorCount} active={row.ActiveInvestorCount} | net_flow={(row.NetFundFlow?.ToString("0.######") ?? "n/a")}";
    }

    private static NarrativeDocument BuildFundNarrative(SnapshotRow row)
    {
        var qualityNotes = CollectFundQualityNotes(row);
        var riskFlags = row.RiskFlags is { Length: > 0 } ? string.Join(", ", row.RiskFlags) : "none";
        var derivedProfitLoss = row.UnrealizedPnl
            ?? (row.Aum.HasValue && row.DailyReturn.HasValue ? row.Aum.Value * row.DailyReturn.Value : null);
        var title = $"Daily fund commentary - {row.FundId} - {row.SnapshotDate:yyyy-MM-dd}";
        var body = string.Join("\n", new[]
        {
            $"Fund {row.FundId} closed {row.SnapshotDate:yyyy-MM-dd} with NAV {(row.Nav.HasValue ? row.Nav.Value.ToString("0.######") : "n/a")} and AUM {(row.Aum.HasValue ? row.Aum.Value.ToString("0.######") : "n/a")}.",
            $"Daily return was {(row.DailyReturn.HasValue ? row.DailyReturn.Value.ToString("0.######") : "n/a")}, week-to-date return was {(row.WeekToDateReturn.HasValue ? row.WeekToDateReturn.Value.ToString("0.######") : "n/a")}, and month-to-date return was {(row.MonthToDateReturn.HasValue ? row.MonthToDateReturn.Value.ToString("0.######") : "n/a")}.",
            $"Net fund flow was {(row.NetFundFlow.HasValue ? row.NetFundFlow.Value.ToString("0.######") : "n/a")}, supported by subscriptions of {(row.SubscriptionAmount.HasValue ? row.SubscriptionAmount.Value.ToString("0.######") : "n/a")} and redemptions of {(row.RedemptionAmount.HasValue ? row.RedemptionAmount.Value.ToString("0.######") : "n/a")}.",
            $"Cash ratio was {(row.CashRatio.HasValue ? row.CashRatio.Value.ToString("0.######") : "n/a")}. Risk flags: {riskFlags}.",
            $"Unrealized profit/loss was {(row.UnrealizedPnl.HasValue ? row.UnrealizedPnl.Value.ToString("0.######") : "n/a")}, realized profit/loss was {(row.RealizedPnl.HasValue ? row.RealizedPnl.Value.ToString("0.######") : "n/a")}, and the current profit/loss indicator was {(derivedProfitLoss.HasValue ? derivedProfitLoss.Value.ToString("0.######") : "n/a")}.",
            "Figures are derived from ETL fund_snapshots; use authoritative Fund Balance APIs when available for live trading decisions."
        });

        var documentKey = $"{row.TenantId}:{row.FundId}:daily-fund-commentary:{row.SnapshotDate:yyyy-MM-dd}";
        var source = new SourceRecordMetadata
        {
            SourceSystem = "etl",
            SourceEntity = "fund_snapshots",
            SourceVersion = "v2",
            SourceTimestamp = row.SnapshotDate.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc),
            IngestedAt = DateTime.UtcNow,
            TenantId = row.TenantId,
            FundId = row.FundId,
            ExternalId = documentKey,
            RecordHash = documentKey,
            DataQualityNotes = qualityNotes.Length > 0 ? qualityNotes : null
        };

        return new NarrativeDocument
        {
            DocumentKey = documentKey,
            TenantId = row.TenantId,
            FundId = row.FundId,
            DocumentType = "daily_fund_commentary",
            Title = title,
            SummaryText = BuildFundSummary(row),
            Body = body,
            Language = "en",
            Tags = ["fund", "nav", "daily-commentary"],
            PublishedAt = row.SnapshotDate.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc),
            EffectiveFrom = row.SnapshotDate.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc),
            EffectiveTo = row.SnapshotDate.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc),
            Source = source,
            ProcessedAt = DateTime.UtcNow
        };
    }

    private static NarrativeDocument BuildCohortNarrative(CohortRow row)
    {
        var qualityNotes = CollectCohortQualityNotes(row);
        var title = $"Investor cohort summary - {row.FundId} - {row.SnapshotDate:yyyy-MM-dd}";
        var body = string.Join("\n", new[]
        {
            $"For {row.SnapshotDate:yyyy-MM-dd}, the fund had {row.InvestorCount} investors and {row.ActiveInvestorCount} active investors.",
            $"New investors: {row.NewInvestorCount}, retained investors: {row.RetainedInvestorCount}.",
            $"Average ticket size was {(row.AverageTicketSize.HasValue ? row.AverageTicketSize.Value.ToString("0.######") : "n/a")} and net fund flow was {(row.NetFundFlow.HasValue ? row.NetFundFlow.Value.ToString("0.######") : "n/a")}.",
            $"Subscription count: {row.SubscriptionCount}, redemption count: {row.RedemptionCount}.",
            "Aggregates are investor-safe cohort summaries; no individual investor identities are included."
        });

        var documentKey = $"{row.TenantId}:{row.FundId}:investor-cohort-summary:{row.SnapshotDate:yyyy-MM-dd}";
        var source = new SourceRecordMetadata
        {
            SourceSystem = "etl",
            SourceEntity = "investor_cohort_snapshots",
            SourceVersion = "v2",
            SourceTimestamp = row.SnapshotDate.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc),
            IngestedAt = DateTime.UtcNow,
            TenantId = row.TenantId,
            FundId = row.FundId,
            ExternalId = documentKey,
            RecordHash = documentKey,
            DataQualityNotes = qualityNotes.Length > 0 ? qualityNotes : null
        };

        return new NarrativeDocument
        {
            DocumentKey = documentKey,
            TenantId = row.TenantId,
            FundId = row.FundId,
            DocumentType = "investor_cohort_summary",
            Title = title,
            SummaryText = BuildCohortSummary(row),
            Body = body,
            Language = "en",
            Tags = ["investor", "cohort", "daily-summary"],
            PublishedAt = row.SnapshotDate.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc),
            EffectiveFrom = row.SnapshotDate.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc),
            EffectiveTo = row.SnapshotDate.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc),
            Source = source,
            ProcessedAt = DateTime.UtcNow
        };
    }
}
