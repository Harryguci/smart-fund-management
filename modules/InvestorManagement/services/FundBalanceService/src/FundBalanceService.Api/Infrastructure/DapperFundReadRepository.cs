using Dapper;
using FundBalanceService.Api.Contracts;
using Npgsql;

namespace FundBalanceService.Api.Infrastructure;

internal sealed class DapperFundReadRepository : IFundReadRepository
{
    private readonly Func<NpgsqlConnection> _connectionFactory;

    public DapperFundReadRepository(Func<NpgsqlConnection> connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public static async Task InitializeSchemaAsync(Func<NpgsqlConnection> connectionFactory)
    {
        const string sql = """
            CREATE SCHEMA IF NOT EXISTS fund_balance;
            
            CREATE TABLE IF NOT EXISTS fund_balance.fund_admin_summaries (
                fund_id VARCHAR(50) PRIMARY KEY,
                name VARCHAR(255) NOT NULL,
                currency VARCHAR(10) NOT NULL,
                nav NUMERIC(19,4) NOT NULL,
                nav_date DATE NULL,
                aum NUMERIC(19,4) NOT NULL,
                aum_change_1d NUMERIC(19,4) DEFAULT 0,
                cash_pct NUMERIC(5,2) DEFAULT 0,
                investor_count INT DEFAULT 0,
                status VARCHAR(50) DEFAULT 'Active'
            );

            CREATE TABLE IF NOT EXISTS fund_balance.fund_flows (
                id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
                fund_id VARCHAR(50) NOT NULL,
                fund_name VARCHAR(255) NOT NULL,
                type VARCHAR(50) NOT NULL,
                amount NUMERIC(19,4) NOT NULL,
                currency VARCHAR(10) NOT NULL,
                investor_name VARCHAR(255) NULL,
                channel VARCHAR(100) NULL,
                created_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
            );
            """;

        await using var connection = connectionFactory();
        await connection.ExecuteAsync(sql);
    }

    public async Task<IReadOnlyList<FundSummaryDto>> GetFundSummariesAsync(CancellationToken cancellationToken)
    {
        // Placeholder SQL – replace with real fund summary query once schema is finalized.
        const string sql = """
            select
                fund_id      as FundId,
                name         as Name,
                currency     as Currency,
                nav          as Nav,
                nav_date     as NavDate,
                aum          as Aum,
                aum_change_1d as AumChange1d,
                cash_pct     as CashPercentage,
                investor_count as InvestorCount,
                status       as Status
            from fund_balance.fund_admin_summaries
            """;

        await using var connection = _connectionFactory();
        var rows = await connection.QueryAsync<FundSummaryDto>(new CommandDefinition(sql, cancellationToken: cancellationToken));
        return rows.ToList();
    }

    public async Task<NetFlowsOverviewDto> GetNetFlowsOverviewAsync(DateOnly asOf, CancellationToken cancellationToken)
    {
        const string sql = """
            select
                date_trunc('day', @asOf::timestamptz) as AsOfDate,
                coalesce(sum(case when created_at::date = @asOf and type = 'subscription' then amount end), 0)
                - coalesce(sum(case when created_at::date = @asOf and type = 'redemption' then amount end), 0) as TodayNetFlow,
                coalesce(sum(case when created_at::date between @asOf - interval '6 day' and @asOf and type = 'subscription' then amount end), 0)
                - coalesce(sum(case when created_at::date between @asOf - interval '6 day' and @asOf and type = 'redemption' then amount end), 0) as Last7DaysNetFlow,
                coalesce(sum(case when created_at::date = @asOf and type = 'subscription' then amount end), 0) as TotalSubscriptionsToday,
                coalesce(sum(case when created_at::date = @asOf and type = 'redemption' then amount end), 0) as TotalRedemptionsToday
            from fund_balance.fund_flows
            """;

        await using var connection = _connectionFactory();
        var result = await connection.QuerySingleAsync<NetFlowsOverviewDto>(
            new CommandDefinition(sql, new { asOf = asOf.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc) }, cancellationToken: cancellationToken));

        return result;
    }

    public async Task<IReadOnlyList<FundFlowEntryDto>> GetFundFlowsAsync(FundFlowsQuery query, CancellationToken cancellationToken)
    {
        // Basic filtered query; can be tuned and extended later.
        const string sql = """
            select
                id          as Id,
                fund_id     as FundId,
                fund_name   as FundName,
                type        as Type,
                amount      as Amount,
                currency    as Currency,
                investor_name as InvestorName,
                channel     as Channel,
                created_at  as CreatedAt
            from fund_balance.fund_flows
            where (@fromDate is null or created_at::date >= @fromDate)
              and (@toDate   is null or created_at::date <= @toDate)
              and (@fundId   is null or fund_id = @fundId)
              and (@txnType  is null or type = @txnType)
              and (@channel  is null or channel = @channel)
            order by created_at desc
            limit @limit offset @offset
            """;

        var fromDate = query.FromDate;
        var toDate = query.ToDate;
        var limit = Math.Clamp(query.PageSize, 1, 1000);
        var offset = Math.Max(0, (query.Page - 1) * limit);

        await using var connection = _connectionFactory();
        var rows = await connection.QueryAsync<FundFlowEntryDto>(
            new CommandDefinition(
                sql,
                new
                {
                    fromDate = fromDate,
                    toDate = toDate,
                    fundId = query.FundId,
                    txnType = query.TransactionType,
                    channel = query.Channel,
                    limit,
                    offset
                },
                cancellationToken: cancellationToken));

        return rows.ToList();
    }
}

