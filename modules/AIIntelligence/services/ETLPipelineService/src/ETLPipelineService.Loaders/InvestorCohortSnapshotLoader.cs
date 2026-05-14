using Dapper;
using ETLPipelineService.Core.Contracts.Models;
using ETLPipelineService.Core.Interfaces;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace ETLPipelineService.Loaders;

public sealed class InvestorCohortSnapshotLoader : ILoader<InvestorCohortSnapshot>
{
    private readonly string _connectionString;
    private readonly ILoader<EtlRejectionRecord> _rejectionLoader;
    private readonly ILogger<InvestorCohortSnapshotLoader> _logger;

    public InvestorCohortSnapshotLoader(
        IConfiguration configuration,
        ILoader<EtlRejectionRecord> rejectionLoader,
        ILogger<InvestorCohortSnapshotLoader> logger)
    {
        _connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("Connection string 'DefaultConnection' is not configured.");
        _rejectionLoader = rejectionLoader;
        _logger = logger;
    }

    public async Task LoadAsync(InvestorCohortSnapshot data, CancellationToken ct = default)
    {
        var validationError = Validate(data);
        if (validationError is not null)
        {
            await _rejectionLoader.LoadAsync(new EtlRejectionRecord
            {
                PipelineName = "investor-cohort",
                SourceName = data.Source.SourceSystem,
                TenantId = data.TenantId,
                FundId = data.FundId,
                SourceEntity = data.Source.SourceEntity,
                SourceKey = $"{data.FundId}:{data.CohortId}:{data.SnapshotDate:yyyy-MM-dd}",
                ReasonCode = validationError.Code,
                ReasonMessage = validationError.Message,
                PayloadJson = System.Text.Json.JsonSerializer.Serialize(data),
                CreatedAt = DateTime.UtcNow
            }, ct);
            return;
        }

        await using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync(ct);

        const string previousSql = """
            select investor_count
            from ai.investor_cohort_snapshots
            where tenant_id = @TenantId
              and fund_id = @FundId
              and cohort_id = @CohortId
              and snapshot_date < @SnapshotDate
            order by snapshot_date desc
            limit 1;
            """;

        var previousInvestorCount = await connection.QueryFirstOrDefaultAsync<int?>(
            new CommandDefinition(previousSql, new
            {
                data.TenantId,
                data.FundId,
                data.CohortId,
                data.SnapshotDate
            }, cancellationToken: ct));

        if (previousInvestorCount.HasValue)
        {
            if (data.InvestorCount > previousInvestorCount.Value)
            {
                data = data with
                {
                    NewInvestorCount = data.InvestorCount - previousInvestorCount.Value,
                    RetainedInvestorCount = previousInvestorCount.Value
                };
            }
            else
            {
                data = data with
                {
                    NewInvestorCount = 0,
                    RetainedInvestorCount = data.InvestorCount
                };
            }
        }

        const string sql = """
            insert into ai.investor_cohort_snapshots (
                tenant_id,
                fund_id,
                cohort_id,
                cohort_name,
                snapshot_date,
                investor_count,
                active_investor_count,
                new_investor_count,
                retained_investor_count,
                average_ticket_size,
                net_fund_flow,
                subscription_count,
                redemption_count,
                compliance_summary_json,
                source_metadata,
                processed_at
            ) values (
                @TenantId,
                @FundId,
                @CohortId,
                @CohortName,
                @SnapshotDate,
                @InvestorCount,
                @ActiveInvestorCount,
                @NewInvestorCount,
                @RetainedInvestorCount,
                @AverageTicketSize,
                @NetFundFlow,
                @SubscriptionCount,
                @RedemptionCount,
                @ComplianceSummaryJson::jsonb,
                @SourceMetadata::jsonb,
                @ProcessedAt
            )
            on conflict (tenant_id, fund_id, cohort_id, snapshot_date) do update set
                cohort_name = excluded.cohort_name,
                investor_count = excluded.investor_count,
                active_investor_count = excluded.active_investor_count,
                new_investor_count = excluded.new_investor_count,
                retained_investor_count = excluded.retained_investor_count,
                average_ticket_size = excluded.average_ticket_size,
                net_fund_flow = excluded.net_fund_flow,
                subscription_count = excluded.subscription_count,
                redemption_count = excluded.redemption_count,
                compliance_summary_json = excluded.compliance_summary_json,
                source_metadata = excluded.source_metadata,
                processed_at = excluded.processed_at;
            """;

        var affected = await connection.ExecuteAsync(sql, new
        {
            data.TenantId,
            data.FundId,
            data.CohortId,
            data.CohortName,
            data.SnapshotDate,
            data.InvestorCount,
            data.ActiveInvestorCount,
            data.NewInvestorCount,
            data.RetainedInvestorCount,
            data.AverageTicketSize,
            data.NetFundFlow,
            data.SubscriptionCount,
            data.RedemptionCount,
            data.ComplianceSummaryJson,
            SourceMetadata = System.Text.Json.JsonSerializer.Serialize(data.Source),
            data.ProcessedAt
        });

        if (affected > 0)
        {
            _logger.LogDebug("Saved investor cohort snapshot for {FundId} on {Date}", data.FundId, data.SnapshotDate);
        }
    }

    private static ValidationError? Validate(InvestorCohortSnapshot data)
    {
        if (string.IsNullOrWhiteSpace(data.TenantId))
        {
            return new ValidationError("missing_tenant", "TenantId is required.");
        }

        if (string.IsNullOrWhiteSpace(data.FundId))
        {
            return new ValidationError("missing_fund", "FundId is required.");
        }

        if (string.IsNullOrWhiteSpace(data.CohortId))
        {
            return new ValidationError("missing_cohort", "CohortId is required.");
        }

        if (string.IsNullOrWhiteSpace(data.CohortName))
        {
            return new ValidationError("missing_cohort_name", "CohortName is required.");
        }

        if (data.SnapshotDate == default)
        {
            return new ValidationError("missing_snapshot_date", "SnapshotDate is required.");
        }

        if (data.InvestorCount < 0 || data.ActiveInvestorCount < 0 || data.NewInvestorCount < 0 || data.RetainedInvestorCount < 0)
        {
            return new ValidationError("invalid_counts", "Investor counts cannot be negative.");
        }

        if (data.ActiveInvestorCount > data.InvestorCount)
        {
            return new ValidationError("invalid_active_count", "Active investor count cannot exceed investor count.");
        }

        if (data.AverageTicketSize.HasValue && data.AverageTicketSize.Value < 0m)
        {
            return new ValidationError("invalid_average_ticket", "Average ticket size cannot be negative.");
        }

        return null;
    }

    private sealed record ValidationError(string Code, string Message);
}
